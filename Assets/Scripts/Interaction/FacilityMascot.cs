using System;
using TheLastBell.Gameplay;
using UnityEngine;

namespace TheLastBell.Interaction
{
    public sealed class FacilityMascot : MonoBehaviour
    {
        [Serializable]
        public struct Phrase
        {
            public SubtitleSegment subtitle;
            public Vector3 head;
            public float armA, armB, curl, emphasis;
            public Phrase(float start, float end, string line, Vector3 look, float a, float b, float fingers, float beat)
            {
                subtitle = new SubtitleSegment(start, end, line);
                head = look; armA = a; armB = b; curl = fingers; emphasis = beat;
            }
        }

        [SerializeField] private Transform lift, neck, head, jaw, earA, earB;
        [SerializeField] private Transform shoulderA, shoulderB, elbowA, elbowB, wristA, wristB;
        [SerializeField] private Transform[] fingersA, fingersB;
        [SerializeField] private AudioSource speaker, servos;
        [SerializeField] private AudioClip wake, tick, failure;
        [SerializeField] private ChapterDialogue subtitles;
        [SerializeField] private Phrase[] phrases;
        [SerializeField] private TextAsset sampleEnvelope;
        private Transform[] joints;
        private Quaternion[] neutral, motionBases;
        private Vector3 liftRest, liftStroke;
        private Transform observer;
        private byte[] vocal;
        private SubtitleSegment[] lines;
        private int lastPhrase = -1;
        private float elapsed;
        private float progress;
        private float jawOpening;
        private bool running, started, paused;
        // Each phrase has a midpoint gesture independent of its lip-sync metadata.
        // Values are torso yaw, left elbow, right elbow, left shoulder yaw, right shoulder yaw.
        private static readonly Vector3[] BodyAndElbows =
        {
            new(0,14,12), new(0,34,32), new(-8,28,45), new(9,53,14),
            new(-11,17,60), new(11,48,21), new(-8,24,39), new(7,66,12),
            new(-6,37,41), new(0,55,48), new(12,53,44), new(0,32,31),
            new(-12,20,62), new(8,43,17), new(0,40,42), new(-7,23,36)
        };
        private static readonly Vector2[] ShoulderTurns =
        {
            new(-5,5), new(-23,23), new(-16,11), new(15,8),
            new(-6,28), new(-24,-15), new(-18,8), new(16,9),
            new(-17,19), new(17,-16), new(22,15), new(7,-5),
            new(-5,-28), new(14,-6), new(-27,26), new(-11,15)
        };
        private Quaternion torsoNeutral;
        private Quaternion torsoBasis;

        private const float ActivationLead = .85f;
        private static readonly float[] GreetingBeats = { 2.95f, 3.45f, 3.83f };
        private const float ShutdownTail = 1.38f;
        public bool Finished => started && !running;
        public float Progress => progress;
        public bool IsConfigured => lift != null && neck != null && head != null && jaw != null && earA != null && earB != null &&
            shoulderA != null && shoulderB != null && elbowA != null && elbowB != null && wristA != null && wristB != null &&
            fingersA?.Length == 15 && fingersB?.Length == 15 &&
            Array.TrueForAll(fingersA, joint => joint != null) && Array.TrueForAll(fingersB, joint => joint != null) &&
            speaker != null && speaker.clip != null && subtitles != null && phrases?.Length > 10 && sampleEnvelope != null;
        public Phrase[] Timeline => phrases;
        public float SongDuration => speaker != null && speaker.clip != null ? speaker.clip.length : 0f;

