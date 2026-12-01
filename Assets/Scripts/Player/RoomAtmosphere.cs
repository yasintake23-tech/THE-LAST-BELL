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
        }

        private void LateUpdate()
        {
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
                bool nearest = light == selected[0] || light == selected[1];
                light.shadows = nearest ? LightShadows.Hard : LightShadows.None;
                light.renderMode = nearest ? LightRenderMode.ForcePixel : LightRenderMode.Auto;
            }
        }

        private void OnDisable()
        {
            if (!initialized) return;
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
