using System.Collections;
using UnityEngine;

namespace TheLastBell.Interaction
{
    public sealed class HattesCabinet : MonoBehaviour
    {
        [SerializeField] private FestekDockEndpoint dock;
        [SerializeField] private Transform hinge;
        [SerializeField] private AudioSource mechanism;
        [SerializeField] private GameObject contents;
        private bool open;

        public void Configure(FestekDockEndpoint socket, Transform pivot, AudioSource audio, GameObject reward)
        {
            dock = socket;
            hinge = pivot;
            mechanism = audio;
            contents = reward;
            if (contents != null) contents.SetActive(false);
        }

        private void OnEnable() => dock.OnAuthorized += Unlock;
        private void OnDisable()
        {
            if (dock != null) dock.OnAuthorized -= Unlock;
        }
        private void Unlock(FestekItem item)
        {
            if (open) return;
            open = true;
            StartCoroutine(Open());
        }

        private IEnumerator Open()
        {
            // Give the protagonist time to clear the socket before the leaf moves.
            yield return new WaitForSeconds(.36f);
            if (mechanism != null) mechanism.Play();
            Quaternion rest = hinge.localRotation;
            Quaternion opened = rest * Quaternion.Euler(0, 103f, 0);
            for (float t = 0; t < .84f; t += Time.deltaTime)
            {
                hinge.localRotation = Quaternion.Slerp(rest, opened, Mathf.SmoothStep(0, 1, t / .84f));
                yield return null;
            }
            hinge.localRotation = opened;
            if (contents != null && contents.TryGetComponent(out ClassroomRoutePickup pickup))
                contents.SetActive(pickup.CanInteract());
        }
    }
}
