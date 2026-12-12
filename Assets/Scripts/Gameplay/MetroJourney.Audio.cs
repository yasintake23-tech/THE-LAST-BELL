using System.Collections;
using UnityEngine;
using UnityEngine.Profiling;

namespace TheLastBell.Gameplay
{
    public sealed partial class MetroJourney
    {
        // Editor allow-list of dialogue that can never play again after the train departs.
        // Keep clip references and all scene objects for checkpoint and developer restoration.
        [SerializeField] private AudioClip[] priorSpeech;
        private bool[] released;
        private Coroutine releaseJob;

        public void ConfigurePriorSpeech(AudioClip[] clips) => priorSpeech=clips;

        private void ReleasePriorSpeech()
        {
            if (DeveloperTestSession.Active || DeveloperTestSession.LabMode || priorSpeech==null ||
                priorSpeech.Length==0 || released!=null) return;
            released=new bool[priorSpeech.Length];
            releaseJob=StartCoroutine(ReleaseSpeechGradually());
        }

        private IEnumerator ReleaseSpeechGradually()
        {
            // No global unused-asset collection during travel. Limit work to one clip per frame.
            int count=0;
            long bytesBefore=0, bytesAfter=0;
            for (int i=0;i<priorSpeech.Length;i++)
            {
                yield return null;
                while (backgrounded || Time.timeScale<=0f) yield return null;
                var clip=priorSpeech[i];
                if (!clip || clip.loadState!=AudioDataLoadState.Loaded) continue;
                long bytes=Profiler.GetRuntimeMemorySizeLong(clip);
                if (!clip.UnloadAudioData()) continue;
                released[i]=true;
                bytesBefore+=bytes;
                count++;
            }
            yield return null;
            int unloaded=0;
            for (int i=0;i<priorSpeech.Length;i++)
            {
                if (!released[i]) continue;
                bytesAfter+=Profiler.GetRuntimeMemorySizeLong(priorSpeech[i]);
                if (priorSpeech[i].loadState==AudioDataLoadState.Unloaded) unloaded++;
            }
            Debug.Log($"Metro prior dialogue: unload requests={count} unloaded={unloaded} clip bytes before={bytesBefore} after={bytesAfter}");
            releaseJob=null;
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
