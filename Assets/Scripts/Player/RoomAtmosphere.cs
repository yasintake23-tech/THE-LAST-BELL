using System;
using UnityEngine;

namespace TheLastBell.Player
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(150)]
    public sealed class RoomAtmosphere : MonoBehaviour
    {
        [Serializable]
        public struct Zone
        {
            public Transform room;
            public Bounds space;
            public Color fogColor;
            public float fogDensity;
            public bool practicalDust;
            [Range(0f, .8f)] public float indirectFill;
        }

        [SerializeField] private Zone[] zones;
        private Color outdoorFog;
        private float outdoorDensity;
        [SerializeField] private Transform entrance;
        private Vector3 entrancePlane;
        private bool hasEntrancePlane;
        private bool? appliedInterior;
        private Color sky, equator, ground;
        private float reflection;
        private Light moon;
        private Camera viewCamera;
        private Pose? captureView;
        /// <summary>True while the authored view sits inside a roofed zone.</summary>
        public bool IsInterior => appliedInterior == true;
        internal Pose? CaptureView => captureView;
        internal void SetCaptureView(Pose? view) => captureView = view;
        private CameraClearFlags originalClear;
        private Color originalBackground;
        private bool initialized, moonInitiallyEnabled;
        private Light[] practicals;
        private float nextPracticalPoll;
        private int originalPixels;
        private float originalShadowDistance;
        private Light dustPractical;
        private int currentZone = -1;
        [SerializeField] private Shader hazeShader;
        private float averagedFrame = .0167f, lowTime, highTime;
        private bool reduced;
        private FlashlightController torch;
        private Light torchLight;
        private float nextDust, nextTorchLookup;
        private bool dustUsesPractical;
        private Mesh dustMesh;
        private MeshRenderer dustRenderer;
        private Material dustMaterial;
        private const int DustCount = 53;
        private const float FogDensityScale = 1.4f;
        private readonly Vector3[] dustVertices = new Vector3[DustCount * 4];
        private readonly RaycastHit[] dustHits = new RaycastHit[8];
        public void ConfigureHaze(Shader shader) => hazeShader = shader;
        public void ConfigureEntrance(Transform doorway) => entrance = doorway;
        internal bool IsBelowEntrance(Vector3 position) => hasEntrancePlane && position.y < entrancePlane.y - 1.5f;

        public void Configure(Zone[] rooms) => zones = rooms;

        private void Awake()
        {
            hasEntrancePlane = entrance != null;
            if (hasEntrancePlane) entrancePlane = entrance.position;
            outdoorFog = RenderSettings.fogColor;
            outdoorDensity = RenderSettings.fogDensity;
            sky = RenderSettings.ambientSkyColor; equator = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor;
            reflection = RenderSettings.reflectionIntensity;
            var moonObject = GameObject.Find("Moonlight_Directional");
            moon = moonObject != null ? moonObject.GetComponent<Light>() : null;
            moonInitiallyEnabled = moon != null && moon.enabled;
            viewCamera = GetComponent<Camera>();
            if (viewCamera != null) { originalClear = viewCamera.clearFlags; originalBackground = viewCamera.backgroundColor; }
            practicals = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            originalPixels = QualitySettings.pixelLightCount;
            originalShadowDistance = QualitySettings.shadowDistance;
            foreach (var lamp in practicals)
                if (lamp != null && lamp.type != LightType.Directional)
                    lamp.renderMode = lamp.name=="Transit_Tube_Practical" && lamp.shadows==LightShadows.None
                        ? LightRenderMode.Auto : LightRenderMode.ForcePixel;
            // Only the dragging scene uses the dedicated weak-light dust pass.
            practicals = Array.FindAll(practicals, lamp => lamp != null && lamp.type == LightType.Spot &&
                lamp.name.StartsWith("Weak_Industrial_Practical_", StringComparison.Ordinal));
            initialized = true;
            // Crossed transparent planes looked like moving geometric wedges. Use only true light and dust.
            CreateDust();
        }

        private void OnEnable()
        {
            if (!initialized) return;
            appliedInterior = null;
            QualitySettings.pixelLightCount = Mathf.Max(4, originalPixels);
            ApplyShadowBudget();
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (Time.timeScale > 0f && dt > 0f && dt < .25f)
            {
                averagedFrame = Mathf.Lerp(averagedFrame, dt, Mathf.Min(1f, dt*2f));
                lowTime = averagedFrame > .032f ? lowTime + dt : 0f;
                highTime = averagedFrame < .024f ? highTime + dt : 0f;
                if (!reduced && lowTime > 1.5f) { reduced = true; }
                else if (reduced && highTime > 6f) { reduced = false; }
            }
            Color color = outdoorFog;
            float density = outdoorDensity;
            bool practicalDust = false;
            float indirectFill = 0f;
            Vector3 view = captureView?.position ?? transform.position;
            // The entrance mesh can be retired while the metro is still moving.
            // Keep its authored boundary independent of the old object's lifetime.
            bool interior = hasEntrancePlane && (view.z >= entrancePlane.z + .08f || view.y < entrancePlane.y - 1.5f);
            if (zones != null)
            {
                for (int zoneIndex = 0; zoneIndex < zones.Length; zoneIndex++)
                {
                    var zone = zones[zoneIndex];
                    if (zone.room == null || !zone.room.gameObject.activeInHierarchy ||
                        !zone.space.Contains(zone.room.InverseTransformPoint(view))) continue;
                    interior = true;
                    color = zone.fogColor;
                    density = zone.fogDensity;
                    practicalDust = zone.practicalDust;
                    indirectFill = zone.indirectFill;
                    if (zoneIndex != currentZone) { currentZone = zoneIndex; RequestProbe(zone); }
                    break;
                }
            }
            float blend = 1f - Mathf.Exp(-3.5f * Time.unscaledDeltaTime);
            bool belowGround = interior && (!hasEntrancePlane || IsBelowEntrance(view));
            // A camera inside the entrance corridor can still see the real sky
            // and daylight through an open door. Only underground spaces need
            // a black clearing background. Preserve authored indoor ambient.
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor,
                interior ? color * .18f : outdoorFog, blend);
            if (appliedInterior != interior)
            {
                appliedInterior = interior;
                RequestProbe(null);
                // Camera and moon state still change at the authored boundary;
                // the low, zone-specific bounce below blends independently.
                // Interior specular used to be scaled to .16 of the outdoor value,
                // which flattened every glass, brass and wet-floor highlight to a
                // dull wash. The camera-local probe is re-rendered on the same
                // boundary, so a real interior environment is available to fill.
                RenderSettings.reflectionIntensity = interior ? (Application.isMobilePlatform ? .64f : .86f) : reflection;
                ApplyShadowBudget();
            }
            if (moon != null) moon.enabled = !belowGround && moonInitiallyEnabled;
            if (viewCamera != null)
            {
                viewCamera.clearFlags = interior && belowGround ? CameraClearFlags.SolidColor :
                    (RenderSettings.skybox != null ? CameraClearFlags.Skybox : originalClear);
                viewCamera.backgroundColor = interior && belowGround ? Color.black : originalBackground;
            }
            // Low indirect light only in explicitly authored playable zones.
            // Avoid perfectly black shadowed surfaces without adding another
            // realtime lamp or altering the protected cinematic exposures.
            // Authored fills below .16 read as flat grey because the ambient term is
            // the only indirect source these rooms have. Lift only the zones that
            // asked for bounce; a protected zero-fill cinematic zone stays zero.
            float fill = interior ? (indirectFill <= .001f ? 0f : Mathf.Clamp(indirectFill * 2.40f, .26f, .53f)) : 1f;
            // Gameplay bounce is a restrained three-band palette. Warm rooms
            // reflect their plaster/concrete tone, cool rooms retain a steel tint.
            // Authored zero-fill cinematic zones remain exactly black in the ambient term.
            Color targetSky = interior ? Color.Lerp(new Color(.29f,.30f,.32f), Color.Lerp(sky,color,.25f), .50f) * fill : sky;
            Color targetEquator = interior ? Color.Lerp(new Color(.24f,.25f,.27f),Color.Lerp(equator,color*.8f,.25f),.50f) * fill : equator;
            Color targetGround = interior ? Color.Lerp(new Color(.17f,.18f,.19f),Color.Lerp(ground,color*.5f,.30f),.50f) * fill : ground;
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, targetSky, blend);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, targetEquator, blend);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, targetGround, blend);
            if (practicalDust && Time.unscaledTime >= nextPracticalPoll)
            {
                nextPracticalPoll = Time.unscaledTime + .35f;
                ChooseDustPractical(view);
            }
            else if (!practicalDust) dustPractical = null;
            float targetDensity = interior ? Mathf.Min(density, belowGround ? .0055f : outdoorDensity) : density;
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, targetDensity * FogDensityScale, blend);
            UpdateDust(practicalDust);
        }

        // Static probe captures cannot follow the player between generated rooms,
        // so the camera-local probe is refreshed on every zone transition.
        private void RequestProbe(Zone? zone)
        {
            bool roofed = zone.HasValue || appliedInterior == true;
            float intensity = zone.HasValue
                ? interiorWarmth(zone.Value) * .35f + .36f
                : (roofed ? .63f : .42f);
            TheLastBell.Graphics.LocalReflectionProbe.Request(roofed, intensity);
        }

        private static float interiorWarmth(Zone zone)
        {
            float luma = zone.fogColor.r * .3f + zone.fogColor.g * .59f + zone.fogColor.b * .11f;
            return Mathf.Clamp01(luma * 1.4f);
        }

        private void ApplyShadowBudget()
        {
            // The gameplay camera used to clip all shadows at 24 m, so nothing
            // beyond a room's near wall received one, indoors or out.
            bool mobile = Application.isMobilePlatform;
            float wanted = appliedInterior == true ? (mobile ? 42f : 60f) : (mobile ? 70f : 120f);
            QualitySettings.shadowDistance = Mathf.Min(wanted, originalShadowDistance > 0f ? originalShadowDistance : wanted);
        }

        private void ChooseDustPractical(Vector3 view)
        {
            dustPractical = null;
            float closest = float.PositiveInfinity;
            foreach (var light in practicals)
            {
                if (light == null || !light.isActiveAndEnabled || light.intensity <= .02f) continue;
                float distance = (light.transform.position - view).sqrMagnitude;
                if (distance >= closest || distance > (light.range + 2f) * (light.range + 2f)) continue;
                dustPractical = light;
                closest = distance;
            }
        }

        private void CreateDust()
        {
            if (hazeShader == null || !hazeShader.isSupported) return;
            dustMaterial = new Material(hazeShader);
            dustMaterial.SetFloat("_Dust", 1f);
            dustMaterial.SetColor("_Tint", new Color(.27f,.24f,.19f,1f));
            dustMesh = new Mesh { name = "Torch_Lit_Dust_Billboards" };
            dustMesh.MarkDynamic();
            var uv = new Vector2[DustCount * 4];
            var indices = new int[DustCount * 6];
            for(int i=0;i<DustCount;i++)
            {
                int v=i*4,t=i*6;
                uv[v]=Vector2.zero; uv[v+1]=Vector2.right; uv[v+2]=Vector2.up; uv[v+3]=Vector2.one;
                indices[t]=v; indices[t+1]=v+2; indices[t+2]=v+1;
                indices[t+3]=v+1; indices[t+4]=v+2; indices[t+5]=v+3;
            }
            dustMesh.vertices=dustVertices; dustMesh.uv=uv; dustMesh.triangles=indices;
            var go=new GameObject("Torch_Lit_Dust");
            go.AddComponent<MeshFilter>().sharedMesh=dustMesh;
            dustRenderer=go.AddComponent<MeshRenderer>(); dustRenderer.sharedMaterial=dustMaterial;
            dustRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            dustRenderer.receiveShadows=false; dustRenderer.enabled=false;
        }

        private static float DustHash(int x,int y,int z,int salt)
        {
            unchecked
            {
                uint h=(uint)(x*73856093 ^ y*19349663 ^ z*83492791 ^ salt*1640531527);
                h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
                return (h & 65535u)/65535f;
            }
        }

        private void UpdateDust(bool practicalDust)
        {
            if(dustRenderer==null) return;
            if(torch==null && Time.unscaledTime>=nextTorchLookup)
            {
                nextTorchLookup=Time.unscaledTime+.5f;
                torch=FindFirstObjectByType<FlashlightController>(FindObjectsInactive.Include);
                torchLight=null;
            }
            var lens=torch!=null?torch.Lens:null;
            if(lens!=null && (torchLight==null || torchLight.transform!=lens)) torchLight=lens.GetComponent<Light>();
            bool torchLit = torch != null && torch.isActiveAndEnabled && torch.IsOn &&
                torchLight != null && torchLight.isActiveAndEnabled;
            Light source = torchLit ? torchLight : practicalDust ? dustPractical : null;
            if (source == null) { dustRenderer.enabled = false; return; }
            if(Time.unscaledTime<nextDust) return;
            nextDust=Time.unscaledTime+.12f;
            Transform emitter = source.transform;
            Vector3 forward = emitter.forward, origin = emitter.position + forward * .13f;
            Quaternion rotation = captureView?.rotation ?? transform.rotation;
            Vector3 right=rotation*Vector3.right,up=rotation*Vector3.up;
            float cutoff = Mathf.Cos(source.spotAngle * .45f * Mathf.Deg2Rad);
            float dustRange = torchLit ? 6.2f : Mathf.Min(2.8f, source.range - .13f);
            Transform player = torchLit ? torch.transform.root : null;
            if (dustUsesPractical == torchLit)
            {
                dustUsesPractical = !torchLit;
                dustMaterial.SetColor("_Tint", torchLit ? new Color(.27f,.24f,.19f,1f) : new Color(.16f,.14f,.11f,1f));
            }
            const float cell=.86f;
            int cx=Mathf.FloorToInt(origin.x/cell),cy=Mathf.FloorToInt(origin.y/cell),cz=Mathf.FloorToInt(origin.z/cell);
            int count=0, rayBudget=reduced ? 30 : 64;
            int dustLimit=reduced ? 16 : DustCount;
            for(int x=cx-5;x<=cx+5 && count<dustLimit && rayBudget>0;x++)
            for(int z=cz-5;z<=cz+5 && count<dustLimit && rayBudget>0;z++)
            for(int y=cy-2;y<=cy+2 && count<dustLimit && rayBudget>0;y++)
            {
                float seed=DustHash(x,y,z,1), t=Time.time*.42f+seed*6.283f;
                Vector3 point=new Vector3((x+seed)*cell,(y+DustHash(x,y,z,2))*cell,(z+DustHash(x,y,z,3))*cell);
                point+=new Vector3(Mathf.Sin(t)*.055f,Mathf.Cos(t*.73f)*.038f,Mathf.Sin(t*.57f)*.05f);
                Vector3 delta=point-origin; float d=delta.magnitude;
                if(d<.65f || d>dustRange || Vector3.Dot(delta/d,forward)<cutoff) continue;
                rayBudget--;
                int hits=Physics.RaycastNonAlloc(origin,delta/d,dustHits,d,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                bool blocked=false;
                for(int h=0;h<hits;h++)
                {
                    var col=dustHits[h].collider;
                    if(col!=null && (player == null || !col.transform.IsChildOf(player))) { blocked=true;break; }
                }
                if(blocked) continue;
                float radius=.004f+seed*.004f;int i=count++*4;
                dustVertices[i]=point-right*radius-up*radius;dustVertices[i+1]=point+right*radius-up*radius;
                dustVertices[i+2]=point-right*radius+up*radius;dustVertices[i+3]=point+right*radius+up*radius;
            }
            for(int i=count*4;i<dustVertices.Length;i++)dustVertices[i]=origin;
            dustMesh.vertices=dustVertices;dustMesh.RecalculateBounds();
            dustRenderer.enabled=count>0;
        }

        private void OnDestroy()
        {
            if(dustRenderer!=null) Destroy(dustRenderer.gameObject);
            if(dustMesh!=null) Destroy(dustMesh);
            if(dustMaterial!=null) Destroy(dustMaterial);
        }

        private void OnDisable()
        {
            if (!initialized) return;
            if (dustRenderer != null) dustRenderer.enabled = false;
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground;
            RenderSettings.reflectionIntensity = reflection;
            QualitySettings.pixelLightCount = originalPixels; QualitySettings.shadowDistance = originalShadowDistance;
            if (moon != null) moon.enabled = moonInitiallyEnabled;
            if (viewCamera != null) { viewCamera.clearFlags = originalClear; viewCamera.backgroundColor = originalBackground; }
            RenderSettings.fogColor = outdoorFog;
            RenderSettings.fogDensity = outdoorDensity;
        }
    }
}
