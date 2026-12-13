using UnityEngine;
using TheLastBell.Player;

namespace TheLastBell.Cinematics
{
    public sealed class TifasCrawl : MonoBehaviour
    {
        [SerializeField] private Transform model, neck, head, jaw;
        [SerializeField] private Transform upperA, elbowA, handA, upperB, elbowB, handB;
        [SerializeField] private Transform[] fingersA, fingersB;
        [SerializeField] private Vector3 cabinetMin, cabinetMax;
        [SerializeField] private AudioSource metal;
        [SerializeField] private AudioClip plantSound;
        private Quaternion[] rests;
        private Quaternion[] fingerRestsA, fingerRestsB;
        private Vector3[] fingerAxesA, fingerAxesB;
        private Transform[] joints;
        private readonly RaycastHit[] handHits = new RaycastHit[10];
        private readonly Vector3[] plants = new Vector3[2];
        private readonly int[] steps = { int.MinValue, int.MinValue };
        private const float CrawlCyclesPerSecond = 2.38f;
        private float previousTime;

        public Transform Face => head;
        public Vector3 Mouth => Vector3.Lerp(head.position, jaw.position, .88f) + mouthForward * .115f;
        public Vector3 MouthForward => mouthForward;
        private Vector3 mouthForward;
        private Vector3 faceAxis;
        public bool IsConfigured => model != null && neck != null && head != null && jaw != null && upperA != null && elbowA != null &&
            handA != null && upperB != null && elbowB != null && handB != null &&
            fingersA?.Length == 15 && fingersB?.Length == 15;

        public void Configure(Transform skeleton, Transform neckJoint, Transform look, Transform lowerJaw, Transform a0, Transform a1, Transform a2,
            Transform b0, Transform b1, Transform b2, Transform[] aFingers, Transform[] bFingers,
            Vector3 min, Vector3 max, AudioSource contactAudio, AudioClip contactClip)
        {
            model = skeleton;
            neck = neckJoint;
            head = look;
            jaw = lowerJaw;
            upperA = a0; elbowA = a1; handA = a2;
            upperB = b0; elbowB = b1; handB = b2;
            fingersA = aFingers; fingersB = bFingers;
            cabinetMin = min;
            cabinetMax = max;
            metal = contactAudio;
            plantSound = contactClip;
        }

        private void Awake()
        {
            joints = new[] { neck, head, jaw, upperA, elbowA, handA, upperB, elbowB, handB };
            rests = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++) rests[i] = joints[i].localRotation;
            faceAxis = head.InverseTransformDirection(transform.forward);
            CalibrateFingers(fingersA, handA, out fingerRestsA, out fingerAxesA);
            CalibrateFingers(fingersB, handB, out fingerRestsB, out fingerAxesB);
        }

        private static void CalibrateFingers(Transform[] bones, Transform wrist, out Quaternion[] rest, out Vector3[] axes)
        {
            rest = new Quaternion[bones.Length];
            axes = new Vector3[bones.Length];
            Vector3 palm = (bones[3].position + bones[6].position + bones[9].position + bones[12].position) * .25f;
            for (int index = 0; index < bones.Length; index++)
            {
                Transform bone = bones[index];
                rest[index] = bone.localRotation;
                Vector3 segment = index % 3 != 2 ? bones[index + 1].position - bone.position :
                    bone.position - bones[index - 1].position;
                Vector3 flex = Vector3.Cross(segment, palm - wrist.position + wrist.up * .10f);
                axes[index] = bone.InverseTransformDirection(flex.normalized);
            }
        }

        public void ResetStride()
        {
            steps[0] = steps[1] = int.MinValue;
            previousTime = 0f;
        }

        public void Pose(Vector3 floor, Vector3 forward, float time, float height, float activity, Vector3? jamb = null,
            float catchAmount = 0f, bool narrow = false, float headYaw = 0f)
        {
            float gait = time * CrawlCyclesPerSecond * Mathf.PI * 2f;
            float weight = Mathf.Clamp01(activity) * (narrow ? .6f : 1f);
            float transfer = Mathf.Sin(gait - .20f);
            float compression = .5f + .5f * Mathf.Cos(gait * 2f - .35f);
            float tilt = Mathf.Lerp(84f - 2.1f * compression * weight, 66f, catchAmount);
            float gape = (Mathf.Sin(time * 17f) * 5f + 8f) * activity + catchAmount * 13f;
            Quaternion aim = SetBase(floor, forward, height, tilt, -43f - catchAmount * 12f,
                headYaw, gape, neckKick: .09f * compression * weight, roll: 2.8f * transfer * weight);
            // Put the cabinet's mass over the planted hand, then counter-rotate the head so it
            // stays level: the head lag is what sells the weight of the crawl.
            transform.position += aim * (Vector3.right * (.034f * transfer * weight) -
                Vector3.up * (.009f * compression * weight));
            head.rotation = Quaternion.AngleAxis(-3.4f * transfer * weight, aim * Vector3.up) * head.rotation;
            mouthForward = head.TransformDirection(faceAxis);
            float trackWidth = narrow ? .235f : .42f;
            PlaceArm(0, upperA, elbowA, handA, fingersA, fingerRestsA, fingerAxesA, floor, aim, trackWidth, time, activity, null);
            PlaceArm(1, upperB, elbowB, handB, fingersB, fingerRestsB, fingerAxesB, floor, aim, -trackWidth, time, activity, jamb);
            previousTime = time;
        }

