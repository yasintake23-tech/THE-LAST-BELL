using System.Collections;
using TheLastBell.Interaction;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class MetroDialogue : MonoBehaviour
    {
        [SerializeField] private Cinematics.MatenFirstContact.Line[] lines;
        [SerializeField] private ChapterDialogue subtitles;
        [SerializeField] private AudioSource playerVoice;
        [SerializeField] private AudioSource[] speakers;
        private AudioSource speaking;
        private AudioSource headset;
        private AudioSource reaction;
        private AudioSource Headset(Transform listener)
        {
            if (headset != null) return headset;
            var radio=new GameObject("MATEN_Right_Ear_Radio");
            radio.transform.SetParent(listener,false);
            headset=radio.AddComponent<AudioSource>();
            headset.playOnAwake=false;
            headset.spatialBlend=0f;
            headset.panStereo=.72f;
            if (playerVoice!=null) headset.outputAudioMixerGroup=playerVoice.outputAudioMixerGroup;
            var high=radio.AddComponent<AudioHighPassFilter>(); high.cutoffFrequency=330f;
            var low=radio.AddComponent<AudioLowPassFilter>(); low.cutoffFrequency=3300f;
            return headset;
        }
        private bool noticed, suspended, backgrounded;
        private bool sequenceActive;
        private int playbackEpoch;
        public bool IsPlaying => speaking != null;

        private bool Paused => backgrounded || Time.timeScale <= 0f;

        public void Configure(Cinematics.MatenFirstContact.Line[] script, ChapterDialogue caption,
            AudioSource personalVoice, AudioSource[] mountedSpeakers)
        {
            lines = script;
            subtitles = caption;
            playerVoice = personalVoice;
            speakers = mountedSpeakers;
        }

        public IEnumerator Play(string cue, Transform listener, AudioSource localSpeaker = null)
        {
            int epoch = playbackEpoch;
            // The moving-carriage sequence and ordinary objective queue share
            // the caption channel. Do not let a second cue replace a live line.
            while (sequenceActive && epoch == playbackEpoch && isActiveAndEnabled) yield return null;
            if (epoch != playbackEpoch || !isActiveAndEnabled || listener == null || lines == null) yield break;
            sequenceActive = true;
            try
            {
                foreach (var line in lines)
                {
                    if (epoch != playbackEpoch || !isActiveAndEnabled || listener == null) yield break;
                    if (line.cue != cue || line.clip == null) continue;
                    while (Paused && epoch == playbackEpoch && isActiveAndEnabled) yield return null;
                    if (epoch != playbackEpoch || !isActiveAndEnabled || listener == null) yield break;
                    if (line.temporary && !noticed)
                    {
                        noticed = true;
                        listener.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Geçici seslendirme yapay zekâyla üretilmiştir.");
                    }
                    var source = line.speaker == "Oyuncu" ? playerVoice :
                        localSpeaker != null && localSpeaker.isActiveAndEnabled && Vector3.Distance(localSpeaker.transform.position,listener.position)<=5.5f
                            ? localSpeaker : Nearest(listener) ?? Headset(listener);
                    if (source == null || !source.isActiveAndEnabled)
                    {
                        Debug.LogWarning("[MetroDialogue] No active emitter for " + line.id);
                        continue;
                    }
                    ApplyPause();
                    speaking = source;
                    source.volume = subtitles != null ? subtitles.DialogueVolume : 1f;
                    source.clip = line.clip;
                    source.Play();
                    subtitles?.ShowSpatialSubtitles(source, Cinematics.MatenFirstContact.Subtitles(line), large: true);
                    while (epoch == playbackEpoch && source != null && source.isActiveAndEnabled && (source.isPlaying || Paused || suspended))
                    {
                        ApplyPause();
                        source.volume = subtitles != null ? subtitles.DialogueVolume : 1f;
                        yield return null;
                    }
                    if (epoch != playbackEpoch) yield break;
                    if (source != null)
                    {
                        source.Stop();
                        source.clip = null;
                    }
                    speaking = null;
                    subtitles?.ShowSpatialSubtitles(null, null);
                    for (float gap = 0f; gap < .24f && epoch == playbackEpoch && isActiveAndEnabled;)
                    {
                        yield return null;
                        if (!Paused) gap += Time.deltaTime;
                    }
                }
            }
            finally
            {
                if (epoch == playbackEpoch)
                {
                    ClearCurrentLine();
                    sequenceActive = false;
                }
            }
        }

        private AudioSource Nearest(Transform listener)
        {
            AudioSource best = null;
            float distance = float.PositiveInfinity;
            if (speakers == null) return null;
            foreach (AudioSource source in speakers)
            {
                if (source == null || !source.gameObject.activeInHierarchy) continue;
                float squared = (source.transform.position - listener.position).sqrMagnitude;
                if (squared >= distance) continue;
                distance = squared;
                best = source;
            }
            return distance<=5.5f*5.5f ? best : null;
        }

        // Reuse the existing short player exclamation; no unrelated new voice is synthesized.
        public void PlayIncidentReaction()
        {
            if (playerVoice == null || !playerVoice.isActiveAndEnabled || lines == null) return;
            foreach (var line in lines)
                if (line.id=="Metro_48" && line.clip!=null)
                {
                    // The incident reaction must not change or stop the main voice
                    // source while a MATEN exchange is being captioned.
                    if (reaction == null)
                    {
                        var emitter = new GameObject("Metro_Player_Incident_Reaction");
                        emitter.transform.SetParent(playerVoice.transform, false);
                        reaction = emitter.AddComponent<AudioSource>();
                        reaction.playOnAwake = false;
                        reaction.outputAudioMixerGroup = playerVoice.outputAudioMixerGroup;
                        reaction.spatialBlend = playerVoice.spatialBlend;
                        reaction.minDistance = playerVoice.minDistance;
                        reaction.maxDistance = playerVoice.maxDistance;
                        reaction.dopplerLevel = 0f;
                    }
                    reaction.PlayOneShot(line.clip, (subtitles != null ? subtitles.DialogueVolume : 1f) *
                        (speaking != null ? .78f : 1f));
                    if (Paused) reaction.Pause();
                    break;
                }
        }

        private void Update() => ApplyPause();

        private void OnApplicationPause(bool paused)
        {
            backgrounded = paused;
            ApplyPause();
        }

        private void ApplyPause()
        {
            bool pause = Paused;
            if (pause == suspended) return;
            suspended = pause;
            if (speaking != null)
            {
                if (pause) speaking.Pause();
                else speaking.UnPause();
            }
            if (reaction != null)
            {
                if (pause) reaction.Pause();
                else reaction.UnPause();
            }
        }

        private void OnDisable() => StopPlayback();

        private void ClearCurrentLine()
        {
            if (speaking != null)
            {
                speaking.Stop();
                speaking.clip = null;
                subtitles?.ShowSpatialSubtitles(null, null);
            }
            speaking = null;
        }

        internal void StopPlayback()
        {
            playbackEpoch++;
            sequenceActive = false;
            ClearCurrentLine();
            if (reaction != null) reaction.Stop();
        }

        private void OnDestroy()
        {
            if (headset != null) Destroy(headset.gameObject);
            if (reaction != null) Destroy(reaction.gameObject);
        }
    }
}
