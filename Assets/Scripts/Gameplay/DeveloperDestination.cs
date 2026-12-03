using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class DeveloperDestination : MonoBehaviour
    {
        [SerializeField] private int stage;
        [SerializeField] private string label;
        [SerializeField] private GameObject sector;
        public int Stage => stage;
        public string Label => label;
        public GameObject Sector => sector;

        public void Configure(int index, string title, GameObject targetSector)
        {
            stage = index;
            label = title;
            sector = targetSector;
        }

        public bool TryGetSafePosition(CharacterController capsule, out Vector3 position)
        {
            position = transform.position;
            if (capsule == null || sector == null || !sector.activeInHierarchy) return false;
            foreach (var localOffset in SearchOffsets)
            {
                Vector3 sample = transform.TransformPoint(localOffset);
                if (!Physics.Raycast(sample + Vector3.up * .30f, Vector3.down,
                    out var floor, .62f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    floor.normal.y < .65f || floor.transform.IsChildOf(capsule.transform)) continue;
                Vector3 sole = floor.point + Vector3.up * .027f;
                float radius = capsule.radius + .015f;
                float height = Mathf.Max(1.83f, capsule.height);
                bool obstructed = false;
                foreach (var hit in Physics.OverlapCapsule(sole + Vector3.up * radius,
                    sole + Vector3.up * (height - radius), radius,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(capsule.transform)) { obstructed = true; break; }
                if (obstructed) continue;
                position = sole;
                return true;
            }
            return false;
        }

        private static readonly Vector3[] SearchOffsets =
        {
            Vector3.zero, Vector3.right * .35f, Vector3.left * .35f, Vector3.back * .35f, Vector3.forward * .35f
        };
    }
}
