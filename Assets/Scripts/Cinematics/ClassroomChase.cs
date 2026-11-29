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
    public sealed class ClassroomChase : MonoBehaviour
    {
        private enum Stage { Waiting, Reveal, Pursuit, Locker, Captured, Cleared }
        [SerializeField] private TifasCrawl robot;
        [SerializeField] private Transform encounter, ventPanel, jamb, locker, lockerHinge, lockerExit, checkpoint;
        [SerializeField] private Transform[] crawlRoute;
        [SerializeField] private DoorInteractable ambushDoor;
        [SerializeField] private AnimationClip fall, rise;
        [SerializeField] private AudioSource effects, score;
        [SerializeField] private AudioClip grate, voice, impact;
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
        private Quaternion ventRest;
        private GameObject blackout;
        private bool priorInteractor;
        private bool priorCapsule;
        private bool hidden;
        private bool lockerSettled;
        private bool lockerTest;
        private bool pursuitTest;
        private readonly RaycastHit[] crawlHits = new RaycastHit[16];
        private bool IsNearLocker => Planar(actor.transform.position - lockerExit.position).sqrMagnitude < .82f * .82f;
        public bool OwnsObjective => stage != Stage.Waiting;
        public bool IsConfigured => robot != null && robot.IsConfigured && crawlRoute?.Length >= 5 &&
            checkpoint != null && locker != null && fall != null && rise != null;
        public int AuthoredTrackPoints => crawlRoute?.Length ?? 0;

        public void Configure(TifasCrawl mascot, Transform presence, Transform grille, Transform frame, Transform inside,
            Transform hinge, Transform outside, Transform retry, Transform[] route, DoorInteractable door,
            AnimationClip collapse, AnimationClip stand, AudioSource sound, AudioSource music, AudioClip ventSound,
            AudioClip scare, AudioClip landing, ChapterObjectiveManager objectives)
        {
            robot = mascot; encounter = presence; ventPanel = grille; jamb = frame; locker = inside; lockerHinge = hinge;
            lockerExit = outside; checkpoint = retry; crawlRoute = route; ambushDoor = door; fall = collapse; rise = stand;
            effects = sound; score = music; grate = ventSound; voice = scare; impact = landing; objective = objectives;
        }

        private void Awake()
        {
            ventRest = ventPanel.localRotation;
            if (HattesProgress.Has(ClassroomRoute.Finished)) stage = Stage.Cleared;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (actor == null)
            {
                actor = FindFirstObjectByType<FirstPersonController>();
                if (actor == null) return;
                actor.TryGetComponent(out capsule);
                actor.TryGetComponent(out interactor);
                actor.TryGetComponent(out cameraOwner);
                animation = actor.GetComponentInChildren<ProtagonistAnimationController>();
            }

            if (lockerTest && IsNearLocker)
            {
                lockerTest = false;
                robot.gameObject.SetActive(true);
                robotPosition = crawlRoute[3].position;
                robotHeading = Heading(3);
                routeIndex = 3;
                travelTime = 0f;
                robot.ResetStride();
                score?.Play();
                StartCoroutine(Hide());
                return;
            }
            if (stage == Stage.Cleared) return;
            Vector3 inRoom = encounter.parent.InverseTransformPoint(actor.transform.position);
            bool crossedDoorway = inRoom.z >= .55f && inRoom.z <= 5.3f && Mathf.Abs(inRoom.x) < 2.93f && Mathf.Abs(inRoom.y) < 1.25f;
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
            if (stage != Stage.Pursuit && stage != Stage.Locker) return;

            AdvanceRobot();
            if (stage != Stage.Pursuit) return;
            if (IsNearLocker)
            {
                StartCoroutine(Hide());
                return;
            }
            if (travelTime > 1f && robot.gameObject.activeSelf && Mathf.Abs(actor.transform.position.y - robotPosition.y) < 1.3f &&
                Planar(actor.transform.position - robotPosition).sqrMagnitude < 1.12f * 1.12f &&
                InteractionApproach.ClearTargetLine(actor.transform.position + Vector3.up * .48f,
                    robotPosition + Vector3.up * .52f, actor.transform, robot.transform, null, out _))
                StartCoroutine(Capture());
        }

        private void LateUpdate()
        {
            if (!hidden || !lockerSettled || actor == null) return;
            Vector3 eye = locker.position + Vector3.up * 1.10f + locker.forward * .09f;
            Quaternion look = Quaternion.Euler(actor.DesiredLookPitch, actor.DesiredLookYaw, 0f);
            cameraOwner?.SetFinaleEyePose(eye, look);
        }

        private IEnumerator Ambush()
        {
            stage = Stage.Reveal;
            objective.SetFinaleObjective("Geri çekil!");
            ambushDoor.SetOpenImmediate(true);
            animation?.TriggerImpactFlinch();
            cameraOwner?.SetCameraMode(CameraViewMode.FirstPerson);
            robot.gameObject.SetActive(true);
            robot.ResetStride();
            robotPosition = crawlRoute[0].position;
            robotHeading = Heading(0);
            Tone(grate, .82f);
            Vector3 originalEye = Eye(1.60f);
            Vector3 start = actor.transform.position;
            Vector3 away = Planar(start - robotPosition).normalized;
            float moved = 0f;
            for (float t = 0; t < .77f; t += Time.deltaTime)
            {
                float open = Mathf.SmoothStep(0, 1, t / .28f);
                float drop = Mathf.Clamp01((t - .12f) / .61f);
                ventPanel.localRotation = ventRest * Quaternion.Euler(103f * open, 0, 0);
                robot.Pose(robotPosition, robotHeading, t, 3.05f * (1f - drop * drop), .34f);
                float step = Mathf.SmoothStep(0, 1, t / .65f);
                actor.MoveForInteraction(away * ((step - moved) * .27f), Time.deltaTime);
                moved = step;
                Look(Vector3.Lerp(originalEye, Eye(1.56f), step), robot.Face.position);
                yield return null;
            }
            robot.Pose(robotPosition, robotHeading, 0f, 0f, .17f);
            Tone(impact, .78f);
            Tone(voice, .76f);
            score?.Play();

            Vector3 faceForward = Planar(robotPosition - actor.transform.position).normalized;
            actor.SetStoryPosition(actor.transform.position, Quaternion.LookRotation(-faceForward, Vector3.up));
            StartPose(fall);
            for (float t = 0f; t < .67f; t += Time.deltaTime)
            {
                float collapse = Mathf.SmoothStep(0, 1, t / .67f);
                Sample(collapse);
                RollHips(Mathf.SmoothStep(0, 1, (t - .30f) / .31f));
                Look(Eye(Mathf.Lerp(1.55f, .28f, collapse)), robot.Face.position);
                robot.Pose(robotPosition, robotHeading, t, 0f, .57f);
                yield return null;
            }
            StartPose(rise);
            for (float t = 0f; t < 1.04f; t += Time.deltaTime)
            {
                float lift = Mathf.SmoothStep(0, 1, t / 1.04f);
                float rollOver = Mathf.SmoothStep(1f, 0f, t / .33f);
                Sample(Mathf.InverseLerp(.29f, .98f, t));
                RollHips(rollOver);
                Look(Eye(Mathf.Lerp(.28f, 1.59f, lift)), robot.Face.position);
                yield return null;
            }
            ReleasePose();
            actor.SetStoryPosition(actor.transform.position, Quaternion.LookRotation(-faceForward, Vector3.up));
            cameraOwner?.ClearFinaleEyePose();
            focus.End();
            focus = null;
            travelTime = 0f;
            routeIndex = 0;
            robot.ResetStride();
            stage = Stage.Pursuit;
            objective.SetFinaleObjective("Koş! İşaretli öğrenci dolabına saklan.");
        }

        private void AdvanceRobot()
        {
            travelTime += Time.deltaTime;
            int next = Mathf.Min(routeIndex + 1, crawlRoute.Length - 1);
            Vector3 end = crawlRoute[next].position;
            bool bracing = routeIndex == 1;
            if (routeIndex < 3 && !ambushDoor.IsOpen) ambushDoor.SetOpenImmediate(true);
            // Peak casing velocity while either planted palm is pulling into the next step.
            float push = .80f + .36f * Mathf.Pow(Mathf.Sin(travelTime * 4.76f * Mathf.PI), 2f);
            float speed = (bracing ? 1.42f : Mathf.Min(3.22f, 1.73f + travelTime * .58f)) * push;
            Vector3 delta = Planar(end - robotPosition);
            if (delta.sqrMagnitude > .004f)
            {
                robotHeading = Vector3.RotateTowards(robotHeading, delta.normalized, Time.deltaTime * 6f, 2f);
                Vector3 step = Vector3.MoveTowards(robotPosition, end, speed * Time.deltaTime) - robotPosition;
                robotPosition += SweepCabinet(step);
            }
            else if (next < crawlRoute.Length - 1)
            {
                routeIndex = next;
                if (routeIndex == 1) Tone(grate, .34f);
            }
            else
            {
                if (stage == Stage.Locker) StartCoroutine(LeaveLocker());
                else if (stage == Stage.Pursuit)
                {
                    // The hiding place stays reachable even if the player overshoots the marked locker.
                    robot.gameObject.SetActive(false);
                    score?.Stop();
                }
            }
            if (robot.gameObject.activeSelf)
                robot.Pose(robotPosition, robotHeading, travelTime, 0, .86f,
                    jamb: bracing && Planar(jamb.position - robotPosition).sqrMagnitude < .86f * .86f ? jamb.position : null,
                    narrow: routeIndex <= 2 && routeIndex >= 1);
        }

        private Vector3 SweepCabinet(Vector3 step)
        {
            if (step.sqrMagnitude <= .000001f) return step;
            float span = step.magnitude;
            Vector3 direction = step / span;
            Vector3 origin = robotPosition + Vector3.up * .40f;
            int hits = Physics.SphereCastNonAlloc(origin, .32f, direction, crawlHits, span,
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

        private IEnumerator Hide()
        {
            stage = Stage.Locker;
            hidden = true;
            objective.SetFinaleObjective("Saklan. Tıfas uzaklaşana kadar bekle.");
            LockInside();
            Quaternion shut = lockerHinge.localRotation;
            Quaternion wide = Quaternion.Euler(0, -107f, 0);
            Vector3 from = actor.transform.position;
            for (float t = 0; t < .23f; t += Time.deltaTime)
            {
                lockerHinge.localRotation = Quaternion.Slerp(shut, wide, Mathf.SmoothStep(0, 1, t / .23f));
                yield return null;
            }
            for (float t = 0f; t < .28f; t += Time.deltaTime)
            {
                actor.transform.position = Vector3.Lerp(from, locker.position, Mathf.SmoothStep(0, 1, t / .28f));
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
        }

        private void LockInside()
        {
            priorInteractor = interactor.enabled;
            priorCapsule = capsule.enabled;
            interactor.enabled = false;
            actor.AllowMovement = false;
            capsule.enabled = false;
            cameraOwner?.SetCameraMode(CameraViewMode.FirstPerson);
            MobileControlsUI.Instance?.SetLockerControls(true);
        }

        private IEnumerator LeaveLocker()
        {
            stage = Stage.Cleared;
            robot.gameObject.SetActive(false);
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
                cameraOwner?.SetFinaleEyePose(Eye(Mathf.Lerp(1.10f, 1.57f, fraction)),
                    Quaternion.Euler(actor.DesiredLookPitch * (1f - fraction), actor.DesiredLookYaw, 0f));
                yield return null;
            }
            actor.SetStoryPosition(lockerExit.position, lockerExit.rotation);
            actor.SetCrouch(false);
            lockerHinge.localRotation = Quaternion.identity;
            UnlockInside();
            HattesProgress.Commit(ClassroomRoute.Finished);
            objective.SetFinaleObjective("Dolaptan çıktın. Derslikler artık sessiz.");
        }

        private IEnumerator Capture()
        {
            var session = InteractionFocus.Begin(actor.gameObject, robot.Face, this, steerGaze: false);
            if (session == null) yield break;
            focus = session;
            stage = Stage.Captured;
            cameraOwner?.SetCameraMode(CameraViewMode.FirstPerson);
            StartPose(fall);
            Vector3 heading = Planar(actor.transform.position - robotPosition).normalized;
            if (heading.sqrMagnitude < .1f) heading = robotHeading;
            Tone(impact, .76f);
            for (float t = 0f; t < 1.16f; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0, 1, t / .68f);
                float roll = Mathf.SmoothStep(0, 1, (t - .43f) / .52f);
                Sample(u);
                RollHips(roll);
                Vector3 eye = Eye(Mathf.Lerp(1.61f, .23f, u));
                Vector3 threatening = actor.transform.position - heading * Mathf.Lerp(1.18f, .75f, roll);
                robot.Pose(threatening, heading, t, 0, .96f, catchAmount: roll);
                Vector3 target = Vector3.Lerp(eye + actor.transform.forward * .28f - Vector3.up * .49f,
                    robot.Face.position, roll);
                Quaternion rotation = Quaternion.LookRotation(target - eye, Vector3.up) * Quaternion.Euler(0f, 0f, roll * 172f);
                cameraOwner?.SetFinaleEyePose(eye, rotation);
                yield return null;
            }
            Tone(voice, .78f);
            score?.Stop();
            Text line = CreateBlackout();
            line.text = "Sorun değil.";
            yield return new WaitForSeconds(1.45f);
            line.text = "";
            yield return new WaitForSeconds(.37f);
            line.text = "Hadi yeniden başla";
            yield return new WaitForSeconds(1.60f);
            actor.SetStoryPosition(checkpoint.position, checkpoint.rotation);
            ResetEncounter();
            objective.SetFinaleObjective("Derslikleri araştır.");
        }

        public void ResetEncounter()
        {
            StopAllCoroutines();
            robot.gameObject.SetActive(false);
            robot.ResetStride();
            ventPanel.localRotation = ventRest;
            lockerHinge.localRotation = Quaternion.identity;
            if (blackout != null) Destroy(blackout);
            blackout = null;
            stage = Stage.Waiting;
            lockerTest = pursuitTest = false;
            score?.Stop();
            cameraOwner?.ClearFinaleEyePose();
            ReleasePose();
            if (focus != null && focus.IsOwnedBy(this)) focus.End();
            focus = null;
            UnlockInside();
        }

        private void UnlockInside()
        {
            if (!hidden || actor == null) return;
            hidden = false;
            lockerSettled = false;
            cameraOwner?.ClearFinaleEyePose();
            actor.SetLockerView(false);
            actor.AllowMovement = true;
            capsule.enabled = priorCapsule;
            interactor.enabled = priorInteractor;
            MobileControlsUI.Instance?.SetLockerControls(false);
        }

        private Vector3 Heading(int index) => Planar(crawlRoute[index + 1].position - crawlRoute[index].position).normalized;
        private static Vector3 Planar(Vector3 offset) => Vector3.ProjectOnPlane(offset, Vector3.up);
        private Vector3 Eye(float height) => actor.transform.position + Vector3.up * height;
        private void Look(Vector3 eye, Vector3 target)
        {
            if ((target - eye).sqrMagnitude > .0001f)
                cameraOwner?.SetFinaleEyePose(eye, Quaternion.LookRotation(target - eye, Vector3.up));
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
            var text = new GameObject("Yazı", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(panel.transform, false);
            Stretch(text.rectTransform);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 48;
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
