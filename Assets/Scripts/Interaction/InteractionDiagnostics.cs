using UnityEngine;

namespace TheLastBell.Interaction
{
    public static class InteractionDiagnostics
    {
        public static bool Detailed { get; set; }
        public static string Target { get; private set; }
        public static string Reason { get; private set; }
        public static string ColliderName { get; private set; }
        public static string Layer { get; private set; }

        public static void Reject(Transform target, string reason, Collider blocker = null)
        {
            string nextTarget = target != null ? target.name : "—";
            string nextCollider = blocker != null ? blocker.name : "—";
            string nextLayer = blocker != null ? LayerMask.LayerToName(blocker.gameObject.layer) : "—";
            bool changed = Target != nextTarget || Reason != reason || ColliderName != nextCollider;
            Target = nextTarget;
            Reason = reason;
            ColliderName = nextCollider;
            Layer = nextLayer;
            if (Detailed && changed) Debug.Log($"[Etkileşim] {Target} | {Reason} | {ColliderName} ({Layer})");
        }
    }
}
