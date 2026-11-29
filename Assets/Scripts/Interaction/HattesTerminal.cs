using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using TheLastBell.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.Interaction
{
    public sealed class HattesTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private InteractionTarget reach;
        [SerializeField] private Transform screen;
        [SerializeField] private FestekDockEndpoint dock;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Texture2D icon;
        [SerializeField] private ChapterObjectiveManager objectives;
        [SerializeField] private GameObject operational;
        [SerializeField] private GameObject administrationSocket;
        [SerializeField] private SecurityAccessDoor administration;
        [SerializeField] private Transform administrationRoute;
        private bool IsUpgrade => dock != null;
        private InteractionFocus focus;
        private CameraModeController cameraOwner;
        private Vector3 restingPosition;
        private Quaternion restingRotation;
        private Canvas terminalCanvas;
        private SecurityTerminalControls controls;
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

        private void Start()
        {
            if (!IsUpgrade) SyncSystems();
        }

        internal void RefreshForDeveloper(bool resetMinigame)
        {
            if (!DeveloperTestSession.Active) return;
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
            }
        }

        private void SyncSystems()
        {
            bool started = HattesProgress.Has(HattesProgress.Started);
            if (operational != null) operational.SetActive(started);
            if (administrationSocket != null) administrationSocket.SetActive(started);
        }

        public string GetInteractionPrompt() => IsUpgrade && !dock.IsConnected ? "Güncelleme bilgisayarını incele" : IsUpgrade ? "Güncelleme bilgisayarını kullan" : "Merkezi kontrolü kullan";
        public bool CanInteract() => !opening && panel == null && (IsUpgrade || HattesProgress.Has(HattesProgress.Tutorial));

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
            panel = Rect(screen, new(.5f,.5f), new(.5f,.5f), "HATTES_Display");
            panel.sizeDelta = new Vector2(960,600);
            panel.localScale = Vector3.one * .000608f;
            terminalCanvas = panel.gameObject.AddComponent<Canvas>();
            terminalCanvas.renderMode = RenderMode.WorldSpace;
            terminalCanvas.worldCamera = cam;
            panel.gameObject.AddComponent<GraphicRaycaster>();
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
            controls = SecurityTerminalControls.Create(Navigate, Confirm, Close);
            status = Label(safe, "", new(.09f,.035f), new(.91f,.16f), 20);
            arena = Rect(safe, new(.11f,.18f), new(.89f,.74f), "İşlem alanı");
            ShowAction();
        }

        private void ShowAction()
        {
            ClearArena();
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
            Button(arena, IsUpgrade ? "FEŞTEK GÜNCELLEMESİ" : "SİSTEMİ BAŞLAT",
                new(.24f,.38f), new(.76f,.63f), BeginAction);
        }

        private void Navigate(int direction)
        {
            if (panel == null || rounds == null || rounds.Complete || token == null) return;
            rounds.Move(Mathf.Clamp01(rounds.Horizontal + direction * .25f));
        }

        private void Confirm()
        {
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
            touch.gameObject.AddComponent<HattesDragField>().Move = rounds.Move;
            token = Rect(arena, new(.5f,.76f), new(.5f,.76f), "Feştek");
            token.sizeDelta = new Vector2(48f,64f);
            var glyph = token.gameObject.AddComponent<RawImage>();
            glyph.texture = icon;
            glyph.raycastTarget = false;
            status.text = $"GÜNCELLEME: {rounds.Successes}/10";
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
            if (panel == null) { UpdateObjective(); return; }
            if (Time.timeScale <= 0f) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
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
            if (!IsUpgrade || rounds == null || rounds.Complete || token == null) return;
            if (!dock.IsConnected) { Close(); return; }
            if (feedback > 0f)
            {
                feedback -= Time.deltaTime;
                if (feedback > 0f) return;
                rounds.Next();
                status.color = Color.white;
            }
            float age = rounds.Age;
            float duration = rounds.Duration;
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
            float vertical = Mathf.Lerp(.78f, .12f, Mathf.Clamp01(age / duration));
            token.anchorMin = token.anchorMax = new Vector2(Mathf.Clamp(rounds.Horizontal, .035f, .965f), vertical);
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
                objectives?.SetFinaleObjective("Feştek’i çıkar.");
                return;
            }
            bool wrong = result == FestekUpgradeRound.Outcome.Wrong;
            status.color = wrong ? new Color(.98f,.36f,.32f) : new Color(.45f,.88f,.61f);
            status.text = wrong ? "HATALI EŞLEŞTİRME" : $"GÜNCELLEME: {rounds.Successes}/10";
            feedback = wrong ? .58f : .23f;
            SecurityTerminalAudio.Play(audioSource, wrong ? SecurityTerminalAudio.Cue.Reject : SecurityTerminalAudio.Cue.Round, .48f);
        }

        private void UpdateObjective()
        {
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
                workshop != null && workshop.dock.Item != null ? "Feştek’i çıkar." : null;
            if (objective == lastObjective) return;
            lastObjective = objective;
            objectives?.SetFinaleObjective(objective);
        }

        private void Close()
        {
            if (panel != null) { panel.gameObject.SetActive(false); Destroy(panel.gameObject); }
            panel = null; token = null; progressBar = null;
            opening = false;
            cameraOwner?.ClearFinaleEyePose();
            cameraOwner = null;
            focus?.End();
            focus = null;
            terminalCanvas = null;
            if (controls != null) { controls.gameObject.SetActive(false); Destroy(controls.gameObject); }
            controls = null;
        }

        private void OnDisable() { StopAllCoroutines(); Close(); }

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

        private static void Button(Transform parent, string message, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var item = Rect(parent,min,max,message).gameObject;
            var skin = item.AddComponent<Image>(); skin.color = new Color(.085f,.16f,.13f,.95f);
            var button = item.AddComponent<Button>(); button.targetGraphic = skin; button.onClick.AddListener(action);
            Label(item.transform,message,Vector2.zero,Vector2.one,22);
        }
    }
}
