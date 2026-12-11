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
                speaking = line.speaker == "Oyuncu" ? playerVoice : localSpeaker != null ? localSpeaker : Nearest(listener);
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
            return best;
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
