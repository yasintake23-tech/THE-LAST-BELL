using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TheLastBell.Player;
using TheLastBell.Gameplay;
using TheLastBell.UI;

namespace TheLastBell.Interaction
{
    public enum FestekSocketState
    {
        Empty,
        Inserting,
        SeatedReadyToActivate,
        Activating,
        Activated,
        Withdrawing
    }

    [DisallowMultipleComponent]
    public sealed class FestekSocketInteractable : MonoBehaviour, IInteractable
    {
        private const float RequiredTurn = 90f;
        [SerializeField] private FestekSocketState socketState;
        [SerializeField] private Transform insertionTransform;
        [SerializeField] private Renderer statusLensRenderer;
        [SerializeField] private FacilityPowerManager powerManager;
        [SerializeField] private AudioSource socketAudioSource;
        [SerializeField] private AudioClip socketInsertClip;
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private InventoryItemDefinition inventoryItem;

        private FestekItem seatedFestek;
        private GameObject carrier;
        private MaterialPropertyBlock lensProperties;
        private static readonly int LensColor = Shader.PropertyToID("_Color");
        private static readonly int LensEmission = Shader.PropertyToID("_EmissionColor");
        private InteractionFocus focus;
        private ProtagonistAnimationController animation;
        private GameObject rotationPanel;
        [SerializeField] private FestekDockEndpoint dock;
        private float turn;
        private int notch;
        private float gripRoll, regraspFrom, regraspTo, regraspTime, queuedTurn;
        private const float RegraspDuration = 0.24f;
        [SerializeField] private InteractionTarget approachProfile;
        private bool approachReached;
        [SerializeField] private Transform socketMouth;
        private FestekItem insertionInProgress;
        private bool removing;
        [SerializeField] private bool elevatorSocket;
        public bool AllowElevatorUse { get; set; }
        public event System.Action ElevatorLocked;
        public bool IsElevatorSocket => elevatorSocket;
        public bool IsFacilitySocket => !elevatorSocket && dock == null;
        public FestekSocketState SocketState => socketState;
        public bool IsActivated => socketState == FestekSocketState.Activated;
        public FestekItem SeatedFestek => seatedFestek;
        public float RotationProgress => Mathf.Clamp01(turn / RequiredTurn);
        public float RotationDegrees => turn;
        public Transform InsertionAnchor => insertionTransform;
        public Transform SocketMouth => socketMouth;

        public void Configure(Transform insertPoint, Renderer lens, FacilityPowerManager power,
            AudioSource source, AudioClip insert, AudioClip click)
        {
            insertionTransform = insertPoint;
            statusLensRenderer = lens;
            powerManager = power;
            socketAudioSource = source;
            socketInsertClip = insert;
            buttonClickClip = click;
            approachProfile = GetComponent<InteractionTarget>() ?? gameObject.AddComponent<InteractionTarget>();
            approachProfile.Configure(socketMouth != null ? socketMouth : insertionTransform, PreferredInteractionHand.Left, "Feştek", 1.24f, 0.60f, 0.96f);
            approachProfile.ConfigurePhysicalContact(2.16f, 0.46f, HandGripProfile.ForDevice(DeviceGripAction.ElectricalSeat));
        }

        public void ConfigureDock(FestekDockEndpoint endpoint) => dock = endpoint;

        [SerializeField] private bool checkMeasuredSeat;
        public void RequireMeasuredSeat() => checkMeasuredSeat = true;

        public void ConfigureMouth(Transform mouth)
        {
            socketMouth = mouth;
            if (approachProfile != null && socketMouth != null)
                approachProfile.Configure(socketMouth, PreferredInteractionHand.Left, "Feştek", 1.24f, .60f, .96f);
        }

        public void ConfigureInventoryItem(InventoryItemDefinition definition) => inventoryItem = definition;
        public void ConfigureElevatorSocket() => elevatorSocket = true;
        public InteractionFocus ActiveFocus => focus;
        private bool insertionEnabled = true;
        public void SetInsertionEnabled(bool enabled) => insertionEnabled = enabled;

        private bool CanRemove => !elevatorSocket && IsActivated && seatedFestek != null && !removing && focus == null &&
            (dock != null || (powerManager != null && powerManager.IsPowerRestored));

