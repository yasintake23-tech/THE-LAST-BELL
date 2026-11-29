using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Interaction
{
    public sealed class ClassroomRoutePickup : MonoBehaviour, IInteractable
    {
        public enum ItemKind { Flashlight, Keycard, Reader }
        [SerializeField] private ClassroomRoute route;
        [SerializeField] private InteractionTarget target;
        [SerializeField] private Transform itemVisual;
        [SerializeField] private Transform cardSample;
        [SerializeField] private ItemKind kind;
        private bool reserved;

        public void Configure(ClassroomRoute progression, InteractionTarget reach, ItemKind action, Transform model, Transform card = null)
        {
            route = progression;
            target = reach;
            kind = action;
            itemVisual = model;
            cardSample = card;
        }

        public string GetInteractionPrompt() => kind switch
        {
            ItemKind.Flashlight => "Feneri al",
            ItemKind.Keycard => "Elektrik kartını al",
            _ => "Elektrik kartını okut"
        };

        public bool CanInteract() => !reserved && (kind switch
        {
            ItemKind.Flashlight => !route.HasTorch,
            ItemKind.Keycard => !route.HasKeycard && !route.AccessGranted,
            _ => route.HasTorch && route.HasKeycard && !route.AccessGranted
        });

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract() || interactor == null) return;
            var pose = interactor.GetComponentInChildren<ProtagonistAnimationController>();
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (pose == null || pose.AnimatorComponent == null || (inventory != null && inventory.IsTransferring)) return;
            if (inventory != null && inventory.EquippedItem != null)
            {
                interactor.ShowStatusMessage("Sol elini boşaltmak için Feştek’i cebine koy.");
                return;
            }
            var wrist = pose.AnimatorComponent.GetBoneTransform(HumanBodyBones.LeftHand);
            if (wrist == null) return;
            var contact = PhysicalContact.TryBegin(interactor.gameObject, target, this);
            if (contact == null) return;
            reserved = true;
            StartCoroutine(Use(contact, wrist));
        }

        private IEnumerator Use(PhysicalContact contact, Transform hand)
        {
            while (!contact.Ready && !contact.Failed)
            {
                contact.Step(Time.deltaTime);
                yield return null;
            }
            if (!contact.Ready)
            {
                contact.End();
                reserved = false;
                yield break;
            }

            contact.BeginExecution();
            if (kind == ItemKind.Reader)
            {
                Transform card = Instantiate(cardSample, hand, false);
                card.gameObject.SetActive(true);
                Vector3 from = hand.position;
                Quaternion rotation = target.HandTarget.rotation;
                Vector3 mouth = target.HandTarget.position;
                for (float t = 0; t < .46f; t += Time.deltaTime)
                {
                    float u = Mathf.SmoothStep(0, 1, t / .46f);
                    card.SetPositionAndRotation(Vector3.Lerp(from, mouth + target.HandTarget.forward * .048f, u), rotation);
                    contact.RefreshGrip();
                    yield return null;
                }
                Destroy(card.gameObject);
                contact.End();
                route.UseCard();
            }
            else
            {
                itemVisual.SetParent(hand, true);
                Vector3 offset = itemVisual.localPosition;
                for (float t = 0; t < .30f; t += Time.deltaTime)
                {
                    itemVisual.localPosition = Vector3.Lerp(offset, Vector3.zero, Mathf.SmoothStep(0, 1, t / .30f));
                    yield return null;
                }
                contact.End();
                if (kind == ItemKind.Flashlight) route.CollectTorch();
                else route.CollectCard();
                itemVisual.gameObject.SetActive(false);
            }
            reserved = false;
        }
    }
}
