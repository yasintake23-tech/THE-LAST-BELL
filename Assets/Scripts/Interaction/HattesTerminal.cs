using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using TheLastBell.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.Interaction
{
    public sealed partial class HattesTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private InteractionTarget reach;
        [SerializeField] private Transform screen;
        [SerializeField] private FestekDockEndpoint dock;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Texture2D icon;
        [SerializeField] private ChapterObjectiveManager objectives;
        [SerializeField] private GameObject operational;
        [SerializeField] private GameObject administrationLighting;
        [SerializeField] private GameObject administrationSocket;
        [SerializeField] private SecurityAccessDoor administration;
        [SerializeField] private Transform administrationRoute;
        [SerializeField] private Light[] receptionSpots;
        [SerializeField] private Renderer[] receptionTubes;
        [SerializeField] private float receptionStandbyIntensity;
        [SerializeField] private float receptionPoweredGain = 1f;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private bool IsUpgrade => dock != null;
        [SerializeField] private MetroExpansion metroOwner;
        [SerializeField] private MetroAction metroAction;
        [SerializeField] private Text metroReadout;
        private int metroSelection = 0;
        public bool IsMetroTerminal => metroOwner != null;
        public void ConfigureMetro(MetroExpansion owner, MetroAction action, Text readout)
        { metroOwner = owner; metroAction = action; metroReadout = readout; }
        private bool pointerSession;
        private InteractionFocus focus;
        private CameraModeController cameraOwner;
        private Vector3 restingPosition;
        private Quaternion restingRotation;
        private Canvas terminalCanvas;
        private SecurityTerminalControls controls;
        private GraphicRaycaster terminalRaycaster;
        private Renderer[] sessionRenderers;
        private bool[] previousRenderFlags;
        private bool displayConnected;
        private bool returning;
        private bool hasFramedCamera;
        private RectTransform panel;
        private RectTransform arena;
        private RectTransform token;
        private Image progressBar;
        private Text headline;
        private Text status;
        private Text target;
        private FestekUpgradeRound rounds;
        private float startup = -1f;
        private float feedback;
        private bool opening;
        private string lastObjective;
        private Transform player;
        [SerializeField] private HattesTerminal workshop;
        private readonly Image[] zones = new Image[4];
        private int litZone = -1;
        public void ConfigureWorkshop(HattesTerminal terminal) => workshop = terminal;
        private static readonly string[] Colors = { "KIRMIZI", "MAVİ", "YEŞİL", "SARI" };
        private static readonly Color[] Paint = { new(.72f,.24f,.23f), new(.23f,.55f,.84f), new(.24f,.67f,.43f), new(.80f,.66f,.24f) };

        public void Configure(InteractionTarget pose, Transform glass, AudioSource speaker, Texture2D glyph,
            FestekDockEndpoint deviceDock, ChapterObjectiveManager objective)
        {
            reach = pose; screen = glass; audioSource = speaker; icon = glyph; dock = deviceDock; objectives = objective;
        }

        public void ConfigureSystems(GameObject lights, SecurityAccessDoor door, GameObject socket, Transform route)
        {
            operational = lights; administration = door; administrationSocket = socket; administrationRoute = route;
        }

        public void ConfigureAdministrationLighting(GameObject lights) => administrationLighting = lights;

        public void ConfigureReceptionFixtures(Light[] spots, Renderer[] tubes, float poweredGain)
        {
            receptionSpots = spots;
            receptionTubes = tubes;
            receptionStandbyIntensity = spots[0].intensity;
            receptionPoweredGain = poweredGain;
        }

        private void Start()
        {
            if (!IsUpgrade && !IsMetroTerminal)
            {
                SyncSystems();
                RefreshMatenState();
            }
            CreateDisplay();
            RefreshDisplay();
        }

        internal void RefreshForDeveloper(bool resetMinigame)
        {
            if (!DeveloperTestSession.Active) return;
            if (IsMetroTerminal) { if (panel != null) RefreshDisplay(); return; }
            if (resetMinigame && IsUpgrade)
            {
                rounds = null;
                feedback = 0f;
            }
            if (!IsUpgrade)
            {
                startup = -1f;
                lastObjective = null;
                SyncSystems();
                RefreshMatenState();
            }
            if (panel != null) RefreshDisplay();
        }

        private void SyncSystems()
        {
            bool started = HattesProgress.Has(HattesProgress.Started);
            if (operational != null) operational.SetActive(started);
            if (administrationLighting != null) administrationLighting.SetActive(started && !SectorRetirement.IsRetired("Administration"));
            float gain = started ? receptionPoweredGain : 1f;
            if (receptionSpots != null)
                foreach (var spot in receptionSpots)
                    if (spot != null) spot.intensity = receptionStandbyIntensity * gain;

            if (receptionTubes != null && receptionTubes.Length > 0)
            {
                var properties = new MaterialPropertyBlock();
                foreach (var tube in receptionTubes)
                {
                    if (tube == null) continue;
                    tube.GetPropertyBlock(properties);
                    properties.SetColor(EmissionColor, tube.sharedMaterial.GetColor(EmissionColor) * gain);
                    tube.SetPropertyBlock(properties);
                }
            }
            // The retired door closes its socket interaction. Keep the visible housing mounted.
            if (administrationSocket != null) administrationSocket.SetActive(started);
            matenLighting?.Refresh();
        }

        public string GetInteractionPrompt() => IsMetroTerminal ? "Bilgisayarı kullan" : IsUpgrade && !dock.IsConnected ? "Güncelleme bilgisayarını incele" : IsUpgrade ? "Güncelleme bilgisayarını kullan" : "Merkezi kontrolü kullan";
        public bool CanInteract() => !opening && !returning && controls == null &&
            (IsMetroTerminal ? !metroOwner.Busy && metroOwner.Available(metroAction) : IsUpgrade || HattesProgress.Has(HattesProgress.Tutorial));

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract() || interactor == null) return;
            if (IsUpgrade && !dock.IsConnected)
            {
                interactor.ShowStatusMessage("Önce Feştek’i yuvaya tak ve çevir.");
                return;
            }
            player = interactor.transform;
            if (!interactor.TryGetComponent(out cameraOwner)) return;
            focus = InteractionFocus.Begin(interactor.gameObject, screen, this, reserveHeading: true);
            if (focus == null)
            {
                interactor.ShowStatusMessage("Bilgisayar şu anda kullanılamıyor.");
                return;
            }
            opening = true;
            StartCoroutine(Open());
        }

        private IEnumerator Open()
        {
            var approach = new InteractionApproach(player.gameObject, reach, screen, focus);
            while (!approach.Arrived && !approach.Blocked)
            {
                approach.Step(Time.deltaTime);
                yield return null;
            }
            if (!approach.Arrived || !focus.IsOwnedBy(this) || Camera.main == null || (IsUpgrade && !dock.IsConnected))
            {
                player.GetComponent<PlayerInteractor>()?.ShowStatusMessage(PhysicalContact.ObstructionMessage);
                Close(); yield break;
            }
            focus.AlignOnce(screen.position);
            for (float t = 0f; focus.HeadingError > 7f && t < 1.4f; t += Time.deltaTime) yield return null;
            var cam = Camera.main;
            restingPosition = cam.transform.position;
            restingRotation = cam.transform.rotation;
            hasFramedCamera = true;
            // The true first-person body can intersect the close-up camera pose.
            sessionRenderers = player.GetComponentsInChildren<Renderer>(true);
            previousRenderFlags = new bool[sessionRenderers.Length];
            for (int i = 0; i < sessionRenderers.Length; i++)
            {
                previousRenderFlags[i] = sessionRenderers[i].forceRenderingOff;
                sessionRenderers[i].forceRenderingOff = true;
            }
            Vector3 preferred = screen.position - screen.forward * .86f + Vector3.up * .06f;
            Vector3 framedPosition = restingPosition + Vector3.ClampMagnitude(preferred - restingPosition, .27f);
            Vector3 excursion = framedPosition - restingPosition;
            if (excursion.sqrMagnitude > .0001f && Physics.SphereCast(restingPosition, .035f,
                excursion.normalized, out var hit, excursion.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                !hit.transform.IsChildOf(player))
                framedPosition = restingPosition + excursion.normalized * Mathf.Max(0f, hit.distance - .05f);
            Quaternion framed = Quaternion.LookRotation(screen.position - framedPosition, Vector3.up);
            for (float t = 0f; t < .57f; t += Time.unscaledDeltaTime)
            {
                float blend = Mathf.SmoothStep(0f, 1f, t / .57f);
                cameraOwner.SetFinaleEyePose(Vector3.Lerp(restingPosition, framedPosition, blend), Quaternion.Slerp(restingRotation, framed, blend));
                yield return null;
            }
            cameraOwner.SetFinaleEyePose(framedPosition, framed);
            if (panel == null) CreateDisplay();
            terminalCanvas.worldCamera = cam;
            terminalRaycaster.enabled = !IsMetroTerminal;
            controls = SecurityTerminalControls.Create(Navigate, Confirm, Close, NavigateFromPad);
            BeginPointerSession();
            RefreshDisplay();
            opening = false;
        }

        private void CreateDisplay()
        {
            panel = Rect(screen, new(.5f,.5f), new(.5f,.5f), "HATTES_Display");
            panel.sizeDelta = new Vector2(960,600);
            panel.localScale = Vector3.one * (IsMetroTerminal ? .00050f : .000608f);
            terminalCanvas = panel.gameObject.AddComponent<Canvas>();
            terminalCanvas.renderMode = RenderMode.WorldSpace;
            terminalRaycaster = panel.gameObject.AddComponent<GraphicRaycaster>();
            terminalRaycaster.enabled = false;
            var background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(.025f,.069f,.055f,1f);
            for (int i=1;i<28;i++)
            {
                var line = Rect(panel,new Vector2(0,i/28f),new Vector2(1,i/28f),"Scanline");
                line.sizeDelta = new Vector2(0,1.2f);
                var ink = line.gameObject.AddComponent<Image>();
                ink.color = new Color(.29f,.53f,.37f,.11f); ink.raycastTarget=false;
            }
            RectTransform safe = Rect(panel, Vector2.zero, Vector2.one, "Güvenli alan");
            // World-space monitor uses its own fixed aspect ratio.
            headline = Label(safe, IsUpgrade ? "TEKNİK BAKIM / FEŞTEK" : "HARPUT YERALTI TESİSİ\nMERKEZİ KONTROL SİSTEMİ",
                new(.07f,.79f), new(.93f,.97f), 34);
            status = Label(safe, "", new(.09f,.035f), new(.91f,.16f), 20);
            arena = Rect(safe, new(.11f,.18f), new(.89f,.74f), "İşlem alanı");
        }

        private void RefreshDisplay()
        {
            if (IsMetroTerminal) { ShowMetro(); return; }
            displayConnected = !IsUpgrade || dock.IsConnected;
            if (!displayConnected)
            {
                ClearArena();
                status.text = "SİNYAL YOK";
                return;
            }
            if (IsMaten) { ShowMaten(); return; }
            if (matenDisplayed)
            {
                matenDisplayed = false;
                headline.text = "HARPUT YERALTI TESİSİ\nMERKEZİ KONTROL SİSTEMİ";
            }
            ShowAction();
        }

        private void ShowMetro()
        {
            ClearArena();
            bool route = metroAction == MetroAction.SelectMainCenter;
            status.rectTransform.anchorMin = route ? new Vector2(.08f,.035f) : new Vector2(.08f,.33f);
            status.rectTransform.anchorMax = route ? new Vector2(.92f,.20f) : new Vector2(.92f,.75f);
            arena.anchorMin = route ? new Vector2(.11f,.24f) : new Vector2(.11f,.05f);
            arena.anchorMax = route ? new Vector2(.89f,.74f) : new Vector2(.89f,.30f);
            headline.text = route ? "HATTES SYSTEMS / GÜZERGÂH" :
                metroAction == MetroAction.OperateBarrier ? "HATTES SYSTEMS / RAY BAKIMI" : "HATTES SYSTEMS / METRO KONTROL";
            if (route)
            {
                if (metroOwner.Stage > MetroStage.RouteRoom) metroSelection=2;
                string[] names = { "SERVİS İSTASYONU • BURADASIN", "DEPOLAMA • KAPALI", "ANA MERKEZ • SEFERİ ONAYLA" };
                for (int index = 0; index < names.Length; index++)
                {
                    float top = .96f - index*.31f;
                    var row=Rect(arena,new(.06f,top-.25f),new(.94f,top),names[index]);
                    var skin=row.gameObject.AddComponent<Image>();
                    skin.raycastTarget=false;
                    skin.color=index==metroSelection ? new Color(.19f,.38f,.27f) : new Color(.085f,.16f,.13f,.95f);
                    Label(row,names[index],Vector2.zero,Vector2.one,25);
                }
            }
            else
            {
                var row=Rect(arena,new(.08f,.25f),new(.92f,.78f),"Metro command");
                var skin=row.gameObject.AddComponent<Image>();
                skin.raycastTarget=false;
                skin.color=new Color(.19f,.38f,.27f);
                Label(row,metroAction == MetroAction.UseControl ? "METROYU AKTİFLEŞTİR • BAS" : "BARİYERİ KALDIR • BAS",Vector2.zero,Vector2.one,26);
            }
            UpdateMetroReadout();
        }

        private void UpdateMetroReadout()
        {
            if (status == null || metroReadout == null) return;
            status.text = metroReadout.text.Replace("HATTES SYSTEMS\nMETRO KONTROL SİSTEMİ\n\n","");
            status.color = status.text.Contains("HATA:") || status.text.Contains("KİLİT AKTİF")
                ? new Color(1f,.40f,.35f) : new Color(.66f,1f,.76f);
        }

        private void ConfirmMetro()
        {
            if (player == null || metroOwner.Busy) return;
            if (metroAction==MetroAction.SelectMainCenter && metroOwner.Stage>MetroStage.RouteRoom) metroSelection=2;
            var action = metroAction == MetroAction.SelectMainCenter
                ? (MetroAction)((int)MetroAction.SelectService + metroSelection) : metroAction;
            metroOwner.TryUseDirect(action,player.GetComponent<PlayerInteractor>());
            UpdateMetroReadout();
        }

        private void ShowAction()
        {
            ClearArena();
            status.color = Color.white;
            if (!IsUpgrade && HattesProgress.Has(HattesProgress.Started))
            {
                status.text = "SİSTEM BAŞLATILDI\nİDARECİ KAPISI AKTİF EDİLDİ";
                return;
            }
            if (IsUpgrade && HattesProgress.Has(HattesProgress.Software))
            {
                ShowWarning();
                return;
            }
            if (!IsUpgrade && startup >= 0f) { CreateProgressBar(); return; }
            if (IsUpgrade && rounds != null) { ShowGame(); return; }
            status.text = "Yön tuşlarıyla seç  /  BAS ile onayla";
            Button(arena, IsUpgrade ? "FEŞTEK GÜNCELLEMESİ" : "SİSTEMİ BAŞLAT",
                new(.24f,.38f), new(.76f,.63f), BeginAction);
        }

        private void NavigateFromPad(Vector2Int direction)
        {
            if (IsMaten && matenPage == MatenPage.Password && maten.Current == MatenActivation.Phase.Ready)
            {
                NavigateMaten(direction.y != 0 ? -direction.y * 3 : direction.x);
                return;
            }
            Navigate(direction.x != 0 ? direction.x : -direction.y);
        }

        private void Navigate(int direction)
        {
            if (IsMetroTerminal) { if (metroAction==MetroAction.SelectMainCenter && metroOwner.Stage==MetroStage.RouteRoom) { metroSelection=Mathf.Clamp(metroSelection+direction,0,2); ShowMetro(); } return; }
            if (IsMaten) { NavigateMaten(direction); return; }
            if (panel == null || rounds == null || rounds.Complete || token == null) return;
            if (feedback > 0f) return;
            int lane = Mathf.Clamp(FestekUpgradeRound.Zone(rounds.Horizontal) + direction, 0, 3);
            rounds.Move(LaneCenter(lane));
        }

        private void Confirm()
        {
            if (IsMetroTerminal) { ConfirmMetro(); return; }
            if (IsMaten) { ConfirmMaten(); return; }
            if (panel == null || token != null || startup >= 0f || (IsUpgrade && HattesProgress.Has(HattesProgress.Software))) return;
            BeginAction();
        }

        private void BeginAction()
        {
            if (IsUpgrade)
            {
                if (!dock.IsConnected || HattesProgress.Has(HattesProgress.Software)) return;
                rounds ??= new FestekUpgradeRound(Random.Range(0, int.MaxValue));
                ShowGame();
            }
            else if (startup < 0f && !HattesProgress.Has(HattesProgress.Started))
            {
                startup = 0f;
                CreateProgressBar();
            }
            SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Connect);
        }

        private void CreateProgressBar()
        {
            ClearArena();
            var backing = Rect(arena, new(.10f,.42f), new(.90f,.55f), "Başlatma ilerlemesi");
            backing.gameObject.AddComponent<Image>().color = new Color(.08f,.18f,.19f);
            progressBar = Rect(backing, Vector2.zero, Vector2.one, "İlerleme").gameObject.AddComponent<Image>();
            progressBar.color = new Color(.32f,.7f,.58f);
        }

        private void ShowGame()
        {
            ClearArena();
            target = Label(arena, "", new(0,.86f), new(1,1), 24);
            litZone = -1;
            for (int i = 0; i < 4; i++)
            {
                var cell = Rect(arena, new(i*.25f+.004f,.01f), new((i+1)*.25f-.004f,.15f), Colors[i]);
                zones[i] = cell.gameObject.AddComponent<Image>();
                zones[i].color = Paint[i] * .72f;
                Label(cell, Colors[i], Vector2.zero, Vector2.one, 20);
            }
            var touch = Rect(arena, Vector2.zero, new(1f,.84f), "Yatay sürükleme");
            touch.gameObject.AddComponent<Image>().color = new Color(.1f,.22f,.25f,.22f);
            // Keep the actual drag surface transparent so labels and the Feştek are unobscured.
            touch.SetAsFirstSibling();
            touch.gameObject.AddComponent<HattesDragField>().Move = x =>
            {
                if (controls != null && feedback <= 0f) rounds.Move(LaneCenter(FestekUpgradeRound.Zone(Mathf.Clamp01(x))));
            };
            token = Rect(arena, new(.5f,.76f), new(.5f,.76f), "Feştek");
            token.sizeDelta = new Vector2(120f,88f);
            token.pivot = new Vector2(.5f,.5f);
            token.anchoredPosition = Vector2.zero;
            var glyph = token.gameObject.AddComponent<RawImage>();
            glyph.texture = icon;
            glyph.raycastTarget = false;
            if (icon != null && icon.height > 0)
            {
                float ratio = (float)icon.width / icon.height;
                token.sizeDelta = new Vector2(Mathf.Min(120f, 88f * ratio), Mathf.Min(88f, 120f / ratio));
            }
            PositionToken();
            status.text = $"GÜNCELLEME: {rounds.Successes}/10";
        }

        private static float LaneCenter(int lane) => (Mathf.Clamp(lane, 0, 3) + .5f) * .25f;

        private void PositionToken()
        {
            if (token == null || rounds == null) return;
            float y = Mathf.Lerp(.78f, .08f, Mathf.Clamp01(rounds.Age / rounds.Duration));
            token.anchorMin = token.anchorMax = new Vector2(LaneCenter(FestekUpgradeRound.Zone(rounds.Horizontal)), y);
            token.anchoredPosition = Vector2.zero;
        }

        private void ShowWarning()
        {
            ClearArena();
            var warning = Label(arena, "WARNING\n\nFEŞTEK YAZILIM GÜNCELLENDİ\n\nHATTES SİSTEMLERİ AÇILABİLİR",
                new(.08f,.09f), new(.92f,.91f), 35);
            warning.color = new Color(1f,.73f,.29f);
            status.text = "GÜNCELLEME: 10/10";
        }

        private void Update()
        {
            if (player == null)
            {
                var actor = FindAnyObjectByType<FirstPersonController>();
                if (actor != null) player = actor.transform;
            }
            if (panel == null) return;
            if (IsUpgrade && displayConnected != dock.IsConnected)
            {
                if (controls != null) Close();
                RefreshDisplay();
            }
            if (!IsMetroTerminal && controls == null) UpdateObjective();
            if (Time.timeScale <= 0f) return;
            if (controls != null && Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (controls != null && Input.GetKeyDown(KeyCode.Backspace))
            {
                if (IsMaten && matenPage == MatenPage.Password && maten.Current == MatenActivation.Phase.Ready)
                    PressMatenKey(9);
                else { Close(); return; }
            }
            if (IsMetroTerminal) { UpdateMetroReadout(); return; }
            if (IsMaten) { TickMaten(); return; }
            if (!IsUpgrade && startup >= 0f && !HattesProgress.Has(HattesProgress.Started))
            {
                float previous = startup;
                startup = Mathf.Min(7.2f, startup + Time.deltaTime);
                float fill = startup / 7.2f;
                if (progressBar != null) progressBar.rectTransform.anchorMax = new Vector2(fill,1);
                status.text = $"SİSTEM BAŞLATILIYOR   %{Mathf.FloorToInt(fill*100f)}";
                if (Mathf.FloorToInt(previous * 2) != Mathf.FloorToInt(startup * 2))
                    SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Scan, .25f);
                if (startup >= 7.2f)
                {
                    HattesProgress.Commit(HattesProgress.Started);
                    SyncSystems();
                    SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Complete);
                    objectives?.SetFinaleObjective("İdareci kapısını aç.");
                    ShowAction();
                }
            }
            if (controls == null || !IsUpgrade || rounds == null || rounds.Complete || token == null) return;
            if (!dock.IsConnected) { Close(); return; }
            if (feedback > 0f)
            {
                feedback -= Time.deltaTime;
                if (feedback > 0f) return;
                rounds.Next();
                status.color = Color.white;
            }
            target.text = "HEDEF: " + Colors[rounds.Target] + "  /  Feştek’i yana sürükle.";
            int zone = FestekUpgradeRound.Zone(rounds.Horizontal);
            if (zone != litZone)
            {
                if (litZone >= 0) zones[litZone].color = Paint[litZone] * .72f;
                zones[zone].color = Paint[zone];
                litZone = zone;
            }
            target.color = Paint[rounds.Target];
            var result = rounds.Tick(Time.deltaTime, false);
            PositionToken();
            if (result == FestekUpgradeRound.Outcome.Running)
            {
                status.text = $"GÜNCELLEME: {rounds.Successes}/10";
                return;
            }
            if (result == FestekUpgradeRound.Outcome.Complete)
            {
                dock.Item.InstallHattesSoftware();
                SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Complete);
                ShowWarning();
                if (dock.RetainsDevice) objectives?.SetFinaleObjective("Feştek’i terminalden al.");
                return;
            }
            bool wrong = result == FestekUpgradeRound.Outcome.Wrong;
            status.color = wrong ? new Color(.98f,.36f,.32f) : new Color(.45f,.88f,.61f);
            status.text = wrong ? "HATALI EŞLEŞTİRME" : $"GÜNCELLEME: {rounds.Successes}/10";
            feedback = wrong ? .58f : .23f;
            SecurityTerminalAudio.Play(audioSource, wrong ? SecurityTerminalAudio.Cue.Reject : SecurityTerminalAudio.Cue.Round, .48f);
        }

        [SerializeField] private ClassroomRoute nextRoute;
        public void SetFollowingRoute(ClassroomRoute route) => nextRoute = route;

        private void UpdateObjective()
        {
            if (!IsUpgrade && HattesProgress.Has(ClassroomRoute.Finished)) { UpdateMatenObjective(); return; }
            if (nextRoute != null && nextRoute.OwnsObjective) return;
            if (player == null || IsUpgrade || administrationRoute == null ||
                !FacilityLift.ReceptionEnteredThisSession) return;
            Vector3 local = administrationRoute.InverseTransformPoint(player.position);
            // Own the shared HUD after the elevator's reception threshold has released it.
            string objective = !HattesProgress.Has(HattesProgress.Tutorial) ?
                (CollectedDocument.HasCollected(CollectedDocument.ReceptionId) ?
                    "Çantadan resepsiyon raporunu oku." : "Resepsiyon raporunu al.") :
                !HattesProgress.Has(HattesProgress.Started) ? "Merkezi kontrol sistemini başlat." :
                !administration.IsOpen ? "İdareci kapısını aç." :
                local.z < 6f ? "İdare koridorunu keşfet." : local.z < 25f ? "Konferans salonuna ulaş." :
                !HattesProgress.Has(HattesProgress.Software) ? "Feştek güncelleme bilgisayarını bul." :
                workshop != null && workshop.dock.RetainsDevice && workshop.dock.Item != null ? "Feştek’i terminalden al." : null;
            if (objective == lastObjective) return;
            lastObjective = objective;
            objectives?.SetFinaleObjective(objective);
        }

        private void BeginPointerSession()
        {
            if (pointerSession) return;
            pointerSession = true;
            PointerUiSession.Begin();
        }

        private void EndPointerSession()
        {
            if (!pointerSession) return;
            pointerSession = false;
            PointerUiSession.End();
        }

        private void Close()
        {
            if (returning) return;
            if (controls != null && IsMaten && maten.Current == MatenActivation.Phase.Complete &&
                !HattesProgress.Has(MatenActivation.Lighting))
                matenExitPending = true;
            if (terminalRaycaster != null) terminalRaycaster.enabled = false;
            if (controls != null) { controls.gameObject.SetActive(false); Destroy(controls.gameObject); }
            controls = null;
            EndPointerSession();
            opening = false;
            if (hasFramedCamera && cameraOwner != null && Camera.main != null && isActiveAndEnabled)
            {
                returning = true;
                StartCoroutine(ReturnCamera());
            }
            else ReleaseSession();
        }

        private IEnumerator ReturnCamera()
        {
            var cam = Camera.main;
            Vector3 start = cam.transform.position;
            Quaternion rotation = cam.transform.rotation;
            for (float t = 0f; t < .46f; t += Time.unscaledDeltaTime)
            {
                float blend = Mathf.SmoothStep(0f, 1f, t / .46f);
                cameraOwner.SetFinaleEyePose(Vector3.Lerp(start, restingPosition, blend),
                    Quaternion.Slerp(rotation, restingRotation, blend));
                yield return null;
            }
            ReleaseSession();
        }

        private void ReleaseSession()
        {
            cameraOwner?.ClearFinaleEyePose();
            cameraOwner = null;
            focus?.End();
            focus = null;
            if (sessionRenderers != null)
                for (int i = 0; i < sessionRenderers.Length; i++)
                    if (sessionRenderers[i] != null) sessionRenderers[i].forceRenderingOff = previousRenderFlags[i];
            sessionRenderers = null;
            previousRenderFlags = null;
            hasFramedCamera = false;
            opening = returning = false;
            if (matenExitPending)
            {
                matenExitPending = false;
                HattesProgress.Commit(MatenActivation.Lighting);
                matenLighting?.StartRestoration();
                UpdateMatenObjective();
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (terminalRaycaster != null) terminalRaycaster.enabled = false;
            if (controls != null) { controls.gameObject.SetActive(false); Destroy(controls.gameObject); }
            controls = null;
            EndPointerSession();
            ReleaseSession();
        }

        private void ClearArena()
        {
            for (int i = arena.childCount - 1; i >= 0; i--)
            {
                var item = arena.GetChild(i).gameObject;
                item.SetActive(false);
                Destroy(item);
            }
            token = null;
        }

        private static RectTransform Rect(Transform parent, Vector2 min, Vector2 max, string name)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Text Label(Transform parent, string message, Vector2 min, Vector2 max, int size)
        {
            var text = Rect(parent,min,max,"Metin").gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 12; text.resizeTextMaxSize = size;
            text.color = Color.white; text.text = message;
            return text;
        }

        private static Image Button(Transform parent, string message, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var item = Rect(parent,min,max,message).gameObject;
            var skin = item.AddComponent<Image>(); skin.color = new Color(.085f,.16f,.13f,.95f);
            var button = item.AddComponent<Button>(); button.targetGraphic = skin; button.onClick.AddListener(action);
            Label(item.transform,message,Vector2.zero,Vector2.one,22);
            return skin;
        }
    }
}
