using System;
using UnityEngine;
using TheLastBell.Interaction;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    internal sealed class SecurityTerminalDisplay
    {
        private static readonly Color Ink = new Color(0.77f, 0.89f, 0.82f);
        private static readonly Color Dim = new Color(0.44f, 0.63f, 0.55f);
        private static readonly Color Amber = new Color(0.96f, 0.75f, 0.44f);
        private static readonly Color Surface = new Color(0.025f, 0.069f, 0.055f);
        private static readonly Color[] Signals =
        {
            new Color(0.20f, 0.54f, 1f), new Color(1f, 0.79f, 0.26f),
            new Color(0.99f, 0.34f, 0.31f), new Color(0.30f, 0.86f, 0.53f)
        };
        private static readonly string[] Names = { "MAVİ", "SARI", "KIRMIZI", "YEŞİL" };
        private static readonly string[] Symbols = { "●", "▲", "■", "◆" };
        private readonly Canvas canvas;
        private readonly RectTransform root;
        private readonly GraphicRaycaster raycaster;
        private readonly Text title, status, content, footer, meterLabel, indicatorText;
        private readonly Image bar, indicator;
        private readonly Image[] cards = new Image[4];
        private readonly RawImage device;
        private readonly Vector2 neutral = new Vector2(0f, 65f);
        private GameObject hud;
        private Text hudText;
        private int currentLevel = -1;
        private bool canDrag, pointerDragging, returning, diagnosing;
        private string roundCaption;
        public bool IsBooting { get; private set; }
        public Vector2 DevicePosition => device.rectTransform.anchoredPosition;

        public SecurityTerminalDisplay(Transform anchor, Texture2D icon, Action<int> submit)
        {
            root = Rect("Feştek_Terminal_Display", anchor, Vector2.zero, new Vector2(960, 600));
            root.localScale = Vector3.one * 0.0008f;
            canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            raycaster = root.gameObject.AddComponent<GraphicRaycaster>();
            raycaster.enabled = false;

            Panel(root, "Phosphor", Vector2.zero, root.sizeDelta, Surface);
            for (int i = -270; i < 293; i += 21)
                Panel(root, "Scanline", new Vector2(0f, i), new Vector2(959f, 1.2f), new Color(0.29f, 0.53f, 0.37f, 0.11f));
            Panel(root, "Header divider", new Vector2(0, 194), new Vector2(878, 2), Dim);
            title = Label(root, "", new Vector2(0, 228), new Vector2(875, 57), 41);
            title.fontStyle = FontStyle.Bold;
            status = Label(root, "", new Vector2(0, 277), new Vector2(875, 28), 20, Dim);
            content = Label(root, "", new Vector2(0, 0), new Vector2(875, 359), 34);
            footer = Label(root, "", new Vector2(0, -254), new Vector2(875, 71), 27, Amber);
            meterLabel = Label(root, "", new Vector2(0, 141), new Vector2(875, 46), 28, Amber);
            bar = Panel(root, "Progress", new Vector2(0, 109), new Vector2(688, 5), Amber);
            indicator = Panel(root, "Current color", new Vector2(0, -30), new Vector2(307, 60), Surface);
            indicatorText = Label(indicator.rectTransform, "", Vector2.zero, new Vector2(302, 57), 34);
            device = Rect("Dijital Feştek", root, neutral, new Vector2(163, 147)).gameObject.AddComponent<RawImage>();
            device.texture = icon;
            device.raycastTarget = false;

            for (int i = 0; i < cards.Length; i++)
            {
                var card = Panel(root, Names[i], new Vector2(-332 + i * 221.3f, -134), new Vector2(195, 90), Signals[i]);
                cards[i] = card;
                Label(card.rectTransform, Symbols[i] + "  " + Names[i], Vector2.zero, new Vector2(192, 88), 26, Ink);
            }

            device.rectTransform.SetAsLastSibling();
            var gesture = device.gameObject.AddComponent<EventTrigger>();
            var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener(data =>
            {
                if (!canDrag || data is not PointerEventData pointer) return;
                pointerDragging = true;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pointer.position, pointer.pressEventCamera, out var point))
                    MoveDevice(new Vector2(Mathf.Clamp(point.x, -427f, 427f), Mathf.Clamp(point.y, -178f, 113f)));
            });
            gesture.triggers.Add(drag);
            var end = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
            end.callback.AddListener(data =>
            {
                pointerDragging = false;
                if (!canDrag || data is not PointerEventData pointer) return;
                for (int i = 0; i < cards.Length; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(cards[i].rectTransform, pointer.position, pointer.pressEventCamera)) continue;
                    submit(i);
                    return;
                }
                StartReturn();
            });
            gesture.triggers.Add(end);
        }

        private void StartReturn()
        {
            var terminal = root.GetComponentInParent<FestekSecurityTerminal>();
            if (terminal != null) terminal.StartCoroutine(ReturnDevice());
        }

        private System.Collections.IEnumerator ReturnDevice()
        {
            returning = true;
            Vector2 start = DevicePosition;
            for (float t = 0; canDrag && !pointerDragging && t < 0.23f; t += Time.unscaledDeltaTime)
            {
                MoveDevice(Vector2.Lerp(start, neutral, Mathf.SmoothStep(0f, 1f, t / 0.23f)));
                yield return null;
            }
            if (canDrag && !pointerDragging) MoveDevice(neutral);
            returning = false;
        }

        public void AllowTouch(Camera camera, bool enabled)
        {
            canvas.worldCamera = camera;
            raycaster.enabled = enabled;
        }

        private void Reset(string heading, string connection)
        {
            IsBooting = false;
            diagnosing = false;
            returning = false;
            title.text = heading;
            status.text = "HARPUT  /  TERMİNAL 01                                      " + connection;
            content.text = "";
            footer.text = "";
            meterLabel.gameObject.SetActive(false);
            bar.gameObject.SetActive(false);
            indicator.gameObject.SetActive(false);
            device.gameObject.SetActive(false);
            SetDrag(false);
            foreach (var card in cards) card.gameObject.SetActive(false);
        }

        public void Standby()
        {
            Reset("", "");
            status.text = "";
            indicator.color = Surface;
            footer.text = "<color=#3d6d59>SİNYAL YOK</color>";
        }

        public void Boot()
        {
            Reset("TERMİNAL BAŞLATILIYOR", "BAĞLI");
            IsBooting = true;
            content.text = "Arabirim yükleniyor…";
            bar.gameObject.SetActive(true);
            SetBootProgress(0f);
        }

        public void SetBootProgress(float progress)
        {
            bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(1f, Mathf.Clamp01(progress) * 688f), 5);
        }

        public void Menu(string[] items, int selected)
        {
            Reset("ERİŞİM TERMİNALİ", "BAĞLI");
            var lines = new string[items.Length];
            for (int i = 0; i < items.Length; i++)
                lines[i] = i == selected ? "<color=#f5c777>›  " + items[i] + "</color>" : "    " + items[i];
            content.text = string.Join("\n\n", lines);
            footer.text = "Yön tuşlarıyla seç  /  BAS ile onayla";
        }

        public void Readout(string heading, string text, bool showDevice, bool back = true)
        {
            Reset(heading, "BAĞLI");
            content.text = text;
            if (showDevice)
            {
                device.gameObject.SetActive(true);
                MoveDevice(new Vector2(310f, -133f));
            }
            footer.text = back ? "›  Geri" : "";
        }

        public void Diagnostic(float progress, string state)
        {
            if (!diagnosing)
            {
                Reset("DONANIM TARAMASI", "BAĞLI");
                diagnosing = true;
            }
            content.text = state;
            meterLabel.gameObject.SetActive(true);
            bar.gameObject.SetActive(true);
            SetUpgradePercent(progress);
            footer.text = "›  Geri";
        }

        public void BeginRound(int round, int completed)
        {
            Reset("KAPI YETKİSİ GÜNCELLEME", $"Tur {round}/{SecurityMemorySequence.TotalRounds}");
            meterLabel.gameObject.SetActive(true);
            bar.gameObject.SetActive(true);
            SetUpgradePercent((float)completed / SecurityMemorySequence.TotalRounds);
            foreach (var card in cards) card.gameObject.SetActive(true);
            device.gameObject.SetActive(true);
            indicator.gameObject.SetActive(true);
            MoveDevice(neutral);
            Highlight(-1);
            SelectTarget(0);
        }

        public void Caption(string text)
        {
            roundCaption = text;
            footer.text = text + "     /     Geri";
        }

        public void SetUpgradePercent(float progress)
        {
            progress = Mathf.Clamp01(progress);
            meterLabel.text = Mathf.RoundToInt(progress * 100f) + "%";
            bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(1f, progress * 688f), 5);
        }

        public void Highlight(int color)
        {
            indicator.color = color < 0 ? new Color(0.095f, 0.19f, 0.14f) : Signals[color] * 0.65f;
            indicatorText.text = color < 0 ? "—" : Symbols[color] + "   " + Names[color];
        }

        public void SelectTarget(int selected)
        {
            for (int i = 0; i < cards.Length; i++)
                cards[i].color = Signals[i] * (i == selected ? 0.82f : 0.36f);
            footer.text = selected == 4 ? "›  Geri  •  BAS" : roundCaption + "     /     Geri";
        }

        public void SetDrag(bool enabled)
        {
            canDrag = enabled;
            device.raycastTarget = enabled;
            if (!enabled) pointerDragging = false;
        }

        public void Hover(float time)
        {
            if (!canDrag || pointerDragging || returning) return;
            MoveDevice(neutral + Vector2.up * (Mathf.Sin(time * 1.65f) * 7f));
            device.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.51f) * 3f);
        }
        public void MoveDevice(Vector2 where) => device.rectTransform.anchoredPosition = where;
        public Vector2 TargetPosition(int color) => cards[color].rectTransform.anchoredPosition;

        public void CreateClearanceHud()
        {
            var gameHud = GameObject.Find("Gameplay_HUD_Canvas");
            if (gameHud == null || hud != null) return;
            var safe = Rect("Security_HUD_SafeArea", gameHud.transform, Vector2.zero, Vector2.zero);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.gameObject.AddComponent<SafeAreaFitter>();
            hud = safe.gameObject;
            var item = Panel(safe, "Feştek_Güvenlik_Düzeyi", new Vector2(0, -26), new Vector2(373, 44), new Color(0.025f, 0.051f, 0.047f, 0.8f));
            item.rectTransform.anchorMin = item.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            hudText = Label(item.rectTransform, "", Vector2.zero, item.rectTransform.sizeDelta, 22);
            currentLevel = -1;
            hud.SetActive(false);
        }

        public void SetClearance(int level)
        {
            if (hud == null || currentLevel == level) return;
            currentLevel = level;
            hud.SetActive(level > 0);
            hudText.text = "Feştek Güvenlik Seviyesi: " + level;
        }

        public void RemoveClearanceHud()
        {
            if (hud != null) UnityEngine.Object.Destroy(hud);
            hud = null;
        }

        internal static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 dimensions)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            return rect;
        }

        internal static Image Panel(Transform parent, string name, Vector2 at, Vector2 size, Color color)
        {
            var image = Rect(name, parent, at, size).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        internal static Text Label(Transform parent, string text, Vector2 at, Vector2 size, int fontSize, Color? tint = null)
        {
            var label = Rect("Metin", parent, at, size).gameObject.AddComponent<Text>();
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = fontSize;
            label.color = tint ?? Ink;
            label.raycastTarget = false;
            return label;
        }
    }
}
