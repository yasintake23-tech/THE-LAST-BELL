using UnityEngine;

namespace TheLastBell.Interaction
{
    public sealed class FacilityFloorIndicator : MonoBehaviour
    {
        [SerializeField] private Renderer screen;
        [SerializeField] private Texture2D[] frames;
        private MaterialPropertyBlock properties;
        private int current = -1;

        public void Configure(Renderer display, Texture2D[] textures)
        {
            screen = display;
            frames = textures;
        }

        public void SetFloor(int floor)
        {
            if (current == floor) return;
            current = floor;
            properties ??= new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", frames[floor]);
            screen.SetPropertyBlock(properties);
        }
    }
}
