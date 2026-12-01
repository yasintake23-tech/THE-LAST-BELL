using System;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    public sealed class DocumentBag : MonoBehaviour
    {
        private RectTransform safe, inventoryPage, notesPage;
        private CanvasGroup group, tabTransition;
        private Button inventoryTab, notesTab;
        private PlayerInventory inventory;
        private Action close, resume;
        private bool readingTutorialReport;
        private Button dismissButton;
        private MobileInventoryPanel itemPanel;

        public void Open(PlayerInventory owner, bool showNotes, Action closeBag, Action resumeGameplay)
        {
            inventory = owner;
            close = closeBag;
            resume = resumeGameplay;
            if (safe == null) Build();
            gameObject.SetActive(true);
            readingTutorialReport = false;
            SelectTab(showNotes && !ReportTutorial.Pending);
            group.alpha = 0;
            FacilityUI.Cue(transform);
        }

        private void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 8f);
            if (tabTransition != null && tabTransition.alpha < 1f)
                tabTransition.alpha = Mathf.MoveTowards(tabTransition.alpha, 1f, Time.unscaledDeltaTime * 4f);
            if (dismissButton != null) dismissButton.interactable = !ReportTutorial.Pending;
            if (inventoryTab != null) inventoryTab.interactable = !ReportTutorial.Pending;
            if (Input.GetKeyDown(KeyCode.Escape) && !ReportTutorial.Pending) close();
        }

        private void Build()
        {
            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            FacilityUI.Surface(gameObject, new Color(.024f,.040f,.042f,.99f), true);
            group = gameObject.AddComponent<CanvasGroup>();
            safe = FacilityUI.Region(transform, "Güvenli alan", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var frame = FacilityUI.Region(safe, "Çanta çerçevesi", new Vector2(.07f,.075f), new Vector2(.93f,.94f));
            FacilityUI.Surface(frame.gameObject, FacilityUI.Recess);
            FacilityUI.Rule(frame, new Vector2(0,.989f), Vector2.one, FacilityUI.Accent);
            var heading = FacilityUI.Text(frame, "Başlık", "ÇANTA", new Vector2(.036f,.82f), new Vector2(.64f,.985f), 43);
            heading.fontStyle = FontStyle.Bold;
            var dismiss = Command(frame, "ÇIK", new Vector2(.80f,.842f), new Vector2(.963f,.965f), () => close());
            dismiss.image.color = FacilityUI.Frame;
            dismissButton = dismiss;
            inventoryTab = Command(frame, "ENVANTER", new Vector2(.036f,.663f), new Vector2(.345f,.802f), () => SelectTab(false));
            notesTab = Command(frame, "NOTLAR", new Vector2(.354f,.663f), new Vector2(.663f,.802f), () => SelectTab(true));
            FacilityUI.Rule(frame, new Vector2(.036f,.646f), new Vector2(.963f,.650f), FacilityUI.Selected);
            inventoryPage = FacilityUI.Region(frame, "Envanter sayfası", new Vector2(.036f,.046f), new Vector2(.963f,.623f));
            notesPage = FacilityUI.Region(frame, "Notlar sayfası", new Vector2(.036f,.046f), new Vector2(.963f,.623f));
            inventoryPage.gameObject.AddComponent<CanvasGroup>();
            notesPage.gameObject.AddComponent<CanvasGroup>();
        }

        private void SelectTab(bool notes)
        {
            if (ReportTutorial.Pending && readingTutorialReport) return;
            if (ReportTutorial.Pending && !notes)
            {
                inventoryTab.image.color = FacilityUI.Control; notesTab.image.color = FacilityUI.Selected;
                inventoryPage.gameObject.SetActive(false); notesPage.gameObject.SetActive(true);
                Clear(notesPage);
                FacilityUI.Text(notesPage, "Öğretici", "NOTLAR sekmesine dokun.", new Vector2(.04f,.22f), new Vector2(.96f,.78f), 30);
                ReportTutorial.Highlight(notesTab, true);
                return;
            }
            ReportTutorial.Highlight(notesTab, false);
            inventoryTab.image.color = notes ? FacilityUI.Control : FacilityUI.Selected;
            notesTab.image.color = notes ? FacilityUI.Selected : FacilityUI.Control;
            inventoryPage.gameObject.SetActive(!notes);
            notesPage.gameObject.SetActive(notes);
            tabTransition = (notes ? notesPage : inventoryPage).GetComponent<CanvasGroup>();
            tabTransition.alpha = .58f;
            if (notes) ShowNotes();
            else if (itemPanel == null)
            {
                itemPanel = inventoryPage.gameObject.AddComponent<MobileInventoryPanel>();
                itemPanel.Bind(inventory, () => resume());
            }
        }

        private void ShowNotes()
        {
            Clear(notesPage);
            var label = FacilityUI.Text(notesPage, "Notlar başlığı",
                ReportTutorial.Pending ? "Rapor 1: Resepsiyon’u aç." : "Toplanan belgeler",
                new Vector2(0,.84f), Vector2.one, 25);
            label.color = FacilityUI.Accent;
            var list = FacilityUI.Scroll(notesPage, "Belge listesi", Vector2.zero, new Vector2(1,.80f));
            var documents = Resources.LoadAll<CollectedDocument>("Documents");
            Array.Sort(documents, (a, b) => string.CompareOrdinal(a.id, b.id));
            int count = 0;
            foreach (var data in documents)
            {
                if (!data.IsCollected || (ReportTutorial.Pending && data.id != CollectedDocument.ReceptionId)) continue;
                var row = FacilityUI.Region(list, data.id, Vector2.zero, Vector2.one);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 104;
                var entry = FacilityUI.Button(row, FacilityUI.Control);
                var thumb = FacilityUI.Region(row, "Belge önizlemesi", new Vector2(.025f,.10f), new Vector2(.10f,.90f)).gameObject.AddComponent<RawImage>();
                thumb.texture = data.page;
                thumb.raycastTarget = false;
                if (data.page != null) FitPage(thumb, data.page);
                FacilityUI.Text(row, "Belge adı", data.title, new Vector2(.13f,0), new Vector2(.96f,1), 26);
                entry.onClick.AddListener(() => { FacilityUI.Cue(transform, true); Read(data); });
                if (data.id == CollectedDocument.ReceptionId) ReportTutorial.Highlight(entry, ReportTutorial.Pending);
                count++;
            }
            if (count == 0)
                FacilityUI.Text(notesPage, "Boş liste", "Henüz belge toplanmadı.", new Vector2(.04f,.24f), new Vector2(.92f,.65f), 24);
        }

        private void Read(CollectedDocument data)
        {
            readingTutorialReport = data.id == CollectedDocument.ReceptionId && ReportTutorial.Pending;
            Clear(notesPage);
            var back = Command(notesPage, readingTutorialReport ? "ÇIK" : "GERİ", new Vector2(0,.76f), new Vector2(.17f,1), () =>
            {
                if (readingTutorialReport)
                {
                    HattesProgress.Commit(HattesProgress.Tutorial);
                    readingTutorialReport = false;
                    resume();
                    return;
                }
                readingTutorialReport = false;
                ShowNotes();
            });
            ReportTutorial.Highlight(back, readingTutorialReport);
            if (data.page != null)
            {
                var display = FacilityUI.Region(notesPage, "Basılı rapor", new Vector2(.19f,0), new Vector2(.46f,1));
                var page = FacilityUI.Region(display, "Rapor kâğıdı", Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
                page.texture = data.page;
                page.raycastTarget = false;
                FitPage(page, data.page);
            }
            var text = FacilityUI.Scroll(notesPage, "Rapor metni", new Vector2(.48f,0), Vector2.one);
            AddReadingParagraph(text, data.title, 27, true);
            AddReadingParagraph(text, data.body, 29);
            AddReadingParagraph(text, data.author, 22);
        }

        private static void FitPage(RawImage image, Texture page)
        {
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)page.width / page.height;
        }

        private static void AddReadingParagraph(Transform parent, string value, int size, bool heading = false)
        {
            var label = FacilityUI.Text(parent, "Rapor satırı", value, Vector2.zero, Vector2.one, size);
            label.lineSpacing = 1.22f;
            if (heading)
            {
                label.fontStyle = FontStyle.Bold;
                label.color = FacilityUI.Accent;
            }
        }

        internal static void Clear(Transform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private static Button Command(Transform host, string caption, Vector2 min, Vector2 max, Action action)
        {
            var panel = FacilityUI.Region(host, caption, min, max);
            var command = FacilityUI.Button(panel, FacilityUI.Control);
            FacilityUI.Text(panel, "Etiket", caption, Vector2.zero, Vector2.one, 24, TextAnchor.MiddleCenter).fontStyle = FontStyle.Bold;
            command.onClick.AddListener(() => { FacilityUI.Cue(panel); action(); });
            return command;
        }
    }
}
