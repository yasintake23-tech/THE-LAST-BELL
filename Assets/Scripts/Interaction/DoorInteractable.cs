using System.Collections;
using UnityEngine;
using TheLastBell.Player;

namespace TheLastBell.Interaction
{
    /// <summary>
    /// THE LAST BELL - Modler Kap Etkileimi (Door Interactable).
    /// Tek veya ift kanatl kaplar animasyonla aar ve kapatr.
    /// Kapy atkktan sonra geii tamamen ak brakr; hibir grnmez engel brakmaz.
    /// </summary>
    public class DoorInteractable : MonoBehaviour, IInteractable
    {
        [Header("--- Kap Kanatlar ---")]
        [SerializeField] private Transform doorLeafLeft;
        [SerializeField] private Transform doorLeafRight;
        [SerializeField] private Collider blockerCollider;

        [Header("--- Al ve Hareket Ayarlar ---")]
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private float transitionDuration = 1.0f;
        [SerializeField] private bool isOpen = false;

        [Header("--- Kilit Sistemi ---")]
        [SerializeField] private bool isLocked = false;
        [SerializeField] private string requiredKeyId = "";
        [SerializeField] private string lockedNotice = "Kilitli";
        [SerializeField] private string unlockedNotice = "Kilit açıldı!";

        [Header("--- Uzamsal 3D Kapı Sesleri ---")]
        [SerializeField] private AudioSource doorAudioSource;
        [SerializeField] private AudioClip handleLatchClip;
        [SerializeField] private AudioClip openHingeClip;
        [SerializeField] private AudioClip closeHingeClip;

        private Quaternion closedRotL;
        private Quaternion openRotL;
        private Quaternion closedRotR;
        private Quaternion openRotR;

        private InteractionTarget interactionTarget;
        private Transform latchGrip;
        private Quaternion latchRest, oppositeRest;
        private Transform oppositeLatch;
        private Transform latchVisual;
        private Transform oppositeVisual;
        private Vector3 latchStart;
        private Vector3 oppositeStart;
        [SerializeField] private bool classroomDoor;
        [SerializeField] private bool schoolEntrance;
        private static readonly AnimationCurve EntranceSwing = new(
            new Keyframe(0f, 0f, 0f, 0f), new Keyframe(.24f, .12f, .93f, .93f),
            new Keyframe(.66f, .83f, 1.1f, 1.1f), new Keyframe(1f, 1f, 0f, 0f));
        private static readonly AnimationCurve ClassroomSwing = new(
            new Keyframe(0f, 0f, 0f, 0f), new Keyframe(.29f, .24f, 1.5f, 1.5f),
            new Keyframe(.71f, .86f, .86f, .86f), new Keyframe(1f, 1f, 0f, 0f));
        private static readonly AnimationCurve PortalSwing = new(
            new Keyframe(0f, 0f, 0f, 0f), new Keyframe(.31f, .16f, 1.13f, 1.13f),
            new Keyframe(.76f, .90f, .8f, .8f), new Keyframe(1f, 1f, 0f, 0f));
        private bool isAnimating;
        private bool targetOpen;
        private bool lockedAttempt;
        private bool poseInitialized;
        private float elapsed;
        private PlayerInteractor interactionActor;
        private CharacterController occupant;
        private BoxCollider leftBox, rightBox;
        private bool blocked;
        private bool retirementLocked;
        private System.Func<bool> retirementClearance;
        private bool reversingRetirement;

        public InteractionTarget DoorInteractionTarget => interactionTarget;
        public bool IsOpen => isOpen;
        [SerializeField] private bool classroomRouteGate;
        public void RequireClassroomCard()
        {
            classroomRouteGate = true;
            transitionDuration = 1.27f;
        }
        public bool IsPermanentlyLocked => isLocked && string.IsNullOrEmpty(requiredKeyId);
        public event System.Action<bool> OnDoorStateChanged;

        private void Awake()
        {
            InitializePose();
            ApplyPose(isOpen ? 1f : 0f);
            EnsureDoorHandleTarget();
        }

        private void InitializePose()
        {
            if (poseInitialized) return;
            closedRotL = doorLeafLeft != null ? doorLeafLeft.localRotation : Quaternion.identity;
            closedRotR = doorLeafRight != null ? doorLeafRight.localRotation : Quaternion.identity;
            openRotL = closedRotL * Quaternion.Euler(0f, -openAngle, 0f);
            openRotR = closedRotR * Quaternion.Euler(0f, openAngle, 0f);
            poseInitialized = true;
        }

