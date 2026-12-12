using UnityEngine;

namespace TheLastBell.Gameplay
{
    // The lens shares its imported material. Only this slot receives the local override.
    public sealed class MetroGuideLamp : MonoBehaviour
    {
        [SerializeField] private Light spot;
        [SerializeField] private Renderer lens;
        [SerializeField] private int slot;
        [SerializeField] private float ratedIntensity;
        private MaterialPropertyBlock properties;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        public float Level { get; private set; }
        public bool IsBound => spot != null && lens != null && slot >= 0 && ratedIntensity > 0f;

        public void Configure(Light source, Renderer glass, int materialIndex)
        {
            spot = source;
            lens = glass;
            slot = materialIndex;
            ratedIntensity = source.intensity;
            spot.enabled = false;
        }

        public void SetLevel(float level)
        {
            Level = Mathf.Clamp01(level);
            float output = Mathf.SmoothStep(0f, 1f, Level);
            spot.intensity = ratedIntensity * output;
            spot.enabled = output > 0f;
            properties ??= new MaterialPropertyBlock();
            lens.GetPropertyBlock(properties,slot);
            properties.SetColor(Emission,spot.color * (1.35f * output));
            lens.SetPropertyBlock(properties,slot);
        }
    }
}
