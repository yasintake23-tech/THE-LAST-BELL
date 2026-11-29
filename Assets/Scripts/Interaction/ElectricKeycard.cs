using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Interaction
{
    // One model moves between the cabinet, the left hand, the pocket and the reader.
    public sealed class ElectricKeycard : MonoBehaviour, IInventoryPhysicalItem
    {
        private ProtagonistAnimationController pose;
        private Vector3 shelfScale;
        private bool scaleCached;

        public bool TryEquip(GameObject player)
        {
            pose = player.GetComponentInChildren<ProtagonistAnimationController>(true);
            pose?.InitializeIfNeeded();
            var hand = pose != null && pose.LeftHandFestekSocket != null ? pose.LeftHandFestekSocket.parent : null;
            if (hand == null) return false;
            // Preserve the physical card dimensions across the scaled humanoid hierarchy.
            if (!scaleCached)
            {
                shelfScale = transform.lossyScale;
                scaleCached = true;
            }
            transform.SetParent(hand, true);
            Transform fingertips = pose.AnimatorComponent.GetBoneTransform(HumanBodyBones.LeftIndexDistal);
            transform.localPosition = fingertips != null
                ? hand.InverseTransformPoint(fingertips.position) + new Vector3(0f,-.007f,.005f)
                : new Vector3(0f,0f,.075f);
            transform.localRotation = pose.CardMountRotation;
            Vector3 parentScale = transform.lossyScale;
            Vector3 localScale = transform.localScale;
            transform.localScale = new Vector3(localScale.x * shelfScale.x / parentScale.x,
                localScale.y * shelfScale.y / parentScale.y, localScale.z * shelfScale.z / parentScale.z) * .88f;
            pose.IsHoldingElectricCard = true;
            gameObject.SetActive(true);
            return true;
        }

        public void StoreAt(Transform pocket)
        {
            if (pose != null) pose.IsHoldingElectricCard = false;
            transform.SetParent(pocket, true);
            transform.localPosition = Vector3.zero;
            gameObject.SetActive(false);
        }

        public void Consume(PlayerInventory inventory)
        {
            if (pose != null) pose.IsHoldingElectricCard = false;
            inventory.ReleasePhysicalItem(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
