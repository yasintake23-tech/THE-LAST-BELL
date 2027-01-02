using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using TheLastBell.Interaction;

namespace TheLastBell.UI
{
    /// <summary>
    /// THE LAST BELL - Profesyonel Konsol/Mobil Standartlarında Dokunmatik Kontrol Arayüzü.
    /// Özellikler:
    /// - Sol Ekran: Dinamik Yüzen (Floating) Joystick, Deadzone (0.1f) ve yumuşak Lerp sönümleme.
    /// - Sağ Ekran: Dokunmatik serbest bakış (TouchLookZone) ile tam entegrasyon.
    /// - Aksiyon Butonları (Ergonomik Başparmak Yayı):
    ///     * FENER: Anında SpotLight aç/kapa + altın sarısı/kehribar iç parlama (#E5B842, %75 alfa).
    ///     * ÇÖMEL: Anında boy ve kamera geçişi (1.0m - 1.8m) + kehribar görsel geri bildirim.
    ///     * KOŞ: Basılı tutma (Hold) mantığıyla 2 kat hız + buz mavisi/beyaz parlama.
    ///     * ETKİLEŞİM: Yakında nesne varsa belirir, tek dokunuşla tetikler.
    /// - Taktil boyut darbesi (scale punch) ile dokunma hissi.
    /// </summary>
    public class MobileControlsUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IEndDragHandler
    {
        public static MobileControlsUI Instance { get; private set; }
        public Vector2 MovementInput => currentMoveInput;
        public bool IsSprinting => isSprinting;

        [Header("--- Karakter & Sistem Referansları ---")]
        [SerializeField] private FirstPersonController fpsController;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private FlashlightController flashlight;

        [Header("--- Daire Sanal Joystick (Sol Alt) ---")]
        [SerializeField] private RectTransform joystickTouchArea;
        [SerializeField] private RectTransform joystickBackground;
        [SerializeField] private RectTransform joystickHandle;
        [SerializeField] private CanvasGroup joystickCanvasGroup;
        [SerializeField] private float joystickRadius = 128f;
        [SerializeField] private float deadzone = 0.12f;
        [SerializeField] private float inputLerpSpeed = 30f;
        [SerializeField] private float idleJoystickAlpha = 0.65f;
        [SerializeField] private float activeJoystickAlpha = 0.95f;
        [SerializeField] private Vector2 defaultJoystickPosition = new Vector2(280f, 255f);

        [Header("--- Aksiyon Butonları ---")]
        [SerializeField] private Button actionButton;
        [SerializeField] private CanvasGroup actionButtonCanvasGroup;
        [SerializeField] private TextMeshProUGUI actionButtonText;
        [SerializeField] private Image actionButtonImage;

        [SerializeField] private Button sprintButton;
        [SerializeField] private Image sprintButtonImage;

        [SerializeField] private Button crouchButton;
        [SerializeField] private Image crouchButtonImage;

        [SerializeField] private Button flashlightButton;
        [SerializeField] private Image flashlightButtonImage;

        [SerializeField] private Button pauseButton;

        [Header("--- Renk Temaları (Minimalist Korku Füme & İnce Parlama) ---")]
        [SerializeField] private Color normalButtonColor = new Color(0.06f, 0.07f, 0.09f, 0.52f);
        [SerializeField] private Color flashlightActiveColor = new Color(0.85f, 0.68f, 0.25f, 0.78f);
        [SerializeField] private Color crouchActiveColor = new Color(0.88f, 0.48f, 0.18f, 0.78f);
        [SerializeField] private Color sprintActiveColor = new Color(0.45f, 0.78f, 0.92f, 0.80f);
        [SerializeField] private Color actionActiveColor = new Color(0.78f, 0.22f, 0.22f, 0.85f);

        private int movePointerId = int.MinValue;
        private Vector2 targetMoveInput = Vector2.zero;
        private Vector2 currentMoveInput = Vector2.zero;
        private bool isSprinting = false;
        private bool isPaused = false;
        private RectTransform parentRect;
        private GameObject pauseOverlayRoot;
        private TouchLookZone touchLookZone;
        private Coroutine resetVisualCoroutine;

