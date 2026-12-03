using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Interaction
{
    public sealed class FacilityLift : MonoBehaviour, IInteractable
    {
        private enum Phase { Approach, AwaitPower, Powered, Closing, Descending, Stopping, Arrived }

        [SerializeField] private SecurityAccessDoor access;
        [SerializeField] private FestekDockEndpoint power;
        [SerializeField] private InteractionTarget contactTarget;
        [SerializeField] private Transform button;
        [SerializeField] private Transform[] inLeaves;
        [SerializeField] private Transform[] outLeaves;
        [SerializeField] private FacilityFloorIndicator indicator;
        [SerializeField] private Light[] emergency;
        [SerializeField] private Transform operationalLighting;
        private Light[] operationalLights;
        private Renderer[] operationalTubes;
        private MaterialPropertyBlock tubeBlock;
        public void ConfigureOperationalLighting(Transform fixtures) => operationalLighting = fixtures;
        private void SetOperationalLighting(bool powered)
        {
            if (operationalLighting == null) return;
            operationalLights ??= operationalLighting.GetComponentsInChildren<Light>(true);
            operationalTubes ??= operationalLighting.GetComponentsInChildren<Renderer>(true);
            foreach (var lamp in operationalLights) if (lamp != null) lamp.enabled = powered;
            tubeBlock ??= new MaterialPropertyBlock();
            foreach (var tube in operationalTubes)
            {
                if (tube == null || !tube.name.Contains("Fluorescent_Tube")) continue;
                tube.GetPropertyBlock(tubeBlock);
                tubeBlock.SetColor("_EmissionColor", powered ? new Color(.37f,.47f,.37f) : Color.black);
                tube.SetPropertyBlock(tubeBlock);
            }
        }
        [SerializeField] private AudioSource machinery, rails;
        [SerializeField] private AudioClip latch, drive, stop;
        [SerializeField] private FacilityMascot mascot;
        [SerializeField] private ChapterObjectiveManager objective;
        [SerializeField] private Transform cabin;
        [SerializeField] private BoxCollider containment;
        private Phase phase;
        [SerializeField] private BoxCollider receptionInterlock;
        private CharacterController body;
        private bool closingReception;
        public static bool ReceptionEnteredThisSession { get; private set; }
        public void ConfigureReceptionInterlock(BoxCollider gate) => receptionInterlock = gate;
        public static bool IsClearOfThreshold(float center, float extent, float plane) =>
            extent > 0f && center - extent >= plane + .34f;
        private PhysicalContact press;
        private FestekItem energizedWith;
        [SerializeField] private GameObject serviceSector, receptionSector;
        public void ConfigureSectors(GameObject service, GameObject reception)
        {
            serviceSector = service;
            receptionSector = reception;
        }
        private FirstPersonController player;
        private bool suspended;
        private bool wasSuspended;
        private string shown;
        private CameraModeController playerCamera;
        public bool IsConfigured => access != null && power != null && contactTarget != null && contactTarget.Grip.pose == AuthoredGrip.Button && containment != null &&
            inLeaves?.Length == 2 && outLeaves?.Length == 2 && machinery != null && drive != null && mascot != null;
        private Vector3[] entryOpen, exitClosed;
        private Vector3 buttonRest;

        public void Configure(SecurityAccessDoor entry, FestekDockEndpoint supply, InteractionTarget contact,
            Transform cap, Transform[] entryPanels, Transform[] exitPanels, FacilityFloorIndicator floors, Light[] signals,
            AudioSource motor, AudioSource railSource, AudioClip bolt, AudioClip running, AudioClip arrival, FacilityMascot show,
            ChapterObjectiveManager objectives, Transform cab, BoxCollider safety)
        {
            access = entry; power = supply; contactTarget = contact; button = cap;
            inLeaves = entryPanels; outLeaves = exitPanels; indicator = floors; emergency = signals;
            machinery = motor; rails = railSource; latch = bolt; drive = running; stop = arrival; mascot = show; objective = objectives; cabin = cab; containment = safety;
        }

        private void Awake()
        {
            ReceptionEnteredThisSession = false;
            buttonRest = button.localPosition;
            entryOpen = new[] { inLeaves[0].localPosition, inLeaves[1].localPosition };
            exitClosed = new[] { outLeaves[0].localPosition, outLeaves[1].localPosition };
            power.OnAuthorized += Restore;
            SetOperationalLighting(false);
        }

        private void OnDestroy()
        {
            if (power != null) power.OnAuthorized -= Restore;
            if (playerCamera != null) playerCamera.SetFreightVibration(0f);
        }

        internal bool InMotion => phase == Phase.Closing || phase == Phase.Descending || phase == Phase.Stopping || closingReception && !ReceptionEnteredThisSession;
        internal SecurityAccessDoor Entry => access;
        internal FestekDockEndpoint PowerDock => power;

        internal void PrepareForDeveloper(bool arrived, bool approach = false)
        {
            if (!DeveloperTestSession.Active || InMotion || entryOpen == null) return;
            StopAllCoroutines();
            mascot.ResetForDeveloper();
            machinery.Stop();
            rails?.Stop();
            access.SetOpenForDeveloper(true);
            SetDownstreamSector(arrived);
            for (int i = 0; i < inLeaves.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                inLeaves[i].localPosition = entryOpen[i] - Vector3.right * (arrived ? side * 1.70f : 0f);
                outLeaves[i].localPosition = exitClosed[i];
            }
            containment.enabled = arrived;
            receptionInterlock.enabled = arrived;
            closingReception = false;
            ReceptionEnteredThisSession = arrived;
            HattesProgress.SetForTest("FreightSealed", arrived);
            energizedWith = null;
            button.localPosition = buttonRest;
            phase = arrived ? Phase.Arrived : approach ? Phase.Approach : Phase.AwaitPower;
            SetOperationalLighting(arrived);
            indicator.SetFloor(arrived ? 6 : 1);
            shown = null;
        }

        private void Restore(FestekItem item)
        {
            if ((int)phase >= (int)Phase.Powered) return;
            energizedWith = item;
            phase = Phase.Powered;
            SetOperationalLighting(true);
            indicator.SetFloor(1);
            Play(latch, 0.64f);
        }

        private void Update()
        {
            if (player == null) player = FindFirstObjectByType<FirstPersonController>();
            if (player == null || access == null) return;
            if (Suspended || ReceptionEnteredThisSession || closingReception) return;
            if (receptionInterlock != null && (phase == Phase.Arrived || HattesProgress.Has("FreightSealed")))
            {
                if (body == null) body = player.GetComponent<CharacterController>();
                if (body != null && body.enabled)
                {
                    Bounds volume = body.bounds;
                    Vector3 direction = cabin.forward;
                    float footprint = Vector3.Dot(volume.extents, new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z)));
                    float center = Vector3.Dot(volume.center - cabin.position, direction);
                    Vector3 local = cabin.InverseTransformPoint(volume.center);
                    bool restoredReception = phase != Phase.Arrived && local.z > 3f && local.z < 29f &&
                        Mathf.Abs(local.x) < 14f && Mathf.Abs(local.y) < 4f;
                    if ((phase == Phase.Arrived || restoredReception) && IsClearOfThreshold(center, footprint, 3.09f))
                    {
                        if (restoredReception)
                        {
                            ReceptionEnteredThisSession = true;
                            receptionInterlock.enabled = true;
                        }
                        else StartCoroutine(SealReception());
                        return;
                    }
                }
            }
            if (!access.IsOpen) return;
            if (phase == Phase.Approach && InCabin(player.transform.position, 0f)) phase = Phase.AwaitPower;

            string message = phase switch
            {
                Phase.Approach => cabin.InverseTransformPoint(player.transform.position).z < -55f ?
                    "Koridoru keşfet." : "Yük asansörüne ulaş.",
                Phase.AwaitPower => power.Item == null ? "Asansörün elektriğini geri getir." : "Feştek’i çevir.",
                Phase.Powered => "Kırmızı düğmeye bas.",
                Phase.Arrived => "Karşılama salonunu keşfet.",
                _ => "Asansörün varmasını bekle."
            };
            if (message == shown) return;
            shown = message;
            objective?.SetFinaleObjective(message);
        }


        private void OnApplicationPause(bool paused) => suspended = paused;
        private bool Suspended => suspended || Time.timeScale <= 0f;
        private void LateUpdate()
        {
            bool pause = Suspended;
            if (wasSuspended == pause) return;
            wasSuspended = pause;
            mascot.SetPaused(pause);
            if (pause) { machinery.Pause(); rails?.Pause(); }
            else { machinery.UnPause(); rails?.UnPause(); }
        }

        private bool InCabin(Vector3 position, float margin)
        {
            Vector3 local = cabin.InverseTransformPoint(position);
            return Mathf.Abs(local.x) < 3.4f && local.z > -2.90f + margin && local.z < 2.90f - margin &&
                local.y > -0.2f && local.y < 2f;
        }

        public string GetInteractionPrompt() => "[E] - Kırmızı düğmeye bas";
        public bool CanInteract() => !ReceptionEnteredThisSession && press == null && (int)phase < (int)Phase.Closing;
        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract() || interactor == null) return;
            if (phase != Phase.Powered || energizedWith == null || power.Item != null)
            {
                interactor.ShowStatusMessage(phase == Phase.Powered ? "Feştek eline dönüyor." : "Asansörde elektrik yok.");
                return;
            }
            press = PhysicalContact.TryBegin(interactor.gameObject, contactTarget, this);
            if (press != null) StartCoroutine(Press(interactor));
        }

        private IEnumerator Press(PlayerInteractor interactor)
        {
            while (!press.Ready && !press.Failed)
            {
                if (!Suspended) press.Step(Time.deltaTime);
                yield return null;
            }

            bool start = press.Ready && InCabin(interactor.transform.position, 0.43f);
            if (start)
            {
                press.BeginExecution();
                for (float t = 0; t < 0.36f;)
                {
                    if (!Suspended)
                    {
                        t += Time.deltaTime;
                        button.localPosition = buttonRest + Vector3.forward * (0.012f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.36f)));
                        press.RefreshGrip();
                    }
                    yield return null;
                }
            }
            else interactor.ShowStatusMessage(PhysicalContact.ObstructionMessage);
            button.localPosition = buttonRest;
            if (start)
            {
                for (float t = 0f; t < .24f; t += Time.deltaTime)
                {
                    press.FadeContact(1f - Mathf.SmoothStep(0f,1f,t / .24f));
                    press.RefreshGrip();
                    yield return null;
                }
            }
            press.End();
            press = null;
            if (start)
            {
                phase = Phase.Closing;
                containment.enabled = true;
                playerCamera = player.GetComponent<CameraModeController>();
                StartCoroutine(Travel());
            }
        }

        private void SetDownstreamSector(bool downstream)
        {
            if (serviceSector != null) serviceSector.SetActive(!downstream);
            if (receptionSector != null) receptionSector.SetActive(downstream);
        }

        private IEnumerator Travel()
        {
            Play(latch, .88f);
            yield return Slide(inLeaves, entryOpen, 2.02f, -1f);
            SetDownstreamSector(true);
            phase = Phase.Descending;
            machinery.clip = drive;
            machinery.loop = true;
            machinery.volume = 0f;
            if (drive != null) machinery.Play();
            if (rails != null) { rails.volume = 0f; rails.Play(); }
            Vector3 parked = cabin.localPosition;
            Vector3 displacement = Vector3.zero;
            float travelTime = 0f;
            yield return Delay(.70f);
            mascot.Begin(player.transform);
            while (!mascot.Finished)
            {
                if (!Suspended)
                {
                    float fraction = mascot.Progress;
                    travelTime += Time.deltaTime;
                    Vector3 offset = ElevatorMotion.Offset(travelTime, fraction, false);
                    cabin.localPosition = parked + offset;
                    player.transform.position += cabin.parent.TransformVector(offset - displacement);
                    displacement = offset;
                    if (rails != null) rails.volume = ElevatorMotion.Envelope(fraction) * .23f;
                    machinery.volume = Mathf.Lerp(.13f, .32f, Mathf.Clamp01(fraction * 8f)) *
                        Mathf.Lerp(1f, .4f, Mathf.InverseLerp(.90f, 1f, fraction));
                    machinery.pitch = Mathf.Lerp(.81f, 1.04f, Mathf.Clamp01(fraction * 7f)) -
                        Mathf.InverseLerp(.93f, 1f, fraction) * .23f;
                    playerCamera?.SetFreightVibration(Mathf.Clamp01(fraction * 15f) * (1f - Mathf.InverseLerp(.89f, 1f, fraction)));
                    indicator.SetFloor(Mathf.Clamp(1 + Mathf.FloorToInt(fraction * 5f), 1, 6));
                    for (int i = 0; i < emergency.Length; i++)
                        emergency[i].intensity = .64f + .16f * Mathf.Sin(fraction * (180f + 16f * i));
                }
                yield return null;
            }
            cabin.localPosition = parked;
            player.transform.position -= cabin.parent.TransformVector(displacement);
            rails?.Stop();
            phase = Phase.Stopping;
            playerCamera?.SetFreightVibration(0f);
            machinery.Stop();
            machinery.pitch = 1f;
            machinery.volume = 1f;
            Play(stop, .80f);
            indicator.SetFloor(6);
            yield return Delay(1.6f);
            Play(latch, .54f);
            yield return Slide(outLeaves, exitClosed, 2.6f, 1f);
            phase = Phase.Arrived;
        }

        private IEnumerator SealReception()
        {
            closingReception = true;
            // The whole capsule has cleared the threshold. The interlock prevents a sprint
            // back into the swept volume before the solid panels meet.
            receptionInterlock.enabled = true;
            if (rails != null) rails.PlayOneShot(rails.clip, .32f);
            Play(latch, .38f);
            var open = new[] { outLeaves[0].localPosition, outLeaves[1].localPosition };
            yield return Slide(outLeaves, open, 2.1f, -1f);
            Play(stop, .63f);
            HattesProgress.Commit("FreightSealed");
            ReceptionEnteredThisSession = true;
        }

        private IEnumerator Slide(Transform[] leaves, Vector3[] from, float duration, float sign)
        {
            for (float progress = 0; progress < 1f;)
            {
                if (!Suspended)
                {
                    progress = Mathf.Min(1f, progress + Time.deltaTime / duration);
                    for (int index = 0; index < leaves.Length; index++)
                        leaves[index].localPosition = from[index] + Vector3.right * ((index == 0 ? -1f : 1f) *
                            sign * 1.70f * Mathf.SmoothStep(0f, 1f, progress));
                }
                yield return null;
            }
        }

        private IEnumerator Delay(float duration)
        {
            while (duration > 0f)
            {
                if (!Suspended) duration -= Time.deltaTime;
                yield return null;
            }
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null) machinery.PlayOneShot(clip, volume);
        }
    }
}
