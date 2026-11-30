using TheLastBell.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    internal static class FacilityUI
    {
        public static readonly Color Ink = new(.94f, .91f, .84f);
        public static readonly Color Muted = new(.69f, .74f, .71f);
        public static readonly Color Accent = new(.90f, .73f, .45f);
        public static readonly Color Frame = new(.069f, .092f, .094f, .99f);
        public static readonly Color Recess = new(.039f, .055f, .058f, .97f);
        public static readonly Color Control = new(.137f, .179f, .173f);
        public static readonly Color Selected = new(.36f, .31f, .22f);
        private static AudioSource feedback;

        public static RectTransform Region(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Image Surface(GameObject host, Color color, bool intercept = false)
        {
            var background = host.GetComponent<Image>() ?? host.AddComponent<Image>();
            background.color = color;
            background.raycastTarget = intercept;
            return background;
        }

        public static void Rule(Transform host, Vector2 start, Vector2 end, Color color)
        {
            Surface(Region(host, "Kenar", start, end).gameObject, color);
        }

        public static Text Text(Transform host, string name, string value, Vector2 min, Vector2 max, int size,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var label = Region(host, name, min, max).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = value;
            label.alignment = alignment;
            label.fontSize = size;
            label.color = Ink;
            label.raycastTarget = false;
            return label;
        }

        public static Button Button(RectTransform host, Color color)
        {
            var image = Surface(host.gameObject, color, true);
            var button = host.GetComponent<Button>() ?? host.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.94f, .89f, .77f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.69f, .62f, .49f);
            colors.disabledColor = new Color(.67f, .69f, .68f, .63f);
            colors.fadeDuration = .11f;
            button.colors = colors;
            return button;
        }

        public static void Cue(Transform host, bool confirm = false)
        {
            if (feedback == null)
            {
                var canvas = host.GetComponentInParent<Canvas>();
                if (canvas == null) return;
                feedback = canvas.gameObject.AddComponent<AudioSource>();
                feedback.playOnAwake = false;
                feedback.spatialBlend = 0f;
                feedback.priority = 80;
            }
            SecurityTerminalAudio.Play(feedback, confirm ? SecurityTerminalAudio.Cue.Confirm : SecurityTerminalAudio.Cue.Select,
                confirm ? .17f : .18f);
        }

        public static RectTransform Scroll(Transform host, string name, Vector2 min, Vector2 max)
        {
            var viewport = Region(host, name, min, max);
            Surface(viewport.gameObject, Recess, true);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var content = Region(viewport, "Satırlar", new Vector2(0,1), Vector2.one);
            content.pivot = new Vector2(.5f, 1);
            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(18, 18, 12, 12);
            column.spacing = 10;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }
    }
}
