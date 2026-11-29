using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Interaction
{
    // One model moves between the cabinet, the left hand, the pocket and the reader.
    public sealed class ElectricKeycard : MonoBehaviour, IInventoryPhysicalItem
    {
        private ProtagonistAnimationController pose;
        public const float WidthMetres = .0856f;

        internal static void CalibrateModel(Transform holder, Transform model)
        {
            // File units can be applied to either the FBX root or its vertices.
            Bounds bounds = CalculateBounds(holder);
            float widest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (widest <= .00001f) return;
            float scale = WidthMetres / widest;
            model.localScale *= scale;
            model.localPosition = (model.localPosition - bounds.center) * scale;
        }

        public static Bounds CalculateBounds(Transform holder)
        {
            Bounds result = default;
            bool found = false;
            var worldToHolder = holder.worldToLocalMatrix;
            foreach (var mesh in holder.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mesh.sharedMesh == null) continue;
                Matrix4x4 toHolder = worldToHolder * mesh.transform.localToWorldMatrix;
                Bounds bounds = mesh.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = toHolder.MultiplyPoint3x4(new Vector3(
                        (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (i & 4) == 0 ? bounds.min.z : bounds.max.z));
                    if (found) result.Encapsulate(corner);
                    else { result = new Bounds(corner, Vector3.zero); found = true; }
                }
            }
            return result;
        }

        public bool TryEquip(GameObject player)
        {
            pose = player.GetComponentInChildren<ProtagonistAnimationController>(true);
            pose?.InitializeIfNeeded();
            var hand = pose != null && pose.LeftHandFestekSocket != null ? pose.LeftHandFestekSocket.parent : null;
            if (hand == null) return false;
            transform.SetParent(hand, false);
            transform.localScale = Vector3.one;
            transform.SetPositionAndRotation(pose.CardGripPosition, hand.rotation * pose.CardMountRotation);
            Vector3 scale = transform.lossyScale;
            transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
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