        private void Update() => StepDoor(Time.deltaTime);

        private void OnDisable()
        {
            if (!isAnimating) return;
            FinishDoor(blocked || retirementClearance != null ? isOpen : targetOpen);
        }

        private void EnsureDoorHandleTarget()
        {
            interactionTarget = GetComponent<InteractionTarget>();
            if (interactionTarget == null)
            {
                interactionTarget = gameObject.AddComponent<InteractionTarget>();
            }

            Transform leaf = doorLeafLeft != null ? doorLeafLeft : (doorLeafRight != null ? doorLeafRight : transform);
            Transform handle = doorLeafLeft != null ? doorLeafLeft.Find("Door_Handle_Target") : null;
            if (handle == null && doorLeafRight != null) handle = doorLeafRight.Find("Door_Handle_Target");
            if (handle == null)
            {
                var handleGo = new GameObject("Door_Handle_Target");
                handleGo.transform.SetParent(leaf, false);
                handleGo.transform.localPosition = new Vector3(0.42f, 1.02f, -0.08f);
                handleGo.transform.localRotation = Quaternion.identity;
                handle = handleGo.transform;
            }

            Transform back = handle.parent.Find("Door_Handle_Opposite");
            if (back == null)
            {
                back = new GameObject("Door_Handle_Opposite").transform;
                back.SetParent(handle.parent, false);
                Vector3 mirrored = handle.localPosition;
                mirrored.z = -mirrored.z;
                back.localPosition = mirrored;
                back.localRotation = handle.localRotation * Quaternion.Euler(0, 180, 0);
            }
            latchGrip = handle;
            oppositeLatch = back;
            latchVisual = handle.parent.Find("Door_Lever_Pivot");
            oppositeVisual = handle.parent.Find("Door_Lever_Pivot_Back");
            latchStart = handle.localPosition;
            oppositeStart = back.localPosition;
            latchRest = handle.localRotation;
            oppositeRest = back.localRotation;
            interactionTarget.ConfigureApproach(null, null, back);
            interactionTarget.Configure(handle, PreferredInteractionHand.Left, "DoorOpen", 2.0f, 0.38f, 0.65f);
            var grip = classroomDoor ? HandGripProfile.DoorLever : HandGripProfile.Handle;
            interactionTarget.ConfigurePhysicalContact(2.38f, 0.44f, grip);
            if (schoolEntrance) interactionTarget.ConfigureHandTiming(.68f, .07f, .77f, .71f);
            else if (classroomDoor) interactionTarget.ConfigureHandTiming(.52f, .10f, .72f, .62f);
            else interactionTarget.ConfigureHandTiming(.60f, .12f, .77f, .71f);
        }

        public string GetInteractionPrompt()
        {
            if (isAnimating) return "";
            if (retirementLocked) return "Kilitli kapıyı incele";
            if (classroomRouteGate) return isOpen ? "Derslikler kapısını kapat" : "Derslikler kapısını aç";
            if (isLocked) return "[E] - Kapı kolunu dene";
            return isOpen ? "[E] - Kapıyı Kapat" : "[E] - Kapıyı Aç";
        }

        public bool CanInteract() => isActiveAndEnabled && !isAnimating && (doorLeafLeft != null || doorLeafRight != null);

        public void Interact(PlayerInteractor interactor)
        {
            if (retirementLocked)
            {
                interactor?.ShowStatusMessage(lockedNotice);
                return;
            }
            if (classroomRouteGate && !TheLastBell.Gameplay.HattesProgress.Has(TheLastBell.Gameplay.ClassroomRoute.CardUsed))
            {
                interactor?.ShowStatusMessage("Derslik kapısı elektrik kartı bekliyor.");
                return;
            }
            if (!isActiveAndEnabled || isAnimating || (doorLeafLeft == null && doorLeafRight == null)) return;

            lockedAttempt = false;
            if (isLocked)
            {
                var inventory = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
                lockedAttempt = inventory == null || string.IsNullOrEmpty(requiredKeyId) || !inventory.HasKey(requiredKeyId);
                if (!lockedAttempt)
                {
                    isLocked = false;
                    interactor.ShowStatusMessage(unlockedNotice);
                }
            }

            BeginSwing(interactor);
        }

