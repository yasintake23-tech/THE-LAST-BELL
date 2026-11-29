using System;
using TheLastBell.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    public sealed class DocumentBag : MonoBehaviour
    {
        private static readonly Color CanvasColor = new(.075f, .085f, .085f, 1);
        private static readonly Color Ink = new(.88f, .84f, .72f, 1);
        private RectTransform safe;
        private RectTransform content;
        private CanvasGroup group;
        private float openness;

        public void Open()
        {
            gameObject.SetActive(true);
            if (safe == null) Build();
            ShowList();
            openness = 0;
            group.alpha = 0;
        }

        private void Update()
        {
            openness = Mathf.MoveTowards(openness, 1f, Time.unscaledDeltaTime * 7f);
            group.alpha = openness;
        }

        private void Build()
        {
            var image = gameObject.AddComponent<Image>();
            image.color = CanvasColor;
            Place((RectTransform)transform, Vector2.zero, Vector2.one);
            group = gameObject.AddComponent<CanvasGroup>();
            safe = Panel(transform, "Güvenli alan", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Label(safe, "ÇANTA", new(.07f, .81f), new(.68f, .96f), 32);
            Button(safe, "KAPAT", new(.78f, .83f), new(.94f, .94f), () => gameObject.SetActive(false));
            content = Panel(safe, "İçerik", new(.06f, .07f), new(.94f, .80f));
        }

        private void ShowList()
        {
            Clear();
            Label(content, ReportTutorial.Pending ? "Belgeler  /  Rapor 1: Resepsiyon’u aç." : "Belgeler", new(0, .81f), new(1, 1), 23);
            var documents = Resources.LoadAll<CollectedDocument>("Documents");
            Array.Sort(documents, (a, b) => string.CompareOrdinal(a.id, b.id));
            var mask = Panel(content, "Belge listesi", new(0, 0), new(1, .79f));
            mask.gameObject.AddComponent<RectMask2D>();
            var scroll = mask.gameObject.AddComponent<ScrollRect>();
            var rows = Panel(mask, "Belgeler", new(0, 1), new(1, 1));
            rows.pivot = new Vector2(.5f, 1);
            int count = 0;
            foreach (var data in documents)
            {
                if (!data.IsCollected) continue;
                var row = Panel(rows, data.id, new(0, 1), new(1, 1));
                row.pivot = new Vector2(.5f, 1);
                row.offsetMin = new Vector2(0, -count * 84 - 76);
                row.offsetMax = new Vector2(-12, -count * 84);
                var thumb = Panel(row, "Önizleme", new(.018f, .12f), new(.10f, .88f)).gameObject.AddComponent<RawImage>();
                thumb.texture = data.page;
                var entry = Button(row, data.title, new(.13f, .06f), new(1f, .94f), () => Read(data));
                if (data.id == CollectedDocument.ReceptionId) ReportTutorial.Highlight(entry, ReportTutorial.Pending);
                count++;
            }
            rows.sizeDelta = new Vector2(0, count * 84);
            scroll.content = rows;
            scroll.viewport = mask;
            scroll.horizontal = false;
            if (count == 0) Label(content, "Henüz belge toplanmadı.", new(0, .42f), new(1, .66f), 20);
        }

        private void Read(CollectedDocument data)
        {
            if (data.id == CollectedDocument.ReceptionId && ReportTutorial.Pending)
                HattesProgress.Commit(HattesProgress.Tutorial);
            Clear();
            Button(content, "GERİ", new(0, .84f), new(.17f, 1), ShowList);
            var printed = Panel(content, data.title, new(.21f, 0), new(.98f, 1)).gameObject.AddComponent<RawImage>();
            printed.texture = data.page;
            var fit = printed.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = data.page != null ? (float)data.page.width / data.page.height : .75f;
            // Landscape phones read the exact text in the side column while retaining the physical facsimile.
            printed.transform.SetParent(Panel(content, "Rapor sayfası", new(.20f, 0), new(.55f, 1)), false);
            Label(content, data.title, new(.57f, .82f), new(1, .99f), 24);
            Label(content, data.body, new(.57f, .18f), new(1, .81f), 20);
            Label(content, data.author, new(.57f, .03f), new(1, .17f), 18);
        }

        private void Clear()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private static RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Place(rect, min, max);
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Label(Transform host, string text, Vector2 min, Vector2 max, int size)
        {
            var label = Panel(host, "Metin", min, max).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = text; label.color = Ink; label.fontSize = size;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 14; label.resizeTextMaxSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
        }

        private static Button Button(Transform host, string text, Vector2 min, Vector2 max, Action action)
        {
            var panel = Panel(host, text, min, max).gameObject;
            var image = panel.AddComponent<Image>();
            image.color = new Color(.15f, .19f, .18f, 1);
            var button = panel.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action());
            Label(panel.transform, text, new(.09f, 0), new(.97f, 1), 19);
            return button;
        }
    }
}
