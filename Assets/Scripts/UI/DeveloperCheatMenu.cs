using System.Linq;
using TheLastBell.Cinematics;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    public sealed class DeveloperCheatMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        private MobileControlsUI controls;
        private PlayerInteractor interactor;
        private FirstPersonController player;
        private PlayerInventory inventory;
        private CharacterController capsule;
        private FestekItem festek;
        private FlashlightPhysicalItem flashlight;
        private ChapterFinale finale;
        private FacilityLift lift;
        private HattesTerminal[] terminals;
        private DeveloperDestination[] destinations;
        private RectTransform overlay;
        private RectTransform content;
        private Text status;
        private Text diagnostic;
        private Text modeLabel;
        private bool previousPause;
        private bool prepare;
        private float updateAt;
        private float averageFrame;
        private string selectedTarget;
        private static readonly Color Accent = new(.96f, .76f, .42f);
        private static readonly Color Surface = new(.12f, .19f, .20f);

        public static void Install(Button pause, MobileControlsUI controls, PlayerInteractor interactor)
        {
            if (!DeveloperTestSession.MenuEnabled || pause == null || interactor == null) return;
            var canvas = pause.GetComponentInParent<Canvas>();
            if (canvas == null || canvas.GetComponent<DeveloperCheatMenu>() != null) return;
            var menu = canvas.gameObject.AddComponent<DeveloperCheatMenu>();
            menu.controls = controls;
            menu.interactor = interactor;
            var pauseRect = (RectTransform)pause.transform;
            var button = menu.Button(pauseRect.parent, "HİLE", menu.Open, 30);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = pauseRect.anchorMax;
            rect.pivot = pauseRect.pivot;
            rect.sizeDelta = new Vector2(pauseRect.rect.width, 82f);
            rect.anchoredPosition = pauseRect.anchoredPosition + Vector2.down * (pauseRect.rect.height + 12f);
        }

        private void Open()
        {
            if (overlay != null) return;
            player = interactor.GetComponent<FirstPersonController>();
            capsule = interactor.GetComponent<CharacterController>();
            inventory = interactor.GetComponent<PlayerInventory>();
            if (player == null || capsule == null || inventory == null ||
                FindFirstObjectByType<SeamlessIntroManager>() is { IsIntroFinished: false }) return;
            festek = FindFirstObjectByType<FestekItem>(FindObjectsInactive.Include);
            flashlight = FindFirstObjectByType<FlashlightPhysicalItem>(FindObjectsInactive.Include);
            finale = FindFirstObjectByType<ChapterFinale>();
            lift = FindFirstObjectByType<FacilityLift>(FindObjectsInactive.Include);
            terminals = FindObjectsByType<HattesTerminal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            destinations = FindObjectsByType<DeveloperDestination>(FindObjectsSortMode.None).OrderBy(item => item.Stage).ToArray();
            selectedTarget = (interactor.CurrentInteractable as Component)?.name ?? "—";
            previousPause = controls.IsPaused;
            IsOpen = true;
            controls.SetPaused(true);
            Build(transform.GetComponentInParent<Canvas>().transform);
        }

        private void Build(Transform canvas)
        {
            overlay = Rect(canvas, "Geliştirici menüsü", Vector2.zero, Vector2.one);
            overlay.gameObject.AddComponent<Image>().color = new Color(.026f,.041f,.046f,.99f);
            var safe = Rect(overlay, "Güvenli alan", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var title = Label(safe, "GELİŞTİRİCİ HİLE MENÜSÜ", 40, Accent);
            SetRect(title.rectTransform, new(.085f,.866f), new(.77f,.98f));
            var close = Button(safe, "KAPAT", Close, 29);
            SetRect((RectTransform)close.transform, new(.79f,.88f), new(.94f,.96f));
            status = Label(safe, "Değişiklikler yalnızca bu test oturumunda geçerli.", 26, Color.white);
            SetRect(status.rectTransform, new(.085f,.015f), new(.94f,.095f));

            var window = Rect(safe, "Kaydırma alanı", new(.085f,.11f), new(.94f,.85f));
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect(window, "İçerik maskesi", Vector2.zero, Vector2.one);
            viewport.gameObject.AddComponent<Image>().color = new Color(.08f,.12f,.13f);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Rect(viewport, "Komutlar", new(0f,1f), Vector2.one);
            content.pivot = new Vector2(.5f,1f);
            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(20,20,12,12);
            column.spacing = 10f;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            Section("EŞYALAR");
            var definitions = Resources.LoadAll<InventoryItemDefinition>("").Concat(inventory.PhysicalItems.Select(item => item.Definition))
                .Append(festek != null ? festek.Definition : null).Where(definition => definition != null)
                .GroupBy(definition => definition.ItemId).Select(group => group.First());
            foreach (var definition in definitions)
            {
                if (festek != null && definition == festek.Definition)
                {
                    ActionRow(definition.DisplayName + " · Envantere Al / Kurtar", () => Recover(false));
                    ActionRow(definition.DisplayName + " · Kuşan", () => Recover(true));
                    continue;
                }
                ActionRow(definition.DisplayName + " · Envanterde Kullan", () =>
                {
                    var entry = inventory.PhysicalItems.FirstOrDefault(item => item.Definition == definition);
                    if (entry == null) Status("Bu eşyanın fiziksel kopyası envanterde yok.");
                    else
                    {
                        Close();
                        inventory.ToggleEquipment(entry);
                    }
                });
            }
            ActionRow("El feneri · Geri Al ve Kuşan", () => { if (flashlight != null) flashlight.SetForDeveloper(true); });
            ActionRow("El feneri · Kaldır", () => { if (flashlight != null) flashlight.SetForDeveloper(false); });

            Section("IŞINLANMA");
            var mode = ActionRow(ModeText(), () => { prepare = !prepare; modeLabel.text = ModeText(); }, false);
            modeLabel = mode.GetComponentInChildren<Text>();
            foreach (var destination in destinations)
                ActionRow(destination.Label, () => Teleport(destination, prepare), false);

            Section("GÜVENLİK SEVİYESİ");
            ActionRow("Güvenlik Seviyesi +", () => ChangeClearance(1));
            ActionRow("Güvenlik Seviyesi −", () => ChangeClearance(-1));
            Section("FEŞTEK YAZILIMI");
            ActionRow("HATTES Yeteneğini Aç", () => ChangeSoftware(true));
            ActionRow("HATTES Yeteneğini Kapat", () => ChangeSoftware(false));
            Section("BÖLÜM TESTLERİ");
            ActionRow("Resepsiyon Öğreticisini Sıfırla", () =>
            {
                if (!TeleportToReception()) return;
                HattesProgress.SetForTest(HattesProgress.Tutorial, false);
                RefreshTerminals(false);
            });
            ActionRow("Resepsiyon Sistemini Sıfırla", () =>
            {
                if (!TeleportToReception()) return;
                ResetReception();
            });
            ActionRow("Feştek Mini Oyununu Sıfırla", () => ChangeSoftware(false));
            ActionRow("Tıfas Asansörünü Yeniden Test Et", () => Teleport(destinations.FirstOrDefault(item => item.Stage == 8), true), false);

            Section("HATA AYIKLAMA");
            ActionRow("Ayrıntılı etkileşim tanısını aç / kapat", () =>
            {
                InteractionDiagnostics.Detailed = !InteractionDiagnostics.Detailed;
                InteractionFocus.LogDiagnostics = InteractionDiagnostics.Detailed;
            }, false);
            diagnostic = Label(content, "", 26, Color.white);
            diagnostic.alignment = TextAnchor.MiddleLeft;
            diagnostic.gameObject.AddComponent<LayoutElement>().preferredHeight = 345f;
            RefreshDiagnostic();
        }

        private void Teleport(DeveloperDestination destination, bool test)
        {
            if (destination == null || !CanChangeWorld()) return;
            if (!test && !destination.TryGetSafePosition(capsule, out _))
            { Status("Hedef kapalı veya zemini güvenli değil."); return; }
            DeveloperTestSession.Begin();
            if (test)
            {
                Prepare(destination.Stage);
                if (destination.Stage == 0) return;
            }
            Physics.SyncTransforms();
            if (!destination.TryGetSafePosition(capsule, out var position))
            { Status("Işınlanma iptal edildi. Güvenli boşluk bulunamadı."); return; }
            player.RelocateForDeveloper(position, destination.transform.rotation);
            player.GetComponent<CameraModeController>()?.SetCameraMode(CameraViewMode.FirstPerson);
            Close();
        }

        private void Prepare(int stage)
        {
            var objectives = ChapterObjectiveManager.Instance;
            if (stage == 0)
            {
                Close();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }
            if (stage < 5) finale.RevealPreviousAreaForDeveloper();
            if (stage >= 3 && FacilityPowerManager.Instance != null && !FacilityPowerManager.Instance.IsPowerRestored)
                FacilityPowerManager.Instance.ExecuteImmediateForTest();
            if (stage >= 2 && stage <= 4 && !objectives.IsMilestoneComplete)
            {
                if (stage == 2) objectives.AdvanceTo(ChapterObjectiveState.OperateElectricalPanel, null);
                if (stage == 3) objectives.AdvanceTo(ChapterObjectiveState.ChapterMilestoneComplete, null);
            }
            if (stage == 4)
            {
                Recover(true);
                finale.PrepareElevatorForDeveloper(false);
            }
            if (stage < 5) return;
            objectives.AdvanceTo(ChapterObjectiveState.ChapterMilestoneComplete, null);
            finale.PrepareElevatorForDeveloper(true);
            Recover(stage == 8 || stage == 10 || stage >= 12);
            if (stage >= 7)
            {
                festek?.SetTestClearance(1);
                finale.SecurityTerminal.UpdateClearanceForDeveloper(festek);
                lift.PrepareForDeveloper(stage >= 9);
            }
            if (stage == 10 || stage >= 11)
            {
                DeveloperTestSession.Write("CollectedDocument." + CollectedDocument.ReceptionId, true);
                HattesProgress.SetForTest(HattesProgress.Tutorial, true);
                HattesProgress.SetForTest(HattesProgress.Started, true);
                AdministrationDoor()?.SetOpenForDeveloper(stage > 10);
                RefreshTerminals(false);
            }
            if (stage == 12) ChangeSoftware(false);
            if (stage >= 13)
            {
                var route = FindFirstObjectByType<ClassroomRoute>();
                route?.PrepareForDeveloper(stage);
            }
            if (stage == 17)
                FindFirstObjectByType<ClassroomChase>()?.OfferLockerTest();

        }

        private void Recover(bool equip)
        {
            if (festek == null || !inventory.RecoverFestekForTest(festek, equip))
                Status("Mevcut Feştek kurtarılamadı.");
        }

        private void ChangeClearance(int delta)
        {
            if (festek == null) { Status("Feştek bulunamadı."); return; }
            festek.SetTestClearance(festek.SecurityLevel + delta);
            inventory.RefreshDeveloperInventory();
            finale?.SecurityTerminal.UpdateClearanceForDeveloper(festek);
            Status("Feştek Güvenlik Seviyesi: " + festek.SecurityLevel);
        }

        private void ChangeSoftware(bool enabled)
        {
            if (festek == null) return;
            HattesProgress.SetForTest(HattesProgress.Software, enabled);
            RefreshTerminals(resetMinigame: !enabled);
            Status(enabled ? "HATTES yeteneği açık." : "HATTES yeteneği kapalı. Mini oyun sıfırlandı.");
        }

        private bool TeleportToReception()
        {
            var reception = destinations.FirstOrDefault(item => item.Stage == 9);
            if (reception == null || !reception.TryGetSafePosition(capsule, out var position))
            { Status("Resepsiyon konumu güvenli değil."); return false; }
            Prepare(9);
            player.RelocateForDeveloper(position, reception.transform.rotation);
            return true;
        }

        private void ResetReception()
        {
            var door = AdministrationDoor();
            if (door != null && festek != null && festek.transform.IsChildOf(door.transform)) Recover(false);
            HattesProgress.SetForTest(HattesProgress.Started, false);
            door?.SetOpenForDeveloper(false);
            RefreshTerminals(false);
            Status("Resepsiyon sistemi sıfırlandı.");
        }

        private static SecurityAccessDoor AdministrationDoor() =>
            FindObjectsByType<SecurityAccessDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(door => door.IsAdministration);

        private void RefreshTerminals(bool resetMinigame)
        {
            foreach (var terminal in terminals) terminal.RefreshForDeveloper(resetMinigame);
        }

        private bool CanChangeWorld()
        {
            if (!(player.GetComponent<InteractionFocus>() is { IsFocused: true }) && player.AllowMovement &&
                !inventory.IsTransferring && !(lift is { InMotion: true })) return true;
            Status("Önce etkin etkileşimi veya asansör sekansını bitir.");
            return false;
        }

        private void RefreshDiagnostic()
        {
            var objective = ChapterObjectiveManager.Instance;
            diagnostic.text = $"Görev: {objective?.VisibleObjective ?? "—"}\n" +
                $"İlerleme: {(objective != null ? ChapterObjectiveManager.GetObjectiveDescription(objective.CurrentState) : "—")}\n" +
                $"Feştek: {FestekState()}   |   Güvenlik: {festek?.SecurityLevel ?? 0}   |   HATTES: {(HattesProgress.Has(HattesProgress.Software) ? "Açık" : "Kapalı")}\n" +
                $"Seçili hedef: {selectedTarget}   |   Son ret: {InteractionDiagnostics.Target ?? "—"}\n" +
                $"Neden: {InteractionDiagnostics.Reason ?? "—"}\nEngel: {InteractionDiagnostics.ColliderName ?? "—"}   |   Katman: {InteractionDiagnostics.Layer ?? "—"}\n" +
                $"Ayrıntılı kayıt: {(InteractionDiagnostics.Detailed ? "Açık" : "Kapalı")}   |   FPS: {Mathf.RoundToInt(1f / Mathf.Max(.001f, averageFrame))}";
        }

        private string FestekState() => festek == null ? "Bulunamadı" : festek.CurrentState switch
        {
            FestekItemState.HeldInLeftHand => "Elde",
            FestekItemState.Stored => "Cep",
            FestekItemState.SeatedInSocket => "Yuvada",
            FestekItemState.DroppedPhysics => "Yerde",
            _ => "Panelde"
        };

        private void Update()
        {
            if (overlay == null) return;
            averageFrame = Mathf.Lerp(averageFrame, Time.unscaledDeltaTime, .18f);
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (Time.unscaledTime < updateAt) return;
            updateAt = Time.unscaledTime + .33f;
            RefreshDiagnostic();
        }

        private void Close()
        {
            if (overlay == null) return;
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            overlay = null;
            IsOpen = false;
            controls.SetPaused(previousPause);
        }

        private void OnDestroy()
        {
            IsOpen = false;
            DeveloperTestSession.End();
            InteractionDiagnostics.Detailed = InteractionFocus.LogDiagnostics = false;
        }

        private string ModeText() => prepare ? "Kip: Bölümü Test Et" : "Kip: Sadece Işınlan";
        private void Status(string message) { if (overlay != null) status.text = message; }

        private void Section(string title)
        {
            var label = Label(content, title, 30, Accent);
            label.alignment = TextAnchor.MiddleLeft;
            label.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;
        }

        private Button ActionRow(string title, UnityEngine.Events.UnityAction action, bool mutation = true)
        {
            var button = Button(content, title, () =>
            {
                if (mutation)
                {
                    if (!CanChangeWorld()) return;
                    DeveloperTestSession.Begin();
                }
                action();
            }, 27);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = 78f;
            return button;
        }

        private Button Button(Transform parent, string title, UnityEngine.Events.UnityAction action, int size)
        {
            var rect = Rect(parent, title, Vector2.zero, Vector2.one);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Surface;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var label = Label(rect, title, size, Color.white);
            SetRect(label.rectTransform, new(.04f,.07f), new(.96f,.93f));
            return button;
        }

        private static Text Label(Transform parent, string value, int size, Color color)
        {
            var label = Rect(parent, "Metin", Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = value;
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            SetRect(rect, min, max);
            return rect;
        }

        private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
