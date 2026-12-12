using System.Collections;
using UnityEngine;
using UnityEngine.Profiling;

namespace TheLastBell.Gameplay
{
    public sealed partial class MetroJourney
    {
        [SerializeField] private AudioClip[] arrivalSpeech, priorSpeech;
        private bool[] released;
        private Coroutine releaseJob;

        public void ConfigurePriorSpeech(AudioClip[] arrival, AudioClip[] departure)
        {
            arrivalSpeech = arrival;
            priorSpeech = departure;
        }

        private void ReleaseArrivalSpeech()
        {
            if (arrivalSpeech == null || arrivalSpeech.Length == 0) return;
            // Arrival cannot re-enter the previous world. A developer reconstruction
            // reloads the scene and its clips; no rollback buffer is needed here.
            StartCoroutine(ReleaseSpeechGradually(arrivalSpeech, new bool[arrivalSpeech.Length], "arrival"));
        }

        private void ReleasePriorSpeech()
        {
            if (DeveloperTestSession.Active || DeveloperTestSession.LabMode || priorSpeech == null ||
                priorSpeech.Length == 0 || released != null) return;
            released = new bool[priorSpeech.Length];
            releaseJob = StartCoroutine(ReleaseSpeechGradually(priorSpeech, released, "departure"));
        }

        private IEnumerator ReleaseSpeechGradually(AudioClip[] clips, bool[] unloadedData, string phase)
        {
            // Release no more than one recording per frame. Never request audio
            // unloading while the game is paused or switched into Test Lab.
            int requests = 0;
            long bytesBefore = 0, bytesAfter = 0;
            for (int i = 0; i < clips.Length; i++)
            {
                yield return null;
                while (backgrounded || Time.timeScale <= 0f) yield return null;
                if (DeveloperTestSession.Active || DeveloperTestSession.LabMode) yield break;
                var clip = clips[i];
                if (!clip || clip.loadState != AudioDataLoadState.Loaded) continue;
                long bytes = Profiler.GetRuntimeMemorySizeLong(clip);
                if (!clip.UnloadAudioData()) continue;
                unloadedData[i] = true;
                bytesBefore += bytes;
                requests++;
            }
            yield return null;
            int unloaded = 0;
            for (int i = 0; i < clips.Length; i++)
            {
                if (!unloadedData[i] || clips[i] == null) continue;
                bytesAfter += Profiler.GetRuntimeMemorySizeLong(clips[i]);
                if (clips[i].loadState == AudioDataLoadState.Unloaded) unloaded++;
            }
            Debug.Log($"[SectorRetirement] Metro {phase} audio requests={requests}, unloaded={unloaded}, clip bytes {bytesBefore}->{bytesAfter}");
            if (phase == "departure") releaseJob = null;
        }

        private void RestorePriorSpeech()
        {
            if (releaseJob!=null) StopCoroutine(releaseJob);
            releaseJob=null;
            if (released==null) return;
            for (int i=0;i<released.Length;i++)
            {
                if (!released[i] || !priorSpeech[i]) continue;
                var clip=priorSpeech[i];
                if (clip.loadState==AudioDataLoadState.Unloaded && !clip.LoadAudioData())
                    Debug.LogWarning("Metro dialogue reload failed: "+clip.name);
            }
            released=null;
        }
    }
}
