using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TheLastBell.Cinematics;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    public sealed class DeveloperCheatMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        private static DeveloperCheatMenu instance;
        public static bool Available => DeveloperTestSession.MenuEnabled && instance != null;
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
        private bool prepare = true;
        private bool teleporting;
        private DeveloperCinematicStudio studio;
        private float updateAt;
        private float averageFrame;
        private string selectedTarget;
        private static readonly Color Accent = new(.96f, .76f, .42f);


        public static void Install(Button pause, MobileControlsUI controls, PlayerInteractor interactor)
        {
            if (!DeveloperTestSession.MenuEnabled || pause == null || interactor == null) return;
            var canvas = pause.GetComponentInParent<Canvas>();
            if (canvas == null || canvas.GetComponent<DeveloperCheatMenu>() != null) return;
            var menu = canvas.gameObject.AddComponent<DeveloperCheatMenu>();
            instance = menu;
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

        /// <summary>Klavye kısayolu (F8) ile aç/kapat; mobil düğme gizliyken de çalışır.</summary>
        public static void Toggle()
        {
            if (instance == null) return;
            if (IsOpen) instance.Close();
            else instance.Open();
        }

        private void Open()
        {
            if (overlay != null || DeveloperCaptureCamera.Active || ReportTutorial.Pending) return;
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
            destinations = FindObjectsByType<DeveloperDestination>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(item => item.Stage).ToArray();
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

            if (DeveloperTestSession.LabMode && DeveloperTestLab.Instance != null)
            {
                var lab = DeveloperTestLab.Instance;
                Section("TEST LAB — SERBEST ARENA");
                ActionRow("Arenaya dön", () => { Close(); lab.Enter(); });
                ActionRow("Önceki model", () => Status(lab.Select(-1)), false);
                ActionRow("Sonraki model", () => Status(lab.Select(1)), false);
                ActionRow("Seçili modeli oluştur", () => { Close(); lab.Enter(); lab.SpawnSelected(); });
                ActionRow("Feştek modeli", () => { Close(); lab.Enter(); lab.SpawnNamed("Festek"); });
                ActionRow("Fener modeli", () => { Close(); lab.Enter(); lab.SpawnNamed("Flashlight"); });
                ActionRow("Bilgisayar modeli", () => { Close(); lab.Enter(); lab.SpawnNamed("Terminal"); });
                ActionRow("Tıfas — sadece model / dik poz", () => { Close(); lab.Enter(); lab.SpawnRobot(false, false); });
                ActionRow("Tıfas — sürünme animasyonu", () => { Close(); lab.Enter(); lab.SpawnRobot(true, false); });
                ActionRow("Tıfas — serbest takip önizlemesi", () => { Close(); lab.Enter(); lab.SpawnRobot(true, true); });
                ActionRow("Oluşturulanları temizle", () => { lab.Clear(); Status("Arena temizlendi."); });
                ActionRow("Gerçek Tıfas kovalamacası", () => Teleport(destinations.FirstOrDefault(item => item.Stage == 16), true), false);
                ActionRow("Oyuncu animasyonları", () => { Close(); FindFirstObjectByType<AnimationDebugPanel>()?.SetPanelOpen(true); }, false);
                ActionRow("Ana menüye dön", () => { Time.timeScale = 1f; UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"); }, false);
            }
            Section("ÇEKİM");
            ActionRow("SİNEMATİK STÜDYO", EnterStudio, false);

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
            if (SectorRetirement.HasRetiredWorld && !DeveloperTestSession.LabMode)
            {
                ActionRow("Silinen bölgeleri TEST LAB'da yeniden yükle", () =>
                {
                    Time.timeScale = 1f;
                    DeveloperTestSession.BeginLab();
                    UnityEngine.SceneManagement.SceneManager.LoadScene("AbandonedSchool");
                }, false);
            }
            var mode = ActionRow(ModeText(), () => { prepare = !prepare; modeLabel.text = ModeText(); }, false);
            modeLabel = mode.GetComponentInChildren<Text>();
            foreach (var destination in destinations.Where(item => item.Stage < 31))
                ActionRow(destination.Label, () => Teleport(destination, prepare), false);
            Section("METRO — BÖLÜM BÖLÜM TEST");
            foreach (var destination in destinations.Where(item => item.Stage >= 31))
                ActionRow(destination.Label, () => Teleport(destination, true), false);

            Section("GÜVENLİK SEVİYESİ");
            ActionRow("Güvenlik Seviyesi +", () => ChangeClearance(1));
            ActionRow("Güvenlik Seviyesi −", () => ChangeClearance(-1));
            Section("FEŞTEK YAZILIMI");
            ActionRow("HATTES Yeteneğini Aç", () => ChangeSoftware(true));
            ActionRow("HATTES Yeteneğini Kapat", () => ChangeSoftware(false));
            Section("BÖLÜM TESTLERİ");
            ActionRow("Resepsiyon Öğreticisini Sıfırla", () =>
            {
                Teleport(destinations.FirstOrDefault(item => item.Stage == 9), true);
            });
            ActionRow("Resepsiyon Sistemini Sıfırla", () =>
            {
                Teleport(destinations.FirstOrDefault(item => item.Stage == 9), true, skipReport: true);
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

        private void EnterStudio()
        {
            if (teleporting) return;
            if (player == null || Camera.main == null)
            {
                Status("Çekim için etkin oynanış kamerası bulunamadı.");
                return;
            }
            Close();
            studio ??= gameObject.GetComponent<DeveloperCinematicStudio>() ?? gameObject.AddComponent<DeveloperCinematicStudio>();
            studio.Begin(GetComponent<Canvas>(), player.transform, destinations, JumpFromStudio);
        }

        private bool JumpFromStudio(DeveloperDestination destination)
        {
            if (ReportTutorial.Pending || destination == null || destination.Sector == null || !CanChangeWorld() ||
                finale == null || festek == null || flashlight == null || lift == null ||
                ChapterObjectiveManager.Instance == null) return false;
            studio.End();
            Open();
            if (overlay == null) return false;
            Teleport(destination, true, resumeStudio: true);
            return true;
        }

        private void Teleport(DeveloperDestination destination, bool test, bool skipReport = false, bool resumeStudio = false)
        {
            if (teleporting || !CanChangeWorld()) return;
            if (SectorRetirement.HasRetiredWorld && !DeveloperTestSession.LabMode)
            {
                Status("Tamamlanan bölgeler bellekten çıkarıldı. Yeniden test etmek için TEST LAB yüklemesini kullan.");
                return;
            }
            if (destination == null || destination.Sector == null)
            {
                Status("Işınlanma hedefinin sektör bağlantısı eksik.");
                return;
            }
            if (test || !destination.Sector.activeInHierarchy)
            {
                if (finale == null || festek == null || flashlight == null || lift == null ||
                    ChapterObjectiveManager.Instance == null)
                {
                    Status("Hedefi hazırlamak için gerekli oyun sistemleri bulunamadı.");
                    return;
                }
                test = true;
            }
            StartCoroutine(LoadDestination(destination, test, skipReport, resumeStudio));
        }

        private IEnumerator LoadDestination(DeveloperDestination destination, bool test, bool skipReport, bool resumeStudio)
        {
            teleporting = true;
            var loading = Rect(overlay, "Hedef sektörü yükle", Vector2.zero, Vector2.one);
            loading.gameObject.AddComponent<Image>().color = new Color(.026f,.041f,.046f,1f);
            var safe = Rect(loading, "Güvenli alan", Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var title = Label(safe, "YÜKLENİYOR...", 50, Accent);
            SetRect(title.rectTransform, new(.12f,.55f), new(.88f,.72f));
            var detail = Label(safe, destination.Label, 30, Color.white);
            SetRect(detail.rectTransform, new(.12f,.28f), new(.88f,.42f));
            var track = Rect(safe, "Yükleme çubuğu", new(.21f,.47f), new(.79f,.49f));
            track.gameObject.AddComponent<Image>().color = new Color(.1f,.18f,.19f);
            var bar = Rect(track, "Yükleme durumu", Vector2.zero, new(.2f,1f));
            bar.gameObject.AddComponent<Image>().color = Accent;
            yield return null;

            Vector3 previousPosition = player.transform.position;
            Quaternion previousRotation = player.transform.rotation;
            var previousFlags = DeveloperTestSession.Snapshot();
            var previousDestination = ClosestPlayableDestination(previousPosition);
            // OnEnable on the station runs MetroExpansion.Restore, which can deactivate
            // rooms that had activeSelf=true before their ancestor was brought online.
            // Snapshot first, then evaluate each link AFTER enabling its parent.
            var chain = new List<(GameObject sector, bool active)>();
            for (var node = destination.Sector.transform; node != null; node = node.parent)
                chain.Add((node.gameObject,node.gameObject.activeSelf));
            void RestoreChain()
            {
                foreach (var link in chain)
                    if (!link.active && link.sector.activeSelf) link.sector.SetActive(false);
                for (int i=chain.Count-1;i>=0;i--)
                    if (chain[i].active && !chain[i].sector.activeSelf) chain[i].sector.SetActive(true);
            }
            for (int i=chain.Count-1;i>=0;i--)
                if (!chain[i].sector.activeSelf) chain[i].sector.SetActive(true);
            Physics.SyncTransforms();
            if (!destination.TryGetSafePosition(capsule, out _))
            {
                RestoreChain();
                StopLoading(loading, $"{destination.Label}: Sektör açıldı, güvenli zemin veya karakter boşluğu bulunamadı.");
                yield break;
            }

            bar.anchorMax = new Vector2(.58f,1f);
            bool prepared = false;
            Vector3 finalPosition = default;
            DeveloperTestSession.Begin();
            try
            {
                if (test) Prepare(destination.Stage, skipReport);
                Physics.SyncTransforms();
                prepared = destination.TryGetSafePosition(capsule, out finalPosition);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
            }
            if (!prepared)
            {
                try
                {
                    if (test && previousDestination != null)
                    {
                        Prepare(previousDestination.Stage);
                        player.RelocateForDeveloper(previousPosition, previousRotation);
                        Physics.SyncTransforms();
                    }
                }
                catch (System.Exception error)
                {
                    Debug.LogException(error);
                }
                finally
                {
                    RestoreChain();
                    DeveloperTestSession.Restore(previousFlags);
                    FindFirstObjectByType<MatenLighting>(FindObjectsInactive.Include)?.Refresh();
                    StopLoading(loading, $"{destination.Label}: Hazırlanan konum güvenli değil. Işınlanma iptal edildi.");
                }
                yield break;
            }

            bar.anchorMax = new Vector2(.85f,1f);
            yield return null;
            player.RelocateForDeveloper(finalPosition, destination.transform.rotation);
            player.SetCrouch(false);
            player.GetComponent<CameraModeController>()?.SetCameraMode(CameraViewMode.FirstPerson);
            Physics.SyncTransforms();
            bar.anchorMax = Vector2.one;
            yield return null;
            loading.gameObject.SetActive(false);
            Destroy(loading.gameObject);
            teleporting = false;
            if (resumeStudio) EnterStudio();
            else Close();
        }

        private void StopLoading(RectTransform loading, string message)
        {
            loading.gameObject.SetActive(false);
            Destroy(loading.gameObject);
            teleporting = false;
            Status(message);
        }

        private DeveloperDestination ClosestPlayableDestination(Vector3 position)
        {
            return destinations.Where(destination => destination.Sector != null && destination.Sector.activeInHierarchy &&
                    (destination.Stage < 18 || HattesProgress.Has(ClassroomRoute.Finished)) &&
                    (destination.Stage != 19 || MatenActivation.Available) &&
                    (destination.Stage < 20 || HattesProgress.Has(MatenActivation.Lighting)))
                .OrderBy(destination => (position - destination.transform.position).sqrMagnitude).FirstOrDefault();
        }

        private void Prepare(int stage, bool skipReport = false)
        {
            FindFirstObjectByType<MetroJourney>(FindObjectsInactive.Include)?.RestorePreviousArea();
            var objectives = ChapterObjectiveManager.Instance;
            var route = FindFirstObjectByType<ClassroomRoute>(FindObjectsInactive.Include);
            MatenActivation.PrepareForDeveloper(stage >= 19, stage >= 20);
            MatenFirstContact.PrepareProgressForDeveloper(stage);
            ForgottenTransit.PrepareProgressForDeveloper(stage);
            MetroProgress.PrepareTest(stage switch
            {
                31 => MetroStage.ControlRoom,
                32 => MetroStage.EnergyRoom,
                33 => MetroStage.DistributionRoom,
                34 => MetroStage.DistributionRestored,
                35 => MetroStage.ServiceAccess,
                36 => MetroStage.BarrierDiagnosed,
                37 => MetroStage.RouteRoom,
                38 or 39 => MetroStage.Boarding,
                _ => MetroStage.Arrival
            });
            DeveloperTestSession.Write("CollectedDocument." + CollectedDocument.ReceptionId, skipReport || stage >= 10);
            HattesProgress.SetForTest(HattesProgress.Tutorial, skipReport || stage >= 10);
            HattesProgress.SetForTest(HattesProgress.Started, stage >= 10);
            HattesProgress.SetForTest(HattesProgress.Administration, stage >= 10);
            HattesProgress.SetForTest("FreightSealed", stage >= 9);
            route?.PrepareForDeveloper(stage, inventory);
            finale.PrepareForDeveloper(stage);
            if (stage < 3)
            {
                FacilityPowerManager.Instance?.ResetForDeveloper();
                festek.ReturnToCradleForDeveloper(inventory);
            }
            else
            {
                if (FacilityPowerManager.Instance is { IsPowerRestored: false } power) power.ExecuteImmediateForTest();
                // Test destinations for a manual task start with Feştek available in
                // the bag. It remains the same item, including charge and clearance.
                Recover(stage >= 4 && stage is not (5 or 6 or 32 or 34 or 36));
            }
            foreach (var socket in FindObjectsByType<FestekSocketInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                socket.ResetForDeveloper();
            FindFirstObjectByType<ElectricalPanelInteractable>(FindObjectsInactive.Include)?.PrepareForDeveloper(stage >= 3);
            festek.SetTestClearance(stage >= 7 ? 1 : 0);
            flashlight.SetForDeveloper(stage < 5 || stage >= 14);
            inventory.RefreshDeveloperInventory();

            lift.PrepareForDeveloper(stage >= 9, approach: stage <= 7);
            if (stage < 7) lift.Entry.SetOpenForDeveloper(false);
            if (stage >= 5) finale.SecurityTerminal.UpdateClearanceForDeveloper(festek, stage <= 6);
            AdministrationDoor()?.SetOpenForDeveloper(stage >= 10);
            foreach (var cabinet in FindObjectsByType<HattesCabinet>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                cabinet.ResetForDeveloper();
            foreach (var pickup in FindObjectsByType<DocumentPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                pickup.RefreshForDeveloper();
            RefreshTerminals(true);
            FindFirstObjectByType<MatenLighting>(FindObjectsInactive.Include)?.Refresh();
            FindFirstObjectByType<MatenFirstContact>(FindObjectsInactive.Include)?.ResetForDeveloper();
            FindFirstObjectByType<ForgottenTransit>(FindObjectsInactive.Include)?.ResetForDeveloper();

            var state = stage switch
            {
                0 => ChapterObjectiveState.Arrival,
                1 => ChapterObjectiveState.EnterBuilding,
                2 => ChapterObjectiveState.OperateElectricalPanel,
                _ => ChapterObjectiveState.ChapterMilestoneComplete
            };
            objectives.PrepareForDeveloper(state);
            if (stage >= 3) objectives.SetFinaleObjective(skipReport ? "Merkezi kontrol sistemini başlat." : StageObjective(stage));
            var metro = FindFirstObjectByType<MetroExpansion>(FindObjectsInactive.Include);
            if (metro != null && metro.isActiveAndEnabled)
            {
                metro.ResetForDeveloper(stage == 39);
                festek.SetMetroChargeAppearance(metro.Stage is >= MetroStage.Charged and < MetroStage.MetroPowered);
            }
            else festek.SetMetroChargeAppearance(false);

        }

        private static string StageObjective(int stage) => stage switch
        {
            3 => "Televizyonu izle.",
            4 => "Feştek’i asansör panelinde kullan.",
            5 => "Bilgisayar terminalini araştır.",
            6 => "Feştek’i terminale yerleştir.",
            7 => "Koridoru keşfet.",
            8 => "Asansörün elektriğini geri getir.",
            9 => "Resepsiyon raporunu al.",
            10 => "İdare koridorunu keşfet.",
            11 => "Feştek güncelleme bilgisayarını bul.",
            12 => "Feştek’i güncelleme terminaline yerleştir.",
            13 => "Feneri ve elektrik kartını bul.",
            14 => "Elektrik Kartı’nı envanterden seç ve okut.",
            15 or 16 => "Derslikleri araştır.",
            17 => "Öğrenci dolabına saklan.",
            18 => "Resepsiyona dön.",
            19 => "Resepsiyondaki bilgisayarı incele.",
            20 or 21 or 23 or 24 => "MATEN’i dinle.",
            22 => "Yeşil tarama ışığına geç.",
            25 or 26 or 27 => "Işığı takip et.",
            28 => "Ana Merkez geçidi hazırlanıyor.",
            29 => "İstasyonu keşfet.",
            30 => "İstasyonu keşfet.",
            _ => null
        };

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
            var metro = FindFirstObjectByType<MetroExpansion>();
            string metroStatus = metro != null ? "\n" + metro.Diagnostics : "";
            diagnostic.text = $"Görev: {objective?.VisibleObjective ?? "—"}\n" +
                $"İlerleme: {(objective != null ? ChapterObjectiveManager.GetObjectiveDescription(objective.CurrentState) : "—")}\n" +
                $"Feştek: {FestekState()}   |   Güvenlik: {festek?.SecurityLevel ?? 0}   |   HATTES: {(HattesProgress.Has(HattesProgress.Software) ? "Açık" : "Kapalı")}\n" +
                $"Seçili hedef: {selectedTarget}   |   Son ret: {InteractionDiagnostics.Target ?? "—"}\n" +
                $"Neden: {InteractionDiagnostics.Reason ?? "—"}\nEngel: {InteractionDiagnostics.ColliderName ?? "—"}   |   Katman: {InteractionDiagnostics.Layer ?? "—"}\n" +
                $"Ayrıntılı kayıt: {(InteractionDiagnostics.Detailed ? "Açık" : "Kapalı")}   |   FPS: {Mathf.RoundToInt(1f / Mathf.Max(.001f, averageFrame))}" + metroStatus;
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
            if (overlay == null || teleporting) return;
            averageFrame = Mathf.Lerp(averageFrame, Time.unscaledDeltaTime, .18f);
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (Time.unscaledTime < updateAt) return;
            updateAt = Time.unscaledTime + .33f;
            RefreshDiagnostic();
        }

        private void Close()
        {
            if (overlay == null || teleporting) return;
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            overlay = null;
            IsOpen = false;
            controls.SetPaused(previousPause);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            IsOpen = false;
            studio?.End();
            DeveloperTestSession.End();
            InteractionDiagnostics.Detailed = InteractionFocus.LogDiagnostics = false;
        }

        private string ModeText() => prepare ? "Kip: Bölümü Test Et" : "Kip: Açık sektöre ışınlan / kapalı sektörü hazırla";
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
            var button = FacilityUI.Button(rect, FacilityUI.Control);
            button.onClick.AddListener(() => { FacilityUI.Cue(rect); action(); });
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