        public string GetInteractionPrompt() => dock != null && socketState == FestekSocketState.Empty
            ? dock.InsertPrompt : socketState == FestekSocketState.SeatedReadyToActivate
            ? "[E] - Feştek’i çevir" : socketState == FestekSocketState.Empty ? (elevatorSocket ? "[E] - Feştek’i kullan" : GetEmptyPrompt()) : CanRemove ? "[E] - Feştek’i çıkar" : "";

        private static string GetEmptyPrompt()
        {
            var manager = ChapterObjectiveManager.Instance;
            return manager != null && (manager.CurrentState == ChapterObjectiveState.LocateFestekSocket ||
                manager.CurrentState == ChapterObjectiveState.InsertFestek) ? "[E] - Feştek yuvasını kullan" : "[E] - Yuvayı incele";
        }

        private void Update()
        {
            if (socketState == FestekSocketState.Activating)
                StepRotaryGrasp(Time.deltaTime);
            if (statusLensRenderer == null) return;
            var player = ChapterObjectiveManager.Instance;
            bool guiding = socketState == FestekSocketState.Empty && (dock != null || (elevatorSocket ? AllowElevatorUse :
                player != null && (player.CurrentState == ChapterObjectiveState.InsertFestek ||
                 player.CurrentState == ChapterObjectiveState.LocateFestekSocket)));
            if (lensProperties == null) lensProperties = new MaterialPropertyBlock();
            statusLensRenderer.GetPropertyBlock(lensProperties);
            float glow = guiding ? 0.17f + 0.12f * Mathf.Sin(Time.time * 2.8f) : 0f;
            if (IsActivated)
            {
                float strength = CanRemove ? 0.83f + 0.17f * Mathf.Sin(Time.time * 2.4f) : 1f;
                lensProperties.SetColor(LensEmission, new Color(0.26f, 0.68f, 0.28f) * strength);
            }
            else lensProperties.SetColor(LensEmission, new Color(0.80f, 0.56f, 0.26f) * glow);
            statusLensRenderer.SetPropertyBlock(lensProperties);
        }

        public bool CanInteract() => (!elevatorSocket || AllowElevatorUse) &&
            ((insertionEnabled && socketState == FestekSocketState.Empty) || socketState == FestekSocketState.SeatedReadyToActivate || CanRemove);

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract() || interactor == null || insertionTransform == null) return;
            GameObject player = interactor.gameObject;
            var controller = player.GetComponentInChildren<ProtagonistAnimationController>(true);
            controller?.InitializeIfNeeded();
            if (controller == null || controller.LeftHandFestekSocket == null) return;
            if (CanRemove)
            {
                var inventory = player.GetComponent<PlayerInventory>();
                if (controller.IsHoldingFestek || inventory == null || (inventory.EquippedItem != null && !inventory.IsEquipped(seatedFestek)))
                {
                    interactor.ShowStatusMessage("Feştek’i çıkarmak için sol elin boş olmalı.");
                    return;
                }
                if ((inventoryItem != null || dock != null) && BeginFocus(player, controller)) StartCoroutine(RemovePoweredDevice(player, inventory, cabinet: dock != null && dock.OpensOnInsertion));
                return;
            }

            if (socketState == FestekSocketState.SeatedReadyToActivate)
            {
                if (seatedFestek == null || !BeginFocus(player, controller)) return;
                StartCoroutine(ApproachForRotation(player));
                return;
            }

            var item = controller.LeftHandFestekSocket.GetComponentInChildren<FestekItem>();
            if (item == null || item.CurrentState != FestekItemState.HeldInLeftHand)
            {
                if (BeginFocus(player, controller)) StartCoroutine(InspectSocket(interactor));
                return;
            }

