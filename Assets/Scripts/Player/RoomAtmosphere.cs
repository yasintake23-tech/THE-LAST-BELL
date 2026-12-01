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
        }

        [SerializeField] private Zone[] zones;
        private Color outdoorFog;
        private float outdoorDensity;
        [SerializeField] private Transform entrance;
        private Color sky, equator, ground;
        private float reflection;
        private Light moon;
        private Camera viewCamera;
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
            QualitySettings.pixelLightCount = 3;
            QualitySettings.shadowDistance = Mathf.Min(24f, originalShadowDistance);
            initialized = true;
            CreateHaze();
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (Time.timeScale > 0f && dt > 0f && dt < .25f)
            {
                averagedFrame = Mathf.Lerp(averagedFrame, dt, Mathf.Min(1f, dt*2f));
                lowTime = averagedFrame > .032f ? lowTime + dt : 0f;
                highTime = averagedFrame < .024f ? highTime + dt : 0f;
                if (!reduced && lowTime > 1.5f) { reduced = true; QualitySettings.pixelLightCount = 2; }
                else if (reduced && highTime > 6f) { reduced = false; QualitySettings.pixelLightCount = 3; }
            }
            Color color = outdoorFog;
            float density = outdoorDensity;
            bool interior = entrance != null && (transform.position.z >= entrance.position.z + .08f || transform.position.y < entrance.position.y - 1.5f);
            if (zones != null)
            {
                Vector3 view = transform.position;
                foreach (var zone in zones)
                {
                    if (zone.room == null || !zone.room.gameObject.activeInHierarchy ||
                        !zone.space.Contains(zone.room.InverseTransformPoint(view))) continue;
                    interior = true;
                    color = zone.fogColor;
                    density = zone.fogDensity;
                    break;
                }
            }
            float blend = 1f - Mathf.Exp(-3.5f * Time.unscaledDeltaTime);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, interior ? color * .055f : color, blend);
            RenderSettings.ambientSkyColor = interior ? Color.black : sky;
            RenderSettings.ambientEquatorColor = interior ? Color.black : equator;
            RenderSettings.ambientGroundColor = interior ? Color.black : ground;
            RenderSettings.reflectionIntensity = interior ? .015f : reflection;
            if (moon != null) moon.enabled = !interior && moonInitiallyEnabled;
            if (viewCamera != null)
            {
                viewCamera.clearFlags = interior ? CameraClearFlags.SolidColor : originalClear;
                viewCamera.backgroundColor = interior ? Color.black : originalBackground;
            }
            if (Time.unscaledTime >= nextBudget)
            {
                nextBudget = Time.unscaledTime + .35f;
                UpdateShadowBudget();
            }
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, density, blend);
        }

        private void UpdateShadowBudget()
        {
            if (practicals == null) return;
            selected[0] = selected[1] = null;
            float first = float.PositiveInfinity, second = float.PositiveInfinity;
            foreach (var light in practicals)
            {
                if (light == null || light.type != LightType.Spot || !light.name.Contains("Practical") || !light.isActiveAndEnabled || light.intensity <= .02f) continue;
                float d = (light.transform.position - transform.position).sqrMagnitude;
                if (d > (light.range + 2f) * (light.range + 2f)) continue;
                if (d < first) { second = first; selected[1] = selected[0]; first = d; selected[0] = light; }
                else if (d < second) { second = d; selected[1] = light; }
            }
            foreach (var light in practicals)
            {
                if (light == null || light.type != LightType.Spot || !light.name.Contains("Practical")) continue;
                bool nearest = light == selected[0] || (!reduced && light == selected[1]);
                light.shadows = nearest ? LightShadows.Hard : LightShadows.None;
                light.renderMode = nearest ? LightRenderMode.ForcePixel : LightRenderMode.Auto;
            }
            UpdateHaze();
        }

        private void CreateHaze()
        {
            if (hazeShader == null || !hazeShader.isSupported) return;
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

        private readonly MaterialPropertyBlock hazeBlock = new MaterialPropertyBlock();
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

        private void OnDestroy()
        {
            if (hazeMesh != null) Destroy(hazeMesh);
            if (hazeMaterial != null) Destroy(hazeMaterial);
        }

        private void OnDisable()
        {
            if (!initialized) return;
            foreach (var effect in haze) if (effect != null) effect.enabled = false;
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
