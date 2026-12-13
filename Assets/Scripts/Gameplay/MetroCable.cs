using UnityEngine;

namespace TheLastBell.Gameplay
{
    [DefaultExecutionOrder(110)]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class MetroCable : MonoBehaviour
    {
        [SerializeField] private Transform supply, connector, player;
        [SerializeField] private float length = 5.8f;
        private const int Sections = 28;
        private readonly Vector3[] smooth = new Vector3[57];
        private const float Radius = .019f;
        private const float SettledDistanceSquared = .0007f * .0007f;
        private const int SettleSteps = 24;
        private readonly Vector3[] points = new Vector3[Sections + 1];
        private readonly Vector3[] old = new Vector3[Sections + 1];
        private readonly Vector3[] collisionStart = new Vector3[Sections + 1];
        private readonly RaycastHit[] hits = new RaycastHit[8];
        private LineRenderer lead;
        private Vector3 lastSupply, lastTail, drawnSupply, drawnTail;
        private int quietSteps;
        private bool dirty;
        [SerializeField] private LineRenderer crossSection;

        public void Configure(Transform start, Transform end, Transform actor, LineRenderer cross)
        {
            supply = start;
            connector = end;
            player = actor;
            crossSection = cross;
        }

        private void OnEnable()
        {
            lead = GetComponent<LineRenderer>();
            if (supply == null || connector == null || crossSection == null) { enabled = false; return; }
            crossSection.enabled = false;
            lead.positionCount = smooth.Length;
            ResetLead();
        }

        public void ResetLead()
        {
            if (supply == null || connector == null) return;
            lastSupply = supply.position;
            lastTail = connector.position;
            quietSteps = 0;
            dirty = true;
            for (int i = 0; i <= Sections; i++)
            {
                float t=i/(float)Sections;
                Vector3 p=Vector3.Lerp(supply.position,connector.position,t);
                p.y=Mathf.Max(supply.position.y-.50f,p.y-Mathf.Sin(t*Mathf.PI)*.35f);
                old[i] = points[i] = p;
            }
            old[0] = points[0] = lastSupply;
            old[Sections] = points[Sections] = lastTail;
        }

        private void FixedUpdate()
        {
            Vector3 source = supply.position;
            Vector3 tail = connector.position;
            bool anchorMoved = (source - lastSupply).sqrMagnitude > SettledDistanceSquared ||
                (tail - lastTail).sqrMagnitude > SettledDistanceSquared;
            if (anchorMoved)
            {
                quietSteps = 0;
                lastSupply = source;
                lastTail = tail;
            }
            else if (quietSteps >= SettleSteps) return;

            float dt = Time.fixedDeltaTime;
            Vector3 gravity = Physics.gravity * (dt * dt);
            for (int i = 1; i < Sections; i++)
            {
                Vector3 current = points[i];
                collisionStart[i] = current;
                points[i] = current + Vector3.ClampMagnitude((current-old[i])*.72f,.12f)+gravity;
                old[i] = current;
            }

            float separation = Vector3.Distance(source, tail);
            float spacing=Mathf.Max(separation+.25f,Mathf.Min(length,separation+.65f))/Sections;
            for (int iteration = 0; iteration < 9; iteration++)
            {
                points[0] = source;
                points[Sections] = tail;
                for (int i = 0; i < Sections; i++)
                {
                    Vector3 span = points[i + 1] - points[i];
                    float distance = span.magnitude;
                    if (distance <= spacing || distance <= .0001f) continue;
                    Vector3 correction = span * ((distance - spacing) / distance);
                    if (i > 0) points[i] += correction * (i == Sections - 1 ? 1f : .5f);
                    if (i < Sections - 1) points[i + 1] -= correction * (i == 0 ? 1f : .5f);
                }
            }
            bool still = !anchorMoved;
            for (int i = 1; i < Sections; i++)
            {
                points[i] = Sweep(collisionStart[i],points[i]);
                if (Physics.Raycast(points[i]+Vector3.up*.22f,Vector3.down,out var floor,.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                    !floor.collider.transform.IsChildOf(player) && floor.normal.y > .6f)
                    points[i].y = Mathf.Max(points[i].y, floor.point.y + Radius);
                still &= (points[i] - collisionStart[i]).sqrMagnitude < SettledDistanceSquared;
            }
            quietSteps = still ? quietSteps + 1 : 0;
            dirty = true;
        }

        private Vector3 Sweep(Vector3 start, Vector3 goal)
        {
            Vector3 delta = goal - start;
            float distance = delta.magnitude;
            if (distance <= .0002f) return start;
            Vector3 direction = delta / distance;
            int count = Physics.SphereCastNonAlloc(start, Radius, direction, hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float allowed = distance;
            for (int i = 0; i < count; i++)
            {
                Transform surface = hits[i].collider.transform;
                if (surface.IsChildOf(player) || surface.IsChildOf(connector)) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0f, hits[i].distance - .002f));
            }
            return start + direction * allowed;
        }

        private void LateUpdate()
        {
            Vector3 source = supply.position;
            Vector3 tail = connector.position;
            if (!dirty && source == drawnSupply && tail == drawnTail) return;
            drawnSupply = points[0] = source;
            drawnTail = points[Sections] = tail;
            dirty = false;
            // Interpolate the physical nodes without altering contact endpoints.
            smooth[0]=points[0];
            for (int i=0;i<Sections;i++)
            {
                Vector3 p0=points[Mathf.Max(0,i-1)],p1=points[i],p2=points[i+1],p3=points[Mathf.Min(Sections,i+2)];
                Vector3 midpoint=.5f*((2f*p1)+(-p0+p2)*.5f+(2f*p0-5f*p1+4f*p2-p3)*.25f+(-p0+3f*p1-3f*p2+p3)*.125f);
                // Bound the interpolation so it cannot overshoot a floor or wall corner.
                smooth[i*2+1]=Vector3.Max(Vector3.Min(midpoint,Vector3.Max(p1,p2)),Vector3.Min(p1,p2));
                smooth[i*2+2]=p2;
            }
            lead.SetPositions(smooth);
        }
    }
}
