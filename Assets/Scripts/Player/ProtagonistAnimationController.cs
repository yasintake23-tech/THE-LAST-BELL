using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using TheLastBell.Interaction;

namespace TheLastBell.Player
{
    /// <summary>
    /// THE LAST BELL - Modüler 7 Katmanlı Karakter Animasyon Yöneticisi.
    /// Animator bileşeninin bulunduğu karakter modeli (Character_Model) üzerinde çalışır.
    /// Özellikler:
    /// - 7 bağımsız katman (Base, UpperBody, RightArm_Flashlight, LeftArm_Interaction, Head_Look, Additive_Reactions, FullBody_Override)
    /// - Mobil performanslı Foot IK (zemin adaptasyonu ve ayak gömülmesini önleme)
    /// - İzole klip önizleme için PlayableGraph desteği (AnimationDebugPanel)
    /// - Hata ayıklama için katman ağırlığı geçersiz kılma (override) ve canlı telemetri
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(80)]
    public class ProtagonistAnimationController : MonoBehaviour
    {
        public const string LAYER_BASE = "Base Layer";
        public const string LAYER_UPPER_BODY = "UpperBody";
        public const string LAYER_RIGHT_ARM = "RightArm_Flashlight";
        public const string LAYER_LEFT_ARM = "LeftArm_Interaction";
        public const string LAYER_HEAD_LOOK = "Head_Look";
        public const string LAYER_ADDITIVE = "Additive_Reactions";
        public const string LAYER_FULL_OVERRIDE = "FullBody_Override";

        [Header("--- Bileşen Referansları ---")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform lookTargetOverride;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform rightHandAttachSocket;
        [SerializeField] private Transform rightHandFestekSocket;
        [SerializeField] private Transform leftHandFlashlightSocket;
        [SerializeField] private Transform leftHandInteractTarget;

        [Header("--- Katman Ağırlıkları & Geçiş Hızı ---")]
        [SerializeField] private float layerBlendSpeed = 10f;
        [SerializeField] private bool flashlightEquipped = true;
        [SerializeField] private bool rightHandHoldingCustomItem = false;
        [SerializeField] private bool leftHandHoldingFlashlight = false;
        [SerializeField] private float headLookAtWeight = 0.45f;
        [SerializeField] private float rightHandIkWeight = 0.0f;

        [Header("--- Ayak Zemin IK (Foot IK) ---")]
        [SerializeField] private bool enableFootIK = true;
        [SerializeField] private float footSoleOffset = 0.086f;
        [SerializeField] private float footRayHeight = 0.45f;
        [SerializeField] private float footRayDistance = 0.70f;
        [SerializeField] private LayerMask groundLayers = ~0;

        [Header("--- Timeline / Sinematik Entegrasyonu ---")]
        [SerializeField] private PlayableDirector activeDirector;

        private int idxUpperBody = -1;
        private int idxRightArm = -1;
        private int idxLeftArm = -1;
        private int idxHeadLook = -1;
        private int idxAdditive = -1;
        private int idxFullOverride = -1;

        private float leftArmTimer = 0f;
        private float headLookTimer = 0f;
        private float fullOverrideTimer = 0f;
        private float fearLevel = 0f;
        private bool isCinematicOverride = false;
        private bool isInitialized = false;
        private bool isGroundedCached = true;

        // Debug manuel katman ağırlığı geçersiz kılmaları (-1 = otomatik)
        private readonly float[] manualLayerWeights = new float[] { -1f, -1f, -1f, -1f, -1f, -1f, -1f };

        // İzole klip önizleme (PlayableGraph)
        private PlayableGraph previewGraph;
        private AnimationClipPlayable previewClipPlayable;
        private bool isIsolatedPreview = false;
        private bool previewPlaying = false;
        private bool previewLoop = true;
        private float previewSpeed = 1f;
        private AnimationClip currentPreviewClip;

        // Prosedürel IK hedefleri (CharacterProceduralController tarafından beslenir)
        private Vector3 rightHandIkTargetPos;
        private Quaternion rightHandIkTargetRot = Quaternion.identity;
        private float dynamicRightHandIkWeight = 0f;
        private float dynamicLeftHandIkWeight = 0f;
        private Vector3 leftHandAimIkPos;
        private Quaternion leftHandAimIkRot = Quaternion.identity;
        private float leftHandAimIkWeight = 0f;

        // Animator Parametre Hash'leri
        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashStrafe = Animator.StringToHash("Strafe");
        private static readonly int HashMoveMag = Animator.StringToHash("MoveMagnitude");
        private static readonly int HashIsMoving = Animator.StringToHash("IsMoving");
        private static readonly int HashLocomotionMult = Animator.StringToHash("LocomotionSpeedMultiplier");
        private static readonly int HashIsCrouching = Animator.StringToHash("IsCrouching");
        private static readonly int HashIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int HashIsExhausted = Animator.StringToHash("IsExhausted");
        private static readonly int HashFlashlightHeld = Animator.StringToHash("FlashlightHeld");
        private static readonly int HashFlashlightAim = Animator.StringToHash("FlashlightAim");
        private static readonly int HashFearLevel = Animator.StringToHash("FearLevel");
        private static readonly int HashInteract = Animator.StringToHash("Interact");
        private static readonly int HashPickUp = Animator.StringToHash("PickUp");
        private static readonly int HashDoorOpen = Animator.StringToHash("DoorOpen");
        private static readonly int HashWallSupport = Animator.StringToHash("WallSupport");
        private static readonly int HashImpactFlinch = Animator.StringToHash("ImpactFlinch");
        private static readonly int HashStartle = Animator.StringToHash("Startle");
        private static readonly int HashTurnLeft = Animator.StringToHash("TurnLeft");
        private static readonly int HashTurnRight = Animator.StringToHash("TurnRight");
        private static readonly int HashFall = Animator.StringToHash("Fall");
        private static readonly int HashGetUp = Animator.StringToHash("GetUp");
        private static readonly int HashStumble = Animator.StringToHash("Stumble");
        private static readonly int HashFlashlightRaise = Animator.StringToHash("FlashlightRaise");
        private static readonly int HashFlashlightLower = Animator.StringToHash("FlashlightLower");
        private static readonly int HashFlashlightRelease = Animator.StringToHash("FlashlightRelease");
        private static readonly int HashFlashlightPickup = Animator.StringToHash("FlashlightPickup");
        private static readonly int HashLookRight = Animator.StringToHash("LookRight");
        private static readonly int HashLookLeft = Animator.StringToHash("LookLeft");
        private static readonly int HashLookUp = Animator.StringToHash("LookUp");
        private static readonly int HashLookDown = Animator.StringToHash("LookDown");
        private static readonly int HashCinematicActive = Animator.StringToHash("CinematicActive");

        // Animasyon Olay Kancaları (Animation Events)
        public event Action OnFootstepEvent;
        public event Action OnFlashlightGripEvent;
        public event Action OnFlashlightReleaseEvent;
        public event Action OnDoorInteractEvent;
        public event Action OnDoorReleaseEvent;
        public event Action OnPickupEvent;
        public event Action OnFallImpactEvent;

        public Animator AnimatorComponent => animator;
        public bool IsFlashlightEquipped => flashlightEquipped;
        public bool IsRightHandHoldingCustomItem => rightHandHoldingCustomItem;
        public bool IsLeftHandHoldingFlashlight => leftHandHoldingFlashlight;
        public float FearLevel => fearLevel;
        public bool IsFullBodyOverrideActive => isCinematicOverride || fullOverrideTimer > 0f;
        public bool IsIsolatedPreviewActive => isIsolatedPreview;
        public bool IsPreviewPlaying => previewPlaying;
        public bool IsPreviewLoop => previewLoop;
        public float PreviewSpeed => previewSpeed;
        public AnimationClip CurrentPreviewClip => currentPreviewClip;
        public Transform RightHandSocket => rightHandAttachSocket;
        public Transform RightHandFestekSocket => rightHandFestekSocket;
        private struct WristContact
        {
            public Vector3 position;
            public Quaternion rotation;
            public float weight;
            public HandGripProfile grip;
        }

        [Serializable]
        private sealed class GripPoseData
        {
            public string id;
            public float[] joints;
            public float[] spread;
            public float[] axialTwist;
        }

        [Serializable]
        private sealed class GripPoseLibrary { public GripPoseData[] poses; }
        private static GripPoseData[] authoredGrips;

        [Serializable]
        private sealed class ObjectGrasp
        {
            public string hand;
            public string kind;
            public float axialAnchor, palmPad, radius, sweep, cant, opposition;
            public float[] joints, spread, jointSplay, axialTwist;
            public Vector3[] fingertips;
        }

        [Serializable]
        private sealed class ObjectGraspLibrary { public ObjectGrasp[] items; }
        private static ObjectGrasp[] objectGrasps;

        private sealed class HandCalibration
        {
            public Transform wrist;
            public Transform upperArm;
            public Transform forearm;
            public Vector3 knuckles;
            public Vector3 along;
            public Vector3 across;
            public Vector3[] twistAxes;
            public ObjectGrasp flashlight, festek;
            public Vector3 indexTip;
            public Vector3 inward;
            public Quaternion cylinderFrame;
            public Vector3[] spreadAxes;
            public Quaternion[] blendedDigits;
            public bool wasPosed;
            public Transform[] digits;
            public Quaternion[] bindRotations;
            public Vector3[] bendAxes;
        }

        private WristContact leftContact;
        private float lowReach;
        private float flashlightGripWeight = 1f;
        public void SetFlashlightGripWeight(float weight) => flashlightGripWeight = Mathf.Clamp01(weight);
        private WristContact rightContact;
        private HandCalibration leftCalibration;
        private HandCalibration rightCalibration;

        public Transform LeftHandFestekSocket { get; private set; }
        public bool IsHoldingFestek { get; set; }
        public bool IsHoldingElectricCard { get; set; }
        public Quaternion CardMountRotation => leftCalibration != null
            ? Quaternion.LookRotation(leftCalibration.along, -leftCalibration.inward) : Quaternion.identity;
        public bool IsPosingFestek { get; set; }
        private static Vector3 CardCentre(HandCalibration hand) =>
            hand.knuckles + hand.along * .040f + hand.across * .058f + hand.inward * .048f;

        public Vector3 CardGripPosition => leftCalibration != null
            ? leftCalibration.wrist.position + leftCalibration.wrist.rotation * CardCentre(leftCalibration)
            : LeftHandFestekSocket.position;

        public Transform LeftHandFlashlightSocket => leftHandFlashlightSocket;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            StopIsolatedPreview();
        }

        public void InitializeIfNeeded()
        {
            if (isInitialized && animator != null) return;

            if (animator == null) animator = GetComponent<Animator>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            if (animator != null)
            {
                animator.applyRootMotion = false;
                CacheLayerIndices();
                EnsureHandSocket();
            }

            isInitialized = true;
        }

        private void CacheLayerIndices()
        {
            if (animator == null) return;
            idxUpperBody = animator.GetLayerIndex(LAYER_UPPER_BODY);
            idxRightArm = animator.GetLayerIndex(LAYER_RIGHT_ARM);
            idxLeftArm = animator.GetLayerIndex(LAYER_LEFT_ARM);
            idxHeadLook = animator.GetLayerIndex(LAYER_HEAD_LOOK);
            idxAdditive = animator.GetLayerIndex(LAYER_ADDITIVE);
            idxFullOverride = animator.GetLayerIndex(LAYER_FULL_OVERRIDE);
        }

        private void EnsureHandSocket()
        {
            if (animator == null || !animator.isHuman) return;

            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (rightHand != null)
            {
                if (rightHandAttachSocket == null)
                {
                    Transform existing = rightHand.Find("Flashlight_Hand_Socket");
                    if (existing != null)
                    {
                        rightHandAttachSocket = existing;
                    }
                    else
                    {
                        var sock = new GameObject("Flashlight_Hand_Socket");
                        sock.transform.SetParent(rightHand, false);
                        sock.transform.localPosition = new Vector3(0.01f, 0.055f, 0.025f);
                        sock.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        rightHandAttachSocket = sock.transform;
                    }
                }

                if (rightHandFestekSocket == null)
                {
                    Transform existingFestek = rightHand.Find("RightHand_Festek_Socket");
                    if (existingFestek != null)
                    {
                        rightHandFestekSocket = existingFestek;
                    }
                    else
                    {
                        var fsock = new GameObject("RightHand_Festek_Socket");
                        fsock.transform.SetParent(rightHand, false);
                        fsock.transform.localPosition = new Vector3(-0.015f, 0.065f, 0.030f);
                        fsock.transform.localRotation = Quaternion.Euler(85f, 0f, 0f);
                        rightHandFestekSocket = fsock.transform;
                    }
                }
            }

            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (leftHand != null && LeftHandFestekSocket == null)
            {
                LeftHandFestekSocket = leftHand.Find("LeftHand_Festek_Socket");
                if (LeftHandFestekSocket == null)
                {
                    LeftHandFestekSocket = new GameObject("LeftHand_Festek_Socket").transform;
                    LeftHandFestekSocket.SetParent(leftHand, false);
                }
            }
            if (leftHand != null && leftHandFlashlightSocket == null)
            {
                Transform existingLeft = leftHand.Find("LeftHand_Flashlight_Socket");
                if (existingLeft != null)
                {
                    leftHandFlashlightSocket = existingLeft;
                }
                else
                {
                    var lsock = new GameObject("LeftHand_Flashlight_Socket");
                    lsock.transform.SetParent(leftHand, false);
                    lsock.transform.localPosition = new Vector3(-0.01f, 0.055f, 0.025f);
                    lsock.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    leftHandFlashlightSocket = lsock.transform;
                }
            }

            var bindPose = new System.Collections.Generic.Dictionary<Transform, Matrix4x4>();
            var skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            // The body is weighted to the fingers. A clothing renderer can omit these joints.
            var body = Array.Find(skins, skin => skin.name.StartsWith("AvatarBody", StringComparison.Ordinal));
            if (body != null) CollectBindPose(body, bindPose);
            foreach (var skin in skins)
                if (skin != body) CollectBindPose(skin, bindPose);
            leftCalibration = CalibrateHand(true, bindPose);
            rightCalibration = CalibrateHand(false, bindPose);
            ApplyCylinderMount(rightHandAttachSocket, rightCalibration, HandGripProfile.Flashlight);
            ApplyCylinderMount(leftHandFlashlightSocket, leftCalibration, HandGripProfile.Flashlight);
            ApplyCylinderMount(LeftHandFestekSocket, leftCalibration, HandGripProfile.Device);
            ApplyCylinderMount(rightHandFestekSocket, rightCalibration, HandGripProfile.Device);
        }

        // The bind matrices are in renderer space. Relative products recover the rig even if
        // the first evaluated pose is already crouched or has curled fingers.
        private static void CollectBindPose(SkinnedMeshRenderer skin, System.Collections.Generic.Dictionary<Transform, Matrix4x4> rest)
        {
            if (skin.sharedMesh == null) return;
            var bones = skin.bones;
            var poses = skin.sharedMesh.bindposes;
            for (int i = 0; i < bones.Length && i < poses.Length; i++)
                if (bones[i] != null && !rest.ContainsKey(bones[i])) rest.Add(bones[i], poses[i]);
        }

        private static void ApplyCylinderMount(Transform socket, HandCalibration hand, HandGripProfile profile)
        {
            if (socket == null || hand == null) return;
            Vector3 center = CylinderOffset(hand, profile);
            socket.localPosition = socket.parent.InverseTransformVector(socket.parent.rotation * center);
            ObjectGrasp shape = GetObjectGrasp(hand, profile);
            if (shape == null) socket.localRotation = hand.cylinderFrame;
            else
            {
                Vector3 axis = hand.across + hand.along * Mathf.Tan(shape.sweep * Mathf.Deg2Rad) +
                    hand.inward * Mathf.Tan(shape.cant * Mathf.Deg2Rad);
                socket.localRotation = Quaternion.LookRotation(axis, Vector3.ProjectOnPlane(hand.inward, axis));
            }
        }

        private static ObjectGrasp GetObjectGrasp(HandCalibration hand, HandGripProfile profile) =>
            profile.surface == GraspSurface.Flashlight ? hand.flashlight :
            profile.surface == GraspSurface.Festek ? hand.festek : null;

        private static Vector3 CylinderOffset(HandCalibration hand, HandGripProfile profile)
        {
            ObjectGrasp shape = GetObjectGrasp(hand, profile);
            float anchor = shape != null ? shape.axialAnchor : profile.gripAheadOfKnuckles;
            float depth = shape != null ? shape.radius + shape.palmPad : profile.objectRadius + profile.palmPad;
            return hand.knuckles + hand.along * anchor + hand.inward * depth;
        }

        private static ObjectGrasp FindObjectGrasp(bool left, string kind)
        {
            if (objectGrasps == null)
            {
                var asset = Resources.Load<TextAsset>("ObjectGraspProfiles");
                objectGrasps = asset != null ? JsonUtility.FromJson<ObjectGraspLibrary>(asset.text)?.items : null;
                objectGrasps ??= Array.Empty<ObjectGrasp>();
            }
            return Array.Find(objectGrasps, shape => shape.hand == (left ? "Left" : "Right") &&
                shape.kind == kind && shape.joints?.Length == 15 && shape.spread?.Length == 5 && shape.fingertips?.Length == 5);
        }

        private HandCalibration CalibrateHand(bool left, System.Collections.Generic.Dictionary<Transform, Matrix4x4> rest)
        {
            Transform wrist = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            int first = (int)(left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal);
            var digits = new Transform[15];
            for (int i = 0; i < digits.Length; i++)
                digits[i] = animator.GetBoneTransform((HumanBodyBones)(first + i));

            if (wrist == null || !rest.TryGetValue(wrist, out Matrix4x4 wristBind)) return null;
            var inWrist = new Matrix4x4[15];
            for (int i = 0; i < digits.Length; i++)
            {
                if (digits[i] == null) return null;
                if (!rest.TryGetValue(digits[i], out Matrix4x4 bind)) return null;
                inWrist[i] = wristBind * bind.inverse;
            }

            Vector3 Point(int i) => Vector3.Scale(inWrist[i].MultiplyPoint3x4(Vector3.zero), wrist.lossyScale);
            Vector3 along = Point(6).normalized;
            Vector3 across = Vector3.ProjectOnPlane(Point(3) - Point(12), along).normalized;
            Vector3 inward = Vector3.Cross(along, across).normalized;
            if (Vector3.Dot(inward, Point(2)) < 0f) inward = -inward;
            Vector3 knuckles = (Point(3) + Point(12)) * 0.5f;
            var hand = new HandCalibration
            {
                wrist = wrist, knuckles = knuckles, along = along, across = across, inward = inward,
                flashlight = FindObjectGrasp(left, "Flashlight"), festek = FindObjectGrasp(left, "Carry"),
                indexTip = Point(5) + (Point(5) - Point(4)).normalized * 0.017f,
                upperArm = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm),
                forearm = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm),
                cylinderFrame = Quaternion.LookRotation(across, inward),
                digits = digits, bindRotations = new Quaternion[15], bendAxes = new Vector3[15],
                spreadAxes = new Vector3[15], twistAxes = new Vector3[5], blendedDigits = new Quaternion[15]
            };

            for (int i = 0; i < digits.Length; i++)
            {
                Transform joint = digits[i];
                hand.bindRotations[i] = rest.TryGetValue(joint.parent, out Matrix4x4 parentBind)
                    ? (parentBind * rest[joint].inverse).rotation : joint.localRotation;
                Vector3 position = Point(i);
                Vector3 segment = i % 3 == 2 ? position - Point(i - 1) : Point(i + 1) - position;
                Vector3 target = i < 3 ? knuckles + along * 0.022f + inward * 0.034f - position : inward;
                Quaternion fromWrist = Quaternion.Inverse(inWrist[i].rotation);
                hand.bendAxes[i] = fromWrist * Vector3.Cross(segment, target).normalized;
                hand.spreadAxes[i] = fromWrist * Vector3.Cross(segment, across).normalized;
                if (i % 3 == 0)
                    hand.twistAxes[i / 3] = fromWrist * segment.normalized *
                        Mathf.Sign(Vector3.Dot(Vector3.Cross(along, across), inward));
            }
            return hand;
        }

        public bool HasGripCalibration => leftCalibration != null && rightCalibration != null;
        public bool HasObjectGraspProfiles => HasGripCalibration && leftCalibration.festek != null &&
            rightCalibration.festek != null && leftCalibration.flashlight != null && rightCalibration.flashlight != null;

        public void GetFestekCarryPose(out Vector3 center, out Quaternion orientation)
        {
            Transform actor = transform.root;
            bool crouched = animator.GetBool(HashIsCrouching);
            var player = actor.GetComponent<FirstPersonController>();
            float elevation = player != null ? player.DesiredLookDirection.y : 0f;
            center = actor.TransformPoint(new Vector3(-0.25f, (crouched ? 0.92f : 1.35f) + elevation * 0.20f, 0.49f));
            Vector3 axis = (actor.forward * 0.79f + actor.up * 0.59f - actor.right * 0.10f).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(actor.right * 0.77f + actor.up * 0.37f, axis);
            orientation = Quaternion.LookRotation(axis, palm);
        }

        public bool OwnsUpperBodyContact => leftContact.weight > 0.001f || rightContact.weight > 0.001f;
        public bool CanFrameEquippedFlashlight => !isIsolatedPreview && !IsFullBodyOverrideActive &&
            (leftHandHoldingFlashlight ? leftContact.weight < 0.001f : flashlightEquipped &&
                !rightHandHoldingCustomItem && rightContact.weight < 0.001f);

        public void SetPhysicalContact(PreferredInteractionHand side, Transform point, HandGripProfile profile, float weight)
        {
            if (point == null) return;
            InitializeIfNeeded();
            var hand = side == PreferredInteractionHand.Right ? rightCalibration : leftCalibration;
            if (hand == null) return;
            if (profile.pose == AuthoredGrip.CardPinch)
            {
                // The card front is +Y in its calibrated wrapper. The fingertips reach along +Z with the palm above the card.
                Quaternion mount = Quaternion.LookRotation(hand.along, -hand.inward);
                Quaternion wrist = point.rotation * Quaternion.Inverse(mount);
                SetPhysicalWrist(side, point.position - wrist * CardCentre(hand), wrist, profile, weight);
                return;
            }
            if (profile.pose == AuthoredGrip.Button || profile.pose == AuthoredGrip.Paper)
            {
                Quaternion pointing = Quaternion.LookRotation(-point.forward, profile.pose == AuthoredGrip.Paper ? -point.up : -transform.root.up) *
                    Quaternion.Inverse(Quaternion.LookRotation(hand.along, hand.inward));
                SetPhysicalWrist(side, point.position - pointing * hand.indexTip, pointing, profile, weight);
                return;
            }
            // X is the physical long axis of the handle. Select the grip orientation from
            // the accessible side, using the shoulders for a vertical bar.
            Vector3 tangent = point.right;
            Vector3 outside = point.forward;
            Vector3 top = profile.pose == AuthoredGrip.Switch ? Vector3.zero : Vector3.ProjectOnPlane(point.up, tangent);
            Vector3 outward = (top + outside * profile.frontBias).normalized;
            Vector3 fingers = Vector3.ProjectOnPlane(-outside, outward);
            if (fingers.sqrMagnitude < 0.01f)
                fingers = side == PreferredInteractionHand.Right ? -transform.root.right : transform.root.right;
            Quaternion positive = Quaternion.LookRotation(tangent, -outward) * Quaternion.Inverse(hand.cylinderFrame);
            Quaternion negative = Quaternion.LookRotation(-tangent, -outward) * Quaternion.Inverse(hand.cylinderFrame);
            WristContact previous = side == PreferredInteractionHand.Right ? rightContact : leftContact;
            bool doorLatch = profile.pose is AuthoredGrip.DoorPull or AuthoredGrip.DoorLever;
            float plus = Vector3.Dot(positive * hand.along, fingers);
            float minus = Vector3.Dot(negative * hand.along, fingers);
            // Carry the chosen side of the grip through the moving hinge rather than switching by 180 degrees.
            if (doorLatch && previous.weight > .05f && previous.grip.pose == profile.pose)
            {
                plus += .80f * Mathf.Abs(Quaternion.Dot(positive, previous.rotation));
                minus += .80f * Mathf.Abs(Quaternion.Dot(negative, previous.rotation));
            }
            Quaternion rotation = plus >= minus ? positive : negative;
            SetPhysicalWrist(side, point.position - rotation * CylinderOffset(hand, profile), rotation, profile, weight);
        }

        public float GripDistance(PreferredInteractionHand side, Vector3 centre)
        {
            var hand = side == PreferredInteractionHand.Right ? rightCalibration : leftCalibration;
            WristContact contact = side == PreferredInteractionHand.Right ? rightContact : leftContact;
            if (hand == null) return float.PositiveInfinity;
            Vector3 offset = contact.grip.pose switch
            {
                AuthoredGrip.Button or AuthoredGrip.Paper => hand.indexTip,
                AuthoredGrip.CardPinch => CardCentre(hand),
                _ => CylinderOffset(hand, contact.grip)
            };
            return Vector3.Distance(hand.wrist.position + hand.wrist.rotation * offset, centre);
        }

        public void SetPhysicalWrist(PreferredInteractionHand side, Vector3 position, Quaternion rotation,
            HandGripProfile grip, float weight)
        {
            var request = new WristContact { position = position, rotation = rotation, weight = Mathf.Clamp01(weight), grip = grip };
            if (side == PreferredInteractionHand.Right) rightContact = request;
            else leftContact = request;
        }

        // Returns the actual solved palm contact, not a desired IK target or a stale
        // attachment from a different object profile. Call after this rig's LateUpdate.
        public bool TryGetCalibratedGrip(PreferredInteractionHand side, HandGripProfile profile, out Pose pose)
        {
            var hand=side==PreferredInteractionHand.Right ? rightCalibration : leftCalibration;
            if (hand==null || hand.wrist==null) { pose=default; return false; }
            pose=new Pose(hand.wrist.position+hand.wrist.rotation*CylinderOffset(hand,profile),
                hand.wrist.rotation*hand.cylinderFrame);
            return true;
        }

        public void PoseCalibratedGrip(PreferredInteractionHand side, Vector3 center, Quaternion frame,
            HandGripProfile profile,float weight)
        {
            var hand=side==PreferredInteractionHand.Right ? rightCalibration : leftCalibration;
            if (hand==null || hand.wrist==null) return;
            Quaternion wrist=frame*Quaternion.Inverse(hand.cylinderFrame);
            SetPhysicalWrist(side,center-wrist*CylinderOffset(hand,profile),wrist,profile,weight);
        }

        public void SetLowReach(float weight) => lowReach = Mathf.Clamp01(weight);

        public void PoseLeftHandForDevice(Vector3 gripCentre, Quaternion deviceRotation, float weight, HandGripProfile? profile = null)
        {
            if (LeftHandFestekSocket == null) return;
            Transform wrist = LeftHandFestekSocket.parent;
            Quaternion rotation = deviceRotation * Quaternion.Inverse(LeftHandFestekSocket.localRotation);
            Vector3 offset = Quaternion.Inverse(wrist.rotation) * (LeftHandFestekSocket.position - wrist.position);
            SetPhysicalWrist(PreferredInteractionHand.Left, gripCentre - rotation * offset, rotation, profile ?? HandGripProfile.Device, weight);
        }

        internal void PoseRightHandForFlashlight(Vector3 gripCentre, Quaternion mountRotation,
            HandGripProfile profile, float weight)
        {
            if (RightHandSocket == null) return;
            Transform wrist = RightHandSocket.parent;
            Quaternion rotation = mountRotation * Quaternion.Inverse(RightHandSocket.localRotation);
            Vector3 offset = Quaternion.Inverse(wrist.rotation) * (RightHandSocket.position - wrist.position);
            SetPhysicalWrist(PreferredInteractionHand.Right, gripCentre - rotation * offset, rotation, profile, weight);
        }

        public void ClearPhysicalContact(PreferredInteractionHand side)
        {
            if (side == PreferredInteractionHand.Right) rightContact = default;
            else leftContact = default;
        }

        private static GripPoseData[] LoadGripPoses()
        {
            var poses = new GripPoseData[Enum.GetValues(typeof(AuthoredGrip)).Length];
            TextAsset asset = Resources.Load<TextAsset>("Chapter1HandPoses");
            if (asset == null) return poses;
            var library = JsonUtility.FromJson<GripPoseLibrary>(asset.text);
            if (library?.poses == null) return poses;
            foreach (var entry in library.poses)
                if (entry != null && entry.joints?.Length == 15 && entry.spread?.Length == 5 && Enum.TryParse(entry.id, out AuthoredGrip pose) &&
                    (int)pose >= 0 && (int)pose < poses.Length)
                    poses[(int)pose] = entry;
            return poses;
        }

        private static void ApplyGrip(HandCalibration hand, HandGripProfile grip, float weight, AuthoredGrip opening)
        {
            if (hand == null || hand.wrist == null) return;
            authoredGrips ??= LoadGripPoses();
            GripPoseData closed = authoredGrips[(int)grip.pose];
            GripPoseData open = authoredGrips[(int)opening];
            ObjectGrasp shape = GetObjectGrasp(hand, grip);
            if (closed == null || open == null) return;
            float progress = Mathf.Clamp01(grip.closure * weight);
            float blend = 1f - Mathf.Exp(-32f * Time.deltaTime);
            for (int i = 0; i < hand.digits.Length; i++)
            {
                Transform joint = hand.digits[i];
                float limit = i < 3 ? (i == 0 ? 56f : i == 1 ? 51f : 45f) :
                    i % 3 == 1 ? 88f : i % 3 == 0 ? 72f : 57f;
                int finger = i / 3;
                float spread = i % 3 == 0
                    ? Mathf.Lerp(open.spread[finger], shape != null ? shape.spread[finger] : closed.spread[finger], progress)
                    : 0f;
                if (shape?.jointSplay?.Length == 15) spread += shape.jointSplay[i] * progress;
                float bend = Mathf.Clamp(Mathf.Lerp(open.joints[i],
                    shape != null ? shape.joints[i] : closed.joints[i], progress), 0f, limit);
                float twist = shape != null && i == 0 ? shape.opposition : 0f;
                float[] axialTwist = shape != null ? shape.axialTwist : closed.axialTwist;
                if (axialTwist?.Length == 5 && i % 3 == 0) twist += axialTwist[finger];
                Quaternion opposition = twist != 0f
                    ? Quaternion.AngleAxis(twist * progress, hand.twistAxes[finger]) : Quaternion.identity;
                Quaternion target = hand.bindRotations[i] * Quaternion.AngleAxis(spread, hand.spreadAxes[i]) *
                    opposition * Quaternion.AngleAxis(bend, hand.bendAxes[i]);
                Quaternion previous = hand.wasPosed ? hand.blendedDigits[i] : joint.localRotation;
                hand.blendedDigits[i] = Quaternion.Slerp(previous, target, blend);
                joint.localRotation = hand.blendedDigits[i];
            }
            hand.wasPosed = true;
        }

        // Animator and arm IK finish before these authored finger poses are applied. No other layer writes them afterward.
        private void LateUpdate()
        {
            if (isIsolatedPreview || IsFullBodyOverrideActive || animator == null || !animator.isHuman)
            {
                if (leftCalibration != null) leftCalibration.wasPosed = false;
                if (rightCalibration != null) rightCalibration.wasPosed = false;
                return;
            }
            // Re-evaluate exact contacts after the animation graph and procedural torso have
            // written the skeleton. A later Animator layer cannot move the contacted hand away.
            StepPhysicalArmContacts();

            if (rightContact.weight > 0.001f)
            {
                var grip = rightContact.grip;
                if (flashlightEquipped && grip.surface == GraspSurface.Flashlight) grip = HandGripProfile.Flashlight;
                ApplyGrip(rightCalibration, grip, 1f, AuthoredGrip.Open);
            }
            else if (flashlightEquipped && !leftHandHoldingFlashlight)
                ApplyGrip(rightCalibration, HandGripProfile.Flashlight, flashlightGripWeight, AuthoredGrip.Release);
            else ApplyGrip(rightCalibration, new HandGripProfile { pose = AuthoredGrip.Relaxed }, 0f, AuthoredGrip.Relaxed);

            if (leftContact.weight > 0.001f) ApplyGrip(leftCalibration, leftContact.grip, 1f, AuthoredGrip.Open);
            else if (IsHoldingElectricCard) ApplyGrip(leftCalibration, HandGripProfile.Card, 1f, AuthoredGrip.Relaxed);
            else if (IsHoldingFestek) ApplyGrip(leftCalibration, HandGripProfile.Device, 1f, AuthoredGrip.Relaxed);
            else if (leftHandHoldingFlashlight) ApplyGrip(leftCalibration, HandGripProfile.Flashlight, 1f, AuthoredGrip.Relaxed);
            else ApplyGrip(leftCalibration, new HandGripProfile { pose = AuthoredGrip.Relaxed }, 0f, AuthoredGrip.Relaxed);
        }

        internal void ApplyCinematicCarryGrips()
        {
            // Keep the real attachments and digit contact while a cinematic owns the arm and body motion.
            if (!isCinematicOverride || animator == null || !animator.isHuman) return;
            if (flashlightEquipped && !leftHandHoldingFlashlight && rightCalibration != null)
                ApplyGrip(rightCalibration, HandGripProfile.Flashlight, 1f, AuthoredGrip.Release);
            if (leftCalibration == null) return;
            if (IsHoldingFestek)
                ApplyGrip(leftCalibration, HandGripProfile.Device, 1f, AuthoredGrip.Relaxed);
            else if (leftHandHoldingFlashlight)
                ApplyGrip(leftCalibration, HandGripProfile.Flashlight, 1f, AuthoredGrip.Relaxed);
        }

        public void StepPhysicalArmContacts()
        {
            if (IsFullBodyOverrideActive || isIsolatedPreview) return;
            SolveContactArm(rightCalibration, rightContact, true);
            SolveContactArm(leftCalibration, leftContact, false);
        }

        public Quaternion FitFlashlightWristRoll(bool right, Vector3 grip, Vector3 beam, Quaternion aim)
        {
            var hand = right ? rightCalibration : leftCalibration;
            if (!HasArmChain(hand)) return aim;
            Transform actor = transform.root;
            float side = right ? 1f : -1f;
            Vector3 restElbow = hand.upperArm.position + actor.right * (side * 0.09f) -
                actor.up * 0.20f + actor.forward * 0.12f;
            Vector3 natural = Vector3.ProjectOnPlane(grip - restElbow, beam);
            Vector3 knuckles = Vector3.ProjectOnPlane(aim * hand.along, beam);
            if (natural.sqrMagnitude < 0.002f || knuckles.sqrMagnitude < 0.03f) return aim;
            float correction = Mathf.Clamp(Vector3.SignedAngle(knuckles, natural, beam), -21f, 21f);
            return Quaternion.AngleAxis(correction, beam) * aim;
        }

        public void PoseRenderedFlashlightArm(bool right, Vector3 position, Quaternion orientation)
        {
            if (!CanFrameEquippedFlashlight) return;
            SolveContactArm(right ? rightCalibration : leftCalibration, new WristContact
            {
                position = position, rotation = orientation, weight = 1f, grip = HandGripProfile.Flashlight
            }, right);
        }

        private static bool HasArmChain(HandCalibration hand) =>
            hand != null && hand.upperArm != null && hand.forearm != null && hand.wrist != null;

        private readonly RaycastHit[] armClearanceHits = new RaycastHit[12];
        private readonly RaycastHit[] footGroundHits = new RaycastHit[8];
        private readonly float[] soleCorrection = new float[2];
        private readonly float[] soleWeights = new float[2];
        private readonly Vector3[] soleNormals = { Vector3.up, Vector3.up };

        private void SolveContactArm(HandCalibration hand, WristContact contact, bool right)
        {
            if (contact.weight <= 0.001f || !HasArmChain(hand)) return;
            Transform actor = transform.root;
            Vector3 shoulder = hand.upperArm.position;
            Vector3 requested = Vector3.Lerp(hand.wrist.position, contact.position, contact.weight);
            bool freeTorch = contact.grip.surface == GraspSurface.Flashlight &&
                (right ? rightContact.weight : leftContact.weight) < .001f;
            if (freeTorch)
                requested = BodyClearance.Sweep(shoulder, requested, .061f, actor, armClearanceHits);
            float upperLength = Vector3.Distance(shoulder, hand.forearm.position);
            float lowerLength = Vector3.Distance(hand.forearm.position, hand.wrist.position);
            if (!TryGetArmTriangle(shoulder, requested, upperLength, lowerLength,
                out Vector3 axis, out Vector3 wrist, out float along, out float bendHeight)) return;

            Vector3 outer = (right ? actor.right : -actor.right) - actor.up * 0.55f;
            Vector3 hint = contact.grip.elbowOffset;
            if (!right) hint.x = -hint.x;
            Vector3 bend = ResolveArmBend(axis, outer, actor.TransformPoint(hint) - shoulder, -actor.up, actor.forward);
            Vector3 elbow = shoulder + axis * along + bend * bendHeight;
            if (freeTorch)
            {
                Vector3 mid = shoulder + axis * along;
                Vector3 rail = BodyClearance.Sweep(mid, elbow, .065f, actor, armClearanceHits);
                if ((rail - elbow).sqrMagnitude > .0009f)
                {
                    Vector3 deflected = Vector3.ProjectOnPlane(bend - actor.forward * .85f, axis).normalized;
                    Vector3 alternative = mid + deflected * bendHeight;
                    if ((BodyClearance.Sweep(mid, alternative, .065f, actor, armClearanceHits) - alternative).sqrMagnitude < .0009f)
                        elbow = alternative;
                }
            }
            Quaternion palm = Quaternion.Slerp(hand.wrist.rotation, contact.rotation, contact.weight);

            hand.upperArm.rotation = Quaternion.FromToRotation(hand.forearm.position - shoulder, elbow - shoulder) * hand.upperArm.rotation;
            Vector3 actualElbow = hand.forearm.position;
            hand.forearm.rotation = Quaternion.FromToRotation(hand.wrist.position - actualElbow, wrist - actualElbow) * hand.forearm.rotation;

            // Share axial roll with the forearm while keeping the wrist on the same point.
            Vector3 forearmAxis = (hand.wrist.position - actualElbow).normalized;
            Quaternion delta = palm * Quaternion.Inverse(hand.wrist.rotation);
            float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(Vector3.Dot(
                new Vector3(delta.x, delta.y, delta.z), forearmAxis), delta.w) * Mathf.Rad2Deg);
            float sharedTwist = Mathf.Sin(twist * Mathf.Deg2Rad) * 40f;
            hand.forearm.rotation = Quaternion.AngleAxis(sharedTwist, forearmAxis) * hand.forearm.rotation;
            hand.wrist.rotation = palm;
        }

        public static bool TryGetArmTriangle(Vector3 shoulder, Vector3 target, float upper, float lower,
            out Vector3 axis, out Vector3 wrist, out float elbowAlong, out float elbowHeight)
        {
            Vector3 reach = target - shoulder;
            float distance = reach.magnitude;
            axis = distance > 0.001f ? reach / distance : Vector3.zero;
            wrist = shoulder;
            elbowAlong = elbowHeight = 0f;
            if (distance <= 0.001f || upper <= 0.01f || lower <= 0.01f) return false;

            // Keep the elbow off the singular straight line without extending either bone.
            distance = Mathf.Clamp(distance, Mathf.Abs(upper - lower) + 0.003f, upper + lower - 0.006f);
            wrist += axis * distance;
            elbowAlong = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            elbowHeight = Mathf.Sqrt(Mathf.Max(0f, upper * upper - elbowAlong * elbowAlong));
            return true;
        }

        private void SetStableElbowHint(AvatarIKHint hint, bool right, Vector3 wrist, Vector3 preferred, float weight)
        {
            Transform shoulder = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            if (shoulder == null) return;
            Transform actor = transform.root;
            Vector3 outer = (right ? actor.right : -actor.right) - actor.up * 0.55f;
            Vector3 axis = (wrist - shoulder.position).normalized;
            Vector3 bend = ResolveArmBend(axis, outer, preferred - shoulder.position, -actor.up, actor.forward);
            Vector3 midway = Vector3.Lerp(shoulder.position, wrist, 0.42f);
            animator.SetIKHintPositionWeight(hint, weight);
            animator.SetIKHintPosition(hint, midway + bend * 0.34f);
        }

        public static Vector3 ResolveArmBend(Vector3 axis, Vector3 outward, Vector3 preferred, Vector3 down, Vector3 forward)
        {
            Vector3 side = Vector3.ProjectOnPlane(outward, axis);
            Vector3 downPlane = Vector3.ProjectOnPlane(down, axis);
            Vector3 fallback = Vector3.ProjectOnPlane(forward, axis);
            // The pole remains on the same side of the shoulder-wrist line when an authored hint crosses it.
            Vector3 basis = side + downPlane * (1f - Mathf.Clamp01(side.sqrMagnitude * 3f)) * 0.40f;
            if (basis.sqrMagnitude < 0.025f)
                basis = Vector3.Lerp(fallback, basis, Mathf.Clamp01(basis.sqrMagnitude * 40f));
            basis.Normalize();
            Vector3 authored = Vector3.ProjectOnPlane(preferred, axis);
            if (Vector3.Dot(authored, basis) < 0f) authored = Vector3.ProjectOnPlane(authored, basis);
            return (basis * 0.65f + Vector3.ClampMagnitude(authored, 0.39f)).normalized;
        }

        private void ApplyWrist(WristContact contact, bool right)
        {
            var goal = right ? AvatarIKGoal.RightHand : AvatarIKGoal.LeftHand;
            var elbow = right ? AvatarIKHint.RightElbow : AvatarIKHint.LeftElbow;
            Vector3 hint = contact.grip.elbowOffset;
            if (!right) hint.x = -hint.x;
            animator.SetIKPositionWeight(goal, contact.weight);
            animator.SetIKRotationWeight(goal, contact.weight);
            animator.SetIKPosition(goal, contact.position);
            animator.SetIKRotation(goal, contact.rotation);
            SetStableElbowHint(elbow, right, contact.position, transform.root.TransformPoint(hint), contact.weight * 0.71f);
        }

        private void Update()
        {
            if (isIsolatedPreview)
            {
                StepIsolatedPreview(Time.unscaledDeltaTime);
                return;
            }
            StepAnimationLayers(Time.deltaTime);
        }

        public void StepAnimationLayers(float dt)
        {
            if (animator == null) return;
            float safeDt = Mathf.Max(0.0001f, dt);

            if (leftArmTimer > 0f) leftArmTimer = Mathf.Max(0f, leftArmTimer - safeDt);
            if (headLookTimer > 0f) headLookTimer = Mathf.Max(0f, headLookTimer - safeDt);
            if (fullOverrideTimer > 0f) fullOverrideTimer = Mathf.Max(0f, fullOverrideTimer - safeDt);

            bool fullOverride = IsFullBodyOverrideActive;

            float targetUpper = fullOverride ? 0f : (fearLevel > 0.05f ? fearLevel : 0f);
            float targetRight = (!fullOverride && (flashlightEquipped || rightHandHoldingCustomItem || rightContact.weight > 0.01f || dynamicRightHandIkWeight > 0.01f)) ? 1f : 0f;
            float targetLeft = (!fullOverride && (leftArmTimer > 0f || leftContact.weight > 0.01f || leftHandHoldingFlashlight || IsHoldingFestek || IsHoldingElectricCard || IsPosingFestek || leftHandAimIkWeight > 0.01f)) ? 1f : 0f;
            float targetHead = (!fullOverride && (headLookTimer > 0f || lookTargetOverride != null)) ? 1f : 0f;
            float targetAdd = (!fullOverride && fearLevel > 0.1f) ? Mathf.Clamp01(fearLevel * 0.45f) : 0f;
            float targetFull = fullOverride ? 1f : 0f;

            BlendLayer(idxUpperBody, targetUpper, safeDt);
            BlendLayer(idxRightArm, targetRight, safeDt);
            BlendLayer(idxLeftArm, targetLeft, safeDt);
            BlendLayer(idxHeadLook, targetHead, safeDt);
            BlendLayer(idxAdditive, targetAdd, safeDt);
            BlendLayer(idxFullOverride, targetFull, safeDt);
        }

        private void BlendLayer(int layerIdx, float autoTarget, float dt)
        {
            if (layerIdx < 0 || layerIdx >= animator.layerCount) return;
            float target = (layerIdx < manualLayerWeights.Length && manualLayerWeights[layerIdx] >= 0f)
                ? manualLayerWeights[layerIdx]
                : autoTarget;

            float cur = animator.GetLayerWeight(layerIdx);
            float next = Mathf.MoveTowards(cur, target, dt * layerBlendSpeed);
            animator.SetLayerWeight(layerIdx, next);
        }

        public void SetManualLayerWeight(int layerIndex, float weight)
        {
            if (layerIndex < 0 || layerIndex >= manualLayerWeights.Length) return;
            manualLayerWeights[layerIndex] = weight;
            if (animator != null && layerIndex < animator.layerCount && weight >= 0f)
            {
                animator.SetLayerWeight(layerIndex, Mathf.Clamp01(weight));
            }
        }

        public void ClearManualLayerWeights()
        {
            for (int i = 0; i < manualLayerWeights.Length; i++) manualLayerWeights[i] = -1f;
        }

        public void SetFootIKEnabled(bool enabled) => enableFootIK = enabled;

        public void SetRightHandCustomItemHeld(bool held)
        {
            rightHandHoldingCustomItem = held;
        }

        public void SetLeftHandFlashlightHeld(bool held)
        {
            leftHandHoldingFlashlight = held;
        }

        public void SetRightHandAimIK(Vector3 worldPos, Quaternion worldRot, float weight)
        {
            rightHandIkTargetPos = worldPos;
            rightHandIkTargetRot = worldRot;
            dynamicRightHandIkWeight = Mathf.Clamp01(weight);
        }

        public void SetLeftHandAimIK(Vector3 worldPos, Quaternion worldRot, float weight)
        {
            leftHandAimIkPos = worldPos;
            leftHandAimIkRot = worldRot;
            leftHandAimIkWeight = Mathf.Clamp01(weight);
        }

        public void SetLeftHandInteractionIK(Transform target, float weight)
        {
            leftHandInteractTarget = target;
            dynamicLeftHandIkWeight = Mathf.Clamp01(weight);
            if (weight > 0.01f) leftArmTimer = Mathf.Max(leftArmTimer, 0.25f);
        }

        public void ClearLeftHandInteractTarget()
        {
            leftHandInteractTarget = null;
            dynamicLeftHandIkWeight = 0f;
        }

        public void UpdateLocomotionParameters(float speed, float strafe, float moveMagnitude, float speedMultiplier, bool isCrouching, bool isGrounded, bool isExhausted)
        {
            if (animator == null || isIsolatedPreview) return;
            isGroundedCached = isGrounded;
            float clampedMag = Mathf.Clamp01(moveMagnitude);
            animator.SetFloat(HashSpeed, speed);
            animator.SetFloat(HashStrafe, strafe);
            animator.SetFloat(HashMoveMag, clampedMag);
            animator.SetBool(HashIsMoving, clampedMag > 0.08f);
            animator.SetFloat(HashLocomotionMult, Mathf.Clamp(speedMultiplier, 0.5f, 1.8f));
            animator.SetBool(HashIsCrouching, isCrouching);
            animator.SetBool(HashIsGrounded, isGrounded);
            animator.SetBool(HashIsExhausted, isExhausted);
            animator.SetBool(HashFlashlightHeld, flashlightEquipped);
        }

        public void SetFlashlightEquipped(bool equipped, bool aiming = false)
        {
            flashlightEquipped = equipped;
            if (animator != null)
            {
                animator.SetBool(HashFlashlightHeld, equipped);
                animator.SetBool(HashFlashlightAim, aiming);
            }
        }

        public void SetFearLevel(float fear01)
        {
            fearLevel = Mathf.Clamp01(fear01);
            if (animator != null) animator.SetFloat(HashFearLevel, fearLevel);
        }

        public void SetLookTarget(Transform target) => lookTargetOverride = target;

        public void TriggerTurnInPlace(int directionSign)
        {
            if (animator == null || isIsolatedPreview || IsFullBodyOverrideActive) return;
            animator.SetTrigger(directionSign < 0 ? HashTurnLeft : HashTurnRight);
        }

        public void TriggerStartle(float duration = 1.3f)
        {
            fullOverrideTimer = Mathf.Max(0.4f, duration);
            if (animator != null) animator.SetTrigger(HashStartle);
        }

        public void TriggerWallSupport(Transform wallPoint = null)
        {
            if (wallPoint != null) leftHandInteractTarget = wallPoint;
            leftArmTimer = 2.3f;
            if (animator != null) animator.SetTrigger(HashWallSupport);
        }

        public void TriggerLookRight(float duration = 0.8f)
        {
            headLookTimer = Mathf.Max(0.4f, duration);
            if (animator != null) animator.SetTrigger(HashLookRight);
        }

        public void TriggerLookLeft(float duration = 0.8f)
        {
            headLookTimer = Mathf.Max(0.4f, duration);
            if (animator != null) animator.SetTrigger(HashLookLeft);
        }

        public void TriggerLookUp(float duration = 0.8f)
        {
            headLookTimer = Mathf.Max(0.4f, duration);
            if (animator != null) animator.SetTrigger(HashLookUp);
        }

        public void TriggerLookDown(float duration = 0.8f)
        {
            headLookTimer = Mathf.Max(0.4f, duration);
            if (animator != null) animator.SetTrigger(HashLookDown);
        }

        public void TriggerFlashlightRaise()
        {
            flashlightEquipped = true;
            if (animator != null)
            {
                animator.SetBool(HashFlashlightHeld, true);
                animator.SetTrigger(HashFlashlightRaise);
            }
        }

        public void TriggerFlashlightLower()
        {
            if (animator != null) animator.SetTrigger(HashFlashlightLower);
        }

        public void TriggerFlashlightRelease()
        {
            if (animator != null) animator.SetTrigger(HashFlashlightRelease);
        }

        public void TriggerFlashlightPickup(float duration = 2.5f)
        {
            fullOverrideTimer = Mathf.Max(0.8f, duration);
            if (animator != null) animator.SetTrigger(HashFlashlightPickup);
        }

        public void TriggerDoorInteract(Transform doorHandle = null)
        {
            if (doorHandle != null) leftHandInteractTarget = doorHandle;
            leftArmTimer = 2.0f;
            if (animator != null)
            {
                animator.SetTrigger(HashDoorOpen);
                animator.SetTrigger(HashInteract);
            }
        }

        public void TriggerItemPickup(Transform itemTarget = null)
        {
            if (itemTarget != null) leftHandInteractTarget = itemTarget;
            leftArmTimer = 1.2f;
            if (animator != null) animator.SetTrigger(HashPickUp);
        }

        public void TriggerImpactFlinch()
        {
            if (animator != null) animator.SetTrigger(HashImpactFlinch);
        }

        public void TriggerStumble(float duration = 1.35f)
        {
            fullOverrideTimer = Mathf.Max(0.5f, duration);
            if (animator != null) animator.SetTrigger(HashStumble);
        }

        public void TriggerFall(float duration = 1.75f)
        {
            fullOverrideTimer = Mathf.Max(0.5f, duration);
            if (animator != null) animator.SetTrigger(HashFall);
        }

        public void TriggerGetUp(float duration = 3.0f)
        {
            fullOverrideTimer = Mathf.Max(0.5f, duration);
            if (animator != null) animator.SetTrigger(HashGetUp);
        }

        public void SetCinematicOverride(bool active, PlayableDirector director = null)
        {
            isCinematicOverride = active;
            activeDirector = director;
            if (animator != null) animator.SetBool(HashCinematicActive, active);
            if (director != null)
            {
                if (active) director.Play();
                else director.Stop();
            }
        }

        public void ResetAnimationState()
        {
            StopIsolatedPreview();
            ClearManualLayerWeights();
            leftArmTimer = 0f;
            headLookTimer = 0f;
            fullOverrideTimer = 0f;
            isCinematicOverride = false;
            fearLevel = 0f;
            ResetSoleContacts();
            if (animator != null)
            {
                // Rebind alone leaves the one-shot triggers latched, so a rig released from a
                // fall could replay the fall on the next evaluation. Clear them first.
                animator.ResetTrigger(HashFall);
                animator.ResetTrigger(HashGetUp);
                animator.ResetTrigger(HashStumble);
                animator.ResetTrigger(HashStartle);
                animator.ResetTrigger(HashImpactFlinch);
                animator.ResetTrigger(HashDoorOpen);
                animator.ResetTrigger(HashPickUp);
                animator.ResetTrigger(HashInteract);
                animator.SetBool(HashCinematicActive, false);
                animator.Rebind();
                animator.Update(0f);
            }
        }

        #region Isolated Animation Preview (PlayableGraph)
        public void StartIsolatedPreview(AnimationClip clip, bool loop)
        {
            InitializeIfNeeded();
            if (animator == null || clip == null) return;

            StopIsolatedPreview();

            currentPreviewClip = clip;
            previewLoop = loop;
            previewPlaying = true;
            isIsolatedPreview = true;

            previewGraph = PlayableGraph.Create("TLB_IsolatedPreview");
            previewGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(previewGraph, "PreviewOutput", animator);
            previewClipPlayable = AnimationClipPlayable.Create(previewGraph, clip);
            previewClipPlayable.SetApplyFootIK(true);
            previewClipPlayable.SetApplyPlayableIK(false);
            output.SetSourcePlayable(previewClipPlayable);
            previewGraph.Play();
            previewClipPlayable.SetTime(0.0);
            previewGraph.Evaluate(0f);
        }

        public void StepIsolatedPreview(float dt)
        {
            if (!isIsolatedPreview || !previewGraph.IsValid() || currentPreviewClip == null) return;
            float dur = Mathf.Max(0.01f, currentPreviewClip.length);

            if (previewPlaying)
            {
                double nextTime = previewClipPlayable.GetTime() + dt * previewSpeed;
                if (nextTime >= dur)
                {
                    if (previewLoop) nextTime %= dur;
                    else
                    {
                        nextTime = dur;
                        previewPlaying = false;
                    }
                }
                previewClipPlayable.SetTime(nextTime);
            }
            previewGraph.Evaluate(0f);
        }

        public void SetPreviewPlaying(bool playing) => previewPlaying = playing;
        public void SetPreviewLoop(bool loop) => previewLoop = loop;
        public void SetPreviewSpeed(float speed) => previewSpeed = Mathf.Clamp(speed, 0.25f, 2.0f);

        public float GetPreviewNormalizedTime()
        {
            if (!isIsolatedPreview || !previewGraph.IsValid() || currentPreviewClip == null || currentPreviewClip.length <= 0.001f)
                return 0f;
            return Mathf.Clamp01((float)(previewClipPlayable.GetTime() / currentPreviewClip.length));
        }

        public void SetPreviewNormalizedTime(float normalized01)
        {
            if (!isIsolatedPreview || !previewGraph.IsValid() || currentPreviewClip == null) return;
            double t = Mathf.Clamp01(normalized01) * currentPreviewClip.length;
            previewClipPlayable.SetTime(t);
            previewGraph.Evaluate(0f);
        }

        public void StopIsolatedPreview()
        {
            if (previewGraph.IsValid())
            {
                previewGraph.Destroy();
            }
            isIsolatedPreview = false;
            previewPlaying = false;
            currentPreviewClip = null;
        }
        #endregion

        private void OnAnimatorIK(int layerIndex)
        {
            if (animator == null || !animator.isHuman || isIsolatedPreview) return;

            if (layerIndex == 0 && lowReach > 0f && !IsFullBodyOverrideActive)
            {
                Transform actor = transform.root;
                animator.bodyPosition += actor.forward * (0.16f * lowReach) - Vector3.up * (0.31f * lowReach);
                animator.bodyRotation = Quaternion.AngleAxis(29f * lowReach, actor.right) * animator.bodyRotation;
            }

            // Layer 0: Foot IK (yalnızca yerdeyken ve tam gövde override yokken)
            if (layerIndex == 0)
            {
                if (enableFootIK && isGroundedCached && !IsFullBodyOverrideActive)
                {
                    ApplyFootIK(AvatarIKGoal.LeftFoot);
                    ApplyFootIK(AvatarIKGoal.RightFoot);
                }
                else
                {
                    ResetSoleContacts();
                    animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0f);
                    animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0f);
                    animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0f);
                    animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0f);
                }
            }

            if (IsFullBodyOverrideActive) return;

            // Layer 4: Head_Look -> Kamera veya hedef takibi
            if (layerIndex == idxHeadLook && lookTargetOverride != null)
            {
                animator.SetLookAtWeight(headLookAtWeight, 0.1f, 0.7f, 0.9f, 0.5f);
                animator.SetLookAtPosition(lookTargetOverride.position);
            }

            if (layerIndex == idxRightArm && rightContact.weight > 0.01f)
            {
                if (!HasArmChain(rightCalibration)) ApplyWrist(rightContact, true);
                return;
            }
            if (layerIndex == idxLeftArm && leftContact.weight > 0.01f)
            {
                if (!HasArmChain(leftCalibration)) ApplyWrist(leftContact, false);
                return;
            }

            // Layer 2: RightArm_Flashlight -> Dinamik fener nişan alma veya sağ el özel nesne (Feştek / şalter) IK'sı
            if (layerIndex == idxRightArm && (flashlightEquipped || rightHandHoldingCustomItem || dynamicRightHandIkWeight > 0.01f))
            {
                float w = Mathf.Max(rightHandIkWeight, dynamicRightHandIkWeight);
                if (w > 0.01f)
                {
                    animator.SetIKPositionWeight(AvatarIKGoal.RightHand, w);
                    animator.SetIKPosition(AvatarIKGoal.RightHand, rightHandIkTargetPos);
                    animator.SetIKRotationWeight(AvatarIKGoal.RightHand, flashlightEquipped ? w : w * 0.72f);
                    var rightAnchor = transform.root;
                    SetStableElbowHint(AvatarIKHint.RightElbow, true, rightHandIkTargetPos,
                        rightAnchor.TransformPoint(new Vector3(0.43f, animator.GetBool(HashIsCrouching) ? 0.77f : 1.02f, 0.14f)), w * 0.78f);
                    animator.SetIKRotation(AvatarIKGoal.RightHand, rightHandIkTargetRot);
                }
            }

            // Layer 3: LeftArm_Interaction -> Çevresel etkileşim (kapı/duvar) veya sol ele aktarılmış el feneri IK'sı
            if (layerIndex == idxLeftArm)
            {
                if (leftHandInteractTarget != null)
                {
                    float w = dynamicLeftHandIkWeight > 0.01f
                        ? dynamicLeftHandIkWeight
                        : (leftArmTimer > 0f ? Mathf.Clamp01(leftArmTimer * 2f) * 0.70f : 0f);
                    if (w > 0.01f)
                    {
                        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, w);
                        animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandInteractTarget.position);
                        animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, IsPosingFestek ? w : w * 0.55f);
                        animator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandInteractTarget.rotation);
                    }
                }
                else if (IsHoldingFestek)
                {
                    var actor = transform.root;
                    bool crouched = animator.GetBool(HashIsCrouching);
                    GetFestekCarryPose(out Vector3 carry, out Quaternion itemRotation);
                    if (HasArmChain(leftCalibration))
                        carry = BodyClearance.Sweep(leftCalibration.upperArm.position, carry, .070f, actor, armClearanceHits);
                    animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0.92f);
                    SetStableElbowHint(AvatarIKHint.LeftElbow, false, carry,
                        actor.TransformPoint(new Vector3(-0.43f, crouched ? 0.72f : 1.0f, 0.12f)), 0.78f);
                    if (LeftHandFestekSocket != null)
                    {
                        Transform leftWrist = LeftHandFestekSocket.parent;
                        Quaternion wristRotation = itemRotation * Quaternion.Inverse(LeftHandFestekSocket.localRotation);
                        Vector3 fromWrist = Quaternion.Inverse(leftWrist.rotation) * (LeftHandFestekSocket.position - leftWrist.position);
                        animator.SetIKPosition(AvatarIKGoal.LeftHand, carry - wristRotation * fromWrist);
                        animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0.88f);
                        animator.SetIKRotation(AvatarIKGoal.LeftHand, wristRotation);
                    }
                    else animator.SetIKPosition(AvatarIKGoal.LeftHand, carry);
                }
                else if (IsHoldingElectricCard && leftCalibration != null)
                {
                    var actor = transform.root;
                    bool crouched = animator.GetBool(HashIsCrouching);
                    Vector3 position = actor.TransformPoint(new Vector3(-.255f, crouched ? .98f : 1.25f, .405f));
                    Quaternion card = Quaternion.LookRotation(actor.forward + actor.up * .24f, actor.up);
                    Quaternion wrist = card * Quaternion.Inverse(CardMountRotation);
                    position -= wrist * CardCentre(leftCalibration);
                    if (leftCalibration.upperArm != null)
                        position = BodyClearance.Sweep(leftCalibration.upperArm.position, position, .057f, actor, armClearanceHits);
                    animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, .87f);
                    animator.SetIKPosition(AvatarIKGoal.LeftHand, position);
                    animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, .81f);
                    animator.SetIKRotation(AvatarIKGoal.LeftHand, wrist);
                    SetStableElbowHint(AvatarIKHint.LeftElbow, false, position,
                        actor.TransformPoint(new Vector3(-.43f, crouched ? .73f : .97f, .10f)), .73f);
                }
                else if (leftHandAimIkWeight > 0.01f)
                {
                    animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, leftHandAimIkWeight);
                    animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandAimIkPos);
                    animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, leftHandAimIkWeight);
                    animator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandAimIkRot);
                }
            }
        }

        private void ResetSoleContacts()
        {
            for (int i = 0; i < 2; i++)
            {
                soleCorrection[i] = soleWeights[i] = 0f;
                soleNormals[i] = Vector3.up;
            }
        }

        private void ApplyFootIK(AvatarIKGoal footGoal)
        {
            Vector3 footPos = animator.GetIKPosition(footGoal);
            Transform actor = transform.root;
            float side = footGoal == AvatarIKGoal.LeftFoot ? -.10f : .10f;
            Vector3 centre = new Vector3(actor.position.x, Mathf.Max(footPos.y, actor.position.y + .105f), actor.position.z) +
                actor.right * side;
            Vector3 toeSweep = BodyClearance.Sweep(centre, new Vector3(footPos.x, centre.y, footPos.z),
                .073f, actor, armClearanceHits);
            bool footBlocked = Vector2.Distance(new Vector2(footPos.x, footPos.z), new Vector2(toeSweep.x, toeSweep.z)) > .02f;
            if (footBlocked) footPos = new Vector3(toeSweep.x, footPos.y, toeSweep.z);
            Vector3 rayOrigin = footPos + Vector3.up * footRayHeight;

            int count = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, footGroundHits,
                footRayHeight + footRayDistance, groundLayers, QueryTriggerInteraction.Ignore);
            int index = footGoal == AvatarIKGoal.LeftFoot ? 0 : 1;
            float nearest = float.PositiveInfinity;
            RaycastHit ground = default;
            for (int i = 0; i < count; i++)
            {
                var hit = footGroundHits[i];
                if (hit.collider == null || hit.transform.IsChildOf(actor) || hit.normal.y < .6f ||
                    hit.distance >= nearest) continue;
                ground = hit;
                nearest = hit.distance;
            }

            float weight = 0f;
            float correction = 0f;
            Vector3 normal = Vector3.up;
            if (ground.collider != null)
            {
                float error = ground.point.y + footSoleOffset - footPos.y;
                // Reject high ledges above the shin and gaps below a lifted swing foot.
                if (error > -.12f && error < .24f)
                {
                    weight = Mathf.SmoothStep(0f, .88f, Mathf.InverseLerp(-.12f, -.025f, error));
                    correction = Mathf.Max(error, animator.GetBool(HashIsMoving) ? 0f : -.025f);
                    normal = ground.normal;
                }
            }

            float blend = 1f - Mathf.Exp(-Time.deltaTime * 25f);
            soleCorrection[index] = Mathf.Lerp(soleCorrection[index], correction, blend);
            soleNormals[index] = Vector3.Slerp(soleNormals[index], normal, blend);
            // Fade planted-foot influence through contact changes. Immediate
            // collision protection remains independent from the ground weight.
            soleWeights[index] = Mathf.Lerp(soleWeights[index], weight, blend);
            animator.SetIKPositionWeight(footGoal, footBlocked ? .9f : soleWeights[index]);
            animator.SetIKRotationWeight(footGoal, soleWeights[index] * .7f);
            if (soleWeights[index] > .001f || footBlocked)
            {
                animator.SetIKPosition(footGoal, footPos + Vector3.up * soleCorrection[index]);
                var tilt = Quaternion.FromToRotation(Vector3.up, soleNormals[index]);
                animator.SetIKRotation(footGoal, tilt * animator.GetIKRotation(footGoal));
            }
        }

        #region Unity Animation Event Callbacks
        public void AnimEvent_Footstep() => OnFootstepEvent?.Invoke();
        public void AnimEvent_FlashlightGrip() => OnFlashlightGripEvent?.Invoke();
        public void AnimEvent_FlashlightRelease() => OnFlashlightReleaseEvent?.Invoke();
        public void AnimEvent_DoorInteract() => OnDoorInteractEvent?.Invoke();
        public void AnimEvent_DoorRelease() => OnDoorReleaseEvent?.Invoke();
        public void AnimEvent_Pickup() => OnPickupEvent?.Invoke();
        public void AnimEvent_FallImpact() => OnFallImpactEvent?.Invoke();
        #endregion
    }
}
