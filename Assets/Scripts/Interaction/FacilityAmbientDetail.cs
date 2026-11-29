using UnityEngine;

namespace TheLastBell.Interaction
{
    public sealed class FacilityAmbientDetail : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] details;
        private float next;
        private Transform listener;

        public void Configure(AudioSource speaker, AudioClip[] clips)
        {
            source = speaker;
            details = clips;
        }

        private void OnEnable() => next = Time.time + Random.Range(12f, 28f);

        private void Update()
        {
            if (Time.time < next) return;
            next = Time.time + Random.Range(18f, 37f);
            if (listener == null && Camera.main != null) listener = Camera.main.transform;
            if (listener == null || details == null || details.Length == 0 ||
                (listener.position - transform.position).sqrMagnitude > source.maxDistance * source.maxDistance) return;
            AudioClip clip = details[Random.Range(0, details.Length)];
            if (clip != null) source.PlayOneShot(clip, .13f);
        }
    }
}
