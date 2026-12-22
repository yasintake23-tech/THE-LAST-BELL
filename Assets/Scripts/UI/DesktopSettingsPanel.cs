using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    /// <summary>Windows ana menüsünde çalışma zamanında oluşturulan Türkçe grafik paneli.</summary>
    public sealed class DesktopSettingsPanel : MonoBehaviour
    {
        private static DesktopSettingsPanel installed;
        private Transform content;

        public static void Install(GameObject host)
        {
            if (!DesktopGraphicsSettings.IsDesktop || host == null || installed != null) return;
            installed = host.GetComponent<DesktopSettingsPanel>() ?? host.AddComponent<DesktopSettingsPanel>();
            installed.Build();
        }

        private void Build()
        {
            if (content != null) return;
            var root = new GameObject("Windows_Graphics_Settings", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            root.transform.SetParent(transform, false);
            content = root.transform;
            var rect = (RectTransform)root.transform;
            rect.anchorMin = new Vector2(.08f, .08f); rect.anchorMax = new Vector2(.92f, .92f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var layout = root.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            root.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            AddTitle("WINDOWS AYARLARI");
            AddDropdown("Ekran çözünürlüğü", ResolutionLabels(), PlayerPrefs.GetInt(DesktopGraphicsSettings.ResolutionPref, 0), i => DesktopGraphicsSettings.ApplyResolution(i, PlayerPrefs.GetInt(DesktopGraphicsSettings.DisplayModePref, 0)));
            AddDropdown("Ekran modu", new[] { "Tam ekran", "Kenarlıksız tam ekran", "Pencereli" }, PlayerPrefs.GetInt(DesktopGraphicsSettings.DisplayModePref, 0), i => DesktopGraphicsSettings.ApplyResolution(PlayerPrefs.GetInt(DesktopGraphicsSettings.ResolutionPref, 0), i));
            AddDropdown("Grafik kalitesi", DesktopGraphicsSettings.QualityNames, PlayerPrefs.GetInt(DesktopGraphicsSettings.QualityPref, 1), i => DesktopGraphicsSettings.ApplyPreset(i, true));
            AddDropdown("Gölge kalitesi", new[] { "Kapalı / düşük", "Orta", "Yüksek", "Ultra 4096" }, PlayerPrefs.GetInt(DesktopGraphicsSettings.ShadowPref, 1), i => { PlayerPrefs.SetInt(DesktopGraphicsSettings.ShadowPref, i); DesktopGraphicsSettings.ApplyIndividualSettings(); PlayerPrefs.Save(); });
            AddSlider("Gölge mesafesi", 15f, 150f, PlayerPrefs.GetFloat(DesktopGraphicsSettings.ShadowDistancePref, 45f), value => { PlayerPrefs.SetFloat(DesktopGraphicsSettings.ShadowDistancePref, value); DesktopGraphicsSettings.ApplyIndividualSettings(); });
            AddDropdown("Doku kalitesi", new[] { "Düşük", "Orta", "Yüksek", "Ultra" }, PlayerPrefs.GetInt(DesktopGraphicsSettings.TexturePref, 1), i => { PlayerPrefs.SetInt(DesktopGraphicsSettings.TexturePref, i); DesktopGraphicsSettings.ApplyIndividualSettings(); PlayerPrefs.Save(); });
            AddDropdown("Kenar yumuşatma", new[] { "Kapalı", "2x MSAA", "4x MSAA", "8x MSAA" }, Mathf.Clamp(PlayerPrefs.GetInt(DesktopGraphicsSettings.AntiAliasingPref, 2) / 2, 0, 3), i => { PlayerPrefs.SetInt(DesktopGraphicsSettings.AntiAliasingPref, i == 0 ? 0 : i * 2); DesktopGraphicsSettings.ApplyIndividualSettings(); PlayerPrefs.Save(); });
            AddDropdown("Ortam gölgelendirmesi", new[] { "Kapalı", "Açık" }, PlayerPrefs.GetInt(DesktopGraphicsSettings.AoPref, 1), i => { PlayerPrefs.SetInt(DesktopGraphicsSettings.AoPref, i); Shader.SetGlobalFloat("_TLB_AmbientOcclusion", i); PlayerPrefs.Save(); });
            AddDropdown("Yansıma kalitesi", new[] { "Kapalı", "Açık" }, PlayerPrefs.GetInt(DesktopGraphicsSettings.ReflectionPref, 1), i => { PlayerPrefs.SetInt(DesktopGraphicsSettings.ReflectionPref, i); DesktopGraphicsSettings.ApplyIndividualSettings(); PlayerPrefs.Save(); });
            AddDropdown("Görüş mesafesi", new[] { "Düşük", "Orta", "Yüksek", "Ultra" }, PlayerPrefs.GetInt(DesktopGraphicsSettings.LodPref, 1), i => { PlayerPrefs.SetInt(DesktopGraphicsSettings.LodPref, i); DesktopGraphicsSettings.ApplyIndividualSettings(); PlayerPrefs.Save(); });
            AddSlider("Görüş açısı (FOV)", 55f, 95f, PlayerPrefs.GetFloat(DesktopGraphicsSettings.FovPref, 60f), DesktopGraphicsSettings.ApplyFov);
            AddDropdown("Dikey senkronizasyon", new[] { "Kapalı", "Açık" }, PlayerPrefs.GetInt(DesktopGraphicsSettings.VsyncPref, 0), i => DesktopGraphicsSettings.ApplyFrameRate(PlayerPrefs.GetInt(DesktopGraphicsSettings.FpsPref, 1), i));
            AddDropdown("FPS sınırı", new[] { "30", "60", "120", "144", "Sınırsız" }, PlayerPrefs.GetInt(DesktopGraphicsSettings.FpsPref, 1), i => DesktopGraphicsSettings.ApplyFrameRate(i, PlayerPrefs.GetInt(DesktopGraphicsSettings.VsyncPref, 0)));
            AddTitle("KONTROLLER");
            AddSlider("Mouse hassasiyeti", .2f, 6f, PlayerPrefs.GetFloat("TLB_PC_MouseSensitivity", 2f), value => { PlayerPrefs.SetFloat("TLB_PC_MouseSensitivity", value); PlayerPrefs.Save(); UnityEngine.Object.FindAnyObjectByType<TheLastBell.Player.FirstPersonController>()?.ApplyDesktopInputSettings(); });
            AddDropdown("Y eksenini ters çevir", new[] { "Kapalı", "Açık" }, PlayerPrefs.GetInt("TLB_PC_InvertY", 0), i => { PlayerPrefs.SetInt("TLB_PC_InvertY", i); PlayerPrefs.Save(); UnityEngine.Object.FindAnyObjectByType<TheLastBell.Player.FirstPersonController>()?.ApplyDesktopInputSettings(); });
            AddDropdown("Çömelme", new[] { "Basılı tut", "Aç/kapat" }, PlayerPrefs.GetInt("TLB_PC_CrouchToggle", 1) == 1 ? 1 : 0, i => { PlayerPrefs.SetInt("TLB_PC_CrouchToggle", i); PlayerPrefs.Save(); });
            AddDropdown("Koşma", new[] { "Basılı tut", "Aç/kapat" }, PlayerPrefs.GetInt("TLB_PC_SprintToggle", 0), i => DesktopInputRouter.SetSprintToggle(i == 1));
        }

        private string[] ResolutionLabels()
        {
            var resolutions = Screen.resolutions;
            if (resolutions == null || resolutions.Length == 0) return new[] { "Varsayılan" };
            var labels = new string[resolutions.Length];
            for (int i = 0; i < resolutions.Length; i++) labels[i] = $"{resolutions[i].width} x {resolutions[i].height} ({resolutions[i].refreshRateRatio.value:0} Hz)";
            return labels;
        }

        private void AddTitle(string text)
        {
            var go = new GameObject(text, typeof(RectTransform)); go.transform.SetParent(content, false);
            var label = go.AddComponent<TextMeshProUGUI>(); label.text = text; label.fontSize = 22; label.color = FacilityUI.Accent; label.alignment = TextAlignmentOptions.Center;
            var le = go.AddComponent<LayoutElement>(); le.preferredHeight = 32;
        }

        private void AddDropdown(string title, string[] values, int selected, System.Action<int> changed)
        {
            var row = NewRow(title);
            var button = row.AddComponent<Button>();
            var label = new GameObject("Value", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(row.transform, false); label.fontSize = 15; label.color = FacilityUI.Accent; label.alignment = TextAlignmentOptions.MidlineRight;
            var labelLayout = label.gameObject.AddComponent<LayoutElement>(); labelLayout.minWidth = 170; labelLayout.preferredWidth = 210;
            int current = Mathf.Clamp(selected, 0, values.Length - 1);
            void Refresh() => label.text = values[current];
            Refresh();
            button.onClick.AddListener(() => { current = (current + 1) % values.Length; Refresh(); changed(current); });
        }

        private void AddSlider(string title, float min, float max, float value, System.Action<float> changed)
        {
            var row = NewRow(title); var slider = row.AddComponent<Slider>(); slider.minValue = min; slider.maxValue = max; slider.SetValueWithoutNotify(Mathf.Clamp(value, min, max)); slider.onValueChanged.AddListener(changed.Invoke);
            var track = new GameObject("Track", typeof(RectTransform), typeof(Image)); track.transform.SetParent(row.transform, false);
            var trackRect = (RectTransform)track.transform; trackRect.anchorMin = new Vector2(.52f, .25f); trackRect.anchorMax = new Vector2(.96f, .75f); trackRect.offsetMin = trackRect.offsetMax = Vector2.zero;
            track.GetComponent<Image>().color = new Color(.18f, .20f, .23f, 1f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(track.transform, false);
            var fillRect = (RectTransform)fill.transform; fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = new Vector2(.5f, 1f); fillRect.offsetMin = fillRect.offsetMax = Vector2.zero; fill.GetComponent<Image>().color = FacilityUI.Accent;
            slider.fillRect = fillRect;
        }

        private GameObject NewRow(string title)
        {
            var row = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement)); row.transform.SetParent(content, false);
            row.GetComponent<Image>().color = new Color(.04f, .05f, .06f, .82f);
            row.GetComponent<LayoutElement>().preferredHeight = 38;
            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>(); label.transform.SetParent(row.transform, false); label.text = title; label.fontSize = 16; label.color = FacilityUI.Ink; label.alignment = TextAlignmentOptions.MidlineLeft; label.raycastTarget = false;
            var labelLayout = label.gameObject.AddComponent<LayoutElement>(); labelLayout.minWidth = 250; labelLayout.flexibleWidth = 1;
            return row;
        }
    }
}
