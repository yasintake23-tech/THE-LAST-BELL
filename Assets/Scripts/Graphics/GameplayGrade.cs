using TheLastBell.Cinematics;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastBell.Graphics
{
    // Keeps the finishing chain alive after the opening cinematic hands control
    // back to the player.
    //
    // The cinematic camera carried its own OpeningGrade and every stage was
    // switched off when that shot ended, so gameplay fell straight back to the
    // raw forward renderer: no tone mapping, no ambient occlusion, no
    // reflections, flat ambient and a striped sky. This component installs the
    // same multi-pass grade on the gameplay camera and drives it with two
    // authored profiles, one for roofed interiors and one for the rainy
    // exterior, blending between them as the player crosses a threshold.
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class GameplayGrade : MonoBehaviour
    {
        public const string CinematicScene = "OpeningCinematic";
        // The menu and the opening both drive their own authored finishing chain;
        // grading them with the gameplay profiles would double tone-map the frame.
        private static readonly string[] ExcludedScenes = { "OpeningCinematic", "MainMenu" };

        [SerializeField] private OpeningGrade grade;
        [SerializeField] private Camera view;
        [SerializeField] private RoomAtmosphere atmosphere;
        [SerializeField] private float blendSpeed = .8f;
        [SerializeField] private bool interior;

        private float blend;                 // 0 = interior, 1 = exterior
        private float nextRoofProbe;
        private bool roofed;
        private float averagedFrame = .0167f, slowFor, fastFor;
        private bool reduced;
        private Light sun;
        private float nextSunSearch;

        public bool IsInterior => interior;
        public float Blend => blend;
        public bool Reduced => reduced;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            InstallWithRetry();
        }

        private static MonoBehaviour retryHost;

        // Scenes that build their player at runtime do not always have a main
        // camera on the very first frame after load.
        private static void InstallWithRetry()
        {
            if (Install() != null) return;
            if (retryHost != null) return;
            var host = new GameObject("GameplayGradeBootstrap") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(host);
            retryHost = host.AddComponent<GameplayGradeBootstrap>();
            ((GameplayGradeBootstrap)retryHost).attempt = () => Install() != null;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install();

        /// <summary>Adds the grade to the gameplay camera of the active scene.</summary>
        public static GameplayGrade Install()
        {
            var scene = SceneManager.GetActiveScene();
            if (System.Array.IndexOf(ExcludedScenes, scene.name) >= 0) return null;
            if (FindAnyObjectByType<GameplayGrade>() != null) return null;
            var camera = Camera.main;
            if (camera == null) return null;
            var component = camera.GetComponent<GameplayGrade>();
            if (component == null) component = camera.gameObject.AddComponent<GameplayGrade>();
            component.Bind();
            return component;
        }

        private void Awake() => Bind();

        private void Bind()
        {
            if (view == null) view = GetComponent<Camera>();
            if (view == null) { enabled = false; return; }
            if (grade == null) grade = GetComponent<OpeningGrade>();
            if (grade == null) grade = gameObject.AddComponent<OpeningGrade>();
            grade.driving = false;
            grade.mobile = IsMobile;
            grade.reflections = !IsMobile;
            grade.atmosphere = true;
            grade.bloom = true;
            grade.occlusion = true;
            grade.edgeSmoothing = true;
            grade.anamorphic = !IsMobile;
            grade.wetSurfaces = true;
            if (atmosphere == null) atmosphere = GetComponent<RoomAtmosphere>();
            // The camera is a child of the player rig, and the authored zone volumes
            // live on the rig, so the parent lookup is the one that normally hits.
            if (atmosphere == null) atmosphere = GetComponentInParent<RoomAtmosphere>();
            view.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.DepthNormals;
            // Without HDR on the camera every blit runs on a clamped LDR frame, so
            // tone mapping, bloom thresholding and the reflection pass all operated
            // on values that were already crushed to 1.0.
            view.allowHDR = true;
            view.allowMSAA = !IsMobile;
            GradeBudget.Apply();
            if (GetComponent<LocalReflectionProbe>() == null)
                gameObject.AddComponent<LocalReflectionProbe>();
            blend = interior ? 0f : 1f;
        }

        public static bool IsMobile => Application.isMobilePlatform ||
            SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Time.timeScale > 0f && dt > 0f && dt < .25f)
            {
                averagedFrame = Mathf.Lerp(averagedFrame, dt, Mathf.Min(1f, dt * 2f));
                slowFor = averagedFrame > .0215f ? slowFor + dt : 0f;
                fastFor = averagedFrame < .0145f ? fastFor + dt : 0f;
                if (!reduced && slowFor > 1.5f) { reduced = true; slowFor = 0f; }
                else if (reduced && fastFor > 5f) { reduced = false; fastFor = 0f; }
            }

            bool wasInterior = interior;
            interior = ResolveInterior();
            if (interior != wasInterior)
            {
                // Indoor and outdoor reflections are different worlds: a room must
                // not mirror the skybox through its ceiling, and the courtyard must
                // not mirror a black room. Re-capture on the crossing itself.
                LocalReflectionProbe.Request(interior, interior ? .70f : .46f);
                GradeBudget.RefreshShadowBudget(interior);
            }
            blend = Mathf.MoveTowards(blend, interior ? 0f : 1f, Mathf.Max(.05f, blendSpeed) * dt);

            grade.overrideProfile = OpeningGrade.Profile.Lerp(
                GradeProfile.Interior(IsMobile, reduced),
                GradeProfile.Exterior(IsMobile, reduced),
                blend);
            grade.mobile = IsMobile;
            grade.reflections = !IsMobile && !reduced;
            grade.atmosphere = !interior && !(IsMobile && reduced);
            grade.anamorphic = !IsMobile && !reduced;
            grade.wetSurfaces = !IsMobile;

            // The grade owns the atmospheric haze; Unity's own fog is left to the
            // zone authoring so visibility inside a room is unchanged.
            grade.hazeColor = interior ? Color.Lerp(RenderSettings.fogColor*.55f,new Color(.034f,.040f,.049f),.55f) : RenderSettings.fogColor;
            grade.fogDensity = interior ? (IsMobile ? .00075f : .0010f) : (IsMobile ? .0026f : .0032f);
            grade.fogFalloff = .08f;
            grade.sunScatter = interior ? .10f : (IsMobile ? .25f : .40f);
            grade.sunColor = new Color(1f, .93f, .84f);
            // The haze has to know where the light comes from, or the forward
            // scattering term is painted into the wrong half of the sky.
            bool liveSun = ResolveSun() && sun.isActiveAndEnabled && sun.intensity > .02f;
            if (liveSun) grade.sunDirection = -sun.transform.forward;
            else
            {
                var profile = grade.overrideProfile.Value;
                profile.occlusion = 0f;
                profile.contactLength = 0f;
                grade.overrideProfile = profile;
            }

        }

        private bool ResolveSun()
        {
            if (sun != null) return true;
            if (Time.unscaledTime < nextSunSearch) return false;
            nextSunSearch = Time.unscaledTime + 2f;
            sun = RenderSettings.sun;
            if (sun != null) return true;
            // Generated scenes often carry the key light without registering it as
            // the environment sun, so fall back to the first directional light.
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type != LightType.Directional) continue;
                sun = lights[i];
                break;
            }
            return sun != null;
        }

        private bool ResolveInterior()
        {
            if (atmosphere != null)
            {
                if (atmosphere.isActiveAndEnabled) return atmosphere.IsInterior;
            }
            else if (Time.unscaledTime >= nextRoofProbe)
            {
                nextRoofProbe = Time.unscaledTime + .25f;
                roofed = ProbeRoof();
            }
            return roofed;
        }

        private bool ProbeRoof()
        {
            var origin = transform.position + Vector3.up * .4f;
            // Three parallel casts catch a ceiling the player stands under without
            // needing a trigger volume in every room of the facility.
            for (int i = 0; i < 3; i++)
            {
                float offset = (i - 1) * .55f;
                var from = origin + transform.right * offset;
                if (Physics.Raycast(from, Vector3.up, 26f, ~0, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        private void OnDisable()
        {
            if (grade != null) grade.overrideProfile = null;
        }
    }

    // The finishing chain costs bandwidth, so it has to be paid for on mobile.
    // Instead of dropping the grade, the device budget is trimmed where a phone
    // wastes it most: pixel lights per object, shadow reach and texture streaming.
    public static class GradeBudget
    {
        private static bool applied;
        private static float authoredShadowDistance;

        /// <summary>
        /// Interior and exterior want different shadow reach, and the authored
        /// value stays the ceiling so a tuned scene is never exceeded.
        /// </summary>
        public static void RefreshShadowBudget(bool interior)
        {
            if (authoredShadowDistance <= 0f)
                authoredShadowDistance = Mathf.Max(40f, QualitySettings.shadowDistance);
            bool mobile = GameplayGrade.IsMobile;
            float wanted = interior ? (mobile ? 42f : 60f) : (mobile ? 70f : 120f);
            QualitySettings.shadowDistance = Mathf.Min(wanted, authoredShadowDistance);
        }

        public static void Apply()
        {
            if (applied) return;
            applied = true;
            authoredShadowDistance = Mathf.Max(40f, QualitySettings.shadowDistance);
            bool mobile = GameplayGrade.IsMobile;
            if (mobile)
            {
                // The light and shadow budget stays with the player's quality
                // choice; only the texture-streaming and filtering defaults are
                // changed, and neither of them can cut quality the user picked.
                QualitySettings.realtimeReflectionProbes = true;
                QualitySettings.streamingMipmapsActive = true;
                QualitySettings.streamingMipmapsMemoryBudget = 384;
                QualitySettings.streamingMipmapsAddAllCameras = true;
            }
            else
            {
                QualitySettings.realtimeReflectionProbes = true;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                // Real 4x MSAA on top of the shader's FXAA edge pass. Mobile keeps
                // 0 samples: the forward pass there is fill-rate bound and the
                // shader edge pass already covers the visible stair-stepping.
                QualitySettings.antiAliasing = 4;
                QualitySettings.streamingMipmapsActive = true;
                QualitySettings.streamingMipmapsMemoryBudget = 1024;
                QualitySettings.streamingMipmapsAddAllCameras = true;
                // Four cascades instead of two: the courtyard, the corridor and the
                // gatehouse sit at very different distances, and two cascades spent
                // the whole budget on the near field and left the academy unshadowed.
                QualitySettings.shadowCascades = 4;
                QualitySettings.shadowProjection = ShadowProjection.StableFit;
                // The preset the player picked stays authoritative; Very High only
                // sharpens the map when the preset already asked for real shadows.
                if (QualitySettings.GetQualityLevel() >= 2)
                    QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            }
        }
    }

    // Unity can only AddComponent a top-level type, so the retry runner lives here
    // instead of inside GameplayGrade.
    internal sealed class GameplayGradeBootstrap : MonoBehaviour
    {
        internal System.Func<bool> attempt;
        private int frames;

        private void Update()
        {
            frames++;
            // Half a second is plenty: the camera is looked up by tag, so the cost
            // of waiting out a long cinematic is negligible next to giving up.
            if (frames % 30 != 0) return;
            if (attempt != null && attempt()) Destroy(gameObject);
        }
    }

    /// <summary>Authored gameplay finishing profiles, one per environment type.</summary>
    public static class GradeProfile
    {
        // A rainy exterior wants cold, wide contrast with working reflections and
        // real atmospheric depth. The old gameplay view had none of them.
        public static OpeningGrade.Profile Exterior(bool mobile, bool reduced)
        {
            var p = new OpeningGrade.Profile();
            p.occlusion = mobile ? .18f : .30f;
            p.ssaoRadius = mobile ? .58f : .62f;
            p.ssaoIntensity = mobile ? (reduced ? .40f : .55f) : .70f;
            p.contactLength = mobile ? .16f : .24f;
            p.fxaa = mobile ? .38f : .55f;
            p.bloomThreshold = mobile ? 1.15f : 1.05f;
            p.bloomKnee = .28f;
            p.bloomIntensity = mobile ? .10f : .22f;
            // Deliberately below the cinematic exposure: gameplay has no authored
            // shot composition, and the indoor zones were tuned under Gamma before the
            // project moved to Linear, so this stays conservative until a device pass.
            p.exposure = mobile ? 1.02f : 1.07f;
            p.tonemap = mobile ? .74f : .82f;
            p.saturation = mobile ? 1.18f : 1.24f;
            p.vibrance = mobile ? .42f : .55f;
            p.contrast = mobile ? .11f : .14f;
            p.vignette = mobile ? .14f : .22f;
            p.grain = 0f;
            p.aberration = 0f;
            p.sharpen = mobile ? .12f : .16f;
            p.dof = 0f;
            p.focusDepth = 2f;
            p.focusRange = 8f;
            p.wetness = mobile ? 0f : .50f;
            p.wetGloss = mobile ? 56f : 96f;
            p.reflectionStrength = mobile ? .60f : .95f;
            p.reflectionThickness = mobile ? 1.6f : 2.6f;
            p.haze = mobile ? .22f : .26f;
            p.warmShift = .18f;
            p.ssrSteps = mobile ? (reduced ? 14 : 22) : (reduced ? 26 : 40);
            return p;
        }

        // Roofed rooms need contact darkness in the corners, lamp-shaped bloom and
        // a touch more exposure lift, but no puddle reflections and much thinner
        // haze so the interior does not turn into a grey box.
        public static OpeningGrade.Profile Interior(bool mobile, bool reduced)
        {
            var p = new OpeningGrade.Profile();
            // Roofed interiors are lit by authored lamps; a fake sun contact
            // shadow in these rooms draws black halos around furniture.
            p.occlusion = 0f;
            p.ssaoRadius = mobile ? .36f : .42f;
            p.ssaoIntensity = mobile ? (reduced ? .32f : .46f) : .60f;
            p.contactLength = 0f;
            p.fxaa = mobile ? .30f : .50f;
            p.bloomThreshold = mobile ? 1.20f : 1.05f;
            p.bloomKnee = .32f;
            p.bloomIntensity = mobile ? .07f : .16f;
            p.exposure = mobile ? 1.02f : 1.06f;
            p.tonemap = mobile ? .76f : .84f;
            p.saturation = mobile ? 1.10f : 1.16f;
            p.vibrance = mobile ? .28f : .34f;
            p.contrast = mobile ? .07f : .10f;
            p.vignette = mobile ? .11f : .17f;
            p.grain = 0f;
            p.aberration = 0f;
            p.sharpen = mobile ? .08f : .12f;
            p.dof = 0f;
            p.focusDepth = 2f;
            p.focusRange = 8f;
            p.wetness = 0f;
            p.wetGloss = mobile ? 40f : 64f;
            p.reflectionStrength = mobile ? .25f : .35f;
            p.reflectionThickness = 1.2f;
            p.haze = mobile ? .09f : .11f;
            p.warmShift = .12f;
            p.ssrSteps = mobile ? (reduced ? 12 : 18) : (reduced ? 24 : 32);
            return p;
        }
    }
}
