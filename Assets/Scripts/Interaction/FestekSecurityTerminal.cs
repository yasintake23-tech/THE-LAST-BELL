using System.Collections;
using UnityEngine;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using TheLastBell.UI;

namespace TheLastBell.Interaction
{
    public sealed class FestekSecurityTerminal : MonoBehaviour, IInteractable
    {
        private enum Page { Menu, Information, Diagnostic, Upgrade, Security, Complete }
        private enum UpgradePhase { Waiting, Demonstrating, Input, Moving }
        [SerializeField] private FestekDockEndpoint dock;
        [SerializeField] private SecurityAccessDoor accessDoor;
        [SerializeField] private InteractionTarget approachTarget;
        [SerializeField] private Transform screenAnchor;
        [SerializeField] private AudioSource speaker;
        [SerializeField] private AudioSource idleDrive;
        [SerializeField] private Texture2D deviceImage;

        private static readonly string[] MenuOptions =
        {
            "Feştek Bilgileri", "Feştek Sağlamlık Kontrolü", "Feştek Kapı Güncelleme", "Güvenlik Durumu"
        };
        private SecurityMemorySequence memory;
        private SecurityTerminalDisplay display;
        private ChapterObjectiveManager objective;
        private CameraModeController cameraOwner;
        private InteractionFocus focus;
        private Coroutine activity;
        private GameObject player;
        private SecurityTerminalControls controls;
        private bool pointerSession;
        private Page page;
        private UpgradePhase upgradePhase;
        private bool chapterStarted, sessionReserved, activeControls, upgradeStarted, completedThisSession, powered;
        private FestekItem installed;
        private int selection;
        private const float BootDuration = 0.92f;
        private float bootUntil;
        private Vector3 restingPosition;
        private Quaternion restingRotation;
        private readonly Vector2 floatPosition = new Vector2(0f, 65f);

        public bool IsUsable => dock != null && dock.IsConnected;
        public bool IsOpen => sessionReserved;
        public int CompletedRounds => memory?.CompletedRounds ?? 0;

        public void Configure(FestekDockEndpoint endpoint, SecurityAccessDoor door, InteractionTarget target,
            Transform screen, AudioSource audio, AudioSource drive, Texture2D icon, ChapterObjectiveManager objectives)
        {
            dock = endpoint;
            accessDoor = door;
            approachTarget = target;
            screenAnchor = screen;
            speaker = audio;
            idleDrive = drive;
            deviceImage = icon;
            objective = objectives;
        }

        private void Awake()
        {
            memory = new SecurityMemorySequence(() => Random.Range(0, 4));
            display = new SecurityTerminalDisplay(screenAnchor, deviceImage, SubmitDrag);
            display.Standby();
        }

        public void BeginChapter(GameObject protagonist)
        {
            player = protagonist;
            chapterStarted = true;
            display.CreateClearanceHud();
            UpdateObjective();
        }

