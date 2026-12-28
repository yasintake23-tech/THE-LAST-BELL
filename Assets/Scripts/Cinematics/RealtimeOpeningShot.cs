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
        public Material[] weatherMaterials;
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
        private float lastRain = -1, lastVegetation = -1;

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
            active=true;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=driving?new Color(.31f,.34f,.38f):new Color(.14f,.17f,.22f);
            RenderSettings.ambientEquatorColor=driving?new Color(.19f,.20f,.19f):new Color(.095f,.10f,.12f);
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
            Sample(0);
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
            if(cameraTarget){cameraTarget.clearFlags=previousClear;cameraTarget.nearClipPlane=previousNear;
                cameraTarget.farClipPlane=previousFar;cameraTarget.fieldOfView=previousFov;cameraTarget.backgroundColor=previousBackground;}
        }
        private void OnDestroy()=>End();
    }
}
