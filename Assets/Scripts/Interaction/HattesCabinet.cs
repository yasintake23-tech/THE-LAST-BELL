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
        [SerializeField] private Quaternion closedRotation;
        private InteractionFocus doorFocus;

        public void Configure(FestekDockEndpoint socket, Transform pivot, AudioSource audio, GameObject reward)
        {
            dock = socket;
            hinge = pivot;
            closedRotation = pivot.localRotation;
            mechanism = audio;
            contents = reward;
            if (contents != null) contents.SetActive(false);
        }

        internal void ResetForDeveloper()
        {
            if (!TheLastBell.Gameplay.DeveloperTestSession.Active) return;
            StopAllCoroutines();
            ReleaseDoorFrame();
            open = false;
            hinge.localRotation = closedRotation;
            if (contents == null) return;
            contents.GetComponent<ClassroomRoutePickup>()?.ResetDisplayForDeveloper();
            contents.SetActive(false);
        }

        private void OnEnable() => dock.OnAuthorized += Unlock;
        private void OnDisable()
        {
            if (dock != null) dock.OnAuthorized -= Unlock;
            ReleaseDoorFrame();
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
            // Let the socket release its focus after the Feştek has returned to the hand.
            var active = actor != null ? actor.GetComponent<InteractionFocus>() : null;
            for (float wait = 0f; active?.IsFocused == true && wait < 1f; wait += Time.deltaTime) yield return null;
            if (actor != null && Vector3.Distance(actor.transform.position, transform.position) < 3.3f)
                doorFocus = InteractionFocus.BeginDoor(actor.gameObject, transform, this, 1.30f);
            if (mechanism != null) mechanism.Play();
            Quaternion rest = hinge.localRotation;
            Quaternion opened = rest * Quaternion.Euler(0, 82f, 0);
            for (float t = 0; t < .84f; t += Time.deltaTime)
            {
                hinge.localRotation = Quaternion.Slerp(rest, opened, Mathf.SmoothStep(0, 1, t / .84f));
                yield return null;
            }
            hinge.localRotation = opened;
            ReleaseDoorFrame();
            if (contents != null && contents.TryGetComponent(out ClassroomRoutePickup pickup))
                contents.SetActive(pickup.CanInteract());
        }
        private void ReleaseDoorFrame()
        {
            if (doorFocus != null && doorFocus.IsOwnedBy(this)) doorFocus.End();
            doorFocus = null;
        }
    }
}