        private void Awake()
        {
            Instance = this;
            if (joystickTouchArea == null) joystickTouchArea = GetComponent<RectTransform>();
            parentRect = (joystickBackground != null ? joystickBackground.parent as RectTransform : null)
                         ?? (transform.parent as RectTransform)
                         ?? joystickTouchArea;

            if (fpsController == null) fpsController = FindAnyObjectByType<FirstPersonController>();
            if (interactor == null) interactor = FindAnyObjectByType<PlayerInteractor>();
            if (flashlight == null) flashlight = FindAnyObjectByType<FlashlightController>();
            if (touchLookZone == null) touchLookZone = transform.parent != null ? transform.parent.GetComponentInChildren<TouchLookZone>(true) : FindAnyObjectByType<TouchLookZone>();

            if (joystickCanvasGroup == null && joystickBackground != null)
            {
                joystickCanvasGroup = joystickBackground.GetComponent<CanvasGroup>();
                if (joystickCanvasGroup == null) joystickCanvasGroup = joystickBackground.gameObject.AddComponent<CanvasGroup>();
            }

            if (actionButton != null && actionButtonCanvasGroup == null)
            {
                actionButtonCanvasGroup = actionButton.GetComponent<CanvasGroup>();
                if (actionButtonCanvasGroup == null) actionButtonCanvasGroup = actionButton.gameObject.AddComponent<CanvasGroup>();
            }

            ResetJoystickVisual(false);
            SetActionButtonVisible(false);
        }

        private void OnEnable()
        {
            if (movePointerId == int.MinValue)
            {
                ResetJoystickVisual(false);
            }
        }

        private void Start()
        {
            if (actionButton != null)
            {
                actionButton.onClick.AddListener(OnActionButtonClicked);
                FacilityUI.Button((RectTransform)actionButton.transform, FacilityUI.Control);
            }
            if (crouchButton != null) crouchButton.onClick.AddListener(OnCrouchButtonClicked);
            if (flashlightButton != null) flashlightButton.onClick.AddListener(OnFlashlightButtonClicked);
            if (pauseButton != null)
            {
                FacilityUI.Button((RectTransform)pauseButton.transform, FacilityUI.Frame);
                pauseButton.onClick.AddListener(() => { FacilityUI.Cue(pauseButton.transform); TogglePause(); });
                if (DeveloperTestSession.MenuEnabled) DeveloperCheatMenu.Install(pauseButton, this, interactor);
            }

            SetupSprintButtonHold();

            if (interactor != null)
            {
                interactor.OnPromptUpdated += OnInteractionPromptUpdated;
            }

            if (flashlight != null)
            {
                flashlight.OnFlashlightToggled += OnFlashlightStateChanged;
                UpdateFlashlightVisual(flashlight.IsOn);
            }
            else
            {
                var spot = GameObject.Find("SpotLight")?.GetComponent<Light>();
                UpdateFlashlightVisual(spot != null && spot.enabled);
            }

            UpdateCrouchVisual(fpsController != null && fpsController.IsCrouching);
            UpdateSprintVisual(isSprinting);
            ResetJoystickVisual(false);

            Debug.Log($"[MobileControlsUI] Başlatıldı -> FPC={fpsController != null}, Interactor={interactor != null}, Flashlight={flashlight != null}, JoystickBG={joystickBackground != null}, TouchLook={touchLookZone != null}, Radius={joystickRadius}");
        }

        private void SetupSprintButtonHold()
        {
            if (sprintButton == null) return;

            var holdBtn = sprintButton.GetComponent<MobileHoldButton>();
            if (holdBtn == null) holdBtn = sprintButton.gameObject.AddComponent<MobileHoldButton>();

            holdBtn.onPointerDown = RunStart;
            holdBtn.onPointerUp = RunStop;

            // Çift tetiklemeyi önlemek için eski EventTrigger delegate'lerini temizle
            var trigger = sprintButton.GetComponent<EventTrigger>();
            if (trigger != null && trigger.triggers != null)
            {
                trigger.triggers.Clear();
            }
        }

        private void OnDisable()
        {
            ResetAllTouchInput();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ResetAllTouchInput();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (interactor != null)
            {
                interactor.OnPromptUpdated -= OnInteractionPromptUpdated;
            }
            if (flashlight != null)
            {
                flashlight.OnFlashlightToggled -= OnFlashlightStateChanged;
            }

            Time.timeScale = 1f;
        }

        private void ResetAllTouchInput()
        {
            movePointerId = int.MinValue;
            targetMoveInput = Vector2.zero;
            currentMoveInput = Vector2.zero;
            if (isSprinting)
            {
                isSprinting = false;
                UpdateSprintVisual(false);
            }
            if (fpsController != null)
            {
                fpsController.MobileMoveInput = Vector2.zero;
                fpsController.MobileSprintInput = false;
            }
            ResetJoystickVisual(false);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (movePointerId == int.MinValue && joystickBackground != null)
            {
                joystickBackground.localPosition = GetRestingJoystickLocalPosition();
            }
        }

