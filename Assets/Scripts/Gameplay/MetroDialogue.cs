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
        public bool IsPlaying => speaking != null;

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
            foreach (var line in lines)
            {
                if (line.cue != cue || line.clip == null) continue;
                if (line.temporary && !noticed)
                {
                    noticed = true;
                    listener.GetComponent<PlayerInteractor>()?.ShowStatusMessage("Geçici seslendirme yapay zekâyla üretilmiştir.");
                }
                speaking = line.speaker == "Oyuncu" ? playerVoice :
                    localSpeaker != null && localSpeaker.isActiveAndEnabled && Vector3.Distance(localSpeaker.transform.position,listener.position)<=5.5f
                        ? localSpeaker : Nearest(listener) ?? Headset(listener);
                if (speaking == null) continue;
                speaking.volume = subtitles.DialogueVolume;
                speaking.clip = line.clip;
                speaking.Play();
                subtitles.ShowSpatialSubtitles(speaking, Cinematics.MatenFirstContact.Subtitles(line), large: true);
                while (speaking != null && (speaking.isPlaying || suspended))
                {
                    speaking.volume = subtitles.DialogueVolume;
                    yield return null;
                }
                speaking = null;
                subtitles.ShowSpatialSubtitles(null, null);
                yield return new WaitForSeconds(.24f);
            }
        }

        private AudioSource Nearest(Transform listener)
        {
            AudioSource best = null;
            float distance = float.PositiveInfinity;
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
            if (playerVoice==null) return;
            foreach (var line in lines)
                if (line.id=="Metro_48" && line.clip!=null)
                { playerVoice.PlayOneShot(line.clip,subtitles.DialogueVolume); break; }
        }

        private void Update() => ApplyPause();

        private void OnApplicationPause(bool paused)
        {
            backgrounded = paused;
            ApplyPause();
        }

        private void ApplyPause()
        {
            bool pause = backgrounded || Time.timeScale <= 0f;
            if (pause == suspended) return;
            suspended = pause;
            if (speaking == null) return;
            if (pause) speaking.Pause();
            else speaking.UnPause();
        }

        private void OnDisable() => StopPlayback();

        internal void StopPlayback()
        {
            if (speaking == null) return;
            speaking.Stop();
            speaking = null;
            subtitles?.ShowSpatialSubtitles(null, null);
        }
    }
}
