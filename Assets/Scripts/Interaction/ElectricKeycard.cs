using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Interaction
{
    // One model moves between the cabinet, the left hand, the pocket and the reader.
    public sealed class ElectricKeycard : MonoBehaviour, IInventoryPhysicalItem
    {
        private ProtagonistAnimationController pose;

        public bool TryEquip(GameObject player)
        {
            pose = player.GetComponentInChildren<ProtagonistAnimationController>(true);
            pose?.InitializeIfNeeded();
            var hand = pose != null && pose.LeftHandFestekSocket != null ? pose.LeftHandFestekSocket.parent : null;
            if (hand == null) return false;
            transform.SetParent(hand, false);
            Transform fingertips = pose.AnimatorComponent.GetBoneTransform(HumanBodyBones.LeftIndexDistal);
            transform.localPosition = fingertips != null
                ? hand.InverseTransformPoint(fingertips.position) + new Vector3(0f,-.007f,.005f)
                : new Vector3(0f,0f,.075f);
            transform.localRotation = pose.CardMountRotation;
            pose.IsHoldingElectricCard = true;
            gameObject.SetActive(true);
            return true;
        }

        public void StoreAt(Transform pocket)
        {
            if (pose != null) pose.IsHoldingElectricCard = false;
            transform.SetParent(pocket, false);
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