        private Vector3 GetRestingJoystickLocalPosition()
        {
            RectTransform host = (joystickBackground != null ? joystickBackground.parent as RectTransform : null) ?? parentRect;
            if (host == null) return Vector3.zero;

            Rect r = host.rect;
            if (r.width < 10f || r.height < 10f)
            {
                return new Vector3(-960f + defaultJoystickPosition.x, -540f + defaultJoystickPosition.y, 0f);
            }

            float halfW = joystickBackground != null ? joystickBackground.rect.width * 0.5f : 195f;
            float halfH = joystickBackground != null ? joystickBackground.rect.height * 0.5f : 195f;
            float marginX = Mathf.Max(defaultJoystickPosition.x, halfW + 40f);
            float marginY = Mathf.Max(defaultJoystickPosition.y, halfH + 40f);

            float lx = r.xMin + marginX;
            float ly = r.yMin + marginY;
            return new Vector3(lx, ly, 0f);
        }

        private void Update()
        {
            if (DeveloperCaptureCamera.Active) return;
            UpdateReportHint();
            if (ReportTutorial.Pending && !isPaused && !DeveloperCheatMenu.IsOpen && Time.timeScale > 0f && fpsController != null && fpsController.AllowMovement)
            {
                ResetAllTouchInput();
                // Guide the existing gameplay ÇANTA button instead of forcing the settings screen.
            }
            if (lockerLookOnly && actionButton != null && actionButton.gameObject.activeSelf)
                SetLockerControls(true);
            if (!DeveloperCheatMenu.IsOpen && (documentBag == null || !documentBag.gameObject.activeInHierarchy) &&
                Input.GetKeyDown(KeyCode.Escape))
            {
                if (PlayerHUD.Instance == null || !PlayerHUD.Instance.IsReadingNote)
                {
                    TogglePause();
                }
            }

            float dt = Time.deltaTime > 0f ? Time.deltaTime : Time.unscaledDeltaTime;
            StepMovement(dt);
        }

        public void StepMovement(float dt)
        {
            // Aktif donanım dokunması (fingerId >= 0) sona erdiyse veya kaybolduysa anında sıfırla
            if (movePointerId >= 0)
            {
                if (Input.touchCount == 0)
                {
                    ReleaseJoystickPointer(movePointerId);
                }
                else
                {
                    bool found = false;
                    for (int i = 0; i < Input.touchCount; i++)
                    {
                        Touch t = Input.GetTouch(i);
                        if (t.fingerId == movePointerId)
                        {
                            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                            {
                                ReleaseJoystickPointer(movePointerId);
                            }
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        ReleaseJoystickPointer(movePointerId);
                    }
                }
            }

            if (movePointerId == int.MinValue)
            {
                currentMoveInput = Vector2.zero;
                targetMoveInput = Vector2.zero;
            }
            else
            {
                float safeDt = dt > 0f ? dt : 0.016f;
                currentMoveInput = Vector2.Lerp(currentMoveInput, targetMoveInput, 1f - Mathf.Exp(-inputLerpSpeed * safeDt));
                if (targetMoveInput == Vector2.zero && currentMoveInput.sqrMagnitude < 0.0001f)
                {
                    currentMoveInput = Vector2.zero;
                }
            }

            if (fpsController != null && fpsController.enabled)
            {
                fpsController.MobileMoveInput = currentMoveInput;
                fpsController.MobileSprintInput = isSprinting;
            }
        }

        #region Görünür & Hızlı Tepkili 360° Sanal Joystick Olayları
        public void OnPointerDown(PointerEventData eventData)
        {
            if (Time.timeScale <= 0.001f || isPaused || lockerLookOnly) return;
            if (movePointerId != int.MinValue) return;
            float refWidth = eventData.pressEventCamera != null ? eventData.pressEventCamera.pixelWidth : Screen.width;
            if (eventData.position.x > refWidth * 0.55f) return;

            movePointerId = eventData.pointerId;

            if (resetVisualCoroutine != null)
            {
                StopCoroutine(resetVisualCoroutine);
                resetVisualCoroutine = null;
            }

            RectTransform bgParent = (joystickBackground != null ? joystickBackground.parent as RectTransform : null) ?? parentRect;
            if (joystickBackground != null && bgParent != null)
            {
                joystickBackground.gameObject.SetActive(true);

                Vector2 localFromCurrentCenter;
                bool hasLocal = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    joystickBackground, eventData.position, eventData.pressEventCamera, out localFromCurrentCenter);

                // Görünür joystick çemberinin içinden veya hemen yakınından dokunulursa merkez sabit kalır ve yön hemen hesaplanır
                if (hasLocal && localFromCurrentCenter.magnitude <= joystickRadius * 1.45f)
                {
                    UpdateJoystickFromLocalPoint(localFromCurrentCenter);
                }
                else if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    bgParent, eventData.position, eventData.pressEventCamera, out Vector2 localInParent))
                {
                    // Sol yarıdaki serbest alana dokunulursa joystick'i dokunulan yere taşı (ebeveyn local koordinatı ile hatasız)
                    Rect pr = bgParent.rect;
                    float pad = joystickRadius + 30f;
                    localInParent.x = Mathf.Clamp(localInParent.x, pr.xMin + pad, pr.xMin + Mathf.Max(pad, pr.width * 0.44f));
                    localInParent.y = Mathf.Clamp(localInParent.y, pr.yMin + pad, pr.yMax - pad);

                    joystickBackground.localPosition = new Vector3(localInParent.x, localInParent.y, 0f);
                    if (joystickHandle != null) joystickHandle.anchoredPosition = Vector2.zero;
                    targetMoveInput = Vector2.zero;
                }
            }

