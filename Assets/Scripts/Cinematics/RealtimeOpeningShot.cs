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
        public Material sky;
        public Material[] weatherMaterials, mirrorMaterials;
        public Cubemap reflection;
        public Renderer[] vegetation;
        public Transform cordStart, cordEnd;
        public LineRenderer cord;
        public bool driving;
        public float duration, verticalFov;
        private Camera cameraTarget;
        private bool active, mobile, reduced;
        private AmbientMode previousAmbientMode;
        private Color previousAmbient, previousFogColor, previousSkyColor,previousEquator,previousGround;
        private DefaultReflectionMode previousReflectionMode;
        private Texture previousReflection;
        private float previousReflectionIntensity,previousShadowDistance;
        private int previousPixelLights;
        private ShadowQuality previousShadows;
        private ShadowResolution previousShadowResolution;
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
        private OpeningGrade grade;
        private GameObject rainField;
        private Material rainMaterial;
        private Mesh rainMesh;
        private static void Release(UnityEngine.Object obj){if(!obj)return;if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
        private void CreateWeather()
        {
            if(!driving)return;
            int layer=LayerMask.NameToLayer("OpeningReflection");
            if(layer>=0&&mirrorMaterials!=null&&mirrorMaterials.Length>0&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null){
                cameraTarget.cullingMask|=1<<layer;
                var go=new GameObject("Opening live rear reflection");go.transform.SetParent(transform,false);
                mirrorCamera=go.AddComponent<Camera>();mirrorCamera.enabled=false;
                mirrorCamera.cullingMask=1<<layer;mirrorCamera.clearFlags=CameraClearFlags.Skybox;
                mirrorCamera.nearClipPlane=.15f;mirrorCamera.farClipPlane=mobile?100:180;mirrorCamera.fieldOfView=55;
                mirrorTexture=new RenderTexture(mobile?256:512,mobile?128:256,16,RenderTextureFormat.ARGB32);
                mirrorCamera.targetTexture=mirrorTexture;
                foreach(var m in mirrorMaterials)if(m)m.mainTexture=mirrorTexture;
            }
            var shader=Resources.Load<Shader>("OpeningRainField");if(!shader||!shader.isSupported)return;
            rainField=new GameObject("Moving three-dimensional rain");rainField.transform.SetParent(transform,false);
            rainMesh=new Mesh{name="Opening rainfall ribbons"};
            int count=mobile?160:360;
            var verts=new Vector3[count*4];var uv=new Vector2[count*4];var indices=new int[count*6];
            var rng=new System.Random(28473);
            for(int i=0;i<count;i++){
                float x=(float)rng.NextDouble()*18-9,y=2.9f,z=2.5f+(float)rng.NextDouble()*24;
                float len=.14f+(float)rng.NextDouble()*.30f,w=.004f+(float)rng.NextDouble()*.009f,seed=(float)rng.NextDouble();
                int k=i*4,t=i*6;verts[k]=new Vector3(x,y,z);verts[k+1]=new Vector3(x+w,y,z);
                verts[k+2]=new Vector3(x+.018f,y-len,z);verts[k+3]=new Vector3(x+w+.018f,y-len,z);
                uv[k]=uv[k+1]=new Vector2(seed,.22f);uv[k+2]=uv[k+3]=new Vector2(seed,1);
                indices[t]=k;indices[t+1]=k+1;indices[t+2]=k+2;indices[t+3]=k+1;indices[t+4]=k+3;indices[t+5]=k+2;
            }
            rainMesh.vertices=verts;rainMesh.uv=uv;rainMesh.triangles=indices;rainMesh.bounds=new Bounds(new Vector3(0,0,14),new Vector3(24,14,30));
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
            previousSky=RenderSettings.skybox; previousFog=RenderSettings.fog;
            previousSkyColor=RenderSettings.ambientSkyColor;previousEquator=RenderSettings.ambientEquatorColor;previousGround=RenderSettings.ambientGroundColor;
            previousReflectionMode=RenderSettings.defaultReflectionMode;previousReflection=RenderSettings.customReflectionTexture;previousReflectionIntensity=RenderSettings.reflectionIntensity;
            previousPixelLights=QualitySettings.pixelLightCount;previousShadows=QualitySettings.shadows;
            previousShadowDistance=QualitySettings.shadowDistance;previousShadowResolution=QualitySettings.shadowResolution;
            previousFogColor=RenderSettings.fogColor; previousFogDensity=RenderSettings.fogDensity;previousFogMode=RenderSettings.fogMode;
            previousClear=target.clearFlags; previousNear=target.nearClipPlane; previousFar=target.farClipPlane;
            previousFov=target.fieldOfView; previousBackground=target.backgroundColor;
            previousMask=target.cullingMask;previousDepthMode=target.depthTextureMode;
            active=true;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=driving?new Color(.25f,.29f,.34f):new Color(.20f,.23f,.28f);
            RenderSettings.ambientEquatorColor=driving?new Color(.16f,.17f,.18f):new Color(.12f,.13f,.15f);
            RenderSettings.ambientGroundColor=driving?new Color(.105f,.11f,.10f):new Color(.065f,.052f,.041f);
            QualitySettings.pixelLightCount=Mathf.Max(previousPixelLights,mobile?2:4);
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowResolution=mobile?ShadowResolution.Medium:ShadowResolution.High;
            QualitySettings.shadowDistance=driving?(mobile?28:70):15;
            if(reflection){RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=reflection;RenderSettings.reflectionIntensity=.8f;}
            RenderSettings.skybox=sky;
            RenderSettings.fog=driving; RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=new Color(.39f,.43f,.48f); RenderSettings.fogDensity=mobile?.0045f:.0032f;
            target.clearFlags=sky?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;
            target.backgroundColor=new Color(.035f,.048f,.065f);
            target.nearClipPlane=.035f;target.farClipPlane=driving?(mobile?320:650):25;target.fieldOfView=verticalFov;
            rainBlock=new MaterialPropertyBlock();
            if (cord) { cordPositions=new Vector3[mobile?121:241];cord.positionCount=cordPositions.Length; }
            foreach(var binding in lights)
                if(binding.light && mobile && binding.street) binding.light.shadows=LightShadows.None;
            target.depthTextureMode|=DepthTextureMode.DepthNormals;
            grade=target.GetComponent<OpeningGrade>();if(!grade)grade=target.gameObject.AddComponent<OpeningGrade>();grade.driving=driving;grade.mobile=mobile;grade.enabled=true;
            CreateWeather();Sample(0);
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
            Vector3 origin=cameraOrigin.position;
            Vector3 dir=cameraForward.position-origin, up=cameraUp.position-origin;
            if(dir.sqrMagnitude>.00001f && up.sqrMagnitude>.00001f)
                cameraTarget.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(dir,up));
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
            }
            if(rainField){rainField.transform.SetPositionAndRotation(origin,cameraTarget.transform.rotation);rainMaterial.SetFloat("_RainTime",time);}
            if(mirrorCamera&&(lastMirror<0||Mathf.Abs(time-lastMirror)>(mobile?.22f:.13f))){
                lastMirror=time;mirrorCamera.transform.SetPositionAndRotation(origin-dir.normalized*2.2f,Quaternion.LookRotation(-dir,up));
                mirrorCamera.Render();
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
            if(driving && mobile && (lastVegetation<0 || Mathf.Abs(time-lastVegetation)>.3f)){
                lastVegetation=time;
                foreach(var r in vegetation){
                    if(!r)continue;
                    float range=r.name.Contains("grass")?36:105;
                    float dist=(r.bounds.center-origin).sqrMagnitude;
                    r.enabled=dist<range*range;
                    r.shadowCastingMode=r.name.Contains("grass")?ShadowCastingMode.Off:ShadowCastingMode.On;
                }
            }
            if(driving && (lastRain<0 || Mathf.Abs(time-lastRain)>.065f)){
                lastRain=time;
                // Same sweep/reaccumulation timing as production source, shader alpha
                // changes on actual 3D drop meshes, not a full-screen overlay.
                foreach(var r in rain){
                    if(!r.renderer)continue;
                    float frame=Mathf.Repeat(time*30-r.band*2,54);
                    float cleared=frame<4?Mathf.Lerp(1,.07f,frame/4):frame<15?Mathf.Lerp(.07f,.29f,(frame-4)/11):Mathf.Lerp(.29f,1,Mathf.Clamp01((frame-15)/33));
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
            RenderSettings.ambientMode=previousAmbientMode;RenderSettings.ambientLight=previousAmbient;
            RenderSettings.ambientSkyColor=previousSkyColor;RenderSettings.ambientEquatorColor=previousEquator;RenderSettings.ambientGroundColor=previousGround;
            RenderSettings.defaultReflectionMode=previousReflectionMode;RenderSettings.customReflectionTexture=previousReflection;RenderSettings.reflectionIntensity=previousReflectionIntensity;
            QualitySettings.pixelLightCount=previousPixelLights;QualitySettings.shadows=previousShadows;
            QualitySettings.shadowDistance=previousShadowDistance;QualitySettings.shadowResolution=previousShadowResolution;
            RenderSettings.skybox=previousSky;RenderSettings.fog=previousFog;RenderSettings.fogColor=previousFogColor;
            RenderSettings.fogDensity=previousFogDensity;RenderSettings.fogMode=previousFogMode;
            if(mirrorMaterials!=null)foreach(var m in mirrorMaterials)if(m)m.mainTexture=null;
            if(mirrorCamera){mirrorCamera.targetTexture=null;Release(mirrorCamera.gameObject);}
            if(mirrorTexture){mirrorTexture.Release();Release(mirrorTexture);}
            if(grade)grade.enabled=false;
            Release(rainField);Release(rainMaterial);Release(rainMesh);
            if(cameraTarget){cameraTarget.cullingMask=previousMask;cameraTarget.depthTextureMode=previousDepthMode;cameraTarget.clearFlags=previousClear;cameraTarget.nearClipPlane=previousNear;
                cameraTarget.farClipPlane=previousFar;cameraTarget.fieldOfView=previousFov;cameraTarget.backgroundColor=previousBackground;}
        }
        private void OnDestroy()=>End();
    }
}
