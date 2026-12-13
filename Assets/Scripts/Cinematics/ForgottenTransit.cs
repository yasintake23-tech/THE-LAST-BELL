using System;
using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Cinematics
{
    public sealed class ForgottenTransit : MonoBehaviour
    {
        public const int CorridorLength = 120;
        public const int GuidanceCount = 11;
        public const int CorridorLines = 14;
        public const int TotalLines = 18;
        public const string StationFinished = "TransitArrivalFinished";
        private const string ReceptionAuthorized = "TransitReceptionAuthorized";
        private const string StationAuthorized = "TransitStationAuthorized";
        private const string CorridorEntered = "TransitCorridorEntered";
        private const string StationEntered = "TransitStationEntered";
        internal const string StationClosed = "TransitStationClosed";
        private static readonly string[] lineKeys = Keys("TransitLine", TotalLines);
        private static readonly string[] lampKeys = Keys("TransitLamp", GuidanceCount);
        private static readonly int Tint = Shader.PropertyToID("_EmissionColor");

        [Serializable]
        public sealed class Lamp
        {
            public float checkpoint;
            public Light source;
            public Renderer diffuser;
            public int diffuserIndex;
            public ParticleSystem particles;
            public AudioSource relay;
            public float output;
        }

        [SerializeField] private Transform corridor, station, actor;
        [SerializeField] private SecurityAccessDoor receptionDoor, stationDoor;
        [SerializeField] private Lamp receptionLamp;
        [SerializeField] private Lamp[] guidance;
        [SerializeField] private AudioClip relayClip;
        [SerializeField] private ChapterDialogue subtitles;
        [SerializeField] private ChapterObjectiveManager objective;
        [SerializeField] private AudioSource playerVoice;
        [SerializeField] private AudioSource[] corridorSpeakers, stationSpeakers;
        [SerializeField] private MatenFirstContact.Line[] dialogue;
        private MaterialPropertyBlock emission;
        private MetroExpansion metro;
        private AudioSource speaking;
        private Coroutine conversation;
        private bool backgrounded, firstContactReady, receptionAuthorized, stationAuthorized, enteredCorridor, enteredStation, finished, noticed, preparationAnnounced;
        private float arrivalDelay, firstDelay, nextSpatial;
        private int nextLine, clearedLamps, activeLamp = -2, fadingLamp = -2;
        private float fade = 1f, activeStart, fadingStart;
        private string shown;
        private bool Paused => backgrounded || Time.timeScale <= 0f;
        public bool IsConfigured => corridor != null && station != null && receptionDoor != null && stationDoor != null &&
            guidance?.Length == GuidanceCount && dialogue?.Length == TotalLines && receptionLamp?.source != null;

        public void Configure(Transform route, Transform platform, Transform player, SecurityAccessDoor entry, SecurityAccessDoor end,
            Lamp welcome, Lamp[] lamps, AudioClip relay, ChapterDialogue captions, ChapterObjectiveManager tasks,
            AudioSource playerSource, AudioSource[] passagePA, AudioSource[] platformPA, MatenFirstContact.Line[] lines)
        {
            corridor = route; station = platform; actor = player; receptionDoor = entry; stationDoor = end;
            receptionLamp = welcome; guidance = lamps; relayClip = relay; subtitles = captions; objective = tasks;
            playerVoice = playerSource; corridorSpeakers = passagePA; stationSpeakers = platformPA; dialogue = lines;
            metro = platform.GetComponentInChildren<MetroExpansion>(true);
        }

        private static string[] Keys(string prefix, int count)
        {
            var values = new string[count];
            for (int i = 0; i < count; i++) values[i] = prefix + (i + 1);
            return values;
        }

        private void OnEnable() => RestoreState();
        private void OnApplicationPause(bool paused) => backgrounded = paused;

        internal static void ClearSavedProgress()
        {
            foreach (string flag in new[] { StationFinished, ReceptionAuthorized, StationAuthorized,
                CorridorEntered, StationEntered, StationClosed }) HattesProgress.Clear(flag);
            foreach (string line in lineKeys) HattesProgress.Clear(line);
            foreach (string lamp in lampKeys) HattesProgress.Clear(lamp);
        }

        internal static void PrepareProgressForDeveloper(int stage)
        {
            int ready = stage switch { 27 => 11, 28 or 29 => CorridorLines, >= 30 => TotalLines, _ => 0 };
            int lamps = stage >= 27 ? GuidanceCount : 0;
            for (int i = 0; i < TotalLines; i++) HattesProgress.SetForTest(lineKeys[i], i < ready);
            for (int i = 0; i < GuidanceCount; i++) HattesProgress.SetForTest(lampKeys[i], i < lamps);
            HattesProgress.SetForTest(ReceptionAuthorized, stage >= 26);
            HattesProgress.SetForTest(CorridorEntered, stage >= 26);
            HattesProgress.SetForTest(StationAuthorized, stage >= 29);
            HattesProgress.SetForTest(StationEntered, stage >= 30);
            HattesProgress.SetForTest(StationFinished, stage >= 30);
        }

        internal void ResetForDeveloper()
        {
            if (!DeveloperTestSession.Active) return;
            metroSealed = false;
            StopPlayback();
            RestoreState();
        }

        private void RestoreState()
        {
            firstContactReady = HattesProgress.Has(MatenFirstContact.Complete);
            receptionAuthorized = firstContactReady && HattesProgress.Has(ReceptionAuthorized);
            enteredCorridor = receptionAuthorized && HattesProgress.Has(CorridorEntered);
            stationAuthorized = enteredCorridor && HattesProgress.Has(StationAuthorized);
            enteredStation = stationAuthorized && HattesProgress.Has(StationEntered);
            finished = enteredStation && HattesProgress.Has(StationFinished);
            nextLine = 0;
            while (nextLine < TotalLines && HattesProgress.Has(lineKeys[nextLine])) nextLine++;
            clearedLamps = 0;
            while (clearedLamps < GuidanceCount && HattesProgress.Has(lampKeys[clearedLamps])) clearedLamps++;
            stationDoor.RestoreStoryDoor(stationAuthorized);
            receptionDoor.RestoreStoryDoor(receptionAuthorized);
            SetLamp(receptionLamp, 0f);
            foreach (var lamp in guidance) SetLamp(lamp, 0f);
            activeLamp = fadingLamp = -2;
            fade = 1f; firstDelay = 0f; arrivalDelay = 0f; nextSpatial = 0f; shown = null; preparationAnnounced = false;
            if (receptionAuthorized && !enteredCorridor) SwapLamp(-1);
        }

        private bool metroSealed;
        private bool stationSealed, sealingStation;
        private string stationRetirementStatus;

        private bool SafelyInsideStation()
        {
            if (station == null || actor == null || DeveloperTestSession.Active || DeveloperTestSession.LabMode)
                return false;
            var capsule = actor.GetComponent<CharacterController>();
            Vector3 center = capsule != null && capsule.enabled ? capsule.bounds.center : actor.position + Vector3.up * .9f;
            Vector3 local = station.InverseTransformPoint(center);
            // Test the entire capsule on the platform side of the portal, not
            // just the player's pivot. The same predicate reverses an in-flight
            // closure if the player retreats or leaves the platform envelope.
            float radius = capsule != null ? capsule.radius * Mathf.Max(Mathf.Abs(actor.lossyScale.x), Mathf.Abs(actor.lossyScale.z)) : .4f;
            float width = radius / Mathf.Max(.001f, Mathf.Abs(station.lossyScale.x));
            float depth = radius / Mathf.Max(.001f, Mathf.Abs(station.lossyScale.z));
            return local.z >= .65f + depth && Mathf.Abs(local.x) + width < 15f &&
                local.y > -.1f && local.y < 3f;
        }

        private void ReportStationRetirement(string state)
        {
            if (stationRetirementStatus == state) return;
            stationRetirementStatus = state;
            Debug.Log($"[SectorRetirement] Transit: {state}");
        }

        private IEnumerator CloseStationBehind()
        {
            sealingStation = true;
            SectorRetirement.MarkRetiredWorld();
            if (HattesProgress.Has(StationClosed))
            {
                ReportStationRetirement("restoring a saved station lock");
                stationDoor.RestorePermanentClosure();
            }
            else
            {
                ReportStationRetirement("station threshold clear; closing and locking");
                yield return stationDoor.ClosePermanently(SafelyInsideStation);
                if (!stationDoor.PermanentlyLocked)
                {
                    sealingStation = false;
                    ReportStationRetirement("player returned to the doorway; waiting for another clear exit");
                    yield break;
                }
                HattesProgress.Commit(StationClosed);
            }
            receptionDoor.RestorePermanentClosure();
            stationSealed = true;
            sealingStation = false;
            ReportStationRetirement("locked; releasing corridor and reception owners");
            station.GetComponentInChildren<MetroJourney>(true)?.RetireAtStation();
        }
        public IEnumerator SealForMetro()
        {
            metroSealed = true;
            StopPlayback();
            yield return stationDoor.CloseForMetro();
        }

        public void RestoreMetroAccess() { metroSealed = false; }

        private void Update()
        {
            if (metroSealed || Paused || actor == null) return;
            // Also seal the route when resuming a Metro checkpoint.
            if (!stationSealed && !sealingStation && enteredStation && stationAuthorized)
            {
                if (DeveloperTestSession.Active || DeveloperTestSession.LabMode)
                    ReportStationRetirement("isolated developer session; retaining route");
                else if (SafelyInsideStation()) StartCoroutine(CloseStationBehind());
                else ReportStationRetirement("waiting for clearance on the platform side");
            }
            if (stationSealed && finished) return;
            if (finished && HattesProgress.Has(MetroProgress.Key(MetroStage.ControlRoom))) return;
            UpdateLighting();
            if (Time.time < nextSpatial) return;
            nextSpatial = Time.time + .12f;
            Vector3 routePos = corridor.InverseTransformPoint(actor.position);
            Vector3 platformPos = station.InverseTransformPoint(actor.position);
            bool inRoute = Mathf.Abs(routePos.x) < 2.7f && Mathf.Abs(routePos.y) < 2.6f &&
                routePos.z > .65f && routePos.z < CorridorLength + 1f;
            bool inStation = Mathf.Abs(platformPos.x) < 15f && Mathf.Abs(platformPos.y) < 3f && platformPos.z > 1.2f;
            if (!receptionAuthorized)
            {
                firstContactReady |= HattesProgress.Has(MatenFirstContact.Complete);
                if (!firstContactReady || (subtitles != null && subtitles.IsSpeaking)) return;
                if (firstDelay == 0f)
                {
                    // Prepare the deeper route while the leaf still seals the fixed aperture.
                    corridor.gameObject.SetActive(true);
                    firstDelay = Time.time + 1.45f;
                }
                if (Time.time < firstDelay) return;
                HattesProgress.Commit(ReceptionAuthorized);
                receptionAuthorized = true;
                receptionDoor.OpenFromStory();
                SwapLamp(-1);
                Task("Işığı takip et.");
            }

            if (inRoute)
            {
                if (!enteredCorridor) { enteredCorridor = true; HattesProgress.Commit(CorridorEntered); }
                int nearby = NextLamp(guidance, routePos.z);
                while (clearedLamps < nearby) HattesProgress.Commit(lampKeys[clearedLamps++]);
                SwapLamp(Mathf.Min(nearby, GuidanceCount - 1));
                if (routePos.z >= CorridorLength - 16f && !station.gameObject.activeSelf) station.gameObject.SetActive(true);
                if (routePos.z < CorridorLength - 20f && !stationAuthorized && station.gameObject.activeSelf) station.gameObject.SetActive(false);
                Task(finished ? "İstasyonu keşfet." : routePos.z >= CorridorLength - 6f && !stationAuthorized ?
                    "Ana Merkez geçidi hazırlanıyor." : "Işığı takip et.");
                int limit = nextLine < 5 && routePos.z >= 2f ? 5 :
                    nextLine >= 5 && nextLine < 9 && routePos.z >= 32f ? 9 :
                    nextLine >= 9 && nextLine < 11 && routePos.z >= 58f ? 11 :
                    nextLine >= 11 && routePos.z >= 83f ? 14 : 0;
                if (conversation == null && nextLine < limit) conversation = StartCoroutine(PlayGroup(limit, false));
                if (routePos.z >= CorridorLength - 8f && !stationAuthorized && !preparationAnnounced)
                {
                    preparationAnnounced = true;
                    stationDoor.SignalStoryPreparation(relayClip);
                }
                if (routePos.z >= CorridorLength - 6f && nextLine >= CorridorLines && conversation == null && !stationAuthorized)
                {
                    stationAuthorized = true;
                    HattesProgress.Commit(StationAuthorized);
                    stationDoor.OpenFromStory();
                    Task("Geçide gir.");
                }
            }
            else if (inStation && stationAuthorized)
            {
                if (!enteredStation)
                {
                    enteredStation = true;
                    HattesProgress.Commit(StationEntered);
                }
                // Seal behind the player at the threshold. The arrival dialogue still
                // starts at the original observation point farther onto the platform.
                if (platformPos.z < 5f && arrivalDelay == 0f) return;
                if (arrivalDelay == 0f) arrivalDelay = Time.time + 1.6f;
                SwapLamp(-2);
                if (finished) Task("İstasyonu keşfet.");
                else if (Time.time >= arrivalDelay && conversation == null)
                {
                    Task("MATEN’i dinle.");
                    conversation = StartCoroutine(PlayGroup(TotalLines, true));
                }
            }
            else if (enteredCorridor && routePos.z < .65f && !inStation)
            {
                // Leave a direction marker inside the open doorway when backtracking.
                SwapLamp(0);
            }
        }

        public static int NextLamp(Lamp[] lamps, float progress)
        {
            int index = 0;
            while (index < lamps.Length && progress >= lamps[index].checkpoint) index++;
            return index;
        }

        private void Task(string message)
        {
            if (shown == message || (finished && metro != null && metro.isActiveAndEnabled)) return;
            shown = message;
            objective?.SetFinaleObjective(message);
        }

        private IEnumerator PlayGroup(int limit, bool arrival)
        {
            yield return null;
            while (nextLine < limit)
            {
                while (Paused || !CanHear(arrival)) yield return null;
                var line = dialogue[nextLine];
                if (line.temporary && !noticed)
                {
                    noticed = true;
                    actor.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Geçici seslendirme yapay zekâyla üretilmiştir.");
                }
                var source = line.speaker == "Maten" ? Nearest(arrival ? stationSpeakers : corridorSpeakers) : playerVoice;
                speaking = source;
                source.volume = subtitles.DialogueVolume;
                source.clip = line.clip;
                var pages = MatenFirstContact.Subtitles(line);
                source.Play();
                subtitles.ShowSpatialSubtitles(source, pages, large: true);
                bool suspended = false;
                // Check the actual sampled speech, so the interjection starts on the same frame as the cut.
                while (Paused || source.isPlaying)
                {
                    if (suspended != Paused)
                    {
                        suspended = Paused;
                        if (suspended) source.Pause(); else source.UnPause();
                    }
                    if (!suspended && line.interruptAt > 0f && source.timeSamples >= line.interruptAt * source.clip.frequency)
                    {
                        source.Stop();
                        break;
                    }
                    source.volume = subtitles.DialogueVolume;
                    yield return null;
                    if (suspended && !Paused) { suspended = false; source.UnPause(); }
                }
                speaking = null;
                subtitles.ShowSpatialSubtitles(null, null);
                HattesProgress.Commit(lineKeys[nextLine++]);
                if (line.interruptAt <= 0f)
                    for (float t = 0f; t < .34f && nextLine < TotalLines;) { yield return null; if (!Paused) t += Time.deltaTime; }
            }
            if (arrival)
            {
                HattesProgress.Commit(StationFinished);
                finished = true;
                Task("İstasyonu keşfet.");
            }
            conversation = null;
        }

        private bool CanHear(bool arrival)
        {
            Vector3 p = (arrival ? station : corridor).InverseTransformPoint(actor.position);
            return Mathf.Abs(p.x) < (arrival ? 15f : 2.75f) && Mathf.Abs(p.y) < 3f &&
                p.z > (arrival ? 1.2f : -.15f) && (arrival || p.z <= CorridorLength + .6f);
        }

        private AudioSource Nearest(AudioSource[] sources)
        {
            var nearest = sources[0];
            float best = (nearest.transform.position - actor.position).sqrMagnitude;
            for (int i = 1; i < sources.Length; i++)
            {
                float distance = (sources[i].transform.position - actor.position).sqrMagnitude;
                if (distance < best) { best = distance; nearest = sources[i]; }
            }
            return nearest;
        }

        private Lamp GetLamp(int index) => index == -1 ? receptionLamp : index >= 0 ? guidance[index] : null;

        private void SwapLamp(int index)
        {
            if (activeLamp == index) return;
            Lamp abandoned = GetLamp(fadingLamp);
            if (abandoned != null && fadingLamp != index) SetLamp(abandoned, 0f);
            var next = GetLamp(index);
            activeStart = CurrentLevel(next);
            fadingStart = CurrentLevel(GetLamp(activeLamp));
            fadingLamp = activeLamp;
            activeLamp = index;
            fade = 0f;
            if (next?.relay != null && relayClip != null) next.relay.PlayOneShot(relayClip, .42f);
        }

        private void UpdateLighting()
        {
            if (fade >= 1f) return;
            fade = Mathf.Min(1f, fade + Time.deltaTime / .96f);
            SetLamp(GetLamp(activeLamp), Mathf.SmoothStep(activeStart, 1f, Mathf.InverseLerp(0f, .76f, fade)));
            SetLamp(GetLamp(fadingLamp), Mathf.SmoothStep(fadingStart, 0f, Mathf.InverseLerp(.24f, 1f, fade)));
        }

        private static float CurrentLevel(Lamp lamp) =>
            lamp?.source != null && lamp.output > 0f ? Mathf.Clamp01(lamp.source.intensity / lamp.output) : 0f;

        private void SetLamp(Lamp lamp, float level)
        {
            if (lamp?.source == null) return;
            lamp.source.intensity = lamp.output * level;
            lamp.source.enabled = level > .01f;
            if (lamp.diffuser != null && lamp.diffuserIndex >= 0)
            {
                emission ??= new MaterialPropertyBlock();
                lamp.diffuser.GetPropertyBlock(emission, lamp.diffuserIndex);
                emission.SetColor(Tint, new Color(1f,.96f,.87f) * (.025f + 1.4f * level));
                lamp.diffuser.SetPropertyBlock(emission, lamp.diffuserIndex);
            }
            if (lamp.particles == null || !lamp.particles.gameObject.activeInHierarchy) return;
            if (level > .28f && !lamp.particles.isPlaying) lamp.particles.Play();
            else if (level < .11f && lamp.particles.isPlaying)
                lamp.particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnDisable() => StopPlayback();

        private void StopPlayback()
        {
            StopAllCoroutines();
            if (speaking != null) { speaking.Stop(); subtitles?.ShowSpatialSubtitles(null, null); }
            speaking = null;
            conversation = null;
        }
    }
}