        public bool CanInteract() => chapterStarted && IsUsable && !sessionReserved && Time.unscaledTime >= bootUntil;
        public string GetInteractionPrompt() => "Bilgisayarı kullan";

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract() || interactor == null) return;
            player = interactor.gameObject;
            if (!player.TryGetComponent(out cameraOwner)) return;
            focus = InteractionFocus.Begin(player, screenAnchor, this, reserveHeading: true);
            if (focus == null) return;
            sessionReserved = true;
            completedThisSession = false;
            StartCoroutine(OpenComputer());
        }

        private IEnumerator OpenComputer()
        {
            var approach = new InteractionApproach(player, approachTarget, screenAnchor, focus);
            while (!approach.Arrived && !approach.Blocked)
            {
                approach.Step(Time.deltaTime);
                yield return null;
            }
            if (!approach.Arrived || !IsUsable || !focus.IsOwnedBy(this) || Camera.main == null)
            {
                player.GetComponent<PlayerInteractor>()?.ShowStatusMessage(PhysicalContact.ObstructionMessage);
                Release();
                yield break;
            }
            focus.AlignOnce(screenAnchor.position);
            for (float t = 0f; focus.HeadingError > 7f && t < 1.4f; t += Time.deltaTime)
                yield return null;

            var cam = Camera.main;
            restingPosition = cam.transform.position;
            restingRotation = cam.transform.rotation;
            Vector3 preferred = screenAnchor.position - screenAnchor.forward * 0.86f + Vector3.up * 0.06f;
            Vector3 framedPosition = restingPosition + Vector3.ClampMagnitude(preferred - restingPosition, 0.27f);
            Vector3 excursion = framedPosition - restingPosition;
            if (excursion.sqrMagnitude > 0.0001f && Physics.SphereCast(restingPosition, 0.035f,
                excursion.normalized, out var hit, excursion.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                !hit.transform.IsChildOf(player.transform))
                framedPosition = restingPosition + excursion.normalized * Mathf.Max(0f, hit.distance - 0.05f);
            Quaternion framed = Quaternion.LookRotation(screenAnchor.position - framedPosition, Vector3.up);
            for (float t = 0f; t < 0.57f; t += Time.unscaledDeltaTime)
            {
                float blend = Mathf.SmoothStep(0f, 1f, t / 0.57f);
                cameraOwner.SetFinaleEyePose(Vector3.Lerp(restingPosition, framedPosition, blend),
                    Quaternion.Slerp(restingRotation, framed, blend));
                yield return null;
            }
            cameraOwner.SetFinaleEyePose(framedPosition, framed);
            activeControls = true;
            controls = SecurityTerminalControls.Create(this);
            BeginPointerSession();
            display.AllowTouch(cam, true);
            OpenPage(upgradeStarted && dock.Item.SecurityLevel == 0 ? Page.Upgrade : Page.Menu);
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

        public void Navigate(int direction)
        {
            if (!activeControls) return;
            if (page == Page.Menu) selection = (selection + direction + MenuOptions.Length) % MenuOptions.Length;
            else if (page == Page.Upgrade)
            {
                if (upgradePhase == UpgradePhase.Moving) return;
                selection = (selection + direction + 5) % 5;
                display.SelectTarget(selection);
            }
            else return;
            SecurityTerminalAudio.Play(speaker, SecurityTerminalAudio.Cue.Select, 0.42f);
            if (page == Page.Menu) ShowMenu();
        }

        public void Confirm()
        {
            if (!activeControls) return;
            if (page == Page.Menu)
            {
                SecurityTerminalAudio.Play(speaker, SecurityTerminalAudio.Cue.Confirm);
                OpenPage((Page)(selection + 1));
            }
            else if (page == Page.Upgrade && selection != 4) SubmitColor(selection);
            else if (page != Page.Complete) OpenPage(Page.Menu);
        }

        public void Exit()
        {
            if (!activeControls) return;
            activeControls = false;
            if (activity != null) StopCoroutine(activity);
            activity = null;
            memory.Pause();
            display.AllowTouch(null, false);
            if (controls != null) Destroy(controls.gameObject);
            controls = null;
            EndPointerSession();
            StartCoroutine(ReturnCamera());
        }

        private IEnumerator ReturnCamera()
        {
            Camera cam = Camera.main;
            if (cam != null && cameraOwner != null)
            {
                Vector3 start = cam.transform.position;
                Quaternion rotation = cam.transform.rotation;
                for (float t = 0f; t < 0.46f; t += Time.unscaledDeltaTime)
                {
                    float blend = Mathf.SmoothStep(0f, 1f, t / 0.46f);
                    cameraOwner.SetFinaleEyePose(Vector3.Lerp(start, restingPosition, blend),
                        Quaternion.Slerp(rotation, restingRotation, blend));
                    yield return null;
                }
            }
            Release();
        }

        private void Release()
        {
            activeControls = false;
            sessionReserved = false;
            memory?.Pause();
            if (controls != null) Destroy(controls.gameObject);
            controls = null;
            EndPointerSession();
            display?.AllowTouch(null, false);
            cameraOwner?.ClearFinaleEyePose();
            cameraOwner = null;
            focus?.End();
            focus = null;
            if (IsUsable && !completedThisSession) ShowMenu();
            if (chapterStarted) UpdateObjective();
        }

        private void OpenPage(Page next)
        {
            if (activity != null) StopCoroutine(activity);
            activity = null;
            memory.Pause();
            page = next;
            selection = 0;
            switch (page)
            {
                case Page.Menu: ShowMenu(); break;
                case Page.Information:
                    display.Readout("FEŞTEK BİLGİLERİ",
                        "Cihaz adı  FEŞTEK\nBulan kişi  İbrahim Arslan\nTür  Elektronik erişim ve aktivasyon aracı\nBağlantı  Bağlı\nGüvenlik seviyesi  " +
                        dock.Item.SecurityLevel, true);
                    break;
                case Page.Diagnostic: activity = StartCoroutine(Diagnose()); break;
                case Page.Security: ShowSecurity(); break;
                case Page.Upgrade:
                    if (dock.Item.SecurityLevel >= 1) { page = Page.Security; ShowSecurity(); break; }
                    upgradeStarted = true;
                    UpdateObjective();
                    activity = StartCoroutine(Demonstrate());
                    break;
            }
        }

        private void ShowMenu() => display.Menu(MenuOptions, selection);

        private void ShowSecurity()
        {
            int level = dock.Item.SecurityLevel;
            display.Readout("GÜVENLİK DURUMU", "Feştek güvenlik seviyesi  " + level +
                "\nGüncelleme  " + (level >= 1 ? "Tamamlandı" : $"{memory.CompletedRounds}/{SecurityMemorySequence.TotalRounds} tur") +
                "\nBağlantı  Bağlı\n\n" + (level >= 1 ? "Seviye 1 kapılarına erişim yetkisi mevcut."
                    : "Seviye 1 kapılarına erişim yetkisi yok."), false);
        }

        private IEnumerator Diagnose()
        {
            const float duration = 5.2f;
            float nextPulse = 0f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                if (t >= nextPulse)
                {
                    SecurityTerminalAudio.Play(speaker, SecurityTerminalAudio.Cue.Scan, 0.46f);
                    nextPulse += 1.45f;
                }
                display.Diagnostic(t / duration, t < 1.4f ? "Bağlantı kontrol ediliyor…" :
                    t < 3.45f ? "Sistem taranıyor…" : "Donanım doğrulanıyor…");
                yield return null;
            }
            display.Diagnostic(1f, "FEŞTEK SAĞLAM!");
            SecurityTerminalAudio.Play(speaker, SecurityTerminalAudio.Cue.Confirm);
            activity = null;
        }

        private IEnumerator Demonstrate()
        {
            memory.BeginDemonstration();
            upgradePhase = UpgradePhase.Demonstrating;
            selection = 0;
            display.BeginRound(memory.Round, memory.CompletedRounds);
            if (memory.Round == 1)
            {
                display.Caption("Renkleri hatırla. Feştek’i sürükle veya yön tuşlarıyla seçip BAS.");
                for (float t = 0f; t < 1.25f; t += Time.unscaledDeltaTime)
                {
                    display.MoveDevice(floatPosition + Vector2.down * (Mathf.Sin(t * 2.51f) * 43f));
                    yield return null;
                }
                display.MoveDevice(floatPosition);
            }
            else yield return new WaitForSecondsRealtime(0.42f);
            display.Caption("GÖSTERİM  •  Sırayı izle");
            for (int i = 0; i < memory.Count; i++)
            {
                int value = memory[i];
                display.Highlight(value);
                SecurityTerminalAudio.Play(speaker, (SecurityTerminalAudio.Cue)value);
                yield return new WaitForSecondsRealtime(0.47f + memory.Round * 0.013f);
                display.Highlight(-1);
                yield return new WaitForSecondsRealtime(0.22f);
            }
            memory.EnableInput();
            upgradePhase = UpgradePhase.Input;
            display.SetDrag(true);
            display.Caption("SIRA SENDE  •  Renkleri aynı sırayla seç");
            display.SelectTarget(selection);
            activity = null;
        }

        private void SubmitDrag(int color)
        {
            if (activeControls && page == Page.Upgrade && upgradePhase == UpgradePhase.Input) SubmitColor(color);
        }

        private void SubmitColor(int color)
        {
            if (upgradePhase != UpgradePhase.Input || color < 0 || color > 3) return;
            var result = memory.Submit(color);
            if (result == SecurityMemorySequence.Result.Ignored) return;
            if (result == SecurityMemorySequence.Result.Authorized) dock.Item.GrantSecurityLevel(1);
            display.SetDrag(false);
            upgradePhase = UpgradePhase.Moving;
            activity = StartCoroutine(AnimateInput(color, result));
        }

        private IEnumerator AnimateInput(int color, SecurityMemorySequence.Result result)
        {
            display.Highlight(color);
            SecurityTerminalAudio.Play(speaker, (SecurityTerminalAudio.Cue)color);
            Vector2 start = display.DevicePosition;
            Vector2 end = display.TargetPosition(color);
            for (float t = 0f; t < 0.55f; t += Time.unscaledDeltaTime)
            {
                float outbound = Mathf.SmoothStep(0f, 1f, t / 0.22f);
                float inbound = Mathf.SmoothStep(0f, 1f, (t - 0.27f) / 0.27f);
                display.MoveDevice(Vector2.Lerp(Vector2.Lerp(start, end, outbound), floatPosition, inbound));
                yield return null;
            }
            display.MoveDevice(floatPosition);
            display.Highlight(-1);
            if (result == SecurityMemorySequence.Result.Correct)
            {
                SecurityTerminalAudio.Play(speaker, SecurityTerminalAudio.Cue.Select, 0.51f);
                upgradePhase = UpgradePhase.Input;
                display.SetDrag(true);
                activity = null;
                yield break;
            }
            if (result == SecurityMemorySequence.Result.Authorized)
            {
                completedThisSession = true;
                page = Page.Complete;
                SecurityTerminalAudio.Play(speaker, SecurityTerminalAudio.Cue.Complete, 0.89f);
                for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)
                {
                    display.SetUpgradePercent(Mathf.Lerp((SecurityMemorySequence.TotalRounds - 1f) / SecurityMemorySequence.TotalRounds, 1f, Mathf.SmoothStep(0f, 1f, t / 1.1f)));
                    yield return null;
                }
                display.Readout("GÜNCELLEME TAMAMLANDI", "FEŞTEK GÜVENLİK SEVİYESİ: 1", true, false);
                UpdateObjective();
                yield return new WaitForSecondsRealtime(2.2f);
                activity = null;
                Exit();
                yield break;
            }
            bool failed = result == SecurityMemorySequence.Result.Retry;
            display.Caption(failed ? "Hatalı sıra. Tekrar dene." : "TUR TAMAMLANDI");
            display.SetUpgradePercent((float)memory.CompletedRounds / SecurityMemorySequence.TotalRounds);
            SecurityTerminalAudio.Play(speaker, failed ? SecurityTerminalAudio.Cue.Reject : SecurityTerminalAudio.Cue.Round);
            yield return new WaitForSecondsRealtime(failed ? 1.18f : 0.78f);
            yield return Demonstrate();
        }

        private void Update()
        {
            if (display == null) return;
            bool connected = IsUsable;
            if (connected != powered)
            {
                powered = connected;
                if (powered)
                {
                    installed = dock.Item;
                    bootUntil = Time.unscaledTime + BootDuration;
                    display.Boot();
                    if (idleDrive != null) idleDrive.Play();
                }
                else
                {
                    display.Standby();
                    if (idleDrive != null) idleDrive.Stop();
                    if (IsOpen) Release();
                }
            }
            if (powered && !IsOpen && display.IsBooting)
            {
                if (Time.unscaledTime >= bootUntil) ShowMenu();
                else display.SetBootProgress(1f - (bootUntil - Time.unscaledTime) / BootDuration);
            }
            if (chapterStarted) UpdateObjective();
            if (activeControls && page == Page.Upgrade && upgradePhase == UpgradePhase.Input)
                display.Hover(Time.unscaledTime);
            if (activeControls && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))) Exit();
        }

        internal void UpdateClearanceForDeveloper(FestekItem item, bool resetPuzzle = false)
        {
            if (!DeveloperTestSession.Active || item == null) return;
            installed = item;
            if (resetPuzzle)
            {
                memory = new SecurityMemorySequence(() => Random.Range(0, 4));
                upgradeStarted = completedThisSession = false;
                page = Page.Menu;
            }
            if (chapterStarted) display?.SetClearance(item.SecurityLevel);
        }

        private void UpdateObjective()
        {
            int level = installed != null ? installed.SecurityLevel : 0;
            display.SetClearance(level);
            if (accessDoor != null && accessDoor.IsOpen) return;
            string text = level >= 1 ? (IsUsable ? "Feştek’i terminalden al." : "Seviye 1 kapısını aç.") :
                IsUsable ? (upgradeStarted ? "Feştek’in güvenlik seviyesini güncelle." : "Bilgisayarı kullan.") :
                player != null && Vector3.Distance(player.transform.position, transform.position) < 2.5f ?
                    "Feştek’i terminale yerleştir." : "Bilgisayar terminalini araştır.";
            objective?.SetFinaleObjective(text);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            activity = null;
            if (sessionReserved) Release();
            if (idleDrive != null) idleDrive.Stop();
            display?.RemoveClearanceHud();
        }
    }
}
