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

        public void Configure(Zone[] rooms) => zones = rooms;

        private void Awake()
        {
            outdoorFog = RenderSettings.fogColor;
            outdoorDensity = RenderSettings.fogDensity;
        }

        private void LateUpdate()
        {
            Color color = outdoorFog;
            float density = outdoorDensity;
            if (zones != null)
            {
                Vector3 view = transform.position;
                foreach (var zone in zones)
                {
                    if (zone.room == null || !zone.room.gameObject.activeInHierarchy ||
                        !zone.space.Contains(zone.room.InverseTransformPoint(view))) continue;
                    color = zone.fogColor;
                    density = zone.fogDensity;
                    break;
                }
            }
            float blend = 1f - Mathf.Exp(-3.5f * Time.unscaledDeltaTime);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, color, blend);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, density, blend);
        }

        private void OnDisable()
        {
            RenderSettings.fogColor = outdoorFog;
            RenderSettings.fogDensity = outdoorDensity;
        }
    }
}
