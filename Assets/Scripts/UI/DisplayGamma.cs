using UnityEngine;
// The project owns a TheLastBell.Graphics namespace. It wins simple-name lookup
// inside TheLastBell.* (even over a file-scope using alias), so every call below
// is fully qualified.

namespace TheLastBell.UI
{
    // Built-in render pipeline: process the rendered main camera, leaving overlay UI readable.
    [DisallowMultipleComponent]
    public sealed class DisplayGamma : MonoBehaviour
    {
        public const string ValueKey = "TLB_DisplayGamma";
        public const string CalibratedKey = "TLB_GammaCalibrated";
        public static float Value { get; private set; } = 1f;
        public static float Correct(float displayValue) => Mathf.Pow(Mathf.Clamp01(displayValue), 1f / Value);
        public static void Preview(float value) => Value = Mathf.Clamp(value, .65f, 1.65f);
        public static void Confirm()
        {
            PlayerPrefs.SetFloat(ValueKey, Value);
            PlayerPrefs.SetInt(CalibratedKey, 1);
            PlayerPrefs.Save();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Preview(PlayerPrefs.GetFloat(ValueKey, 1f));
            Camera.onPreCull -= Attach;
            Camera.onPreCull += Attach;
        }
        private static void Attach(Camera camera)
        {
            // Do not process reflection, preview or capture render textures.
            if (camera.cameraType != CameraType.Game || !camera.CompareTag("MainCamera") ||
                camera.targetTexture != null) return;
            var gamma = camera.GetComponent<DisplayGamma>();
            bool needed = !Mathf.Approximately(Value, 1f);
            if (!gamma && needed) gamma = camera.gameObject.AddComponent<DisplayGamma>();
            if (gamma && gamma.enabled != needed) gamma.enabled = needed;
        }
        private Material effect;
        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Mathf.Approximately(Value, 1f)) { UnityEngine.Graphics.Blit(source, destination); return; }
            if (!effect)
            {
                var shader = Resources.Load<Shader>("PremiumMenu/DisplayGamma");
                if (shader && shader.isSupported) effect = new Material(shader);
            }
            if (!effect) { UnityEngine.Graphics.Blit(source, destination); return; }
            effect.SetFloat("_Gamma", Value);
            UnityEngine.Graphics.Blit(source, destination, effect);
        }
        private void OnDestroy() { if (effect) Destroy(effect); }
    }
}
