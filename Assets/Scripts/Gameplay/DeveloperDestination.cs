using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class DeveloperDestination : MonoBehaviour
    {
        [SerializeField] private int stage;
        [SerializeField] private string label;
        public int Stage => stage;
        public string Label => label;

        public void Configure(int index, string title)
        {
            stage = index;
            label = title;
        }

        public bool TryGetSafePosition(CharacterController capsule, out Vector3 position)
        {
            position = transform.position;
            if (capsule == null || !Physics.Raycast(position + Vector3.up * .42f, Vector3.down,
                    out var floor, .82f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                floor.normal.y < .65f || floor.transform.IsChildOf(capsule.transform)) return false;
            position = floor.point + Vector3.up * .022f;
            float radius = capsule.radius + .015f;
            float height = Mathf.Max(1.83f, capsule.height);
            foreach (var hit in Physics.OverlapCapsule(position + Vector3.up * radius,
                         position + Vector3.up * (height - radius), radius,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(capsule.transform)) return false;
            return true;
        }
    }
}
