using UnityEngine;
using TheLastBell.Player;

namespace TheLastBell.UI
{
    /// <summary>Windows klavye, mouse, pencere odağı ve hızlı erişim katmanı.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class DesktopInputRouter : MonoBehaviour
    {
        private FirstPersonController controller;
        private MobileControlsUI mobileUi;
        private PlayerInventory inventory;
        private bool sprintToggle;
        private const string SprintTogglePref = "TLB_PC_SprintToggle";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!DesktopGraphicsSettings.IsDesktop || FindAnyObjectByType<DesktopInputRouter>() != null) return;
            var go = new GameObject("Desktop_Input_Router");
            DontDestroyOnLoad(go);
            go.AddComponent<DesktopInputRouter>();
        }

        private void Awake()
        {
            sprintToggle = PlayerPrefs.GetInt(SprintTogglePref, 0) == 1;
            DesktopGraphicsSettings.ApplySaved();
        }

        private void OnEnable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            PointerUiSession.Reset();
            controller = FindAnyObjectByType<FirstPersonController>();
            mobileUi = FindAnyObjectByType<MobileControlsUI>(FindObjectsInactive.Include);
            inventory = controller != null ? controller.GetComponent<PlayerInventory>() : null;
            DesktopGraphicsSettings.ApplySaved();
            MobileControlManager.Instance?.ApplyPlatformControls();
            LockGameplayCursor();
        }

        private void Update()
        {
            if (!DesktopGraphicsSettings.IsDesktop) return;
            if (Input.GetKeyDown(KeyCode.F11))
            {
                bool borderless = Screen.fullScreenMode == FullScreenMode.FullScreenWindow;
                Screen.fullScreenMode = borderless ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
                PlayerPrefs.SetInt(DesktopGraphicsSettings.DisplayModePref, borderless ? 2 : 1);
                PlayerPrefs.Save();
            }
            if (Input.GetKeyDown(KeyCode.Escape) && mobileUi != null && !IsInterfaceOpen())
                mobileUi.TogglePause();
            if (Input.GetKeyDown(KeyCode.Tab) && mobileUi != null && controller != null && controller.AllowMovement)
                mobileUi.OpenBag(false);
            HandleDeveloperMenuKey();
            HandleQuickSlots();
            if (IsInterfaceOpen()) UnlockCursor();
            else LockGameplayCursor();
        }

        private void HandleDeveloperMenuKey()
        {
            if (!Input.GetKeyDown(KeyCode.F8) || !DeveloperCheatMenu.Available) return;
            if (DeveloperCheatMenu.IsOpen) { DeveloperCheatMenu.Toggle(); return; }
            if (PointerUiSession.Active || (PlayerHUD.Instance != null && PlayerHUD.Instance.IsReadingNote)) return;
            DeveloperCheatMenu.Toggle();
        }

        private bool IsInterfaceOpen()
        {
            if (mobileUi != null && mobileUi.IsPaused) return true;
            if (PlayerHUD.Instance != null && PlayerHUD.Instance.IsReadingNote) return true;
            if (PointerUiSession.Active) return true;
            return Time.timeScale <= 0f;
        }

        private void HandleQuickSlots()
        {
            if (inventory == null || inventory.PhysicalItems == null || inventory.PhysicalItems.Count == 0 || IsInterfaceOpen()) return;
            KeyCode[] keys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5 };
            for (int i = 0; i < keys.Length; i++)
                if (Input.GetKeyDown(keys[i]) && i < inventory.PhysicalItems.Count)
                    inventory.ToggleEquipment(inventory.PhysicalItems[i]);
        }

        private void LockGameplayCursor()
        {
            if (controller == null || IsInterfaceOpen()) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                controller?.ResetDesktopInputs();
                UnlockCursor();
            }
            else if (!IsInterfaceOpen()) LockGameplayCursor();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) controller?.ResetDesktopInputs();
        }

        public static void SetSprintToggle(bool enabled)
        {
            PlayerPrefs.SetInt(SprintTogglePref, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
