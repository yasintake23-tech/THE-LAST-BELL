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
        }

        [SerializeField] private Zone[] zones;
        private Color outdoorFog;
        private float outdoorDensity;
        [SerializeField] private Transform entrance;
        private Color sky, equator, ground;
        private float reflection;
        private Light moon;
        private Camera viewCamera;
        private Pose? captureView;
        internal Pose? CaptureView => captureView;
        internal void SetCaptureView(Pose? view) => captureView = view;
        private CameraClearFlags originalClear;
        private Color originalBackground;
        private bool initialized, moonInitiallyEnabled;
        private Light[] practicals;
        private float nextBudget;
        private int originalPixels;
        private float originalShadowDistance;
        private readonly Light[] selected = new Light[2];
        [SerializeField] private Shader hazeShader;
        private Material hazeMaterial;
        private Mesh hazeMesh;
        private readonly MeshRenderer[] haze = new MeshRenderer[2];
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

        public void Configure(Zone[] rooms) => zones = rooms;

        private void Awake()
        {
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
            QualitySettings.pixelLightCount = Mathf.Max(4, originalPixels);
            foreach (var lamp in practicals) if (lamp != null && lamp.type != LightType.Directional) lamp.renderMode = LightRenderMode.ForcePixel;
            QualitySettings.shadowDistance = Mathf.Min(24f, originalShadowDistance);
            initialized = true;
            // Crossed transparent planes looked like moving geometric wedges. Use only true light and dust.
            CreateDust();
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
            Vector3 view = captureView?.position ?? transform.position;
            bool interior = entrance != null && (view.z >= entrance.position.z + .08f || view.y < entrance.position.y - 1.5f);
            if (zones != null)
            {
                foreach (var zone in zones)
                {
                    if (zone.room == null || !zone.room.gameObject.activeInHierarchy ||
                        !zone.space.Contains(zone.room.InverseTransformPoint(view))) continue;
                    interior = true;
                    color = zone.fogColor;
                    density = zone.fogDensity;
                    practicalDust = zone.practicalDust;
                    break;
                }
            }
            float blend = 1f - Mathf.Exp(-3.5f * Time.unscaledDeltaTime);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, interior ? color * .24f : color, blend);
            RenderSettings.ambientSkyColor = interior ? Color.black : sky;
            RenderSettings.ambientEquatorColor = interior ? Color.black : equator;
            RenderSettings.ambientGroundColor = interior ? Color.black : ground;
            RenderSettings.reflectionIntensity = interior ? .16f : reflection;
            if (moon != null) moon.enabled = !interior && moonInitiallyEnabled;
            if (viewCamera != null)
            {
                viewCamera.clearFlags = interior ? CameraClearFlags.SolidColor : originalClear;
                viewCamera.backgroundColor = interior ? Color.black : originalBackground;
            }
            if (Time.unscaledTime >= nextBudget)
            {
                nextBudget = Time.unscaledTime + .35f;
                UpdateShadowBudget(view);
            }
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, density * FogDensityScale, blend);
            UpdateDust(practicalDust);
        }

        private void UpdateShadowBudget(Vector3 view)
        {
            if (practicals == null) return;
            selected[0] = selected[1] = null;
            float first = float.PositiveInfinity, second = float.PositiveInfinity;
            foreach (var light in practicals)
            {
                if (light == null || light.type != LightType.Spot || !light.name.Contains("Practical") || !light.isActiveAndEnabled || light.intensity <= .02f) continue;
                float d = (light.transform.position - view).sqrMagnitude;
                if (d > (light.range + 2f) * (light.range + 2f)) continue;
                if (d < first) { second = first; selected[1] = selected[0]; first = d; selected[0] = light; }
                else if (d < second) { second = d; selected[1] = light; }
            }
            // Never change the lighting algorithm or shadow state as the player walks.
        }

        private void CreateHaze()
        {
            if (hazeShader == null || !hazeShader.isSupported) return;
            hazeBlock ??= new MaterialPropertyBlock();
            hazeMaterial = new Material(hazeShader);
            hazeMesh = new Mesh { name = "Practical_Crossed_Haze" };
            hazeMesh.vertices = new[] { new Vector3(-.08f,0,0),new Vector3(.08f,0,0),new Vector3(-1,0,1),new Vector3(1,0,1), new Vector3(0,-.08f,0),new Vector3(0,.08f,0),new Vector3(0,-1,1),new Vector3(0,1,1) };
            hazeMesh.uv = new[] { new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1),new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1) };
            hazeMesh.triangles = new[] {0,2,1,1,2,3,4,6,5,5,6,7}; hazeMesh.RecalculateBounds();
            for (int i = 0; i < haze.Length; i++)
            {
                var go = new GameObject("Local_Practical_Haze"); go.transform.SetParent(transform,false);
                go.AddComponent<MeshFilter>().sharedMesh = hazeMesh;
                haze[i] = go.AddComponent<MeshRenderer>(); haze[i].sharedMaterial = hazeMaterial;
                haze[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; haze[i].receiveShadows = false; haze[i].enabled = false;
            }
        }

        private MaterialPropertyBlock hazeBlock;
        private void UpdateHaze()
        {
            for (int i = 0; i < haze.Length; i++)
            {
                var effect = haze[i]; if (effect == null) continue;
                var source = selected[i];
                if (reduced || source == null || !source.isActiveAndEnabled) { effect.enabled = false; continue; }
                float length = Mathf.Min(2.4f, source.range * .47f);
                Vector3 start = source.transform.position + source.transform.forward * .08f;
                if (Physics.Raycast(start,source.transform.forward,out var hit,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) length = Mathf.Max(0f,hit.distance-.04f);
                if (length < .4f) { effect.enabled = false; continue; }
                float width = Mathf.Min(1.15f, length * .44f);
                effect.transform.SetPositionAndRotation(start,source.transform.rotation);
                effect.transform.localScale = new Vector3(width,width,length);
                hazeBlock.SetColor("_Tint",source.color * Mathf.Min(.055f,source.intensity*.04f));
                effect.SetPropertyBlock(hazeBlock); effect.enabled = true;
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
            Light source = torchLit ? torchLight : null;
            if (practicalDust && !torchLit)
            {
                foreach (var spot in selected)
                {
                    if (spot == null || !spot.isActiveAndEnabled ||
                        !spot.name.StartsWith("Weak_Industrial_Practical_", StringComparison.Ordinal)) continue;
                    source = spot;
                    break;
                }
            }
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
            if (hazeMesh != null) Destroy(hazeMesh);
            if (hazeMaterial != null) Destroy(hazeMaterial);
        }

        private void OnDisable()
        {
            if (!initialized) return;
            foreach (var effect in haze) if (effect != null) effect.enabled = false;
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
