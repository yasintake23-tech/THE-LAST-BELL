using System;
using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Cinematics
{
    public sealed class MatenFirstContact : MonoBehaviour
    {
        public const float ScanDuration = 7f;
        public const int ScanAfterLine = 5;
        public const int ClosingLine = 17;
        public const int TotalLines = 19;
        private const string Scanned = "MatenFirstScan";
        public const string Complete = "MatenFirstContactFinished";
        private static readonly string[] LineFlags = MakeFlags();

        [Serializable]
        public sealed class Line
        {
            public string id, speaker, text, direction, cue;
            public string[] pages;
            public float[] pageEnds;
            public AudioClip clip;
            public bool temporary;
            public float interruptAt;
        }

        [Serializable]
        public sealed class Script
        {
            public Line[] lines;
        }

        [SerializeField] private Line[] lines;
        [SerializeField] private MatenLighting power;
        [SerializeField] private ChapterDialogue dialogue;
        [SerializeField] private ChapterObjectiveManager objective;
        [SerializeField] private Transform spot, scanGaze, hatchLeft, hatchRight, optics, playerRoot;
        [SerializeField] private AudioSource[] speakers, ambience;
        [SerializeField] private AudioSource playerVoice, mechanism;
        [SerializeField] private AudioClip hatchSound, scanSound;
        [SerializeField] private Light greenLight;
        [SerializeField] private ParticleSystem dust;
        private FirstPersonController actor;
        private CharacterController capsule;
        private InteractionFocus focus;
        private Coroutine routine;
        private AudioSource speaking;
        private bool backgrounded, opened, blocked, temporaryNoticeShown;
        private float[] normalVolume;
        private float nextCheck;
        private int cursor;
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private readonly Vector3[] route = new Vector3[2];
        private bool waitingForScan, finished;
        public bool OwnsObjective => opened || waitingForScan || routine != null || finished;
        public bool IsConfigured => lines?.Length == TotalLines && power != null && spot != null &&
            speakers?.Length >= 2 && playerVoice != null && greenLight != null && hatchLeft != null && hatchRight != null &&
            scanGaze != null && optics != null && dust != null && mechanism != null && scanSound != null && playerRoot != null;

        public void Configure(Line[] script, MatenLighting lighting, ChapterDialogue subtitles, ChapterObjectiveManager objectives,
            Transform player, AudioSource voice, AudioSource[] wallSpeakers, AudioSource[] ambient,
            Transform floor, Transform gaze, Transform left, Transform right, Transform scanner,
            Light beam, ParticleSystem particles, AudioSource motor, AudioClip doorClip, AudioClip scanClip)
        {
            lines = script; power = lighting; dialogue = subtitles; objective = objectives;
            playerRoot = player; playerVoice = voice; speakers = wallSpeakers; ambience = ambient;
            spot = floor; scanGaze = gaze; hatchLeft = left; hatchRight = right; optics = scanner; greenLight = beam;
            dust = particles; mechanism = motor; hatchSound = doorClip; scanSound = scanClip;
        }

        private static string[] MakeFlags()
        {
            var flags = new string[TotalLines];
            for (int i = 0; i < flags.Length; i++) flags[i] = "MatenFirstLine" + (i + 1);
            return flags;
        }

        private void Awake()
        {
            actor = playerRoot.GetComponent<FirstPersonController>();
            capsule = actor.GetComponent<CharacterController>();
            normalVolume = new float[ambience.Length];
            for (int i = 0; i < ambience.Length; i++) normalVolume[i] = ambience[i].volume;
        }

        private void OnEnable() => ReadCheckpoint();

        private void ReadCheckpoint()
        {
            cursor = 0;
            while (cursor < TotalLines && HattesProgress.Has(LineFlags[cursor])) cursor++;
            finished = HattesProgress.Has(Complete);
            waitingForScan = cursor == ScanAfterLine && !HattesProgress.Has(Scanned);
            blocked = false;
            nextCheck = 0f;
            // The approved sequence ends with the housing shut and the scan light off. A
            // completed save is restored in that state and the scan is never replayed.
            opened = false;
            if (hatchLeft != null && hatchRight != null && optics != null && greenLight != null)
                SetScanner(0f, false);
        }

        internal static void ClearSavedProgress()
        {
            HattesProgress.Clear(Scanned);
            HattesProgress.Clear(Complete);
            foreach (string line in LineFlags) HattesProgress.Clear(line);
        }

        internal static void PrepareProgressForDeveloper(int stage)
        {
            int startingLine = stage >= 25 ? TotalLines : stage switch { 22 or 23 => ScanAfterLine, 24 => ClosingLine, _ => 0 };
            for (int i = 0; i < TotalLines; i++) HattesProgress.SetForTest(LineFlags[i], i < startingLine);
            HattesProgress.SetForTest(Scanned, stage >= 23);
            HattesProgress.SetForTest(Complete, stage >= 25);
        }

        internal void ResetForDeveloper()
        {
            if (!DeveloperTestSession.Active) return;
            StopSequence();
            ReadCheckpoint();
        }

        private void OnApplicationPause(bool paused) => backgrounded = paused;
        private bool Paused => backgrounded || Time.timeScale <= 0f;

        private void Update()
        {
            if (actor == null) return;
            UpdateMix();
            if (routine != null || Paused || Time.time < nextCheck) return;
            nextCheck = Time.time + .3f;
            if (!power.IsRestored || !FacilityLift.ReceptionEnteredThisSession || !InReception()) return;
            if (finished)
            {
                return;
            }
            if (actor.GetComponent<InteractionFocus>() is { IsFocused: true } || !actor.AllowMovement ||
                (dialogue != null && dialogue.IsSpeaking)) return;
            if (blocked && !CanWalkToSpot(out _)) return;
            routine = StartCoroutine(PlaySequence());
        }

        private bool InReception()
        {
            Vector3 p = transform.InverseTransformPoint(actor.transform.position);
            return Mathf.Abs(p.x) < 13.75f && p.y > -.25f && p.y < 3f && p.z > .2f && p.z < 25.95f;
        }

        private IEnumerator PlaySequence()
        {
            yield return null;
            waitingForScan = true;
            if (cursor < ScanAfterLine)
            {
                objective.SetFinaleObjective("MATEN’i dinle.");
                while (cursor < ScanAfterLine)
                {
                    if (lines[cursor].cue == "Reveal" && !opened) StartCoroutine(AnimateScanner(true));
                    yield return Speak(lines[cursor]);
                    CheckpointLine();
                }
            }
            if (!HattesProgress.Has(Scanned))
            {
                if (!opened) yield return AnimateScanner(true);
                objective.SetFinaleObjective("Yeşil tarama ışığına geç.");
                yield return WalkAndScan();
                if (!HattesProgress.Has(Scanned))
                {
                    objective.SetFinaleObjective("Yeşil tarama ışığına yaklaş.");
                    blocked = true;
                    routine = null;
                    yield break;
                }
            }
            objective.SetFinaleObjective("MATEN’i dinle.");
            while (cursor < TotalLines)
            {
                yield return Speak(lines[cursor]);
                CheckpointLine();
            }
            HattesProgress.Commit(Complete);
            finished = true;
            waitingForScan = false;
            objective.SetFinaleObjective("Işığı takip et.");
            routine = null;
        }

        private void CheckpointLine() => HattesProgress.Commit(LineFlags[cursor++]);

        private IEnumerator Speak(Line line)
        {
            while (Paused || !InReception()) yield return null;
            if (line.temporary && !temporaryNoticeShown)
            {
                temporaryNoticeShown = true;
                actor.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Geçici seslendirme yapay zekâyla üretilmiştir.");
            }
            var source = line.speaker == "Maten" ? ClosestSpeaker() : playerVoice;
            if (line.clip == null || source == null)
            {
                Debug.LogError($"MATEN: Ses kaydı bulunamadı: {line.id}");
                yield break;
            }
            source.clip = line.clip;
            source.volume = dialogue != null ? dialogue.DialogueVolume : 1f;
            speaking = source;
            source.Play();
            dialogue?.ShowSpatialSubtitles(source, Subtitles(line), large: true);
            bool paused = false;
            while (Paused || source.isPlaying)
            {
                if (Paused != paused)
                {
                    paused = Paused;
                    if (paused) source.Pause(); else source.UnPause();
                }
                source.volume = dialogue != null ? dialogue.DialogueVolume : 1f;
                yield return null;
                if (paused && !Paused) { source.UnPause(); paused = false; }
            }
            speaking = null;
            dialogue?.ShowSpatialSubtitles(null, null);
            float gap = line.id == "MATEN_008_Warning" ? .92f : .32f;
            for (float t = 0f; t < gap;) { yield return null; t += Delta; }
        }

        internal static SubtitleSegment[] Subtitles(Line line)
        {
            if (line.pages == null || line.pages.Length == 0 || line.pageEnds?.Length != line.pages.Length)
                return new[] { new SubtitleSegment(0f, line.clip.length, line.speaker + " — " + line.text) };
            var result = new SubtitleSegment[line.pages.Length];
            float start = 0f;
            for (int i = 0; i < result.Length; i++)
            {
                float end = i + 1 == result.Length ? line.clip.length : line.pageEnds[i] * line.clip.length;
                result[i] = new SubtitleSegment(start, end, line.speaker + " — " + line.pages[i]);
                start = end;
            }
            return result;
        }

        private AudioSource ClosestSpeaker()
        {
            var best = speakers[0];
            float distance = float.PositiveInfinity;
            foreach (var candidate in speakers)
            {
                float d = (candidate.transform.position - playerRoot.position).sqrMagnitude;
                if (d >= distance) continue;
                best = candidate; distance = d;
            }
            return best;
        }

        private void UpdateMix()
        {
            float gain = speaking == null ? 1f : Mathf.Lerp(1f, .60f, speaking.volume);
            for (int i = 0; i < ambience.Length; i++)
                ambience[i].volume = Mathf.MoveTowards(ambience[i].volume, normalVolume[i] * gain,
                    normalVolume[i] * Time.unscaledDeltaTime * 2.6f);
        }

        private float Delta => Paused ? 0f : Time.deltaTime;

        private IEnumerator AnimateScanner(bool reveal)
        {
            if (reveal) opened = true;
            if (mechanism != null && hatchSound != null) mechanism.PlayOneShot(hatchSound, .44f);
            float duration = reveal ? 1.28f : .96f;
            for (float t = 0f; t < duration; t += Delta)
            {
                float blend = Mathf.SmoothStep(0f, 1f, t / duration);
                SetScanner(reveal ? blend : 1f - blend, reveal);
                yield return null;
            }
            opened = reveal;
            SetScanner(reveal ? 1f : 0f, reveal);
        }

        private void SetScanner(float opening, bool illuminate)
        {
            hatchLeft.localRotation = Quaternion.Euler(0f, 0f, -93f * opening);
            hatchRight.localRotation = Quaternion.Euler(0f, 0f, 93f * opening);
            optics.localPosition = Vector3.up * Mathf.Lerp(.065f, -.29f, Mathf.InverseLerp(.4f, 1f, opening));
            bool visible = illuminate && opening > .61f;
            greenLight.enabled = visible;
            greenLight.intensity = 7f * Mathf.InverseLerp(.61f, 1f, opening);
            if (dust == null) return;
            if (visible && !dust.isPlaying) dust.Play();
            else if (!visible && dust.isPlaying) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private IEnumerator WalkAndScan()
        {
            if (!CanWalkToSpot(out int count)) yield break;
            focus = InteractionFocus.Begin(actor.gameObject, scanGaze, this, reserveHeading: true);
            if (focus == null) yield break;
            actor.SetCrouch(false);
            bool arrived = true;
            for (int i = 0; i < count; i++)
            {
                Vector3 target = route[i];
                focus.AlignOnce(target);
                for (float t = 0f; focus.HeadingError > 12f && t < 1.4f; t += Delta) yield return null;
                float stalled = 0f;
                for (float t = 0f; PlanarDistance(target) > .09f && t < 25f && stalled < 1f; t += Delta)
                {
                    float remaining = PlanarDistance(target);
                    if (Delta > 0f) focus.MoveTowards(target, Mathf.Lerp(.32f, .88f, Mathf.Clamp01(remaining * 1.7f)), Delta);
                    stalled = remaining - PlanarDistance(target) < .0005f ? stalled + Delta : 0f;
                    yield return null;
                }
                if (PlanarDistance(target) > .15f) { arrived = false; break; }
            }
            if (arrived)
            {
                objective.SetFinaleObjective("Tarama tamamlanıyor.");
                mechanism.clip = scanSound;
                mechanism.loop = true;
                if (scanSound != null) mechanism.Play();
                bool wasPaused = false;
                for (float t = 0f; t < ScanDuration; t += Delta)
                {
                    if (Paused != wasPaused) { wasPaused = Paused; if (Paused) mechanism.Pause(); else mechanism.UnPause(); }
                    greenLight.intensity = 6f + 1.85f * (.5f + .5f * Mathf.Sin(t * 3.2f));
                    yield return null;
                }
                mechanism.Stop();
                mechanism.loop = false;
                greenLight.enabled = false;
                dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                HattesProgress.Commit(Scanned);
                ReleaseMovement();
                // The scan is finished: shut the hatch with the same mechanical travel sound
                // and leave the optics dark. The live state now matches a restored save.
                yield return AnimateScanner(false);
            }
            ReleaseMovement();
        }

        private float PlanarDistance(Vector3 target) =>
            Vector3.ProjectOnPlane(target - actor.transform.position, Vector3.up).magnitude;

        private bool CanWalkToSpot(out int count)
        {
            count = 0;
            if (!InReception() || capsule == null) return false;
            Vector3 start = actor.transform.position, end = spot.position;
            if (ClearWalk(start, end)) { route[count++] = end; return true; }
            Vector3 from = transform.InverseTransformPoint(start), to = transform.InverseTransformPoint(end);
            Vector3 first = transform.TransformPoint(new Vector3(to.x, from.y, from.z));
            Vector3 second = transform.TransformPoint(new Vector3(from.x, from.y, to.z));
            if (ClearWalk(start, first) && ClearWalk(first, end)) route[count++] = first;
            else if (ClearWalk(start, second) && ClearWalk(second, end)) route[count++] = second;
            else return false;
            route[count++] = end;
            return true;
        }

        private bool ClearWalk(Vector3 from, Vector3 to)
        {
            Vector3 offset = Vector3.ProjectOnPlane(to - from, Vector3.up);
            float distance = offset.magnitude;
            if (distance < .08f) return true;
            float radius = capsule.radius * .94f;
            int count = Physics.CapsuleCastNonAlloc(from + Vector3.up * (radius + .09f),
                from + Vector3.up * Mathf.Max(radius + .09f, 1.78f - radius), radius,
                offset / distance, hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!hits[i].transform.IsChildOf(actor.transform)) return false;
            return count < hits.Length;
        }

        private void ReleaseMovement()
        {
            if (focus != null && focus.IsOwnedBy(this)) focus.End();
            focus = null;
        }

        private void OnDisable() => StopSequence();

        private void StopSequence()
        {
            StopAllCoroutines();
            routine = null;
            if (speaking != null) { speaking.Stop(); dialogue?.ShowSpatialSubtitles(null, null); }
            speaking = null;
            mechanism?.Stop();
            ReleaseMovement();
            if (greenLight != null && dust != null && optics != null && hatchLeft != null && hatchRight != null)
                SetScanner(0f, false);
            opened = waitingForScan = false;
            if (normalVolume != null)
                for (int i = 0; i < ambience.Length; i++) if (ambience[i] != null) ambience[i].volume = normalVolume[i];
        }
    }
}
