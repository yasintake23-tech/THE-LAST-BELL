using UnityEngine;
using UnityEngine.EventSystems;

namespace TheLastBell.UI
{
    internal sealed class CinematicTouchPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler,
        IInitializePotentialDragHandler
    {
        private const int None = int.MinValue;
        private int pointer = None;
        private Vector2 origin, drag;
        public bool IsLookPad { get; set; }
        public Vector2 Move { get; private set; }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointer != None) return;
            pointer = eventData.pointerId;
            origin = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != pointer) return;
            float height = Mathf.Max(1, Screen.height);
            if (IsLookPad) drag += eventData.delta / height;
            else Move = Vector2.ClampMagnitude((eventData.position - origin) / (height * .13f), 1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != pointer) return;
            pointer = None;
            Move = Vector2.zero;
        }

        public Vector2 TakeLook()
        {
            Vector2 delta = drag;
            drag = Vector2.zero;
            return delta;
        }

        public void Clear()
        {
            pointer = None;
            Move = drag = Vector2.zero;
        }

        private void OnDisable() => Clear();
    }
}
