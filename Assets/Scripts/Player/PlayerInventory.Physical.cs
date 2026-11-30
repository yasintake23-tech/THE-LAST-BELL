using System;
using System.Collections;
using System.Collections.Generic;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using TheLastBell.UI;
using UnityEngine;

namespace TheLastBell.Player
{
    public partial class PlayerInventory
    {
        public sealed class PhysicalItem
        {
            public InventoryItemDefinition Definition { get; }
            internal IInventoryPhysicalItem Instance { get; }

            internal PhysicalItem(InventoryItemDefinition definition, IInventoryPhysicalItem item)
            {
                Definition = definition;
                Instance = item;
            }
        }

        private readonly List<PhysicalItem> physicalItems = new List<PhysicalItem>();
        private InteractionFocus interactionLock;
        private ProtagonistAnimationController pose;
        private Transform pocket;
        private bool transferring;

        public IReadOnlyList<PhysicalItem> PhysicalItems => physicalItems;
        public PhysicalItem EquippedItem { get; private set; }
        public bool IsEquipped(IInventoryPhysicalItem item) => EquippedItem != null && ReferenceEquals(EquippedItem.Instance, item);
        public bool IsTransferring => transferring;
        public bool HasAvailableHattesDevice
        {
            get
            {
                foreach (var entry in physicalItems)
                    if (entry.Instance is FestekItem device && device.HasHattesSoftware &&
                        device.CurrentState != FestekItemState.SeatedInSocket) return true;
                return false;
            }
        }
        public event Action PhysicalItemsChanged;
        public event Action<InventoryItemDefinition> PhysicalItemStored;

        private void Start() => MobileInventoryPanel.Create(this);

        public bool CanCollectEquipped(InventoryItemDefinition definition, IInventoryPhysicalItem item) =>
            definition != null && item != null && !string.IsNullOrWhiteSpace(definition.ItemId) && EquippedItem == null &&
            !physicalItems.Exists(entry => entry.Definition.ItemId == definition.ItemId || ReferenceEquals(entry.Instance, item));

        public bool TryCollectEquipped(InventoryItemDefinition definition, IInventoryPhysicalItem item)
        {
            if (!CanCollectEquipped(definition, item)) return false;
            EquippedItem = new PhysicalItem(definition, item);
            physicalItems.Add(EquippedItem);
            PhysicalItemsChanged?.Invoke();
            OnItemCollected?.Invoke(definition.DisplayName);
            return true;
        }

        internal ElectricKeycard FindElectricKeycard()
        {
            foreach (var entry in physicalItems)
                if (entry.Instance is ElectricKeycard card) return card;
            return null;
        }

        internal bool TryCollectStored(InventoryItemDefinition definition, IInventoryPhysicalItem item)
        {
            if (definition == null || item == null || physicalItems.Exists(entry =>
                entry.Definition.ItemId == definition.ItemId || ReferenceEquals(entry.Instance, item))) return false;
            item.StoreAt(GetPocket());
            physicalItems.Add(new PhysicalItem(definition, item));
            PhysicalItemsChanged?.Invoke();
            OnItemCollected?.Invoke(definition.DisplayName);
            return true;
        }

        public void ReleasePhysicalItem(IInventoryPhysicalItem item)
        {
            if (item == null) return;
            if (IsEquipped(item)) EquippedItem = null;
            physicalItems.RemoveAll(entry => ReferenceEquals(entry.Instance, item));
            PhysicalItemsChanged?.Invoke();
        }

        public void ToggleEquipment(PhysicalItem selected)
        {
            if (transferring || selected == null || !physicalItems.Contains(selected)) return;
            if (EquippedItem?.Instance is FestekItem seated && seated.CurrentState == FestekItemState.SeatedInSocket) return;
            if (!Application.isPlaying)
            {
                ChangeImmediately(selected == EquippedItem ? null : selected);
                return;
            }
            var currentFocus = GetComponent<InteractionFocus>();
            if (currentFocus != null && currentFocus.IsFocused) return;
            StartCoroutine(ChangeEquipment(selected == EquippedItem ? null : selected));
        }

        private IEnumerator ChangeEquipment(PhysicalItem next)
        {
            pose = GetComponentInChildren<ProtagonistAnimationController>(true);
            pose?.InitializeIfNeeded();
            Transform wrist = pose != null && pose.LeftHandFestekSocket != null ? pose.LeftHandFestekSocket.parent : null;
            if (wrist == null) yield break;
            var movement = GetComponent<FirstPersonController>();
            if (movement == null || !movement.AllowMovement) yield break;
            Transform target = transform;
            interactionLock = InteractionFocus.Begin(gameObject, target, this, steerGaze: false);
            if (interactionLock == null) yield break;
            transferring = true;
            PhysicalItemsChanged?.Invoke();
            pose.IsPosingFestek = true;

            Transform pocketTarget = GetPocket();
            if (EquippedItem != null)
            {
                yield return ReachPocket(wrist, pocketTarget, EquippedItem.Definition);
                CommitStorage();
            }
            if (next != null)
            {
                yield return ReachPocket(wrist, pocketTarget, next.Definition);
                if (next.Instance.TryEquip(gameObject))
                {
                    EquippedItem = next;
                    for (float t = 0f; t < next.Definition.PocketDuration; t += Time.deltaTime)
                    {
                        pose.SetPhysicalWrist(PreferredInteractionHand.Left, pocketTarget.position, PocketWrist(pocketTarget, next.Definition),
                            next.Definition.PocketGrip, 1f - Mathf.SmoothStep(0f, 1f, t / next.Definition.PocketDuration));
                        yield return null;
                    }
                }
            }
            EndTransfer();
        }

