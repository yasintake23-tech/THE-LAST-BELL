using System;
using UnityEngine;

namespace TheLastBell.Player
{
    /// <summary>
    /// THE LAST BELL - Gereki El Feneri Sistemi (Flashlight Controller).
    /// Kameray doal bir gecikmeyle (sway/lag) takip eder, a/kapa klik sesleri,
    /// pil tketimi, dk pil titremesi ve yeniden pil doldurma mekaniklerini ynetir.
    /// </summary>
    [DefaultExecutionOrder(130)]
    public class FlashlightController : MonoBehaviour
    {
        [Header("--- Işık Kaynağı (Spot Light) ---")]
        [SerializeField] private Light flashlightLight;
        [SerializeField] private Texture spotCookie;
        [SerializeField] private float baseIntensity = 4.2f;
        private float BeamIntensity => cinematicAim ? Mathf.Max(5.1f, baseIntensity * 1.32f) :
            Mathf.Lerp(Mathf.Clamp(baseIntensity * .58f, 1.6f, 2.7f), Mathf.Clamp(baseIntensity * .52f, 1.4f, 2.4f), undergroundMix)
            * (isPhysicsDropped ? 1f : proximityOutput);
        private static Texture2D softBeamCookie;
        [SerializeField] private bool isOn = true;

        [Header("--- Montaj & Kamera Takibi (Sway) ---")]
        [SerializeField] private Vector3 mountOffset = new Vector3(0.18f, -0.16f, 0.16f);
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private float swaySmoothSpeed = 14f;

        [Header("--- Pil Sistemi ---")]
        [SerializeField] private bool useBattery = true;
        [SerializeField] private float maxBattery = 100f;
        [SerializeField] private float currentBattery = 100f;
        [SerializeField] private float drainRatePerSecond = 0.25f; // Yaklaşık 7 dakika pil ömrü
        [SerializeField] private float lowBatteryThreshold = 20f;

