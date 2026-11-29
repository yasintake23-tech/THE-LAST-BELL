using System.Collections;
using TheLastBell.Player;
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

        private bool HasSwingClearance(Vector3 feet)
        {
            Vector3 local = transform.InverseTransformPoint(feet);
            return Mathf.Abs(local.y) > 1f || Mathf.Abs(local.x) > 1.20f || local.z <= -1.06f || local.z > .40f;
        }

        private IEnumerator Open()
        {
            // When a wall limits the automatic step, the already-unlocked door waits for the swing path.
            var actor = FindAnyObjectByType<FirstPersonController>();
            while (actor != null && !HasSwingClearance(actor.transform.position))
                yield return null;
            if (mechanism != null) mechanism.Play();
            Quaternion rest = hinge.localRotation;
            Quaternion opened = rest * Quaternion.Euler(0, 82f, 0);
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
