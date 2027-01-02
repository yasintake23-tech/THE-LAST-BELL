using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TheLastBell.Player;
using TheLastBell.Interaction;

namespace TheLastBell.UI
{
    /// <summary>
    /// THE LAST BELL - Oyun i HUD ve Kullanc Arayz Yneticisi (Player HUD).
    /// Merkez imle (reticle), etkileim bildirimleri, durum mesajlar,
    /// dayankllk (stamina) bar, fener pil gstergesi ve not okuma panelini ynetir.
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        public static PlayerHUD Instance { get; private set; }

        [Header("--- Referanslar ---")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private FlashlightController flashlight;

        [Header("--- Merkez mlei (Reticle) ---")]
        [SerializeField] private Image reticleDot;
        [SerializeField] private Color reticleNormalColor = new Color(1f, 1f, 1f, 0.45f);
        [SerializeField] private Color reticleInteractColor = new Color(0.9f, 0.25f, 0.25f, 0.95f);

        [Header("--- Etkileim Bildirimi ---")]
        [SerializeField] private GameObject promptContainer;
        [SerializeField] private TextMeshProUGUI promptText;

        [Header("--- Durum Mesaj Bildirimi ---")]
        [SerializeField] private GameObject statusContainer;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private CanvasGroup statusCanvasGroup;

        [Header("--- Dayankllk (Stamina) Bar ---")]
        [SerializeField] private CanvasGroup staminaCanvasGroup;
        [SerializeField] private Image staminaFillImage;

        [Header("--- El Feneri Pil Gstergesi ---")]
        [SerializeField] private CanvasGroup batteryCanvasGroup;
        [SerializeField] private Image batteryFillImage;

        [Header("--- Not Okuma Paneli ---")]
        [SerializeField] private GameObject notePanelRoot;
        [SerializeField] private TextMeshProUGUI noteTitleText;
        [SerializeField] private TextMeshProUGUI noteContentText;
        [SerializeField] private Button noteCloseButton;

        public const string FpsPreference = "TLB_ShowFPS";
        public static bool ShowFPS => PlayerPrefs.GetInt(FpsPreference, 0) == 1;
        public static void SetShowFPS(bool enabled)
        {
            PlayerPrefs.SetInt(FpsPreference, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private TextMeshProUGUI fpsLabel;
        private float fpsElapsed;
        private int fpsFrames;

        private void UpdateFPS()
        {
            bool show = ShowFPS && !TheLastBell.Player.DeveloperCaptureCamera.Active;
            if (!show)
            {
                if (fpsLabel != null && fpsLabel.gameObject.activeSelf) fpsLabel.gameObject.SetActive(false);
                fpsElapsed = 0f;
                fpsFrames = 0;
                return;
            }
            if (fpsLabel == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                var go = new GameObject("Live_FPS_Counter", typeof(RectTransform));
                // Anchor to the canvas, inside the device safe area, so the value
                // cannot be pushed under a notch or off a 20:9 phone screen.
                go.transform.SetParent(canvas.rootCanvas != null ? canvas.rootCanvas.transform : canvas.transform, false);
                go.transform.SetAsLastSibling();
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = Vector2.one;
                rect.pivot = Vector2.one;
                rect.anchoredPosition = SafeInset(new Vector2(-12f, -12f));
                rect.sizeDelta = new Vector2(150f, 40f);
                var backdrop = go.AddComponent<Image>();
                backdrop.color = new Color(0f, 0f, 0f, .35f);
                backdrop.raycastTarget = false;
                fpsLabel = go.AddComponent<TextMeshProUGUI>();
                if (statusText != null) fpsLabel.font = statusText.font;
                fpsLabel.fontSize = 24f;
                fpsLabel.alignment = TextAlignmentOptions.Center;
                fpsLabel.color = Color.white;
                fpsLabel.raycastTarget = false;
                fpsLabel.text = "-- FPS";
                fpsLabel.margin = new Vector4(6f, 0f, 6f, 0f);
                go.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, .9f);
            }
            if (!fpsLabel.gameObject.activeSelf)
            {
                fpsLabel.gameObject.SetActive(true);
                fpsLabel.text = "-- FPS";
            }
            if (Time.timeScale <= 0f) { fpsElapsed = 0f; fpsFrames = 0; return; }
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            fpsElapsed += dt;
            fpsFrames++;
            if (fpsElapsed < .5f) return;
            fpsLabel.SetText("{0:0} FPS", fpsFrames / fpsElapsed);
            fpsElapsed = 0f;
            fpsFrames = 0;
        }

        // Distance from the physical screen corner that the OS reserves.
        private static Vector2 SafeInset(Vector2 anchored)
        {
            var area = Screen.safeArea;
            float top = Mathf.Max(0f, Screen.height - (area.y + area.height));
            return new Vector2(anchored.x + Mathf.Max(0f, Screen.width - (area.x + area.width)),
                               anchored.y - top);
        }

        private void OnApplicationPause(bool paused)
        {
            fpsElapsed = 0f;
            fpsFrames = 0;
        }

        private Coroutine statusFadeCoroutine;
        private bool isReadingNote = false;

        public bool IsReadingNote => isReadingNote;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            if (playerController == null) playerController = FindAnyObjectByType<FirstPersonController>();
            if (playerInteractor == null) playerInteractor = FindAnyObjectByType<PlayerInteractor>();
            if (flashlight == null) flashlight = FindAnyObjectByType<FlashlightController>();

            if (promptContainer != null) promptContainer.SetActive(false);
            if (statusContainer != null) statusContainer.SetActive(false);
            if (notePanelRoot != null) notePanelRoot.SetActive(false);

            StylePrompt(promptContainer, promptText, 32f, 460f, 68f);
            StylePrompt(statusContainer, statusText, 29f, 780f, 88f);
            reticleInteractColor = FacilityUI.Accent;
            if (noteTitleText != null)
            {
                noteTitleText.color = FacilityUI.Accent;
                noteTitleText.fontSize = 34;
            }
            if (noteContentText != null)
            {
                noteContentText.color = FacilityUI.Ink;
                noteContentText.fontSize = 27;
            }
            if (noteCloseButton != null)
            {
                FacilityUI.Button((RectTransform)noteCloseButton.transform, FacilityUI.Control);
                noteCloseButton.onClick.AddListener(CloseNoteUI);
            }
        }

        private static void StylePrompt(GameObject panel, TextMeshProUGUI label, float size, float width, float height)
        {
            if (panel == null || label == null) return;
            if (panel.transform != label.transform)
            {
                FacilityUI.Surface(panel, FacilityUI.Recess);
                FacilityUI.Rule(panel.transform, new Vector2(.02f,.93f), new Vector2(.98f,.97f), FacilityUI.Selected);
            }
            if (panel.transform is RectTransform rect && rect.anchorMin == rect.anchorMax)
                rect.sizeDelta = new Vector2(width, height);
            label.color = FacilityUI.Ink;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size - 6;
            label.fontSizeMax = size;
            label.margin = new Vector4(18, 8, 18, 8);
        }

        private void Start()
        {
            if (playerInteractor != null)
            {
                playerInteractor.OnPromptUpdated += SetPrompt;
                playerInteractor.OnStatusMessageTriggered += ShowStatusMessage;
            }

            if (playerController != null)
            {
                playerController.OnStaminaChanged += UpdateStamina;
            }

            if (flashlight != null)
            {
                flashlight.OnBatteryChanged += UpdateBattery;
            }
        }

        private void Update()
        {
            UpdateFPS();
            // Not okurken 'E', ESC veya bolukla kapatma
            if (isReadingNote && !TheLastBell.Player.DeveloperCaptureCamera.Active)
            {
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space))
                {
                    CloseNoteUI();
                }
            }
        }

        public void SetPrompt(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                if (promptContainer != null) promptContainer.SetActive(false);
                if (reticleDot != null)
                {
                    reticleDot.color = reticleNormalColor;
                    reticleDot.transform.localScale = Vector3.one;
                }
            }
            else
            {
                if (promptContainer != null) promptContainer.SetActive(true);
                bool touch = Application.isMobilePlatform || MobileControlManager.Instance?.IsMobileActive == true;
                if (promptText != null) promptText.text = touch && text.StartsWith("[E] - ") ? text.Substring(6) : text;
                if (reticleDot != null)
                {
                    reticleDot.color = reticleInteractColor;
                    reticleDot.transform.localScale = Vector3.one * 1.35f;
                }
            }
        }

        public void ShowStatusMessage(string message)
        {
            if (statusFadeCoroutine != null) StopCoroutine(statusFadeCoroutine);
            statusFadeCoroutine = StartCoroutine(StatusMessageRoutine(message));
        }

        private IEnumerator StatusMessageRoutine(string msg)
        {
            if (statusContainer != null) statusContainer.SetActive(true);
            if (statusText != null) statusText.text = msg;
            if (statusCanvasGroup != null) statusCanvasGroup.alpha = 1f;

            yield return new WaitForSeconds(2.4f);

            float elapsed = 0f;
            float fadeDur = 0.6f;
            while (elapsed < fadeDur)
            {
                elapsed += Time.deltaTime;
                if (statusCanvasGroup != null)
                {
                    statusCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDur);
                }
                yield return null;
            }

            if (statusContainer != null) statusContainer.SetActive(false);
        }

        private void UpdateStamina(float percent)
        {
            if (staminaFillImage != null)
            {
                // The generated HUD uses a sprite-less Image, so Filled has no effect.
                // Shrink its actual visible rectangle from the left instead.
                var r=staminaFillImage.rectTransform;
                r.anchorMin=new Vector2(0f,0f);
                r.anchorMax=new Vector2(Mathf.Clamp01(percent),1f);
                r.offsetMin=Vector2.zero;
                r.offsetMax=Vector2.zero;
                staminaFillImage.type=Image.Type.Simple;
                staminaFillImage.color=Color.Lerp(new Color(.87f,.33f,.19f),new Color(.78f,.83f,.75f),Mathf.Clamp01(percent));
            }

            // Stamina tam doluyken arayz sade tutmak iin yava yava gizle (alpha = 0)
            if (staminaCanvasGroup != null)
            {
                float targetAlpha = (percent >= 0.99f) ? 0f : 0.85f;
                staminaCanvasGroup.alpha = Mathf.MoveTowards(staminaCanvasGroup.alpha, targetAlpha, Time.deltaTime * 3f);
            }
        }

        private void UpdateBattery(float percent)
        {
            if (batteryFillImage != null)
            {
                batteryFillImage.fillAmount = percent;
            }
        }

        public void ShowNoteUI(string title, string content)
        {
            isReadingNote = true;
            if (notePanelRoot != null) notePanelRoot.SetActive(true);
            if (noteTitleText != null) noteTitleText.text = title;
            if (noteContentText != null) noteContentText.text = content;
            FacilityUI.Cue(transform);

            // Not okurken imleci gster
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void CloseNoteUI()
        {
            isReadingNote = false;
            if (notePanelRoot != null) notePanelRoot.SetActive(false);

            bool isMobile = Application.isMobilePlatform ||
                            (MobileControlManager.Instance != null && MobileControlManager.Instance.IsMobileActive);
            if (!isMobile)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void Configure(
            FirstPersonController fpc, PlayerInteractor interactor, FlashlightController flash,
            Image reticle, GameObject promptObj, TextMeshProUGUI promptTmp,
            GameObject statusObj, TextMeshProUGUI statusTmp, CanvasGroup statusCg,
            CanvasGroup stamCg, Image stamFill,
            GameObject noteRoot, TextMeshProUGUI noteTitleTmp, TextMeshProUGUI noteBodyTmp, Button noteBtn)
        {
            playerController = fpc;
            playerInteractor = interactor;
            flashlight = flash;
            reticleDot = reticle;
            promptContainer = promptObj;
            promptText = promptTmp;
            statusContainer = statusObj;
            statusText = statusTmp;
            statusCanvasGroup = statusCg;
            staminaCanvasGroup = stamCg;
            staminaFillImage = stamFill;
            notePanelRoot = noteRoot;
            noteTitleText = noteTitleTmp;
            noteContentText = noteBodyTmp;
            noteCloseButton = noteBtn;
        }
    }
}
