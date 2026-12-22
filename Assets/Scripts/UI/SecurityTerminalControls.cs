using System;
using UnityEngine;
using UnityEngine.UI;
using TheLastBell.Interaction;
using static TheLastBell.UI.SecurityTerminalDisplay;

namespace TheLastBell.UI
{
    public sealed class SecurityTerminalControls : MonoBehaviour
    {
        private Action<Vector2Int, int> move;
        private Action confirm;

        public static SecurityTerminalControls Create(FestekSecurityTerminal terminal)
        {
            return Create(terminal.Navigate, terminal.Confirm, terminal.Exit);
        }

        public static SecurityTerminalControls Create(Action<int> navigate, Action confirm, Action exitAction, Action<Vector2Int> directional = null)
        {
            var overlay = new GameObject("Terminal_Controls", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(SecurityTerminalControls));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 280;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            var safe = Rect("Safe area", overlay.transform, Vector2.zero, Vector2.zero);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.gameObject.AddComponent<SafeAreaFitter>();
            void Move(Vector2Int direction, int step)
            {
                if (directional == null) navigate(step);
                else directional(direction);
            }

            var group = Rect("Yön denetimleri", safe, new Vector2(-149f, 140f), new Vector2(212f, 207f));
            group.anchorMin = group.anchorMax = new Vector2(1f, 0f);
            MakeButton(group, "Yukarı", "↑", new Vector2(0, 69), new Vector2(65, 61), () => Move(Vector2Int.up, -1));
            MakeButton(group, "Aşağı", "↓", new Vector2(0, -69), new Vector2(65, 61), () => Move(Vector2Int.down, 1));
            MakeButton(group, "Sol", "←", new Vector2(-73, 0), new Vector2(63, 61), () => Move(Vector2Int.left, -1));
            MakeButton(group, "Sağ", "→", new Vector2(73, 0), new Vector2(63, 61), () => Move(Vector2Int.right, 1));
            MakeButton(group, "Onayla", "BAS", Vector2.zero, new Vector2(71, 66), confirm);
            var exit = MakeButton(safe, "Terminal_Exit", "Çıkış", new Vector2(-111, -58), new Vector2(120, 49), exitAction);
            exit.anchorMin = exit.anchorMax = Vector2.one;
            var overlayControls = overlay.GetComponent<SecurityTerminalControls>();
            overlayControls.move = Move;
            overlayControls.confirm = confirm;
            return overlayControls;
        }

        // PC'de fare olmadan da gezinme: ok tuşları yön, Enter/Boşluk onay.
        private void Update()
        {
            if (move == null || !DesktopGraphicsSettings.IsDesktop) return;
            if (Input.GetKeyDown(KeyCode.UpArrow)) move(Vector2Int.up, -1);
            else if (Input.GetKeyDown(KeyCode.DownArrow)) move(Vector2Int.down, 1);
            else if (Input.GetKeyDown(KeyCode.LeftArrow)) move(Vector2Int.left, -1);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) move(Vector2Int.right, 1);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                confirm?.Invoke();
        }

        private static RectTransform MakeButton(Transform parent, string name, string caption, Vector2 at, Vector2 size, Action action)
        {
            var background = Panel(parent, name, at, size, new Color(0.085f, 0.16f, 0.13f, 0.95f));
            background.raycastTarget = true;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.pressedColor = new Color(0.64f, 0.84f, 0.72f);
            colors.fadeDuration = 0.13f;
            button.colors = colors;
            button.onClick.AddListener(() => action());
            Label(background.rectTransform, caption, Vector2.zero, size, 26);
            return background.rectTransform;
        }
    }
}