        public void Configure(Transform model, AudioSource voice, AudioSource motor, ChapterDialogue display,
            AudioClip relay, AudioClip click, AudioClip cut, Phrase[] timeline, TextAsset envelope)
        {
            lift = Find(model, "TorsoLift"); neck = Find(model, "MascotNeck");
            head = Find(model, "MascotHead"); jaw = Find(model, "MascotJaw");
            earA = Find(model, "EarA"); earB = Find(model, "EarB");
            shoulderA = Find(model, "UpperA"); shoulderB = Find(model, "UpperB");
            elbowA = Find(model, "ElbowA"); elbowB = Find(model, "ElbowB");
            wristA = Find(model, "WristA"); wristB = Find(model, "WristB");
            fingersA = new Transform[15]; fingersB = new Transform[15];
            for (int i = 0; i < 15; i++)
            {
                fingersA[i] = Find(model, $"bone_{10 + i}");
                fingersB[i] = Find(model, $"bone_{29 + i}");
            }
            speaker = voice; servos = motor; subtitles = display; wake = relay;
            tick = click; failure = cut; phrases = timeline; sampleEnvelope = envelope;
        }

        private static Transform Find(Transform parent, string id)
        {
            if (parent.name == id) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = Find(parent.GetChild(i), id);
                if (found != null) return found;
            }
            return null;
        }

