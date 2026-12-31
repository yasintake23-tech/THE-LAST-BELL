using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.UI
{
    /// <summary>Windows grafik profili ve ekran ayarlarını tek bir yerde uygular.</summary>
    public static class DesktopGraphicsSettings
    {
        public const string QualityPref = "TLB_PC_QualityPreset";
        public const string ResolutionPref = "TLB_PC_Resolution";
        public const string DisplayModePref = "TLB_PC_DisplayMode";
        public const string ShadowPref = "TLB_PC_ShadowQuality";
        public const string ShadowDistancePref = "TLB_PC_ShadowDistance";
        public const string TexturePref = "TLB_PC_TextureQuality";
        public const string AntiAliasingPref = "TLB_PC_AntiAliasing";
        public const string AoPref = "TLB_PC_AmbientOcclusion";
        public const string ReflectionPref = "TLB_PC_ReflectionQuality";
        public const string LodPref = "TLB_PC_ViewDistance";
        public const string FovPref = "TLB_PC_FOV";
        public const string VsyncPref = "TLB_PC_VSync";
        public const string FpsPref = "TLB_PC_FPS";

        public static bool IsDesktop => !Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer;
        public static readonly string[] QualityNames = { "Düşük", "Orta", "Yüksek", "Ultra" };
        public static readonly int[] FpsOptions = { 30, 60, 120, 144, -1 };

        public static void ApplySaved()
        {
            if (!IsDesktop) return;
            // The shipped default used to be "Orta", which also switched realtime
            // reflection probes off, so a fresh install had no specular environment
            // at all. High is the visual baseline the game is meant to ship with.
            int preset = Mathf.Clamp(PlayerPrefs.GetInt(QualityPref, 2), 0, 3);
            ApplyPreset(preset, false);
            ApplyIndividualSettings();
            if (PlayerPrefs.HasKey(ResolutionPref)) ApplyResolution(PlayerPrefs.GetInt(ResolutionPref), PlayerPrefs.GetInt(DisplayModePref, 1));
            ApplyFrameRate(PlayerPrefs.GetInt(FpsPref, 1), PlayerPrefs.GetInt(VsyncPref, 0));
            ApplyFov(PlayerPrefs.GetFloat(FovPref, 60f));
        }

        public static void ApplyPreset(int preset, bool save)
        {
            if (!IsDesktop) return;
            preset = Mathf.Clamp(preset, 0, 3);
            // The existing authored lighting is retained. Only runtime quality knobs change.
            QualitySettings.shadows = preset == 0 ? ShadowQuality.Disable : ShadowQuality.All;
            QualitySettings.shadowResolution = preset switch
            {
                0 => ShadowResolution.Low,
                1 => ShadowResolution.Medium,
                2 => ShadowResolution.High,
                _ => ShadowResolution.VeryHigh
            };
            QualitySettings.shadowProjection = ShadowProjection.CloseFit;
            QualitySettings.shadowDistance = new[] { 28f, 45f, 70f, 110f }[preset];
            QualitySettings.shadowCascades = preset < 2 ? 2 : 4;
            QualitySettings.lodBias = new[] { .6f, .9f, 1.25f, 1.6f }[preset];
            QualitySettings.maximumLODLevel = 0;
            QualitySettings.anisotropicFiltering = preset == 0 ? AnisotropicFiltering.Enable : AnisotropicFiltering.ForceEnable;
            QualitySettings.globalTextureMipmapLimit = preset == 0 ? 1 : 0;
            QualitySettings.realtimeReflectionProbes = preset >= 1;
            QualitySettings.pixelLightCount = new[] { 2, 4, 6, 8 }[preset];
            QualitySettings.antiAliasing = new[] { 0, 2, 4, 8 }[preset];
            if (save)
            {
                PlayerPrefs.SetInt(QualityPref, preset);
                PlayerPrefs.SetInt(ShadowPref, preset);
                PlayerPrefs.SetInt(TexturePref, preset);
                PlayerPrefs.SetInt(AntiAliasingPref, QualitySettings.antiAliasing);
                PlayerPrefs.SetFloat(ShadowDistancePref, QualitySettings.shadowDistance);
                PlayerPrefs.SetInt(ReflectionPref, preset >= 1 ? 1 : 0);
                PlayerPrefs.SetInt(LodPref, preset);
                PlayerPrefs.Save();
            }
        }

        public static void ApplyIndividualSettings()
        {
            if (!IsDesktop) return;
            int shadow = Mathf.Clamp(PlayerPrefs.GetInt(ShadowPref, PlayerPrefs.GetInt(QualityPref, 1)), 0, 3);
            QualitySettings.shadows = shadow == 0 ? ShadowQuality.Disable : ShadowQuality.All;
            QualitySettings.shadowResolution = (ShadowResolution)shadow;
            QualitySettings.shadowCascades = shadow < 2 ? 2 : 4;
            QualitySettings.shadowDistance = Mathf.Clamp(PlayerPrefs.GetFloat(ShadowDistancePref, new[] { 28f, 45f, 70f, 110f }[shadow]), 15f, 150f);
            QualitySettings.globalTextureMipmapLimit = Mathf.Clamp(PlayerPrefs.GetInt(TexturePref, 1), 0, 3) == 0 ? 1 : 0;
            QualitySettings.antiAliasing = Mathf.Clamp(PlayerPrefs.GetInt(AntiAliasingPref, QualitySettings.antiAliasing), 0, 8);
            QualitySettings.realtimeReflectionProbes = PlayerPrefs.GetInt(ReflectionPref, 1) > 0;
            QualitySettings.lodBias = Mathf.Lerp(.55f, 1.7f, Mathf.Clamp01(PlayerPrefs.GetInt(LodPref, 1) / 3f));
        }

        public static void ApplyResolution(int index, int displayMode)
        {
            if (!IsDesktop) return;
            Resolution[] resolutions = Screen.resolutions;
            if (resolutions == null || resolutions.Length == 0) return;
            index = Mathf.Clamp(index, 0, resolutions.Length - 1);
            Resolution r = resolutions[index];
            FullScreenMode mode = displayMode switch
            {
                1 => FullScreenMode.FullScreenWindow,
                2 => FullScreenMode.Windowed,
                _ => FullScreenMode.ExclusiveFullScreen
            };
            Screen.fullScreenMode = mode;
            Screen.SetResolution(r.width, r.height, mode, r.refreshRateRatio);
            PlayerPrefs.SetInt(ResolutionPref, index);
            PlayerPrefs.SetInt(DisplayModePref, displayMode);
            PlayerPrefs.Save();
        }

        public static void ApplyFrameRate(int index, int vsync)
        {
            if (!IsDesktop) return;
            index = Mathf.Clamp(index, 0, FpsOptions.Length - 1);
            QualitySettings.vSyncCount = vsync > 0 ? 1 : 0;
            Application.targetFrameRate = FpsOptions[index];
            PlayerPrefs.SetInt(FpsPref, index);
            PlayerPrefs.SetInt(VsyncPref, vsync > 0 ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void ApplyFov(float fov)
        {
            if (!IsDesktop) return;
            fov = Mathf.Clamp(fov, 55f, 95f);
            foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (camera.CompareTag("MainCamera") || camera.enabled) camera.fieldOfView = fov;
            PlayerPrefs.SetFloat(FovPref, fov);
            PlayerPrefs.Save();
        }
    }
}