            if (joystickCanvasGroup != null)
            {
                joystickCanvasGroup.alpha = activeJoystickAlpha;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != movePointerId || joystickBackground == null) return;

            Vector2 localPoint;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBackground, eventData.position, eventData.pressEventCamera, out localPoint))
            {
                UpdateJoystickFromLocalPoint(localPoint);
            }
        }

        private void UpdateJoystickFromLocalPoint(Vector2 localPoint)
        {
            float effectiveRadius = Mathf.Max(40f, joystickRadius);
            Vector2 clamped = Vector2.ClampMagnitude(localPoint, effectiveRadius);

            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = clamped;
            }

            Vector2 raw = clamped / effectiveRadius;
            float mag = raw.magnitude;

            if (mag < deadzone)
            {
                targetMoveInput = Vector2.zero;
            }
            else
            {
                float normalizedMag = Mathf.Clamp01((mag - deadzone) / (1f - deadzone));
                targetMoveInput = raw.normalized * normalizedMag;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ReleaseJoystickPointer(eventData.pointerId);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            ReleaseJoystickPointer(eventData.pointerId);
        }

        private void ReleaseJoystickPointer(int pointerId)
        {
            if (pointerId == movePointerId)
            {
                movePointerId = int.MinValue;
                targetMoveInput = Vector2.zero;
                currentMoveInput = Vector2.zero;

                if (fpsController != null)
                {
                    fpsController.MobileMoveInput = Vector2.zero;
                }

                if (joystickHandle != null)
                {
                    joystickHandle.anchoredPosition = Vector2.zero;
                }

                ResetJoystickVisual(true);
            }
        }

        private void ResetJoystickVisual(bool animate)
        {
            if (joystickBackground == null) return;

            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = Vector2.zero;
            }

            if (resetVisualCoroutine != null)
            {
                StopCoroutine(resetVisualCoroutine);
                resetVisualCoroutine = null;
            }

            if (animate && gameObject.activeInHierarchy)
            {
                resetVisualCoroutine = StartCoroutine(FadeAndResetJoystickRoutine());
            }
            else
            {
                joystickBackground.localPosition = GetRestingJoystickLocalPosition();
                if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = idleJoystickAlpha;
            }
        }

        private IEnumerator FadeAndResetJoystickRoutine()
        {
            float elapsed = 0f;
            float duration = 0.16f;
            Vector3 startPos = joystickBackground.localPosition;
            Vector3 restPos = GetRestingJoystickLocalPosition();
            float startAlpha = (joystickCanvasGroup != null) ? joystickCanvasGroup.alpha : activeJoystickAlpha;

            while (elapsed < duration)
            {
                if (movePointerId != int.MinValue) yield break;

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                joystickBackground.localPosition = Vector3.Lerp(startPos, restPos, t);
                if (joystickCanvasGroup != null)
                {
                    joystickCanvasGroup.alpha = Mathf.Lerp(startAlpha, idleJoystickAlpha, t);
                }
                yield return null;
            }

            if (movePointerId == int.MinValue)
            {
                joystickBackground.localPosition = restPos;
                if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = idleJoystickAlpha;
            }
            resetVisualCoroutine = null;
        }
        #endregion

        #region Aksiyon Butonları & Taktil Geri Bildirim
        public void RunStart()
        {
            isSprinting = true;
            if (sprintButton != null) StartCoroutine(PunchButtonScaleRoutine(sprintButton.transform));
            UpdateSprintVisual(true);
        }

        public void RunStop()
        {
            isSprinting = false;
            UpdateSprintVisual(false);
        }

        private void OnActionButtonClicked()
        {
            if (Application.isPlaying && actionButton != null) StartCoroutine(PunchButtonScaleRoutine(actionButton.transform));

            if (interactor != null)
            {
                interactor.TriggerInteraction();
            }
        }

        private void OnCrouchButtonClicked()
        {
            if (crouchButton != null) StartCoroutine(PunchButtonScaleRoutine(crouchButton.transform));
            if (fpsController != null)
            {
                fpsController.ToggleCrouch();
                UpdateCrouchVisual(fpsController.IsCrouching);
            }
        }

        private void OnFlashlightButtonClicked()
        {
            if (flashlightButton != null) StartCoroutine(PunchButtonScaleRoutine(flashlightButton.transform));
            if (flashlight == null) flashlight = FindAnyObjectByType<FlashlightController>();

            if (flashlight == null || !flashlight.isActiveAndEnabled || flashlight.IsPhysicsDropped) return;
            flashlight.ToggleFlashlight();
            UpdateFlashlightVisual(flashlight.IsOn);
        }

        private void OnFlashlightStateChanged(bool isOn)
        {
            UpdateFlashlightVisual(isOn);
        }

        private void OnInteractionPromptUpdated(string prompt)
        {
            bool hasInteractable = !string.IsNullOrEmpty(prompt);
            SetActionButtonVisible(hasInteractable);

            if (hasInteractable && actionButtonText != null)
            {
                var label = prompt.StartsWith("[E] - ", StringComparison.Ordinal) ? prompt.Substring(6) : prompt;
                actionButtonText.text = label;
                actionButtonText.enableAutoSizing = true;
                actionButtonText.fontSizeMin = 15f;
                actionButtonText.fontSizeMax = 23f;
            }
        }

        private void SetActionButtonVisible(bool visible)
        {
            if (actionButtonCanvasGroup != null)
            {
                actionButtonCanvasGroup.alpha = visible ? 1f : 0f;
                actionButtonCanvasGroup.interactable = visible;
                actionButtonCanvasGroup.blocksRaycasts = visible;
            }
            else if (actionButton != null)
            {
                actionButton.gameObject.SetActive(visible);
            }

            if (visible && actionButtonImage != null)
            {
                actionButtonImage.color = actionActiveColor;
            }
        }

        public void UpdateFlashlightVisual(bool isOn)
        {
            if(flashlightButton && flashlight) flashlightButton.gameObject.SetActive(!flashlight.ArrivalLocked);
            if (flashlightButtonImage != null)
            {
                flashlightButtonImage.color = isOn ? flashlightActiveColor : normalButtonColor;
            }
        }

        public void UpdateCrouchVisual(bool isCrouched)
        {
            if (crouchButtonImage != null)
            {
                crouchButtonImage.color = isCrouched ? crouchActiveColor : normalButtonColor;
            }
        }

        public void UpdateSprintVisual(bool isSprint)
        {
            if (sprintButtonImage != null)
            {
                sprintButtonImage.color = isSprint ? sprintActiveColor : normalButtonColor;
            }
        }

        private IEnumerator PunchButtonScaleRoutine(Transform btnTransform)
        {
            if (btnTransform == null) yield break;

            Vector3 originalScale = Vector3.one;
            Vector3 targetScale = Vector3.one * 0.88f;

            float elapsed = 0f;
            float punchDur = 0.06f;

            while (elapsed < punchDur)
            {
                elapsed += Time.unscaledDeltaTime;
                btnTransform.localScale = Vector3.Lerp(originalScale, targetScale, elapsed / punchDur);
                yield return null;
            }

            elapsed = 0f;
            float returnDur = 0.10f;
            while (elapsed < returnDur)
            {
                elapsed += Time.unscaledDeltaTime;
                btnTransform.localScale = Vector3.Lerp(targetScale, originalScale, elapsed / returnDur);
                yield return null;
            }

            btnTransform.localScale = originalScale;
        }
        #endregion

        #region Duraklatma (Pause) & Hassasiyet Menüsü
        private DocumentBag documentBag;
        private Button tutorialBagButton;
        private Selectable[] tutorialPauseControls;
        private bool[] tutorialPauseOriginal;
        private bool tutorialPauseLocked;
        private TextMeshProUGUI reportHint, reportBagHint;
        private bool hintShown;

        private void UpdateReportHint()
        {
            bool pending = ReportTutorial.Pending;
            if (tutorialPauseControls != null && pending != tutorialPauseLocked)
            {
                for (int i = 0; i < tutorialPauseControls.Length; i++)
                {
                    var control = tutorialPauseControls[i];
                    if (control == null || control == tutorialBagButton) continue;
                    if (pending) { tutorialPauseOriginal[i] = control.interactable; control.interactable = false; }
                    else control.interactable = tutorialPauseOriginal[i];
                }
                tutorialPauseLocked = pending;
            }
            if (pending && !hintShown && pauseButton != null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                reportHint = CreateOverlayText(canvas.transform, "Belge yardımı",
                    "Topladığın belgeleri çantandan okuyabilirsin.\nÇanta’yı aç ve Notlar’a dokun.", 25,
                    new Vector2(0,-172), new Vector2(760,88), FacilityUI.Ink);
                var hintBacking = FacilityUI.Region(canvas.transform, "Belge yardımı çerçevesi",
                    new Vector2(.5f,.5f), new Vector2(.5f,.5f));
                hintBacking.anchoredPosition = reportHint.rectTransform.anchoredPosition;
                hintBacking.sizeDelta = reportHint.rectTransform.sizeDelta;
                FacilityUI.Surface(hintBacking.gameObject, FacilityUI.Recess);
                FacilityUI.Rule(hintBacking, new Vector2(0,.96f), Vector2.one, FacilityUI.Accent);
                reportHint.rectTransform.SetParent(hintBacking, false);
                reportHint.rectTransform.anchoredPosition = Vector2.zero;
                reportHint.raycastTarget = false;
                hintShown = true;
            }
            if (reportHint != null) reportHint.transform.parent.gameObject.SetActive(pending && !isPaused);
            ReportTutorial.Highlight(pauseButton, false);
            ReportTutorial.Highlight(tutorialBagButton, pending && isPaused);
            if (reportBagHint != null) reportBagHint.gameObject.SetActive(pending && isPaused);
        }

        private bool lockerLookOnly;

        internal void SetLockerControls(bool lookOnly)
        {
            lockerLookOnly = lookOnly;
            ResetAllTouchInput();
            if (joystickBackground != null) joystickBackground.gameObject.SetActive(!lookOnly);
            if (sprintButton != null) sprintButton.gameObject.SetActive(!lookOnly);
            if (crouchButton != null) crouchButton.gameObject.SetActive(!lookOnly);
            if (flashlightButton != null) flashlightButton.gameObject.SetActive(!lookOnly);
            if (actionButton != null) actionButton.gameObject.SetActive(!lookOnly);
        }

        internal bool IsPaused => isPaused;

        public void TogglePause()
        {
            if (ReportTutorial.Pending && !isPaused) { OpenBag(false); return; }
            SetPaused(!isPaused);
        }

        public void SetPaused(bool paused)
        {
            if (!paused && isPaused && ReportTutorial.Pending) return;
            isPaused = paused;
            if (isPaused)
            {
                if (reportHint != null) reportHint.transform.parent.gameObject.SetActive(false);
                ResetAllTouchInput();
                BuildPauseOverlayIfNeeded();
                if (pauseOverlayRoot != null) pauseOverlayRoot.SetActive(true);
                Time.timeScale = 0f;
            }
            else
            {
                if (documentBag != null) documentBag.gameObject.SetActive(false);
                if (pauseOverlayRoot != null) pauseOverlayRoot.SetActive(false);
                Time.timeScale = 1f;
            }

            if (MobileControlManager.Instance != null)
            {
                MobileControlManager.Instance.SetPaused(isPaused);
            }
        }

        public void ResumeGame()
        {
            SetPaused(false);
        }

        public void ReturnToMainMenu()
        {
            isPaused = false;
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        private void BuildPauseOverlayIfNeeded()
        {
            if (pauseOverlayRoot != null) return;

            Canvas parentCanvas = GetComponentInParent<Canvas>();
            Transform host = parentCanvas != null ? parentCanvas.transform : transform.parent;
            if (host == null) host = transform;

            pauseOverlayRoot = new GameObject("Mobile_Pause_Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            pauseOverlayRoot.transform.SetParent(host, false);
            pauseOverlayRoot.transform.SetAsLastSibling();

            RectTransform overlayRt = pauseOverlayRoot.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            Image bg = pauseOverlayRoot.GetComponent<Image>();
            bg.color = new Color(0.03f, 0.03f, 0.04f, 0.84f);

            // Orta Panel
            GameObject card = new GameObject("Pause_Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(pauseOverlayRoot.transform, false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(552f, 640f);
            FacilityUI.Surface(card, FacilityUI.Frame);
            FacilityUI.Rule(card.transform, new Vector2(0,.99f), Vector2.one, FacilityUI.Accent);

            // Başlık
            CreateOverlayText(card.transform, "Title", "DURAKLATILDI", 38, new Vector2(0f, 256f), new Vector2(476f, 55f), FacilityUI.Ink);

            // Hassasiyet Etiketi
            float currentSens = touchLookZone != null ? touchLookZone.LookSensitivity : PlayerPrefs.GetFloat(TouchLookZone.PREF_LOOK_SENSITIVITY, 0.18f);
            TextMeshProUGUI sensLabel = CreateOverlayText(card.transform, "SensLabel", $"Bakış Hassasiyeti: {Mathf.RoundToInt(currentSens * 100f)}%", 18, new Vector2(0f, 130f), new Vector2(360f, 30f), new Color(0.75f, 0.78f, 0.82f, 1f));

            // Hassasiyet Kaydırıcısı
            Slider slider = CreateOverlaySlider(card.transform, new Vector2(0f, 97f), new Vector2(320f, 28f), 0.05f, 0.50f, currentSens);
            slider.onValueChanged.AddListener((val) =>
            {
                if (touchLookZone == null) touchLookZone = FindAnyObjectByType<TouchLookZone>(FindObjectsInactive.Include);
                if (touchLookZone != null)
                {
                    touchLookZone.SetSensitivity(val);
                }
                else
                {
                    PlayerPrefs.SetFloat(TouchLookZone.PREF_LOOK_SENSITIVITY, val);
                }
                if (sensLabel != null) sensLabel.text = $"Bakış Hassasiyeti: {Mathf.RoundToInt(val * 100f)}%";
            });

            var dialogue = FindAnyObjectByType<TheLastBell.Gameplay.ChapterDialogue>();
            if (dialogue != null)
            {
                var subtitles = CreateOverlayButton(card.transform, "SubtitleToggle", "ALTYAZI", new Vector2(0f, 50f),
                    new Vector2(280f, 38f), new Color(0.16f, 0.21f, 0.25f));
                var label = subtitles.GetComponentInChildren<TextMeshProUGUI>();
                void RefreshSubtitles() => label.text = dialogue.SubtitlesVisible ? "ALTYAZI AÇIK" : "ALTYAZI KAPALI";
                RefreshSubtitles();
                subtitles.onClick.AddListener(() =>
                {
                    dialogue.SubtitlesVisible = !dialogue.SubtitlesVisible;
                    RefreshSubtitles();
                });
                CreateOverlayText(card.transform, "DialogueVolumeLabel", "Konuşma sesi", 18, new Vector2(0f, 6f),
                    new Vector2(320f, 28f), new Color(0.75f, 0.78f, 0.82f));
                var volume = CreateOverlaySlider(card.transform, new Vector2(0f, -25f), new Vector2(320f, 28f),
                    0f, 1f, dialogue.DialogueVolume);
                volume.onValueChanged.AddListener(value => dialogue.DialogueVolume = value);
            }

            var fpsToggle = CreateOverlayButton(card.transform, "ShowFPS", "FPS SAYACI", new Vector2(0f, -68f),
                new Vector2(280f, 38f), FacilityUI.Control);
            var fpsToggleLabel = fpsToggle.GetComponentInChildren<TextMeshProUGUI>();
            void RefreshFPS() => fpsToggleLabel.text = PlayerHUD.ShowFPS ? "FPS SAYACI AÇIK" : "FPS SAYACI KAPALI";
            RefreshFPS();
            fpsToggle.onClick.AddListener(() => { PlayerHUD.SetShowFPS(!PlayerHUD.ShowFPS); RefreshFPS(); });

            // Devam Et Butonu
            Button resumeBtn = CreateOverlayButton(card.transform, "ResumeBtn", "DEVAM ET", new Vector2(0f, -127f), new Vector2(365f, 56f), FacilityUI.Control);
            resumeBtn.onClick.AddListener(ResumeGame);

            // Ana Menü Butonu
            Button menuBtn = CreateOverlayButton(card.transform, "MenuBtn", "ANA MENÜ", new Vector2(0f, -187f), new Vector2(365f, 50f), new Color(.23f, .15f, .139f));
            menuBtn.onClick.AddListener(ReturnToMainMenu);
            var bagButton = CreateOverlayButton(card.transform, "Bag", "ÇANTA", new Vector2(0f, -250f),
                new Vector2(365f, 58f), FacilityUI.Selected);
            tutorialBagButton = bagButton;
            tutorialPauseControls = card.GetComponentsInChildren<Selectable>(true);
            tutorialPauseOriginal = new bool[tutorialPauseControls.Length];
            reportBagHint = CreateOverlayText(card.transform, "Çanta yardımı", "Çanta bölümünü aç.", 15,
                new Vector2(0,-294), new Vector2(360,27), new Color(.98f,.84f,.62f));
            reportBagHint.raycastTarget = false;
            reportBagHint.gameObject.SetActive(ReportTutorial.Pending);
            bagButton.onClick.AddListener(() => OpenBag(true));
        }

        public void OpenBag(bool fromPause)
        {
            if (fromPause)
            {
                if (!isPaused) return;
            }
            else if (isPaused || lockerLookOnly || Time.timeScale <= 0f || fpsController == null || !fpsController.AllowMovement)
                return;
            if (!fromPause) SetPaused(true);
            if (pauseOverlayRoot == null) return;
            if (documentBag == null)
            {
                var panel = new GameObject("Document_Bag", typeof(RectTransform));
                panel.transform.SetParent(pauseOverlayRoot.transform, false);
                documentBag = panel.AddComponent<DocumentBag>();
            }
            var inventory = fpsController != null ? fpsController.GetComponent<PlayerInventory>() : null;
            documentBag.Open(inventory, ReportTutorial.Pending, () =>
            {
                if (fromPause) documentBag.gameObject.SetActive(false);
                else ResumeGame();
            }, ResumeGame);
        }

        private TextMeshProUGUI CreateOverlayText(Transform parent, string name, string text, int fontSize, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            return tmp;
        }

        private Button CreateOverlayButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Button btn = FacilityUI.Button(rt, bgColor);
            btn.onClick.AddListener(() => FacilityUI.Cue(btn.transform));
            CreateOverlayText(go.transform, "Label", label, 24, Vector2.zero, size, FacilityUI.Ink).raycastTarget = false;
            return btn;
        }

        private Slider CreateOverlaySlider(Transform parent, Vector2 pos, Vector2 size, float minVal, float maxVal, float initialVal)
        {
            GameObject root = new GameObject("SensitivitySlider", typeof(RectTransform), typeof(Slider));
            root.transform.SetParent(parent, false);
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = pos;
            rootRt.sizeDelta = size;

            GameObject track = new GameObject("Background", typeof(RectTransform), typeof(Image));
            track.transform.SetParent(root.transform, false);
            RectTransform trackRt = track.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0f, 0.35f);
            trackRt.anchorMax = new Vector2(1f, 0.65f);
            trackRt.offsetMin = Vector2.zero;
            trackRt.offsetMax = Vector2.zero;
            track.GetComponent<Image>().color = new Color(0.22f, 0.24f, 0.28f, 1f);

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.35f);
            faRt.anchorMax = new Vector2(1f, 0.65f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRt = fill.GetComponent<RectTransform>();
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.75f, 0.60f, 0.28f, 1f);

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(root.transform, false);
            RectTransform haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = Vector2.zero;
            haRt.offsetMax = Vector2.zero;

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(24f, 24f);
            handle.GetComponent<Image>().color = new Color(0.95f, 0.95f, 0.95f, 1f);

            Slider slider = root.GetComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.value = Mathf.Clamp(initialVal, minVal, maxVal);
            return slider;
        }
        #endregion

        public void Configure(FirstPersonController fpc, PlayerInteractor pint, FlashlightController flash,
            RectTransform touchArea, RectTransform bg, RectTransform handle,
            Button btnAction, Button btnSprint, Button btnCrouch, Button btnFlash, Button btnPause = null)
        {
            fpsController = fpc;
            interactor = pint;
            flashlight = flash;
            joystickTouchArea = touchArea;
            joystickBackground = bg;
            joystickHandle = handle;
            actionButton = btnAction;
            sprintButton = btnSprint;
            crouchButton = btnCrouch;
            flashlightButton = btnFlash;
            if (btnPause != null) pauseButton = btnPause;
        }
    }
}