        // Cinematic contact poses use world-space marks. The same skeleton, cabinet and digit chains drive gameplay.
        public void Perform(Vector3 floor, Vector3 forward, float height, float tilt, float pitch, float yaw,
            float gape, Vector3? palmA, Vector3? palmB, float fingers, bool braceA = false, bool braceB = false, float neckKick = 0f)
        {
            Quaternion aim = SetBase(floor, forward, height, tilt, pitch, yaw, gape, neckKick);
            if (palmA.HasValue) ContactArm(upperA, elbowA, handA, fingersA, fingerRestsA, fingerAxesA,
                palmA.Value, .48f, aim, fingers, braceA);
            if (palmB.HasValue) ContactArm(upperB, elbowB, handB, fingersB, fingerRestsB, fingerAxesB,
                palmB.Value, -.48f, aim, fingers, braceB);
        }

        public float WindowMinGap { get; private set; }
        public float WindowGap { get; private set; }

        // Window-only constraints. Arm labels refer to the imported rig, not screen sides.
        public void PerformWindow(Vector3 floor, Transform window, float height, float tilt, float pitch,
            float yaw, float gape, Vector3 left, Vector3 right, float fingers, float neckKick, int strikingSide, float roll)
        {
            Quaternion aim=SetBase(floor,window.forward,height,tilt,pitch,yaw,gape,neckKick,roll);
            bool aRight=Vector3.Dot(upperA.position-upperB.position,window.right)>0f;
            float a=BraceWindow(upperA,elbowA,handA,fingersA,fingerRestsA,fingerAxesA,
                aRight ? right : left,aRight ? 1 : -1,aim,fingers,window);
            float b=BraceWindow(upperB,elbowB,handB,fingersB,fingerRestsB,fingerAxesB,
                aRight ? left : right,aRight ? -1 : 1,aim,fingers,window);
            WindowMinGap=Mathf.Min(a,b);
            WindowGap=strikingSide==0 ? Mathf.Max(a,b) : ((strikingSide>0)==aRight ? a : b);
        }

        private float BraceWindow(Transform shoulder, Transform elbow, Transform wrist, Transform[] digits,
            Quaternion[] rest, Vector3[] axes, Vector3 target, int side, Quaternion aim, float curl, Transform window)
        {
            Vector3 normal=window.forward;
            float goal=Mathf.Min(-.022f,Vector3.Dot(target-window.position,normal)+.018f);
            float depth=0f;
            for (int pass=0;pass<3;pass++)
            {
                ContactArm(shoulder,elbow,wrist,digits,rest,axes,target,side,aim,curl,true);
                depth=Vector3.Dot(wrist.position-window.position,normal);
                for (int i=0;i<digits.Length;i++)
                {
                    Vector3 tip=digits[i].position;
                    if (i%3==2) tip+=(tip-digits[i-1].position)*.7f;
                    depth=Mathf.Max(depth,Vector3.Dot(tip-window.position,normal));
                }
                if (Mathf.Abs(goal-depth)<.003f) break;
                target+=normal*Mathf.Clamp(goal-depth,-.25f,.08f);
            }
            return -depth;
        }