            if (dock != null && dock.OpensOnInsertion && !dock.Accepts(item))
            {
                interactor.ShowStatusMessage("Bu kilit HATTES yazılımını gerektiriyor.");
                return;
            }
            if (!BeginFocus(player, controller)) return;
            carrier = player;
            StartCoroutine(Insert(item, player));
        }

        private bool BeginFocus(GameObject player, ProtagonistAnimationController controller)
        {
            focus = InteractionFocus.Begin(player, insertionTransform, this, reserveHeading: true);
            if (focus == null) return false;
            animation = controller;
            animation.IsPosingFestek = true;
            return true;
        }

        private IEnumerator ApproachSocket(GameObject player)
        {
            approachReached = false;
            if (approachProfile == null) approachProfile = GetComponent<InteractionTarget>();
            if (approachProfile == null)
            {
                InteractionDiagnostics.Reject(transform, "Yuvasının yaklaşma hedefi eksik.");
                player.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Yuvanın yaklaşma hedefi eksik.");
                yield break;
            }
            Transform reach = socketMouth != null ? socketMouth : insertionTransform;
            var approach = new InteractionApproach(player, approachProfile, reach, focus);
            while (!approach.Arrived && !approach.Blocked)
            {
                approach.Step(Time.deltaTime);
                yield return null;
            }
            approachReached = approach.Arrived && InteractionApproach.HasClearReach(player, approachProfile, reach, report: true);
            if (approachReached)
            {
                focus.AlignOnce(insertionTransform.position);
                for (float t = 0f; t < 1.42f && focus.IsOwnedBy(this) && focus.HeadingError > 8f; t += Time.deltaTime)
                    yield return null;
                approachReached = focus.IsOwnedBy(this);
                if (approachReached) focus.FrameMovingContact();
            }
            if (!approachReached)
                player.GetComponent<PlayerInteractor>()?.ShowStatusMessage(PhysicalContact.ObstructionMessage);
        }

        private IEnumerator InspectSocket(PlayerInteractor interactor)
        {
            yield return ApproachSocket(interactor.gameObject);
            if (approachReached)
                interactor.ShowStatusMessage("Bu yuvayı kullanmak için Feştek’i envanterden eline al.");
            ReleaseFocus();
        }

        private IEnumerator ApproachForRotation(GameObject player)
        {
            yield return ApproachSocket(player);
            if (approachReached) OpenRotationPanel();
            else ReleaseFocus();
        }

        private IEnumerator RemovePoweredDevice(GameObject player, PlayerInventory inventory, bool alreadyAtSocket = false, bool cabinet = false)
        {
            removing = true;
            if (!alreadyAtSocket)
            {
                yield return ApproachSocket(player);
                if (!approachReached)
                {
                    removing = false;
                    ReleaseFocus();
                    yield break;
                }
            }
            Transform device = seatedFestek.transform;
            Vector3 seatedPosition = device.localPosition;
            for (float t = 0f; t < 0.48f; t += Time.deltaTime)
            {
                PoseHand(device.position, device.rotation, Mathf.SmoothStep(0f, 1f, t / 0.48f));
                yield return null;
            }
            PoseHand(device.position, device.rotation);
            yield return null;
            Play(socketInsertClip, 0.48f);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                device.localPosition = seatedPosition - insertionTransform.InverseTransformVector(insertionTransform.forward * 0.15f) * Mathf.SmoothStep(0f, 1f, t / 0.45f);
                PoseHand(device.position, device.rotation);
                yield return null;
            }
            device.localPosition = seatedPosition - insertionTransform.InverseTransformVector(insertionTransform.forward * 0.15f);
            PoseHand(device.position, device.rotation);
            yield return null;
            float originalRoll = gripRoll;
            for (float t = 0f; originalRoll != 0f && t < 0.22f; t += Time.deltaTime)
            {
                gripRoll = Mathf.Lerp(originalRoll, 0f, Mathf.SmoothStep(0f, 1f, t / 0.22f));
                PoseHand(device.position, device.rotation);
                yield return null;
            }
            gripRoll = 0f;
            PoseHand(device.position, device.rotation);
            yield return null;
            FestekItem removed = seatedFestek;
            Vector3 releasePosition = device.position;
            Quaternion releaseRotation = device.rotation;
            if (TransferPoweredDevice(player, inventory))
            {
                for (float t = 0f; t < 0.26f; t += Time.deltaTime)
                {
                    PoseHand(releasePosition, releaseRotation, 1f - Mathf.Clamp01(t / 0.26f), removed);
                    yield return null;
                }
            }
            if (seatedFestek != null)
            {
                Vector3 from = device.localPosition;
                for (float t = 0f; t < 0.24f; t += Time.deltaTime)
                {
                    float blend = Mathf.SmoothStep(0f, 1f, t / 0.24f);
                    device.localPosition = Vector3.Lerp(from, seatedPosition, blend);
                    PoseHand(device.position, device.rotation, 1f - blend);
                    yield return null;
                }
                SetTurn(dock != null ? 0f : RequiredTurn);
                player.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Feştek sol ele geri alınamadı.");
            }
            removing = false;
            if (cabinet && seatedFestek == null)
            {
                Vector3 outward = Vector3.ProjectOnPlane(-insertionTransform.forward, Vector3.up).normalized;
                var movement = player.GetComponent<FirstPersonController>();
                float distance = Vector3.Dot(player.transform.position - insertionTransform.position, outward);
                float retreat = Mathf.Clamp(1.12f - distance, .35f, .95f);
                float covered = 0f;
                for (float t = 0f; movement != null && t < .56f; t += Time.deltaTime)
                {
                    float step = retreat * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t + Time.deltaTime) / .56f));
                    movement.MoveForInteraction(outward * (step - covered), Time.deltaTime);
                    covered = step;
                    yield return null;
                }
                dock.Connected(removed);
            }
            ReleaseFocus();
        }

        private bool TransferPoweredDevice(GameObject player, PlayerInventory inventory)
        {
            if (seatedFestek == null || inventory == null || (inventoryItem == null && !inventory.IsEquipped(seatedFestek)) || (inventory.EquippedItem != null && !inventory.IsEquipped(seatedFestek)))
                return false;
            if (!seatedFestek.AttachToLeftHand(player)) return false;
            if (!inventory.IsEquipped(seatedFestek) && !inventory.TryCollectEquipped(inventoryItem, seatedFestek))
            {
                seatedFestek.SeatIntoSocket(insertionTransform, player, notify: false);
                SetTurn(dock != null ? 0f : RequiredTurn);
                return false;
            }
            seatedFestek = null;
            if (dock != null)
            {
                turn = 0f;
                socketState = FestekSocketState.Empty;
                dock.Disconnected();
            }
            else ChapterObjectiveManager.Instance?.NotifyFestekReturnedFromPanel();
            return true;
        }

        public bool RemoveForVerification(GameObject player)
        {
            return !Application.isPlaying && CanRemove && player != null &&
                TransferPoweredDevice(player, player.GetComponent<PlayerInventory>());
        }

        private IEnumerator Insert(FestekItem item, GameObject player)
        {
            socketState = FestekSocketState.Inserting;
            if (dock == null && !elevatorSocket) ChapterObjectiveManager.Instance?.NotifyFestekInserting();
            yield return ApproachSocket(player);
            if (!approachReached)
            {
                socketState = FestekSocketState.Empty;
                ReleaseFocus();
                yield break;
            }
            Transform part = item.transform;
            Quaternion aligned = insertionTransform.rotation * item.SocketLocalRotation;
            Quaternion inverse = Quaternion.Inverse(part.rotation);
            Vector3 offset = item.InsertionAlignPoint != null ? inverse * (item.InsertionAlignPoint.position - part.position) : Vector3.zero;
            Vector3 tip = item.TipReference != null ? inverse * (item.TipReference.position - part.position) : offset;
            Vector3 end = insertionTransform.position - aligned * offset;
            Vector3 mouthPlane = socketMouth != null ? socketMouth.position : insertionTransform.position;
            Vector3 mouth = mouthPlane - aligned * tip - insertionTransform.forward * 0.018f;
            Vector3 stage = mouth - insertionTransform.forward * 0.11f;
            Vector3 from = part.position;
            Quaternion fromRotation = part.rotation;
            insertionInProgress = item;
            part.SetParent(insertionTransform, true);

            const float raise = 0.69f;
            const float preseat = 0.28f;
            const float insert = 0.50f;
            for (float elapsed = 0f; elapsed < raise + preseat + insert; elapsed += Time.deltaTime)
            {
                float approach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / raise));
                float entry = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - raise) / preseat));
                float travel = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - raise - preseat) / insert));
                Vector3 position = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(from, stage, approach), mouth, entry), end, travel);
                Quaternion rotation = Quaternion.Slerp(fromRotation, aligned, approach);
                part.SetPositionAndRotation(position, rotation);
                PoseHand(position, rotation);
                yield return null;
            }
            part.SetPositionAndRotation(end, aligned);
            PoseHand(end, aligned);
            insertionInProgress = null;
            Seat(item, player);
            if (checkMeasuredSeat && !HasMeasuredSeat(item))
            {
                item.AttachToLeftHand(player);
                seatedFestek = null;
                socketState = FestekSocketState.Empty;
                InteractionDiagnostics.Reject(transform, "Uç veya dönüş ekseni ölçülen yuvaya oturmadı.");
                player.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Feştek yuvasına oturmadı.");
                ReleaseFocus();
                yield break;
            }
            Play(socketInsertClip, 0.85f);
            if (dock != null && dock.OpensOnInsertion)
            {
                socketState = FestekSocketState.Activated;
                dock.ConfirmContact();
                yield return new WaitForSeconds(.18f);
                yield return RemovePoweredDevice(player, player.GetComponent<PlayerInventory>(), alreadyAtSocket: true, cabinet: true);
                yield break;
            }
            OpenRotationPanel();
        }

        private bool HasMeasuredSeat(FestekItem item)
        {
            if (item.InsertionAlignPoint == null || item.TipReference == null || socketMouth == null) return false;
            Vector3 tipFromMouth = item.TipReference.position - socketMouth.position;
            return Vector3.Distance(item.InsertionAlignPoint.position, insertionTransform.position) <= .005f &&
                Vector3.Dot(tipFromMouth, socketMouth.forward) > .005f &&
                Vector3.ProjectOnPlane(tipFromMouth, socketMouth.forward).sqrMagnitude <= .000036f;
        }

        private void Seat(FestekItem item, GameObject player)
        {
            carrier = player;
            seatedFestek = item;
            item.SeatIntoSocket(insertionTransform, player, notify: !elevatorSocket && dock == null);
            socketState = FestekSocketState.SeatedReadyToActivate;
        }

        private void PoseHand(Vector3 itemPosition, Quaternion itemRotation, float weight = 1f, FestekItem releasing = null)
        {
            if (animation == null) return;
            var item = releasing != null ? releasing : insertionInProgress != null ? insertionInProgress : seatedFestek;
            if (item == null) return;
            Transform part = item.transform;
            Vector3 localGripPoint = item.GripPoint != null ? part.InverseTransformPoint(item.GripPoint.position) : Vector3.zero;
            Vector3 center = itemPosition + itemRotation * Vector3.Scale(localGripPoint, part.lossyScale);
            DeviceGripAction action = removing || socketState == FestekSocketState.Withdrawing || IsActivated
                ? DeviceGripAction.Withdraw : socketState == FestekSocketState.Activating ? DeviceGripAction.Turn :
                    elevatorSocket ? DeviceGripAction.ElevatorSeat : DeviceGripAction.ElectricalSeat;
            float opening = regraspTime > 0f ? Mathf.Sin(Mathf.PI * (1f - regraspTime / RegraspDuration)) : 0f;
            Quaternion hold = Quaternion.AngleAxis(gripRoll, itemRotation * Vector3.forward) * itemRotation;
            // The socket carries the load while the fingers briefly clear the barrel.
            // A closed grasp always follows the same barrel and pivot.
            center -= hold * Vector3.up * (0.027f * opening);
            HandGripProfile gripProfile = HandGripProfile.ForDevice(action).Close(1f - 0.89f * opening);
            animation.PoseLeftHandForDevice(center, hold, weight, gripProfile);
        }

        private void LateUpdate()
        {
            if (socketState == FestekSocketState.Activating && seatedFestek != null && focus != null && focus.IsOwnedBy(this))
                PoseHand(seatedFestek.transform.position, seatedFestek.transform.rotation);
        }

        private void OpenRotationPanel()
        {
            var canvas = GameObject.Find("Gameplay_HUD_Canvas");
            if (canvas == null)
            {
                ReleaseFocus();
                return;
            }

            socketState = FestekSocketState.Activating;
            gripRoll = regraspTime = queuedTurn = 0f;
            rotationPanel = FestekRotationControl.Create(canvas.transform, this);
            PoseHand(seatedFestek.transform.position, seatedFestek.transform.rotation);
        }

        public void ApplyRotationDelta(float degrees)
        {
            if ((Application.isPlaying && socketState != FestekSocketState.Activating) ||
                (!Application.isPlaying && socketState != FestekSocketState.SeatedReadyToActivate) ||
                seatedFestek == null || float.IsNaN(degrees) || float.IsInfinity(degrees)) return;

            if (Application.isPlaying && regraspTime > 0f)
            {
                queuedTurn = Mathf.Clamp(queuedTurn + degrees, -100f, 100f);
                return;
            }

            float target = Mathf.Clamp(turn + degrees, -28f, RequiredTurn);
            if (degrees > 0f && RequiredTurn - target < 0.03f) target = RequiredTurn;
            bool forwardRegrasp = gripRoll < 1f && turn < 66f && target >= 66f;
            bool reverseRegrasp = gripRoll > 1f && turn > 24f && target <= 24f;
            if (Application.isPlaying && (forwardRegrasp || reverseRegrasp))
            {
                float stopAt = forwardRegrasp ? 66f : 24f;
                SetTurn(stopAt);
                queuedTurn = target - stopAt;
                regraspFrom = gripRoll;
                regraspTo = forwardRegrasp ? 24f : 0f;
                regraspTime = RegraspDuration;
                return;
            }

            SetTurn(target);
            int detent = Mathf.FloorToInt(Mathf.Abs(turn) / 22.5f);
            if (detent != notch && detent < 4) Play(buttonClickClip, 0.31f);
            notch = detent;
            if (turn < RequiredTurn) return;

            if (dock != null && !dock.Accepts(seatedFestek))
            {
                if (rotationPanel != null) Destroy(rotationPanel);
                rotationPanel = null;
                socketState = FestekSocketState.Withdrawing;
                dock.Reject(carrier.GetComponent<PlayerInteractor>());
                if (Application.isPlaying) StartCoroutine(EjectRejectedDevice());
                else FinishRejectedDevice();
                return;
            }
            socketState = FestekSocketState.Activated;
            Play(buttonClickClip, 0.74f);
            if (Application.isPlaying)
                SecurityTerminalAudio.Play(socketAudioSource, SecurityTerminalAudio.Cue.Confirm, .18f);
            if (statusLensRenderer != null)
            {
                var properties = new MaterialPropertyBlock();
                statusLensRenderer.GetPropertyBlock(properties);
                properties.SetColor(LensColor, new Color(0.32f, 0.78f, 0.36f));
                properties.SetColor(LensEmission, new Color(0.26f, 0.68f, 0.28f));
                statusLensRenderer.SetPropertyBlock(properties);
            }
            if (dock != null)
            {
                dock.Connected(seatedFestek);
                if (rotationPanel != null) Destroy(rotationPanel);
                rotationPanel = null;
                if (Application.isPlaying)
                {
                    if (dock.RetainsDevice) StartCoroutine(ReleaseAfterLock());
                    else StartCoroutine(ReturnAfterActivation());
                }
                else ReleaseFocus();
                return;
            }
            if (elevatorSocket)
            {
                if (rotationPanel != null) Destroy(rotationPanel);
                rotationPanel = null;
                ElevatorLocked?.Invoke();
                return;
            }
            ChapterObjectiveManager.Instance?.NotifyFestekActivated();
            if (Application.isPlaying)
            {
                powerManager?.BeginPowerRestorationSequence();
                if (rotationPanel != null) Destroy(rotationPanel);
                rotationPanel = null;
                StartCoroutine(ReturnAfterActivation());
            }
            else powerManager?.ExecuteImmediateForTest();
        }

        private IEnumerator EjectRejectedDevice()
        {
            if (seatedFestek != null)
            {
                var device = seatedFestek.transform;
                Vector3 start = device.localPosition;
                for (float t = 0f; t < 0.24f; t += Time.deltaTime)
                {
                    device.localPosition = start - Vector3.forward * (0.15f * Mathf.SmoothStep(0f, 1f, t / 0.24f));
                    PoseHand(device.position, device.rotation, 1f - Mathf.Clamp01(t / 0.24f));
                    yield return null;
                }
            }
            FinishRejectedDevice();
        }

        private void FinishRejectedDevice()
        {
            var item = seatedFestek;
            if (item != null && carrier != null)
            {
                var inventory = carrier.GetComponent<PlayerInventory>();
                inventory?.ReleasePhysicalItem(item);
                item.DropFromRejectedSocket(carrier, -insertionTransform.forward);
            }
            seatedFestek = null;
            turn = 0f;
            notch = 0;
            socketState = FestekSocketState.Empty;
            ReleaseFocus();
        }

        private void SetTurn(float angle)
        {
            turn = angle;
            if (seatedFestek == null) return;
            var device = seatedFestek.transform;
            Vector3 anchor = seatedFestek.InsertionAlignPoint != null
                ? device.InverseTransformPoint(seatedFestek.InsertionAlignPoint.position) : Vector3.zero;
            device.localRotation = Quaternion.AngleAxis(-turn, Vector3.forward) * seatedFestek.SocketLocalRotation;
            device.localPosition = -(device.localRotation * Vector3.Scale(anchor, device.localScale));
            PoseHand(device.position, device.rotation);
        }

        private void StepRotaryGrasp(float dt)
        {
            if (dt <= 0f) return;
            if (regraspTime > 0f)
            {
                regraspTime = Mathf.Max(0f, regraspTime - dt);
                float blend = Mathf.SmoothStep(0f, 1f, 1f - regraspTime / RegraspDuration);
                gripRoll = Mathf.Lerp(regraspFrom, regraspTo, blend);
                return;
            }
            if (Mathf.Abs(queuedTurn) < 0.001f) return;
            float step = Mathf.Clamp(queuedTurn, -150f * dt, 150f * dt);
            queuedTurn -= step;
            ApplyRotationDelta(step);
        }

        public void CancelAndWithdraw()
        {
            if (socketState != FestekSocketState.Activating && socketState != FestekSocketState.SeatedReadyToActivate) return;
            if (seatedFestek == null || carrier == null)
            {
                ReleaseFocus();
                return;
            }
            if (rotationPanel != null) Destroy(rotationPanel);
            rotationPanel = null;
            socketState = FestekSocketState.Withdrawing;
            if (Application.isPlaying) StartCoroutine(Withdraw());
            else CompleteWithdrawal();
        }

        private IEnumerator Withdraw()
        {
            float initialTurn = turn;
            float initialRoll = gripRoll;
            regraspTime = queuedTurn = 0f;
            for (float t = 0f; t < 0.24f; t += Time.deltaTime)
            {
                float settle = Mathf.SmoothStep(0f, 1f, t / 0.24f);
                gripRoll = Mathf.Lerp(initialRoll, 0f, settle);
                SetTurn(Mathf.Lerp(initialTurn, 0f, settle));
                yield return null;
            }
            gripRoll = 0f;
            SetTurn(0f);
            if (seatedFestek != null)
            {
                var device = seatedFestek.transform;
                Vector3 seated = device.localPosition;
                for (float t = 0f; t < 0.34f; t += Time.deltaTime)
                {
                    device.localPosition = seated - Vector3.forward * (0.14f * Mathf.SmoothStep(0f, 1f, t / 0.34f));
                    PoseHand(device.position, device.rotation);
                    yield return null;
                }

                device.localPosition = seated - Vector3.forward * 0.14f;
                if (animation != null)
                {
                    Vector3 from = device.position;
                    Quaternion fromRotation = device.rotation;
                    Vector3 gripOffset = seatedFestek.GripPoint != null
                        ? Quaternion.Inverse(fromRotation) * (seatedFestek.GripPoint.position - from) : Vector3.zero;
                    animation.GetFestekCarryPose(out Vector3 carry, out Quaternion carryRotation);
                    Vector3 end = carry - carryRotation * gripOffset;
                    const float recover = 0.34f;
                    for (float elapsed = 0f; elapsed < recover; elapsed += Time.deltaTime)
                    {
                        float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / recover));
                        Vector3 position = Vector3.Lerp(from, end, blend);
                        Quaternion rotation = Quaternion.Slerp(fromRotation, carryRotation, blend);
                        device.SetPositionAndRotation(position, rotation);
                        PoseHand(position, rotation);
                        yield return null;
                    }
                    device.SetPositionAndRotation(end, carryRotation);
                    PoseHand(end, carryRotation);
                    yield return null;
                }
            }
            CompleteWithdrawal();
        }

        private void CompleteWithdrawal()
        {
            if (seatedFestek != null && seatedFestek.AttachToLeftHand(carrier))
            {
                seatedFestek = null;
                turn = 0f;
                notch = 0;
                socketState = FestekSocketState.Empty;
                ChapterObjectiveManager.Instance?.NotifyFestekWithdrawn();
            }
            else
            {
                SetTurn(0f);
                socketState = FestekSocketState.SeatedReadyToActivate;
            }
            ReleaseFocus();
        }

        public IEnumerator RecoverElevatorItem()
        {
            if (!elevatorSocket || !IsActivated || seatedFestek == null || carrier == null) yield break;
            if (Application.isPlaying)
            {
                yield return ApproachSocket(carrier);
                var device = seatedFestek.transform;
                Vector3 seated = device.localPosition;
                Play(socketInsertClip, 0.51f);
                for (float t = 0f; t < 0.46f; t += Time.deltaTime)
                {
                    device.localPosition = seated - Vector3.forward * (0.14f * Mathf.SmoothStep(0f, 1f, t / 0.46f));
                    PoseHand(device.position, device.rotation);
                    yield return null;
                }
            }
            if (seatedFestek.AttachToLeftHand(carrier)) seatedFestek = null;
            if (animation != null) animation.ClearPhysicalContact(PreferredInteractionHand.Left);
        }

        private IEnumerator ReturnAfterActivation()
        {
            yield return new WaitForSeconds(.16f);
            if (carrier != null && seatedFestek != null)
                yield return RemovePoweredDevice(carrier, carrier.GetComponent<PlayerInventory>(), alreadyAtSocket: true);
            else ReleaseFocus();
        }

        private IEnumerator ReleaseAfterLock()
        {
            for (float elapsed = 0f; elapsed < 0.32f; elapsed += Time.deltaTime)
            {
                if (seatedFestek != null) PoseHand(seatedFestek.transform.position, seatedFestek.transform.rotation, 1f - elapsed / 0.32f);
                yield return null;
            }
            ReleaseFocus();
        }

        public void ReleaseFocus()
        {
            if (rotationPanel != null) Destroy(rotationPanel);
            rotationPanel = null;
            if (socketState == FestekSocketState.Activating) socketState = FestekSocketState.SeatedReadyToActivate;
            if (animation != null)
            {
                animation.ClearPhysicalContact(PreferredInteractionHand.Left);
                animation.ClearLeftHandInteractTarget();
                animation.IsPosingFestek = false;
            }
            animation = null;
            gripRoll = regraspTime = queuedTurn = 0f;
            focus?.End();
            focus = null;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (removing && seatedFestek != null) SetTurn(dock != null ? 0f : RequiredTurn);
            removing = false;
            if (socketState == FestekSocketState.Inserting)
            {
                if (insertionInProgress != null && carrier != null) insertionInProgress.AttachToLeftHand(carrier);
                insertionInProgress = null;
                socketState = FestekSocketState.Empty;
            }
            if (socketState == FestekSocketState.Withdrawing) CompleteWithdrawal();
            else ReleaseFocus();
        }

        private void Play(AudioClip clip, float gain)
        {
            if (Application.isPlaying && socketAudioSource != null && clip != null)
                socketAudioSource.PlayOneShot(clip, gain);
        }

        internal void ResetForDeveloper()
        {
            if (!DeveloperTestSession.Active) return;
            if (seatedFestek != null || insertionInProgress != null) return;
            StopAllCoroutines();
            removing = false;
            socketState = FestekSocketState.Empty;
            turn = 0f;
            dock?.Disconnected();
            ReleaseFocus();
        }

        internal void FreeForDeveloper(FestekItem item)
        {
            if (!DeveloperTestSession.Active || item == null || (seatedFestek != item && insertionInProgress != item)) return;
            StopAllCoroutines();
            seatedFestek = null;
            insertionInProgress = null;
            removing = false;
            socketState = FestekSocketState.Empty;
            turn = 0f;
            dock?.Disconnected();
            ReleaseFocus();
        }

        public void SeatForVerification(FestekItem item, GameObject player)
        {
            if (Application.isPlaying || item == null || item.CurrentState != FestekItemState.HeldInLeftHand ||
                socketState != FestekSocketState.Empty) return;
            ChapterObjectiveManager.Instance?.NotifyFestekInserting();
            Seat(item, player);
        }
    }
}
