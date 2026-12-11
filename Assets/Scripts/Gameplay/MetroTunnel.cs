using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class MetroTunnel : MonoBehaviour
    {
        public const float FirstBoundary = 122.4f;
        public const float SegmentLength = 18f;
        [SerializeField] private Transform trackOrigin;
        [SerializeField] private Transform[] pool;
        private int firstIndex;
        private int visibleBand = int.MinValue;

        public int ActiveSegments { get; private set; }
        public int Capacity => pool.Length;
        public void Configure(Transform origin, Transform[] segments)
        {
            trackOrigin = origin;
            pool = segments;
        }

        public void ResetPool()
        {
            firstIndex = 0;
            for (int i = 0; i < pool.Length; i++) Place(i);
            visibleBand = int.MinValue;
            Visibility(35f);
        }

        public void Follow(Transform train)
        {
            float along = trackOrigin.InverseTransformPoint(train.position).z;
            // Retain over three segments behind the rear cab. The tunnel's bounded
            // practical lighting and visibility falloff conceal recycling from windows.
            while (FirstBoundary + (firstIndex + 1) * SegmentLength < along - 91f)
            {
                Place(firstIndex + pool.Length);
                firstIndex++;
                visibleBand = int.MinValue;
            }
            Visibility(along);
        }

        private void Place(int index)
        {
            Transform tile = pool[index % pool.Length];
            tile.localPosition = Vector3.forward * (FirstBoundary + index * SegmentLength);
        }

        private void Visibility(float along)
        {
            int band = Mathf.FloorToInt((along - FirstBoundary) / SegmentLength);
            if (band == visibleBand) return;
            visibleBand = band;
            ActiveSegments = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                int index = firstIndex + i;
                bool near = index < 2 || (index >= band - 5 && index <= band + 6);
                // While the train is still in the station, keep only the first
                // dark horizon tiles resident. The pool is pre-authored and bounded.
                var segment = pool[index % pool.Length].gameObject;
                if (segment.activeSelf != near) segment.SetActive(near);
                if (near) ActiveSegments++;
            }
        }
    }
}