        private Quaternion SetBase(Vector3 floor, Vector3 forward, float height, float tilt, float pitch,
            float yaw, float gape, float neckKick = 0f, float roll = 0f)
        {
            Vector3 heading = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (heading.sqrMagnitude < .5f) heading = Vector3.forward;
            Quaternion aim = Quaternion.LookRotation(heading, Vector3.up);
            transform.SetPositionAndRotation(floor, aim * Quaternion.Euler(tilt, 0, roll));
            for (int i = 0; i < joints.Length; i++) joints[i].localRotation = rests[i];

            float bottom = float.PositiveInfinity;
            for (int index = 0; index < 8; index++)
            {
                Vector3 corner = new((index & 1) == 0 ? cabinetMin.x : cabinetMax.x,
                    (index & 2) == 0 ? cabinetMin.y : cabinetMax.y, (index & 4) == 0 ? cabinetMin.z : cabinetMax.z);
                bottom = Mathf.Min(bottom, model.TransformPoint(corner).y);
            }
            transform.position += Vector3.up * (floor.y - bottom + .018f + height);
            neck.rotation = Quaternion.AngleAxis(-17f * neckKick, aim * Vector3.right) * neck.rotation;
            head.rotation = Quaternion.AngleAxis(yaw, Vector3.up) *
                Quaternion.AngleAxis(pitch, aim * Vector3.right) * head.rotation;
            mouthForward = head.TransformDirection(faceAxis);
            jaw.rotation = Quaternion.AngleAxis(gape, Quaternion.AngleAxis(yaw, Vector3.up) * (aim * Vector3.right)) * jaw.rotation;
            return aim;
        }

        private void ContactArm(Transform upper, Transform elbow, Transform wrist, Transform[] fingers,
            Quaternion[] rest, Vector3[] axes, Vector3 palm, float side, Quaternion aim, float closure, bool brace)
        {
            if (!brace) palm = KeepPalmForward(upper.position, palm, aim, side);
            palm = KeepHandInReachVolume(upper.position, palm, brace);
            Vector3 pole = aim * new Vector3(Mathf.Sign(side) * .42f, .85f, .17f);
            SolveArm(upper, elbow, wrist, palm, pole, aim, brace);
            for (int i = 0; i < fingers.Length; i++)
            {
                float flex = Mathf.Lerp(5f, i % 3 == 0 ? 46f : 33f, closure);
                fingers[i].localRotation = rest[i] * Quaternion.AngleAxis(flex, axes[i]);
            }
        }

        private void PlaceArm(int index, Transform upper, Transform elbow, Transform wrist, Transform[] fingers,
            Quaternion[] fingerRest, Vector3[] fingerAxes, Vector3 floor, Quaternion aim, float side,
            float clock, float activity, Vector3? jamb)
        {
            float phase = clock * CrawlCyclesPerSecond + index * .5f;
            int stride = Mathf.FloorToInt(phase);
            float fraction = phase - stride;
            Vector3 rest = floor + aim * new Vector3(side, .068f, .72f);
            bool newContact = false;
            if (steps[index] != stride || clock < previousTime)
            {
                newContact = steps[index] != int.MinValue && clock >= previousTime && activity > .2f && !jamb.HasValue;
                steps[index] = stride;
                plants[index] = rest + aim * new Vector3(0, 0, .18f);
                if (newContact) newContact = GroundPlant(ref plants[index]);
            }
            Vector3 point = plants[index];
            if (fraction > .59f)
            {
                float swing = Mathf.InverseLerp(.59f, 1f, fraction);
                point = Vector3.Lerp(point, rest + aim * new Vector3(0f, 0f, .18f), swing);
                point.y += Mathf.Sin(swing * Mathf.PI) * .15f;
            }
            point = Vector3.Lerp(rest, point, Mathf.Clamp01(activity));
            // Absorb the plant: the palm sinks a few millimetres after contact and recovers.
            if (!jamb.HasValue && fraction < .22f)
                point.y -= .007f * Mathf.Sin(fraction / .22f * Mathf.PI) * Mathf.Clamp01(activity);
            if (jamb.HasValue) point = jamb.Value;

            if (!jamb.HasValue) point = KeepPalmForward(upper.position, point, aim, side);
            Vector3 pole = aim * new Vector3(Mathf.Sign(side) * .36f, .83f, .21f);
            point = KeepHandInReachVolume(upper.position, point, jamb.HasValue);
            SolveArm(upper, elbow, wrist, point, pole, aim, jamb.HasValue);
            Vector3 solvedPalm = wrist.position + aim * (Vector3.forward * .070f) - Vector3.up * .028f;
            if (newContact && (plants[index] - solvedPalm).sqrMagnitude < .024f &&
                metal != null && metal.isActiveAndEnabled && plantSound != null)
            {
                metal.transform.position = plants[index];
                metal.pitch = index == 0 ? .84f : .91f;
                metal.PlayOneShot(plantSound, Mathf.Lerp(.16f, .27f, activity));
            }
            // Digits close on the floor at the plant and open again through the swing, so the
            // palm does not read as a rigid paddle dragging across the tiles.
            float swingOpen = fraction > .59f ? Mathf.InverseLerp(.59f, .78f, fraction) : 0f;
            for (int i = 0; i < fingers.Length; i++)
            {
                float flex = jamb.HasValue ? (i % 3 == 0 ? 44f : 32f) : Mathf.Lerp(18f, 4f, swingOpen);
                fingers[i].localRotation = fingerRest[i] * Quaternion.AngleAxis(flex, fingerAxes[i]);
            }
        }

