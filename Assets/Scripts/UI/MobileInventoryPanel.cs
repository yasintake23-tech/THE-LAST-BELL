using TheLastBell.Interaction;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    public sealed class MobileInventoryPanel : MonoBehaviour
    {
        private PlayerInventory inventory;
        private ChapterObjectiveManager objectives;
        private Font font;
        private GameObject contents;
        private RectTransform menu;
        private CanvasGroup menuFade;
        private bool menuOpen;
        private Text equippedState;
        private Text itemCount;
        private GameObject previous;
        private GameObject next;
        private Text toggleLabel;
        private Text itemName;
        private Text description;
        private Text equipLabel;
        private Button equip;
        private Image icon;
        private int selectedIndex;
        private readonly Button[] selectionSlots = new Button[2];
        private readonly Text[] selectionLabels = new Text[2];
        private static readonly Color PanelColor = new Color(0.035f, 0.046f, 0.050f, 0.95f);
        private static readonly Color ButtonColor = new Color(0.14f, 0.17f, 0.16f, 0.97f);
        private static readonly Color TextColor = new Color(0.94f, 0.88f, 0.76f);

        public static void Create(PlayerInventory inventory)
        {
            var hud = GameObject.Find("Gameplay_HUD_Canvas");
            var safeArea = hud != null ? hud.transform.Find("Mobile_Controls_Root") : null;
            if (safeArea == null || safeArea.Find("Mobile_Inventory") != null) return;
            var root = Rect("Mobile_Inventory", safeArea, new Vector2(28f, -231f), new Vector2(300f, 254f));
            root.gameObject.AddComponent<MobileInventoryPanel>().Build(inventory);
        }

        private void Build(PlayerInventory owner)
        {
            inventory = owner;
            objectives = ChapterObjectiveManager.Instance;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            MakeButton("Inventory_Open", transform, new Vector2(0f, 0f), new Vector2(167f, 54f),
                "Envanter", Toggle, out toggleLabel);
            menu = Rect("Inventory_Contents", transform, new Vector2(0f, -67f), new Vector2(300f, 272f));
            contents = menu.gameObject;
            contents.AddComponent<Image>().color = PanelColor;
            menuFade = contents.AddComponent<CanvasGroup>();
            menuFade.alpha = 0f;
            var border = Rect("Inventory_Top_Edge", menu, Vector2.zero, new Vector2(300f, 2f)).gameObject.AddComponent<Image>();
            border.color = new Color(0.60f, 0.49f, 0.31f, 0.87f);
            border.raycastTarget = false;
            equippedState = Label("Equipped_State", menu, new Vector2(90f, -103f), new Vector2(140f, 26f), 16);
            itemCount = Label("Selection_Position", menu, new Vector2(221f, -103f), new Vector2(61f, 26f), 16);
            itemCount.alignment = TextAnchor.UpperRight;
            icon = Rect("Item_Icon", menu, new Vector2(16f, -13f), new Vector2(61f, 61f)).gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            itemName = Label("Item_Name", menu, new Vector2(90f, -11f), new Vector2(194f, 34f), 24);
            description = Label("Item_Description", menu, new Vector2(90f, -49f), new Vector2(194f, 46f), 18);
            previous = MakeButton("Previous_Item", menu, new Vector2(16f, -150f), new Vector2(55f, 52f),
                "‹", () => Cycle(-1), out _).gameObject;
            next = MakeButton("Next_Item", menu, new Vector2(229f, -150f), new Vector2(55f, 52f),
                "›", () => Cycle(1), out _).gameObject;
            equip = MakeButton("Toggle_Equipment", menu, new Vector2(79f, -150f), new Vector2(142f, 52f),
                "Eline al", EquipSelected, out equipLabel);
            for (int i = 0; i < selectionSlots.Length; i++)
            {
                int slot = i;
                selectionSlots[i] = MakeButton("Inventory_Quick_Slot_" + i, menu, new Vector2(16f + 135f * i, -212f),
                    new Vector2(129f, 45f), "", () => SelectSlot(slot), out selectionLabels[i]);
                selectionLabels[i].resizeTextForBestFit = true;
                selectionLabels[i].resizeTextMinSize = 13;
                selectionLabels[i].resizeTextMaxSize = 18;
            }
            inventory.PhysicalItemsChanged += Refresh;
            if (objectives != null) objectives.OnObjectiveChanged += OnObjectiveChanged;
            contents.SetActive(false);
            Refresh();
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.PhysicalItemsChanged -= Refresh;
            if (objectives != null) objectives.OnObjectiveChanged -= OnObjectiveChanged;
        }

        private void OnObjectiveChanged(ChapterObjectiveState state)
        {
            if (state == ChapterObjectiveState.StoreFestek || state == ChapterObjectiveState.ChapterMilestoneComplete)
                SetOpen(false);
            Refresh();
        }

        private void Toggle()
        {
            if (PocketObjective && inventory.EquippedItem != null)
            {
                inventory.ToggleEquipment(inventory.EquippedItem);
                return;
            }
            SetOpen(!menuOpen);
            Refresh();
        }

        private void SetOpen(bool open)
        {
            menuOpen = open;
            if (open) contents.SetActive(true);
            menuFade.blocksRaycasts = open;
            menuFade.interactable = open;
        }

        private void Update()
        {
            if (!contents.activeSelf) return;
            menuFade.alpha = Mathf.MoveTowards(menuFade.alpha, menuOpen ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            menu.anchoredPosition = new Vector2(-8f * (1f - menuFade.alpha), -67f);
            if (!menuOpen && menuFade.alpha <= 0f) contents.SetActive(false);
        }

        private bool PocketObjective => objectives != null && objectives.CurrentState == ChapterObjectiveState.StoreFestek;

        private void Cycle(int direction)
        {
            int count = inventory.PhysicalItems.Count;
            if (count < 2) return;
            selectedIndex = (selectedIndex + direction + count) % count;
            Refresh();
        }

        private void SelectSlot(int index)
        {
            if (index >= inventory.PhysicalItems.Count) return;
            selectedIndex = index;
            Refresh();
        }

        private void EquipSelected()
        {
            if (selectedIndex >= inventory.PhysicalItems.Count) return;
            inventory.ToggleEquipment(inventory.PhysicalItems[selectedIndex]);
            SetOpen(false);
        }

        private void Refresh()
        {
            int count = inventory.PhysicalItems.Count;
            selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, count - 1));
            var item = count > 0 ? inventory.PhysicalItems[selectedIndex] : null;
            toggleLabel.text = PocketObjective ? "Cebe koy" : menuOpen ? "Kapat" : "Envanter";
            itemName.text = item != null ? item.Definition.DisplayName : "Envanter boş";
            description.text = item?.Instance is FestekItem festek
                ? "Erişim cihazı\nGüvenlik seviyesi: " + festek.SecurityLevel
                : item != null ? item.Definition.Description : "";
            bool docked = item?.Instance is FestekItem installed && installed.CurrentState == FestekItemState.SeatedInSocket;
            bool inHand = item != null && item == inventory.EquippedItem && !docked;
            equippedState.text = item == null ? "" : docked ? "YUVADA" : inHand ? "ELDE" : "CEPTE";
            equippedState.color = inHand ? new Color(0.90f, 0.72f, 0.47f) : new Color(0.67f, 0.72f, 0.67f);
            itemCount.text = count > 1 ? $"{selectedIndex + 1} / {count}" : "";
            icon.sprite = item != null ? item.Definition.Icon : null;
            icon.enabled = icon.sprite != null;
            equip.gameObject.SetActive(item != null);
            equip.interactable = !inventory.IsTransferring;
            equipLabel.text = docked ? "Yuvada" : inHand ? "Cebe koy" : "Eline al";
            if (docked) equip.interactable = false;
            previous.SetActive(count > 2);
            next.SetActive(count > 2);
            for (int i = 0; i < selectionSlots.Length; i++)
            {
                selectionSlots[i].gameObject.SetActive(count > i);
                if (count <= i) continue;
                selectionLabels[i].text = inventory.PhysicalItems[i].Definition.DisplayName;
                selectionSlots[i].image.color = selectedIndex == i ? new Color(.30f,.37f,.29f) : ButtonColor;
            }
        }

        private Button MakeButton(string name, Transform parent, Vector2 position, Vector2 size, string title,
            UnityEngine.Events.UnityAction action, out Text text)
        {
            var rect = Rect(name, parent, position, size);
            var bg = rect.gameObject.AddComponent<Image>();
            bg.color = ButtonColor;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(action);
            text = Label("Label", rect, Vector2.zero, size, 20);
            text.alignment = TextAnchor.MiddleCenter;
            text.text = title;
            return button;
        }

        private Text Label(string name, Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            var label = Rect(name, parent, position, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = fontSize;
            label.color = TextColor;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