        private void Awake()
        {
            joints = new[] { neck, head, jaw, earA, earB, shoulderA, shoulderB, elbowA, elbowB, wristA, wristB };
            neutral = new Quaternion[joints.Length + 30];
            motionBases = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++)
            {
                if (joints[i] == null) continue;
                neutral[i] = joints[i].localRotation;
                motionBases[i] = Quaternion.Inverse(joints[i].rotation) * transform.rotation;
            }
            for (int i = 0; i < 15; i++)
            {
                if (fingersA[i] != null) neutral[joints.Length + i] = fingersA[i].localRotation;
                if (fingersB[i] != null) neutral[joints.Length + 15 + i] = fingersB[i].localRotation;
            }
            if (lift != null)
            {
                liftRest = lift.localPosition;
                torsoNeutral = lift.localRotation;
                torsoBasis = Quaternion.Inverse(lift.rotation) * transform.rotation;
                liftStroke = lift.parent.InverseTransformVector(transform.up * .14f);
            }
            vocal = sampleEnvelope != null ? sampleEnvelope.bytes : Array.Empty<byte>();
            lines = new SubtitleSegment[phrases.Length];
            for (int i = 0; i < phrases.Length; i++) lines[i] = phrases[i].subtitle;
            Apply(0f, -1f, -1, 0f, 0f, true);
        }

        internal void ResetForDeveloper()
        {
            if (!TheLastBell.Gameplay.DeveloperTestSession.Active) return;
            speaker.Stop();
            speaker.timeSamples = 0;
            servos.Stop();
            started = running = paused = false;
            progress = elapsed = 0f;
            lastPhrase = -1;
            observer = null;
            subtitles?.ShowSpatialSubtitles(null, null);
            Apply(0f, -1f, -1, 0f, 0f, true);
        }

        public void Begin(Transform player)
        {
            if (started) return;
            started = running = true;
            observer = player;
            if (wake != null) servos.PlayOneShot(wake, .36f);
        }

        public void SetPaused(bool pause)
        {
            if (paused == pause) return;
            paused = pause;
            if (pause) { speaker.Pause(); servos.Pause(); }
            else { speaker.UnPause(); servos.UnPause(); }
        }

        private void Update()
        {
            if (!running || paused) return;
            float previous = elapsed;
            elapsed += Time.deltaTime;
            if (previous < ActivationLead && elapsed >= ActivationLead && speaker.clip != null)
            {
                speaker.volume = .78f;
                speaker.Play();
                subtitles?.ShowSpatialSubtitles(speaker, lines);
            }
            float duration = speaker.clip != null ? speaker.clip.length : 0f;
            float age = elapsed - ActivationLead;
            float showTime = speaker.clip != null && speaker.isPlaying
                ? (float)speaker.timeSamples / speaker.clip.frequency : age;
            progress = Mathf.Clamp01(Mathf.Max(progress, showTime / Mathf.Max(1f, duration)));
            int phrase = -1;
            for (int i = 0; i < phrases.Length; i++)
                if (showTime >= phrases[i].subtitle.start && showTime < phrases[i].subtitle.end) { phrase = i; break; }

            if (phrase >= 0 && phrase != lastPhrase)
            {
                if (tick != null) servos.PlayOneShot(tick, .15f);
                lastPhrase = phrase;
            }
            float unstable = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(duration - 4f, duration, showTime));
            float settled = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(duration - .3f, duration + ShutdownTail, age));
            if (previous < ActivationLead + duration - 1f && age >= duration - 1f && failure != null)
                servos.PlayOneShot(failure, .35f);
            float wakeAmount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / (ActivationLead + .50f)));
            Apply(wakeAmount * (1f - settled), showTime, phrase, unstable * (1f - settled), Time.deltaTime);
            if (age >= duration + ShutdownTail && !speaker.isPlaying)
            {
                running = false;
                progress = 1f;
                subtitles?.ShowSpatialSubtitles(null, null);
                lastPhrase = -1;
                Apply(0f, -1f, -1, 0f, 0f, true);
            }
        }

        private void Apply(float active, float time, int index, float malfunction, float dt, bool immediate = false)
        {
            int gesture = index >= 0 ? index : lastPhrase;
            Phrase cue = gesture >= 0 ? phrases[gesture] : default;
            float phase = gesture >= 0 ? time - cue.subtitle.start : 0f;
            float fraction = gesture >= 0 ? Mathf.InverseLerp(cue.subtitle.start, cue.subtitle.end, time) : 0f;
            float windup = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .22f, fraction));
            float gesturePeak = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, .56f, fraction));
            float settle = Mathf.Lerp(windup * .37f, 1f, gesturePeak);
            // The previous phrase can finish its recoil in silence, then relax
            // all the way back to the neutral pose before the next emphasis.
            if (gesture >= 0 && time > cue.subtitle.end)
                settle *= 1f - Mathf.SmoothStep(0f, 1f, (time - cue.subtitle.end) / 1.15f);
            Vector3 body = gesture >= 0 ? BodyAndElbows[gesture] * settle : Vector3.zero;
            Vector2 shoulders = gesture >= 0 ? ShoulderTurns[gesture] * settle : Vector2.zero;
            float envelope = index >= 0 && vocal.Length > 0
                ? vocal[Mathf.Clamp(Mathf.FloorToInt(time * 40f), 0, vocal.Length - 1)] / 255f : 0f;
            float jawTarget = (envelope * 23f + Mathf.Max(0f, Mathf.Sin(time * 48f)) * malfunction * 4f) * active;
            jawOpening = immediate ? jawTarget : Mathf.MoveTowards(jawOpening, jawTarget,
                dt * (jawTarget > jawOpening ? 230f : 118f));
            float emphasis = index >= 0 ? Mathf.Sin(phase * 10f) * cue.emphasis : 0f;
            if (index == 0)
            {
                // Three distinct servo impulses follow the three opening syllables.
                emphasis = 0f;
                foreach (float beat in GreetingBeats)
                    emphasis += 6f * Mathf.Exp(-Mathf.Pow((time - beat) * 12f, 2f));
            }
            float jitter = Mathf.Sin(time * 48f) * malfunction;
            // Continuous performance: slow breathing, a weight shift and a servo idle keep the
            // rig alive while no line is being delivered.
            float breath = Mathf.Sin(time * 1.9f) * active;
            float sway = Mathf.Sin(time * .57f) * active;
            float idle = Mathf.Sin(time * 7.3f) * .18f * active;
            float blend = immediate ? 1f : 1f - Mathf.Exp(-dt * 11f);
            Vector3 aim = Vector3.zero;
            if (observer != null && active > 0f && gesture >= 0)
            {
                float weight = index == 1 || index == 11 ? 1f : .42f;
                Vector3 relative = transform.InverseTransformPoint(observer.position);
                aim.y = Mathf.Clamp(Mathf.Atan2(relative.x, Mathf.Max(.3f, Mathf.Abs(relative.z))) * Mathf.Rad2Deg, -9f, 9f) * weight;
            }
            if (lift != null)
            {
                lift.localPosition = Vector3.Lerp(lift.localPosition,
                    liftRest + liftStroke * (active - 1f + breath * .028f), blend);
                var rock = torsoBasis * Quaternion.Euler(-body.x * .23f + breath * .6f,
                    body.x * active + sway * 1.3f, -body.x * .18f - sway * .7f) * Quaternion.Inverse(torsoBasis);
                lift.localRotation = Quaternion.Slerp(lift.localRotation, torsoNeutral * rock, blend);
            }
            Joint(0, new Vector3((1f - active) * 9f + breath * .5f, 0, 0), blend);
            Joint(1, (cue.head * settle + aim + new Vector3(emphasis + breath * 1.2f + idle * .5f,
                jitter * 4f + sway * 1.1f, jitter * 2f)) * active +
                new Vector3((1f - active) * 14f, 0, 0), blend);
            Joint(2, new Vector3(jawOpening, 0, 0), immediate ? 1f : 1f - Mathf.Exp(-dt * 22f));
            Joint(3, new Vector3(emphasis * .24f + jitter, 0, -2f * active), blend);
            Joint(4, new Vector3(-emphasis * .19f - jitter, 0, 2f * active), blend);
            float arms = active * (1f - malfunction * (.61f + .19f * Mathf.Abs(Mathf.Sin(time * 4.7f))));
            float leftSweep = Mathf.Clamp(cue.armA * settle, -49f, 28f) + breath * 1.4f;
            float rightSweep = Mathf.Clamp(cue.armB * settle, -49f, 28f) - breath * 1.1f;
            Joint(5, new Vector3((leftSweep + emphasis) * arms * .78f, (shoulders.x + sway) * arms, -leftSweep * arms - 33f * (1f - arms)), blend);
            Joint(6, new Vector3((rightSweep - emphasis) * arms * .78f, (shoulders.y + sway) * arms, rightSweep * arms + 33f * (1f - arms)), blend);
            Joint(7, new Vector3((12f + body.y * arms), 0, -shoulders.x * .32f * arms), blend);
            Joint(8, new Vector3((12f + body.z * arms), 0, -shoulders.y * .32f * arms), blend);
            Joint(9, new Vector3(emphasis * .55f + rightSweep * .18f, sway * 1.7f, -8f * active), blend);
            Joint(10, new Vector3(-emphasis * .55f + leftSweep * .18f, -sway * 1.4f, 8f * active), blend);
            for (int i = 0; i < 15; i++)
            {
                int finger = i / 3;
                float knuckle = i % 3 == 0 ? .63f : 1f;
                float flex = Mathf.Lerp(8f, cue.curl, settle) * active + (1f - active) * 11f;
                float leftFlex = (flex + breath * (1.8f + finger * .65f)) * knuckle;
                float rightFlex = (flex - sway * (1.3f + finger * .58f)) * knuckle;
                if (index == 7 && finger == 1) leftFlex *= .16f;
                Rotate(fingersA[i], joints.Length + i, new Vector3(leftFlex, 0, 0), blend);
                Rotate(fingersB[i], joints.Length + 15 + i, new Vector3(-rightFlex, 0, 0), blend);
            }
        }

        private void Joint(int index, Vector3 degrees, float blend)
        {
            Transform bone = joints[index];
            if (bone == null) return;
            Quaternion basis = motionBases[index];
            Quaternion offset = basis * Quaternion.Euler(degrees) * Quaternion.Inverse(basis);
            bone.localRotation = Quaternion.Slerp(bone.localRotation, neutral[index] * offset, blend);
        }
        private void Rotate(Transform bone, int index, Vector3 degrees, float blend)
        {
            if (bone != null) bone.localRotation = Quaternion.Slerp(bone.localRotation, neutral[index] * Quaternion.Euler(degrees), blend);
        }
    }
}