        private bool GroundPlant(ref Vector3 point)
        {
            int hitCount = Physics.RaycastNonAlloc(point + Vector3.up * .20f, Vector3.down, handHits, .41f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                var hit = handHits[i];
                if (hit.collider == null || hit.collider is CharacterController || hit.transform.IsChildOf(transform) ||
                    hit.normal.y < .64f || hit.distance >= nearest) continue;
                nearest = hit.distance;
            }
            if (float.IsPositiveInfinity(nearest)) return false;
            point.y += .268f - nearest;
            return true;
        }

        private static Vector3 KeepPalmForward(Vector3 shoulder, Vector3 palm, Quaternion frame, float side)
        {
            Vector3 forward = frame * Vector3.forward;
            Vector3 outward = frame * Vector3.right * Mathf.Sign(side);
            Vector3 shoulderToPalm = palm - shoulder;
            palm += forward * Mathf.Max(0f, .12f - Vector3.Dot(shoulderToPalm, forward));
            palm += outward * Mathf.Max(0f, -.055f - Vector3.Dot(shoulderToPalm, outward));
            return palm;
        }

        private Vector3 KeepHandInReachVolume(Vector3 shoulder, Vector3 palm, bool brace)
        {
            Vector3 offset = palm - shoulder;
            if (offset.sqrMagnitude < .003f) return palm;
            float clearance = offset.magnitude;
            Vector3 direction = offset / clearance;
            int count = Physics.SphereCastNonAlloc(shoulder, .045f, direction, handHits, clearance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = handHits[i];
                if (hit.collider == null || hit.transform.IsChildOf(transform) || hit.collider is CharacterController) continue;
                clearance = Mathf.Min(clearance, Mathf.Max(0, hit.distance - (brace ? .004f : .016f)));
            }
            return shoulder + direction * clearance;
        }

        private void SolveArm(Transform shoulder, Transform elbow, Transform wrist, Vector3 palm, Vector3 pole, Quaternion frame, bool brace)
        {
            Vector3 desiredPalmDirection = frame * Vector3.forward;
            Vector3 handGoal = palm - desiredPalmDirection * .070f + Vector3.up * .028f;
            Vector3 start = shoulder.position;
            float upperLength = Vector3.Distance(start, elbow.position);
            float lowerLength = Vector3.Distance(elbow.position, wrist.position);
            Vector3 delta = handGoal - start;
            if (delta.sqrMagnitude < 1e-6f || upperLength < .01f || lowerLength < .01f) return;
            Vector3 axis = delta.normalized;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(upperLength - lowerLength) + .012f, upperLength + lowerLength - .015f);
            float along = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * distance);
            float across = Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
            Vector3 bend = Vector3.ProjectOnPlane(pole, axis).normalized;
            Vector3 mid = start + axis * along;
            Vector3 joint = mid + bend * across;
            if (!brace)
            {
                // Probe the elbow arc as well as the wrist path. There is no collider on the elbow bone itself.
                var safe = BodyClearance.Sweep(mid, joint, .095f, transform, handHits);
                if ((safe - joint).sqrMagnitude > .002f)
                {
                    Vector3 forwardBend = Vector3.ProjectOnPlane(bend + frame * Vector3.forward, axis).normalized;
                    Vector3 candidate = mid + forwardBend * across;
                    if ((BodyClearance.Sweep(mid, candidate, .095f, transform, handHits) - candidate).sqrMagnitude < .002f)
                        joint = candidate;
                }
            }
            shoulder.rotation = Quaternion.FromToRotation(elbow.position - start, joint - start) * shoulder.rotation;
            elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position, start + axis * distance - elbow.position) * elbow.rotation;
            Vector3 bindPalmDirection = ((wrist.GetChild(0).position - wrist.position).normalized +
                (wrist.GetChild(wrist.childCount - 1).position - wrist.position).normalized).normalized;
            if (brace) desiredPalmDirection = (desiredPalmDirection + Vector3.up * .35f).normalized;
            wrist.rotation = Quaternion.RotateTowards(wrist.rotation,
                Quaternion.FromToRotation(bindPalmDirection, desiredPalmDirection) * wrist.rotation, 88f);
        }
    }
}
