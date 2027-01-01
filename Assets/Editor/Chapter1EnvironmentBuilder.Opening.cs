using System;
using TheLastBell.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string OpeningAssets = "Assets/Environment/External/Opening/";
        // The sky panorama keeps its authored 2K pixels; the ceiling only has to
        // exceed the source so no importer pass can silently halve it.
        private const int OpeningSkyLimit = 4096;
        private const string OpeningWeathering = "Weathering/";
        private const float OpeningWallFace = -.25f;
        internal static readonly Vector3 OpeningSpawn = new Vector3(0f,.02f,-15.02f);
        internal static readonly Vector3 OpeningSedan = new Vector3(10.6f,0f,-20.4f);
        private const string RainClip = "Assets/Audio/Chapter1/Amb_RainOnPavement_CC0.ogg";

        private static T OpeningAsset<T>(string file) where T : UnityEngine.Object
        {
            string path = OpeningAssets+file;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                // A cold Library can leave a half-written artifact; reimport once before failing.
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                asset = AssetDatabase.LoadAssetAtPath<T>(path);
            }
            if (asset == null)
            {
                var main = AssetDatabase.LoadMainAssetAtPath(path);
                var importer = AssetImporter.GetAtPath(path);
                throw new InvalidOperationException("Missing licensed opening asset: " + file +
                    " (expected " + typeof(T).Name + ", imported " +
                    (main == null ? "nothing" : main.GetType().Name) + " via " +
                    (importer == null ? "no importer" : importer.GetType().Name) + ")");
            }
            return asset;
        }

        // Radiance skies are the one asset class the editor can refuse outright:
        // a re-serialised .meta makes the importer report "Texture could not be
        // created" and the whole opening build aborts. A generated copy with the
        // exact settings the cinematic builder proved imports on every target, so
        // the sky falls back to that copy instead of failing the build.
        private static Texture2D OpeningPanorama(string file)
        {
            string path = OpeningAssets+file;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null) return texture;

            const string cacheDir = "Assets/GeneratedOpening/shared";
            string cache = cacheDir+"/"+file;
            if (!AssetDatabase.IsValidFolder("Assets/GeneratedOpening"))
                AssetDatabase.CreateFolder("Assets", "GeneratedOpening");
            if (!AssetDatabase.IsValidFolder(cacheDir))
                AssetDatabase.CreateFolder("Assets/GeneratedOpening", "shared");
            System.IO.File.Copy(path, cache, true);
            AssetDatabase.ImportAsset(cache, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(cache) as TextureImporter;
            if (importer != null)
            {
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.generateCubemap = TextureImporterGenerateCubemap.None;
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.mipmapEnabled = true;
                importer.streamingMipmaps = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 9;
                importer.maxTextureSize = OpeningSkyLimit;
                importer.SaveAndReimport();
            }
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(cache);
            if (texture == null)
                throw new InvalidOperationException("Missing licensed opening panorama: "+file+
                    " (source import and generated copy both failed)");
            Debug.LogWarning("[Chapter1EnvironmentBuilder] "+file+
                " imported from the generated copy: the checked-in .meta was rejected by this editor.");
            return texture;
        }

        private static Material OpeningShaderMaterial(string name, string shaderName)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/" + shaderName + ".shader");
            if (shader == null) throw new InvalidOperationException("Missing opening shader: " + shaderName);
            string path = MAT_DIR + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material,path);
            }
            material.shader = shader;
            return material;
        }

        private static Material OpeningPlaster(string name, Vector2 tiles, Vector2 offset)
        {
            var material = OpeningShaderMaterial(name,"OpeningMossedPlaster");
            material.color = new Color(.63f,.66f,.66f);
            material.mainTexture = OpeningAsset<Texture2D>("Cracked_Wall_2k_Color.jpg");
            material.mainTextureScale = tiles;
            material.mainTextureOffset = offset;
            material.SetTexture("_BumpMap",OpeningAsset<Texture2D>("Cracked_Wall_2k_nor_gl.jpg"));
            material.SetTexture("_MetallicGlossMap",OpeningAsset<Texture2D>("Cracked_Wall_MetallicSmoothness.png"));
            material.SetTexture("_MossColor",OpeningAsset<Texture2D>(OpeningWeathering+"Facade_Moss_Color.jpg"));
            material.SetTexture("_MossNormal",OpeningAsset<Texture2D>(OpeningWeathering+"Facade_Moss_nor_gl.jpg"));
            material.SetTexture("_MossRoughness",OpeningAsset<Texture2D>(OpeningWeathering+"Facade_Moss_Roughness.jpg"));
            material.SetTexture("_MossOcclusion",OpeningAsset<Texture2D>(OpeningWeathering+"Facade_Moss_AmbientOcclusion.jpg"));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void FitOpeningGround(Transform exterior)
        {
            var yard = GameObject.Find("Courtyard_AsphaltGround").GetComponent<MeshRenderer>();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/OpeningWetAsphalt.shader");
            if (shader == null) throw new InvalidOperationException("Missing opening wet asphalt shader.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MAT_DIR + "/Opening_Wet_Asphalt.mat");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material,MAT_DIR+"/Opening_Wet_Asphalt.mat");
            }
            material.shader = shader;
            material.mainTexture = OpeningAsset<Texture2D>("Asphalt025C_1K-JPG_Color.jpg");
            material.mainTextureScale = new Vector2(7.5f,6.25f);
            material.SetTexture("_BumpMap",OpeningAsset<Texture2D>("Asphalt025C_1K-JPG_NormalGL.jpg"));
            material.SetTexture("_Roughness",OpeningAsset<Texture2D>("Asphalt025C_1K-JPG_Roughness.jpg"));
            material.SetTexture("_OcclusionMap",OpeningAsset<Texture2D>("Asphalt025C_1K-JPG_AmbientOcclusion.jpg"));
            material.color = new Color(.72f,.74f,.77f);
            EditorUtility.SetDirty(material);
            yard.sharedMaterial = material;

            const string concrete = "Assets/Environment/External/Metro/Surfaces/concrete_floor_02/";
            var slab = CreateCustomPbrMat("Opening_Walkway",concrete+"Diffuse.jpg",concrete+"MetallicSmoothness.png",
                concrete+"surface_nor_gl.jpg",new Color(.68f,.70f,.69f),.42f);
            slab.mainTextureScale = new Vector2(.93f,1.67f);
            EditorUtility.SetDirty(slab);
            var limits = new[] { (-15.4f,-10.38f),(-9.63f,-6.67f),(-6.15f,-3.24f),(-2.87f,-.72f) };
            for (int i = 0; i < limits.Length; i++)
            {
                var panel = GameObject.Find("Path_Cobble_" + i).transform;
                var (from,to) = limits[i];
                panel.localPosition = new Vector3(0f,.009f,(from+to)*.5f);
                panel.localScale = new Vector3(1.86f,.018f,to-from);
                panel.GetComponent<Renderer>().sharedMaterial = slab;
            }
            var observer = exterior.gameObject.AddComponent<OpeningWetReflection>();
            int mask = LayerMask.GetMask(OpeningWetReflection.ReflectableLayer);
            if (mask == 0) throw new InvalidOperationException("Missing opening reflection layer.");
            observer.Configure(yard,mask,0f);
        }

        private static void FitOpeningFacade(Transform exterior, Material trim, Material backing)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var wall = GameObject.Find(side < 0 ? "School_FrontFacade_L" : "School_FrontFacade_R");
                var finish = OpeningPlaster(side < 0 ? "Opening_Plaster_Left" : "Opening_Plaster_Right",
                    new Vector2(3.12f,1.19f),side < 0 ? new Vector2(.17f,.07f) : new Vector2(.59f,.16f));
                wall.GetComponent<Renderer>().sharedMaterial = finish;
            }
            var header = OpeningPlaster("Opening_Plaster_Header",new Vector2(.97f,.35f),Vector2.zero);
            GameObject.Find("School_FrontFacade_Top").GetComponent<Renderer>().sharedMaterial = header;
            var plinth = OpeningPlaster("Opening_Mossed_Plinth",new Vector2(3.09f,.15f),new Vector2(.16f,.22f));
            foreach (Transform part in exterior)
                if (part.name == "Facade_Base") part.GetComponent<Renderer>().sharedMaterial = plinth;

            var sash = CreateSimpleStandardMat("Opening_Weathered_Window_Sash",new Color(.38f,.38f,.36f),.15f,.30f);
            sash.mainTexture = OpeningAsset<Texture2D>("Window_Atlas_Color.png");
            sash.SetTexture("_BumpMap",OpeningAsset<Texture2D>("Window_Atlas_normal.png"));
            var packed = OpeningAsset<Texture2D>("Window_Atlas_MetallicSmoothness.png");
            sash.SetTexture("_MetallicGlossMap",packed);
            sash.SetTexture("_OcclusionMap",packed);
            sash.SetFloat("_OcclusionStrength",.65f);
            sash.SetFloat("_GlossMapScale",.77f);
            sash.EnableKeyword("_NORMALMAP");
            sash.EnableKeyword("_METALLICGLOSSMAP");
            EditorUtility.SetDirty(sash);
            var glass = CreateTransparentStandardMat("Opening_Wet_Window_Glass",new Color(.23f,.28f,.29f,.56f),.03f,.69f);
            glass.SetTexture("_BumpMap",sash.GetTexture("_BumpMap"));
            glass.SetFloat("_BumpScale",.15f);
            glass.EnableKeyword("_NORMALMAP");
            for (int side = -1; side <= 1; side += 2)
            for (int bay = 0; bay < 3; bay++)
            {
                float x = side*(3.57f+3.57f*bay);
                bool broken = bay != (side < 0 ? 1 : 2);
                string id = broken ? "OpeningWindow_Broken" : "OpeningWindow_Intact";
                var window = InstantiateFbx(OpeningAssets+id+".fbx",broken ? "Opening_Broken_Window" : "Opening_Intact_Window",
                    exterior,new Vector3(x,2.40f,-.405f),Quaternion.identity,Vector3.one,true);
                if (window == null) throw new InvalidOperationException("Missing facade module " + id);
                var sideMarker = FindDeep(window.transform,"ExteriorSide");
                if (sideMarker == null) throw new InvalidOperationException("Missing window exterior axis " + id);
                Bounds bounds = BoundsIn(window.transform);
                float uniformScale = 2.12f / bounds.size.x;
                var yaw = window.transform.InverseTransformPoint(sideMarker.position).z > bounds.center.z ? 180f : 0f;
                if (broken && ((bay+side)&1) == 0)
                    window.transform.localScale = new Vector3(-uniformScale,uniformScale,uniformScale);
                else window.transform.localScale = Vector3.one*uniformScale;
                window.transform.localRotation = Quaternion.Euler(0f,yaw,0f);
                window.transform.localPosition -= window.transform.localRotation * Vector3.Scale(bounds.center,window.transform.localScale);
                int reflectionLayer = LayerMask.NameToLayer(OpeningWetReflection.ReflectableLayer);
                foreach (var render in window.GetComponentsInChildren<MeshRenderer>())
                {
                    render.gameObject.layer = reflectionLayer;
                    var slots = render.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++)
                        slots[i] = slots[i] != null && slots[i].name.Contains("Glass") ? glass : sash;
                    render.sharedMaterials = slots;
                    render.shadowCastingMode = ShadowCastingMode.Off;
                }

                // The glass cavity is shallow. The original wall remains the gameplay boundary.
                BuildDetail("Opening_Window_Dark_Recess",exterior,new Vector3(x,2.40f,-.255f),
                    new Vector3(2.05f,1.60f,.035f),backing);
                BuildDetail("Opening_Concrete_Window_Sill",exterior,new Vector3(x,1.515f,-.379f),
                    new Vector3(2.25f,.09f,.36f),trim);
                BuildDetail("Opening_Concrete_Window_Lintel",exterior,new Vector3(x,3.284f,-.34f),
                    new Vector3(2.24f,.09f,.21f),trim);
            }
        }

        private static Material OpeningFoliage(string name, string id, Color tint, float cutoff, bool packed)
        {
            var material = OpeningShaderMaterial(name,"OpeningCourtyardFoliage");
            string stem = OpeningWeathering + "Opening_" + id;
            material.mainTexture = OpeningAsset<Texture2D>(stem+"_Color.png");
            material.SetTexture("_BumpMap",OpeningAsset<Texture2D>(stem+(id == "Ivy" ? "_normal.png" : "_nor_gl.jpg")));
            if (packed) material.SetTexture("_MetallicGlossMap",OpeningAsset<Texture2D>(stem+"_MetallicSmoothness.png"));
            material.SetFloat("_UsePacked",packed ? 1f : 0f);
            material.SetFloat("_Cutoff",cutoff);
            material.SetFloat("_Glossiness",.48f);
            material.color = tint;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material OpeningHardwareMaterial(string id, Color tint, float gloss)
        {
            string stem = OpeningAssets + OpeningWeathering + "Opening_" + id;
            var material = CreateCustomPbrMat("Opening_"+id,stem+"_Color.jpg",
                stem+"_MetallicSmoothness.png",stem+"_nor_gl.jpg",tint,gloss);
            material.SetTexture("_OcclusionMap",material.GetTexture("_MetallicGlossMap"));
            material.SetFloat("_OcclusionStrength",.77f);
            material.SetFloat("_GlossMapScale",gloss);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject MountOpeningModel(Transform parent, string file, string name,
            float height, float wallFace, Material finish, bool shadows)
        {
            var mount = CreateGroup(name,parent).transform;
            var model = UnityEngine.Object.Instantiate(OpeningAsset<GameObject>(OpeningWeathering+file+".fbx"),mount,false);
            var marker = FindDeep(model.transform,"ExteriorSide");
            if (marker == null) throw new InvalidOperationException("Missing exterior marker: " + file);
            if (mount.InverseTransformPoint(marker.position).z > 0f)
                mount.localRotation = Quaternion.Euler(0f,180f,0f);

            Bounds bounds = BoundsIn(parent);
            if (bounds.size.y < .001f) throw new InvalidOperationException("Empty facade module: " + file);
            float scale = height / bounds.size.y;
            mount.localScale = Vector3.one * scale;
            mount.localPosition = -new Vector3(bounds.center.x*scale,bounds.min.y*scale,
                bounds.max.z*scale - wallFace);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = finish;
                renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (shadows) GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
            }
            return mount.gameObject;
        }

        private static void DressOpeningWeathering(Transform exterior)
        {
            const string path = OpeningAssets + OpeningWeathering;
            var gutter = OpeningHardwareMaterial("Gutter",new Color(.58f,.55f,.49f),.67f);
            foreach (float x in new[] {-13.55f,13.43f})
            {
                var mount = CreateGroup("Opening_Rainwater_Pipe",exterior).transform;
                mount.localPosition = new Vector3(x,.012f,0f);
                MountOpeningModel(mount,"OpeningGutter_Assembly","Fastened_Downpipe",4.96f,OpeningWallFace+.025f,gutter,true);
            }

            var ivy = OpeningFoliage("Opening_Ivy","Ivy",new Color(.87f,.91f,.72f),.49f,false);
            // Break up the rooting line at both corners and keep every runner clear of the doorway.
            var roots = new (float x, float y, float height, float roll)[]
            {
                (-14.29f,.06f,1.50f,-12f),(-13.89f,.03f,.73f,16f),(-12.48f,.015f,.88f,-19f),
                (-2.45f,.02f,1.90f,11f),(-2.74f,.02f,.88f,-18f),(-6.33f,.02f,.57f,17f),
                (2.53f,.025f,1.34f,-13f),(3.03f,.02f,.71f,24f),
                (7.63f,.025f,.61f,-13f),(12.36f,.02f,.76f,18f),
                (13.80f,.04f,1.43f,12f),(14.39f,.025f,.84f,-15f)
            };
            foreach (var root in roots)
            {
                var group = CreateGroup("Opening_Climbing_Ivy",exterior).transform;
                group.localPosition = new Vector3(root.x,root.y,0f);
                group.localRotation = Quaternion.Euler(0f,0f,root.roll);
                var levels = new LOD[3];
                for (int i = 0; i < levels.Length; i++)
                {
                    // Measure each import separately. Sibling LOD renderers must not contribute to its bounds.
                    var slot = CreateGroup("Ivy_LOD"+i,group).transform;
                    var strip = MountOpeningModel(slot,"OpeningIvy_LOD"+i,"Wall_Vine",root.height,
                        OpeningWallFace-.065f,ivy,false);
                    levels[i] = new LOD(i == 0 ? .21f : i == 1 ? .052f : .012f,
                        strip.GetComponentsInChildren<Renderer>());
                }
                var lod = group.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(levels);
                lod.RecalculateBounds();
            }

            var grass = OpeningFoliage("Opening_Grass","Grass",new Color(.89f,.90f,.73f),.38f,true);
            var tufts = new (float x, float z, float size)[]
            {
                (1.16f,-11.65f,.45f),(1.32f,-11.84f,.34f),(1.09f,-11.31f,.39f),
                (-1.18f,-11.68f,.29f),(1.12f,-10.67f,.38f),(1.28f,-10.39f,.34f),
                (1.42f,-10.21f,.22f),(1.04f,-9.94f,.29f),(-1.08f,-9.53f,.26f),
                (-1.22f,-9.16f,.31f),(-1.35f,-9.24f,.19f),(1.04f,-8.74f,.18f),
                (1.13f,-7.29f,.26f),(1.37f,-7.44f,.21f),(1.06f,-6.55f,.32f),
                (-1.07f,-6.34f,.22f),(-1.18f,-5.88f,.20f),(1.29f,-4.81f,.26f),
                (1.04f,-3.68f,.18f),(-1.19f,-2.98f,.24f),(1.35f,-1.94f,.20f),
                (-12.95f,-.64f,.38f),(-11.70f,-.58f,.30f),(-9.74f,-.41f,.26f),
                (-7.12f,-.58f,.34f),(-4.81f,-.45f,.23f),(-2.77f,-.59f,.42f),
                (-1.93f,-.94f,.29f),(2.48f,-.64f,.37f),(3.48f,-.60f,.34f),
                (6.77f,-.53f,.26f),(9.88f,-.56f,.34f),(12.81f,-.56f,.37f),
                (13.98f,-.78f,.43f)
            };
            for (int i = 0; i < tufts.Length; i++)
            {
                var tuft = tufts[i];
                string variant = i switch
                {
                    0 or 4 or 9 or 24 or 30 => "mid_b",
                    5 or 15 or 25 or 28 => "small_a",
                    _ => i % 3 == 0 ? "tall_c" : "tall_a"
                };
                var cluster = PlaceFacilityModel(path+"Opening_Grass_"+variant+".fbx","Opening_Grass_Tuft",exterior,
                    new Vector3(tuft.x,0f,tuft.z),i*137.5f,tuft.size,false);
                if (cluster == null) throw new InvalidOperationException("Missing sourced courtyard grass: " + variant);
                foreach (var renderer in cluster.GetComponentsInChildren<MeshRenderer>())
                {
                    renderer.sharedMaterial = grass;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            var crate = OpeningHardwareMaterial("Crate",new Color(.53f,.54f,.47f),.73f);
            foreach (var placement in new[] { (x:-9.31f,z:-1.22f,yaw:12f,size:.83f), (x:-8.56f,z:-.83f,yaw:-23f,size:.61f) })
            {
                var box = PlaceFacilityModel(path+"Opening_Crate_Source.fbx","Opening_Edge_Crate",exterior,
                    new Vector3(placement.x,0f,placement.z),placement.yaw,placement.size,true);
                if (box == null) throw new InvalidOperationException("Missing sourced courtyard crate.");
                foreach (var mesh in box.GetComponentsInChildren<MeshRenderer>()) mesh.sharedMaterial = crate;
            }
            var cart = AddProp(exterior,"industrial_storage_cart",new Vector3(9.95f,0f,-1.40f),-24f,.96f,true);
            if (cart == null) throw new InvalidOperationException("Missing sourced courtyard service cart.");
            cart.name = "Opening_Edge_Service_Cart";
        }

        private static void FinishOpeningReflection(Transform exterior)
        {
            int layer = LayerMask.NameToLayer(OpeningWetReflection.ReflectableLayer);
            foreach (string name in new[] { "School_FrontFacade_L","School_FrontFacade_R","School_FrontFacade_Top",
                "SchoolEntrance_Doorway","Courtyard_Wall_Left","Courtyard_Wall_Right" })
            {
                var node = GameObject.Find(name);
                if (node == null) continue;
                foreach (var mesh in node.GetComponentsInChildren<MeshRenderer>(true)) mesh.gameObject.layer = layer;
            }
            Transform sign = exterior.Find("HarputEducationFacility_Sign");
            foreach (Transform detail in exterior)
            {
                if (detail.name != "Opening_Rainwater_Pipe" &&
                    !detail.name.StartsWith("Opening_Edge_",StringComparison.Ordinal)) continue;
                foreach (var renderer in detail.GetComponentsInChildren<MeshRenderer>())
                    renderer.gameObject.layer = layer;
            }
            var plateInk = exterior.Find("Harput_Plaque_Lettering");
            if (plateInk != null) plateInk.gameObject.layer = layer;
            foreach (var mesh in exterior.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mesh.name.StartsWith("Opening_",StringComparison.Ordinal) ||
                    (sign != null && mesh.transform.IsChildOf(sign)) ||
                    mesh.name == "Roof_Parapet" || mesh.name == "Roof_DripEdge" || mesh.name == "Facade_Base" ||
                    mesh.name == "Entrance_Canopy" || mesh.name == "Entrance_Pilaster")
                    mesh.gameObject.layer = layer;
            }
        }
    }
}
