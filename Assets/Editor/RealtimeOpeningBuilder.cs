using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using TheLastBell.Cinematics;

namespace TheLastBell.Editor
{
    public static class RealtimeOpeningBuilder
    {
        private const string Input="OpeningRuntimeInput";
        private const string Destination="Assets/GeneratedOpening";
        private const string ResourceDir=Destination+"/Resources/GeneratedOpening";
        private static readonly string[] Shots={"room","drive"};

        [Serializable] private class Manifest {
            public int version,staticRenderers,dynamicRenderers,bones;
            public string shot,sky;
            public float duration,fov,geometryMaxError;
            public StaticCheck[] staticChecks;
            public Surface[] materialList;
            public Lamp[] lightList;
        }
        [Serializable] private class StaticCheck { public string name; public float[] lo,hi; public int triangles; }
        [Serializable] private class Surface {
            public string id,label, @base,normal,packed,mode,height;
            public float[] color,emission;
            public float metallic,smoothness,emissionStrength,alpha;
            public int rainBand;
        }
        [Serializable] private class Lamp {
            public string prefix,name;
            public bool directional,shadow,flash,street,spot;
            public float[] color;
            public float intensity,range,spotAngle;
        }

        [MenuItem("The Last Bell/Cinematics/Import Realtime Opening")]
        public static void EnsureGenerated()
        {
            // Input is a deterministic generated asset bundle outside Assets,
            // so first cold Unity import never races with missing/partial FBXs.
            foreach(string shot in Shots){
                string dir=Input+"/"+shot;
                if(!File.Exists(dir+"/manifest.json")||!File.Exists(dir+"/motion.fbx")||!File.Exists(dir+"/environment.fbx"))
                    throw new BuildFailedException("Realtime opening source missing. Run Tools/Cinematics/prepare_realtime.sh first: "+dir);
            }
            string stamp=File.Exists(Input+"/source.sha")?File.ReadAllText(Input+"/source.sha").Trim():"";
            string stampPath=Destination+"/input.stamp";
            bool checkpoint=Application.isBatchMode&&EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android&&
                Environment.GetCommandLineArgs().Contains("-tlbFastToken")&&Directory.Exists(".tlb-fast-inputs");
            if(!checkpoint&&stamp.Length>0&&File.Exists(stampPath)&&File.ReadAllText(stampPath)==stamp&&Shots.All(s=>Load(s)!=null)){
                ValidateGenerated();return;
            }
            if(!checkpoint&&Directory.Exists(Destination))AssetDatabase.DeleteAsset(Destination);
            Directory.CreateDirectory(ResourceDir);
            bool lowMemory=Application.isBatchMode && EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android;
            // Import one shot at a time. The old cold refresh imported both full
            // texture trees AND both animated FBXs together; Android CI was killed
            // before BuildPlayer (exit 137). Keep the exact same files and formats.
            foreach(string shot in Shots){
                string src=Input+"/"+shot,dst=Destination+"/"+shot;
                string shotKey="", marker="Library/TLBFastCheckpoint/"+shot+".stamp";
                if(checkpoint){
                    shotKey=File.ReadAllText(".tlb-fast-inputs/"+shot+".key").Trim();
                    if(string.IsNullOrEmpty(shotKey))throw new BuildFailedException("Missing shot checkpoint key: "+shot);
                    if(File.Exists(marker)&&File.ReadAllText(marker).Trim()==shotKey&&Load(shot)!=null){
                        try{
                            ValidateGeneratedShot(shot);
                            Debug.Log("TLB OPENING PHASE: "+shot+" checkpoint hit");
                            if(lowMemory)ReleaseEditorImportMemory();
                            continue;
                        }catch(Exception e){
                            Debug.LogWarning("Opening checkpoint rejected: "+shot+" "+e.Message);
                        }
                    }
                    if(File.Exists(marker))File.Delete(marker);
                    AssetDatabase.DeleteAsset(ResourceDir+"/"+ShotName(shot)+".prefab");
                    if(Directory.Exists(dst))AssetDatabase.DeleteAsset(dst);
                    if(File.Exists(stampPath))File.Delete(stampPath);
                }
                Directory.CreateDirectory(dst+"/textures");Directory.CreateDirectory(dst+"/materials");
                Debug.Log("TLB OPENING PHASE: "+shot+" texture import");
                int copied=0;
                foreach(string file in Directory.GetFiles(src+"/textures").OrderBy(p=>p,StringComparer.Ordinal)){
                    File.Copy(file,dst+"/textures/"+Path.GetFileName(file),true);
                    if(lowMemory && ++copied%48==0){
                        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                        ReleaseEditorImportMemory();
                    }
                }
                // Import the textures before FBXs, so large model and texture
                // decoding allocations do not all peak in the same refresh.
                if(lowMemory){
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    ReleaseEditorImportMemory();
                }
                Debug.Log("TLB OPENING PHASE: "+shot+" geometry import");
                File.Copy(src+"/environment.fbx",dst+"/environment.fbx",true);
                File.Copy(src+"/motion.fbx",dst+"/motion.fbx",true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("TLB OPENING PHASE: "+shot+" material/prefab authoring");
                BuildShot(shot);
                AssetDatabase.SaveAssets();
                if(checkpoint){
                    ValidateGeneratedShot(shot);
                    Directory.CreateDirectory(Path.GetDirectoryName(marker));
                    File.WriteAllText(marker,shotKey);
                    Debug.Log("TLB OPENING PHASE: "+shot+" checkpoint saved");
                }
                if(lowMemory)ReleaseEditorImportMemory();
                Debug.Log("TLB OPENING PHASE: "+shot+" complete");
            }
            File.WriteAllText(stampPath,stamp);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ValidateGenerated();
        }

        private static void ReleaseEditorImportMemory()
        {
            // Editor-only; preserve assets referenced from C# while releasing
            // obsolete import intermediates. No runtime texture downsizing.
            EditorUtility.UnloadUnusedAssetsImmediate(true);
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        private static string ShotName(string s)=>s=="room"?"Room":"Drive";
        private static GameObject Load(string s)=>AssetDatabase.LoadAssetAtPath<GameObject>(ResourceDir+"/"+ShotName(s)+".prefab");
        private static Color C(float[] a,float alpha=1)=>new Color(a[0],a[1],a[2],alpha);
        private static Color SurfaceColor(float[] a,float alpha=1){var c=C(a,alpha);if(QualitySettings.activeColorSpace==ColorSpace.Gamma){c=c.gamma;c.a=alpha;}return c;}
        // Authored source maps are 2K/1K. Desktop keeps them at full resolution for
        // the hero PC profile; mobile streams the same set with a 2K ceiling so ASTC
        // blocks stay inside the Galaxy A56 texture budget.
        private const int DesktopTextureLimit=4096, MobileTextureLimit=2048;
        // A real approaching-storm panorama replaces the tinted clear-sky stand-in
        // for the drive shot; the room keeps its authored evening sky.
        private const string StormPanorama="Assets/Environment/External/Opening/approaching_storm_2k.hdr";
        private static Texture2D Texture(string root,string file,bool normal=false,bool packed=false,bool cutout=false,bool linear=false,bool panorama=false)
        {
            if(string.IsNullOrEmpty(file))return null;
            string path=root+"/"+file;
            var imp=AssetImporter.GetAtPath(path) as TextureImporter;
            if(imp==null)throw new BuildFailedException("Missing cinematic texture "+path);
            var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            var android=imp.GetPlatformTextureSettings("Android");
            var standalone=imp.GetPlatformTextureSettings("Standalone");
            string extension=Path.GetExtension(file).ToLowerInvariant();
            // HDR/EXR panoramas and masks are already linear data; forcing sRGB on them
            // washes the district out and breaks the skybox exposure.
            bool srgb=!packed&&!normal&&!linear&&extension!=".hdr"&&extension!=".exr";
            // Radiance/EXR sky data cannot be streamed: on a cold Library the import
            // fails with "Texture could not be created" and the shot is left with no
            // sky at all. It also has no ASTC encoding, so it keeps Automatic format.
            bool sky=extension==".hdr"||extension==".exr";
            bool needs=imp.textureType!=type||imp.sRGBTexture!=srgb||imp.maxTextureSize!=DesktopTextureLimit||
                imp.wrapMode!=(panorama?TextureWrapMode.Clamp:TextureWrapMode.Repeat)||!android.overridden||android.maxTextureSize!=MobileTextureLimit||
                android.format!=TextureImporterFormat.ASTC_6x6||!standalone.overridden||
                standalone.format!=TextureImporterFormat.BC7||standalone.maxTextureSize!=DesktopTextureLimit||
                (sky&&imp.streamingMipmaps)||(cutout&& !imp.mipMapsPreserveCoverage);
            if(needs){
                imp.textureType=type;
                imp.sRGBTexture=srgb;
                imp.maxTextureSize=DesktopTextureLimit;imp.mipmapEnabled=true;imp.anisoLevel=8;imp.streamingMipmaps=!sky;
                imp.wrapMode=panorama?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
                if(panorama){imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=9;}
                if(cutout){imp.mipMapsPreserveCoverage=true;imp.alphaTestReferenceValue=.42f;imp.alphaIsTransparency=true;}
                // Explicit per-platform formats: BC7 keeps smooth gradient and normal
                // detail on the PC hero profile, ASTC 6x6 keeps the same maps inside
                // the Galaxy A56 texture budget without the Automatic-format drift.
                if(!sky){
                    android.overridden=true;android.maxTextureSize=MobileTextureLimit;android.format=TextureImporterFormat.ASTC_6x6;
                    imp.SetPlatformTextureSettings(android);
                    standalone.overridden=true;standalone.maxTextureSize=DesktopTextureLimit;standalone.format=TextureImporterFormat.BC7;
                    imp.SetPlatformTextureSettings(standalone);
                }
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        // 0 = not a plant, 1 = ground cover, 2 = shrub/understorey, 3 = canopy.
        // Labels are matched token by token: substring tests put the sodium lamp on the
        // wind shader because "street" contains "tree".
        private static readonly HashSet<string> RigidTokens=new HashSet<string>{
            "fence","fencing","chain","netting","net","mesh","grill","cloth","flag","awning",
            "glazing","glass","wiper","wipers","cable","cord","wire","litter","debris",
            "trunk","trunks","stump","stumps","root","roots","rock","rocks","boulder","boulders",
            "stone","stones","bark","lamp","post","pole","sign","bench","bin","instrument"};
        private static readonly HashSet<string> GroundTokens=new HashSet<string>{
            "grass","tuft","tufts","clump","clumps","weed","weeds","moss","flower","flowers",
            "dandelion","seedling","clover","fern","ferns"};
        private static readonly HashSet<string> ShrubTokens=new HashSet<string>{
            "shrub","shrubs","bush","bushes","understorey","understory","nettle","periwinkle",
            "ivy","sapling","saplings","hedge","plant","plants"};
        private static readonly HashSet<string> CanopyTokens=new HashSet<string>{
            "leaves","leaf","foliage","frond","fronds","needles","canopy","tree","trees",
            "branch","branches","fir","pine","spruce","conifer","jacaranda","quiver","island"};

        private static int PlantClass(string label)
        {
            var tokens=(label??string.Empty).ToLowerInvariant()
                .Split(new[]{' ','_','-','.','/','\\','(',')','[',']','|',':'},StringSplitOptions.RemoveEmptyEntries);
            if(tokens.Any(t=>RigidTokens.Contains(t)))return 0;
            if(tokens.Any(t=>GroundTokens.Contains(t)))return 1;
            if(tokens.Any(t=>ShrubTokens.Contains(t)))return 2;
            return tokens.Any(t=>CanopyTokens.Contains(t))?3:0;
        }

        private static float ParallaxDepth(string label)
        {
            var name=(label??string.Empty).ToLowerInvariant();
            if(name.Contains("asphalt")||name.Contains("grass")||name.Contains("mud")||name.Contains("terrain"))return .006f;
            if(name.Contains("brick")||name.Contains("stone")||name.Contains("plaster")||name.Contains("concrete")||name.Contains("roof")||name.Contains("tile"))return .034f;
            if(name.Contains("wood")||name.Contains("parquet")||name.Contains("plank")||name.Contains("floor"))return .026f;
            if(name.Contains("metal")||name.Contains("steel")||name.Contains("iron")||name.Contains("rust"))return .018f;
            return .022f;
        }

        private static bool WiperGlass(Surface s)
        {
            if(s.mode!="window"&&s.mode!="transparent")return false;
            string t=((s.id??"")+" "+(s.label??"")).ToLowerInvariant();
            return t.Contains("automotive")||t.Contains("laminated")||t.Contains("windscreen")||t.Contains("windshield");
        }

        private static Material MakeMaterial(string dir,Surface s)
        {
            // Cutout alone is not enough: fences, nets and laundry are cutouts too. The
            // plant class drives both the wind shader and its height envelope, because a
            // 20 cm tuft and a 15 m canopy must flex over their own span.
            int plant=PlantClass(s.label);
            bool foliage=s.mode=="cutout"&&plant>0;
            bool mirror=s.mode=="mirror", wet=s.label=="Wet asphalt scan";
            // Vehicle glazing is glass an articulated wiper actually sweeps, so it
            // runs the same procedural rain as the window: the authored Cycles
            // droplet meshes are sub-millimetre and cannot be shipped.
            bool wiper=WiperGlass(s), window=s.mode=="window"||wiper;
            Shader shader=mirror?Resources.Load<Shader>("OpeningMirror"):Shader.Find(window?"TheLastBell/Cinematic Rain Glass":wet?"TheLastBell/Cinematic Wet Road":foliage?"TheLastBell/Opening Courtyard Foliage":"Standard");
            if(!shader)throw new BuildFailedException("Built-in Standard shader unavailable.");
            var m=new Material(shader){name=s.id,enableInstancing=true};
            m.color=SurfaceColor(s.color,s.alpha);
            if(!window&&!wet&&!mirror){if(!foliage)m.SetFloat("_Metallic",s.metallic);m.SetFloat("_Glossiness",s.smoothness);}
            if(foliage){
                // _WindHeight is the plant's own span in object space: the shader weights
                // sway by vertex height above the pivot, so these values are metres of plant.
                float span=plant==1?.55f:plant==2?1.7f:11f, sway=plant==1?.03f:plant==2?.06f:.12f, rate=plant==1?1.25f:plant==2?.9f:.62f;
                m.SetFloat("_UsePacked",0);m.SetFloat("_Cutoff",.42f);
                m.SetFloat("_WindStrength",sway);m.SetFloat("_WindSpeed",rate);
                m.SetFloat("_WindGround",0f);m.SetFloat("_WindHeight",span);
            }
            if(wiper)
            {
                // Windscreen glass has to stay optically clear: the previous .32 alpha
                // floor turned the pane milky and hid the dashboard. The water layer
                // supplies the opacity, so the glass itself keeps its exported .09.
                m.color=new Color(m.color.r,m.color.g,m.color.b,Mathf.Clamp(m.color.a,.06f,.20f));
                m.SetFloat("_WipeStrength",1f);m.SetFloat("_WiperPeriod",1.8f);
                m.SetFloat("_WipeSpan",.94f);m.SetFloat("_WipeCenter",.50f);
                m.SetFloat("_Haze",.16f);m.SetFloat("_DropDensity",.95f);
            }
            else if(window&&!s.mode.Contains("window"))m.color=new Color(m.color.r,m.color.g,m.color.b,Mathf.Max(m.color.a,.32f));
            var tex=Texture(dir,s.@base,false,false,s.mode=="cutout");if(tex)m.mainTexture=tex;
            tex=Texture(dir,s.normal,true);if(tex){m.SetTexture("_BumpMap",tex);m.EnableKeyword("_NORMALMAP");}
            tex=Texture(dir,s.packed,false,true);if(tex){m.SetTexture("_MetallicGlossMap",tex);if(foliage)m.SetFloat("_UsePacked",1);else if(!wet&&!window){m.SetFloat("_GlossMapScale",1);m.EnableKeyword("_METALLICGLOSSMAP");m.SetTexture("_OcclusionMap",tex);m.SetFloat("_OcclusionStrength",.85f);}}
            if(dir.EndsWith("/drive"))WeatherFinish(m,s,foliage,wet,window,mirror);
            else if(dir.EndsWith("/room")&&!window&&!wet&&!mirror&&!foliage&&s.mode=="opaque")
            {
                string label=(s.label??"").ToLowerInvariant();
                // Keep the real scanned albedo/normal/roughness. Only tame
                // non-metallic indoor surfaces and avoid heavy imported AO.
                if(label.Contains("skin")||label.Contains("face")||label.Contains("hand")||
                    label.Contains("cloth")||label.Contains("denim")||label.Contains("fabric")||
                    label.Contains("jacket")||label.Contains("shirt")||label.Contains("trousers"))
                    WeatherFinish(m,s,false,false,false,false);
                if(label.Contains("plaster")||label.Contains("wood")||label.Contains("walnut")||
                    label.Contains("parquet")||label.Contains("paper")||label.Contains("leather"))
                {
                    m.SetFloat("_Metallic",0f);
                    m.SetFloat("_GlossMapScale",.60f);
                    m.SetFloat("_Glossiness",Mathf.Min(s.smoothness,.40f));
                    m.SetFloat("_OcclusionStrength",.48f);
                    m.SetFloat("_BumpScale",.80f);
                }
            }
            if(!window&&!wet&&!mirror&&!foliage&&!string.IsNullOrEmpty(s.height)){
                var height=Texture(dir,s.height,false,true);
                if(height){m.SetTexture("_ParallaxMap",height);m.SetFloat("_Parallax",ParallaxDepth(s.label));m.EnableKeyword("_PARALLAXMAP");}
            }
            if(!window&&!wet&&!mirror&&s.emissionStrength>.001f)
            {
                m.SetColor("_EmissionColor",SurfaceColor(s.emission)*s.emissionStrength);
                m.EnableKeyword("_EMISSION");
                // Without this flag DynamicGI.SetEmissive silently ignores the
                // surface, so the practicals would cast no indirect bounce.
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if(s.mode=="transparent"){
                m.SetOverrideTag("RenderType","Transparent");m.SetFloat("_Mode",2);
                m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite",0);m.EnableKeyword("_ALPHABLEND_ON");m.renderQueue=3000;
            }else if(s.mode=="cutout"&&!foliage){
                m.SetOverrideTag("RenderType","TransparentCutout");m.SetFloat("_Mode",1);
                m.SetFloat("_Cutoff",.42f);m.SetInt("_SrcBlend",(int)BlendMode.One);m.SetInt("_DstBlend",(int)BlendMode.Zero);
                m.SetInt("_ZWrite",1);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;
            }
            AssetDatabase.CreateAsset(m,dir+"/materials/"+s.id+".mat");
            return m;
        }
        // The whole street sits under one downpour and one sky. Dried-out imports
        // were the reason the road rendered as a flat grey ribbon: without a water
        // film every paved surface kept its dry roughness, so neither the
        // environment probe nor the screen-space march had anything to reflect.
        // Skin and cloth needed the opposite treatment, because a Standard shader
        // with an imported gloss map made hands look like wet rubber.
        private static void WeatherFinish(Material m,Surface s,bool foliage,bool wet,bool window,bool mirror)
        {
            if(foliage||wet||window||mirror||s.mode=="transparent"||s.mode=="cutout")return;
            string label=(s.label??"").ToLowerInvariant(),id=(s.id??"").ToLowerInvariant();
            bool skin=label.Contains("skin")||id.Contains("skin")||label.Contains("hand")||label.Contains("face");
            bool cloth=label.Contains("cloth")||label.Contains("denim")||label.Contains("fabric")
                ||label.Contains("shirt")||label.Contains("sleeve")||label.Contains("jacket")||label.Contains("trousers");
            if(skin)
            {
                // Skin is a dielectric with a broad, soft lobe and almost no broad
                // specular: metallic 0, mid gloss, and a restrained normal so the
                // painted veins stop reading as moulded plastic.
                m.SetFloat("_Metallic",0f);
                m.SetFloat("_Glossiness",.34f);
                m.DisableKeyword("_METALLICGLOSSMAP");
                m.SetFloat("_GlossMapScale",.40f);
                m.SetFloat("_BumpScale",.62f);
                var sc=m.color;
                m.color=new Color(Mathf.Min(1f,sc.r*1.06f),sc.g,sc.b*.95f,sc.a);
                return;
            }
            if(cloth)
            {
                // Weave scatters instead of reflecting: kill the plastic sheen the
                // imported gloss channel gave denim and corduroy.
                m.SetFloat("_Metallic",0f);
                m.SetFloat("_Glossiness",.16f);
                m.DisableKeyword("_METALLICGLOSSMAP");
                m.SetFloat("_GlossMapScale",.22f);
                m.SetFloat("_BumpScale",1.0f);
                return;
            }
            // Preserve the authored material response; rain must not lacquer every surface.
            bool paint=label.Contains("sedan source paint");
            bool cabin=label.Contains("dash")||label.Contains("cabin")||label.Contains("rubber")||
                label.Contains("sedan source interior")||label.Contains("sedan source black")||label.Contains("leather")||
                label.Contains("roof lining");
            if(paint||cabin)
            {
                m.DisableKeyword("_METALLICGLOSSMAP");
                m.SetFloat("_Metallic",paint?.24f:0f);
                m.SetFloat("_Glossiness",paint?.48f:.18f);
                m.SetFloat("_BumpScale",.55f);
                if(paint) { m.mainTexture=null; m.color=new Color(.055f,.057f,.061f,1f); }
                return;
            }
            m.SetFloat("_Metallic",Mathf.Clamp01(s.metallic));
            m.SetFloat("_Glossiness",Mathf.Clamp01(s.smoothness+.035f));
            m.SetFloat("_GlossMapScale",.88f);
        }

        private static GameObject ImportModel(string path,bool motion,Dictionary<string,Material> materials)
        {
            var imp=AssetImporter.GetAtPath(path) as ModelImporter;
            if(imp==null)throw new BuildFailedException("No FBX importer for "+path);
            imp.animationType=motion?ModelImporterAnimationType.Legacy:ModelImporterAnimationType.None;
            imp.importAnimation=motion;imp.importCameras=false;imp.importLights=false;imp.preserveHierarchy=true;
            imp.optimizeGameObjects=false;imp.isReadable=false;
            imp.meshCompression=ModelImporterMeshCompression.Off;
            imp.importNormals=ModelImporterNormals.Import;imp.importTangents=ModelImporterTangents.CalculateMikk;
            imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            foreach(var pair in materials)imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),pair.Key),pair.Value);
            imp.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!model)throw new BuildFailedException("Invalid 3D model "+path);
            return model;
        }
        private static Transform Marker(GameObject root,string name)=>root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name)
            ?? throw new BuildFailedException("Missing motion marker "+name);