        [Header("--- Ses Efektleri ---")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip switchOnClick;
        [SerializeField] private AudioClip switchOffClick;

        private PlayerInventory playerInventory;
        private RoomAtmosphere atmosphere;
        private float undergroundMix;
        private float proximityOutput = 1f, targetProximityOutput = 1f, nextBeamSample;
        private readonly RaycastHit[] beamHits = new RaycastHit[16];
        private float flickerTimer = 0f;
        private bool isPhysicsDropped = false;
        private bool isAttachedToHand = false;
        private bool arrivalStowed, arrivalLocked;
        public bool ArrivalLocked => arrivalLocked;
        public void SetArrivalStowed(bool stowed,bool locked)
        {
            arrivalStowed=stowed; arrivalLocked=locked;
            if(stowed) { isOn=false; if(flashlightLight) flashlightLight.enabled=false; }
            foreach(var r in GetComponentsInChildren<Renderer>(true)) r.enabled=!stowed;
            var actor=GetComponentInParent<FirstPersonController>();
            if(actor) actor.GetComponentInChildren<ProtagonistAnimationController>(true)?.SetFlashlightEquipped(!stowed);
            OnFlashlightToggled?.Invoke(isOn);
        }

        public event Action<float> OnBatteryChanged;
        public event Action<bool> OnFlashlightToggled;

        private Transform cinematicTarget;
        private Vector3 fixedOrigin, fixedDirection, normalLensPosition;
        private Quaternion normalLensRotation;
        private bool cinematicAim;
        private bool captureAim;
        private Vector3 captureOpening, captureOutward;
        private float captureMouthBlend, normalRange;
        private Quaternion captureRotation;
        private bool captureRotationReady;
        public bool HasSequenceAim => cinematicAim;

        public void AimForSequence(Transform target, Vector3 position, Vector3 direction)
        {
            if (flashlightLight == null || !isAttachedToHand || isPhysicsDropped) return;
            var lens = flashlightLight.transform;
            if (captureAim) ClearSequenceAim();
            if (!cinematicAim)
            {
                normalLensRotation = lens.localRotation;
                normalLensPosition = lens.localPosition;
            }
            cinematicAim = true;
            cinematicTarget = target;
            fixedOrigin = position;
            fixedDirection = direction;
        }

        public void AimForCapture(Transform face, Vector3 opening, Vector3 outward, float mouthBlend)
        {
            if (flashlightLight == null || !isAttachedToHand || isPhysicsDropped || !isActiveAndEnabled) return;
            if (!captureAim)
            {
                ClearSequenceAim();
                AimForSequence(face, Vector3.zero, Vector3.zero);
                normalRange = flashlightLight.range;
                flashlightLight.range = Mathf.Min(normalRange, 6f);
                captureAim = true;
                captureRotationReady = false;
            }
            captureOpening = opening;
            captureOutward = outward;
            captureMouthBlend = mouthBlend;
            // Hold one steady beam for the shot without changing the saved switch or battery state.
            flashlightLight.enabled = true;
            flashlightLight.intensity = BeamIntensity;
        }

        public void ClearSequenceAim()
        {
            if (cinematicAim && flashlightLight != null)
                flashlightLight.transform.SetLocalPositionAndRotation(normalLensPosition, normalLensRotation);
            if (captureAim && flashlightLight != null)
            {
                transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                flashlightLight.range = normalRange;
                flashlightLight.enabled = isOn;
            }
            captureAim = false;
            cinematicAim = false;
            cinematicTarget = null;
        }

        private void LateUpdate()
        {
            if (!cinematicAim || flashlightLight == null) return;
            var lens = flashlightLight.transform;
            if (cinematicTarget != null)
            {
                var camera = Camera.main;
                var view = camera != null ? camera.transform : cameraTarget;
                if (view == null) return;
                Vector3 origin = view.position - Vector3.up * .13f;
                if (captureAim)
                {
                    // Keep the same lens on the near side of the mouth as the eye camera crosses it.
                    float setback = Mathf.Max(0f, .40f - Vector3.Dot(origin - captureOpening, captureOutward));
                    origin += captureOutward * (setback * captureMouthBlend);
                    Vector3 target = Vector3.Lerp(cinematicTarget.position, captureOpening, captureMouthBlend);
                    Vector3 aim = target - origin;
                    if (aim.sqrMagnitude > .001f)
                    {
                        Quaternion desired = Quaternion.LookRotation(aim, view.up);
                        captureRotation = captureRotationReady
                            ? Quaternion.Slerp(captureRotation, desired, 1f - Mathf.Exp(-18f * Time.deltaTime))
                            : desired;
                        captureRotationReady = true;
                    }
                    if (captureRotationReady)
                    {
                        // Move the physical torch as a unit. Its light stays in the calibrated lens socket.
                        transform.rotation = captureRotation * Quaternion.Inverse(normalLensRotation);
                        transform.position += origin - lens.position;
                    }
                    return;
                }
                Vector3 direction = cinematicTarget.position - origin;
                if (direction.sqrMagnitude > .001f)
                    lens.SetPositionAndRotation(origin, Quaternion.LookRotation(direction, Vector3.up));
            }
            else if (fixedDirection.sqrMagnitude > .001f)
                lens.SetPositionAndRotation(fixedOrigin, Quaternion.LookRotation(fixedDirection, Vector3.up));
        }

        public const float LensOffset = 0.122f;
        public bool IsOn => isOn;
        public Transform Lens => flashlightLight != null ? flashlightLight.transform : null;
        public float BatteryPercent => currentBattery / maxBattery;
        public bool IsPhysicsDropped => isPhysicsDropped;

        public void SetPhysicsDropped(bool dropped)
        {
            if (dropped) ClearSequenceAim();
            isPhysicsDropped = dropped;
        }

        public void SetAttachedToHand(bool attachedToHand)
        {
            if (!attachedToHand) ClearSequenceAim();
            isAttachedToHand = attachedToHand;
        }

        private void Awake()
        {
            if (flashlightLight == null)
            {
                var spot = transform.Find("SpotLight")?.GetComponent<Light>();
                flashlightLight = spot != null ? spot : GetComponentInChildren<Light>();
            }
            if (cameraTarget == null && transform.parent != null)
            {
                var cam = transform.parent.GetComponentInChildren<Camera>();
                cameraTarget = cam != null ? cam.transform : transform.parent;
            }
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            playerInventory = GetComponentInParent<PlayerInventory>();
            var view = Camera.main;
            if (view != null) atmosphere = view.GetComponentInParent<RoomAtmosphere>();

            if (flashlightLight != null)
            {
                ApplyRealisticLightSettings();
                flashlightLight.enabled = isOn;
            }
        }

        public void ApplyRealisticLightSettings()
        {
            if (flashlightLight == null) return;

            flashlightLight.type = LightType.Spot;
            flashlightLight.renderMode = LightRenderMode.ForcePixel;
            flashlightLight.range = Application.isMobilePlatform ? 23f : 28f;
            flashlightLight.spotAngle = 74f;
            flashlightLight.innerSpotAngle = 22f;
            flashlightLight.intensity = BeamIntensity;
            flashlightLight.shadows = LightShadows.Soft;
            flashlightLight.shadowResolution = Application.isMobilePlatform
                ? UnityEngine.Rendering.LightShadowResolution.Medium
                : UnityEngine.Rendering.LightShadowResolution.High;
            flashlightLight.shadowBias = 0.015f;
            flashlightLight.shadowNormalBias = 0.15f;
            flashlightLight.shadowNearPlane = 0.12f;
            flashlightLight.color = new Color(1.0f, 0.96f, 0.88f, 1.0f);
            // A continuous radial penumbra, rather than a hard projected circle.
            if (!softBeamCookie)
            {
                const int size = 128;
                softBeamCookie = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
                {
                    name = "Soft physical flashlight beam",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f).magnitude;
                    float weight = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.06f, .96f, r)));
                    byte v = (byte)Mathf.RoundToInt(weight * 255f);
                    pixels[y * size + x] = new Color32(v, v, v, v);
                }
                softBeamCookie.SetPixels32(pixels);
                softBeamCookie.Apply(true, true);
            }
            flashlightLight.cookie = softBeamCookie;

            // A Unity cylinder is two units long before scaling. The barrel's authored scale puts its cap at 0.12 m.
            if (flashlightLight.transform.parent == transform && flashlightLight.name == "SpotLight")
                flashlightLight.transform.SetLocalPositionAndRotation(Vector3.forward * LensOffset, Quaternion.identity);
        }

        private void Update()
        {
            // Below street level use the authored output instead of the outdoor boost.
            // Keep the same beam optics, lens motion, battery and cinematic cues.
            float targetOutput = atmosphere != null && atmosphere.IsBelowEntrance(transform.position) ? 1f : 0f;
            undergroundMix = Mathf.MoveTowards(undergroundMix, targetOutput, Time.deltaTime * 2.8f);
            if (!isPhysicsDropped)
            {
                HandleSway();

                if (!DeveloperCaptureCamera.Active && Input.GetKeyDown(KeyCode.F))
                {
                    ToggleFlashlight();
                }

                if (!DeveloperCaptureCamera.Active && Input.GetKeyDown(KeyCode.R))
                {
                    ReloadBattery();
                }
            }

            UpdateBeamExposure();
            HandleBattery();
        }

        private void UpdateBeamExposure()
        {
            // Preserve authored cinematics, distant navigation, battery behavior
            // and dropped-torch light. Near indoor surfaces alone get less glare.
            if (cinematicAim || isPhysicsDropped || (undergroundMix < .5f && (atmosphere == null || !atmosphere.IsInterior)) || !isOn ||
                flashlightLight == null || !flashlightLight.enabled)
            {
                targetProximityOutput = 1f;
                proximityOutput = 1f;
                nextBeamSample = 0f;
                return;
            }
            if (Time.time >= nextBeamSample)
            {
                nextBeamSample = Time.time + .125f;
                Transform lens = flashlightLight.transform;
                Transform owner = playerInventory != null ? playerInventory.transform : transform.root;
                int count = Physics.RaycastNonAlloc(lens.position, lens.forward, beamHits, 4f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float nearest = 4f;
                for (int i = 0; i < count; i++)
                {
                    var hit = beamHits[i];
                    if (hit.collider == null || hit.transform.IsChildOf(owner) ||
                        hit.transform.IsChildOf(transform)) continue;
                    nearest = Mathf.Min(nearest, hit.distance);
                }
                // Minimum 55% output at <=1.25 m, authored intensity at 4 m.
                // Do not interpret a saturated hit buffer as a measured distance.
                targetProximityOutput = count == beamHits.Length ? 1f :
                    Mathf.Lerp(.40f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.25f, 4f, nearest)));
            }
            proximityOutput = Mathf.Lerp(proximityOutput, targetProximityOutput, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        private void HandleSway()
        {
            if (transform.parent == null) return;

            if (isAttachedToHand)
            {
                // Fiziksel fener ve SpotLight hüzmesi daima el soketiyle birebir senkronize kalır
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                return;
            }

            transform.localPosition = mountOffset;

            Quaternion targetWorldRot = transform.parent.rotation;
            if (cameraTarget != null)
            {
                Vector3 aimPoint = cameraTarget.position + cameraTarget.forward * 8.0f;
                Vector3 toAim = aimPoint - transform.position;
                if (toAim.sqrMagnitude > 0.01f)
                {
                    targetWorldRot = Quaternion.LookRotation(toAim.normalized, cameraTarget.up);
                }
            }

            if (swaySmoothSpeed > 0f && Time.deltaTime > 0f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, targetWorldRot, 1f - Mathf.Exp(-swaySmoothSpeed * Time.deltaTime));
            }
            else
            {
                transform.rotation = targetWorldRot;
            }
        }

        private void HandleBattery()
        {
            if (!isOn) return;
            if (cinematicAim)
            {
                if (flashlightLight != null) flashlightLight.intensity = BeamIntensity;
                return;
            }
            if (!useBattery)
            {
                if (flashlightLight != null) flashlightLight.intensity = BeamIntensity;
                return;
            }

            currentBattery = Mathf.Max(0f, currentBattery - drainRatePerSecond * Time.deltaTime);
            OnBatteryChanged?.Invoke(BatteryPercent);

            if (currentBattery <= 0f)
            {
                if (flashlightLight != null) flashlightLight.enabled = false;
                isOn = false;
                OnFlashlightToggled?.Invoke(false);
                return;
            }

            // Dk pil titremesi
            if (currentBattery < lowBatteryThreshold && flashlightLight != null)
            {
                flickerTimer -= Time.deltaTime;
                if (flickerTimer <= 0f)
                {
                    flickerTimer = UnityEngine.Random.Range(0.08f, 0.35f);
                    bool flickerOff = UnityEngine.Random.value < 0.25f;
                    flashlightLight.intensity = flickerOff ? BeamIntensity * 0.2f : BeamIntensity * UnityEngine.Random.Range(0.7f, 1.0f);
                }
            }
            else if (flashlightLight != null)
            {
                flashlightLight.intensity = BeamIntensity;
            }
        }

        public void ToggleFlashlight()
        {
            if (!isActiveAndEnabled || isPhysicsDropped || arrivalLocked) return;
            if(arrivalStowed) SetArrivalStowed(false,false);
            if (currentBattery <= 0f)
            {
                currentBattery = maxBattery;
            }

            isOn = !isOn;
            if (flashlightLight == null)
            {
                var spot = transform.Find("SpotLight")?.GetComponent<Light>();
                flashlightLight = spot != null ? spot : GetComponentInChildren<Light>();
            }

            if (flashlightLight != null)
            {
                flashlightLight.enabled = isOn || captureAim;
            }

            PlayClick(isOn);
            OnFlashlightToggled?.Invoke(isOn);
        }

        public void ReloadBattery()
        {
            if (playerInventory != null && playerInventory.ConsumeBattery())
            {
                currentBattery = maxBattery;
                if (!isOn) ToggleFlashlight();
                PlayClick(true);
                OnBatteryChanged?.Invoke(1.0f);
                Debug.Log("[THE LAST BELL] Fener pili deitirildi.");
            }
        }

        private void PlayClick(bool turningOn)
        {
            if (audioSource != null)
            {
                AudioClip clip = turningOn ? switchOnClick : switchOffClick;
                if (clip != null)
                {
                    audioSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
                    audioSource.PlayOneShot(clip, 0.85f);
                }
            }
        }

        public void ConfigureToggleAudio(AudioSource source, AudioClip on, AudioClip off)
        {
            audioSource = source;
            switchOnClick = on;
            switchOffClick = off;
        }

        public void Configure(Light spot, Transform cam, AudioSource aSource, AudioClip onClick, AudioClip offClick)
        {
            flashlightLight = spot;
            cameraTarget = cam;
            audioSource = aSource;
            switchOnClick = onClick;
            switchOffClick = offClick;
        }
    }
}
