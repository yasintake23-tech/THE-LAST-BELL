using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class MetroQuestItem : MonoBehaviour, IInventoryPhysicalItem
    {
        [SerializeField] private InventoryItemDefinition definition;
        private Renderer[] meshes;
        private Collider[] colliders;
        private Transform hand;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private bool initialized;

        public InventoryItemDefinition Definition => definition;

        public void Configure(InventoryItemDefinition item) => definition = item;

        private void Cache()
        {
            if (initialized) return;
            initialized = true;
            meshes = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }

        public void StoreAt(Transform pocket)
        {
            Cache();
            hand = null;
            SetVisible(false, false);
        }

        public bool TryEquip(GameObject player)
        {
            Cache();
            var rig = player.GetComponentInChildren<ProtagonistAnimationController>(true);
            rig?.InitializeIfNeeded();
            var animator = rig != null ? rig.AnimatorComponent : null;
            if (animator == null || !animator.isHuman) return false;
            hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (hand == null) return false;
            FollowHand();
            SetVisible(true, false);
            return true;
        }

        public void ResetWorld(bool available)
        {
            Cache();
            hand = null;
            transform.SetLocalPositionAndRotation(restPosition, restRotation);
            SetVisible(available, available);
        }

        public void ShowForInstallation(Transform slot)
        {
            Cache();
            hand = null;
            transform.SetPositionAndRotation(slot.position, slot.rotation);
            SetVisible(true, false);
        }

        private void SetVisible(bool rendered, bool interactive)
        {
            foreach (var mesh in meshes) mesh.enabled = rendered;
            foreach (var collider in colliders) collider.enabled = interactive;
        }

        private void LateUpdate()
        {
            if (hand != null) FollowHand();
        }

        private void FollowHand() => transform.SetPositionAndRotation(
            hand.TransformPoint(new Vector3(.018f,-.031f,.073f)), hand.rotation);
    }
}
