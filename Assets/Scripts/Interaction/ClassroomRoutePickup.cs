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
        [SerializeField] private Transform readerSlot;
        [SerializeField] private ItemKind kind;
        private bool reserved;
        private Light readerGlow;
        private Renderer readerDiode;
        private MaterialPropertyBlock diodeBlock;
        private Renderer[] pickupRenderers;
        private bool[] pickupFlags;
        private void Awake()
        {
            if (kind != ItemKind.Reader) return;
            foreach (var lamp in GetComponentsInChildren<Light>(true)) if (lamp.name == "Card_Reader_Pulse") readerGlow = lamp;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true)) if (renderer.name == "Card_Reader_Standby_Diode") readerDiode = renderer;
        }
        private void Update()
        {
            if (kind != ItemKind.Reader || route == null) return;
            float pulse = route.HasKeycard && !route.AccessGranted ? .10f + .90f * Mathf.Pow(.5f + .5f * Mathf.Sin(Time.time * 5f), 3f) : 0f;
            if (readerGlow != null) readerGlow.intensity = pulse * .34f;
            if (readerDiode != null)
            {
                diodeBlock ??= new MaterialPropertyBlock(); readerDiode.GetPropertyBlock(diodeBlock);
                diodeBlock.SetColor("_EmissionColor", new Color(1f,.48f,.08f) * pulse);
                readerDiode.SetPropertyBlock(diodeBlock);
            }
        }
        private void HidePickupBody(Transform actor)
        {
            pickupRenderers = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            pickupFlags = new bool[pickupRenderers.Length];
            for (int i = 0; i < pickupRenderers.Length; i++) { pickupFlags[i] = pickupRenderers[i].forceRenderingOff; pickupRenderers[i].forceRenderingOff = true; }
        }
        private void RestorePickupBody()
        {
            if (pickupRenderers == null) return;
            for (int i = 0; i < pickupRenderers.Length; i++) if (pickupRenderers[i] != null) pickupRenderers[i].forceRenderingOff = pickupFlags[i];
            pickupRenderers = null; pickupFlags = null;
        }
        private void OnDisable() { RestorePickupBody(); }

        public void Configure(ClassroomRoute progression, InteractionTarget reach, ItemKind action, Transform model, Transform slot = null)
        {
            route = progression;
            target = reach;
            kind = action;
            itemVisual = model;
            readerSlot = slot;
        }

        internal void ResetDisplayForDeveloper()
        {
            if (kind == ItemKind.Reader || !CanInteract()) return;
            if (kind == ItemKind.Keycard && (itemVisual == null || itemVisual.parent != transform))
            {
                itemVisual = route.CreateCardVisual(transform).transform;
                var grip = target.HandTarget;
                itemVisual.SetPositionAndRotation(grip.position, grip.rotation);
            }
            if (itemVisual != null) itemVisual.gameObject.SetActive(true);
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
            _ => route.HasKeycard && !route.AccessGranted
        });

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract() || interactor == null) return;
            var pose = interactor.GetComponentInChildren<ProtagonistAnimationController>();
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (pose == null || pose.AnimatorComponent == null || inventory == null || inventory.IsTransferring) return;

            var card = inventory.EquippedItem?.Instance as ElectricKeycard;
            if (kind == ItemKind.Reader && card == null)
            {
                interactor.ShowStatusMessage("Envanteri aç ve Elektrik Kartı’nı eline al.");
                return;
            }
            bool flashlight = kind == ItemKind.Flashlight;
            var hand = pose.AnimatorComponent.GetBoneTransform(flashlight ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            if (hand == null) return;
            var contact = PhysicalContact.TryBegin(interactor.gameObject, target, this, allowOccupiedHand: true);
            if (contact == null) return;
            reserved = true;
            if (flashlight) HidePickupBody(interactor.transform);
            StartCoroutine(Use(contact, inventory, card, interactor));
        }

        private IEnumerator Use(PhysicalContact contact, PlayerInventory inventory, ElectricKeycard card, PlayerInteractor interactor)
        {
            if (kind == ItemKind.Keycard && inventory.EquippedItem != null &&
                !(inventory.EquippedItem.Instance is FestekItem { CurrentState: FestekItemState.SeatedInSocket }))
                yield return inventory.StoreEquippedForInteraction();

            while (!contact.Ready && !contact.Failed)
            {
                contact.Step(Time.deltaTime);
                yield return null;
            }
            if (!contact.Ready)
            {
                contact.End();
                interactor.ShowStatusMessage(PhysicalContact.ObstructionMessage);
                RestorePickupBody();
                reserved = false;
                yield break;
            }

            contact.BeginExecution();
            if (kind == ItemKind.Reader)
            {
                yield return ReadCard(contact, card, inventory);
                contact.End();
                route.UseCard();
            }
            else if (kind == ItemKind.Flashlight)
            {
                yield return LiftTorch(contact, interactor.transform);
                RestorePickupBody();
                gameObject.SetActive(false);
            }
            else
            {
                var item = itemVisual.GetComponent<ElectricKeycard>();
                if (route.CollectCard(item, inventory) && inventory.IsEquipped(item))
                {
                    yield return LiftCard(contact);
                    contact.Recover();
                    yield return inventory.StoreEquippedForInteraction();
                }
                contact.End();
                if (route.HasKeycard) gameObject.SetActive(false);
            }
            reserved = false;
        }

        private IEnumerator LiftTorch(PhysicalContact contact, Transform actor)
        {
            var grip = target.HandTarget;
            Vector3 shelf = grip.position;
            Quaternion onShelf = grip.rotation;
            var eyes = Camera.main != null ? Camera.main.transform : actor;
            Vector3 chest = eyes.position + eyes.right * .36f + eyes.forward * .16f - eyes.up * .55f;
            Quaternion carry = Quaternion.LookRotation(eyes.forward, -actor.right + Vector3.up * .35f);

            // Exchange the shelf visual for the playable torch while the wrist still owns the shelf contact.
            itemVisual.gameObject.SetActive(false);
            for (float t = 0; t < .58f; t += Time.deltaTime)
            {
                float move = Mathf.SmoothStep(0f, 1f, t / .58f);
                grip.SetPositionAndRotation(Vector3.Lerp(shelf, chest, move) +
                    Vector3.up * (.095f * Mathf.Sin(move * Mathf.PI)),
                    Quaternion.Slerp(onShelf, carry, move));
                contact.RefreshGrip();
                yield return null;
            }
            grip.SetPositionAndRotation(shelf, onShelf);
            contact.End();
            route.CollectTorch();
        }

        private IEnumerator LiftCard(PhysicalContact contact)
        {
            var point = target.HandTarget;
            Vector3 shelf = point.position;
            Quaternion flat = point.rotation;
            Vector3 lift = shelf + Vector3.up * .12f - point.forward * .13f;
            Quaternion raised = Quaternion.AngleAxis(-21f, point.right) * flat;
            for (float t = 0; t < .44f; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / .44f);
                point.SetPositionAndRotation(Vector3.Lerp(shelf, lift, u), Quaternion.Slerp(flat, raised, u));
                contact.RefreshGrip();
                yield return null;
            }
            point.SetPositionAndRotation(shelf, flat);
        }

        private IEnumerator ReadCard(PhysicalContact contact, ElectricKeycard card, PlayerInventory inventory)
        {
            Transform pinch = target.HandTarget;
            Vector3 from = pinch.position;
            Quaternion initial = pinch.rotation;
            Vector3 slot = readerSlot.position + readerSlot.forward * .021f;
            // The mesh stays attached to the calibrated thumb/index grip throughout the reader motion.
            for (float t = 0f; t < .48f; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0, 1, t / .48f);
                pinch.SetPositionAndRotation(Vector3.Lerp(from, slot, u), Quaternion.Slerp(initial, readerSlot.rotation, u));
                contact.RefreshGrip();
                yield return null;
            }
            card.Consume(inventory);
            for (float t = 0f; t < .21f; t += Time.deltaTime)
            {
                contact.FadeContact(1f - Mathf.SmoothStep(0f,1f,t / .21f));
                contact.RefreshGrip();
                yield return null;
            }
            pinch.SetPositionAndRotation(from, initial);
        }
    }
}