        private void BeginSwing(PlayerInteractor actor)
        {
            InitializePose();
            interactionActor = actor;
            occupant = actor != null ? actor.GetComponent<CharacterController>() : null;
            leftBox = doorLeafLeft != null ? doorLeafLeft.GetComponent<BoxCollider>() : null;
            rightBox = doorLeafRight != null ? doorLeafRight.GetComponent<BoxCollider>() : null;
            targetOpen = !lockedAttempt && !isOpen;
            elapsed = 0f;
            blocked = false;
            isAnimating = true;
            PlayDoorSound(handleLatchClip, .85f);
            if (!lockedAttempt) PlayDoorSound(targetOpen ? openHingeClip : closeHingeClip, .90f);
        }

        public void StepDoor(float deltaTime)
        {
            if (!isAnimating || deltaTime <= 0f) return;
            if (lockedAttempt)
            {
                elapsed += deltaTime;
                float jiggle = Mathf.Sin(Mathf.Clamp01(elapsed / 0.57f) * Mathf.PI) *
                    (0.72f + Mathf.Sin(elapsed * 34f) * 0.28f);
                if (classroomDoor) SetLatch(12f * jiggle);
                if (elapsed >= 0.65f)
                {
                    interactionActor?.ShowStatusMessage(lockedNotice);
                    FinishDoor(false);
                }
                return;
            }

            // Sample the sweep before committing each pose. Never pull the player
            // out of the way or advance the door clock through an occupied arc.
            float duration = Mathf.Max(.01f, transitionDuration);
            reversingRetirement |= retirementClearance != null && !retirementClearance();
            float remaining = Mathf.Min(deltaTime, reversingRetirement ? elapsed : duration - elapsed);
            while (remaining > 0f)
            {
                float step = Mathf.Min(remaining, duration / 90f);
                float next = Mathf.Clamp(elapsed + (reversingRetirement ? -step : step), 0f, duration);
                float progress = next / duration;
                AnimationCurve curve = schoolEntrance ? EntranceSwing : classroomRouteGate ? PortalSwing : ClassroomSwing;
                float swing = schoolEntrance || classroomDoor ? curve.Evaluate(progress) : Mathf.SmoothStep(0f, 1f, progress);
                float left = targetOpen ? swing : 1f - swing;
                float right = left;
                if (schoolEntrance)
                {
                    float following = EntranceSwing.Evaluate(Mathf.InverseLerp(.10f, 1f, progress));
                    if (!targetOpen) following = 1f - following;
                    if (doorLeafRight != null && latchGrip != null && latchGrip.IsChildOf(doorLeafRight))
                        left = following;
                    else right = following;
                }
                if (occupant != null && occupant.enabled &&
                    (Occupied(leftBox, Quaternion.Slerp(closedRotL,openRotL,left)) ||
                     Occupied(rightBox, Quaternion.Slerp(closedRotR,openRotR,right)) ||
                     (!targetOpen && !reversingRetirement && blockerCollider != null && InThreshold())))
                {
                    if (!blocked) interactionActor.ShowStatusMessage("Kapının geçişi açık kalmalı.");
                    blocked = true;
                    return;
                }
                blocked = false;
                ApplyLeafPair(left,right);
                elapsed = next;
                remaining -= step;
                if (classroomDoor)
                    SetLatch(20f * Mathf.SmoothStep(0f,1f,progress/.12f) * (1f - Mathf.InverseLerp(.16f,.49f,progress)));
            }
            if (reversingRetirement && elapsed <= 0f) FinishDoor(true);
            else if (elapsed >= duration) FinishDoor(targetOpen);
        }

        private bool Occupied(BoxCollider leaf, Quaternion localRotation)
        {
            if (leaf == null || !leaf.enabled || leaf.isTrigger) return false;
            Transform pivot = leaf.transform;
            Quaternion rotation = pivot.parent != null ? pivot.parent.rotation * localRotation : localRotation;
            if (!Physics.ComputePenetration(leaf, pivot.position, rotation, occupant,
                occupant.transform.position, occupant.transform.rotation, out _, out float depth)) return false;
            // A controller pressed against the closed door can already overlap by
            // its skin width. Allow the panel to travel away, never deeper into it.
            return !Physics.ComputePenetration(leaf, pivot.position, pivot.rotation, occupant,
                occupant.transform.position, occupant.transform.rotation, out _, out float previous) || depth > previous;
        }

        private bool InThreshold()
        {
            // The seam blocker is disabled while open. Test its authored box
            // before re-enabling it, including when closing from the reverse side.
            if (blockerCollider is not BoxCollider seam) return false;
            Vector3 point = seam.transform.InverseTransformPoint(occupant.transform.TransformPoint(occupant.center)) - seam.center;
            Vector3 scale = seam.transform.lossyScale;
            return (Mathf.Abs(point.x) - seam.size.x * .5f) * Mathf.Abs(scale.x) < occupant.radius &&
                   (Mathf.Abs(point.z) - seam.size.z * .5f) * Mathf.Abs(scale.z) < occupant.radius &&
                   (Mathf.Abs(point.y) - seam.size.y * .5f) * Mathf.Abs(scale.y) < occupant.height * .5f;
        }

