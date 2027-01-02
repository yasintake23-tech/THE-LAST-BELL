using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Cinematics
{
    // A genuine mesh/skin/animation scene, sampled on the original authored timeline.
    // The renderer is Unity's built-in pipeline; no decoded frames or movie fallback.
    public sealed class RealtimeOpeningShot : MonoBehaviour
    {
        [Serializable] public sealed class LightBinding {
            public Light light;
            public Transform origin, forward, up;
            public float intensity;
            public bool flash, street;
        }
        [Serializable] public sealed class RainBinding {
            public Renderer renderer;
            public int slot, band;
            public Color color;
        }
        public AnimationClip clip;
        public GameObject motion;
        public Transform cameraOrigin, cameraForward, cameraUp;
        public LightBinding[] lights;
        public RainBinding[] rain;
        public Material sky, arrivalSky;
        public Material[] weatherMaterials, mirrorMaterials;
        public Cubemap reflection;
        public Renderer[] vegetation, district;
        public Transform cordStart, cordEnd;
        public LineRenderer cord;
        public bool driving;
        public float duration, verticalFov;
        private Camera cameraTarget;
        private bool adaptive, oldDynamic;
        private float savedWidth, savedHeight, scale=1, elapsed, peak;
        private int frames, windowFrames, overBudget;
        private double total;
        private Vector3 DrivingEye()
        {
            // A slightly more forward eye clears the upper edge of the headliner.
            return cameraOrigin.position+(cameraForward.position-cameraOrigin.position).normalized*.075f;
        }
        private void ObserveFrame()
        {
            if(!Application.isPlaying || !Application.isFocused || Time.timeScale<=0)return;
            float dt=Time.unscaledDeltaTime;
            frames++; total+=dt; peak=Mathf.Max(peak,dt);
            if(dt>1f/60f)overBudget++;
            if(!adaptive || frames<30)return;
            elapsed+=dt;windowFrames++;
            if(elapsed<1.2f)return;
            float average=elapsed/windowFrames;
            float next=Mathf.Clamp(scale+(average>.019f?-.025f:average<.0172f?.025f:0),driving?.90f:.80f,1f);
            if(!Mathf.Approximately(scale,next)){
                scale=next;
                ScalableBufferManager.ResizeBuffers(savedWidth*scale,savedHeight*scale);
            }
            elapsed=0;windowFrames=0;
        }
        private GameObject approach;
        private void BindApproach()
        {
            var prefab=Resources.Load<GameObject>("AcademyExterior");
            if(!prefab) throw new InvalidOperationException("Missing gameplay academy exterior.");
            // Station 266.25 is the authored stop. Register from the actual final
            // driver eye, independent of FBX axis conversion and import scale.
            SampleAuthoredPose(duration);
            var forward=Vector3.ProjectOnPlane(cameraForward.position-cameraOrigin.position,Vector3.up).normalized;
            if(forward.sqrMagnitude < .99f) throw new InvalidOperationException("Invalid arrival orientation.");
            Quaternion orientation=Quaternion.LookRotation(forward,Vector3.up);
            approach=Instantiate(prefab,transform,false);
            approach.transform.SetPositionAndRotation(DrivingEye()-orientation*AcademyArrivalDirector.StopEye,orientation);
            int layer=LayerMask.NameToLayer("OpeningReflection");
            if(layer>=0) foreach(var r in approach.GetComponentsInChildren<MeshRenderer>())r.gameObject.layer=layer;
        }
        private bool active, mobile, reduced;
        private AmbientMode previousAmbientMode;
        private SphericalHarmonicsL2 previousAmbientProbe,roomAmbientProbe;
        private Color previousAmbient, previousFogColor, previousSkyColor,previousEquator,previousGround;
        private DefaultReflectionMode previousReflectionMode;
        private Texture previousReflection;
        private float previousReflectionIntensity,previousShadowDistance;
        private int previousPixelLights;
        private ShadowQuality previousShadows;
        private ShadowResolution previousShadowResolution;
        private int previousCascades, previousAntiAliasing;
        private bool previousRealtimeProbes;
        private ReflectionProbe streetProbe;
        private RenderTexture roomReflection;
        private GameObject dust;
        private Material dustMaterial;
        private static Texture2D dustTexture;
        private bool previousStreamingActive;
        private float previousStreamingBudget;
        private Material previousSky;
        private bool previousFog;
        private float previousFogDensity;
        private FogMode previousFogMode;
        private CameraClearFlags previousClear;
        private float previousNear, previousFar, previousFov;
        private Color previousBackground;
        private MaterialPropertyBlock rainBlock;
        private Vector3[] cordPositions;
        private float lastRain = -1, lastVegetation = -1, lastMirror=-1;
        private Camera mirrorCamera;
        private RenderTexture mirrorTexture;
        private int previousMask;
        private DepthTextureMode previousDepthMode;
        private bool previousHdr, previousMsaa;
        private OpeningGrade grade;
        private GameObject rainField;
        private Material rainMaterial;
        private Mesh rainMesh;
        private static void Release(UnityEngine.Object obj){if(!obj)return;if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
        private void CreateWeather()
        {
            if(!driving)return;
            int layer=LayerMask.NameToLayer("OpeningReflection");
            // The district lives on this layer. Never make its visibility depend on mirror support.
            if(layer>=0)cameraTarget.cullingMask|=1<<layer;
            if(layer>=0&&mirrorMaterials!=null&&mirrorMaterials.Length>0&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null){
                var go=new GameObject("Opening live rear reflection");go.transform.SetParent(transform,false);
                mirrorCamera=go.AddComponent<Camera>();mirrorCamera.enabled=false;
                mirrorCamera.cullingMask=1<<layer;mirrorCamera.clearFlags=CameraClearFlags.Skybox;
                mirrorCamera.nearClipPlane=.15f;mirrorCamera.farClipPlane=mobile?120:220;mirrorCamera.fieldOfView=55;mirrorCamera.aspect=2f;mirrorCamera.allowMSAA=false;mirrorCamera.allowHDR=false;
                mirrorTexture=new RenderTexture(mobile?192:512,mobile?96:256,16,RenderTextureFormat.ARGB32);
                mirrorCamera.targetTexture=mirrorTexture;
                foreach(var m in mirrorMaterials)if(m)m.mainTexture=mirrorTexture;
            }
            var shader=Resources.Load<Shader>("OpeningRainField");if(!shader||!shader.isSupported)return;
            rainField=new GameObject("Moving three-dimensional rain");rainField.transform.SetParent(transform,false);
            rainMesh=new Mesh{name="Opening rainfall ribbons"};
            int count=mobile?240:900;
            var verts=new Vector3[count*4];var uv=new Vector2[count*4];var uvSeed=new Vector2[count*4];var indices=new int[count*6];
            var rng=new System.Random(28473);
            for(int i=0;i<count;i++){
                float x=(float)rng.NextDouble()*18-9,y=2.9f,z=2.5f+(float)rng.NextDouble()*24;
                float len=.34f+(float)rng.NextDouble()*.86f,w=.006f+(float)rng.NextDouble()*.010f,seed=(float)rng.NextDouble();
                int k=i*4,t=i*6;verts[k]=new Vector3(x,y,z);verts[k+1]=new Vector3(x+w,y,z);
                verts[k+2]=new Vector3(x+.022f,y-len,z);verts[k+3]=new Vector3(x+w+.022f,y-len,z);
                uv[k]=new Vector2(0,0);uv[k+1]=new Vector2(1,0);uv[k+2]=new Vector2(0,1);uv[k+3]=new Vector2(1,1);
                uvSeed[k]=uvSeed[k+1]=uvSeed[k+2]=uvSeed[k+3]=new Vector2(seed,0);
                indices[t]=k;indices[t+1]=k+1;indices[t+2]=k+2;indices[t+3]=k+1;indices[t+4]=k+3;indices[t+5]=k+2;
            }
            rainMesh.vertices=verts;rainMesh.uv=uv;rainMesh.uv2=uvSeed;rainMesh.triangles=indices;rainMesh.bounds=new Bounds(new Vector3(0,0,14),new Vector3(24,14,30));
            rainField.AddComponent<MeshFilter>().sharedMesh=rainMesh;
            rainMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            var renderer=rainField.AddComponent<MeshRenderer>();renderer.sharedMaterial=rainMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }

        public void Begin(Camera target, bool reducedFlash, bool isMobile)
        {
            if (!clip || !motion || !cameraOrigin || !cameraForward || !cameraUp || !target)
                throw new InvalidOperationException("Opening animation, camera or model binding missing.");
            cameraTarget = target; mobile = isMobile; reduced = reducedFlash;
            previousAmbientMode=RenderSettings.ambientMode; previousAmbient=RenderSettings.ambientLight;
            previousAmbientProbe=RenderSettings.ambientProbe;
            previousSky=RenderSettings.skybox; previousFog=RenderSettings.fog;
            previousSkyColor=RenderSettings.ambientSkyColor;previousEquator=RenderSettings.ambientEquatorColor;previousGround=RenderSettings.ambientGroundColor;
            previousReflectionMode=RenderSettings.defaultReflectionMode;previousReflection=RenderSettings.customReflectionTexture;previousReflectionIntensity=RenderSettings.reflectionIntensity;
            previousPixelLights=QualitySettings.pixelLightCount;previousShadows=QualitySettings.shadows;
            previousShadowDistance=QualitySettings.shadowDistance;previousShadowResolution=QualitySettings.shadowResolution;
            previousStreamingActive=QualitySettings.streamingMipmapsActive;previousStreamingBudget=QualitySettings.streamingMipmapsMemoryBudget;
            previousFogColor=RenderSettings.fogColor; previousFogDensity=RenderSettings.fogDensity;previousFogMode=RenderSettings.fogMode;
            previousClear=target.clearFlags; previousNear=target.nearClipPlane; previousFar=target.farClipPlane;
            previousFov=target.fieldOfView; previousBackground=target.backgroundColor;
            previousMask=target.cullingMask;previousDepthMode=target.depthTextureMode;
            previousHdr=target.allowHDR;previousMsaa=target.allowMSAA;
            active=true;
            adaptive=mobile && Application.platform==RuntimePlatform.Android && SystemInfo.graphicsDeviceType==GraphicsDeviceType.Vulkan;
            if(adaptive){
                savedWidth=ScalableBufferManager.widthScaleFactor;savedHeight=ScalableBufferManager.heightScaleFactor;
                oldDynamic=target.allowDynamicResolution;target.allowDynamicResolution=true;
            }
            RenderSettings.ambientMode=driving?AmbientMode.Trilight:AmbientMode.Custom;
            RenderSettings.ambientSkyColor=driving?new Color(.25f,.29f,.34f):new Color(.48f,.50f,.53f);
            RenderSettings.ambientEquatorColor=driving?new Color(.16f,.17f,.18f):new Color(.44f,.42f,.39f);
            RenderSettings.ambientGroundColor=driving?new Color(.105f,.11f,.10f):new Color(.34f,.30f,.26f);
            QualitySettings.pixelLightCount=driving?(mobile?2:Mathf.Max(previousPixelLights,4)):Mathf.Max(previousPixelLights,mobile?5:7);
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowResolution=mobile?ShadowResolution.Medium:ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance=driving?(mobile?28:70):15;
            previousCascades=QualitySettings.shadowCascades;QualitySettings.shadowCascades=driving?(mobile?2:4):1;
            // Camera allowMSAA only permits MSAA; the quality level selects it. 8x keeps
            // the thin scanned foliage and wiper silhouettes from sparking at 1080p.
            previousAntiAliasing=QualitySettings.antiAliasing;QualitySettings.antiAliasing=mobile?0:8;
            previousRealtimeProbes=QualitySettings.realtimeReflectionProbes;QualitySettings.realtimeReflectionProbes=driving;
            // The district surfaces now import at their authored resolution; streaming keeps
            // only the mips each view distance needs resident, so 2K maps stay affordable.
            QualitySettings.streamingMipmapsActive=true;
            QualitySettings.streamingMipmapsMemoryBudget=mobile?384:1024;
            if(reflection){RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=reflection;RenderSettings.reflectionIntensity=.67f;}
            RenderSettings.skybox=sky;
            // Exponential-squared at .0032 left the district with no aerial
            // perspective at all: a building 60 m away kept full contrast against
            // one 200 m away, which is what made the street read as a flat backdrop.
            RenderSettings.fog=driving; RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=new Color(.415f,.455f,.505f); RenderSettings.fogDensity=mobile?.0072f:.0058f;
            target.clearFlags=sky?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;
            target.backgroundColor=new Color(.035f,.048f,.065f);
            target.nearClipPlane=driving?.065f:.035f;target.farClipPlane=driving?(mobile?320:650):25;target.fieldOfView=verticalFov;
            rainBlock=new MaterialPropertyBlock();
            if (cord) { cordPositions=new Vector3[mobile?121:241];cord.positionCount=cordPositions.Length; }
            foreach(var binding in lights)
                if(binding.light && mobile && binding.street) binding.light.shadows=LightShadows.None;
            target.depthTextureMode|=DepthTextureMode.DepthNormals;
            // HDR gives the bloom pass real headroom on the lamps and wet highlights;
            // mobile driving retains LDR; the small room uses supported half-float HDR.
            target.allowHDR=!mobile||(!driving&&SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf));
            // Desktop keeps 4x MSAA under the FXAA pass: MSAA fixes geometry edges
            // that a post filter cannot reconstruct. Mobile stays on FXAA alone.
            target.allowMSAA=!mobile;
            grade=target.GetComponent<OpeningGrade>();if(!grade)grade=target.gameObject.AddComponent<OpeningGrade>();
            grade.driving=driving;grade.mobile=mobile;grade.bloom=true;grade.enabled=true;
            // Stage gating per profile: reflections and the anamorphic streak are
            // desktop-only, the atmosphere march runs everywhere at quarter res.
            // The room uses authored local lights and its cubemap, not outdoor screen overlays.
            grade.reflections=driving&&!mobile;grade.atmosphere=driving&&!mobile;grade.anamorphic=driving&&!mobile;
            grade.wetSurfaces=driving&&!mobile;
            grade.fogDensity=driving?.0035f:0f;grade.fogFalloff=.075f;grade.sunScatter=mobile?.45f:.62f;
            if(driving) BindApproach();
            else ConfigureRoomAmbient();
            // Sample the authored pose first: the probes bake the lighting and emissive
            // state at t=0, so they must not capture pre-sample intensities.
            CreateWeather();CreateInteriorDust();Sample(0);
            if(driving){BakeStreetReflection();ApplyEmissiveGI();}
            else CaptureRoomReflection();
        }

        // Dust in the desk-light beam: real particles, not a screen-space overlay.
        private void CreateInteriorDust()
        {
            if(driving)return;
            Vector3 focus=transform.position;
            foreach(var b in lights) if(b.light&&!b.street&&b.light.type!=LightType.Directional){focus=b.origin.position;break;}
            dust=new GameObject("Opening interior dust");dust.transform.SetParent(transform,false);
            dust.transform.position=focus+Vector3.down*.25f;
            var ps=dust.AddComponent<ParticleSystem>();
            var main=ps.main;main.loop=true;main.playOnAwake=true;
            main.startLifetime=new ParticleSystem.MinMaxCurve(9f,16f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.01f,.05f);
            main.startSize=new ParticleSystem.MinMaxCurve(.004f,.013f);
            main.startColor=new ParticleSystem.MinMaxGradient(new Color(.86f,.8f,.7f,.55f));
            main.startRotation=new ParticleSystem.MinMaxCurve(0f,6.283f);
            main.maxParticles=mobile?70:220;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var em=ps.emission;em.rateOverTime=mobile?6f:18f;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(3.4f,1.5f,4.6f);shape.randomDirectionAmount=1f;
            var noise=ps.noise;noise.enabled=true;noise.strength=.06f;noise.frequency=.12f;noise.scrollSpeed=.05f;
            var vel=ps.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;
            vel.x=new ParticleSystem.MinMaxCurve(-.012f,.012f);
            vel.y=new ParticleSystem.MinMaxCurve(-.006f,.010f);
            vel.z=new ParticleSystem.MinMaxCurve(-.012f,.012f);
            var col=ps.colorOverLifetime;col.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
                new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(.5f,.25f),
                      new GradientAlphaKey(.45f,.75f),new GradientAlphaKey(0f,1f)});
            col.color=new ParticleSystem.MinMaxGradient(g);
            var r=dust.GetComponent<ParticleSystemRenderer>();
            r.renderMode=ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            var shader=Shader.Find("Legacy Shaders/Particles/Additive");
            if(shader){dustMaterial=new Material(shader){mainTexture=DustTexture()};r.material=dustMaterial;}
            ps.Play();
        }

        private static Texture2D DustTexture()
        {
            if(dustTexture)return dustTexture;
            const int n=32;
            dustTexture=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float dx=(x+.5f)/n*2f-1f,dy=(y+.5f)/n*2f-1f;
                float a=Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy));
                byte v=(byte)(a*a*255f);
                px[y*n+x]=new Color32(255,255,255,v);
            }
            dustTexture.SetPixels32(px);dustTexture.Apply(false,true);
            return dustTexture;
        }

        // One probe baked from the real district replaces the skybox-only
        // reflection, so wet asphalt, car paint and glazing mirror the street
        // instead of a flat sky. Mobile keeps the imported cubemap.
        private void BakeStreetReflection()
        {
            if(!driving||mobile)return;
            var bounds=new Bounds();bool any=false;
            if(district!=null)foreach(var r in district)
            {
                if(!r)continue;
                if(!any){bounds=r.bounds;any=true;}else bounds.Encapsulate(r.bounds);
            }
            if(!any)return;
            var go=new GameObject("Opening street reflection");go.transform.SetParent(transform,false);
            go.transform.position=bounds.center+Vector3.up*4f;
            streetProbe=go.AddComponent<ReflectionProbe>();
            streetProbe.mode=ReflectionProbeMode.Realtime;
            streetProbe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
            streetProbe.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            streetProbe.resolution=256;streetProbe.hdr=true;streetProbe.boxProjection=true;
            streetProbe.size=new Vector3(bounds.size.x+48,Mathf.Max(32,bounds.size.y+18),bounds.size.z+48);
            streetProbe.intensity=.67f;streetProbe.importance=1;streetProbe.nearClipPlane=.1f;streetProbe.farClipPlane=420f;
            streetProbe.clearFlags=ReflectionProbeClearFlags.Skybox;
            streetProbe.cullingMask=~0;
            streetProbe.RenderProbe();
            if(streetProbe.texture)
            {
                RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture=streetProbe.texture;
                RenderSettings.reflectionIntensity=.9f;
            }
        }

        // Authored directional diffuse bounce, independent of the asynchronous
        // Enlighten environment update or light probes inherited from gameplay.
        // The low-frequency field is an approximation of window/wall/desk
        // irradiance; local shadowing is still from actual scene lights.
        private void ConfigureRoomAmbient()
        {
            roomAmbientProbe=new SphericalHarmonicsL2();
            roomAmbientProbe.AddAmbientLight(new Color(.14f,.135f,.13f));
            Vector3 towardWindow=(cameraForward.position-cameraOrigin.position).normalized;
            roomAmbientProbe.AddDirectionalLight(towardWindow,new Color(.70f,.82f,1f),.24f);
            roomAmbientProbe.AddDirectionalLight(-towardWindow,new Color(1f,.85f,.69f),.18f);
            roomAmbientProbe.AddDirectionalLight(Vector3.up,new Color(.93f,.89f,.82f),.16f);
            RenderSettings.ambientProbe=roomAmbientProbe;
        }

        // Isolate the room cubemap from the player camera and the realtime
        // ReflectionProbe scheduler. The previous 256/128 probe path coincided
        // with a resolution-dependent opaque square in the review frames. Capture
        // actual scene geometry once, into a dedicated cube target with mips.
        // This is a local environment reflection, not ray tracing or baked GI.
        private void CaptureRoomReflection()
        {
            if(driving)return;
            var savedActive=RenderTexture.active;
            var savedTarget=cameraTarget.targetTexture;
            var captureObject=new GameObject("Opening isolated room cubemap camera");
            captureObject.transform.SetParent(transform,false);
            try
            {
                // A review camera may already have a 1080p target; never let the
                // cubemap path inherit that render surface or active framebuffer.
                cameraTarget.targetTexture=null;
                RenderTexture.active=null;
                captureObject.transform.position=cameraOrigin.position+
                    (cameraForward.position-cameraOrigin.position).normalized*1.6f;
                captureObject.transform.rotation=Quaternion.identity;
                var capture=captureObject.AddComponent<Camera>();
                capture.enabled=false;
                capture.clearFlags=CameraClearFlags.SolidColor;
                capture.backgroundColor=new Color(.065f,.07f,.08f);
                capture.cullingMask=cameraTarget.cullingMask;
                capture.nearClipPlane=.05f;capture.farClipPlane=25f;
                capture.allowHDR=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
                capture.allowMSAA=false;
                capture.depthTextureMode=DepthTextureMode.None;
                int size=mobile?64:128;
                var format=capture.allowHDR?RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32;
                roomReflection=new RenderTexture(size,size,24,format){
                    name="Opening room isolated environment",
                    dimension=TextureDimension.Cube,
                    useMipMap=true,autoGenerateMips=false,
                    antiAliasing=1,filterMode=FilterMode.Trilinear,
                    wrapMode=TextureWrapMode.Clamp
                };
                RenderSettings.reflectionIntensity=0f; // avoid stale exterior reflection inside the capture
                if(roomReflection.Create()&&capture.RenderToCubemap(roomReflection,63)){
                    roomReflection.GenerateMips();
                    RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
                    RenderSettings.customReflectionTexture=roomReflection;
                    RenderSettings.reflectionIntensity=.66f;
                }else{
                    Debug.LogWarning("[RealtimeOpening] room cubemap unavailable; using direct lighting without exterior reflections.");
                    roomReflection.Release();Release(roomReflection);roomReflection=null;
                }
            }
            catch(Exception error)
            {
                Debug.LogWarning("[RealtimeOpening] isolated room cubemap failed: "+error.Message);
                if(roomReflection){roomReflection.Release();Release(roomReflection);roomReflection=null;}
                RenderSettings.reflectionIntensity=0f;
            }
            finally
            {
                cameraTarget.targetTexture=savedTarget;
                RenderTexture.active=savedActive;
                RenderSettings.ambientProbe=roomAmbientProbe;
                Release(captureObject);
            }
        }

        // Real indirect bounce from the practicals that actually emit in this
        // shot. Unity's dynamic GI takes the emissive surfaces and returns the
        // coloured light they throw onto walls and furniture; nothing is faked
        // with an extra invisible light.
        private void ApplyEmissiveGI()
        {
            int fed=0,inspected=0;
            foreach(var r in GetComponentsInChildren<Renderer>(true))
            {
                if(!r||!r.enabled)continue;
                var materials=Application.isPlaying?r.materials:r.sharedMaterials;
                Color emissive=Color.black;
                foreach(var m in materials)
                {
                    if(!m)continue;
                    inspected++;
                    if(!m.HasProperty("_EmissionColor"))continue;
                    var emitted=m.GetColor("_EmissionColor");
                    if(emitted.maxColorComponent<=.01f)continue;
                    // An imported emissive map or a hand-set colour can carry a value
                    // while the keyword stayed off, and DynamicGI ignores a material
                    // whose GI flags still say EmissiveIsBlack.
                    if(Application.isPlaying&&!m.IsKeywordEnabled("_EMISSION"))m.EnableKeyword("_EMISSION");
                    if(m.globalIlluminationFlags!=MaterialGlobalIlluminationFlags.RealtimeEmissive)
                        m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    emissive+=emitted;
                }
                if(emissive.maxColorComponent<=.01f)continue;
                DynamicGI.SetEmissive(r,emissive);
                fed++;
            }
            if(fed>0)DynamicGI.UpdateEnvironment();
            Debug.Log($"[RealtimeOpening] dynamic GI fed {fed} emissive renderers ({inspected} materials)");
        }

        // FBX importer can report a different clip duration from the source
        // shot (CI observed 43.08/37.38s for 36/30s). Normalize to the authored
        // timeline so the last frame, including the gate stop, is reached.
        public void SampleAuthoredPose(float time)
        {
            clip.SampleAnimation(motion, Mathf.Clamp01(time / Mathf.Max(.001f,duration)) * clip.length);
        }

        public void Sample(float time)
        {
            SampleAuthoredPose(time);
            if(weatherMaterials!=null)foreach(var m in weatherMaterials)if(m)m.SetFloat("_RainTime",time);
            ObserveFrame();
            Vector3 origin=driving?DrivingEye():cameraOrigin.position;
            Vector3 dir=cameraForward.position-cameraOrigin.position, up=cameraUp.position-cameraOrigin.position;
            if(dir.sqrMagnitude>.00001f && up.sqrMagnitude>.00001f)
                cameraTarget.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(dir,up));
            // Converge on the playable courtyard's actual blue-hour palette and sun.
            float arrival=driving?Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(15,26,time)):0f;
            if(driving){
                RenderSettings.ambientSkyColor=Color.Lerp(new Color(.25f,.29f,.34f),new Color(.135f,.164f,.199f),arrival);
                RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.16f,.17f,.18f),new Color(.088f,.11f,.142f),arrival);
                RenderSettings.ambientGroundColor=Color.Lerp(new Color(.105f,.11f,.10f),new Color(.042f,.052f,.06f),arrival);
                RenderSettings.fogColor=Color.Lerp(new Color(.39f,.43f,.48f),new Color(.095f,.127f,.153f),arrival);
                RenderSettings.fogDensity=Mathf.Lerp(mobile?.0032f:.0028f,.0075f,arrival);
                // Keep the photographed storm panorama for the drive itself; the
                // courtyard overcast sky only takes over once the car reaches it.
                if(arrivalSky && arrival>.55f && RenderSettings.skybox!=arrivalSky)RenderSettings.skybox=arrivalSky;
            }
            if(!driving)RenderSettings.ambientProbe=roomAmbientProbe;
            foreach(var b in lights)
            {
                if(!b.light)continue;
                b.light.transform.position=b.origin.position;
                Vector3 d=b.forward.position-b.origin.position,u=b.up.position-b.origin.position;
                if(d.sqrMagnitude>.00001f && u.sqrMagnitude>.00001f)b.light.transform.rotation=Quaternion.LookRotation(d,u);
                // Keep local street lights near the moving car; no shadow on every fixture.
                b.light.enabled=!b.street || (b.light.transform.position-origin).sqrMagnitude<(mobile?25f*25f:42f*42f);
                float pulse=!reduced && b.flash?Triangle(time,21.8f,.9f):0;
                b.light.intensity=b.intensity*(1+.45f*pulse);
                // A practical bulb is never perfectly steady; a slow ripple keeps
                // the interior from reading as a flat CG render.
                if(!driving && b.light.name.Contains("Desk lamp amber pool"))
                    b.light.intensity=b.intensity*(1+.012f*Mathf.Sin(time*7.3f)+.006f*Mathf.Sin(time*17.1f));
                if(driving && b.light.type==LightType.Directional){
                    b.light.transform.rotation=Quaternion.Slerp(b.light.transform.rotation,approach.transform.rotation*Quaternion.Euler(45,-18,0),arrival);
                    b.light.color=Color.Lerp(new Color(1,.82f,.64f),new Color(.72f,.75f,.81f),arrival);
                    b.light.intensity=Mathf.Lerp(b.intensity,.60f,arrival);
                    b.light.shadowStrength=Mathf.Lerp(.86f,.58f,arrival);
                }
            }
            if(grade){
                grade.hazeColor=RenderSettings.fogColor;
                // The grade scatters and glints along the authored sun, so the
                // direction has to follow the real directional light.
                foreach(var b in lights) if(b.light && b.light.type==LightType.Directional){
                    grade.sunDirection=(-b.light.transform.forward).normalized;
                    grade.sunColor=b.light.color*Mathf.Clamp(b.light.intensity*.9f,.25f,1.6f);
                    break;
                }
            }
            if(rainField){rainField.transform.SetPositionAndRotation(origin,cameraTarget.transform.rotation);rainMaterial.SetFloat("_RainTime",time);}
            if(mirrorCamera&&(lastMirror<0||Mathf.Abs(time-lastMirror)>(mobile?.48f:.13f))){
                lastMirror=time;
                var rear=Quaternion.LookRotation(-dir,up)*Quaternion.Euler(6f,0,0);
                mirrorCamera.transform.SetPositionAndRotation(origin-dir.normalized*2.55f+up*.12f,rear);
                // Restore the driving camera target after the offscreen pass.
                var previousRT=RenderTexture.active;
                try { mirrorCamera.Render(); } finally { RenderTexture.active=previousRT; }
            }
            if(cord && cordStart && cordEnd)
            {
                Vector3 a=cordStart.position,b=cordEnd.position;
                for(int i=0;i<cordPositions.Length;i++){
                    float u=i/(float)(cordPositions.Length-1),edge=Mathf.Sin(Mathf.PI*u);
                    cordPositions[i]=Vector3.Lerp(a,b,u)+Vector3.down*(.12f*edge)
                        +new Vector3(Mathf.Cos(u*34*2*Mathf.PI),0,Mathf.Sin(u*34*2*Mathf.PI))*(.014f*edge);
                }
                cord.SetPositions(cordPositions);
            }
            if(driving && (lastVegetation<0 || Mathf.Abs(time-lastVegetation)>.3f)){
                lastVegetation=time;
                // Small props are batched separately from architectural shells.
                if(district!=null)foreach(var unit in district){
                    if(!unit)continue;
                    float sqr=unit.bounds.SqrDistance(origin);
                    var extent=unit.bounds.size;
                    // Large road/architecture/terrain batches remain present at the horizon.
                    float radius=Mathf.Max(extent.x,extent.z)>8f || extent.y>4f ? (mobile?140:280) : (mobile?55:110);
                    unit.enabled=sqr<radius*radius;
                    unit.shadowCastingMode=sqr<(mobile?225f:2025f)?ShadowCastingMode.On:ShadowCastingMode.Off;
                }
                foreach(var r in vegetation){
                    if(!r)continue;
                    // Small ground cover drops out far sooner than mature canopies.
                    bool groundCover=r.bounds.size.y<1.6f;
                    float range=groundCover?(mobile?36:55):(mobile?105:220);
                    float dist=r.bounds.SqrDistance(origin);
                    r.enabled=dist<range*range;
                    r.shadowCastingMode=groundCover||(mobile&&dist>24f*24f)?ShadowCastingMode.Off:ShadowCastingMode.On;
                }
            }
            if(driving && (lastRain<0 || Mathf.Abs(time-lastRain)>.065f)){
                lastRain=time;
                // Same sweep/reaccumulation timing as production source, shader alpha
                // changes on actual 3D drop meshes, not a full-screen overlay.
                foreach(var r in rain){
                    if(!r.renderer)continue;
                    // Invert the blade sine arc for both passes. Beads above the
                    // physical travel limit remain on the glass during each cycle.
                    float angle=(r.band+.5f)*Mathf.PI/24f;
                    float cleared=1f;
                    if(angle<1.02f){
                        const float cycle=1.8f, sweep=cycle*.68f;
                        float outward=sweep*Mathf.Asin(angle/1.02f)/Mathf.PI;
                        float inward=sweep-outward;
                        float age=Mathf.Min(Mathf.Repeat(time-outward,cycle),Mathf.Repeat(time-inward,cycle));
                        cleared=Mathf.Lerp(.055f,1f,Mathf.SmoothStep(0,1,age/.91f));
                    }
                    Color c=r.color;c.a*=cleared;
                    r.renderer.GetPropertyBlock(rainBlock,r.slot);rainBlock.SetColor("_Color",c);
                    r.renderer.SetPropertyBlock(rainBlock,r.slot);
                }
            }
        }
        private static float Triangle(float t,float center,float width)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(1-Mathf.Abs(t-center)/width));
        public void End()
        {
            if(!active)return;active=false;
            if(adaptive){
                if(cameraTarget)cameraTarget.allowDynamicResolution=oldDynamic;
                ScalableBufferManager.ResizeBuffers(savedWidth,savedHeight);
            }
            if(frames>0)Debug.Log($"[OpeningFrameTime] {SystemInfo.deviceModel} drive={driving} frames={frames} meanMs={1000*total/frames:F2} peakMs={1000*peak:F2} over16ms67={overBudget}");
            RenderSettings.ambientMode=previousAmbientMode;RenderSettings.ambientLight=previousAmbient;
            RenderSettings.ambientSkyColor=previousSkyColor;RenderSettings.ambientEquatorColor=previousEquator;RenderSettings.ambientGroundColor=previousGround;
            RenderSettings.defaultReflectionMode=previousReflectionMode;RenderSettings.customReflectionTexture=previousReflection;RenderSettings.reflectionIntensity=previousReflectionIntensity;
            QualitySettings.pixelLightCount=previousPixelLights;QualitySettings.shadows=previousShadows;
            QualitySettings.shadowDistance=previousShadowDistance;QualitySettings.shadowResolution=previousShadowResolution;
            QualitySettings.shadowCascades=previousCascades;QualitySettings.antiAliasing=previousAntiAliasing;QualitySettings.realtimeReflectionProbes=previousRealtimeProbes;
            if(streetProbe)Release(streetProbe.gameObject);streetProbe=null;
            if(roomReflection){roomReflection.Release();Release(roomReflection);roomReflection=null;}
            if(dust)Release(dust);dust=null;
            if(dustMaterial)Release(dustMaterial);dustMaterial=null;
            QualitySettings.streamingMipmapsActive=previousStreamingActive;
            QualitySettings.streamingMipmapsMemoryBudget=previousStreamingBudget;
            RenderSettings.skybox=previousSky;RenderSettings.fog=previousFog;RenderSettings.fogColor=previousFogColor;
            RenderSettings.fogDensity=previousFogDensity;RenderSettings.fogMode=previousFogMode;
            if(!driving)RenderSettings.ambientProbe=previousAmbientProbe;
            if(mirrorMaterials!=null)foreach(var m in mirrorMaterials)if(m)m.mainTexture=null;
            if(mirrorCamera){mirrorCamera.targetTexture=null;Release(mirrorCamera.gameObject);}
            if(mirrorTexture){mirrorTexture.Release();Release(mirrorTexture);}
            if(grade)grade.enabled=false;
            Release(approach);approach=null;
            Release(rainField);Release(rainMaterial);Release(rainMesh);
            if(cameraTarget){cameraTarget.cullingMask=previousMask;cameraTarget.depthTextureMode=previousDepthMode;cameraTarget.allowHDR=previousHdr;cameraTarget.allowMSAA=previousMsaa;cameraTarget.clearFlags=previousClear;cameraTarget.nearClipPlane=previousNear;
                cameraTarget.farClipPlane=previousFar;cameraTarget.fieldOfView=previousFov;cameraTarget.backgroundColor=previousBackground;}
        }
        private void OnDestroy()=>End();
    }
}
