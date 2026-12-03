using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using TheLastBell.Player;
using TheLastBell.UI;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace TheLastBell.Cinematics
{
    [DefaultExecutionOrder(90)]
    public sealed class ClassroomChase : MonoBehaviour
    {
        private enum Stage { Waiting, Reveal, LeavingRoom, Pursuit, Locker, Captured, Cleared }
        private enum SearchBeat { Approach, Inspect, Turn, Depart }
        [SerializeField] private TifasCrawl robot;
        [SerializeField] private Transform encounter, ventPanel, ventGrip, jamb, locker, lockerHinge, lockerExit, checkpoint;
        [SerializeField] private Transform[] crawlRoute;
        [SerializeField] private DoorInteractable ambushDoor;
        [SerializeField] private DoorInteractable[] roomDoors;
        [SerializeField] private AnimationClip retreat, fall, rise;
        [SerializeField] private AudioSource effects, score;
        [SerializeField] private AudioClip grate, voice, roar, impact, cabinetLanding, kickContact, kickRecoil;
        [SerializeField] private ChapterObjectiveManager objective;
        private Stage stage;
        private FirstPersonController actor;
        private CameraModeController cameraOwner;
        private ProtagonistAnimationController animation;
        private CharacterController capsule;
        private PlayerInteractor interactor;
        private InteractionFocus focus;
        private PlayableGraph graph;
        private AnimationClipPlayable pose;
        private Vector3 robotPosition;
        private Vector3 robotHeading;
        private float travelTime;
        private int routeIndex;
        private float lockerTime;
        private float effort;
        private float decisionTime;
        private Vector3 destination;
        [SerializeField] private Transform lockerSearchMark;
        [SerializeField] private AudioSource lockerFoley;
        [SerializeField] private AudioClip lockerBreath, lockerCloth;
        private SearchBeat searchBeat;
        private float searchAge;
        private AudioLowPassFilter outsideFilter, musicFilter;
        private float scoreGain;
        private float muffle;
        private CameraViewMode previousMode;
        private Renderer[] playerSkin;
        private bool[] initialSkinFlags;
        private bool skinSuppressed;
        private bool closeShotActive;
        private Animator posedAnimator;
        private bool animationEvents;
        private Transform kickThigh, kickShin, kickFoot, kickToes;
        [SerializeField] private SkinnedMeshRenderer kickShoe, kickTrouser;
        private bool showKick;
        private FlashlightController sequenceTorch;
        private bool revealTorch, lockerAfterChase;
        private bool captureTorch;
        private Vector3 captureOpening, captureOutward;
        private float captureMouthBlend;
        private Vector3 activeLockerSearch;
        private float lockerDeparture;
        private Vector3 kickBack;
        private Vector3 kickImpactAt;
        private float kickTime;
        private GameObject lockerOverlay;
        private Button leaveButton;
        private readonly RaycastHit[] viewHits = new RaycastHit[8];
        public const float LockerWaitSeconds = 18f;
        private const float LockerEyeHeight = .997f;
        public const float VentRevealSeconds = 6.65f;
        public const float HatchClearTime = 1.49f;
        public const float VentDropStart = 1.24f;
        public const float VentLandingTime = 2.13f;
        public const float HatchParkedAngle = 107f;
        private Quaternion ventRest;
        private bool ventRestCaptured;
        private GameObject blackout;
        private bool priorInteractor;
        private bool priorCapsule;
        private bool hidden;
        private bool lockerSettled;
        private bool lockerTest;
        private bool pursuitTest;
        private readonly RaycastHit[] crawlHits = new RaycastHit[16];
        private Transform testLocker, testLockerHinge, testLockerExit;
        private bool IsNearLocker => testLockerExit != null &&
            Planar(actor.transform.position - testLockerExit.position).sqrMagnitude < .82f * .82f;
        public bool OwnsObjective => stage != Stage.Waiting;
        public bool IsConfigured => robot != null && robot.IsConfigured && crawlRoute?.Length >= 5 &&
            checkpoint != null && locker != null && ventGrip != null && roomDoors?.Length == 13 &&
            roar != null && retreat != null && fall != null && rise != null &&
            cabinetLanding != null && kickContact != null && kickRecoil != null && score != null && score.clip != null &&
            lockerSearchMark != null && lockerFoley != null && lockerBreath != null && lockerCloth != null;
        public int AuthoredTrackPoints => crawlRoute?.Length ?? 0;
        public bool HasSingleKickShoe => kickShoe != null && kickShoe.sharedMesh != null &&
            kickTrouser != null && kickTrouser.sharedMesh != null;

        public void ConfigureKickLeg(SkinnedMeshRenderer shoe, SkinnedMeshRenderer trouser)
        {
            kickShoe = shoe;
            kickTrouser = trouser;
        }

        public void Configure(TifasCrawl mascot, Transform presence, Transform grille, Transform grilleGrip, Transform frame, Transform inside,
            Transform hinge, Transform outside, Transform retry, Transform[] route, DoorInteractable door, DoorInteractable[] doors,
            AnimationClip stepBack, AnimationClip collapse, AnimationClip stand, AudioSource sound, AudioSource music, AudioClip ventSound,
            AudioClip scare, AudioClip alarmRoar, AudioClip landing, AudioClip robotLanding, AudioClip heelImpact,
            AudioClip knockedBack, ChapterObjectiveManager objectives)
        {
            robot = mascot; encounter = presence; ventPanel = grille; ventGrip = grilleGrip; jamb = frame; locker = inside; lockerHinge = hinge;
            lockerExit = outside; checkpoint = retry; crawlRoute = route; ambushDoor = door; roomDoors = doors; retreat = stepBack; fall = collapse; rise = stand;
            effects = sound; score = music; grate = ventSound; voice = scare; roar = alarmRoar; impact = landing; cabinetLanding = robotLanding;
            kickContact = heelImpact; kickRecoil = knockedBack; objective = objectives;
        }

        public void ConfigureLockerSearch(Transform at, AudioSource foley, AudioClip breath, AudioClip cloth)
        {
            lockerSearchMark = at;
            lockerFoley = foley;
            lockerBreath = breath;
            lockerCloth = cloth;
        }

        private void Awake()
        {
            testLocker = locker;
            testLockerHinge = lockerHinge;
            testLockerExit = lockerExit;
            CaptureVentRest();
            outsideFilter = effects != null ? effects.GetComponent<AudioLowPassFilter>() : null;
            musicFilter = score != null ? score.GetComponent<AudioLowPassFilter>() : null;
            scoreGain = score != null ? score.volume : 1f;
            if (HattesProgress.Has(ClassroomRoute.Finished)) stage = Stage.Cleared;
        }

        private void CaptureVentRest()
        {
            if (ventRestCaptured) return;
            ventRest = ventPanel.localRotation;
            ventRestCaptured = true;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            UpdateLockerAudio(Time.deltaTime);
            if (actor == null)
            {
                actor = FindFirstObjectByType<FirstPersonController>();
                if (actor == null) return;
                actor.TryGetComponent(out capsule);
                actor.TryGetComponent(out interactor);
                actor.TryGetComponent(out cameraOwner);
                animation = actor.GetComponentInChildren<ProtagonistAnimationController>();
                var rig = animation != null ? animation.AnimatorComponent : null;
                if (rig != null && rig.isHuman)
                {
                    kickThigh = rig.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                    kickShin = rig.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                    kickFoot = rig.GetBoneTransform(HumanBodyBones.RightFoot);
                    kickToes = rig.GetBoneTransform(HumanBodyBones.RightToes);
                }
            }

            if (lockerTest && IsNearLocker && actor.AllowMovement)
            {
                lockerTest = false;
                robot.gameObject.SetActive(true);
                robotPosition = crawlRoute[3].position;
                robotHeading = Heading(3);
                routeIndex = 3;
                travelTime = 0f;
                robot.ResetStride();
                score?.Play();
                BeginLocker(testLocker, testLockerHinge, testLockerExit);
                return;
            }
            if (stage == Stage.Cleared) return;
            Vector3 inRoom = encounter.parent.InverseTransformPoint(actor.transform.position);
            bool crossedDoorway = inRoom.z >= .86f && inRoom.z <= 5.3f &&
                Mathf.Abs(inRoom.x) < 2.93f && Mathf.Abs(inRoom.y) < 1.25f;
            if (stage == Stage.Waiting && crossedDoorway &&
                (pursuitTest || HattesProgress.Has(ClassroomRoute.CardUsed)))
            {
                focus = InteractionFocus.Begin(actor.gameObject, encounter, this, steerGaze: false);
                if (focus != null)
                {
                    pursuitTest = false;
                    StartCoroutine(Ambush());
                }
                return;
            }
            if (stage != Stage.LeavingRoom && stage != Stage.Pursuit && stage != Stage.Locker) return;

            if (!hidden || !lockerAfterChase) AdvanceRobot();
            if (stage == Stage.Locker)
            {
                if (lockerSettled) lockerTime += Time.deltaTime;
                bool canLeave = lockerAfterChase ? lockerSettled && lockerTime >= .75f :
                    LockerExitAvailable(lockerTime, lockerSettled, searchBeat == SearchBeat.Depart ?
                        transform.parent.InverseTransformVector(robotPosition - lockerExit.position).z * lockerDeparture : 0f);
                if (leaveButton == null && canLeave)
                {
                    score?.Stop();
                    ShowLockerExit();
                }
                if (leaveButton != null)
                {
                    leaveButton.interactable = lockerSettled && !(MobileControlsUI.Instance?.IsPaused ?? false);
                    if (Input.GetKeyDown(KeyCode.E)) RequestLockerExit();
                }
                return;
            }
            if (stage == Stage.Pursuit && travelTime > 1.3f && Mathf.Abs(actor.transform.position.y - robotPosition.y) < 1.3f &&
                Planar(actor.transform.position - robotPosition).sqrMagnitude < 1.43f * 1.43f &&
                InteractionApproach.ClearTargetLine(actor.transform.position + Vector3.up * .48f,
                    robotPosition + Vector3.up * .52f, actor.transform, robot.transform, null, out _))
                StartCoroutine(Capture());
        }

        private void LateUpdate()
        {
            if (showKick) ComposeKick();
            if (actor != null)
            {
                if (sequenceTorch == null) sequenceTorch = actor.GetComponentInChildren<FlashlightController>(true);
                if (sequenceTorch != null)
                {
                    if (hidden)
                        sequenceTorch.AimForSequence(null, locker.position + Vector3.up * .984f + locker.forward * .10f, locker.forward);
                    else if (captureTorch)
                        sequenceTorch.AimForCapture(robot.Face, captureOpening, captureOutward, captureMouthBlend);
                    else if (revealTorch)
                        sequenceTorch.AimForSequence(robot.Face, Vector3.zero, Vector3.zero);
                    else sequenceTorch.ClearSequenceAim();
                }
            }
            if (lockerOverlay != null)
                lockerOverlay.SetActive(Time.timeScale > 0f && !(MobileControlsUI.Instance?.IsPaused ?? false));
            if (!hidden || !lockerSettled || actor == null) return;
            Vector3 eye = locker.position + Vector3.up * LockerEyeHeight + locker.forward * .16f;
            Quaternion look = Quaternion.Euler(actor.DesiredLookPitch, actor.DesiredLookYaw, 0f);
            cameraOwner?.SetFinaleEyePose(eye, look);
        }

        private IEnumerator Ambush()
        {
            stage = Stage.Reveal;
            revealTorch = true;
            objective.SetFinaleObjective("Havalandırmaya bak.");
            ambushDoor.RequestClassroomChaseOpening();
            BeginCloseShot();
            robot.gameObject.SetActive(true);
            robot.ResetStride();
            robotPosition = crawlRoute[0].position;
            robotHeading = Heading(0);
            Vector3 opening = ventGrip.position;
            Vector3 floor = robotPosition;
            Vector3 originalEye = StartingEye();
            float advanced = 0f;
            for (float t = 0; t < VentRevealSeconds; t += Time.deltaTime)
            {
                if (t < .22f && t + Time.deltaTime >= .22f) Tone(grate, .81f);
                float drop = Mathf.Pow(Mathf.InverseLerp(VentDropStart, VentLandingTime, t), 1.68f);
                float land = Ease(t, VentLandingTime, 2.78f);
                float lookUp = Ease(t, 2.82f, 5.84f);
                Vector3 basePosition = floor + robotHeading * (.18f * drop);
                float height = Mathf.Lerp(4.12f, 0f, drop);
                float tilt = Mathf.Lerp(92f, 89f, drop) - 5f * land + 1.4f * Mathf.Sin(land * 10f) * (1f - land);
                float headPitch = Mathf.Lerp(Mathf.Lerp(0f, 6f, drop), -61f, lookUp);
                float ductGlance = -22f * (1f - Ease(t, HatchClearTime, VentLandingTime-.21f));
                float gaze = Vector3.SignedAngle(robotHeading, Planar(actor.transform.position - floor), Vector3.up);
                float creep = Ease(t, .19f, 1.12f);
                Vector3 palmA = Vector3.Lerp(opening + Vector3.up * .29f - robotHeading * .10f, opening, creep);
                Vector3 leadingPalm = Palm(basePosition, .51f, Mathf.Lerp(.43f, .86f, drop), height + .092f);
                palmA = Vector3.Lerp(palmA, leadingPalm, Ease(t, 1.08f, VentDropStart+.25f));
                Vector3 palmB = Vector3.Lerp(Palm(basePosition, -.53f, -.20f, 4.28f),
                    Palm(basePosition, -.53f, .71f, .092f), drop);
                ventPanel.localRotation = ventRest * Quaternion.Euler(0f, 0f, HatchAngle(t));
                robot.Perform(basePosition, robotHeading, height, tilt, headPitch,
                    ductGlance + Mathf.Clamp(gaze, -28f, 28f) * lookUp, 1.5f + 5f * lookUp,
                    palmA, palmB, Mathf.Lerp(.78f * creep, .34f, drop), braceA: t < 1.08f);
                if (t < VentLandingTime && t + Time.deltaTime >= VentLandingTime) Tone(cabinetLanding, .97f);
                if (t >= .98f && t < 2.22f)
                {
                    if (!graph.IsValid()) StartPose(retreat);
                    Sample(Mathf.InverseLerp(.98f, 2.22f, t));
                }
                else if (graph.IsValid()) ReleasePose();

                float step = .35f * Ease(t, .98f, 2.22f);
                actor.MoveForInteraction(robotHeading * (step - advanced), Time.deltaTime);
                advanced = step;
                Vector3 eye = Vector3.Lerp(originalEye, Eye(1.54f), Ease(t, 0, .75f));
                Vector3 watched = Vector3.Lerp(opening, robot.Face.position, Ease(t, VentDropStart, VentLandingTime-.16f));
                Look(eye, watched);
                yield return null;
            }

            ventPanel.localRotation = ventRest * Quaternion.Euler(0f, 0f, HatchParkedAngle);
            robotPosition = floor + robotHeading * .18f;
            Vector3 back = Planar(actor.transform.position - floor).normalized;
            if (back.sqrMagnitude < .1f) back = robotHeading;
            actor.SetStoryPosition(actor.transform.position, Quaternion.LookRotation(back, Vector3.up));
            yield return FallAndKick(back);
            yield return RiseAndTurn(back);
            FinishCloseShot(blendBack: true);
            travelTime = 0f;
            float roomDepth = encounter.parent.InverseTransformPoint(robotPosition).z;
            routeIndex = roomDepth <= .14f ? 2 : roomDepth <= 1.23f ? 1 : 0;
            effort = 0f;
            robot.ResetStride();
            stage = Stage.LeavingRoom;
            if (score != null && !score.isPlaying) score.Play();
            objective.SetFinaleObjective("Koş! İşaretli öğrenci dolabına saklan.");
        }

        public static float HatchAngle(float seconds) =>
            HatchParkedAngle * Ease(seconds, .80f, HatchClearTime);

        private IEnumerator FallAndKick(Vector3 back)
        {
            Vector3 lungeStart = robotPosition;
            robotHeading = back;
            StartPose(fall);
            float displaced = 0f;
            Tone(voice, .55f);
            if (score != null && !score.isPlaying) score.Play();
            for (float t = 0f; t < 1.16f; t += Time.deltaTime)
            {
                float push = Ease(t, .02f, .57f);
                float down = Ease(t, .25f, .96f);
                float recoil = .62f * Ease(t, .31f, .89f);
                actor.MoveForInteraction(back * (recoil - displaced), Time.deltaTime);
                displaced = recoil;
                Vector3 near = actor.transform.position - back * 1.93f;
                near.y = lungeStart.y;
                robotPosition += SweepCabinet(Vector3.Lerp(lungeStart, near, push) - robotPosition);
                float arc = Mathf.Sin(push * Mathf.PI);
                robot.Perform(robotPosition, robotHeading, .075f * arc, 85f - 6f * arc, -49f, 0f, 10f + 19f * arc,
                    Palm(robotPosition,.43f,.73f + .19f * arc,.09f + .33f * arc),
                    Palm(robotPosition,-.49f,.67f,.09f), .53f);
                Sample(down);
                RollHips(Ease(t, .48f, .99f));
                if (t < .92f && t + Time.deltaTime >= .92f) Tone(impact, .82f);
                LowEye(back, down, 12f * down);
                yield return null;
            }

            // Wind the knee, drive the sole into the muzzle, and follow through as Tıfas loses the front support.
            SetCloseShotSkin(true);
            if (kickShoe != null) kickShoe.enabled = true;
            if (kickTrouser != null) kickTrouser.enabled = true;
            showKick = true;
            kickBack = back;
            // The face and jaw bones sit inside the shell. The sole stops at the outside of the muzzle.
            kickImpactAt = Vector3.Lerp(robot.Face.position, robot.Mouth, .90f) + back * .29f +
                actor.transform.right * .065f - Vector3.up * .16f;
            Vector3 contactBase = robotPosition;
            bool strikePlayed = false;
            for (float t = 0f; t < 1.28f; t += Time.deltaTime)
            {
                kickTime = t;
                float knocked = Ease(t, .51f, 1.08f);
                float settle = Ease(t, .78f, 1.27f);
                float neckSnap = Ease(t, .51f, .66f) * (1f - Ease(t, .71f, 1.22f));
                Vector3 pushed = contactBase - back * (.59f * knocked);
                robotPosition += SweepCabinet(pushed - robotPosition);
                robot.Perform(robotPosition, robotHeading, 0f, 84f - 7f * knocked * (1f - settle),
                    -48f - 21f * neckSnap + 7f * settle, 15f * neckSnap, 11f + 15f * neckSnap,
                    Palm(robotPosition,.48f,.76f,.09f + .16f * knocked * (1f - settle)),
                    Palm(robotPosition,-.47f,.66f,.10f), .42f, neckKick: neckSnap);

                if (!strikePlayed && t >= .51f)
                {
                    strikePlayed = true;
                    revealTorch = false;
                    sequenceTorch?.ClearSequenceAim();
                    Tone(kickContact, .92f);
                    Tone(kickRecoil, .44f);
                }
                yield return null;
            }
            ClearKick();
        }

        private void ComposeKick()
        {
            Sample(.999f);
            RollHips(1f);
            float windup = Ease(kickTime, .02f, .33f);
            float strike = Ease(kickTime, .31f, .52f);
            float recover = Ease(kickTime, .58f, 1.09f);
            Vector3 hip = kickThigh != null ? kickThigh.position : actor.transform.position;
            Vector3 chamber = hip - kickBack * .54f + actor.transform.right * .24f + Vector3.up * .10f;
            Vector3 heel = Vector3.Lerp(kickFoot != null ? kickFoot.position : hip, chamber, windup);
            heel = Vector3.Lerp(heel, kickImpactAt, strike);
            heel = Vector3.Lerp(heel, chamber - kickBack * .10f - Vector3.up * .10f, recover);
            heel.y = Mathf.Max(heel.y, actor.transform.position.y + .11f);
            PoseKickLeg(heel, kickBack, strike * (1f - recover));

            Vector3 eye = Eye(.48f) + kickBack * .56f - actor.transform.right * .16f;
            Vector3 boot = kickFoot != null ? kickFoot.position + Vector3.up * .065f : heel;
            Vector3 knee = kickShin != null ? kickShin.position : boot;
            Vector3 focusPoint = Vector3.Lerp(robot.Face.position, Vector3.Lerp(knee, boot, .67f), .37f);
            eye = ClipEyeAgainstWorld(eye);
            // Move the shot around the posed thigh and calf, then re-check the wall-constrained eye.
            for (int attempt = 0; attempt < 3 && NearKickLeg(eye, hip, knee, boot); attempt++)
                eye = ClipEyeAgainstWorld(eye + Vector3.up * .09f - actor.transform.right * .07f + kickBack * .09f);
            Quaternion shot = Quaternion.LookRotation(focusPoint - eye, Vector3.up);
            cameraOwner?.SetFinaleEyePose(eye, shot);

            // A skinned renderer's culling bounds contain empty space. Test the posed limb instead.
            Vector3 nearPlane = eye + shot * Vector3.forward * .067f;
            if (kickTrouser != null) kickTrouser.enabled = !NearKickLeg(nearPlane, hip, knee, boot);
            if (kickShoe != null) kickShoe.enabled = (nearPlane - boot).sqrMagnitude >= .16f * .16f;
        }

        private static bool NearKickLeg(Vector3 eye, Vector3 hip, Vector3 knee, Vector3 boot) =>
            DistanceFromSegmentSquared(eye, hip, knee) < .21f * .21f ||
            DistanceFromSegmentSquared(eye, knee, boot) < .15f * .15f;

        private static float DistanceFromSegmentSquared(Vector3 point, Vector3 start, Vector3 end)
        {
            Vector3 segment = end - start;
            float along = Mathf.Clamp01(Vector3.Dot(point - start, segment) / Mathf.Max(.0001f, segment.sqrMagnitude));
            return (point - (start + segment * along)).sqrMagnitude;
        }

        private void ClearKick()
        {
            showKick = false;
            if (kickShoe != null) kickShoe.enabled = false;
            if (kickTrouser != null) kickTrouser.enabled = false;
        }

        private void LowEye(Vector3 back, float prone, float roll)
        {
            Vector3 eye = Eye(Mathf.Lerp(1.56f, .26f, prone)) + back * (.10f * prone);
            Vector3 target = robot.Face.position + Vector3.up * .04f;
            SetView(eye, Quaternion.LookRotation(target - eye, Vector3.up) * Quaternion.Euler(0, 0, roll));
        }

        private void PoseKickLeg(Vector3 sole, Vector3 back, float pressure)
        {
            if (kickThigh == null || kickShin == null || kickFoot == null) return;
            Vector3 hip = kickThigh.position;
            Vector3 ankleGoal = sole + back * .052f;
            Vector3 offset = ankleGoal - hip;
            float upper = Vector3.Distance(hip, kickShin.position);
            float lower = Vector3.Distance(kickShin.position, kickFoot.position);
            if (offset.sqrMagnitude < .0004f || upper < .04f || lower < .04f) return;
            float reach = Mathf.Clamp(offset.magnitude, Mathf.Abs(upper - lower) + .015f, upper + lower - .012f);
            Vector3 axis = offset.normalized;
            float line = (upper * upper + reach * reach - lower * lower) / (2f * reach);
            Vector3 kneeUp = Vector3.ProjectOnPlane(Vector3.up + actor.transform.right * .30f, axis).normalized;
            Vector3 knee = hip + axis * line + kneeUp * Mathf.Sqrt(Mathf.Max(0, upper * upper - line * line));
            kickThigh.rotation = Quaternion.FromToRotation(kickShin.position - hip, knee - hip) * kickThigh.rotation;
            Vector3 actualKnee = kickShin.position;
            kickShin.rotation = Quaternion.FromToRotation(kickFoot.position - actualKnee, hip + axis * reach - actualKnee) * kickShin.rotation;
            if (kickToes != null)
            {
                Vector3 toes = (kickToes.position - kickFoot.position).normalized;
                Vector3 toesAtImpact = (Vector3.up - back * .14f).normalized;
                kickFoot.rotation = Quaternion.Slerp(kickFoot.rotation,
                    Quaternion.FromToRotation(toes, toesAtImpact) * kickFoot.rotation, pressure * .92f);
            }
        }

        private IEnumerator RiseAndTurn(Vector3 back)
        {
            SetCloseShotSkin(true);
            StartPose(rise);
            Tone(roar, .87f);
            bool alreadyPastDoor = encounter.parent.InverseTransformPoint(actor.transform.position).z <= .05f;
            Vector3 towardDoor = Planar((alreadyPastDoor ? lockerExit.position : crawlRoute[3].position) - actor.transform.position).normalized;
            if (towardDoor.sqrMagnitude < .1f) towardDoor = back;
            Quaternion finish = Quaternion.LookRotation(towardDoor, Vector3.up);
            Quaternion from = actor.transform.rotation;
            for (float t = 0f; t < 1.68f; t += Time.deltaTime)
            {
                float turn = Ease(t, 1.02f, 1.67f);
                actor.transform.rotation = Quaternion.Slerp(from, finish, turn);
                Sample(Mathf.Lerp(.14f, .995f, Ease(t, .04f, 1.40f)));
                RollHips(1f - Ease(t, .05f, .57f));
                float arch = Ease(t, .08f, .66f);
                robot.Perform(robotPosition, robotHeading, 0f, 84f - 3f * arch, -48f - 22f * arch,
                    -9f * arch, 6f + arch * (17f + 4f * Mathf.Sin(t * 18f)),
                    Palm(robotPosition,.49f,.76f,.09f), Palm(robotPosition,-.47f,.69f,.09f), .53f);
                float sitUp = Ease(t, .02f, .69f);
                float riseToFeet = Ease(t, .51f, 1.45f);
                float height = .32f + .44f * sitUp + .81f * riseToFeet;
                Vector3 eye = Eye(height) + back * (.22f * (1f - sitUp)) + actor.transform.forward * (.056f * riseToFeet);
                Quaternion gaze = Quaternion.LookRotation(robot.Face.position - eye, Vector3.up) *
                    Quaternion.Euler(0, 0, 7f * (1f - sitUp));
                SetView(eye, Quaternion.Slerp(gaze, finish, turn));
                yield return null;
            }
            actor.SetStoryPosition(actor.transform.position, finish);
            actor.SetCrouch(false);
        }

        private Vector3 Palm(Vector3 floor, float side, float forward, float height) =>
            floor + Quaternion.LookRotation(robotHeading, Vector3.up) * new Vector3(side, height, forward);

        private static float Ease(float time, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

        private void AdvanceRobot()
        {
            float dt = Time.deltaTime;
            travelTime += dt;
            bool exiting = stage == Stage.LeavingRoom || stage == Stage.Locker && routeIndex < 3;
            bool bracing = exiting && routeIndex is 1 or 2;
            Vector3 goal;
            float speed, scan = 0f;
            if (exiting)
            {
                goal = crawlRoute[Mathf.Min(routeIndex + 1, 3)].position;
                if (routeIndex >= 1) ambushDoor.RequestClassroomChaseOpening();
                if (Planar(goal - robotPosition).sqrMagnitude < .16f * .16f)
                {
                    routeIndex++;
                    if (routeIndex == 1) Tone(grate, .32f);
                    if (routeIndex >= 3 && stage == Stage.LeavingRoom)
                    {
                        stage = Stage.Pursuit;
                        decisionTime = 0;
                    }
                }
                speed = bracing ? 1.42f : 1.73f;
            }
            else if (stage == Stage.Locker)
            {
                if (SearchLocker(dt, out goal, out speed, out scan)) return;
            }
            else
            {
                decisionTime -= dt;
                if (decisionTime <= 0 || Planar(destination - robotPosition).sqrMagnitude < .22f * .22f)
                {
                    decisionTime = .19f;
                    destination = PursuitGoal(actor.transform.position);
                }
                goal = destination;
                speed = Mathf.Lerp(2.22f, 3.90f, Mathf.Clamp01((travelTime - 1.7f) * .32f));
            }

            Vector3 delta = Planar(goal - robotPosition);
            bool moving = delta.sqrMagnitude > .012f;
            float motion = moving ? .87f : .13f;
            effort = Mathf.MoveTowards(effort, motion, dt * 3f);
            if (moving)
            {
                robotHeading = Vector3.RotateTowards(robotHeading, delta.normalized, dt * (bracing ? 3.8f : 5.5f), 0f);
                float push = .83f + .34f * Mathf.Pow(Mathf.Sin(travelTime * 4.76f * Mathf.PI), 2f);
                Vector3 advance = Vector3.ClampMagnitude(delta, speed * push * dt);
                // Avoid translating sideways as the cabinet makes a hard ninety-degree turn out of a room.
                float aligned = Vector3.Dot(advance.normalized, robotHeading);
                float requiredAlignment = bracing ? .997f : .45f;
                if (aligned > requiredAlignment) robotPosition += SweepCabinet(advance * Mathf.Clamp01(aligned));
            }

            Vector3? grip = null;
            if (bracing && Planar(jamb.position - robotPosition).sqrMagnitude < 1.12f * 1.12f)
                grip = jamb.position;
            robot.Pose(robotPosition, robotHeading, travelTime, 0f, effort,
                jamb: grip, narrow: bracing, headYaw: scan);
        }

        private bool SearchLocker(float dt, out Vector3 goal, out float speed, out float scan)
        {
            searchAge += dt;
            Vector3 towardsDoor = Planar(locker.position - robotPosition).normalized;
            Vector3 awayDownHall = transform.parent.forward * lockerDeparture;
            scan = 0f;
            speed = searchBeat == SearchBeat.Approach ? 2.04f : 1.62f;
            goal = searchBeat == SearchBeat.Approach ? activeLockerSearch :
                transform.parent.TransformPoint(new Vector3(.05f, .006f, lockerDeparture < 0f ? 2.9f : 50f));

            switch (searchBeat)
            {
                case SearchBeat.Approach when Planar(goal - robotPosition).sqrMagnitude < .22f * .22f:
                    SetSearchBeat(SearchBeat.Inspect);
                    goto case SearchBeat.Inspect;
                case SearchBeat.Inspect:
                    robotHeading = Vector3.RotateTowards(robotHeading, towardsDoor, dt * 2.55f, 0f);
                    float lookUp = Ease(searchAge, .16f, .94f);
                    float glance = 8f * Mathf.Sin(searchAge * 2.4f) * lookUp;
                    HoldLockerPose(glance, -49f - 23f * lookUp);
                    if (searchAge >= 2.32f)
                        SetSearchBeat(SearchBeat.Turn);
                    return true;
                case SearchBeat.Turn:
                    // The head lingers on the slit while the cabinet pivots back toward the hall.
                    robotHeading = Vector3.RotateTowards(robotHeading, awayDownHall, dt * 2.4f, 0f);
                    float linger = Mathf.Clamp(Vector3.SignedAngle(robotHeading, towardsDoor, Vector3.up), -29f, 29f)
                        * (1f - Ease(searchAge, .36f, .98f));
                    HoldLockerPose(linger, -57f + 12f * Ease(searchAge, .15f, 1.03f));
                    if (searchAge >= 1.10f)
                    {
                        SetSearchBeat(SearchBeat.Depart);
                        robot.ResetStride();
                    }
                    return true;
                case SearchBeat.Depart:
                    scan = 14f * Mathf.Sin(searchAge * .85f) * (1f - Ease(searchAge, 5f, 10f));
                    break;
            }

            goal = LockerLaneGoal(goal, searchBeat == SearchBeat.Depart);
            return false;
        }

        private Vector3 LockerLaneGoal(Vector3 objective, bool departing)
        {
            Transform hall = transform.parent;
            Vector3 from = hall.InverseTransformPoint(robotPosition);
            if (Mathf.Abs(from.x) >= 1.85f) return PursuitGoal(objective);

            Vector3 end = hall.InverseTransformPoint(objective);
            Vector3 lookAt = hall.InverseTransformPoint(activeLockerSearch);
            if (departing)
            {
                // Keep the first run straight past the locker; ease back into the centre lane once clear.
                end.x = Mathf.Lerp(lookAt.x, .06f, Ease((from.z - lookAt.z) * lockerDeparture, .95f, 3.5f));
                end.z = Mathf.MoveTowards(from.z, end.z, 2.25f);
            }
            else if (Mathf.Abs(from.z - lookAt.z) > 1.65f)
            {
                end.x = .15f;
                end.z = Mathf.MoveTowards(from.z, lookAt.z, 2.15f);
            }
            Vector3 next = hall.TransformPoint(end);
            return ClearMove(next) ? next :
                hall.TransformPoint(new Vector3(.15f, .006f, Mathf.MoveTowards(from.z, end.z, 1.06f)));
        }

        private void HoldLockerPose(float glance, float pitch)
        {
            effort = 0f;
            robot.Perform(robotPosition, robotHeading, 0f, 84f, pitch, glance,
                4f + 2f * Mathf.Sin(searchAge * 6f), Palm(robotPosition,.43f,.64f,.087f),
                Palm(robotPosition,-.43f,.64f,.087f), .49f);
        }

        private void SetSearchBeat(SearchBeat next)
        {
            searchBeat = next;
            searchAge = decisionTime = 0f;
            if (next == SearchBeat.Inspect) Tone(kickRecoil, .23f);
        }

        private void UpdateLockerAudio(float dt)
        {
            float target = hidden && lockerSettled ? 1f : 0f;
            float next = Mathf.MoveTowards(muffle, target, dt * 2.1f);
            if (next == muffle) return;
            muffle = next;
            if (outsideFilter != null) outsideFilter.cutoffFrequency = Mathf.Lerp(22000f, 1380f, muffle);
            if (musicFilter != null) musicFilter.cutoffFrequency = Mathf.Lerp(22000f, 2900f, muffle);
            if (score != null) score.volume = scoreGain * Mathf.Lerp(1f, .53f, muffle);
        }

        private Vector3 PursuitGoal(Vector3 target)
        {
            Transform hall = transform.parent;
            Vector3 inHall = hall.InverseTransformPoint(target);
            inHall.z = Mathf.Clamp(inHall.z, 1.4f, 52.9f);
            if (inHall.z <= 1.4f) inHall.x = Mathf.Clamp(inHall.x, -1.5f, 1.5f);
            target = hall.TransformPoint(inHall);
            Transform fromRoom = RoomAt(robotPosition, .03f, out var fromDoor);
            Transform toRoom = RoomAt(target, .17f, out var toDoor);

            if (fromRoom != null)
            {
                Vector3 here = fromRoom.InverseTransformPoint(robotPosition);
                if (fromRoom == toRoom && here.z > .52f)
                {
                    Vector3 there = fromRoom.InverseTransformPoint(target);
                    Vector3 aisle = fromRoom.TransformPoint(new Vector3(0, .006f, Mathf.Clamp(there.z, .65f, 6.65f)));
                    return ClearMove(target) ? target : ClearMove(aisle) ? aisle :
                        fromRoom.TransformPoint(new Vector3(0, .006f, here.z));
                }
                fromDoor.RequestClassroomChaseOpening();
                if (here.z > .74f && Mathf.Abs(here.x) > .23f)
                    return fromRoom.TransformPoint(new Vector3(0, .006f, here.z));
                return fromRoom.TransformPoint(new Vector3(0, .006f, fromRoom == toRoom ? .92f : -1.65f));
            }

            if (toRoom != null)
            {
                Vector3 entry = toRoom.InverseTransformPoint(robotPosition);
                Vector3 jambCenter = toRoom.TransformPoint(new Vector3(0, .006f, -.89f));
                if (entry.z < -1.04f && Mathf.Abs(entry.x) > .24f)
                {
                    if (ClearMove(jambCenter)) return jambCenter;
                    return hall.TransformPoint(new Vector3(0, .006f, hall.InverseTransformPoint(jambCenter).z));
                }
                toDoor.RequestClassroomChaseOpening();
                return toRoom.TransformPoint(new Vector3(0, .006f, .94f));
            }

            return ClearMove(target) ? target : hall.TransformPoint(new Vector3(0, .006f, inHall.z));
        }

        private Transform RoomAt(Vector3 point, float threshold, out DoorInteractable door)
        {
            foreach (var candidate in roomDoors)
            {
                Transform room = candidate.transform.parent;
                Vector3 local = room.InverseTransformPoint(point);
                if (local.z > threshold && local.z < 7.15f && Mathf.Abs(local.x) < 3.60f)
                {
                    door = candidate;
                    return room;
                }
            }
            door = null;
            return null;
        }

        private bool ClearMove(Vector3 goal)
        {
            Vector3 delta = Planar(goal - robotPosition);
            return (SweepCabinet(delta) - delta).sqrMagnitude < .012f;
        }

        private Vector3 SweepCabinet(Vector3 step)
        {
            if (step.sqrMagnitude <= .000001f) return step;
            float span = step.magnitude;
            Vector3 direction = step / span;
            Vector3 origin = robotPosition + Vector3.up * .48f;
            var heading = Quaternion.LookRotation(robotHeading, Vector3.up);
            int hits = Physics.BoxCastNonAlloc(origin, new Vector3(.634f, .23f, .53f), direction, crawlHits, heading, span,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = crawlHits[i];
                if (!hit.transform.IsChildOf(actor.transform) && !hit.transform.IsChildOf(robot.transform))
                    span = Mathf.Min(span, Mathf.Max(0, hit.distance - .008f));
            }
            return direction * span;
        }

        internal void OfferPursuitTest()
        {
            if (DeveloperTestSession.Active) pursuitTest = true;
        }

        internal void OfferLockerTest()
        {
            if (DeveloperTestSession.Active) lockerTest = true;
        }

        public bool CanUseLocker(Transform entry) =>
            actor != null && !hidden && actor.AllowMovement && Time.timeScale > 0f &&
            (stage == Stage.LeavingRoom || stage == Stage.Pursuit || stage == Stage.Cleared) &&
            Mathf.Abs(actor.transform.position.y - entry.position.y) < .7f &&
            Vector3.Dot(actor.transform.position - entry.position, entry.forward) > -.69f &&
            Planar(actor.transform.position - entry.position).sqrMagnitude < 1.05f * 1.05f;

        public void UseLocker(Transform inside, Transform hinge, Transform entry)
        {
            if (inside == null || hinge == null || entry == null || !CanUseLocker(entry)) return;
            BeginLocker(inside, hinge, entry);
        }

        private void BeginLocker(Transform inside, Transform hinge, Transform entry)
        {
            lockerAfterChase = stage == Stage.Cleared;
            if (entry == testLockerExit)
                activeLockerSearch = lockerSearchMark.position;
            else
            {
                Transform hall = transform.parent;
                Vector3 local = hall.InverseTransformPoint(entry.position);
                activeLockerSearch = hall.TransformPoint(new Vector3(Mathf.Sign(local.x) * .54f, .006f, local.z));
            }
            lockerDeparture = transform.parent.InverseTransformPoint(entry.position).z < 13f ? 1f : -1f;
            locker = inside;
            lockerHinge = hinge;
            lockerExit = entry;
            StartCoroutine(Hide());
        }

        private IEnumerator Hide()
        {
            stage = Stage.Locker;
            hidden = true;
            lockerTime = 0f;
            SetSearchBeat(SearchBeat.Approach);
            if (lockerFoley != null && lockerCloth != null) lockerFoley.PlayOneShot(lockerCloth, .31f);
            if (!lockerAfterChase) objective.SetFinaleObjective("Saklan. Tıfas uzaklaşana kadar bekle.");
            LockInside();
            Quaternion shut = lockerHinge.localRotation;
            Quaternion wide = Quaternion.Euler(0, -107f, 0);
            Vector3 from = actor.transform.position;
            for (float t = 0; t < .23f; t += Time.deltaTime)
            {
                lockerHinge.localRotation = Quaternion.Slerp(shut, wide, Mathf.SmoothStep(0, 1, t / .23f));
                yield return null;
            }
            var camera = Camera.main;
            Vector3 eyeBefore = camera != null ? camera.transform.position : Eye(1.57f);
            Quaternion lookBefore = camera != null ? camera.transform.rotation : actor.transform.rotation;
            Vector3 lockerEye = locker.position + Vector3.up * LockerEyeHeight + locker.forward * .16f;
            for (float t = 0f; t < .28f; t += Time.deltaTime)
            {
                float blend = Mathf.SmoothStep(0, 1, t / .28f);
                actor.transform.position = Vector3.Lerp(from, locker.position, blend);
                cameraOwner?.SetFinaleEyePose(Vector3.Lerp(eyeBefore, lockerEye, blend),
                    Quaternion.Slerp(lookBefore, locker.rotation, blend));
                yield return null;
            }
            actor.SetStoryPosition(locker.position, locker.rotation);
            capsule.enabled = false;
            actor.SetCrouch(true);
            actor.SetLockerView(true, locker.eulerAngles.y);
            lockerSettled = true;
            for (float t = 0f; t < .32f; t += Time.deltaTime)
            {
                lockerHinge.localRotation = Quaternion.Slerp(wide, Quaternion.identity, Mathf.SmoothStep(0, 1, t / .32f));
                yield return null;
            }
            lockerHinge.localRotation = Quaternion.identity;
            if (lockerFoley != null && lockerBreath != null) lockerFoley.PlayOneShot(lockerBreath, .27f);
        }

        private void LockInside()
        {
            priorInteractor = interactor.enabled;
            priorCapsule = capsule.enabled;
            interactor.enabled = false;
            actor.AllowMovement = false;
            capsule.enabled = false;
            previousMode = cameraOwner != null ? cameraOwner.CurrentMode : CameraViewMode.FirstPerson;
            cameraOwner?.SetCameraMode(CameraViewMode.FirstPerson);
            SetCloseShotSkin(true);
            MobileControlsUI.Instance?.SetLockerControls(true);
        }

        public static bool LockerExitAvailable(float seconds, bool settled, float metresPastLocker) =>
            settled && seconds >= LockerWaitSeconds && (metresPastLocker >= 8f || seconds >= 24f);

        private void ShowLockerExit()
        {
            lockerOverlay = new GameObject("Dolaptan çık", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = lockerOverlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 780;
            var scaler = lockerOverlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            var safe = Screen.safeArea;
            var button = new GameObject("Çık", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)button.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMin / Screen.height);
            rect.pivot = new Vector2(1, 0);
            rect.anchoredPosition = new Vector2(-54, 52);
            rect.sizeDelta = new Vector2(218, 85);
            leaveButton = FacilityUI.Button(rect, FacilityUI.Selected);
            FacilityUI.Rule(rect, new Vector2(0, .96f), Vector2.one, FacilityUI.Accent);
            leaveButton.onClick.AddListener(RequestLockerExit);
            AddCaption(button.transform, "Çık", 34);
            if (!lockerAfterChase) objective.SetFinaleObjective("Tıfas uzaklaştı. Hazır olduğunda dolaptan çık.");
        }

        private void RequestLockerExit()
        {
            if (stage != Stage.Locker || leaveButton == null || !leaveButton.interactable ||
                !lockerSettled || Time.timeScale <= 0f) return;
            StartCoroutine(LeaveLocker());
        }

        private void ClearLockerOverlay()
        {
            if (lockerOverlay != null) Destroy(lockerOverlay);
            lockerOverlay = null;
            leaveButton = null;
        }

        private IEnumerator LeaveLocker()
        {
            stage = Stage.Cleared;
            ClearLockerOverlay();
            lockerSettled = false;
            if (lockerFoley != null && lockerCloth != null) lockerFoley.PlayOneShot(lockerCloth, .24f);
            robot.gameObject.SetActive(false);
            MobileControlManager.Instance?.SetInteractionFocus(true);
            score?.Stop();
            yield return new WaitForSeconds(.55f);
            Quaternion wide = Quaternion.Euler(0, -107f, 0);
            for (float t = 0f; t < .32f; t += Time.deltaTime)
            {
                lockerHinge.localRotation = Quaternion.Slerp(Quaternion.identity, wide, Mathf.SmoothStep(0, 1, t / .32f));
                yield return null;
            }
            Vector3 from = actor.transform.position;
            for (float t = 0; t < .36f; t += Time.deltaTime)
            {
                float fraction = Mathf.SmoothStep(0, 1, t / .36f);
                actor.transform.position = Vector3.Lerp(from, lockerExit.position, fraction);
                cameraOwner?.SetFinaleEyePose(Eye(Mathf.Lerp(LockerEyeHeight, 1.57f, fraction)) +
                    locker.forward * (.16f * (1f - fraction)), Quaternion.Euler(actor.DesiredLookPitch * (1f - fraction), actor.DesiredLookYaw, 0f));
                yield return null;
            }
            actor.SetStoryPosition(lockerExit.position, lockerExit.rotation);
            lockerHinge.localRotation = Quaternion.identity;
            UnlockInside();
            MobileControlManager.Instance?.SetInteractionFocus(false);
            if (!lockerAfterChase)
            {
                HattesProgress.Commit(ClassroomRoute.Finished);
                objective.SetFinaleObjective("Resepsiyona dön.");
            }
        }

        private IEnumerator Capture()
        {
            var session = InteractionFocus.Begin(actor.gameObject, robot.Face, this, steerGaze: false);
            if (session == null) yield break;
            focus = session;
            stage = Stage.Captured;
            captureTorch = true;
            captureMouthBlend = 0f;
            BeginCloseShot();
            SetCloseShotSkin(true);
            Vector3 approach = Planar(actor.transform.position - robotPosition).normalized;
            if (approach.sqrMagnitude < .1f) approach = robotHeading;
            Vector3 forward = Planar(actor.transform.forward).normalized;
            Vector3 firstEye = StartingEye();
            StartPose(fall);
            float movement = 0f;
            Vector3 downView = (forward * .30f - Vector3.up * .92f).normalized;
            Quaternion approachView = Quaternion.LookRotation(forward, Vector3.up);
            Quaternion fallView = Quaternion.LookRotation(downView, Vector3.up);
            Vector3 captureBase = robotPosition;
            Vector3 lastEye = firstEye;
            Quaternion lastRotation = approachView;
            for (float t = 0f; t < 2.85f; t += Time.deltaTime)
            {
                float fallWeight = Ease(t, .04f, .72f);
                float roll = Ease(t, 1.02f, 1.88f);
                float slide = .39f * Ease(t, .13f, .71f);
                actor.MoveForInteraction(forward * (slide - movement), Time.deltaTime);
                movement = slide;
                Sample(fallWeight);
                RollHips(roll);

                Vector3 gap = Planar(actor.transform.position - captureBase);
                float advance = Mathf.Clamp(gap.magnitude - 1.72f, -.28f, .36f) * Ease(t, 1.18f, 2.11f);
                robotPosition += SweepCabinet(captureBase + approach * advance - robotPosition);
                robotHeading = Vector3.RotateTowards(robotHeading, approach, Time.deltaTime * 5.4f, 0f);
                robot.Perform(robotPosition, robotHeading, 0f, 80f - 8f * roll, -38f - 19f * roll,
                    0f, 2f + 16f * roll,
                    Palm(robotPosition, .58f, .72f, .09f), Palm(robotPosition, -.58f, .67f, .09f), .44f);
                if (t < .71f && t + Time.deltaTime >= .71f) Tone(impact, .83f);

                Vector3 floorEye = Eye(.22f) + forward * .16f;
                Vector3 supineEye = Eye(.27f) - approach * .20f;
                lastEye = Vector3.Lerp(firstEye, Vector3.Lerp(floorEye, supineEye, roll), fallWeight);
                if (t < 1.02f) lastRotation = Quaternion.Slerp(approachView, fallView, fallWeight);
                else
                {
                    Vector3 face = robot.Face.position + Vector3.up * .065f;
                    Quaternion upward = Quaternion.LookRotation(face - lastEye, Vector3.up);
                    lastRotation = Quaternion.Slerp(fallView, upward, roll) *
                        Quaternion.Euler(0f, 0f, -20f * Mathf.Sin(roll * Mathf.PI));
                }
                SetView(lastEye, lastRotation);
                yield return null;
            }

            Tone(roar, .83f);
            for (float t = 0f; t < 1.36f; t += Time.deltaTime)
            {
                float jaw = Ease(t, .10f, .82f);
                float enter = Ease(t, .82f, 1.36f);
                float drawNear = Ease(t, .08f, .82f);
                robot.Perform(robotPosition, robotHeading, 0f, 75f, -57f, 0f, 12f + 12f * jaw,
                    Palm(robotPosition, .58f, .69f, .09f), Palm(robotPosition, -.58f, .66f, .09f), .55f);
                Vector3 outward = Planar(robot.MouthForward).normalized;
                Vector3 axis = (outward - Vector3.up * .22f).normalized;
                // The jaw hinge is behind and above the lower lip of this sculpted head.
                Vector3 opening = robot.Mouth - robot.MouthForward * .115f + outward * .45f - Vector3.up * .29f;
                captureOpening = opening;
                captureOutward = outward;
                captureMouthBlend = drawNear;
                Vector3 nearLip = opening + axis * .26f;
                Vector3 insideMouth = opening - axis * .16f;
                Vector3 eye = Vector3.Lerp(Vector3.Lerp(lastEye, nearLip, drawNear), insideMouth, enter);
                Quaternion framing = Quaternion.LookRotation(opening - axis * .36f - eye, Vector3.up);
                SetView(eye, Quaternion.Slerp(lastRotation, framing, drawNear));
                yield return null;
            }

            captureTorch = false;
            sequenceTorch?.ClearSequenceAim();
            score?.Stop();
            Text line = CreateBlackout();
            line.text = "Sorun değil.";
            yield return new WaitForSeconds(1.25f);
            line.text = "Hadi yeniden başla";
            yield return new WaitForSeconds(1.1f);

            line.text = "Yükleniyor…";
            // Leave the blackout in place while the classroom state and camera reset.
            yield return null;
            actor.SetStoryPosition(checkpoint.position, checkpoint.rotation);
            ResetState(keepBlackout: true, releaseFocus: false);
            stage = Stage.Captured;
            yield return new WaitForSeconds(.55f);
            actor.SetStoryPosition(checkpoint.position, checkpoint.rotation);
            actor.SetCrouch(false);
            FinishCloseShot();
            stage = Stage.Waiting;
            ClearBlackout();
            objective.SetFinaleObjective("Derslikleri araştır.");
        }

        public void ResetEncounter()
        {
            StopAllCoroutines();
            ResetState(keepBlackout: false);
            if (HattesProgress.Has(ClassroomRoute.Finished)) stage = Stage.Cleared;
        }

        private void ResetState(bool keepBlackout, bool releaseFocus = true)
        {
            robot.gameObject.SetActive(false);
            robot.ResetStride();
            CaptureVentRest();
            ventPanel.localRotation = ventRest;
            lockerHinge.localRotation = Quaternion.identity;
            foreach (var door in roomDoors) door.ResetClassroomPose();
            if (!keepBlackout) ClearBlackout();
            ClearLockerOverlay();
            stage = Stage.Waiting;
            routeIndex = 0;
            travelTime = lockerTime = decisionTime = effort = 0f;
            lockerTest = pursuitTest = false;
            SetSearchBeat(SearchBeat.Approach);
            lockerFoley?.Stop();
            effects?.Stop();
            score?.Stop();
            if (releaseFocus) FinishCloseShot();
            UnlockInside();
        }

        private void OnDisable()
        {
            bool interruptedLocker = hidden;
            StopAllCoroutines();
            ClearBlackout();
            ClearLockerOverlay();
            FinishCloseShot();
            UnlockInside();
            if (interruptedLocker)
            {
                if (robot != null) robot.gameObject.SetActive(false);
                score?.Stop();
                stage = HattesProgress.Has(ClassroomRoute.Finished) ? Stage.Cleared : Stage.Waiting;
            }
        }

        private void ClearBlackout()
        {
            if (blackout != null) Destroy(blackout);
            blackout = null;
        }

        private void UnlockInside()
        {
            if (!hidden || actor == null) return;
            hidden = false;
            sequenceTorch?.ClearSequenceAim();
            if (lockerHinge != null) lockerHinge.localRotation = Quaternion.identity;
            lockerSettled = false;
            cameraOwner?.ClearFinaleEyePose(stage == Stage.Cleared);
            cameraOwner?.SetCameraMode(previousMode);
            SetCloseShotSkin(false);
            actor.SetLockerView(false);
            actor.SetCrouch(false);
            actor.AllowMovement = true;
            capsule.enabled = priorCapsule;
            interactor.enabled = priorInteractor;
            MobileControlsUI.Instance?.SetLockerControls(false);
        }

        private Vector3 Heading(int index) => Planar(crawlRoute[index + 1].position - crawlRoute[index].position).normalized;
        private static Vector3 Planar(Vector3 offset) => Vector3.ProjectOnPlane(offset, Vector3.up);
        private Vector3 Eye(float height) => actor.transform.position + Vector3.up * height;

        private Vector3 StartingEye()
        {
            Vector3 nominal = Eye(actor.IsCrouching ? 1.10f : 1.59f);
            return previousMode == CameraViewMode.FirstPerson && Camera.main != null
                ? nominal + Vector3.ClampMagnitude(Camera.main.transform.position - nominal, .24f)
                : nominal;
        }

        private void BeginCloseShot()
        {
            closeShotActive = true;
            previousMode = cameraOwner != null ? cameraOwner.CurrentMode : CameraViewMode.FirstPerson;
            cameraOwner?.SetCameraMode(CameraViewMode.FirstPerson);
            actor.FreezeGazeForInspection = true;
            SetCloseShotSkin(true);
        }

        private void FinishCloseShot(bool blendBack = false)
        {
            revealTorch = false;
            captureTorch = false;
            sequenceTorch?.ClearSequenceAim();
            ClearKick();
            ReleasePose();
            if (!closeShotActive) return;
            closeShotActive = false;
            SetCloseShotSkin(false);
            cameraOwner?.ClearFinaleEyePose(blendBack);
            cameraOwner?.SetCameraMode(previousMode);
            if (focus != null && focus.IsOwnedBy(this)) focus.End();
            focus = null;
        }

        private void SetCloseShotSkin(bool suppressed)
        {
            if (!skinSuppressed && !suppressed) return;
            if (!skinSuppressed && actor != null)
            {
                playerSkin = actor.GetComponentsInChildren<Renderer>(true);
                initialSkinFlags = new bool[playerSkin.Length];
            }
            if (playerSkin == null) return;
            for (int i = 0; i < playerSkin.Length; i++)
            {
                var renderer = playerSkin[i];
                if (renderer == null || renderer == kickShoe || renderer == kickTrouser) continue;
                if (suppressed && !skinSuppressed) initialSkinFlags[i] = renderer.forceRenderingOff;
                renderer.forceRenderingOff = initialSkinFlags[i] || suppressed;
            }
            skinSuppressed = suppressed;
        }

        private void Look(Vector3 eye, Vector3 target)
        {
            if ((target - eye).sqrMagnitude > .0001f)
                SetView(eye, Quaternion.LookRotation(target - eye, Vector3.up));
        }

        private void SetView(Vector3 eye, Quaternion orientation) =>
            cameraOwner?.SetFinaleEyePose(ClipEyeAgainstWorld(eye), orientation);

        private Vector3 ClipEyeAgainstWorld(Vector3 eye)
        {
            Vector3 origin = Eye(Mathf.Max(.21f, eye.y - actor.transform.position.y));
            Vector3 offset = eye - origin;
            if (offset.sqrMagnitude > .0004f)
            {
                Vector3 direction = offset.normalized;
                float distance = offset.magnitude;
                int count = Physics.SphereCastNonAlloc(origin, .065f, direction, viewHits, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var hit = viewHits[i];
                    if (!hit.transform.IsChildOf(actor.transform) && !hit.transform.IsChildOf(robot.transform))
                        distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - .025f));
                }
                eye = origin + direction * distance;
            }
            return eye;
        }
        private void Tone(AudioClip clip, float gain)
        {
            if (effects != null && clip != null) effects.PlayOneShot(clip, gain);
        }

        private void StartPose(AnimationClip clip)
        {
            ReleasePose();
            var animator = animation != null ? animation.AnimatorComponent : null;
            if (animator == null || clip == null) return;
            animation.SetCinematicOverride(true);
            posedAnimator = animator;
            animationEvents = animator.fireEvents;
            animator.fireEvents = false;
            graph = PlayableGraph.Create("Derslikler düşüş animasyonu");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            pose = AnimationClipPlayable.Create(graph, clip);
            pose.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(graph, "Karakter", animator).SetSourcePlayable(pose);
            graph.Play();
        }

        private void Sample(float normalized)
        {
            if (!graph.IsValid()) return;
            pose.SetTime(pose.GetAnimationClip().length * Mathf.Clamp01(normalized) * .999f);
            graph.Evaluate(0f);
            animation.ApplyCinematicCarryGrips();
        }

        private void RollHips(float amount)
        {
            Animator rig = animation != null ? animation.AnimatorComponent : null;
            var hips = rig != null && rig.isHuman ? rig.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (hips == null) return;
            float angle = Mathf.Clamp01(amount) * 180f;
            hips.rotation = Quaternion.AngleAxis(angle, actor.transform.forward) * hips.rotation;
            hips.position += Vector3.up * (.10f * Mathf.Sin(angle * Mathf.Deg2Rad));
        }

        private void ReleasePose()
        {
            if (graph.IsValid()) graph.Destroy();
            if (posedAnimator == null) return;
            posedAnimator.fireEvents = animationEvents;
            posedAnimator = null;
            animation?.SetCinematicOverride(false);
        }

        private Text CreateBlackout()
        {
            blackout = new GameObject("Kayıt noktasına dönüş", typeof(Canvas), typeof(CanvasScaler));
            var canvas = blackout.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var scaler = blackout.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            var panel = new GameObject("Siyah ekran", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)panel.transform);
            panel.GetComponent<Image>().color = Color.black;
            return AddCaption(panel.transform, string.Empty, 48);
        }

        private static Text AddCaption(Transform panel, string label, int fontSize)
        {
            var text = new GameObject("Yazı", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(panel, false);
            Stretch(text.rectTransform);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = label;
            text.raycastTarget = false;
            text.fontSize = fontSize;
            text.color = new Color(.78f,.73f,.62f);
            text.alignment = TextAnchor.MiddleCenter;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
