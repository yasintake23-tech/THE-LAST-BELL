using System.Collections.Generic;
using UnityEngine;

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
        public static string ShaderReport()
        {
            var shader = Resources.Load<Shader>("OpeningGrade");
            if (!shader) return "OpeningGrade shader not found in Resources.";
            var messages = UnityEditor.ShaderUtil.GetShaderMessages(shader);
            if (messages == null || messages.Length == 0)
                return UnityEditor.ShaderUtil.ShaderHasError(shader) ? "shader reports an error with no message" : string.Empty;
            var text = new System.Text.StringBuilder();
            foreach (var message in messages)
                text.AppendLine(message.severity + " " + message.platform + " line " + message.line + ": " + message.message);
            return text.ToString();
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

        private void Configure()
        {
            material.SetFloat("_Drive", driving ? 1 : 0);
            material.SetFloat("_Occlusion", mobile ? .26f : .46f);
            material.SetFloat("_BloomThreshold", mobile ? .86f : .76f);
            material.SetFloat("_BloomKnee", .26f);
            material.SetFloat("_BloomIntensity", bloom ? (mobile ? .32f : .52f) : 0f);
            material.SetFloat("_Exposure", mobile ? 1.02f : 1.05f);
            material.SetFloat("_Tonemap", mobile ? .60f : .78f);
            material.SetFloat("_Saturation", mobile ? 1.01f : 1.05f);
            material.SetFloat("_Contrast", mobile ? .07f : .11f);
            material.SetFloat("_Vignette", mobile ? .20f : .30f);
            material.SetFloat("_Grain", mobile ? .009f : .016f);
            material.SetFloat("_Aberration", mobile ? .0008f : .0016f);
            material.SetFloat("_HazeStrength", mobile ? .46f : .58f);
            material.SetFloat("_WarmShift", driving ? .55f : .30f);
            // Interior rack focus; the drive keeps a deep, sharp field.
            material.SetFloat("_Dof", !driving && !mobile ? .55f : 0f);
            material.SetFloat("_FocusDepth", 1.35f);
            material.SetFloat("_FocusRange", 1.6f);

            // Wet-surface response. Mobile keeps the puddle darkening but uses a
            // wider, cheaper glint lobe and no depth-marched reflection.
            material.SetFloat("_Wetness", wetSurfaces ? (mobile ? .55f : .82f) : 0f);
            material.SetFloat("_WetGloss", mobile ? 48f : 96f);
            material.SetFloat("_ReflectionStrength", mobile ? .45f : .95f);
            material.SetFloat("_ReflectionThickness", mobile ? 1.4f : 2.6f);

            material.SetFloat("_Atmosphere", atmosphere ? 1f : 0f);
            material.SetFloat("_FogDensity", atmosphere ? fogDensity : 0f);
            material.SetFloat("_FogHeight", fogHeight);
            material.SetFloat("_FogFalloff", fogFalloff);
            material.SetFloat("_SunScatter", sunScatter);
            material.SetVector("_SunDir", sunDirection.normalized);
            material.SetVector("_SunColor", sunColor);

            // Occlusion, contact shadows and edge reconstruction. Mobile keeps the
            // occlusion at a wider radius so a quarter-res buffer still resolves
            // furniture contact instead of ringing around it.
            material.SetFloat("_SsaoRadius", mobile ? .82f : .62f);
            material.SetFloat("_SsaoIntensity", occlusion ? (mobile ? .72f : .95f) : 0f);
            material.SetFloat("_ContactLength", mobile ? .22f : .34f);
            material.SetFloat("_FxaaStrength", mobile ? .58f : .72f);

            var haze = hazeColor; haze.a = 1f;
            material.SetColor("_HazeColor", haze);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            EnsureMaterial();
            if (!material) { Graphics.Blit(source, destination); return; }
            Configure();

            int width = source.width, height = source.height;
            var hdr = RenderTextureFormat.ARGBHalf;
            borrowed.Clear();

            // 0 - surface setup: half res on desktop, quarter on mobile.
            var setup = Acquire(width / (mobile ? 4 : 2), height / (mobile ? 4 : 2), hdr);
            Graphics.Blit(source, setup, material, 0);
            material.SetTexture("_SetupTex", setup);

            // 0b - ambient occlusion and sun contact shadows in one target.
            Texture occlusionTexture = Texture2D.whiteTexture;
            if (occlusion)
            {
                var ao = Acquire(width / (mobile ? 4 : 2), height / (mobile ? 4 : 2), hdr);
                Graphics.Blit(source, ao, material, 8);
                occlusionTexture = ao;
            }
            material.SetTexture("_AoTex", occlusionTexture);

            // 1 - screen-space reflections, skipped entirely on mobile.
            Texture reflection = Texture2D.blackTexture;
            if (reflections && !mobile)
            {
                var ssr = Acquire(width / 2, height / 2, hdr);
                Graphics.Blit(source, ssr, material, 1);
                reflection = ssr;
            }
            material.SetTexture("_SsrTex", reflection);

            // 2 - atmosphere, marched at quarter resolution.
            Texture fog = Texture2D.blackTexture;
            if (atmosphere)
            {
                var volume = Acquire(width / 4, height / 4, hdr);
                Graphics.Blit(source, volume, material, 2);
                fog = volume;
            }
            material.SetTexture("_FogTex", fog);

            // 3-5 - bloom pyramid with a Karis prefilter, box downsample, tent upsample.
            Texture bloomTexture = Texture2D.blackTexture;
            if (bloom)
            {
                int mips = mobile ? 3 : 4;
                var chain = new RenderTexture[mips];
                int w = width / 2, h = height / 2;
                chain[0] = Acquire(w, h, hdr);
                Graphics.Blit(source, chain[0], material, 3);
                for (int i = 1; i < mips; i++)
                {
                    w = Mathf.Max(1, w / 2); h = Mathf.Max(1, h / 2);
                    chain[i] = Acquire(w, h, hdr);
                    Graphics.Blit(chain[i - 1], chain[i], material, 4);
                }
                for (int i = mips - 2; i >= 0; i--)
                    Graphics.Blit(chain[i + 1], chain[i], material, 5);
                bloomTexture = chain[0];

                if (anamorphic && !mobile)
                {
                    var streak = Acquire(width / 2, height / 2, hdr);
                    Graphics.Blit(chain[0], streak, material, 6);
                    bloomTexture = streak;
                }
            }
            material.SetTexture("_BloomTex", bloomTexture);

            // 7 - composite.
            if (edgeSmoothing)
            {
                var composite = Acquire(width, height, hdr);
                Graphics.Blit(source, composite, material, 7);
                // 8 - edge reconstruction on the finished frame.
                Graphics.Blit(composite, destination, material, 9);
            }
            else
            {
                Graphics.Blit(source, destination, material, 7);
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