        private static void BuildShot(string name)
        {
            string dir=Destination+"/"+name;
            var data=JsonUtility.FromJson<Manifest>(File.ReadAllText(Input+"/"+name+"/manifest.json"));
            if(data==null||data.version!=2||data.bones<60||data.staticRenderers<1||data.dynamicRenderers<1)
                throw new BuildFailedException("Invalid opening manifest "+name);
            var mats=new Dictionary<string,Material>();
            bool lowMemory=Application.isBatchMode && EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android;
            foreach(var surface in data.materialList){
                mats.Add(surface.id,MakeMaterial(dir,surface));
                if(lowMemory && mats.Count%32==0){
                    AssetDatabase.SaveAssets();
                    ReleaseEditorImportMemory();
                    Debug.Log("TLB OPENING PHASE: "+name+" materials "+mats.Count+"/"+data.materialList.Length);
                }
            }
            // A dense street must actually reach the wind shader. If the plant classifier
            // misses every canopy and ground-cover surface, the trees silently fall back to
            // Standard and the whole street reads as painted statues.
            if(name=="drive"){
                var classes=data.materialList.Where(s=>s.mode=="cutout").GroupBy(s=>PlantClass(s.label)).ToDictionary(g=>g.Key,g=>g.Count());
                if(!classes.ContainsKey(1)||!classes.ContainsKey(3))
                    throw new BuildFailedException("Drive shot has no wind-animated vegetation: "+string.Join(" | ",
                        data.materialList.Where(s=>s.mode=="cutout").Select(s=>s.label).Distinct().Take(40)));
            }
            var surfaces=data.materialList.ToDictionary(s=>s.id);
            var env=ImportModel(dir+"/environment.fbx",false,mats);
            var model=ImportModel(dir+"/motion.fbx",true,mats);
            var clip=AssetDatabase.LoadAllAssetsAtPath(dir+"/motion.fbx").OfType<AnimationClip>()
                .Where(c=>!c.name.StartsWith("__preview__",StringComparison.Ordinal)).OrderByDescending(c=>c.length).FirstOrDefault();
            if(!clip||!clip.legacy||clip.length<data.duration-.25f)
                throw new BuildFailedException("Missing/truncated legacy motion clip: "+name+" "+(clip?clip.length:0));
            GameObject root=new GameObject("Opening_"+ShotName(name));
            try{
                var environment=UnityEngine.Object.Instantiate(env,root.transform,false);environment.name="Environment";
                ValidateEnvironment(environment,data);
                var motion=UnityEngine.Object.Instantiate(model,root.transform,false);motion.name="Motion";
                foreach(var a in motion.GetComponentsInChildren<Animation>(true)){a.playAutomatically=false;a.enabled=false;}
                foreach(var a in motion.GetComponentsInChildren<Animator>(true))a.enabled=false;
                var shot=root.AddComponent<RealtimeOpeningShot>();
                if(name=="drive")
                    shot.arrivalSky=AssetDatabase.LoadAssetAtPath<Material>(Chapter1EnvironmentBuilder.MAT_DIR+"/Mat_Skybox_Opening_Overcast.mat");
                shot.clip=clip;shot.motion=motion;shot.duration=data.duration;shot.verticalFov=data.fov;shot.driving=name=="drive";
                shot.cameraOrigin=Marker(motion,"TLB_CAM_O");shot.cameraForward=Marker(motion,"TLB_CAM_F");shot.cameraUp=Marker(motion,"TLB_CAM_U");
                var rain=new List<RealtimeOpeningShot.RainBinding>();
                var weatherMaterials=new HashSet<Material>();
                var mirrors=new HashSet<Material>();
                foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++){
                        if(!slots[i] || !mats.TryGetValue(slots[i].name,out var material))
                            throw new BuildFailedException("Unmapped opening material on "+renderer.name+": "+(slots[i]?slots[i].name:"null"));
                        slots[i]=material;
                        var surface=surfaces[material.name];
                        if(surface.mode=="mirror")mirrors.Add(material);
                        if(surface.mode=="window"||WiperGlass(surface)||surface.label=="Wet asphalt scan")weatherMaterials.Add(material);
                        if(surface.rainBand>=0)rain.Add(new RealtimeOpeningShot.RainBinding{renderer=renderer,slot=i,band=surface.rainBand,color=material.color});
                    }
                    renderer.sharedMaterials=slots;
                    if(name=="room"){
                        // The generated opening is not part of the gameplay lightmap/probe
                        // volume. Use the room's explicit ambient/environment field instead.
                        renderer.lightProbeUsage=LightProbeUsage.Off;
                        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                    }
                    if(slots.All(m=>surfaces[m.name].mode=="transparent"||surfaces[m.name].mode=="window"))renderer.shadowCastingMode=ShadowCastingMode.Off;
                    if(renderer is SkinnedMeshRenderer skin)skin.updateWhenOffscreen=true;
                }
                shot.mirrorMaterials=mirrors.ToArray();
                int reflectionLayer=LayerMask.NameToLayer("OpeningReflection");
                if(name=="drive"&&(reflectionLayer<0||mirrors.Count==0))throw new BuildFailedException("Missing live mirror material/layer");
                if(name=="drive")foreach(var r in environment.GetComponentsInChildren<Renderer>(true))r.gameObject.layer=reflectionLayer;
                shot.rain=rain.ToArray();shot.weatherMaterials=weatherMaterials.ToArray();
                shot.district=environment.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.StartsWith("District_")).ToArray();
                Shader foliageShader=Shader.Find("TheLastBell/Opening Courtyard Foliage");
                shot.vegetation=environment.GetComponentsInChildren<Renderer>(true).Where(r=>
                    r.name.Contains("broadleaf")||r.name.Contains("Distant trees")||r.name.Contains("grass clump")||
                    r.sharedMaterials.Any(m=>m&&m.shader==foliageShader)).ToArray();
                var lights=new List<RealtimeOpeningShot.LightBinding>();
                foreach(var l in data.lightList){
                    var obj=new GameObject(l.name);obj.transform.SetParent(root.transform,false);
                    var light=obj.AddComponent<Light>();
                    light.type=l.directional?LightType.Directional:l.spot?LightType.Spot:LightType.Point;light.color=C(l.color);
                    if(l.spot){light.spotAngle=l.spotAngle;light.innerSpotAngle=l.spotAngle*.68f;}
                    light.intensity=l.intensity;light.range=l.range;light.shadows=l.shadow?LightShadows.Soft:LightShadows.None;
                    light.shadowBias=name=="room"?.018f:.025f;light.shadowNormalBias=name=="room"?.08f:.13f;
                    if(name=="room"&&l.shadow)light.shadowStrength=.72f;
                    light.renderMode=(l.shadow||name=="room")?LightRenderMode.ForcePixel:LightRenderMode.Auto;
                    lights.Add(new RealtimeOpeningShot.LightBinding{light=light,origin=Marker(motion,l.prefix+"_O"),
                        forward=Marker(motion,l.prefix+"_F"),up=Marker(motion,l.prefix+"_U"),intensity=l.intensity,flash=l.flash,street=l.street});
                }
                shot.lights=lights.ToArray();
                if(!string.IsNullOrEmpty(data.sky)){
                    var shader=Shader.Find("Skybox/Panoramic");
                    if(!shader)throw new BuildFailedException("Missing sky shader");
                    var sky=new Material(shader){name="OpeningSky"};
                    // A 2:1 Poly Haven panorama must be sampled as latitude-longitude.
                    // Leaving the layout implicit made Unity take the spheremap path and
                    // smeared the sky into radial streaks converging on the view axis.
                    // A latitude-longitude panorama must clamp vertically; Repeat
                    // wraps the poles and reads as a torn sky at the zenith.
                    // The exported drive panorama is a clear evening "puresky" that had to
                    // be tinted down to a flat grey wash to stand in for rain. A real
                    // approaching-storm panorama replaces it for the drive only: genuine
                    // cloud structure and a warm break on the horizon, which is what the
                    // wet road mirrors and what separates sky from street value.
                    bool storm=(data.shot=="drive");
                    // The storm panorama is imported through a generated copy rather
                    // than straight from Assets/Environment: a re-serialised Radiance
                    // .meta makes the editor report "Texture could not be created", and
                    // the copy goes through the exact importer settings that are proven
                    // to decode sky data on a cold Library.
                    // A silent fallback here shipped the exact flat grey wash this asset
                    // replaced, so a failed import must stop the build instead.
                    string stormPath=null;
                    Texture2D skyTexture;
                    if(storm){
                        stormPath=dir+"/textures/StormPanorama.hdr";
                        File.Copy(StormPanorama,stormPath,true);
                        AssetDatabase.ImportAsset(stormPath,ImportAssetOptions.ForceSynchronousImport);
                        skyTexture=Texture(dir,"textures/StormPanorama.hdr",false,false,false,true,true);
                        if(!skyTexture)throw new BuildFailedException("Missing storm panorama: "+StormPanorama);
                    }else{
                        skyTexture=Texture(dir,data.sky,false,false,false,true,true);
                    }
                    sky.SetTexture("_MainTex",skyTexture);
                    sky.SetFloat("_Mapping",1f);sky.SetFloat("_ImageType",0f);
                    sky.SetFloat("_Rotation",0f);
                    if(sky.HasProperty("_Tint"))sky.SetColor("_Tint",storm?new Color(.82f,.86f,.95f,1f):new Color(.78f,.82f,.90f,1f));
                    if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",storm?.60f:.65f);
                    AssetDatabase.CreateAsset(sky,dir+"/materials/Sky.mat");shot.sky=sky;
                    string reflectionPath=dir+"/textures/Reflection"+Path.GetExtension(data.sky);
                    File.Copy(storm?stormPath:dir+"/"+data.sky,reflectionPath,true);
                    AssetDatabase.ImportAsset(reflectionPath,ImportAssetOptions.ForceSynchronousImport);
                    var reflectionImporter=(TextureImporter)AssetImporter.GetAtPath(reflectionPath);
                    reflectionImporter.textureShape=TextureImporterShape.TextureCube;
                    reflectionImporter.generateCubemap=TextureImporterGenerateCubemap.AutoCubemap;
                    reflectionImporter.sRGBTexture=false;
                    reflectionImporter.mipmapEnabled=true;reflectionImporter.maxTextureSize=DesktopTextureLimit;
                    reflectionImporter.streamingMipmaps=false;
                    // HDR cubemaps band badly under BC6H/BC7 at 512px, which is what
                    // made the reflected sky look smeared on the wet road.
                    reflectionImporter.textureCompression=TextureImporterCompression.Uncompressed;
                    reflectionImporter.SaveAndReimport();
                    shot.reflection=AssetDatabase.LoadAssetAtPath<Cubemap>(reflectionPath);
                    if(!shot.reflection)throw new BuildFailedException("Cinematic reflection cubemap import failed");
                    // Bind the generated cubemap to the shader's cube slot as well, so the sky
                    // stays correct even if the material ever falls back to the cubemap path.
                    sky.SetTexture("_Tex",shot.reflection);
                    EditorUtility.SetDirty(sky);
                }
                if(name=="room"){
                    shot.cordStart=Marker(motion,"TLB_CORD_START");shot.cordEnd=Marker(motion,"TLB_CORD_END");
                    var cordObj=new GameObject("LiveTelephoneCord");cordObj.transform.SetParent(root.transform,false);
                    shot.cord=cordObj.AddComponent<LineRenderer>();shot.cord.useWorldSpace=true;
                    shot.cord.widthMultiplier=.008f;shot.cord.numCapVertices=2;shot.cord.numCornerVertices=1;
                    var cordMat=new Material(Shader.Find("Standard")){name="TelephoneCord",color=new Color(.025f,.022f,.021f)};
                    AssetDatabase.CreateAsset(cordMat,dir+"/materials/TelephoneCord.mat");shot.cord.sharedMaterial=cordMat;
                }
                ValidateShot(shot,name);
                if(!PrefabUtility.SaveAsPrefabAsset(root,ResourceDir+"/"+ShotName(name)+".prefab"))
                    throw new BuildFailedException("Opening prefab save failed: "+name);
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }

        private static void ValidateEnvironment(GameObject environment,Manifest data)
        {
            if(data.version!=2||data.staticChecks==null||data.staticChecks.Length!=data.staticRenderers||data.geometryMaxError>.0121f)
                throw new BuildFailedException("Missing source geometry parity checks: "+data.shot);
            Vector3 o=Marker(environment,"TLB_STATIC_O").position;
            Vector3 x=Marker(environment,"TLB_STATIC_X").position-o,y=Marker(environment,"TLB_STATIC_Y").position-o,z=Marker(environment,"TLB_STATIC_Z").position-o;
            if(Mathf.Abs(x.magnitude-1)>.005f||Mathf.Abs(y.magnitude-1)>.005f||Mathf.Abs(z.magnitude-1)>.005f||
                Mathf.Abs(Vector3.Dot(x,y))>.005f||Mathf.Abs(Vector3.Dot(x,z))>.005f||Mathf.Abs(Vector3.Dot(y,z))>.005f)
                throw new BuildFailedException("Invalid environment FBX metre/axis basis "+data.shot);
            var renderers=environment.GetComponentsInChildren<MeshRenderer>(true);
            if(renderers.Length!=data.staticChecks.Length)throw new BuildFailedException("Static FBX renderer count mismatch "+data.shot);
            var byName=renderers.ToDictionary(r=>r.name);
            var vertices=new List<Vector3>();
            float worst=0;
            foreach(var c in data.staticChecks){
                if(!byName.TryGetValue(c.name,out var renderer))throw new BuildFailedException("Missing static FBX mesh "+c.name);
                var filter=renderer.GetComponent<MeshFilter>();
                var mesh=filter?filter.sharedMesh:null;
                if(!mesh)throw new BuildFailedException("Missing static FBX mesh data "+c.name);
                long indices=0;for(int i=0;i<mesh.subMeshCount;i++)indices+=mesh.GetIndexCount(i);
                // Unity may discard a few degenerate source triangles; never permit added topology.
                if(indices%3!=0||indices>3L*c.triangles||c.triangles-indices/3>Math.Max(2,c.triangles/200))throw new BuildFailedException($"FBX topology mismatch: {c.name}: {indices/3} vs {c.triangles}");
                var expected=new Bounds(o+x*c.lo[0]+y*c.lo[1]+z*c.lo[2],Vector3.zero);
                for(int i=0;i<8;i++)expected.Encapsulate(o+x*((i&1)!=0?c.hi[0]:c.lo[0])+y*((i&2)!=0?c.hi[1]:c.lo[1])+z*((i&4)!=0?c.hi[2]:c.lo[2]));
                // Measure the imported surface itself, the same tight world-space
                // extent the manifest records; a transformed local box is larger.
                mesh.GetVertices(vertices);
                var matrix=renderer.localToWorldMatrix;
                Vector3 lo=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);
                Vector3 hi=new Vector3(float.MinValue,float.MinValue,float.MinValue);
                for(int i=0;i<vertices.Count;i++){
                    Vector3 p=matrix.MultiplyPoint3x4(vertices[i]);
                    lo=new Vector3(Mathf.Min(lo.x,p.x),Mathf.Min(lo.y,p.y),Mathf.Min(lo.z,p.z));
                    hi=new Vector3(Mathf.Max(hi.x,p.x),Mathf.Max(hi.y,p.y),Mathf.Max(hi.z,p.z));
                }
                float d=Mathf.Max(Vector3.Distance(expected.min,lo),Vector3.Distance(expected.max,hi));
                worst=Mathf.Max(worst,d);
                if(d>.04f+expected.center.magnitude*.0002f)
                    throw new BuildFailedException($"Static FBX bounds mismatch {c.name}: {d:F3}m (expected {expected.min}-{expected.max}, imported {lo}-{hi})");
            }
            Debug.Log($"[RealtimeOpening] {data.shot}: {renderers.Length} static mesh bounds/topology checks passed; worst {worst:F4}m.");
        }

        private static void ValidateShot(RealtimeOpeningShot shot,string name)
        {
            if(!shot||!shot.clip||!shot.motion||!shot.cameraOrigin||!shot.cameraForward||!shot.cameraUp||
                shot.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length==0||shot.weatherMaterials==null||shot.weatherMaterials.Length==0||(name=="drive"&&!shot.reflection))
                throw new BuildFailedException("Opening skin/clip/camera missing: "+name);
            shot.SampleAuthoredPose(0);
            Vector3 start=shot.cameraOrigin.position;
            var finger=shot.motion.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.EndsWith("RightHandMiddle2",StringComparison.Ordinal));
            if(!finger)throw new BuildFailedException("Original character finger skeleton missing: "+name);
            Quaternion grip=finger.localRotation;
            float delta=0, movement=0;
            Vector3 initialReceiver=shot.cordEnd?shot.cordEnd.position:Vector3.zero;
            float receiverMovement=0;
            foreach(float t in new[]{.6f,1.2f,3f,6f,12f,18f,25f,shot.duration-.1f}){
                shot.SampleAuthoredPose(t);
                movement=Mathf.Max(movement,Vector3.Distance(start,shot.cameraOrigin.position));
                delta=Mathf.Max(delta,Quaternion.Angle(grip,finger.localRotation));
                if(shot.cordEnd)receiverMovement=Mathf.Max(receiverMovement,Vector3.Distance(initialReceiver,shot.cordEnd.position));
                if((shot.cameraForward.position-shot.cameraOrigin.position).sqrMagnitude<.0001f)
                    throw new BuildFailedException("Collapsed camera basis "+name);
            }
            shot.SampleAuthoredPose(0);
            // Procedural windshield rain replaces sub-millimetre Cycles droplet meshes.
            // Require the real renderer-bound material and runtime timeline binding.
            bool hasWiperGlass = shot.weatherMaterials.Any(m=>m && m.shader &&
                m.shader.name=="TheLastBell/Cinematic Rain Glass" &&
                m.HasProperty("_RainTime") && m.HasProperty("_WipeStrength") &&
                m.HasProperty("_WiperPeriod") && m.GetFloat("_WipeStrength")>.9f &&
                m.GetFloat("_WiperPeriod")>0f &&
                shot.GetComponentsInChildren<Renderer>(true).Any(r=>r.sharedMaterials.Contains(m)));
            if(name=="drive"&&!hasWiperGlass)
                throw new BuildFailedException("Drive windshield missing animated rain glass / wiper timeline binding");
            if(delta<1 || (name=="room"&&(movement>.03f||receiverMovement<.1f)) || (name=="drive"&&movement<250))
                throw new BuildFailedException($"Opening motion invalid: {name}; travel={movement:F3}, finger={delta:F3}, receiver={receiverMovement:F3}, rain={shot.rain.Length}");
            ValidateSurfaceFidelity(shot,name);
            Debug.Log($"[RealtimeOpening] {name}: clip {shot.clip.length:F2}s / authored {shot.duration:F2}s, camera travel {movement:F2}m, finger rotation {delta:F1}deg, receiver travel {receiverMovement:F2}m, legacy rain bindings {shot.rain.Length}, procedural wiper glass={hasWiperGlass}");
        }

        // Guards the two defects that flattened the drive: a panorama sampled as a
        // spheremap, and environment maps silently downsampled to 512/256px.
        private static void ValidateSurfaceFidelity(RealtimeOpeningShot shot,string name)
        {
            if(name!="drive")return;
            if(!shot.sky)throw new BuildFailedException("Drive skybox material is missing");
            if(Mathf.Abs(shot.sky.GetFloat("_Mapping")-1f)>.001f||Mathf.Abs(shot.sky.GetFloat("_ImageType"))>.001f)
                throw new BuildFailedException("Drive skybox does not sample the panorama as latitude-longitude");
            var skyTexture=shot.sky.mainTexture as Texture2D;
            var skyImporter=skyTexture?AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(skyTexture)) as TextureImporter:null;
            if(!skyImporter||skyImporter.maxTextureSize<DesktopTextureLimit)
                throw new BuildFailedException("Sky panorama is imported below the authored resolution");
            if(skyImporter.streamingMipmaps)
                throw new BuildFailedException("Sky panorama is imported with streaming mipmaps, which fails on a cold Library");
            var checkedPaths=new HashSet<string>();
            int downsampled=0,uncompressed=0;
            foreach(var renderer in shot.district){
                if(!renderer)continue;
                foreach(var material in renderer.sharedMaterials){
                    var texture=material?material.mainTexture as Texture2D:null;
                    if(!texture)continue;
                    string path=AssetDatabase.GetAssetPath(texture);
                    if(!checkedPaths.Add(path))continue;
                    var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                    if(importer!=null&&importer.maxTextureSize<DesktopTextureLimit)downsampled++;
                    if(importer!=null&&importer.GetPlatformTextureSettings("Standalone").format!=TextureImporterFormat.BC7)uncompressed++;
                    if(importer!=null&&importer.GetPlatformTextureSettings("Android").format!=TextureImporterFormat.ASTC_6x6)uncompressed++;
                }
            }
            if(checkedPaths.Count==0)throw new BuildFailedException("Drive district renderers carry no imported surface textures");
            if(downsampled>0)throw new BuildFailedException($"{downsampled}/{checkedPaths.Count} district surface textures are imported below {DesktopTextureLimit}px");
            // Every map this builder imports is forced to BC7/ASTC above; anything still
            // off is a project texture imported by another system, so it is reported
            // rather than allowed to abort the whole build.
            if(uncompressed>0)Debug.LogWarning($"[RealtimeOpening] {uncompressed} district surface overrides are not BC7/ASTC (imported outside this builder)");
            Debug.Log($"[RealtimeOpening] drive surface fidelity: {checkedPaths.Count} district textures at {DesktopTextureLimit}px, {uncompressed} outside BC7/ASTC, panorama sampled as latitude-longitude");
        }

        // Deterministic editor evidence. Never use these samples for a device FPS claim.
        private static void CaptureSequence(RealtimeOpeningShot shot,Camera camera,string sequence,float start)
        {
            string folder="Logs/OpeningReview/"+sequence;
            Directory.CreateDirectory(folder);
            var oldTarget=camera.targetTexture;
            var oldActive=RenderTexture.active;
            // The player renders the shot with MSAA on; a single-sample capture
            // render target would show aliasing the shipped frame does not have.
            var target=RenderTexture.GetTemporary(768,432,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,Mathf.Max(1,QualitySettings.antiAliasing));
            var pixels=new Texture2D(768,432,TextureFormat.RGB24,false);
            try{
                camera.targetTexture=target;
                for(int i=0;i<30;i++){
                    shot.Sample(start+i*.1f);
                    camera.Render();
                    RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,768,432),0,0);
                    pixels.Apply();
                    File.WriteAllBytes($"{folder}/{i:D3}.jpg",pixels.EncodeToJPG(92));
                }
            }finally{
                camera.targetTexture=oldTarget;
                RenderTexture.active=oldActive;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }

        // Actual Unity frames, if a graphics-enabled editor is available. A
        // headless Unity import validates motion but must not claim images.
        // Set when a captured frame has no variation at all. A flat frame means
        // Unity's error shader or an empty blit filled the buffer, and publishing
        // that as a screenshot would misreport the visual state of the build.
        public static string CaptureProblem;

        // Exposure evidence for the capture log: a frame that never varied is a
        // flat buffer, and min == max says so without opening the PNG.
        private static string FrameStats(Texture2D tex)
        {
            var pixels=tex.GetPixels32();
            const int step=7;
            double sum=0;double min=1,max=0;long count=0;long black=0,white=0;
            for(int i=0;i<pixels.Length;i+=step)
            {
                var p=pixels[i];
                double l=(.2126*p.r+.7152*p.g+.0722*p.b)/255.0;
                sum+=l;count++;
                if(l<.02)black++;
                if(l>.98)white++;
                if(l<min)min=l;
                if(l>max)max=l;
            }
            if(count==0)return "stats unavailable";
            if(max-min<.004)CaptureProblem="captured frame "+tex.width+"x"+tex.height+" is a single colour (Unity error shader or empty blit)";
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "mean {0:F3} min {1:F3} max {2:F3} dark {3:F1}% clipped {4:F1}%",
                sum/count,min,max,100.0*black/count,100.0*white/count);
        }

        public static void CaptureFrames(Camera camera,System.Text.StringBuilder log,string onlyShot=null)
        {
            CaptureProblem=null;
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null||!camera){
                log.AppendLine("  Realtime opening screenshots skipped: no graphics device/camera.");return;
            }
            Directory.CreateDirectory("Logs/Screenshots");
            Vector3 originalPosition=camera.transform.position;
            Quaternion originalRotation=camera.transform.rotation;
            var originalTarget=camera.targetTexture;
            var previousActive=RenderTexture.active;
            var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
            // Match the shipped MSAA level so the published stills are the frames the
            // player actually produces, not a harder-aliased version of them.
            rt.antiAliasing=Mathf.Max(1,QualitySettings.antiAliasing);
            var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try{
                camera.targetTexture=rt;
                foreach(string name in (onlyShot==null?Shots:new[]{onlyShot})){
                    GameObject instance=UnityEngine.Object.Instantiate(Load(name));
                    var shot=instance.GetComponent<RealtimeOpeningShot>();
                    try{
                        shot.Begin(camera,false,false);
                        if(System.Environment.GetCommandLineArgs().Contains("-tlbOpeningReview")){
                            if(name=="room")CaptureSequence(shot,camera,"Telephone",.7f);
                            else{
                                CaptureSequence(shot,camera,"Drive",.1f);
                                CaptureSequence(shot,camera,"Arrival",26.9f);
                            }
                        }
                        float[] times=name=="room"?new[]{.4f,1f,6f,13f,21.8f}:new[]{1f,5f,10f,15f,20f,23.6f,27f,29.9f};
                        foreach(float time in times){
                            shot.Sample(time);if(name=="room")RenderTexture.active=null;
                            camera.Render();RenderTexture.active=rt;
                            tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();
                            string path=$"Logs/Screenshots/RealtimeOpening_{name}_{Mathf.RoundToInt(time*30):D4}.png";
                            File.WriteAllBytes(path,tex.EncodeToPNG());
                            log.AppendLine("  Unity opening frame: "+path+"  "+FrameStats(tex));
                        }
                    }finally{shot.End();UnityEngine.Object.DestroyImmediate(instance);}
                    // Also capture the real mobile-scoped lighting/vegetation path.
                    instance=UnityEngine.Object.Instantiate(Load(name));
                    shot=instance.GetComponent<RealtimeOpeningShot>();
                    try{
                        shot.Begin(camera,false,true);shot.Sample(name=="room"?13f:1f);
                        if(name=="room")RenderTexture.active=null;
                        camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();
                        string path=$"Logs/Screenshots/RealtimeOpening_{name}_mobile.png";
                        File.WriteAllBytes(path,tex.EncodeToPNG());
                        log.AppendLine("  Unity mobile-profile opening frame: "+path+"  "+FrameStats(tex));
                    }finally{shot.End();UnityEngine.Object.DestroyImmediate(instance);}
                }
            }finally{
                camera.targetTexture=originalTarget;camera.transform.SetPositionAndRotation(originalPosition,originalRotation);
                RenderTexture.active=previousActive;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        // Visual-only CI: the same generated room prefab and runtime camera as the player.
        // No BuildPlayer, no drive prefab import, no saved gameplay scene mutation.
        public static void CaptureRoomReviewBatch()
        {
            try
            {
                var args=Environment.GetCommandLineArgs();
                int index=Array.IndexOf(args,"-tlbRoomReviewSha");
                if(index<0||index+1>=args.Length||args[index+1].Length!=40)
                    throw new BuildFailedException("Missing room review source SHA");
                string marker="Logs/RoomReview/success.sha";
                if(File.Exists(marker))File.Delete(marker);
                if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                    throw new BuildFailedException("Room review needs a real graphics device");
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                    UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                    UnityEditor.SceneManagement.NewSceneMode.Single);
                string src=Input+"/room",dst=Destination+"/room";
                AssetDatabase.DeleteAsset(ResourceDir+"/Room.prefab");
                if(Directory.Exists(dst))AssetDatabase.DeleteAsset(dst);
                Directory.CreateDirectory(ResourceDir);
                Directory.CreateDirectory(dst+"/textures");
                Directory.CreateDirectory(dst+"/materials");
                foreach(string file in Directory.GetFiles(src+"/textures"))
                    File.Copy(file,dst+"/textures/"+Path.GetFileName(file),true);
                File.Copy(src+"/environment.fbx",dst+"/environment.fbx",true);
                File.Copy(src+"/motion.fbx",dst+"/motion.fbx",true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                BuildShot("room");
                AssetDatabase.SaveAssets();
                ValidateGeneratedShot("room");
                var camera=new GameObject("Room review camera").AddComponent<Camera>();
                var log=new System.Text.StringBuilder();
                CaptureFrames(camera,log,"room");
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                Directory.CreateDirectory("Logs/RoomReview");
                File.WriteAllText("Logs/RoomReview/capture.log",log.ToString());
                if(!string.IsNullOrEmpty(CaptureProblem))throw new BuildFailedException(CaptureProblem);
                foreach(string frame in new[]{"0012","0030","0180","0390","0654","mobile"})
                    if(!File.Exists("Logs/Screenshots/RealtimeOpening_room_"+frame+".png"))
                        throw new BuildFailedException("Missing room frame "+frame);
                File.WriteAllText(marker,args[index+1]);
                EditorApplication.Exit(0);
            }
            catch(Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }

        private static void ValidateGeneratedShot(string name)
        {
            var prefab=Load(name);
            if(!prefab)throw new BuildFailedException("Mandatory realtime opening prefab not generated: "+name);
            var instance=UnityEngine.Object.Instantiate(prefab);
            try{ValidateEnvironment(instance.transform.Find("Environment").gameObject,JsonUtility.FromJson<Manifest>(File.ReadAllText(Input+"/"+name+"/manifest.json")));ValidateShot(instance.GetComponent<RealtimeOpeningShot>(),name);}
            finally{UnityEngine.Object.DestroyImmediate(instance);}
        }

        public static void ValidateGenerated()
        {
            foreach(string name in Shots){
                ValidateGeneratedShot(name);
                if(Application.isBatchMode && EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android)
                    ReleaseEditorImportMemory();
            }
        }
    }

    internal sealed class RealtimeOpeningBuildGate : IPreprocessBuildWithReport
    {
        public int callbackOrder=>-100;
        public void OnPreprocessBuild(BuildReport report)
        {
            // The menu/courtyard-only Linux QA players do not include this scene.
            if((report.summary.platform==BuildTarget.Android||report.summary.platform==BuildTarget.StandaloneWindows64)&&
                EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path.EndsWith("/OpeningCinematic.unity",StringComparison.Ordinal)))
                RealtimeOpeningBuilder.ValidateGenerated();
        }
    }
}
