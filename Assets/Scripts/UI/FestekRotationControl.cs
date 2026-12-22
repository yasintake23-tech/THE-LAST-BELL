using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheLastBell.Interaction;

namespace TheLastBell.UI
{
    public sealed class FestekRotationControl : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private FestekSocketInteractable socket;
        private RectTransform dial;
        private FestekDialGraphic graphic;
        private static bool demonstrated;
        private Text progress;
        private bool hasAngle;
        private int finger = int.MinValue;
        private float lastAngle;
        private int shownDegrees = -1;

        public static GameObject Create(Transform canvas, FestekSocketInteractable socket)
        {
            var panel = new GameObject("Festek_Rotation_SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            var safe = (RectTransform)panel.transform;
            safe.SetParent(canvas, false);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;

            var background = new GameObject("Feştek Kadranı", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var target = background.rectTransform;
            target.SetParent(safe, false);
            target.anchorMin = target.anchorMax = new Vector2(0.82f, 0.38f);
            target.sizeDelta = new Vector2(342, 358);
            background.color = FacilityUI.Recess;
            FacilityUI.Rule(target, new Vector2(0,.99f), Vector2.one, FacilityUI.Accent);
            var heading = CreateText(target, "FEŞTEK", new Vector2(.5f, .89f), Vector2.zero, new Vector2(296, 42), 29);
            heading.color = FacilityUI.Accent;
            heading.fontStyle = FontStyle.Bold;
            heading.raycastTarget = false;
            var label = CreateText(target, DesktopGraphicsSettings.IsDesktop ? "Kadranı ← → tuşlarıyla çevir." : "Kadranı ok yönünde sürükle.",
                new Vector2(.5f, .12f), Vector2.zero, new Vector2(292, 54), 23);
            label.raycastTarget = false;

            var face = new GameObject("Kadran", typeof(RectTransform), typeof(FestekDialGraphic)).GetComponent<FestekDialGraphic>();
            var faceRect = face.rectTransform;
            faceRect.SetParent(target, false);
            faceRect.anchorMin = faceRect.anchorMax = new Vector2(.5f, .5f);
            faceRect.anchoredPosition = Vector2.up * 18f;
            faceRect.sizeDelta = new Vector2(224f, 224f);
            face.raycastTarget = false;

            var control = target.gameObject.AddComponent<FestekRotationControl>();
            control.socket = socket;
            control.dial = target;
            control.graphic = face;
            control.progress = CreateText(target, "", new Vector2(.5f, .5f), Vector2.up * 18f, new Vector2(170, 55), 30);
            control.progress.raycastTarget = false;
            control.UpdateMarker();

            var cancel = FacilityUI.Region(safe, "Feştek iptal", new Vector2(.82f,.38f), new Vector2(.82f,.38f));
            cancel.anchoredPosition = new Vector2(0, -233);
            cancel.sizeDelta = new Vector2(220, 87);
            var button = FacilityUI.Button(cancel, FacilityUI.Frame);
            FacilityUI.Text(cancel, "Etiket", "İPTAL", Vector2.zero, Vector2.one, 24, TextAnchor.MiddleCenter);
            button.onClick.AddListener(() =>
            {
                if (Time.timeScale <= 0f) return;
                FacilityUI.Cue(cancel);
                socket.CancelAndWithdraw();
            });
            return panel;
        }

        private static Text CreateText(Transform parent, string value, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize)
        {
            var text = new GameObject("Feştek", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = FacilityUI.Ink;
            return text;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (finger != int.MinValue || eventData.button != PointerEventData.InputButton.Left ||
                Time.timeScale <= 0f || !TryAngle(eventData, out lastAngle)) return;
            finger = eventData.pointerId;
            hasAngle = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != finger) return;
            if (Time.timeScale <= 0f || !TryAngle(eventData, out float angle))
            {
                hasAngle = false;
                return;
            }
            if (hasAngle)
            {
                float delta = Mathf.DeltaAngle(angle, lastAngle);
                float before = socket.RotationDegrees;
                socket.ApplyRotationDelta(delta);
                if (socket.RotationDegrees > before + 0.5f) demonstrated = true;
            }
            lastAngle = angle;
            hasAngle = true;
            UpdateMarker();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (finger == eventData.pointerId) ClearGesture();
        }

        private void OnEnable() => PointerUiSession.Begin();

        private void OnDisable()
        {
            PointerUiSession.End();
            ClearGesture();
        }
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ClearGesture();
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused) ClearGesture();
        }

        private void ClearGesture()
        {
            finger = int.MinValue;
            hasAngle = false;
        }

        private bool TryAngle(PointerEventData data, out float angle)
        {
            angle = 0f;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(dial, data.position, data.pressEventCamera, out Vector2 point))
                return false;
            point.y -= 18f;
            if (point.sqrMagnitude < 18f * 18f) return false;
            angle = Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg;
            return true;
        }

        private void Update()
        {
            HandleDesktopRotation();
            if (!demonstrated && socket != null && Time.timeScale > 0f) UpdateMarker();
        }

        private void HandleDesktopRotation()
        {
            if (!DesktopGraphicsSettings.IsDesktop || socket == null || Time.timeScale <= 0f) return;
            float axis = 0f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.UpArrow)) axis += 1f;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.DownArrow)) axis -= 1f;
            if (axis == 0f) return;
            float before = socket.RotationDegrees;
            socket.ApplyRotationDelta(axis * 55f * Time.unscaledDeltaTime);
            if (socket.RotationDegrees > before + 0.01f) demonstrated = true;
            UpdateMarker();
        }

        private void UpdateMarker()
        {
            int degrees = Mathf.RoundToInt(socket.RotationDegrees);
            if (degrees != shownDegrees)
            {
                progress.text = $"{degrees}° / 90°";
                shownDegrees = degrees;
            }
            graphic.SetFeedback(socket.RotationDegrees, demonstrated ? -1f : Mathf.Repeat(Time.unscaledTime * 0.43f, 1f));
        }
    }
}
