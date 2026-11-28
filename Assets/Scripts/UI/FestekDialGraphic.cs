using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    public sealed class FestekDialGraphic : MaskableGraphic
    {
        private const float Radius = 67f;
        private static readonly Color Brass = new Color(0.88f, 0.70f, 0.42f);
        private float degrees;
        private float demonstration = -1f;

        public void SetFeedback(float rotation, float gesture)
        {
            if (Mathf.Approximately(degrees, rotation) && Mathf.Approximately(demonstration, gesture)) return;
            degrees = rotation;
            demonstration = gesture;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Arc(mesh, new Color(0.31f, 0.34f, 0.34f), 0f, 360f, Radius, 1.4f);
            Arc(mesh, new Color(0.57f, 0.49f, 0.35f), 0f, 90f, Radius, 2.9f);
            Arc(mesh, Brass, 0f, degrees, Radius, 5f);
            Arc(mesh, Brass * 0.75f, degrees, 0f, Radius, 3.5f);
            Disc(mesh, Direction(degrees) * Radius, 4.5f, Brass);
            for (int i = 0; i <= 6; i++)
            {
                float angle = i * 15f;
                Line(mesh, Direction(angle) * 74f, Direction(angle) * (i % 3 == 0 ? 83f : 78f), 1.8f, Brass);
            }
            Vector2 arrow = Direction(44f) * 93f;
            Vector2 tangent = (Direction(45f) - Direction(43f)).normalized;
            Line(mesh, arrow - tangent * 11f, arrow + tangent * 2f, 2f, Brass);
            Line(mesh, arrow - tangent * 5f + Direction(44f) * 5f, arrow + tangent * 2f, 2f, Brass);
            Line(mesh, arrow - tangent * 5f - Direction(44f) * 5f, arrow + tangent * 2f, 2f, Brass);

            if (demonstration >= 0f)
            {
                float angle = Mathf.SmoothStep(0f, 90f, Mathf.Clamp01(demonstration / 0.79f));
                Vector2 finger = Direction(angle) * Radius;
                Color glow = new Color(1f, 0.88f, 0.62f, 0.83f * Mathf.Sin(Mathf.PI * demonstration));
                Arc(mesh, glow, Mathf.Max(-6f, angle - 30f), angle, Radius, 3.2f);
                Disc(mesh, finger, 7f, glow);
                Line(mesh, finger, finger + new Vector2(9f, -13f), 5f, glow);
            }
        }

        private static Vector2 Direction(float clockwise)
        {
            float radians = clockwise * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
        }

        private static void Arc(VertexHelper mesh, Color color, float start, float end, float radius, float width)
        {
            if (end <= start) return;
            int segments = Mathf.CeilToInt((end - start) / 5f);
            Vector2 previous = Direction(start) * radius;
            for (int i = 1; i <= segments; i++)
            {
                Vector2 point = Direction(Mathf.Lerp(start, end, (float)i / segments)) * radius;
                Line(mesh, previous, point, width, color);
                previous = point;
            }
        }

        private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(center, color, Vector2.zero);
            for (int i = 0; i <= 12; i++)
            {
                mesh.AddVert(center + Direction(i * 30f) * radius, color, Vector2.zero);
                if (i > 0) mesh.AddTriangle(start, start + i, start + i + 1);
            }
        }

        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 d = (b - a).normalized;
            Vector2 n = new Vector2(-d.y, d.x) * (width * 0.5f);
            int start = mesh.currentVertCount;
            mesh.AddVert(a + n, color, Vector2.zero);
            mesh.AddVert(b + n, color, Vector2.zero);
            mesh.AddVert(b - n, color, Vector2.zero);
            mesh.AddVert(a - n, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
