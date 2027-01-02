using System.Collections.Generic;
using UnityEngine;
// The project owns a TheLastBell.Graphics namespace. It wins simple-name lookup
// inside TheLastBell.* (even over a file-scope using alias), so every call below
// is fully qualified.

namespace TheLastBell.Cinematics
{
    // Cinematic finishing chain for the realtime opening. The component owns the
    // whole frame as an explicit multi-pass graph instead of one composite:
    //
    //   surface setup -> screen reflections -> atmosphere -> bloom pyramid
    //   -> anamorphic streak -> composite
    //
    // Every stage can be switched off per quality profile, so a Galaxy A56 budget
    // drops reflections and the streak without changing the remaining stages.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class OpeningGrade : MonoBehaviour
    {
        public bool driving, mobile;
        public bool bloom = true;
        public bool reflections = true;
        public bool atmosphere = true;
        public bool wetSurfaces = true;
        public bool occlusion = true;
        public bool edgeSmoothing = true;
        public bool anamorphic = true;
        public Color hazeColor = new Color(.30f, .36f, .43f);
        public Color sunColor = new Color(1f, .93f, .84f);
        public Vector3 sunDirection = new Vector3(.28f, -.42f, .86f);
        public float fogDensity = .0075f, fogHeight = 0f, fogFalloff = .08f, sunScatter = .55f;

        // A complete set of finishing parameters. Gameplay swaps between an
        // interior and an exterior profile of this struct every frame, so the
        // whole look can be interpolated without touching the stage code.
        public struct Profile
        {
            public float occlusion, ssaoRadius, ssaoIntensity, contactLength, fxaa;
            public float bloomThreshold, bloomKnee, bloomIntensity;
            public float exposure, tonemap, saturation, vibrance, contrast;
            public float vignette, grain, aberration, sharpen;
            public float dof, focusDepth, focusRange;
            public float wetness, wetGloss, reflectionStrength, reflectionThickness;
            public float haze, warmShift;
            public int ssrSteps;

            public static Profile Lerp(Profile a, Profile b, float t)
            {
                t = Mathf.Clamp01(t);
                Profile p = a;
                p.occlusion = Mathf.Lerp(a.occlusion, b.occlusion, t);
                p.ssaoRadius = Mathf.Lerp(a.ssaoRadius, b.ssaoRadius, t);
                p.ssaoIntensity = Mathf.Lerp(a.ssaoIntensity, b.ssaoIntensity, t);
                p.contactLength = Mathf.Lerp(a.contactLength, b.contactLength, t);
                p.fxaa = Mathf.Lerp(a.fxaa, b.fxaa, t);
                p.bloomThreshold = Mathf.Lerp(a.bloomThreshold, b.bloomThreshold, t);
                p.bloomKnee = Mathf.Lerp(a.bloomKnee, b.bloomKnee, t);
                p.bloomIntensity = Mathf.Lerp(a.bloomIntensity, b.bloomIntensity, t);
                p.exposure = Mathf.Lerp(a.exposure, b.exposure, t);
                p.tonemap = Mathf.Lerp(a.tonemap, b.tonemap, t);
                p.saturation = Mathf.Lerp(a.saturation, b.saturation, t);
                p.vibrance = Mathf.Lerp(a.vibrance, b.vibrance, t);
                p.contrast = Mathf.Lerp(a.contrast, b.contrast, t);
                p.vignette = Mathf.Lerp(a.vignette, b.vignette, t);
                p.grain = Mathf.Lerp(a.grain, b.grain, t);
                p.aberration = Mathf.Lerp(a.aberration, b.aberration, t);
                p.sharpen = Mathf.Lerp(a.sharpen, b.sharpen, t);
                p.dof = Mathf.Lerp(a.dof, b.dof, t);
                p.focusDepth = Mathf.Lerp(a.focusDepth, b.focusDepth, t);
                p.focusRange = Mathf.Lerp(a.focusRange, b.focusRange, t);
                p.wetness = Mathf.Lerp(a.wetness, b.wetness, t);
                p.wetGloss = Mathf.Lerp(a.wetGloss, b.wetGloss, t);
                p.reflectionStrength = Mathf.Lerp(a.reflectionStrength, b.reflectionStrength, t);
                p.reflectionThickness = Mathf.Lerp(a.reflectionThickness, b.reflectionThickness, t);
                p.haze = Mathf.Lerp(a.haze, b.haze, t);
                p.warmShift = Mathf.Lerp(a.warmShift, b.warmShift, t);
                p.ssrSteps = Mathf.RoundToInt(Mathf.Lerp(a.ssrSteps, b.ssrSteps, t));
                return p;
            }
        }

        /// <summary>Optional externally driven profile; null keeps the authored cinematic look.</summary>
        public Profile? overrideProfile;

        private Material material;
        private Shader cachedShader;
        private Camera view;
        private readonly List<RenderTexture> borrowed = new List<RenderTexture>();

        private void OnEnable()
        {
            view = GetComponent<Camera>();
            if (view) view.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.DepthNormals;
        }

        private static bool reported;

        private void EnsureMaterial()
        {
            var shader = Resources.Load<Shader>("OpeningGrade");
            if (shader == cachedShader && material) return;
            cachedShader = shader;
            if (material) { if (Application.isPlaying) Destroy(material); else DestroyImmediate(material); material = null; }
#if UNITY_EDITOR
            // A shader that failed to compile still reports isSupported, and every
            // blit through it paints Unity's error shader over the frame. Detect it
            // once, say exactly which lines failed, and pass the image through.
            if (shader && UnityEditor.ShaderUtil.ShaderHasError(shader))
            {
                if (!reported) Debug.LogError("[OpeningGrade] Shader failed to compile, grading disabled:\n" + ShaderReport());
                reported = true;
                return;
            }
#endif
            if (shader && shader.isSupported) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            else if (!reported) { Debug.LogError("[OpeningGrade] Shader missing or unsupported, grading disabled."); reported = true; }
        }

#if UNITY_EDITOR
        // Only a real compile error fails a build. Warnings (an implicit truncation,
        // an unused register) are normal in a hand written chain, so they are logged
        // and ignored instead of being reported as the gate's failure text.
        public static string ShaderReport()
        {
            var shader = Resources.Load<Shader>("OpeningGrade");
            if (!shader) return "OpeningGrade shader not found in Resources.";
            bool failed = UnityEditor.ShaderUtil.ShaderHasError(shader);
            var text = new System.Text.StringBuilder();
            var messages = UnityEditor.ShaderUtil.GetShaderMessages(shader);
            if (messages != null)
                foreach (var message in messages)
                {
                    string line = message.severity + " " + message.platform + " line " + message.line + ": " + message.message;
                    text.AppendLine(line);
                    if (!failed) Debug.LogWarning("[OpeningGrade] shader warning " + line);
                }
            if (!failed) return string.Empty;
            return text.Length == 0 ? "shader reports an error with no message" : text.ToString();
        }
#endif

        private RenderTexture Acquire(int width, int height, RenderTextureFormat format)
        {
            var texture = RenderTexture.GetTemporary(Mathf.Max(1, width), Mathf.Max(1, height), 0, format);
            texture.filterMode = FilterMode.Bilinear;
            borrowed.Add(texture);
            return texture;
        }

        private void Release()
        {
            foreach (var texture in borrowed) RenderTexture.ReleaseTemporary(texture);
            borrowed.Clear();
        }

        /// <summary>Authored cinematic profile for the realtime opening shots.</summary>
        public Profile CinematicProfile()
        {
            var p = new Profile();
            p.occlusion = driving ? (mobile ? .16f : .28f) : 0f;
            // .76 sat under the unsharp overshoot on every bright edge, so bloom was
            // ringing a white halo around wipers, fences and the canopy silhouette -
            // the "salt" the owner saw was bloom fuzz, not rain. Only genuine HDR
            // highlights (lamps, wet glints, sky break) clear .92.
            p.bloomThreshold = mobile ? .95f : .92f;
            p.bloomKnee = .22f;
            p.bloomIntensity = bloom ? (mobile ? .22f : .38f) : 0f;
            // The real 9a2d4f8 capture set measured luma 45-64/255, saturation
            // ~10/100, 0.0% clipped highlights and 0.0% crushed blacks: the shots
            // were underexposed and nearly monochrome while holding plenty of
            // headroom. The measured frames are the calibration, not a guess.
            p.exposure = driving ? (mobile ? 1.16f : 1.22f) : (mobile ? 1.16f : 1.26f);
            p.tonemap = mobile ? .80f : .86f;
            p.saturation = mobile ? 1.20f : 1.28f;
            p.vibrance = mobile ? .32f : .42f;
            p.contrast = mobile ? .10f : .15f;
            p.vignette = mobile ? .12f : .20f;
            // Film grain and fringing are texture; the previous values were heavy
            // enough to hide the surface detail the shot was rebuilt for.
            p.grain = driving ? 0f : (mobile ? .002f : .004f);
            p.aberration = driving ? 0f : (mobile ? 0f : .00012f);
            // Unsharp at .34 turned one-pixel texture noise and the thin scanned
            // foliage into white sparkle, and the overshoot fed the bloom halo.
            // Detail reconstruction now only restores the contrast the half-res
            // reflection and quarter-res atmosphere passes removed.
            p.sharpen = driving ? .12f : (mobile ? .07f : .11f);
            p.warmShift = driving ? .55f : .30f;
            p.dof = !driving && !mobile ? .22f : 0f;
            p.focusDepth = 1.35f;
            p.focusRange = 1.6f;
            p.wetness = wetSurfaces ? (mobile ? .70f : .90f) : 0f;
            p.wetGloss = mobile ? 56f : 118f;
            p.reflectionStrength = mobile ? .60f : 1.05f;
            p.reflectionThickness = mobile ? 1.4f : 2.6f;
            p.haze = driving ? .16f : (mobile ? .245f : .300f);
            p.ssaoRadius = driving ? .58f : .38f;
            p.ssaoIntensity = occlusion ? (mobile ? .48f : .65f) : 0f;
            p.contactLength = driving ? (mobile ? .16f : .24f) : 0f;
            p.fxaa = mobile ? .40f : .55f;
            p.ssrSteps = mobile ? 22 : 40;
            // Neutral interior grade: warm/cool separation comes from the actual lamps.
            // Preserve the entire drive profile and gameplay overrides.
            if (!driving)
            {
                p.exposure = mobile ? 1.38f : 1.42f;
                p.tonemap = .72f;
                p.saturation = 1.08f;
                p.vibrance = .12f;
                p.contrast = .035f;
                p.bloomThreshold = 1.05f;
                p.bloomKnee = .30f;
                p.bloomIntensity = bloom ? (mobile ? .14f : .19f) : 0f;
                p.vignette = .07f;
                p.grain = p.aberration = p.dof = p.wetness = p.haze = 0f;
                p.sharpen = .055f;
                p.warmShift = .12f;
                p.ssaoRadius = .24f;
                p.ssaoIntensity = occlusion ? .22f : 0f;
                p.occlusion = p.contactLength = 0f;
            }
            return p;
        }

        private void Configure()
        {
            Profile p = overrideProfile ?? CinematicProfile();

            material.SetFloat("_Drive", driving ? 1 : 0);
            material.SetFloat("_Occlusion", occlusion ? p.occlusion : 0f);
            material.SetFloat("_BloomThreshold", p.bloomThreshold);
            material.SetFloat("_BloomKnee", p.bloomKnee);
            material.SetFloat("_BloomIntensity", bloom ? p.bloomIntensity : 0f);
            material.SetFloat("_Exposure", p.exposure);
            material.SetFloat("_Tonemap", p.tonemap);
            material.SetFloat("_Saturation", p.saturation);
            material.SetFloat("_Vibrance", p.vibrance);
            material.SetFloat("_Contrast", p.contrast);
            material.SetFloat("_Vignette", p.vignette);
            material.SetFloat("_Grain", p.grain);
            material.SetFloat("_Aberration", p.aberration);
            material.SetFloat("_Sharpen", p.sharpen);
            material.SetFloat("_HazeStrength", p.haze);
            material.SetFloat("_WarmShift", p.warmShift);
            material.SetFloat("_Dof", p.dof);
            material.SetFloat("_FocusDepth", p.focusDepth);
            material.SetFloat("_FocusRange", p.focusRange);

            material.SetFloat("_Wetness", wetSurfaces ? p.wetness : 0f);
            material.SetFloat("_WetGloss", p.wetGloss);
            material.SetFloat("_ReflectionStrength", p.reflectionStrength);
            material.SetFloat("_ReflectionThickness", p.reflectionThickness);
            material.SetInt("_SsrSteps", Mathf.Max(6, p.ssrSteps));

            material.SetFloat("_Atmosphere", atmosphere ? 1f : 0f);
            material.SetFloat("_FogDensity", atmosphere ? fogDensity : 0f);
            material.SetFloat("_FogHeight", fogHeight);
            material.SetFloat("_FogFalloff", fogFalloff);
            material.SetFloat("_SunScatter", sunScatter);
            material.SetVector("_SunDir", sunDirection.normalized);
            material.SetVector("_SunColor", sunColor);

            material.SetFloat("_SsaoRadius", p.ssaoRadius);
            material.SetFloat("_SsaoIntensity", occlusion ? p.ssaoIntensity : 0f);
            material.SetFloat("_ContactLength", p.contactLength);
            material.SetFloat("_FxaaStrength", p.fxaa);

            var haze = hazeColor; haze.a = 1f;
            material.SetColor("_HazeColor", haze);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            EnsureMaterial();
            if (!material) { UnityEngine.Graphics.Blit(source, destination); return; }
            Configure();

            int width = source.width, height = source.height;
            var hdr = RenderTextureFormat.ARGBHalf;
            borrowed.Clear();

            // 0 - surface setup: half res on desktop, quarter on mobile.
            var setup = Acquire(width / (mobile ? 4 : 2), height / (mobile ? 4 : 2), hdr);
            UnityEngine.Graphics.Blit(source, setup, material, 0);
            material.SetTexture("_SetupTex", setup);

            // 0b - ambient occlusion and sun contact shadows in one target.
            Texture occlusionTexture = Texture2D.whiteTexture;
            if (occlusion)
            {
                // Half float B stores normalized eye depth for the edge-aware resolve.
                var ao = Acquire(width / (mobile ? 4 : 2), height / (mobile ? 4 : 2), hdr);
                UnityEngine.Graphics.Blit(source, ao, material, 8);
                occlusionTexture = ao;
            }
            material.SetTexture("_AoTex", occlusionTexture);

            // 1 - screen-space reflections. Mobile runs the same pass at quarter
            // resolution with a short march, so wet streets keep a moving
            // reflection instead of a probe that pops in chunks.
            Texture reflection = Texture2D.blackTexture;
            if (reflections)
            {
                int divisor = mobile ? 4 : 2;
                var ssr = Acquire(Mathf.Max(1, width / divisor), Mathf.Max(1, height / divisor), hdr);
                UnityEngine.Graphics.Blit(source, ssr, material, 1);
                reflection = ssr;
            }
            material.SetTexture("_SsrTex", reflection);

            // 2 - atmosphere, marched at quarter resolution.
            Texture fog = Texture2D.blackTexture;
            if (atmosphere)
            {
                var volume = Acquire(width / 4, height / 4, hdr);
                UnityEngine.Graphics.Blit(source, volume, material, 2);
                fog = volume;
            }
            material.SetTexture("_FogTex", fog);

            // 3-5 - bloom pyramid with a Karis prefilter, box downsample, tent upsample.
            Texture bloomTexture = Texture2D.blackTexture;
            if (bloom)
            {
                int mips = mobile ? (driving ? 2 : 3) : 4;
                var bloomFormat = mobile && driving ? RenderTextureFormat.ARGB32 : hdr;
                var chain = new RenderTexture[mips];
                int w = width / 2, h = height / 2;
                chain[0] = Acquire(w, h, bloomFormat);
                UnityEngine.Graphics.Blit(source, chain[0], material, 3);
                for (int i = 1; i < mips; i++)
                {
                    w = Mathf.Max(1, w / 2); h = Mathf.Max(1, h / 2);
                    chain[i] = Acquire(w, h, bloomFormat);
                    UnityEngine.Graphics.Blit(chain[i - 1], chain[i], material, 4);
                }
                for (int i = mips - 2; i >= 0; i--)
                    UnityEngine.Graphics.Blit(chain[i + 1], chain[i], material, 5);
                bloomTexture = chain[0];

                if (anamorphic && !mobile)
                {
                    var streak = Acquire(width / 2, height / 2, hdr);
                    UnityEngine.Graphics.Blit(chain[0], streak, material, 6);
                    // Additive merge: the streak alone used to replace the pyramid.
                    UnityEngine.Graphics.Blit(streak, chain[0], material, 10);
                }
            }
            material.SetTexture("_BloomTex", bloomTexture);

            // 7 - composite.
            if (edgeSmoothing)
            {
                var composite = Acquire(width, height, mobile ? RenderTextureFormat.ARGB32 : hdr);
                UnityEngine.Graphics.Blit(source, composite, material, 7);
                // 8 - edge reconstruction on the finished frame.
                UnityEngine.Graphics.Blit(composite, destination, material, 9);
            }
            else
            {
                UnityEngine.Graphics.Blit(source, destination, material, 7);
            }
            Release();
        }

        private void OnDisable()
        {
            Release();
            if (!material) return;
            if (Application.isPlaying) Destroy(material); else DestroyImmediate(material);
            material = null;
        }
    }
}
