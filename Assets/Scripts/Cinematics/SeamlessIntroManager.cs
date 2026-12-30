using System.Collections;
using UnityEngine;
using TheLastBell.Player;
using TheLastBell.Interaction;
using TheLastBell.UI;

namespace TheLastBell.Cinematics
{
    // Publishes the first-person camera before the first gameplay frame.
    public class SeamlessIntroManager : MonoBehaviour
    {
        [Header("--- Kamera & Karakter Referansları ---")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Transform headBone;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;

        [Header("--- UI & Atmosfer ---")]
        [SerializeField] private PlayerHUD playerHUD;
        [SerializeField] private CanvasGroup introCanvasGroup;    // Açılış siyah ekran geçişi (varsa)

        private bool isIntroFinished = false;

        public bool IsIntroFinished => isIntroFinished;
        public event System.Action Completed;

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (playerController == null) playerController = FindAnyObjectByType<FirstPersonController>();
            if (playerInteractor == null) playerInteractor = FindAnyObjectByType<PlayerInteractor>();
            if (playerHUD == null) playerHUD = FindAnyObjectByType<PlayerHUD>();

            // Başlangıçta kontrolleri kapat
            if (playerController != null) playerController.enabled = false;
            if (playerInteractor != null) playerInteractor.enabled = false;
            if (MobileControlManager.Instance != null) MobileControlManager.Instance.SetIntroActive(true);

            // HUD ve imleci gizle
            if (playerHUD != null)
            {
                CanvasGroup hudCg = playerHUD.GetComponent<CanvasGroup>();
                if (hudCg != null) hudCg.alpha = 0f;
            }

            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private IEnumerator Start()
        {
            playerController?.SetCrouch(false);
            if (introCanvasGroup != null) introCanvasGroup.alpha = 0f;
            PrepareFirstPerson();
            var academy = FindAnyObjectByType<AcademyArrivalDirector>();
            if (!TheLastBell.Gameplay.MetroCheckpoint.PendingAcademyArrival &&
                TheLastBell.Gameplay.MetroCheckpoint.TryResume(playerController))
            {
                academy?.RestoreCompletedGate();
                PublishCompletion();
                yield break;
            }
            if (TheLastBell.Gameplay.DeveloperTestSession.LabMode)
            {
                FindAnyObjectByType<AcademyArrivalDirector>()?.RestoreCompletedGate();
                PublishCompletion();
                TheLastBell.Gameplay.DeveloperTestLab.Install(playerController);
                yield break;
            }
            if (academy && academy.Begin(playerController))
            {
                while (academy && academy.InProgress) yield return null;
            }
            if (TheLastBell.Gameplay.MetroCheckpoint.PendingAcademyArrival)
            {
                // Never publish a courtyard spawn when the mandatory entry failed.
                Debug.LogError("[AcademyArrival] Giriş sırası tamamlanamadı. Kayıt korunuyor.");
                if (playerController) playerController.AllowMovement = false;
                if (playerInteractor) playerInteractor.enabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                yield break;
            }
            PublishCompletion();
        }

        private void PrepareFirstPerson()
        {
            if (isIntroFinished) return;
            var mode = playerController != null ? playerController.GetComponent<CameraModeController>() : null;
            mode?.SetCameraMode(CameraViewMode.FirstPerson);
            if (mainCamera != null)
            {
                if (cameraPivot != null)
                {
                    GetEyePose(out Vector3 eye, out Quaternion view);
                    mainCamera.transform.SetPositionAndRotation(eye, view);
                    mainCamera.transform.SetParent(cameraPivot, true);
                }
                else if (playerController != null)
                {
                    mainCamera.transform.SetParent(playerController.transform, false);
                    mainCamera.transform.localPosition = new Vector3(0f, 1.65f, 0.18f);
                    mainCamera.transform.localRotation = Quaternion.identity;
                }
                if (mode == null) mainCamera.nearClipPlane = .06f;
            }

            // 1P modunda kamera tıkanmasını önle, 3P modunda tam vücudu göster
            if (CameraModeController.Instance != null)
            {
                CameraModeController.Instance.ApplyMeshVisibility(CameraModeController.Instance.IsThirdPerson);
            }
            else
            {
                SetHeadPartsShadowOnly(true);
            }

            // Kontrolleri ve etkileşimi aç
            if (playerController != null)
            {
                playerController.MobileMoveInput = Vector2.zero;
                playerController.MobileLookInput = Vector2.zero;
                playerController.MobileSprintInput = false;
                playerController.MobileCrouchInput = false;
                playerController.enabled = true;
            }
            if (playerInteractor != null)
            {
                playerInteractor.enabled = true;
            }

            // HUD / Reticle'ı görünür yap
            if (playerHUD != null)
            {
                CanvasGroup hudCg = playerHUD.GetComponent<CanvasGroup>();
                if (hudCg != null)
                {
                    StartCoroutine(FadeHUD(hudCg, 0f, 1f, 0.5f));
                }
            }

            bool isMobile = Application.isMobilePlatform ||
                            (MobileControlManager.Instance != null && MobileControlManager.Instance.IsMobileActive);

            if (MobileControlManager.Instance != null)
            {
                MobileControlManager.Instance.SetIntroActive(false);
            }
            else if (!isMobile)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

        }

        private void PublishCompletion()
        {
            if (isIntroFinished) return;
            isIntroFinished = true;
            Completed?.Invoke();
            Debug.Log($"[THE LAST BELL] Seamless Intro tamamlandı! True First Person aktif (isMobile={Application.isMobilePlatform}).");
        }

        private void GetEyePose(out Vector3 position, out Quaternion rotation)
        {
            var mode = playerController != null ? playerController.GetComponent<CameraModeController>() : null;
            if (mode != null && mode.TryGetFirstPersonPose(out position, out rotation)) return;
            position = cameraPivot != null ? cameraPivot.position : headBone != null ? headBone.position : mainCamera.transform.position;
            rotation = cameraPivot != null ? cameraPivot.rotation : playerController != null ? playerController.transform.rotation : mainCamera.transform.rotation;
        }

        private IEnumerator FadeHUD(CanvasGroup cg, float start, float end, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                cg.alpha = Mathf.Lerp(start, end, elapsed / duration);
                yield return null;
            }
            cg.alpha = end;
        }

        private void SetHeadPartsShadowOnly(bool shadowsOnly)
        {
            if (playerController == null) return;
            string[] headPartNames = new string[] {
                "AvatarHead", "AvatarEyelashes", "AvatarLeftEyeball", "AvatarRightEyeball", "AvatarTeethLower", "AvatarTeethUpper"
            };
            foreach (var name in headPartNames)
            {
                Transform t = playerController.transform.Find("Character_Model/" + name);
                if (t != null)
                {
                    Renderer r = t.GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.shadowCastingMode = shadowsOnly ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
                    }
                }
            }
        }

        public void Configure(Camera cam, Transform head, FirstPersonController fpc, PlayerInteractor interactor, PlayerHUD hud)
        {
            mainCamera = cam;
            headBone = head;
            playerController = fpc;
            playerInteractor = interactor;
            playerHUD = hud;
        }
    }
}