        public IEnumerator StoreEquippedForCinematic() => StoreDuringFocus();
        public IEnumerator StoreEquippedForInteraction() => StoreDuringFocus();

        public void CancelFocusedStorage()
        {
            if (transferring && interactionLock == null) EndTransfer();
        }

        private IEnumerator StoreDuringFocus()
        {
            if (EquippedItem == null || transferring) yield break;
            if (!Application.isPlaying)
            {
                CommitStorage();
                yield break;
            }
            pose = GetComponentInChildren<ProtagonistAnimationController>(true);
            pose?.InitializeIfNeeded();
            Transform wrist = pose != null && pose.LeftHandFestekSocket != null ? pose.LeftHandFestekSocket.parent : null;
            transferring = true;
            try
            {
                if (wrist != null)
                {
                    pose.IsPosingFestek = true;
                    yield return ReachPocket(wrist, GetPocket(), EquippedItem.Definition);
                }
                CommitStorage();
            }
            finally
            {
                if (transferring) EndTransfer();
            }
        }

        private IEnumerator ReachPocket(Transform wrist, Transform target, InventoryItemDefinition definition)
        {
            Vector3 from = transform.InverseTransformPoint(wrist.position);
            Quaternion fromRotation = Quaternion.Inverse(transform.rotation) * wrist.rotation;
            Quaternion destination = PocketWrist(target, definition);
            Vector3 wayPoint = new Vector3(-0.33f, target.localPosition.y + 0.13f, 0.18f);
            float duration = definition.PocketDuration;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float blend = Mathf.SmoothStep(0f, 1f, t / duration);
                Vector3 path = Vector3.Lerp(Vector3.Lerp(from, wayPoint, blend),
                    Vector3.Lerp(wayPoint, target.localPosition, blend), blend);
                pose.SetPhysicalWrist(PreferredInteractionHand.Left, transform.TransformPoint(path),
                    Quaternion.Slerp(transform.rotation * fromRotation, destination, blend), definition.PocketGrip, 1f);
                yield return null;
            }
            pose.SetPhysicalWrist(PreferredInteractionHand.Left, target.position, destination, definition.PocketGrip, 1f);
            yield return null;
            yield return null;
        }

        private Quaternion PocketWrist(Transform point, InventoryItemDefinition definition)
        {
            if (definition.PocketGrip.pose != AuthoredGrip.CardPinch) return point.rotation;
            Quaternion card = Quaternion.LookRotation(transform.forward * .76f - transform.up * .64f,
                transform.up + transform.right * .18f);
            return card * Quaternion.Inverse(pose.CardMountRotation);
        }

        private Transform GetPocket()
        {
            if (pocket != null) return pocket;
            pocket = new GameObject("Inventory_Left_Pocket").transform;
            pocket.SetParent(transform, false);
            Transform hips = pose != null && pose.AnimatorComponent != null
                ? pose.AnimatorComponent.GetBoneTransform(HumanBodyBones.Hips) : null;
            float hipHeight = hips != null ? transform.InverseTransformPoint(hips.position).y - 0.09f : 0.84f;
            pocket.localPosition = new Vector3(-0.23f, Mathf.Clamp(hipHeight, 0.64f, 0.93f), 0.07f);
            pocket.localRotation = Quaternion.Euler(8f, -14f, 78f);
            return pocket;
        }

        private void ChangeImmediately(PhysicalItem next)
        {
            if (EquippedItem != null) CommitStorage();
            if (next != null && next.Instance.TryEquip(gameObject)) EquippedItem = next;
            PhysicalItemsChanged?.Invoke();
        }

        private void CommitStorage()
        {
            PhysicalItem item = EquippedItem;
            item.Instance.StoreAt(GetPocket());
            EquippedItem = null;
            if (pose == null) pose = GetComponentInChildren<ProtagonistAnimationController>(true);
            if (pose != null) pose.IsHoldingFestek = false;
            PhysicalItemStored?.Invoke(item.Definition);
        }

        internal void RefreshDeveloperInventory()
        {
            if (DeveloperTestSession.Active) PhysicalItemsChanged?.Invoke();
        }

        internal bool RecoverFestekForTest(FestekItem item, bool equip)
        {
            if (!DeveloperTestSession.Active || item == null || item.Definition == null || transferring) return false;
            var existing = physicalItems.Find(entry => entry.Definition.ItemId == item.Definition.ItemId);
            if (existing != null && !ReferenceEquals(existing.Instance, item)) return false;
            foreach (var socket in FindObjectsByType<FestekSocketInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                socket.FreeForDeveloper(item);
            if (EquippedItem != null && !IsEquipped(item)) CommitStorage();
            if (!item.TryEquip(gameObject)) return false;
            if (existing == null)
            {
                if (!TryCollectEquipped(item.Definition, item)) return false;
            }
            else EquippedItem = existing;
            if (!equip) CommitStorage();
            PhysicalItemsChanged?.Invoke();
            return true;
        }

        private void EndTransfer()
        {
            if (pose != null)
            {
                pose.ClearPhysicalContact(PreferredInteractionHand.Left);
                pose.IsPosingFestek = false;
            }
            pose = null;
            interactionLock?.End();
            interactionLock = null;
            transferring = false;
            PhysicalItemsChanged?.Invoke();
        }

        private void OnDisable()
        {
            if (!transferring) return;
            StopAllCoroutines();
            EndTransfer();
        }
    }
}