        private void SetLatch(float degrees)
        {
            Quaternion movement = Quaternion.Euler(0, 0, degrees);
            if (latchVisual != null && latchGrip != null)
            {
                latchVisual.localRotation = movement;
                latchGrip.localPosition = latchVisual.localPosition + movement * (latchStart - latchVisual.localPosition);
                latchGrip.localRotation = movement * latchRest;
            }
            if (oppositeVisual != null && oppositeLatch != null)
            {
                oppositeVisual.localRotation = movement;
                oppositeLatch.localPosition = oppositeVisual.localPosition + movement * (oppositeStart - oppositeVisual.localPosition);
                oppositeLatch.localRotation = movement * oppositeRest;
            }
        }

        private void ApplyPose(float openness) => ApplyLeafPair(openness, openness);

        private void ApplyLeafPair(float left, float right)
        {
            if (doorLeafLeft != null)
                doorLeafLeft.localRotation = Quaternion.Slerp(closedRotL, openRotL, left);
            if (doorLeafRight != null)
                doorLeafRight.localRotation = Quaternion.Slerp(closedRotR, openRotR, right);
            if (blockerCollider != null)
                blockerCollider.enabled = Mathf.Min(left, right) < .80f;
        }

        private void FinishDoor(bool open)
        {
            if (classroomDoor) SetLatch(0f);
            ApplyPose(open ? 1f : 0f);
            isAnimating = false;
            occupant = null;
            blocked = false;
            interactionActor = null;
            retirementClearance = null;
            reversingRetirement = false;
            if (isOpen == open) return;
            isOpen = open;
            OnDoorStateChanged?.Invoke(isOpen);
        }

        private void PlayDoorSound(AudioClip clip, float volume)
        {
            if (Application.isPlaying && doorAudioSource != null && clip != null)
                doorAudioSource.PlayOneShot(clip, volume);
        }

        public void SetOpenImmediate(bool open)
        {
            if (open && retirementLocked) return;
            InitializePose();
            FinishDoor(open);
        }

        internal void RequestClassroomChaseOpening()
        {
            if (!classroomDoor || classroomRouteGate || isAnimating || isLocked || isOpen) return;
            lockedAttempt = false;
            BeginSwing(null);
        }

        internal void ResetClassroomPose()
        {
            if (!classroomDoor) return;
            SetOpenImmediate(false);
        }

        public void Configure(Transform left, Transform right, Collider blocker)
        {
            doorLeafLeft = left;
            doorLeafRight = right;
            blockerCollider = blocker;
            poseInitialized = false;
        }

        public void ConfigureSchoolEntrance()
        {
            schoolEntrance = true;
            openAngle = 96f;
            transitionDuration = 1.43f;
        }

        public void ConfigureClassroomDoor()
        {
            classroomDoor = true;
            openAngle = 94f;
            EnsureDoorHandleTarget();
        }

        public void ConfigureAudio(AudioSource source, AudioClip latch, AudioClip openHinge, AudioClip closeHinge)
        {
            doorAudioSource = source;
            handleLatchClip = latch;
            openHingeClip = openHinge;
            closeHingeClip = closeHinge;
        }

        public void SetLockState(bool locked, string keyId, string lockNotice)
        {
            isLocked = locked;
            requiredKeyId = keyId;
            lockedNotice = lockNotice;
        }

        /// <summary>
        /// Shuts the leaf and locks the door permanently for this run. The closed pose keeps
        /// the retired sector sealed and no interaction can open it again.
        /// </summary>
        public IEnumerator CloseForRetirement(PlayerInteractor actor, System.Func<bool> clearance)
        {
            while (isAnimating) yield return null;
            if (!clearance()) yield break;
            if (isOpen)
            {
                retirementClearance = clearance;
                lockedAttempt = false;
                BeginSwing(actor);
                while (isAnimating) yield return null;
                if (isOpen) yield break;
            }
            PlayDoorSound(handleLatchClip, .58f);
            ClosePermanently();
        }

        public void ClosePermanently()
        {
            retirementLocked = true;
            SetLockState(true, string.Empty, lockedNotice);
            SetOpenImmediate(false);
        }
    }
}
