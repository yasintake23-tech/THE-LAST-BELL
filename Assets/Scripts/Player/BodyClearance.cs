using UnityEngine;

namespace TheLastBell.Player
{
    internal static class BodyClearance
    {
        // A swept radius accounts for the thickness of the camera frustum or the visible limb.
        internal static Vector3 Sweep(Vector3 start, Vector3 end, float radius, Transform owner,
            RaycastHit[] hits, int mask = Physics.DefaultRaycastLayers, Transform excluded = null)
        {
            Vector3 path = end - start;
            float distance = path.magnitude;
            if (distance < .003f) return end;

            Vector3 axis = path / distance;
            int count = Physics.SphereCastNonAlloc(start, radius, axis, hits, distance,
                mask, QueryTriggerInteraction.Ignore);
            float safe = distance;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == null || BelongsTo(hit.transform, owner) || BelongsTo(hit.transform, excluded)) continue;
                safe = Mathf.Min(safe, Mathf.Max(0f, hit.distance - .012f));
            }
            return start + axis * safe;
        }

        private static bool BelongsTo(Transform hit, Transform root) => root != null && hit.IsChildOf(root);
    }
}
