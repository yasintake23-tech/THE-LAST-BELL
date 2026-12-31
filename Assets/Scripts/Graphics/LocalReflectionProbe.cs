using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Graphics
{
    /// <summary>
    /// One camera-local probe that is re-rendered when the local environment
    /// changes. Room probes baked per area are impossible here because every
    /// zone is generated at build time, and a static probe would keep reflecting
    /// the corridor behind a closed door. A camera follower with scripting
    /// refresh costs one six-face render per zone change instead of per frame,
    /// and it is what gives metal, glass and wet floors an interior env map.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class LocalReflectionProbe : MonoBehaviour
    {
        private static LocalReflectionProbe instance;

        private ReflectionProbe probe;
        private bool pending;
        private float nextRender;
        private float currentIntensity;
        private bool interior;
        private Renderer[] hidden = System.Array.Empty<Renderer>();

        private const int UiLayer = 5;
        private const int OpeningReflectionLayer = 29;

        /// <summary>Queues a capture on the next frame that allows one.</summary>
        public static void Request(float intensity = -1f)
        {
            if (instance == null) return;
            if (intensity >= 0f) instance.currentIntensity = intensity;
            instance.pending = true;
        }

        /// <summary>
        /// Selects the capture environment. A roofed room must not reflect the
        /// skybox through its own ceiling, which is what a probe pinned to
        /// <see cref="ReflectionProbeClearFlags.Skybox"/> did, so an interior
        /// capture clears to the authored ambient instead.
        /// </summary>
        public static void Request(bool roofed, float intensity = -1f)
        {
            if (instance == null) return;
            instance.interior = roofed;
            if (intensity >= 0f) instance.currentIntensity = intensity;
            instance.pending = true;
        }

        private void OnEnable()
        {
            instance = this;
            if (probe == null) probe = Create();
            probe.enabled = true;
            probe.intensity = .35f;
            currentIntensity = .35f;
            pending = true;
            nextRender = 0f;
        }

        private void OnDisable()
        {
            if (instance == this) instance = null;
            if (probe != null) probe.enabled = false;
        }

        private void LateUpdate()
        {
            if (probe == null) return;
            // Sit at eye height rather than exactly on the camera so the capture
            // is not dominated by the near clip of the player's own body.
            probe.transform.position = transform.position + transform.forward * .2f;
            probe.intensity = Mathf.Lerp(probe.intensity, currentIntensity, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));

            if (!pending || Time.unscaledTime < nextRender) return;
            pending = false;
            // One capture per quarter second at most: zone crossings can fire
            // several requests while the player walks through a doorway.
            nextRender = Time.unscaledTime + .25f;
            Capture();
        }

        private void Capture()
        {
            probe.clearFlags = interior ? ReflectionProbeClearFlags.SolidColor : ReflectionProbeClearFlags.Skybox;
            probe.backgroundColor = interior
                ? Color.Lerp(RenderSettings.ambientSkyColor, RenderSettings.ambientGroundColor, .5f)
                : RenderSettings.fogColor;
            // The probe sits inside the character, so the actor's own skin and
            // clothing would otherwise be the brightest thing in every interior
            // reflection. They are hidden for the single captured frame only.
            HideActor(true);
            probe.RenderProbe();
            HideActor(false);
        }

        // Only the character rig is hidden, and only when the hierarchy above this
        // camera really is a character. A camera parented straight to a scene root
        // would otherwise black out the whole world for the capture frame.
        private bool ShouldHideActor => transform.root.GetComponent<CharacterController>() != null
            || transform.root.GetComponentInChildren<CharacterController>() != null;

        private void HideActor(bool state)
        {
            if (state)
            {
                if (!ShouldHideActor) return;
                hidden = transform.root.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < hidden.Length; i++)
                {
                    if (hidden[i] == null || !hidden[i].enabled) { hidden[i] = null; continue; }
                    hidden[i].enabled = false;
                }
                return;
            }
            for (int i = 0; i < hidden.Length; i++)
                if (hidden[i] != null) hidden[i].enabled = true;
            hidden = System.Array.Empty<Renderer>();
        }

        private ReflectionProbe Create()
        {
            var go = new GameObject("Local_Environment_Probe");
            go.transform.SetParent(transform, false);
            var created = go.AddComponent<ReflectionProbe>();
            created.mode = ReflectionProbeMode.Realtime;
            created.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            created.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            created.resolution = Application.isMobilePlatform ? 64 : 128;
            created.hdr = true;
            created.size = new Vector3(60f, 40f, 60f);
            created.center = Vector3.zero;
            created.nearClipPlane = .05f;
            created.farClipPlane = 220f;
            created.shadowDistance = 40f;
            // UI and the opening's reflection-only layer must never end up inside a
            // gameplay reflection.
            created.cullingMask = ~((1 << UiLayer) | (1 << OpeningReflectionLayer));
            created.clearFlags = ReflectionProbeClearFlags.Skybox;
            created.boxProjection = false;
            created.importance = 1;
            created.intensity = .35f;
            return created;
        }
    }
}
