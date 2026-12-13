using System;
using System.Collections;
using System.Collections.Generic;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.Gameplay
{
    [Serializable]
    public sealed class MetroMechanism
    {
        public Transform part;
        public Vector3 shift;
        public Vector3 turn;
        private Vector3 rest;
        private Quaternion rotation;
        private bool bound;

        public void Set(float amount)
        {
            if (part == null) return;
            if (!bound)
            {
                bound = true;
                rest = part.localPosition;
                rotation = part.localRotation;
            }
            part.localPosition = rest + shift * amount;
            part.localRotation = rotation * Quaternion.Euler(turn * amount);
        }
    }

    [DefaultExecutionOrder(100)]
    public sealed class MetroExpansion : MonoBehaviour
    {
        [SerializeField] private Transform actor, station;
        [SerializeField] private MetroDialogue dialogue;
        [SerializeField] private ChapterObjectiveManager objectives;
        [SerializeField] private MetroJourney journey;
        [SerializeField] private MetroMechanism[] doors;
        [SerializeField] private MetroMechanism fusePanel, powerPanel, barrier, handwheel;
        [SerializeField] private Transform cableConnector, cableSocket, brokenFuse, spareFuse, fuseSlot, routeModule, moduleSlot;
        [SerializeField] private MetroCable cable;
        [SerializeField] private MetroVentMotor chargingVent;
        [SerializeField] private Light railSignal;
        [SerializeField] private Renderer railSignalLens;
        [SerializeField] private int railSignalSlot;
        private MaterialPropertyBlock signalFinish;
        [SerializeField] private FestekDockEndpoint chargingDock, powerDock;
        [SerializeField] private GameObject serviceEntry, boardingAccess;
        [SerializeField] private GameObject[] roomSectors, distributionLights;
        [SerializeField] private MetroGuideLamp[] guideLamps;
        private bool changingGuide;
        [SerializeField] private Light[] stationPowerLights;
        [SerializeField] private Text controlScreen, energyScreen, distributionScreen, barrierScreen, routeScreen;
        [SerializeField] private Text[] routeStatuses;
        [SerializeField] private AudioSource effects;
        [SerializeField] private AudioClip metal, power, impact, motor;
        private readonly MetroProgress progress = new();
        private readonly Queue<string> dialogueQueue = new();
        private Coroutine speech;
        private InteractionFocus introFocus;
        private bool ready, actionActive, charging, cableHeld, cameraInspected;
        private float actionWatch, introWatch;
        private bool returnedFromService, waitingForBoarding, switchError, hintedEnergy;
        private float boardingStuck;
        private int nextSwitch, guide = -1;
        private float[] preExpansionBrightness;
        private Vector3 cableRest;
        private MetroQuestItem fuseItem, moduleItem;
        private PlayerInventory inventory;
        private Quaternion cableRotation;
        private string controlNotice = "", routeNotice = "";
        private ProtagonistAnimationController carryRig;
        private bool ownsCarryPose;
        private CharacterController playerCapsule;
        private bool wheelCompleted, wheelPosing;
        private InteractionFocus wheelFocus;
        private Transform wheelGripPoint;
        private Vector3 wheelGripRest;
        private Quaternion wheelGripRotation;
        private InteractionFocus cableSeatFocus;
        private CameraModeController cableSeatCamera;
        private InteractionFocus panelFocus;
        private FlashlightPhysicalItem panelTorch;
        private bool panelPosing;

        private static HandGripProfile CableCarryGrip()
        {
            var grip=HandGripProfile.Handle;
            grip.pose=AuthoredGrip.Carry;
            // Match the smaller connector and leave clearance for the authored finger pose.
            grip.closure=.76f;
            grip.objectRadius=.024f;
            grip.palmPad=.012f;
            grip.gripAheadOfKnuckles=.010f;
            grip.elbowOffset=new Vector3(.31f,.95f,.14f);
            return grip;
        }
        private static HandGripProfile WheelGrip()
        {
            var grip=HandGripProfile.Handle;
            grip.pose=AuthoredGrip.Turn;
            grip.closure=.94f;
            grip.objectRadius=.012f;
            return grip;
        }
        [SerializeField] private AudioClip doorOpen, latch, pickup, buttonClick, wheelSound;
        [SerializeField] private AudioSource transferPanelAudio;
        [SerializeField] private AudioClip transferPanelRelease;
        public void ConfigureTransferPanelAudio(AudioSource source, AudioClip release)
        {
            transferPanelAudio = source;
            transferPanelRelease = release;
        }
        public void ConfigureActionAudio(AudioClip door, AudioClip lockClip, AudioClip pickupClip, AudioClip button, AudioClip wheel)
        { doorOpen=door; latch=lockClip; pickup=pickupClip; buttonClick=button; wheelSound=wheel; }
        private bool initialStateCaptured;

        public MetroStage Stage => progress.Stage;
        public string Diagnostics => $"Metro: {(int)Stage + 1}/28 • Tünel parçaları: {journey.ActiveTunnelSegments}/{journey.TunnelCapacity}";
        private bool previewFinale;

        internal Transform StationRoot => station;
        internal void FinishCheckpointRestore() => Restore();

        public void ResetForDeveloper(bool preview)
        {
            OnDisable();
            previewFinale = preview;
            journey.ResetJourney();
            OnEnable();
        }
        public bool Busy => actionActive || introFocus != null || !ready || Stage >= MetroStage.Journey;
        public bool IsConfigured => actor != null && station != null && dialogue != null && journey != null &&
            doors?.Length == 5 && roomSectors?.Length == 5 && guideLamps?.Length == 6 &&
            chargingDock != null && powerDock != null && routeStatuses?.Length == 3;

        public void Configure(Transform player, Transform stationRoot, MetroDialogue voices, ChapterObjectiveManager task,
            MetroJourney train, MetroMechanism[] roomDoors, MetroMechanism fuseAccess, MetroMechanism chargerAccess,
            MetroMechanism trackBarrier, MetroMechanism manualRelease, Transform lead, Transform connectorSocket, MetroCable leadPhysics, Transform oldFuse, Transform newFuse, Transform replacementSlot, Transform module,
            Transform dataSlot, FestekDockEndpoint charger, FestekDockEndpoint transfer, GameObject service,
            GameObject boarding, GameObject[] rooms, MetroGuideLamp[] guides, GameObject[] circuitLights, Light[] functionalLighting,
            Text control, Text chargerDisplay, Text distribution, Text rail, Text routes, Text[] segments,
            MetroVentMotor vent, Light signal, Renderer signalLens, int signalSlot,
            AudioSource oneShots, AudioClip contactClip, AudioClip powerClip, AudioClip impactClip, AudioClip driveClip)
        {
            actor = player; station = stationRoot; dialogue = voices; objectives = task; journey = train;
            doors = roomDoors; fusePanel = fuseAccess; powerPanel = chargerAccess; barrier = trackBarrier; handwheel = manualRelease;
            cableConnector = lead; cableSocket = connectorSocket; cable = leadPhysics;
            brokenFuse = oldFuse; spareFuse = newFuse; fuseSlot = replacementSlot; routeModule = module; moduleSlot = dataSlot;
            chargingDock = charger; powerDock = transfer; serviceEntry = service; boardingAccess = boarding;
            roomSectors = rooms; guideLamps = guides; distributionLights = circuitLights; stationPowerLights = functionalLighting;
            controlScreen = control; energyScreen = chargerDisplay; distributionScreen = distribution;
            barrierScreen = rail; routeScreen = routes; routeStatuses = segments;
            chargingVent = vent; railSignal = signal; railSignalLens = signalLens; railSignalSlot = signalSlot;
            effects = oneShots; metal = contactClip; power = powerClip; impact = impactClip; motor = driveClip;
        }

        private void OnEnable()
        {
            if (!IsConfigured) return;
            chargingDock.OnAuthorized += BeginCharge;
            powerDock.OnAuthorized += TransferPower;
            chargingDock.InstallAcceptanceRule(_ => Stage == MetroStage.CableConnected, "Şarj yuvası henüz hazır değil.");
            powerDock.InstallAcceptanceRule(_ => Stage == MetroStage.PowerPanelRemoved && IsFestekCharged, "Bu yuva şarj edilmiş Feştek gerektiriyor.");
            if (!initialStateCaptured)
            {
                var rig = actor.GetComponentInChildren<ProtagonistAnimationController>(true);
                carryRig = rig;
                rig?.InitializeIfNeeded();
                (cableRest, cableRotation) = (cableConnector.position, cableConnector.rotation);
                fuseItem = spareFuse.GetComponent<MetroQuestItem>();
                moduleItem = routeModule.GetComponent<MetroQuestItem>();
                inventory = actor.GetComponent<PlayerInventory>();
                playerCapsule = actor.GetComponent<CharacterController>();
                wheelGripPoint = handwheel?.part != null ? handwheel.part.Find("Lock_Wheel_Grip") : null;
                if (wheelGripPoint != null) (wheelGripRest, wheelGripRotation) = (wheelGripPoint.localPosition, wheelGripPoint.localRotation);
                preExpansionBrightness = Array.ConvertAll(stationPowerLights, l => l.intensity);
                initialStateCaptured = true;
            }
            Restore();
        }

        private void OnDisable()
        {
            if (!initialStateCaptured) return;
            if (chargingDock != null) chargingDock.OnAuthorized -= BeginCharge;
            if (powerDock != null) powerDock.OnAuthorized -= TransferPower;
            introFocus?.End();
            introFocus = null;
            StopAllCoroutines();
            EndCableSeatFocus();
            RestorePanelGrip();
            dialogueQueue.Clear();
            dialogue.StopPlayback();
            speech = null;
            waitingForBoarding = ready = charging = actionActive = false;
            boardingStuck = 0f;
            cableTracking = cableHeld = false;
            ReleaseCablePose();
            RestoreWheelPose(Stage >= MetroStage.BarrierUnlocked);
            EndWheelFocus();
        }

        public void Restore()
        {
            EndCableSeatFocus();
            RestorePanelGrip();
            progress.Restore();
            RestoreWheelPose(Stage >= MetroStage.BarrierUnlocked);
            EndWheelFocus();
            cableTracking = cableHeld = actionActive = charging = returnedFromService = false;
            ReleaseCablePose();
            RestorePart(fuseItem, progress.HasSpareFuse, Stage >= MetroStage.FuseInstalled, fuseSlot);
            // Retire the legacy route module, including any stored copy from an older checkpoint.
            RestorePart(moduleItem, false, false, moduleSlot);
            moduleItem.gameObject.SetActive(false);
            nextSwitch = 0;
            switchError = cameraInspected = false;
            hintedEnergy = false;
            returnedFromService = Stage > MetroStage.BarrierRaised;
            controlNotice = Stage switch
            {
                >= MetroStage.ServiceAccess and < MetroStage.BarrierRaised => "HATA: RAY HATTI ENGELLİ.",
                >= MetroStage.MetroPowered => "ENERJİ AKTARIMI TAMAMLANDI.\nMETRO GÜÇ SİSTEMİ AKTİF.",
                >= MetroStage.EnergyRoom => "HATA: ELEKTRİK YETERSİZ.",
                _ => ""
            };
            routeNotice = "";
            // A save can carry Metro stages without the legacy arrival flag, for example an
            // older build or a developer jump. The station must never lock in that case.
            ready = HattesProgress.Has(Cinematics.ForgottenTransit.StationFinished) || Stage > MetroStage.Arrival;
            if (Stage == MetroStage.Arrival) ready = false;
            Refresh();
            ApplyGuide(1f); // restore without blending through the previous checkpoint
            cable.ResetLead();
            // Only run the opening when the doors are not already open. A checkpoint restore or a
            // sector reactivation used to replay the door travel sound and motion from closed leaves.
            if (Stage == MetroStage.Boarding)
            {
                if (!journey.BoardingReady) StartCoroutine(journey.OpenDoors());
            }
            else journey.PrepareStationTunnel();
        }

        private bool IsFestekCharged => Stage >= MetroStage.Charged && Stage < MetroStage.MetroPowered;

        private void Update()
        {
            if (changingGuide) ApplyGuide(Time.deltaTime / .21f);
            Watchdog();
            if (cableHeld && !actionActive && carryRig != null)
            {
                var grip=CableCarryGrip();
                float height=playerCapsule != null ? playerCapsule.height : 1.8f;
                carryRig.PoseCalibratedGrip(PreferredInteractionHand.Left,
                    actor.TransformPoint(new Vector3(-.23f,Mathf.Clamp(height*.67f,.66f,1.18f),.32f)),
                    actor.rotation*Quaternion.Euler(8f,-22f,12f),grip,1f);
                ownsCarryPose = true;
            }
            else if (!cableHeld && !actionActive) ReleaseCablePose();
            if (!ready && !HattesProgress.Has(Cinematics.ForgottenTransit.StationFinished)) return;
            Vector3 spot = station.InverseTransformPoint(actor.position);
            if (!ready)
            {
                if (Stage == MetroStage.Arrival && introFocus == null && spot.z > 1.2f && spot.z < 35f)
                    StartCoroutine(WakeStation());
                return;
            }
            if (Stage == MetroStage.EnergyRoom && !hintedEnergy && spot.x < -15.75f &&
                spot.z > 19.4f && spot.z < 27.0f)
            {
                hintedEnergy = true;
                Cue("EnergyHint");
                Refresh();
            }
            if (cableHeld && !actionActive)
            {
                var energyPosition = roomSectors[1].transform.InverseTransformPoint(actor.position);
                if (energyPosition.z > -.22f || energyPosition.z < -9.55f || Mathf.Abs(energyPosition.x) > 3.9f)
                {
                    cableHeld = false;
                    cableConnector.SetPositionAndRotation(cableRest, cableRotation);
                    cable.ResetLead();
                    actor.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Kablo enerji odasında kalmalı.");
                    Refresh();
                }
            }
            if (Stage == MetroStage.Charged && chargingDock.Item == null && !charging)
            {
                Advance(MetroStage.Charged, "Charged");
            }
            if (Stage == MetroStage.BarrierRaised && spot.x > -14.4f && spot.z > 0f && spot.z < 56f && !returnedFromService)
            {
                returnedFromService = true;
                Cue("RouteHint");
                Refresh();
            }
            if (Stage == MetroStage.RouteApproved && spot.x > -14.4f && spot.z > 0f && spot.z < 56f && speech == null)
                StartCoroutine(PrepareBoarding());
            if (Stage == MetroStage.Boarding && !waitingForBoarding && journey.BoardingReady &&
                journey.ContainsPassenger(actor.position) && speech == null)
                StartCoroutine(Depart());
            // A stopped door coroutine must not strand the player at a closed train for good.
            if (Stage == MetroStage.Boarding && !journey.DoorsMoving && !journey.BoardingReady)
            {
                boardingStuck += Time.deltaTime;
                if (boardingStuck > 5f)
                {
                    boardingStuck = 0f;
                    StartCoroutine(journey.OpenDoors());
                }
            }
            else boardingStuck = 0f;
        }

        // A cancelled coroutine must never leave interaction disabled for good.
        private void Watchdog()
        {
            if (actionActive)
            {
                actionWatch += Time.deltaTime;
                if (actionWatch > 15f) { actionActive = false; actionWatch = 0f; }
            }
            else actionWatch = 0f;
            if (introFocus != null)
            {
                introWatch += Time.deltaTime;
                if (introWatch > 30f)
                {
                    introFocus.End();
                    introFocus = null;
                    ready = true;
                    if (Stage == MetroStage.Arrival) Advance(MetroStage.Arrival);
                }
            }
            else introWatch = 0f;
        }

        private void LateUpdate()
        {
            if (cableTracking && carryRig!=null)
            {
                cableMeasured=carryRig.TryGetCalibratedGrip(PreferredInteractionHand.Left,CableCarryGrip(),out measuredCable);
                if (cableMeasured && cableHeld)
                    cableConnector.SetPositionAndRotation(measuredCable.position,measuredCable.rotation);
            }
            else if (cableHeld && !actionActive) CarryCable();
        }

        private void ReleaseCablePose()
        {
            if (!ownsCarryPose) return;
            carryRig?.ClearPhysicalContact(PreferredInteractionHand.Left);
            ownsCarryPose = false;
        }

        private bool cableTracking;
        private Pose measuredCable;
        private bool cableMeasured;

        private static bool Near(Pose pose, Vector3 position, Quaternion rotation, float distance, float angle) =>
            Vector3.Distance(pose.position, position) < distance && Quaternion.Angle(pose.rotation, rotation) < angle;

        private Vector3 CarryAnchor()
        {
            float height = playerCapsule != null ? playerCapsule.height : 1.8f;
            return actor.TransformPoint(new Vector3(-.23f, Mathf.Clamp(height * .67f, .66f, 1.18f), .32f));
        }

        private Quaternion CarryRotation() => actor.rotation * Quaternion.Euler(8f, -22f, 12f);

        private IEnumerator PickUpCable(PhysicalContact contact)
        {
            var grip = CableCarryGrip();
            Vector3 start = cableConnector.position;
            Quaternion rotation = cableConnector.rotation;
            cableMeasured = false;
            cableTracking = carryRig != null;
            try
            {
                Play(pickup, .48f);
                for (float t = 0f; t < .30f; t += Time.deltaTime)
                {
                    carryRig?.PoseCalibratedGrip(PreferredInteractionHand.Left, start, rotation, grip, 1f);
                    yield return null;
                    if (contact.Failed || cableMeasured && Near(measuredCable, start, rotation, .07f, 30f)) break;
                }
                cableTracking = false;
                cableHeld = true;
                yield return MoveCableInHand(CarryAnchor(), CarryRotation(), .40f);
                Refresh();
            }
            finally { cableTracking = false; }
        }

        internal bool TrySeatCable(PlayerInteractor interactor, InteractionTarget target)
        {
            if (interactor == null || actor == null || interactor.transform != actor || target == null ||
                Busy || !Available(MetroAction.ConnectCable) || cableConnector == null || cableSocket == null)
                return false;

            if (!HasCableSeatReach(target))
            {
                interactor.ShowStatusMessage("Kabloyu bağlamak için yuvanın açık tarafına yaklaş.");
                return false;
            }

            StartCoroutine(SeatCable(target, interactor));
            return true;
        }

        private bool HasCableSeatReach(InteractionTarget target)
        {
            if (actor == null || target == null || target.HandTarget == null || cableSocket == null || cableConnector == null)
                return false;
            Vector3 toPlayer = actor.position - cableSocket.position;
            Vector3 eye = actor.position + Vector3.up * (playerCapsule != null ? playerCapsule.height * .8f : 1.3f);
            return target.IsWithinReach(actor.position) && Vector3.Dot(toPlayer, cableSocket.forward) <= -.08f &&
                InteractionApproach.ClearTargetLine(eye, target.HandTarget.position, actor, target.transform, target, out _,
                    ignoredMovingItem: cableConnector);
        }

        private IEnumerator SeatCable(InteractionTarget target, PlayerInteractor interactor)
        {
            actionActive = true;
            cableSeatFocus = InteractionFocus.Begin(actor.gameObject, null, this, steerGaze: false);
            if (cableSeatFocus != null)
            {
                cableSeatFocus.Follow(cableSocket);
                var camera = actor.GetComponent<CameraModeController>();
                if (camera != null && !camera.IsThirdPerson)
                {
                    cableSeatCamera = camera;
                    camera.SetCloseContactCamera(true);
                }
            }
            float bend = cableSeatFocus != null && (playerCapsule == null || playerCapsule.height > 1.45f) ? .34f : 0f;
            try
            {
                // Animate the connector itself on its authored axis. IK follows it and may
                // clamp the arm's reach without changing the physical seating result.
                yield return MoveCableInHand(target.HandTarget.position, cableSocket.rotation, .42f, 0f, bend);
                if (Stage != MetroStage.EnergyRoom || !cableHeld) yield break;
                if (!HasCableSeatReach(target))
                {
                    interactor?.ShowStatusMessage("Yuvanın önünde kalıp yeniden dene.");
                    yield break;
                }
                yield return MoveCableInHand(cableSocket.position, cableSocket.rotation, .17f, bend, bend);
                if (Stage != MetroStage.EnergyRoom || !cableHeld) yield break;
                // An unreserved/aborted approach must not authorize a remote connection.
                // The moving plug itself is ignored, never the wall or other blockers.
                if (!HasCableSeatReach(target))
                {
                    interactor?.ShowStatusMessage("Kablo bağlanmadı. Yuvaya yaklaş.");
                    yield break;
                }
                cableConnector.SetPositionAndRotation(cableSocket.position, cableSocket.rotation);
                cableHeld = false;
                ReleaseCablePose();
                Play(buttonClick, .46f);
                Play(power, .42f);
                Advance(MetroStage.EnergyRoom, "Cable");
                for (float t = 0f; bend > 0f && t < .21f; t += Time.deltaTime)
                {
                    carryRig?.SetLowReach(bend * (1f - Mathf.SmoothStep(0f, 1f, t / .21f)));
                    yield return null;
                }
            }
            finally
            {
                ReleaseCablePose();
                EndCableSeatFocus();
                actionActive = false;
                if (cableHeld) CarryCable();
            }
        }

        private IEnumerator MoveCableInHand(Vector3 destination, Quaternion rotation, float duration,
            float bendStart = 0f, float bendEnd = 0f)
        {
            var grip = CableCarryGrip();
            Vector3 start = cableConnector.position;
            Quaternion startRotation = cableConnector.rotation;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float blend = Mathf.SmoothStep(0f, 1f, t / duration);
                Vector3 point = Vector3.Lerp(start, destination, blend);
                Quaternion orientation = Quaternion.Slerp(startRotation, rotation, blend);
                cableConnector.SetPositionAndRotation(point, orientation);
                if (carryRig != null)
                {
                    if (bendStart > 0f || bendEnd > 0f)
                        carryRig.SetLowReach(Mathf.Lerp(bendStart, bendEnd, blend));
                    carryRig.PoseCalibratedGrip(PreferredInteractionHand.Left, point, orientation, grip, 1f);
                    ownsCarryPose = true;
                }
                yield return null;
            }
            cableConnector.SetPositionAndRotation(destination, rotation);
        }

        private void EndCableSeatFocus()
        {
            cableSeatCamera?.SetCloseContactCamera(false);
            cableSeatCamera = null;
            if (cableSeatFocus != null)
            {
                carryRig?.SetLowReach(0f);
                if (cableSeatFocus.IsOwnedBy(this)) cableSeatFocus.End();
            }
            cableSeatFocus = null;
        }

        private void CarryCable()
        {
            if (cableConnector==null || actor==null) return;
            if (carryRig!=null && carryRig.TryGetCalibratedGrip(PreferredInteractionHand.Left,CableCarryGrip(),out var palm))
            {
                // The plug geometry is centered in its pivot by CAD(). Its grip frame is
                // +Z along the connector axis. Align the center to the actual palm every frame.
                cableConnector.SetPositionAndRotation(palm.position,palm.rotation);
                return;
            }
            // Safe attachment: without a solved hand the connector follows the carry anchor,
            // so the cable can never be left behind in mid-air.
            cableConnector.SetPositionAndRotation(CarryAnchor(),CarryRotation());
        }

        // Last-resort path for a legitimate, unobstructed pickup when the physical contact
        // sequence cannot run at all. It keeps the stage, reach and line-of-sight checks.
        public bool TryFallbackPickup(PlayerInteractor interactor)
        {
            if (actionActive || actor==null || cableConnector==null || !Available(MetroAction.PickUpCable)) return false;
            if ((cableConnector.position-actor.position).sqrMagnitude > 6.76f) return false;
            if (!CableInSight())
            {
                interactor?.ShowStatusMessage("Kablo görüş alanında değil; biraz yaklaş.");
                return false;
            }
            StartCoroutine(FallbackPickup(interactor));
            return true;
        }

        private IEnumerator FallbackPickup(PlayerInteractor interactor)
        {
            actionActive=true;
            var grip=CableCarryGrip();
            try
            {
                Play(pickup,.48f);
                Vector3 from=cableConnector.position;
                Quaternion fromRotation=cableConnector.rotation;
                for (float t=0f;t<.34f;t+=Time.deltaTime)
                {
                    if (carryRig!=null) carryRig.PoseCalibratedGrip(PreferredInteractionHand.Left,from,fromRotation,grip,1f);
                    yield return null;
                }
                cableHeld=true;
                Vector3 to=CarryAnchor();
                Quaternion toRotation=CarryRotation();
                for (float t=0f;t<.40f;t+=Time.deltaTime)
                {
                    float f=Mathf.SmoothStep(0f,1f,t/.40f);
                    Vector3 p=Vector3.Lerp(from,to,f);
                    Quaternion q=Quaternion.Slerp(fromRotation,toRotation,f);
                    cableConnector.SetPositionAndRotation(p,q);
                    if (carryRig!=null) carryRig.PoseCalibratedGrip(PreferredInteractionHand.Left,p,q,grip,1f);
                    yield return null;
                }
                cableConnector.SetPositionAndRotation(to,toRotation);
                interactor?.ShowStatusMessage("Kablo alındı. Şarj yuvasına tak.");
                Refresh();
            }
            finally { actionActive=false; }
        }

        // A pickup must not read through a wall. Hits next to the plug are the floor or skirting.
        private bool CableInSight()
        {
            Vector3 eye=actor.position+Vector3.up*1.05f;
            Vector3 target=cableConnector.position+Vector3.up*.04f;
            Vector3 delta=target-eye;
            float distance=delta.magnitude;
            if (distance<.001f) return true;
            var blocked=Physics.RaycastAll(eye,delta/distance,distance+.12f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            foreach (var hit in blocked)
            {
                Transform surface=hit.collider.transform;
                if (surface.IsChildOf(actor) || surface.IsChildOf(cableConnector) || cableConnector.IsChildOf(surface)) continue;
                if (Vector3.Distance(hit.point,cableConnector.position)<.22f) continue;
                return false;
            }
            return true;
        }

        private IEnumerator WakeStation()
        {
            introFocus = InteractionFocus.Begin(actor.gameObject, guideLamps[0].transform, this);
            if (introFocus == null) yield break;
            for (int i = 0; i < 4; i++)
            {
                SetGuide(i);
                Play(power, .28f);
                yield return new WaitForSeconds(.27f);
            }
            SetGuide(0);
            yield return dialogue.Play("Intro", actor);
            introFocus.End();
            introFocus = null;
            ready = true;
            Advance(MetroStage.Arrival);
        }

        public bool Available(MetroAction action) => action switch
        {
            MetroAction.OpenControlRoom => Stage >= MetroStage.ControlRoom && Stage < MetroStage.Boarding && !DoorOpened(0),
            MetroAction.UseControl => Stage == MetroStage.ControlRoom || Stage == MetroStage.MetroPowered && powerDock.Item == null,
            MetroAction.OpenEnergyRoom => Stage >= MetroStage.EnergyRoom && Stage < MetroStage.Boarding && !DoorOpened(1),
            MetroAction.PickUpCable => Stage == MetroStage.EnergyRoom && !cableHeld && cableConnector != null,
            MetroAction.ConnectCable => Stage == MetroStage.EnergyRoom && cableHeld,
            MetroAction.OpenDistributionRoom => Stage >= MetroStage.DistributionRoom && Stage < MetroStage.Boarding && !DoorOpened(2),
            MetroAction.OpenFusePanel => Stage == MetroStage.DistributionRoom,
            MetroAction.TakeSpareFuse => (Stage is MetroStage.DistributionRoom or MetroStage.FusePanelOpen) && !HasPart(fuseItem),
            MetroAction.WithdrawFuse => Stage == MetroStage.SpareFuseCollected,
            MetroAction.InsertFuse => Stage == MetroStage.FaultyFuseRemoved && HasPart(fuseItem),
            MetroAction.LightingSwitch or MetroAction.SecuritySwitch or MetroAction.LineSwitch => Stage == MetroStage.FuseInstalled &&
                (int)action-(int)MetroAction.LightingSwitch >= nextSwitch,
            MetroAction.RemoveAccessPanel => Stage == MetroStage.DistributionRestored,
            MetroAction.OpenService => Stage >= MetroStage.ServiceAccess && Stage < MetroStage.Boarding && !DoorOpened(4),
            MetroAction.InspectCamera => Stage >= MetroStage.ServiceAccess && !cameraInspected,
            MetroAction.OperateBarrier => Stage is MetroStage.ServiceAccess or MetroStage.BarrierUnlocked,
            MetroAction.ReleaseBarrierLock => Stage == MetroStage.BarrierDiagnosed,
            MetroAction.OpenRouteRoom => Stage < MetroStage.Boarding && !DoorOpened(3) &&
                (Stage > MetroStage.BarrierRaised || Stage == MetroStage.BarrierRaised && returnedFromService),
            MetroAction.SelectService or MetroAction.SelectStorage => Stage == MetroStage.RouteRoom,
            MetroAction.SelectMainCenter => Stage is >= MetroStage.RouteRoom and <= MetroStage.ModuleInstalled,
            MetroAction.EnableFirstTerminal => Stage == MetroStage.MainCenterSelected,
            MetroAction.CollectModule => Stage == MetroStage.FirstTerminalOnline && !HasPart(moduleItem),
            MetroAction.InstallModule => Stage == MetroStage.ModuleCollected && HasPart(moduleItem),
            MetroAction.EnableSecondTerminal => Stage == MetroStage.ModuleInstalled,
            _ => false
        };

        public string Unavailable(MetroAction action) => action switch
        {
            MetroAction.OpenEnergyRoom or MetroAction.OpenDistributionRoom or MetroAction.OpenRouteRoom or MetroAction.OpenService => "Kapı kilitli.",
            MetroAction.ConnectCable => "Önce yerdeki kabloyu al.",
            MetroAction.InsertFuse => "Yuvanın boş ve yedek sigortanın çantanda olması gerekiyor.",
            MetroAction.ReleaseBarrierLock => "Önce kontrol panelinden kilidi denetle.",
            MetroAction.EnableSecondTerminal => "İkinci bağlantı için veri modülü gerekiyor.",
            _ => "Bu işlem şu anda kullanılamıyor."
        };

        public bool TryUseDirect(MetroAction action, PlayerInteractor interactor)
        {
            if (Busy || !Available(action))
            {
                interactor?.ShowStatusMessage(Unavailable(action));
                return false;
            }
            StartCoroutine(Execute(action,null));
            return true;
        }

        public IEnumerator Execute(MetroAction action, PhysicalContact contact)
        {
            if (actionActive || !Available(action)) yield break;
            if ((action is MetroAction.RemoveAccessPanel or MetroAction.PickUpCable or MetroAction.ReleaseBarrierLock) &&
                (contact==null || !contact.Ready)) yield break;
            if (action == MetroAction.ConnectCable) yield break;
            actionActive = true;
            try
            {
                // Only moving hardware clanks. Reading a screen or pressing a route key
                // used to trigger the metal knock on every single action.
                switch (action)
                {
                    case MetroAction.TakeSpareFuse: case MetroAction.CollectModule:
                        Play(pickup,.48f); break;
                    case MetroAction.InsertFuse: case MetroAction.InstallModule:
                        Play(buttonClick,.46f); break;
                    case MetroAction.LightingSwitch: case MetroAction.SecuritySwitch: case MetroAction.LineSwitch:
                    case MetroAction.EnableFirstTerminal: case MetroAction.EnableSecondTerminal:
                        Play(buttonClick,.55f); break;
                    case MetroAction.OpenFusePanel: case MetroAction.WithdrawFuse:
                        Play(latch,.42f); break;
                }
                switch (action)
                {
                    case MetroAction.OpenControlRoom: yield return OpenDoor(0); break;
                    case MetroAction.OpenEnergyRoom: yield return OpenDoor(1); break;
                    case MetroAction.OpenDistributionRoom: yield return OpenDoor(2); break;
                    case MetroAction.OpenRouteRoom:
                        yield return OpenDoor(3);
                        Advance(MetroStage.BarrierRaised, "SelectRoute");
                        break;
                    case MetroAction.OpenService: yield return OpenDoor(4); break;
                    case MetroAction.UseControl:
                        if (Stage == MetroStage.ControlRoom)
                        {
                            controlNotice = "HATA: ELEKTRİK YETERSİZ.";
                            Reject();
                            Advance(MetroStage.ControlRoom, "NoPower");
                        }
                        else if (Stage == MetroStage.MetroPowered && powerDock.Item == null)
                        {
                            controlNotice = "HATA: RAY HATTI ENGELLİ.";
                            Reject();
                            Advance(MetroStage.MetroPowered, "RailError");
                        }
                        else actor.GetComponent<PlayerInteractor>()?.ShowStatusMessage(
                            Stage < MetroStage.MetroPowered ? "Enerji hazırlığı tamamlanmadı." : "İstasyon hazırlığı devam ediyor.");
                        break;
                    case MetroAction.PickUpCable:
                        yield return PickUpCable(contact);
                        break;
                    case MetroAction.OpenFusePanel:
                        yield return Animate(fusePanel, 0f, 1f, .78f);
                        progress.RecordFusePanelOpen();
                        if (!HasPart(fuseItem)) Cue("FuseHint");
                        break;
                    case MetroAction.TakeSpareFuse:
                        if (!StorePart(fuseItem)) { actor.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Sigorta çantaya alınamadı; tekrar dene."); break; }
                        progress.RecordSpareFuse();
                        break;
                    case MetroAction.WithdrawFuse:
                        yield return WithdrawDamagedFuse();
                        Advance(MetroStage.SpareFuseCollected);
                        break;
                    case MetroAction.InsertFuse:
                        yield return InstallPart(fuseItem, fuseSlot, .53f);
                        Advance(MetroStage.FaultyFuseRemoved);
                        break;
                    case MetroAction.LightingSwitch:
                    case MetroAction.SecuritySwitch:
                    case MetroAction.LineSwitch:
                        yield return Switch((int)action - (int)MetroAction.LightingSwitch);
                        break;
                    case MetroAction.RemoveAccessPanel:
                        yield return RemovePanel(contact);
                        Advance(MetroStage.DistributionRestored);
                        break;
                    case MetroAction.InspectCamera:
                        cameraInspected = true;
                        Cue("BrokenCamera");
                        break;
                    case MetroAction.OperateBarrier:
                        yield return OperateRailBarrier();
                        break;
                    case MetroAction.ReleaseBarrierLock:
                        yield return ReleaseBarrierLock(contact);
                        break;
                    case MetroAction.SelectService: routeNotice = "SERVİS İSTASYONU • BULUNDUĞUNUZ KONUM"; break;
                    case MetroAction.SelectStorage: routeNotice = "GÜZERGÂH KAPALI."; Reject(); break;
                    case MetroAction.SelectMainCenter: yield return ApproveRouteFromComputer(); break;
                    case MetroAction.EnableFirstTerminal: Advance(MetroStage.MainCenterSelected); break;
                    case MetroAction.CollectModule:
                        if (StorePart(moduleItem)) Advance(MetroStage.FirstTerminalOnline);
                        else actor.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Veri modülü çantaya alınamadı; tekrar dene.");
                        break;
                    case MetroAction.InstallModule:
                        yield return InstallPart(moduleItem, moduleSlot, .55f);
                        Advance(MetroStage.ModuleCollected);
                        break;
                    case MetroAction.EnableSecondTerminal: Advance(MetroStage.ModuleInstalled, "Ready"); break;
                }
                Refresh();
            }
            finally { actionActive = false; }
        }

        // Keep the historical checkpoint keys stable: the physical module puzzle is now
        // a software handshake with two network nodes, authorized from the HATTES PC.
        private IEnumerator ApproveRouteFromComputer()
        {
            if (Stage == MetroStage.RouteRoom) Advance(MetroStage.RouteRoom);
            while (Stage >= MetroStage.MainCenterSelected && Stage <= MetroStage.ModuleInstalled)
            {
                routeNotice = Stage switch
                {
                    MetroStage.MainCenterSelected => "1/4 • Ray güvenlik bağlantısı denetleniyor...",
                    MetroStage.FirstTerminalOnline => "2/4 • Ana Merkez ile bağlantı kuruluyor...",
                    MetroStage.ModuleCollected => "3/4 • Güzergâh verisi doğrulanıyor...",
                    _ => "4/4 • Sefer izni hazırlanıyor..."
                };
                Refresh();
                Play(buttonClick,.24f);
                yield return new WaitForSeconds(1.25f);
                var current=Stage;
                Advance(current,current==MetroStage.ModuleInstalled ? "Ready" : null);
            }
            SecurityTerminalAudio.Play(effects, SecurityTerminalAudio.Cue.Complete);
        }

        private IEnumerator OpenDoor(int index)
        {
            if (doors[index].part == null || DoorOpened(index)) yield break;
            if (roomSectors != null) roomSectors[index].SetActive(true);
            Play(doorOpen, .63f);
            yield return Animate(doors[index], 0f, 1f, 1.12f);
            HattesProgress.Commit("MetroV1.Door" + index);
        }

        private static bool DoorOpened(int index) => HattesProgress.Has("MetroV1.Door" + index);

        private IEnumerator WithdrawDamagedFuse()
        {
            Vector3 start = brokenFuse.position;
            for (float time = 0f; time < .45f; time += Time.deltaTime)
            {
                brokenFuse.position = Vector3.Lerp(start, start + fuseSlot.forward * .21f - Vector3.up * .08f, time / .45f);
                yield return null;
            }
            brokenFuse.gameObject.SetActive(false);
        }

        internal bool TryFallbackPanel(PlayerInteractor interactor, InteractionTarget target)
        {
            if (interactor == null || interactor.transform != actor || target == null || powerPanel.part == null ||
                Busy || !Available(MetroAction.RemoveAccessPanel) || !target.IsWithinReach(actor.position))
                return false;
            Vector3 eye = actor.position + Vector3.up * (playerCapsule != null ? playerCapsule.height * .8f : 1.3f);
            if (Vector3.Dot(actor.position - powerPanel.part.position, powerPanel.part.forward) <= .18f ||
                !InteractionApproach.ClearTargetLine(eye, target.HandTarget.position, actor, target.transform, target, out _))
                return false;
            StartCoroutine(RemovePanelFromReach(target.HandTarget));
            return true;
        }

        private IEnumerator RemovePanelFromReach(Transform hand)
        {
            actionActive = true;
            panelFocus = InteractionFocus.Begin(actor.gameObject, hand, this, steerGaze: false);
            try
            {
                yield return RemovePanel(null, hand);
                Advance(MetroStage.DistributionRestored);
            }
            finally
            {
                RestorePanelGrip();
                actionActive = false;
            }
        }

        private IEnumerator RemovePanel(PhysicalContact contact, Transform leftGrip = null)
        {
            if (transferPanelAudio != null && transferPanelRelease != null)
                transferPanelAudio.PlayOneShot(transferPanelRelease, .64f);
            else Play(latch, .42f);

            var torch = FindFirstObjectByType<FlashlightPhysicalItem>();
            if (torch != null && torch.CurrentState == FlashlightPhysicalState.HeldInHandBone)
            {
                panelTorch = torch;
                torch.AttachToCameraRig();
            }
            panelPosing = true;
            try
            {
                for (float time = 0f; time < 1.16f; time += Time.deltaTime)
                {
                    float t = Mathf.SmoothStep(0f, 1f, time / 1.16f);
                    powerPanel.Set(t);
                    float weight = Mathf.Sin(t * Mathf.PI) * .94f;
                    if (carryRig != null)
                    {
                        Vector3 grip = powerPanel.part.TransformPoint(Vector3.right * .21f);
                        carryRig.SetPhysicalWrist(PreferredInteractionHand.Right, grip, powerPanel.part.rotation,
                            HandGripProfile.Handle, weight);
                        if (leftGrip != null)
                            carryRig.SetPhysicalContact(PreferredInteractionHand.Left, leftGrip, HandGripProfile.Handle, weight);
                    }
                    contact?.RefreshGrip();
                    yield return null;
                }
                powerPanel.Set(1f);
            }
            finally { RestorePanelGrip(); }
        }

        private void RestorePanelGrip()
        {
            if (panelPosing) carryRig?.ClearPhysicalContact(PreferredInteractionHand.Right);
            panelPosing = false;
            if (panelTorch != null) panelTorch.AttachToHand();
            panelTorch = null;
            if (panelFocus == null) return;
            if (panelFocus.IsOwnedBy(this)) panelFocus.End();
            panelFocus = null;
            carryRig?.ClearPhysicalContact(PreferredInteractionHand.Left);
        }

        private IEnumerator Switch(int index)
        {
            if (index == nextSwitch)
            {
                distributionLights[index].SetActive(true);
                Play(power, .34f);
                nextSwitch++;
                if (nextSwitch != 3)
                {
                    actor.GetComponent<PlayerInteractor>()?.ShowStatusMessage(nextSwitch == 1 ? "Aydınlatma aktif. Şimdi güvenlik sistemini başlat." : "Güvenlik aktif. Şimdi metro güç hattını başlat.");
                    yield break;
                }
                Advance(MetroStage.FuseInstalled, "Distribution");
                Play(impact, .58f);
                Cue("ReturnPower");
                yield break;
            }
            nextSwitch = 0;
            switchError = true;
            Reject();
            foreach (var l in distributionLights) l.SetActive(false);
            Refresh();
            yield return new WaitForSeconds(.8f);
            switchError = false;
        }

        internal bool TryFallbackWheel(PlayerInteractor interactor, InteractionTarget target)
        {
            if (interactor == null || interactor.transform != actor || target == null || target.StandAnchor == null ||
                wheelGripPoint == null || Busy || !Available(MetroAction.ReleaseBarrierLock) || !target.IsWithinReach(actor.position))
                return false;
            Vector3 front = Vector3.ProjectOnPlane(target.StandAnchor.position - wheelGripPoint.position, Vector3.up).normalized;
            Vector3 eye = actor.position + Vector3.up * (playerCapsule != null ? playerCapsule.height * .8f : 1.3f);
            if (Vector3.Dot(actor.position - wheelGripPoint.position, front) < .16f ||
                !InteractionApproach.ClearTargetLine(eye, wheelGripPoint.position, actor, target.transform, target, out _)) return false;
            wheelFocus = InteractionFocus.Begin(actor.gameObject, wheelGripPoint, this);
            if (wheelFocus == null) return false;
            StartCoroutine(ReleaseWheelFromReach());
            return true;
        }

        private IEnumerator ReleaseWheelFromReach()
        {
            actionActive = true;
            try { yield return ReleaseBarrierLock(null); }
            finally
            {
                EndWheelFocus();
                actionActive = false;
            }
        }

        private void EndWheelFocus()
        {
            if (wheelFocus != null && wheelFocus.IsOwnedBy(this)) wheelFocus.End();
            wheelFocus = null;
        }

        private IEnumerator ReleaseBarrierLock(PhysicalContact contact)
        {
            yield return AnimateHandwheel(contact);
            if (wheelCompleted) Advance(MetroStage.BarrierDiagnosed);
            else actor.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Çark kavranamadı. Önünde durup yeniden dene.");
        }

        private void RestoreWheelPose(bool released)
        {
            if (wheelPosing) carryRig?.ClearPhysicalContact(PreferredInteractionHand.Left);
            wheelPosing = false;
            if (wheelGripPoint != null)
            {
                wheelGripPoint.localPosition = wheelGripRest;
                wheelGripPoint.localRotation = wheelGripRotation;
            }
            if (handwheel?.part != null) handwheel.Set(released ? 1f : 0f);
        }

        private IEnumerator AnimateHandwheel(PhysicalContact contact)
        {
            wheelCompleted = false;
            if (contact?.Failed == true || wheelGripPoint == null || handwheel?.part == null) yield break;
            Transform point = wheelGripPoint;
            var grip=WheelGrip();
            handwheel.Set(0f);
            wheelPosing = true;
            try
            {
                // Phase 1: the existing PhysicalContact approach has already aligned the
                // body. Settle the closed fingers on the upper rim before moving the valve.
                for (float t=0;t<.38f;t+=Time.deltaTime)
                {
                    if (contact?.Failed == true) yield break;
                    carryRig?.SetPhysicalContact(PreferredInteractionHand.Left,point,grip,1f);
                    yield return null;
                }
                // The approach already validated reach. A missed calibration only changes the
                // hand presentation and must never block the mandatory barrier lock.
                // Phase 2: three controlled 110-degree turns. The hand follows a material
                // point on the moving rim. Between turns release, move back and regrip;
                // this avoids twisting the wrist through a full revolution.
                for (int turn=0;turn<3;turn++)
                {
                    Play(wheelSound,.44f);
                    for (float t=0;t<.88f;t+=Time.deltaTime)
                    {
                        if (contact?.Failed == true) yield break;
                        float f=Mathf.SmoothStep(0,1,t/.88f);
                        handwheel.Set((turn+f)/3f);
                        carryRig?.PoseCalibratedGrip(PreferredInteractionHand.Left,point.position,
                            Quaternion.LookRotation(point.right,-point.forward),grip,1f);
                        yield return null;
                    }
                    handwheel.Set((turn+1)/3f);
                    if (turn==2) break;
                    Vector3 released=point.localPosition;
                    Quaternion releasedRotation=point.localRotation;
                    Vector3 reset=Quaternion.Euler(0,0,-110f*(turn+1))*wheelGripRest;
                    Quaternion resetRotation=Quaternion.Euler(0,0,-110f*(turn+1))*wheelGripRotation;
                    for (float t=0;t<.40f;t+=Time.deltaTime)
                    {
                        if (contact?.Failed == true) yield break;
                        float f=Mathf.SmoothStep(0,1,t/.40f);
                        // Arc across the front of the wheel with open fingers.
                        point.localPosition=Vector3.Lerp(released,reset,f)+Vector3.back*(Mathf.Sin(f*Mathf.PI)*.075f);
                        point.localRotation=Quaternion.Slerp(releasedRotation,resetRotation,f);
                        var open=grip;
                        open.closure=Mathf.Lerp(.94f,.10f,Mathf.Sin(f*Mathf.PI));
                        carryRig?.SetPhysicalContact(PreferredInteractionHand.Left,point,open,1f);
                        yield return null;
                    }
                    point.localPosition=reset; point.localRotation=resetRotation;
                }
                // Phase 3: let go gradually; only now is the lock logically released.
                for (float t=0;t<.36f;t+=Time.deltaTime)
                {
                    if (contact?.Failed == true) yield break;
                    float f=Mathf.SmoothStep(0,1,t/.36f);
                    var open=grip; open.closure=Mathf.Lerp(.94f,0f,f);
                    carryRig?.SetPhysicalContact(PreferredInteractionHand.Left,point,open,1f-f);
                    yield return null;
                }
                wheelCompleted=true;
            }
            finally { RestoreWheelPose(wheelCompleted); }
        }

        private IEnumerator OperateRailBarrier()
        {
            if (Stage is MetroStage.BarrierDiagnosed or MetroStage.BarrierRaised)
            {
                actor.GetComponent<PlayerInteractor>()?.ShowStatusMessage(Stage == MetroStage.BarrierDiagnosed
                    ? "Önce manuel hidrolik kilidi aç." : "Bariyer zaten açık.");
                yield break;
            }
            Play(motor, .62f);
            if (Stage == MetroStage.BarrierUnlocked)
            {
                yield return Animate(barrier, .14f, 1f, 3.1f);
                Advance(MetroStage.BarrierUnlocked, "BarrierOpen");
                Play(impact, .66f);
            }
            else
            {
                yield return Animate(barrier, 0f, .14f, .9f);
                Reject();
                Advance(MetroStage.ServiceAccess, "BarrierLocked");
            }
        }

        private void BeginCharge(FestekItem item)
        {
            if (!charging && Stage == MetroStage.CableConnected) StartCoroutine(Charge(item));
        }

        private IEnumerator Charge(FestekItem item)
        {
            charging = true;
            Play(power, .55f);
            for (float time = 0f; time < 7f; time += Time.deltaTime)
            {
                if (chargingDock.Item != item)
                {
                    charging = false;
                    Refresh();
                    yield break;
                }
                energyScreen.text = $"FEŞTEK ŞARJ EDİLİYOR\n%{Mathf.FloorToInt(time / 7f * 100f):00}";
                yield return null;
            }
            charging = false;
            Advance(MetroStage.CableConnected);
            item.SetMetroChargeAppearance(true);
            SecurityTerminalAudio.Play(effects, SecurityTerminalAudio.Cue.Complete);
        }

        private void TransferPower(FestekItem item)
        {
            if (IsFestekCharged && Stage == MetroStage.PowerPanelRemoved) StartCoroutine(RestoreStationPower());
        }

        private IEnumerator RestoreStationPower()
        {
            Play(power, .80f);
            for (int i = 0; i < stationPowerLights.Length; i++) stationPowerLights[i].intensity = preExpansionBrightness[i] * .18f;
            yield return new WaitForSeconds(.48f);
            if (powerDock.Item != null) powerDock.Item.SetMetroChargeAppearance(false);
            for (float elapsed=0f; elapsed<1.18f; elapsed += Time.deltaTime)
            {
                for (int i=0;i<stationPowerLights.Length;i++)
                {
                    float t = Mathf.Clamp01((elapsed - (i % 5) * .07f) / .9f);
                    stationPowerLights[i].intensity = preExpansionBrightness[i] * Mathf.Lerp(.18f, 1.35f, t);
                }
                yield return null;
            }
            Advance(MetroStage.PowerPanelRemoved);
            controlNotice = "ENERJİ AKTARIMI TAMAMLANDI.\nMETRO GÜÇ SİSTEMİ AKTİF.";
            Play(motor, .85f);
            Refresh();
        }

        private IEnumerator PrepareBoarding()
        {
            Advance(MetroStage.RouteApproved, "Board");
            yield return journey.OpenDoors();
        }

        private IEnumerator Depart()
        {
            waitingForBoarding = true;
            while (speech != null) yield return null;
            // A restore or an early passenger can reach this point while the station doors are
            // still opening. Wait for a settled boarding state instead of closing on top of it.
            for (float waited = 0f; journey.DoorsMoving && waited < 8f; waited += Time.deltaTime)
                yield return null;
            if (!journey.BoardingReady)
            {
                waitingForBoarding = false;
                yield break;
            }
            yield return dialogue.Play("Close", actor, journey.CarriageSpeaker);
            if (!journey.ContainsPassenger(actor.position))
            {
                waitingForBoarding = false;
                yield break;
            }
            Advance(MetroStage.Boarding);
            yield return journey.Ride(actor, dialogue, previewFinale, () => Advance(MetroStage.InsideCarriage),
                () => Advance(MetroStage.Journey), () => Advance(MetroStage.Incident));
        }

        private void Advance(MetroStage from, string cue = null)
        {
            if (!progress.Advance(from)) return;
            if (cue != null) Cue(cue);
            Refresh();
        }

        private void Cue(string id)
        {
            dialogueQueue.Enqueue(id);
            if (speech == null) speech = StartCoroutine(PlayQueued());
        }

        private IEnumerator PlayQueued()
        {
            yield return null;
            while (dialogueQueue.Count > 0) yield return dialogue.Play(dialogueQueue.Dequeue(), actor);
            speech = null;
        }

        private static bool Mechanical(MetroAction action) => action is MetroAction.OpenControlRoom
            or MetroAction.OpenEnergyRoom or MetroAction.OpenDistributionRoom or MetroAction.OpenRouteRoom
            or MetroAction.OpenService or MetroAction.OpenFusePanel or MetroAction.PickUpCable
            or MetroAction.ConnectCable or MetroAction.TakeSpareFuse or MetroAction.WithdrawFuse
            or MetroAction.InsertFuse or MetroAction.RemoveAccessPanel or MetroAction.OperateBarrier
            or MetroAction.ReleaseBarrierLock or MetroAction.CollectModule or MetroAction.InstallModule;

        private void Reject() => SecurityTerminalAudio.Play(effects, SecurityTerminalAudio.Cue.Reject);
        private void Play(AudioClip clip, float volume) { if (clip != null) effects.PlayOneShot(clip, volume); }

        private static IEnumerator Animate(MetroMechanism mechanism, float from, float to, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                mechanism.Set(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration)));
                yield return null;
            }
            mechanism.Set(to);
        }

        private bool HasPart(MetroQuestItem item)
        {
            if (item == null || inventory == null) return false;
            foreach (var entry in inventory.PhysicalItems)
                if (ReferenceEquals(entry.Instance, item)) return true;
            return false;
        }

        private bool StorePart(MetroQuestItem item) =>
            item != null && inventory != null && inventory.TryCollectStored(item.Definition, item);

        private void RestorePart(MetroQuestItem item, bool collected, bool installed, Transform slot)
        {
            if (item == null || inventory == null) return;
            if (HasPart(item)) inventory.ReleasePhysicalItem(item);
            item.ResetWorld(!installed && !collected);
            if (installed) item.ShowForInstallation(slot);
            else if (collected) StorePart(item);
        }

        private IEnumerator InstallPart(MetroQuestItem item, Transform slot, float duration)
        {
            if (!inventory.IsEquipped(item)) item.TryEquip(actor.gameObject);
            // Keep the same physical instance and slide it into the measured socket.
            Vector3 position = item.transform.position;
            Quaternion rotation = item.transform.rotation;
            inventory.ReleasePhysicalItem(item);
            item.ShowForInstallation(slot);
            item.transform.SetPositionAndRotation(position, rotation);
            yield return SetItem(item.transform, slot, duration);
        }

        private static IEnumerator SetItem(Transform item, Transform slot, float duration, PhysicalContact contact = null)
        {
            Vector3 p = item.position;
            Quaternion q = item.rotation;
            contact?.FollowGrip(item);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float f = Mathf.SmoothStep(0f, 1f, t / duration);
                item.SetPositionAndRotation(Vector3.Lerp(p, slot.position, f), Quaternion.Slerp(q, slot.rotation, f));
                contact?.RefreshGrip();
                yield return null;
            }
            item.SetPositionAndRotation(slot.position, slot.rotation);
        }

        private void SetGuide(int active)
        {
            if (active == guide) return;
            guide = active;
            changingGuide = true;
        }

        private void ApplyGuide(float step)
        {
            changingGuide = false;
            for (int i=0; i<guideLamps.Length; i++)
            {
                var lamp = guideLamps[i];
                float target = i == guide ? 1f : 0f;
                if (step < 1f && lamp.Level == target) continue;
                lamp.SetLevel(Mathf.MoveTowards(lamp.Level,target,step));
                changingGuide |= lamp.Level != target;
            }
        }

        private bool OccupiesRoom(int index)
        {
            Transform sector = roomSectors != null && index < roomSectors.Length ? roomSectors[index].transform : null;
            if (sector == null || actor == null || !sector.gameObject.activeInHierarchy) return false;
            Vector3 local = sector.InverseTransformPoint(actor.position);
            return Mathf.Abs(local.x) < 5.4f && local.y > -1.6f && local.y < 8f && local.z > -13.8f && local.z < 1f;
        }

        private bool RoomNeeded(int index) => index switch
        {
            0 => Stage is MetroStage.ControlRoom or >= MetroStage.DistributionRestored and <= MetroStage.MetroPowered,
            1 => Stage is >= MetroStage.EnergyRoom and <= MetroStage.Charged,
            2 => Stage is >= MetroStage.DistributionRoom and <= MetroStage.FuseInstalled,
            3 => Stage is >= MetroStage.BarrierRaised and <= MetroStage.RouteApproved,
            _ => true
        };

        private void Refresh()
        {
            // From departure on, the moving train and dialogue own presentation.
            // No station reference may be dereferenced after the trailing car clears.
            if (Stage >= MetroStage.Journey)
            {
                if (Stage == MetroStage.Journey && changingGuide) ApplyGuide(1f);
                changingGuide = false;
                return;
            }
            for (int i = 0; i < doors.Length; i++)
            {
                bool open = DoorOpened(i);
                doors[i].Set(open ? 1f : 0f);
                // Never switch off the sector the actor is standing in. The old test only
                // asked whether the story still needed the room, so the floor could vanish
                // under the player and drop them out of the level.
                if (i < 4) roomSectors[i].SetActive(open || (ready && RoomNeeded(i)) || OccupiesRoom(i));
            }
            fusePanel.Set(Stage >= MetroStage.FusePanelOpen ? 1f : 0f);
            powerPanel.Set(Stage >= MetroStage.PowerPanelRemoved ? 1f : 0f);
            barrier.Set(Stage >= MetroStage.BarrierRaised ? 1f : Stage >= MetroStage.BarrierDiagnosed ? .14f : 0f);
            // A raised gate must not remain in the moving train envelope.
            barrier.part.gameObject.SetActive(Stage < MetroStage.InsideCarriage);
            handwheel.Set(Stage >= MetroStage.BarrierUnlocked ? 1f : 0f);
            for (int i = 0; i < stationPowerLights.Length; i++)
                stationPowerLights[i].intensity = preExpansionBrightness[i] * (Stage >= MetroStage.MetroPowered ? 1.35f : 1f);
            if (!cableHeld)
                cableConnector.SetPositionAndRotation(Stage >= MetroStage.CableConnected ? cableSocket.position : cableRest,
                    Stage >= MetroStage.CableConnected ? cableSocket.rotation : cableRotation);
            brokenFuse.gameObject.SetActive(Stage is >= MetroStage.FusePanelOpen and < MetroStage.FaultyFuseRemoved);
            chargingDock.Socket.SetInsertionEnabled(Stage == MetroStage.CableConnected);
            powerDock.Socket.SetInsertionEnabled(Stage == MetroStage.PowerPanelRemoved);
            for (int i = 0; i < 3; i++) distributionLights[i].SetActive(i < nextSwitch || Stage >= MetroStage.DistributionRestored);
            chargingVent.SetPowered(ready && Stage >= MetroStage.CableConnected);
            bool routeClear = Stage >= MetroStage.BarrierRaised;
            railSignal.color = routeClear ? new Color(.19f, .88f, .35f) : new Color(.84f, .16f, .10f);
            if (railSignalLens != null && railSignalSlot >= 0)
            {
                signalFinish ??= new MaterialPropertyBlock();
                railSignalLens.GetPropertyBlock(signalFinish, railSignalSlot);
                signalFinish.SetColor("_Color", railSignal.color);
                signalFinish.SetColor("_EmissionColor", railSignal.color * .76f);
                railSignalLens.SetPropertyBlock(signalFinish, railSignalSlot);
            }
            serviceEntry.SetActive(Stage >= MetroStage.ServiceAccess);
            boardingAccess.SetActive(Stage is MetroStage.Boarding or MetroStage.InsideCarriage);
            controlScreen.text = "HATTES SYSTEMS\nMETRO KONTROL SİSTEMİ\n\nSistem bağlantısı: Aktif\n" +
                (Stage >= MetroStage.MetroPowered ? "Enerji seviyesi: Yeterli" : "Enerji seviyesi: Yetersiz") + "\n" +
                (Stage >= MetroStage.BarrierRaised ? "Ray güvenliği: Açık" : "Ray güvenliği: Kontrol edilmedi") + "\n" +
                (Stage >= MetroStage.RouteApproved ? "Güzergâh: Ana Merkez" : "Güzergâh: Belirlenmedi") + "\n\n" + (controlNotice.StartsWith("HATA:", StringComparison.Ordinal)
                    ? "<color=#FF7368>" + controlNotice + "</color>" : controlNotice);
            if (!charging) energyScreen.text = Stage >= MetroStage.Charged ? "FEŞTEK ŞARJ EDİLDİ\n%100" :
                Stage >= MetroStage.CableConnected ? "ENERJİ TRANSFERİ\nFEŞTEK BEKLENİYOR" : "CİHAZ ÇEVRİMDIŞI";
            distributionScreen.text = switchError ? "HATA: BAŞLATMA SIRASI GEÇERSİZ\nYENİDEN DENEYİN." :
                Stage >= MetroStage.DistributionRestored ? "ELEKTRİK DAĞITIM HATTI AKTİF." :
                Stage >= MetroStage.FuseInstalled ? "SİSTEMLERİ DOĞRU SIRAYLA BAŞLATIN." : "METRO GÜÇ HATTI ARIZASI";
            barrierScreen.text = Stage >= MetroStage.BarrierRaised ? "BAKIM BARİYERİ AÇIK" :
                Stage >= MetroStage.BarrierUnlocked ? "MEKANİK KİLİT AÇIK" :
                Stage >= MetroStage.BarrierDiagnosed ? "MEKANİK KİLİT AKTİF" : "BAKIM BARİYERİ KAPALI";
            routeScreen.text = Stage >= MetroStage.RouteApproved ? "GÜZERGÂH ONAYLANDI.\nMETRO KALKIŞA HAZIR." :
                Stage >= MetroStage.MainCenterSelected ? (string.IsNullOrEmpty(routeNotice) ? "ANA MERKEZ • Bağlantıyı onayla." : routeNotice) :
                string.IsNullOrEmpty(routeNotice) ? "ANA MERKEZ\nBAĞLANTI ONAYI BEKLENİYOR." : routeNotice;
            routeStatuses[0].color = Stage >= MetroStage.MainCenterSelected ? Color.green : Color.white;
            routeStatuses[1].color = Stage >= MetroStage.FirstTerminalOnline ? Color.green : Color.white;
            routeStatuses[2].color = Stage >= MetroStage.RouteApproved ? Color.green : Color.white;

            if (!ready) { if (introFocus == null) SetGuide(-1); return; }
            SetGuide(Stage switch
            {
                MetroStage.ControlRoom => 0,
                >= MetroStage.EnergyRoom and <= MetroStage.Charged => 1,
                >= MetroStage.DistributionRoom and <= MetroStage.FuseInstalled => 2,
                >= MetroStage.DistributionRestored and <= MetroStage.MetroPowered => 0,
                >= MetroStage.ServiceAccess and <= MetroStage.BarrierUnlocked => 4,
                MetroStage.BarrierRaised when !returnedFromService => -1,
                >= MetroStage.BarrierRaised and <= MetroStage.ModuleInstalled => 3,
                MetroStage.Boarding => 5,
                _ => -1
            });
            objectives?.SetFinaleObjective(Stage switch
            {
                MetroStage.ControlRoom when DoorOpened(0) => "İşletim bilgisayarını incele.",
                MetroStage.ControlRoom => "Birinci kontrol odasına gir.",
                MetroStage.EnergyRoom when hintedEnergy && cableHeld => "Kabloyu duvardaki cihaza bağla.",
                MetroStage.EnergyRoom when hintedEnergy => "Jeneratörün kablosunu al.",
                MetroStage.EnergyRoom => "Enerji odasına ulaş.",
                MetroStage.CableConnected => "Feştek’i şarj et.",
                MetroStage.Charged => "Şarj edilen Feştek’i çıkar.",
                MetroStage.DistributionRoom when HasPart(fuseItem) => "Metro güç hattının sigorta kapağını aç.",
                MetroStage.DistributionRoom => "Yedek sigortayı bul ve güç hattını incele.",
                MetroStage.FusePanelOpen => "Tezgâhtaki yedek sigortayı çantana al.",
                MetroStage.SpareFuseCollected => "Arızalı sigortayı çıkar.",
                MetroStage.FaultyFuseRemoved => "Çantandaki yedek sigortayı yuvaya tak.",
                MetroStage.FuseInstalled => nextSwitch == 0 ? "1/3: Aydınlatma panosunu başlat." : nextSwitch == 1 ? "2/3: Güvenlik sistemini başlat." : "3/3: Metro güç hattını başlat.",
                MetroStage.DistributionRestored => "İlk odaya dön ve güç panosunu çıkar.",
                MetroStage.PowerPanelRemoved => "Şarj edilmiş Feştek’i yuvaya tak.",
                MetroStage.MetroPowered => "Feştek’i al ve metroyu aktifleştir.",
                MetroStage.ServiceAccess => "Bakım konsolundan bariyeri kaldırmayı dene.",
                MetroStage.BarrierDiagnosed => "Hidrolik kilidin çarkını çevir.",
                MetroStage.BarrierUnlocked => "Bakım konsoluna dön ve bariyeri kaldır.",
                MetroStage.BarrierRaised => returnedFromService ? "Güzergâh kontrol merkezine gir." : "Metro istasyonuna geri dön.",
                MetroStage.RouteRoom => "Bilgisayardan Ana Merkez güzergâhını seç.",
                >= MetroStage.MainCenterSelected and <= MetroStage.ModuleInstalled => "Güzergâh bilgisayarında Ana Merkez bağlantısını onayla.",
                MetroStage.RouteApproved or MetroStage.Boarding => "Metroya bin.",
                _ => ""
            });
        }
    }
}
