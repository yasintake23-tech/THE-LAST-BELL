using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TheLastBell.UI
{
    public sealed class HattesDragField : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<float> Move;
        private int? pointer;
        public void OnPointerDown(PointerEventData e)
        {
            if (pointer.HasValue) return;
            pointer = e.pointerId;
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if (pointer != e.pointerId || Time.timeScale <= 0f) return;
            var rect = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out Vector2 point))
                Move?.Invoke(Mathf.InverseLerp(rect.rect.xMin, rect.rect.xMax, point.x));
        }
        public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) pointer = null; }
        private void OnDisable() => pointer = null;
    }
}
