using System;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    public sealed class MobileInventoryPanel : MonoBehaviour
    {
        private PlayerInventory inventory;
        private Action resume;
        private RectTransform rows;
        private Text title, description, state, equipLabel;
        private Button equip;
        private Image icon;
        private int selectedIndex;

        public static void Create()
        {
            var hud = GameObject.Find("Gameplay_HUD_Canvas");
            var safe = hud != null ? hud.transform.Find("Mobile_Controls_Root") : null;
            if (safe == null || safe.Find("Mobile_Inventory") != null) return;
            var root = FacilityUI.Region(safe, "Mobile_Inventory", Vector2.up, Vector2.up);
            root.pivot = Vector2.up;
            root.sizeDelta = new Vector2(200, 100);
            root.anchoredPosition = new Vector2(28, -255);
            var button = FacilityUI.Button(FacilityUI.Region(root, "Inventory_Open", Vector2.zero, Vector2.one), FacilityUI.Frame);
            FacilityUI.Text(button.transform, "Etiket", "ÇANTA", Vector2.zero, Vector2.one, 25, TextAnchor.MiddleCenter).fontStyle = FontStyle.Bold;
            FacilityUI.Rule(button.transform, new Vector2(0, .92f), Vector2.one, FacilityUI.Accent);
            button.onClick.AddListener(() => MobileControlsUI.Instance?.OpenBag(false));
        }

        internal void Bind(PlayerInventory owner, Action resumeGameplay)
        {
            inventory = owner;
            resume = resumeGameplay;
            rows = FacilityUI.Scroll(transform, "Envanter listesi", Vector2.zero, new Vector2(.37f, 1));
            var detail = FacilityUI.Region(transform, "Eşya ayrıntısı", new Vector2(.395f,0), Vector2.one);
            FacilityUI.Surface(detail.gameObject, FacilityUI.Frame);
            icon = FacilityUI.Surface(FacilityUI.Region(detail, "Eşya", new Vector2(.07f,.59f), new Vector2(.25f,.93f)).gameObject, Color.white);
            icon.preserveAspect = true;
            title = FacilityUI.Text(detail, "Eşya adı", "", new Vector2(.28f,.75f), new Vector2(.94f,.94f), 30);
            title.fontStyle = FontStyle.Bold;
            state = FacilityUI.Text(detail, "Eşya durumu", "", new Vector2(.28f,.59f), new Vector2(.94f,.74f), 20);
            state.color = FacilityUI.Accent;
            FacilityUI.Rule(detail, new Vector2(.07f,.54f), new Vector2(.93f,.55f), FacilityUI.Selected);
            description = FacilityUI.Text(detail, "Açıklama", "", new Vector2(.07f,.26f), new Vector2(.94f,.51f), 23);
            equip = FacilityUI.Button(FacilityUI.Region(detail, "Toggle_Equipment", new Vector2(.07f,.035f), new Vector2(.93f,.24f)), FacilityUI.Selected);
            equipLabel = FacilityUI.Text(equip.transform, "Etiket", "", Vector2.zero, Vector2.one, 24, TextAnchor.MiddleCenter);
            equip.onClick.AddListener(Equip);
            if (inventory != null) inventory.PhysicalItemsChanged += Refresh;
            Refresh();
        }

        private void OnEnable() => Refresh();

        private void OnDestroy()
        {
            if (inventory != null) inventory.PhysicalItemsChanged -= Refresh;
        }

        private void Equip()
        {
            if (inventory == null || !equip.IsInteractable() || selectedIndex >= inventory.PhysicalItems.Count) return;
            var item = inventory.PhysicalItems[selectedIndex];
            FacilityUI.Cue(transform, true);
            resume();
            inventory.ToggleEquipment(item);
        }

        private void Refresh()
        {
            if (rows == null) return;
            DocumentBag.Clear(rows);
            int count = inventory != null ? inventory.PhysicalItems.Count : 0;
            var torch = inventory != null ? inventory.GetComponentInChildren<FlashlightPhysicalItem>() : null;
            bool hasTorch = torch != null && !torch.IsLost && torch.CurrentState != FlashlightPhysicalState.DroppedPhysics;
            int rowCount = count + (hasTorch ? 1 : 0);
            selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, rowCount - 1));
            for (int i = 0; i < rowCount; i++)
            {
                int index = i;
                var row = FacilityUI.Region(rows, "Inventory_Quick_Slot_" + i, Vector2.zero, Vector2.one);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 106;
                var button = FacilityUI.Button(row, i == selectedIndex ? FacilityUI.Selected : FacilityUI.Control);
                string name = i < count ? inventory.PhysicalItems[i].Definition.DisplayName : "El Feneri";
                FacilityUI.Text(row, "Etiket", name,
                    new Vector2(.06f,0), new Vector2(.94f,1), 28);
                button.onClick.AddListener(() => { selectedIndex = index; FacilityUI.Cue(transform); Refresh(); });
            }
            bool torchSelected = hasTorch && selectedIndex == count;
            var item = selectedIndex < count ? inventory.PhysicalItems[selectedIndex] : null;
            icon.sprite = item?.Definition.Icon;
            icon.enabled = icon.sprite != null;
            title.text = torchSelected ? "El Feneri" : item?.Definition.DisplayName ?? "Envanter boş";
            bool docked = item?.Instance is FestekItem device && device.CurrentState == FestekItemState.SeatedInSocket;
            bool held = item != null && item == inventory.EquippedItem && !docked;
            bool handsOccupied = inventory?.EquippedItem?.Instance is FestekItem seated && seated.CurrentState == FestekItemState.SeatedInSocket;
            state.text = torchSelected ? "ELDE" : item == null ? "" : docked ? "YUVADA" : held ? "ELDE" : "CEPTE";
            description.text = torchSelected ? "Feneri oyun ekranındaki düğmeyle açıp kapatabilirsin."
                : item?.Instance is FestekItem festek
                    ? $"Elektronik erişim cihazı\nGüvenlik seviyesi {festek.SecurityLevel}" +
                        (festek.HasHattesSoftware ? "\nHATTES yazılımı yüklü" : "")
                    : item?.Definition.Description ?? "";
            equip.gameObject.SetActive(item != null);
            equip.interactable = item != null && !handsOccupied && !inventory.IsTransferring;
            equipLabel.text = docked ? "Yuvada" : handsOccupied ? "Feştek yuvada" : held ? "Cebe koy" : "Eline al";
        }
    }
}
