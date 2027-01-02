using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using TheLastBell.Player;
using TheLastBell.Interaction;
using TheLastBell.Gameplay;
using TheLastBell.Cinematics;
using TheLastBell.UI;

namespace TheLastBell.Editor
{
    /// <summary>
    /// THE LAST BELL - Automated Functional & Visual Verification Suite (EditMode / BatchMode).
    /// Runs 8-direction analog joystick tests, camera-relative movement at 0/90/180 deg yaw,
    /// simultaneous multi-touch move+look, release stop, resolution dp layout checks (2340x1080),
    /// 7-layer Humanoid animation & physical flashlight verification,
    /// Chapter I environment / toe alignment / 13-state Feştek & CRT TV narrative puzzle simulation,
    /// and captures rendered Gameplay HUD + Flashlight + Environment + Puzzle screenshots.
    /// </summary>
    public static class VerificationSuite
    {
        public static bool RunAll(out string report)
        {
            var sb = new StringBuilder();
            var failures = new List<string>();
            sb.AppendLine("=== THE LAST BELL - Functional & Visual Verification Suite ===");

            string scenePath = "Assets/Scenes/AbandonedSchool.unity";
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            try
            {
                // Apply Android High Quality for accurate lighting/shadow verification
                if (QualitySettings.names.Length > 3)
                {
                    QualitySettings.SetQualityLevel(3, true);
                }

                VerifyLayoutAcrossResolutions(sb, failures);
                VerifyLightingAndFlashlightConfig(sb, failures);
                VerifyAnimationAndPhysicalFlashlight(sb, failures);
                RunFunctionalMovementAndJoystickTests(sb, failures);
                CaptureVisualScreenshots(sb);
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                VerifyChapter1ProductionAndPuzzleArc(sb, failures);
                VerifyContactObstruction(sb, failures);
                VerifyDeveloperConfiguration(sb, failures);
                VerifyCinematicCapture(sb, failures);
                VerifyAtmosphereDressing(sb, failures);
                VerifyLightingBalance(sb, failures);
                VerifyMatenActivation(sb, failures);
                VerifyMatenFirstContact(sb, failures);
                VerifyForgottenTransit(sb, failures);
            }
            catch (Exception ex)
            {
                failures.Add("Unhandled exception in VerificationSuite: " + ex);
            }
            finally
            {
                // Reopen clean scene from disk so test perturbations never persist
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            if (failures.Count > 0)
            {
                sb.AppendLine("VerificationSuite FAILED:");
                foreach (var f in failures)
                {
                    sb.AppendLine("  - " + f);
                    Debug.LogError("[VerificationSuite] " + f);
                }
                report = sb.ToString();
                return false;
            }

            sb.AppendLine("VerificationSuite PASSED with 0 failures.");
            report = sb.ToString();
            Debug.Log(report);
            return true;
        }

        private static Canvas FindGameplayHudCanvas() =>
            UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(candidate => candidate.gameObject.name == "Gameplay_HUD_Canvas");

        private static void VerifyLayoutAcrossResolutions(StringBuilder sb, List<string> failures)
        {
            var canvas = FindGameplayHudCanvas();
            var scaler = canvas != null ? canvas.GetComponent<CanvasScaler>() : null;
            var mcUI = UnityEngine.Object.FindAnyObjectByType<MobileControlsUI>(FindObjectsInactive.Include);

            if (scaler == null || mcUI == null)
            {
                failures.Add("CanvasScaler or MobileControlsUI missing in AbandonedSchool.unity.");
                return;
            }

            var joyBgRT = GameObject.Find("Joystick_Background")?.GetComponent<RectTransform>();
            var joyHandleRT = GameObject.Find("Joystick_Handle")?.GetComponent<RectTransform>();
            var sprintRT = GameObject.Find("Mobile_SprintButton")?.GetComponent<RectTransform>();
            var crouchRT = GameObject.Find("Mobile_CrouchButton")?.GetComponent<RectTransform>();
            var flashRT = GameObject.Find("Mobile_FlashlightButton")?.GetComponent<RectTransform>();
            var actionRT = GameObject.Find("Mobile_ActionButton")?.GetComponent<RectTransform>();
            var pauseRT = GameObject.Find("Mobile_PauseButton")?.GetComponent<RectTransform>();

            if (joyBgRT == null || joyHandleRT == null || sprintRT == null || crouchRT == null || flashRT == null || actionRT == null)
            {
                failures.Add("One or more mobile UI RectTransforms are missing.");
                return;
            }

            var joyCg = joyBgRT.GetComponent<CanvasGroup>();
            if (joyCg == null || joyCg.alpha < 0.5f)
            {
                failures.Add($"Joystick_Background CanvasGroup alpha ({joyCg?.alpha}) must be >= 0.50 so joystick stays visible.");
            }
            if (joyBgRT.GetComponent<Image>()?.raycastTarget == true)
            {
                failures.Add("Joystick_Background raycastTarget must be false.");
            }

            // Ensure non-interactive HUD elements don't block touch look
            string[] passiveNames = { "Interaction_Prompt_Panel", "Prompt_Text", "Status_Message_Banner", "Reticle_Dot", "Stamina_Bar_Container", "Fill" };
            foreach (var pName in passiveNames)
            {
                var go = GameObject.Find(pName);
                if (go != null)
                {
                    foreach (var g in go.GetComponentsInChildren<Graphic>(true))
                    {
                        if (g.raycastTarget)
                        {
                            failures.Add($"Passive UI element '{g.gameObject.name}' has raycastTarget=true (blocks TouchLookZone).");
                        }
                    }
                }
            }

            (int w, int h, float density, string label)[] resolutions = {
                (2340, 1080, 2.625f, "Galaxy A56 5G 2340x1080"),
                (2400, 1080, 2.625f, "20:9 FHD+ 2400x1080"),
                (1600, 720, 1.75f, "20:9 HD+ 1600x720")
            };

            foreach (var res in resolutions)
            {
                float scale = (float)res.h / scaler.referenceResolution.y; // MatchWidthOrHeight = 1.0f
                float joyDp = (joyBgRT.sizeDelta.x * scale) / res.density;
                float sprintDp = (sprintRT.sizeDelta.x * scale) / res.density;
                float crouchDp = (crouchRT.sizeDelta.x * scale) / res.density;
                float flashDp = (flashRT.sizeDelta.x * scale) / res.density;
                float actionDp = (actionRT.sizeDelta.x * scale) / res.density;

                sb.AppendLine($"  Layout [{res.label}]: JoyBase={joyDp:F1}dp ({joyBgRT.sizeDelta.x * scale:F0}px), Sprint={sprintDp:F1}dp, Crouch={crouchDp:F1}dp, Flash={flashDp:F1}dp, Action={actionDp:F1}dp");

                if (joyDp < 140f || joyDp > 190f)
                    failures.Add($"[{res.label}] Joystick base size {joyDp:F1}dp outside ~150-180dp target.");
                if (sprintDp < 54f || sprintDp > 76f)
                    failures.Add($"[{res.label}] Sprint button {sprintDp:F1}dp outside 56-72dp target.");
                if (crouchDp < 54f || crouchDp > 76f)
                    failures.Add($"[{res.label}] Crouch button {crouchDp:F1}dp outside 56-72dp target.");
            }
        }

        private static void VerifyLightingAndFlashlightConfig(StringBuilder sb, List<string> failures)
        {
            var flashCtrl = UnityEngine.Object.FindAnyObjectByType<FlashlightController>(FindObjectsInactive.Include);
            var spotGO = GameObject.Find("SpotLight");
            var spot = spotGO != null ? spotGO.GetComponent<Light>() : null;

            if (flashCtrl == null || spot == null)
            {
                failures.Add("FlashlightController or SpotLight missing.");
                return;
            }

            foreach (var direction in new[] { Vector3.forward, Vector3.up, Vector3.down, Vector3.left, Vector3.right })
            {
                Vector3 cameraTarget = direction * 5f;
                Vector3 lens = new Vector3(0.29f, -0.25f, 0.42f);
                Vector3 aim = CharacterProceduralController.ResolveOpticalDirection(lens, cameraTarget, direction);
                if (Vector3.Angle(aim, cameraTarget - lens) > 0.1f)
                    failures.Add($"Flashlight optics lost parallax alignment along {direction}.");
            }
            Vector3 nearAim = CharacterProceduralController.ResolveOpticalDirection(
                new Vector3(0.25f, -0.16f, 0.35f), Vector3.forward * 0.2f, Vector3.forward);
            if (Vector3.Dot(nearAim, Vector3.forward) <= 0f)
                failures.Add("Flashlight tried to fold backward when a wall was closer than the lens.");
            if (spot.type != LightType.Spot) failures.Add($"SpotLight.type={spot.type}, expected Spot.");
            if (spot.renderMode != LightRenderMode.ForcePixel) failures.Add($"SpotLight.renderMode={spot.renderMode}, expected ForcePixel (prevents 4-vertex wall blowout).");
            if (spot.cookie == null) failures.Add("SpotLight.cookie is null.");
            if (spot.shadows == LightShadows.None) failures.Add("SpotLight.shadows is None (expected Soft shadows to stop light passing through solid walls).");
            if (QualitySettings.pixelLightCount < 4) failures.Add($"QualitySettings.pixelLightCount={QualitySettings.pixelLightCount}, expected >= 4.");

            sb.AppendLine($"  Flashlight Config: Type={spot.type}, RenderMode={spot.renderMode}, Angle={spot.spotAngle}, Inner={spot.innerSpotAngle}, Range={spot.range}, Intensity={spot.intensity}, Shadows={spot.shadows}, Cookie={(spot.cookie != null ? spot.cookie.name : "NULL")}, PixelLightCount={QualitySettings.pixelLightCount}");
        }

        private static void VerifyAnimationAndPhysicalFlashlight(StringBuilder sb, List<string> failures)
        {
            var registry = AssetDatabase.LoadAssetAtPath<AnimationLibraryRegistry>(ProtagonistAnimationSetup.REGISTRY_PATH);
            if (registry == null || registry.Entries == null || registry.Entries.Count < ProtagonistAnimationSetup.AllClipSpecs.Length)
            {
                failures.Add($"AnimationLibraryRegistry missing or incomplete ({registry?.Entries?.Count ?? 0}/{ProtagonistAnimationSetup.AllClipSpecs.Length}).");
                return;
            }

            var player = GameObject.Find("Player_Protagonist");
            var anim = player != null ? player.GetComponentInChildren<Animator>(true) : null;
            var animCtrl = player != null ? player.GetComponentInChildren<ProtagonistAnimationController>(true) : null;
            var procCtrl = player != null ? player.GetComponent<CharacterProceduralController>() : null;
            var camMode = player != null ? player.GetComponent<CameraModeController>() : null;
            var fpc = player != null ? player.GetComponent<FirstPersonController>() : null;
            var controller = anim != null ? anim.runtimeAnimatorController as AnimatorController : null;

            if (anim == null || anim.avatar == null || !anim.avatar.isValid || !anim.avatar.isHuman)
            {
                failures.Add("Protagonist Animator or Humanoid Avatar is invalid.");
                return;
            }
            if (anim.applyRootMotion) failures.Add("Protagonist Animator.applyRootMotion must be false.");
            if (animCtrl == null) failures.Add("ProtagonistAnimationController missing on protagonist.");
            if (procCtrl == null) failures.Add("CharacterProceduralController missing on Player_Protagonist.");
            if (camMode == null) failures.Add("CameraModeController missing on Player_Protagonist.");

            animCtrl?.InitializeIfNeeded();
            if (animCtrl != null) VerifyGripMounts(anim, animCtrl, failures);

            // Validate ALL 52 clips (29 V2 + 23 V1) in AnimationLibraryRegistry
            int validClips = 0;
            int v2Count = 0;
            player.transform.position = Vector3.zero;
            player.transform.rotation = Quaternion.identity;
            anim.transform.localPosition = Vector3.zero;
            anim.transform.localRotation = Quaternion.identity;

            foreach (var entry in registry.Entries)
            {
                if (entry == null || entry.clip == null)
                {
                    failures.Add($"Registry entry '{entry?.id}' has null AnimationClip.");
                    continue;
                }
                if (!entry.clip.humanMotion)
                {
                    failures.Add($"Clip '{entry.id}' is not Humanoid retargetable (humanMotion=false).");
                    continue;
                }
                if (entry.clip.length <= 0.1f)
                {
                    failures.Add($"Clip '{entry.id}' has invalid duration {entry.clip.length:F3}s.");
                    continue;
                }

                Vector3 rootBefore = anim.transform.localPosition;
                animCtrl.StartIsolatedPreview(entry.clip, true);
                animCtrl.SetPreviewNormalizedTime(0.35f);
                Transform hips = anim.GetBoneTransform(HumanBodyBones.Hips);
                Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
                Transform lFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform rFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot);

                if (hips == null || head == null || lFoot == null || rFoot == null ||
                    float.IsNaN(hips.position.y) || float.IsNaN(lFoot.position.y) || float.IsNaN(rFoot.position.y))
                {
                    failures.Add($"Clip '{entry.id}' produced invalid/NaN Humanoid bone transforms.");
                    animCtrl.StopIsolatedPreview();
                    continue;
                }
                if ((anim.transform.localPosition - rootBefore).sqrMagnitude > 0.01f)
                {
                    failures.Add($"Clip '{entry.id}' displaced character root by {(anim.transform.localPosition - rootBefore).magnitude:F3}m.");
                    animCtrl.StopIsolatedPreview();
                    continue;
                }

                if (string.Equals(entry.id, "Idle_Natural_V2", StringComparison.OrdinalIgnoreCase))
                {
                    float hipsY = hips.position.y - player.transform.position.y;
                    float headY = head.position.y - player.transform.position.y;
                    float lFootY = lFoot.position.y - player.transform.position.y;
                    float rFootY = rFoot.position.y - player.transform.position.y;

                    if (hipsY < 0.72f || headY < 1.40f || lFootY < -0.04f || lFootY > 0.25f || rFootY < -0.04f || rFootY > 0.25f)
                    {
                        failures.Add($"Idle_Natural_V2 ground alignment FAILED: HipsY={hipsY:F2}m, HeadY={headY:F2}m, LFootY={lFootY:F2}m, RFootY={rFootY:F2}m");
                    }
                    else
                    {
                        sb.AppendLine($"  Idle_Natural_V2 Ground Alignment OK: HipsY={hipsY:F2}m, HeadY={headY:F2}m, LFootY={lFootY:F2}m, RFootY={rFootY:F2}m");
                    }
                }

                if (string.Equals(entry.versionTag, "V2", StringComparison.OrdinalIgnoreCase)) v2Count++;
                animCtrl.StopIsolatedPreview();
                validClips++;
            }
            sb.AppendLine($"  Animation Library Registry: {validClips}/{registry.Entries.Count} Humanoid clips validated ({v2Count} V2 + {validClips - v2Count} V1) OK");

            // Validate 7-layer AnimatorController architecture + Stationary Crouch + Turn-in-Place states
            if (controller == null)
            {
                failures.Add("Protagonist AnimatorController missing.");
            }
            else
            {
                string[] expectedLayers = {
                    ProtagonistAnimationController.LAYER_BASE,
                    ProtagonistAnimationController.LAYER_UPPER_BODY,
                    ProtagonistAnimationController.LAYER_RIGHT_ARM,
                    ProtagonistAnimationController.LAYER_LEFT_ARM,
                    ProtagonistAnimationController.LAYER_HEAD_LOOK,
                    ProtagonistAnimationController.LAYER_ADDITIVE,
                    ProtagonistAnimationController.LAYER_FULL_OVERRIDE
                };
                foreach (var lName in expectedLayers)
                {
                    if (!controller.layers.Any(l => l.name == lName))
                        failures.Add($"AnimatorController missing modular layer '{lName}'.");
                }

                var walkV2 = registry.FindClip("Walk_Grounded_V2");
                var baseSm = controller.layers[0].stateMachine;
                var locoState = baseSm.states.FirstOrDefault(s => s.state.name == "Locomotion").state;
                var crouchIdleState = baseSm.states.FirstOrDefault(s => s.state.name == "Crouch_Idle").state;
                var turnLeftState = baseSm.states.FirstOrDefault(s => s.state.name == "Turn_Left_45").state;
                var turnRightState = baseSm.states.FirstOrDefault(s => s.state.name == "Turn_Right_45").state;

                if (locoState == null || !(locoState.motion is BlendTree bt) || bt.children.Length < 7)
                    failures.Add("Base Layer missing 7-clip Locomotion 2D BlendTree.");
                else if (!bt.children.Any(c => c.motion == walkV2 && Mathf.Abs(c.position.y - 1.0f) < 0.05f))
                    failures.Add("Locomotion BlendTree (0,1) slot does not use Walk_Grounded_V2.");

                if (crouchIdleState == null) failures.Add("Base Layer missing dedicated Crouch_Idle state (stationary crouch).");
                if (turnLeftState == null || turnRightState == null) failures.Add("Base Layer missing Turn_Left_45 / Turn_Right_45 states.");

                sb.AppendLine($"  Animator Architecture: Layers={controller.layers.Length}/7, StationaryCrouch=True, TurnInPlace=True, RootMotion={anim.applyRootMotion} OK");
            }

            // Test A & B: Stationary Look (feet planted) + Large Turn-in-Place (90 deg)
            if (fpc != null && procCtrl != null)
            {
                InvokePrivate(fpc, "Awake");
                procCtrl.InitializeIfNeeded();
                player.transform.rotation = Quaternion.identity;
                fpc.MobileMoveInput = Vector2.zero;
                fpc.StepController(0.02f);

                // Small look (+25 deg): body stays planted, RelativeLookYaw updates
                fpc.MobileLookInput = new Vector2(20f / 1.4f, 0f);
                fpc.StepController(0.02f);
                procCtrl.StepProcedural(0.02f);
                float smallBodyYaw = Mathf.Abs(Mathf.DeltaAngle(0f, player.transform.eulerAngles.y));
                if (smallBodyYaw > 2.0f || Mathf.Abs(fpc.RelativeLookYaw) < 15f)
                {
                    failures.Add($"Test A (Stationary Small Look) failed: bodyYaw={smallBodyYaw:F1}deg, relYaw={fpc.RelativeLookYaw:F1}deg.");
                }
                else
                {
                    sb.AppendLine($"  Test A (Stationary Look): BodyPlanted={smallBodyYaw:F2}deg, RelLookYaw={fpc.RelativeLookYaw:F1}deg OK");
                }

                // Large turn (+85 deg): triggers Turn-in-Place and smoothly rotates body
                fpc.MobileLookInput = new Vector2(75f / 1.4f, 0f);
                fpc.StepController(0.02f);
                bool triggeredTurn = fpc.IsTurningInPlace;
                for (int i = 0; i < 45; i++) fpc.StepController(0.02f);
                float alignedDelta = Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y, fpc.DesiredLookYaw));
                if (!triggeredTurn || alignedDelta > 10f)
                {
                    failures.Add($"Test B (Large Turn-in-Place) failed: triggered={triggeredTurn}, residualDelta={alignedDelta:F1}deg.");
                }
                else
                {
                    sb.AppendLine($"  Test B (Large Turn-in-Place): Triggered={triggeredTurn}, BodyAlignedDelta={alignedDelta:F1}deg OK");
                }
                player.transform.rotation = Quaternion.identity;
            }

            // Test C: True First-Person selective visibility + 3P + FreeInspectionOrbit + Neutral Light
            if (camMode != null)
            {
                InvokePrivate(camMode, "Awake");
                Vector3 posBefore = player.transform.position;

                camMode.SetCameraMode(CameraViewMode.FirstPerson);
                var renderers = player.transform.Find("Character_Model")?.GetComponentsInChildren<Renderer>(true);
                if (renderers != null)
                {
                    bool bodyVisible = renderers.Any(r => r.gameObject.name.Contains("outfit_bottom") && r.shadowCastingMode == ShadowCastingMode.On);
                    bool headHidden = renderers.Where(r => r.gameObject.name.Contains("AvatarHead")).All(r => r.shadowCastingMode == ShadowCastingMode.ShadowsOnly);
                    if (!bodyVisible || !headHidden)
                    {
                        failures.Add($"Test C (True FPS Selective Visibility) failed: bodyVisible={bodyVisible}, headHidden={headHidden}.");
                    }
                }

                camMode.SetCameraMode(CameraViewMode.FreeInspectionOrbit);
                if (fpc != null && !fpc.FreezeGazeForInspection)
                    failures.Add("FreeInspectionOrbit did not freeze character gaze.");

                camMode.SetCameraMode(CameraViewMode.ThirdPerson);
                if (renderers != null && renderers.Any(r => r.shadowCastingMode != ShadowCastingMode.On))
                    failures.Add("ThirdPerson mode did not restore all Character_Model renderers to ShadowCastingMode.On.");

                if ((player.transform.position - posBefore).sqrMagnitude > 0.001f)
                    failures.Add("Camera mode switch perturbed player world position.");

                camMode.SetNeutralInspectionLight(true);
                camMode.SetNeutralInspectionLight(false);
                camMode.SetCameraMode(CameraViewMode.FirstPerson);
                sb.AppendLine("  Test C (True FPS Selective Culling & Orbit): 1P(Body=ON,Head=ShadowsOnly) <-> 3P <-> FreeOrbit OK");
            }

            // Test F: Door Environmental InteractionTarget check
            var door = UnityEngine.Object.FindAnyObjectByType<DoorInteractable>(FindObjectsInactive.Include);
            if (door != null && procCtrl != null)
            {
                InvokePrivate(door, "Awake");
                if (door.DoorInteractionTarget == null || door.DoorInteractionTarget.HandTarget == null)
                {
                    failures.Add("Test F (Door InteractionTarget) failed: Door_Handle_Target not initialized.");
                }
                else
                {
                    procCtrl.BeginEnvironmentalInteraction(door.DoorInteractionTarget);
                    procCtrl.StepProcedural(0.5f);
                    if (!procCtrl.IsEnvironmentalInteractionActive)
                        failures.Add("Test F failed: CharacterProceduralController did not activate environmental interaction.");
                    procCtrl.CancelEnvironmentalInteraction();
                    sb.AppendLine($"  Test F (Door Handle IK): Target={door.DoorInteractionTarget.HandTarget.name}, LeftHandIK=Active OK");
                }
            }

            // Validate AnimationDebugPanel build, isolated preview enter/exit, and gameplay restoration
            var debugPanel = UnityEngine.Object.FindAnyObjectByType<AnimationDebugPanel>(FindObjectsInactive.Include);
            if (debugPanel == null)
            {
                failures.Add("AnimationDebugPanel missing on Gameplay_HUD_Canvas.");
            }
            else
            {
                debugPanel.EnsureBuilt();
                debugPanel.SetPanelOpen(true);
                debugPanel.EnterIsolatedPreview();
                if (!debugPanel.IsIsolatedMode || !animCtrl.IsIsolatedPreviewActive || (fpc != null && fpc.AllowMovement))
                {
                    failures.Add("AnimationDebugPanel.EnterIsolatedPreview failed to pause movement or activate PlayableGraph preview.");
                }
                debugPanel.SelectClipByIndex(2);
                debugPanel.ExitIsolatedPreview();
                debugPanel.SetPanelOpen(false);
                if (debugPanel.IsIsolatedMode || animCtrl.IsIsolatedPreviewActive || (fpc != null && !fpc.AllowMovement))
                {
                    failures.Add("AnimationDebugPanel.ExitIsolatedPreview failed to cleanly restore gameplay movement/Animator.");
                }
                if (camMode != null) camMode.SetCameraMode(CameraViewMode.FirstPerson);
                sb.AppendLine("  AnimationDebugPanel: 52-Clip Build -> Open -> IsolatedPreview -> Clean Gameplay Restore OK");
            }

            // Test D: Verify FlashlightPhysicalItem hand socket -> drop -> lit -> pickup -> hand socket
            var physItem = UnityEngine.Object.FindAnyObjectByType<FlashlightPhysicalItem>(FindObjectsInactive.Include);
            var spot = GameObject.Find("SpotLight")?.GetComponent<Light>();
            if (physItem == null)
            {
                failures.Add("FlashlightPhysicalItem missing on Flashlight_Rig.");
            }
            else
            {
                InvokePrivate(physItem, "Awake");
                physItem.AttachToHand();
                if (physItem.CurrentState != FlashlightPhysicalState.HeldInHandBone)
                    failures.Add("Test D failed: Flashlight did not attach to RightHandSocket.");

                physItem.DropWithPhysics(new Vector3(0.5f, 0.2f, 1.0f));
                if (physItem.CurrentState != FlashlightPhysicalState.DroppedPhysics || (spot != null && !spot.enabled))
                    failures.Add("Test D failed: DropWithPhysics failed or turned off light.");

                var pickupPose = UnityEngine.Object.FindAnyObjectByType<ProtagonistAnimationController>(FindObjectsInactive.Include);
                bool wasFullBody = pickupPose != null && pickupPose.IsFullBodyOverrideActive;
                physItem.PickupAndReattach(true);
                if (!wasFullBody && pickupPose != null && pickupPose.IsFullBodyOverrideActive)
                    failures.Add("A flashlight attachment restarted the floor pickup animation.");
                if (physItem.CurrentState != FlashlightPhysicalState.HeldInHandBone)
                    failures.Add("Test D failed: PickupAndReattach did not return to HeldInHandBone.");

                sb.AppendLine("  Test D (Physical Flashlight): HandSocket -> DroppedPhysics (Light ON) -> PickupAndReattach(HandSocket) OK");
            }
        }

        private static void RunFunctionalMovementAndJoystickTests(StringBuilder sb, List<string> failures)
        {
            var canvas = FindGameplayHudCanvas();
            var cam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
            var player = GameObject.Find("Player_Protagonist");
            var fpc = player != null ? player.GetComponent<FirstPersonController>() : null;
            var cc = player != null ? player.GetComponent<CharacterController>() : null;
            var mcUI = UnityEngine.Object.FindAnyObjectByType<MobileControlsUI>(FindObjectsInactive.Include);
            var tlz = UnityEngine.Object.FindAnyObjectByType<TouchLookZone>(FindObjectsInactive.Include);
            var joyArea = mcUI != null ? mcUI.GetComponent<RectTransform>() : null;
            var joyBgRT = GameObject.Find("Joystick_Background")?.GetComponent<RectTransform>();

            if (canvas == null || cam == null || fpc == null || cc == null || mcUI == null || tlz == null || joyBgRT == null)
            {
                failures.Add("Missing core components for functional movement test.");
                return;
            }

            // Temporarily use ScreenSpaceCamera for deterministic RectTransformUtility screen coords
            var prevRenderMode = canvas.renderMode;
            var prevWorldCam = canvas.worldCamera;
            var prevPlaneDist = canvas.planeDistance;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 0.5f;
            var rtTmp = new RenderTexture(2340, 1080, 16, RenderTextureFormat.ARGB32);
            cam.targetTexture = rtTmp;
            cam.aspect = 2340f / 1080f;
            Canvas.ForceUpdateCanvases();

            try
            {
                // Initialize components cleanly and refresh canvas layout before reading screen pos
                InvokePrivate(fpc, "Awake");
                InvokePrivate(mcUI, "Awake");
                InvokePrivate(mcUI, "Start");
                InvokePrivate(tlz, "Awake");
                Canvas.ForceUpdateCanvases();

                fpc.enabled = true;
                cc.enabled = true;

                Vector2 joyCenterScreen = RectTransformUtility.WorldToScreenPoint(cam, joyBgRT.position);
                var eventSys = UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
                var raycaster = canvas.GetComponent<GraphicRaycaster>();
                PointerEventData MakePointer(int pid, Vector2 pos, GameObject hitGo)
                {
                    var rr = new RaycastResult { gameObject = hitGo, module = raycaster };
                    return new PointerEventData(eventSys)
                    {
                        pointerId = pid,
                        position = pos,
                        pointerPressRaycast = rr,
                        pointerCurrentRaycast = rr
                    };
                }

                // --- Test 1: 8-Direction Analog Joystick Vectors ---
                (string name, Vector2 dir)[] dirs8 = {
                    ("Forward (N)",     new Vector2( 0f,  1f)),
                    ("ForwardRight(NE)",new Vector2( 1f,  1f).normalized),
                    ("Right (E)",       new Vector2( 1f,  0f)),
                    ("BackRight (SE)",  new Vector2( 1f, -1f).normalized),
                    ("Back (S)",        new Vector2( 0f, -1f)),
                    ("BackLeft (SW)",   new Vector2(-1f, -1f).normalized),
                    ("Left (W)",        new Vector2(-1f,  0f)),
                    ("ForwardLeft(NW)", new Vector2(-1f,  1f).normalized)
                };

                float dragDist = 115f;
                foreach (var d in dirs8)
                {
                    mcUI.OnPointerDown(MakePointer(-1, joyCenterScreen, mcUI.gameObject));
                    mcUI.OnDrag(MakePointer(-1, joyCenterScreen + d.dir * dragDist, mcUI.gameObject));

                    for (int s = 0; s < 15; s++) mcUI.StepMovement(0.02f);

                    Vector2 got = mcUI.MovementInput;
                    float mag = got.magnitude;
                    float dot = mag > 0.01f ? Vector2.Dot(got.normalized, d.dir) : 0f;

                    if (dot < 0.96f || mag < 0.6f || mag > 1.005f)
                    {
                        failures.Add($"8-Dir Joystick '{d.name}' failed: expected dir={d.dir}, got={got} (mag={mag:F3}, dot={dot:F3}).");
                    }
                    else
                    {
                        sb.AppendLine($"  Joystick 8-Dir [{d.name}]: input=({got.x:F2}, {got.y:F2}), mag={mag:F2}, dot={dot:F3} OK");
                    }

                    mcUI.OnPointerUp(MakePointer(-1, joyCenterScreen, mcUI.gameObject));
                    if (mcUI.MovementInput != Vector2.zero || fpc.MobileMoveInput != Vector2.zero)
                    {
                        failures.Add($"Joystick release did not immediately zero input after '{d.name}'.");
                    }
                }

                // --- Test 2: Deadzone Check ---
                mcUI.OnPointerDown(MakePointer(-1, joyCenterScreen, mcUI.gameObject));
                mcUI.OnDrag(MakePointer(-1, joyCenterScreen + new Vector2(4f, 4f), mcUI.gameObject));
                for (int s = 0; s < 10; s++) mcUI.StepMovement(0.02f);
                if (mcUI.MovementInput != Vector2.zero)
                {
                    failures.Add($"Deadzone check failed: expected (0,0), got {mcUI.MovementInput}");
                }
                mcUI.OnPointerUp(MakePointer(-1, joyCenterScreen, mcUI.gameObject));

                // --- Test 3: Camera-Relative Movement at 0, 90, 180 deg Yaw ---
                player.transform.position = new Vector3(0f, 0.05f, -15.5f);
                Physics.SyncTransforms();

                void TestMoveForYaw(float yawDeg, Vector2 stickInput, Vector3 expectedWorldDir, string label)
                {
                    player.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
                    player.transform.position = new Vector3(0f, 0.05f, -15.5f);
                    Physics.SyncTransforms();

                    fpc.MobileMoveInput = stickInput;
                    Vector3 startPos = player.transform.position;
                    for (int i = 0; i < 12; i++) fpc.StepController(0.02f);
                    Vector3 delta = player.transform.position - startPos;
                    Vector3 horizDelta = new Vector3(delta.x, 0f, delta.z);
                    float dist = horizDelta.magnitude;
                    float align = dist > 0.001f ? Vector3.Dot(horizDelta.normalized, expectedWorldDir.normalized) : 0f;

                    if (dist < 0.05f || align < 0.96f)
                    {
                        failures.Add($"Camera-relative move '{label}' (yaw={yawDeg}, stick={stickInput}) failed: delta={horizDelta}, expectedDir={expectedWorldDir}, align={align:F3}");
                    }
                    else
                    {
                        sb.AppendLine($"  Camera-Relative [{label}]: yaw={yawDeg} deg, stick={stickInput} -> delta=({horizDelta.x:F3}, {horizDelta.z:F3}), align={align:F3} OK");
                    }

                    // Test immediate stop on release
                    fpc.MobileMoveInput = Vector2.zero;
                    for (int i = 0; i < 10; i++) fpc.StepController(0.02f);
                    Vector3 pBefore = player.transform.position;
                    fpc.StepController(0.02f);
                    float residualDist = (player.transform.position - pBefore).magnitude;
                    if (residualDist > 0.002f)
                    {
                        failures.Add($"Player continued sliding after release on '{label}': residual={residualDist:F4}");
                    }
                }

                TestMoveForYaw(0f,   new Vector2( 0f, 1f), Vector3.forward, "Yaw 0 Forward");
                TestMoveForYaw(0f,   new Vector2( 1f, 0f), Vector3.right,   "Yaw 0 Right");
                TestMoveForYaw(0f,   new Vector2(-1f, 0f), Vector3.left,    "Yaw 0 Left");
                TestMoveForYaw(90f,  new Vector2( 0f, 1f), Vector3.right,   "Yaw 90 Forward");
                TestMoveForYaw(90f,  new Vector2(-1f, 0f), Vector3.forward, "Yaw 90 Left");
                TestMoveForYaw(180f, new Vector2( 0f, 1f), Vector3.back,    "Yaw 180 Forward");
                TestMoveForYaw(180f, new Vector2( 1f, 0f), Vector3.left,    "Yaw 180 Right");

                // --- Test 4: Simultaneous Joystick Movement + TouchLookZone Multi-Touch ---
                player.transform.rotation = Quaternion.identity;
                player.transform.position = new Vector3(0f, 0.05f, -15.5f);
                Physics.SyncTransforms();
                float startYaw = player.transform.eulerAngles.y;

                Vector2 lookStart = new Vector2(1600f, 540f);
                mcUI.OnPointerDown(MakePointer(-1, joyCenterScreen, mcUI.gameObject));
                mcUI.OnDrag(MakePointer(-1, joyCenterScreen + new Vector2(85f, 85f), mcUI.gameObject));
                tlz.OnPointerDown(MakePointer(-2, lookStart, tlz.gameObject));
                tlz.OnDrag(MakePointer(-2, lookStart + new Vector2(110f, 0f), tlz.gameObject));

                Vector3 simPosStart = player.transform.position;
                for (int i = 0; i < 8; i++)
                {
                    mcUI.StepMovement(0.02f);
                    tlz.StepLook(0.02f);
                    fpc.StepController(0.02f);
                }
                float simMoved = (player.transform.position - simPosStart).magnitude;
                float simYawDelta = Mathf.Abs(Mathf.DeltaAngle(startYaw, player.transform.eulerAngles.y));

                mcUI.OnPointerUp(new PointerEventData(eventSys) { pointerId = -1 });
                tlz.OnPointerUp(new PointerEventData(eventSys) { pointerId = -2 });

                if (simMoved < 0.05f || simYawDelta < 1.0f)
                {
                    failures.Add($"Simultaneous move+look multi-touch failed: moved={simMoved:F3}m, yawDelta={simYawDelta:F2}deg.");
                }
                else
                {
                    sb.AppendLine($"  Simultaneous Multi-Touch Move+Look: moved={simMoved:F3}m, yawDelta={simYawDelta:F2}deg OK");
                }

                // --- Test 5: Walk vs Sprint vs Crouch ---
                float MeasureSpeed(bool sprint, bool crouch)
                {
                    fpc.MobileMoveInput = Vector2.zero;
                    fpc.MobileSprintInput = false;
                    fpc.SetCrouch(crouch);
                    for (int i = 0; i < 20; i++) fpc.StepController(0.02f);

                    player.transform.position = new Vector3(0f, 0.05f, -15.5f);
                    player.transform.rotation = Quaternion.identity;
                    Physics.SyncTransforms();

                    fpc.MobileMoveInput = Vector2.up;
                    fpc.MobileSprintInput = sprint;
                    Vector3 p0 = player.transform.position;
                    for (int i = 0; i < 15; i++) fpc.StepController(0.02f);
                    return (player.transform.position - p0).magnitude;
                }

                float walkDist = MeasureSpeed(false, false);
                float sprintDist = MeasureSpeed(true, false);
                float crouchDist = MeasureSpeed(false, true);
                float crouchHeight = cc.height;

                if (!(sprintDist > walkDist && walkDist > crouchDist) || crouchHeight > 1.3f)
                {
                    failures.Add($"Walk/Sprint/Crouch mismatch: sprint={sprintDist:F3}, walk={walkDist:F3}, crouch={crouchDist:F3}, crouchHeight={crouchHeight:F2}");
                }
                else
                {
                    sb.AppendLine($"  Stance Speeds (0.3s): Sprint={sprintDist:F3}m > Walk={walkDist:F3}m > Crouch={crouchDist:F3}m (cc.height={crouchHeight:F2}m) OK");
                }
            }
            finally
            {
                cam.targetTexture = null;
                cam.ResetAspect();
                canvas.renderMode = prevRenderMode;
                canvas.worldCamera = prevWorldCam;
                canvas.planeDistance = prevPlaneDist;
                UnityEngine.Object.DestroyImmediate(rtTmp);
            }
        }

        private static void CaptureVisualScreenshots(StringBuilder sb)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                sb.AppendLine("  Screenshots: skipped (GraphicsDeviceType.Null)");
                return;
            }

            var canvas = FindGameplayHudCanvas();
            var cam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
            var player = GameObject.Find("Player_Protagonist");
            var camMode = player != null ? player.GetComponent<CameraModeController>() : null;
            var debugPanel = UnityEngine.Object.FindAnyObjectByType<AnimationDebugPanel>(FindObjectsInactive.Include);
            var flashRig = GameObject.Find("Flashlight_Rig")?.transform;
            var flashCtrl = flashRig != null ? flashRig.GetComponent<FlashlightController>() : null;
            var spot = GameObject.Find("SpotLight")?.GetComponent<Light>();
            if (cam == null || player == null || spot == null) return;

            if (flashCtrl != null) flashCtrl.ApplyRealisticLightSettings();
            spot.enabled = true;

            // 1P modunda gövde mesh'ini gizle (yaka/ceket kamera tıkanmasını önle)
            if (camMode != null) camMode.SetCameraMode(CameraViewMode.FirstPerson);
            if (debugPanel != null)
            {
                debugPanel.EnsureBuilt();
                debugPanel.SetPanelOpen(false);
            }

            // 1. Gameplay HUD Screenshot at 2340x1080 (Clean 1P + Mobile Controls + ANIM & CAM buttons)
            if (canvas != null)
            {
                var prevMode = canvas.renderMode;
                var prevCam = canvas.worldCamera;
                var prevPlane = canvas.planeDistance;
                var actionBtn = GameObject.Find("Mobile_ActionButton");
                var actionCg = actionBtn != null ? actionBtn.GetComponent<CanvasGroup>() : null;
                float prevActionAlpha = actionCg != null ? actionCg.alpha : 0f;
                var joyCg = GameObject.Find("Joystick_Background")?.GetComponent<CanvasGroup>();
                float prevJoyAlpha = joyCg != null ? joyCg.alpha : 0.65f;

                if (actionCg != null) actionCg.alpha = 0.92f;
                if (joyCg != null) joyCg.alpha = 0.80f;

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 0.35f;

                player.transform.position = new Vector3(0f, 0.02f, -15.5f);
                player.transform.rotation = Quaternion.identity;
                if (flashCtrl != null)
                {
                    flashRig.localPosition = new Vector3(0.18f, -0.16f, 0.16f);
                    flashRig.LookAt(cam.transform.position + cam.transform.forward * 8f);
                }

                Canvas.ForceUpdateCanvases();
                RenderAndSave(cam, 2340, 1080, "Logs/Screenshots/Gameplay_HUD_2340x1080.png", sb);

                if (actionCg != null) actionCg.alpha = prevActionAlpha;
                if (joyCg != null) joyCg.alpha = prevJoyAlpha;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlane;
                canvas.gameObject.SetActive(false);
            }

            // 2. Flashlight Close Wall (2.2m perpendicular to School_FrontFacade_L)
            player.transform.position = new Vector3(-6.0f, 0.02f, -2.5f);
            player.transform.rotation = Quaternion.identity;
            if (flashRig != null)
            {
                flashRig.localPosition = new Vector3(0.18f, -0.16f, 0.16f);
                flashRig.LookAt(cam.transform.position + cam.transform.forward * 8f);
            }
            RenderAndSave(cam, 1280, 720, "Logs/Screenshots/Flashlight_Wall_Close_2m.png", sb);

            // 3. Flashlight Oblique Wall & Doorway (5m at ~35 deg angle)
            player.transform.position = new Vector3(-3.5f, 0.02f, -5.2f);
            player.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
            if (flashRig != null)
            {
                flashRig.localPosition = new Vector3(0.18f, -0.16f, 0.16f);
                flashRig.LookAt(cam.transform.position + cam.transform.forward * 8f);
            }
            RenderAndSave(cam, 1280, 720, "Logs/Screenshots/Flashlight_Wall_Oblique_5m.png", sb);

            // 4. Dark Interior Corridor Beam Shot
            player.transform.position = new Vector3(0f, 0.02f, 2.2f);
            player.transform.rotation = Quaternion.identity;
            if (flashRig != null)
            {
                flashRig.localPosition = new Vector3(0.18f, -0.16f, 0.16f);
                flashRig.LookAt(cam.transform.position + cam.transform.forward * 8f);
            }
            RenderAndSave(cam, 1280, 720, "Logs/Screenshots/Flashlight_Hallway_Dark.png", sb);

            // 5. Third-Person Character Ground Alignment & Animation Visual Verification Shots
            var anim = player.GetComponentInChildren<Animator>(true);
            var animCtrl = player.GetComponentInChildren<ProtagonistAnimationController>(true);
            var registry = AssetDatabase.LoadAssetAtPath<AnimationLibraryRegistry>(ProtagonistAnimationSetup.REGISTRY_PATH);
            if (anim != null && animCtrl != null && registry != null)
            {
                if (camMode != null) camMode.SetCameraMode(CameraViewMode.ThirdPerson);
                player.transform.position = new Vector3(0f, 0.0f, -4.0f);
                player.transform.rotation = Quaternion.identity;
                anim.transform.localPosition = Vector3.zero;
                anim.transform.localRotation = Quaternion.identity;

                // Sahne karanlık olduğu için karakteri net görebilmek adına geçici stüdyo dolgu ışığı ekle
                var fillLightGo = new GameObject("_Temp_VerifyFillLight");
                var fillLight = fillLightGo.AddComponent<Light>();
                fillLight.type = LightType.Directional;
                fillLight.intensity = 0.85f;
                fillLight.color = new Color(0.92f, 0.95f, 1.0f);
                fillLightGo.transform.rotation = Quaternion.Euler(32f, -145f, 0f);

                var camParent = cam.transform.parent;
                var camLocalPos = cam.transform.localPosition;
                var camLocalRot = cam.transform.localRotation;

                cam.transform.SetParent(null, true);
                cam.transform.position = player.transform.position + new Vector3(1.65f, 1.25f, 2.35f);
                cam.transform.LookAt(player.transform.position + Vector3.up * 0.92f);

                // 5a. True First-Person Look-Down Body Check (Test C: torso, legs, shoes visible!)
                var idleClip = registry.FindClip("Idle_Natural_V2") ?? registry.FindClip("Idle_Breathing");
                if (idleClip != null)
                {
                    if (camMode != null) camMode.SetCameraMode(CameraViewMode.FirstPerson);
                    SampleCharacterForScreenshot(animCtrl, player.GetComponent<CharacterProceduralController>(), idleClip, 0.25f);
                    cam.transform.position = player.transform.position + new Vector3(0f, 1.62f, 0.14f);
                    cam.transform.rotation = Quaternion.Euler(65f, 0f, 0f);
                    RenderAndSave(cam, 1280, 720, "Logs/Screenshots/TrueFPS_LookDown_Body.png", sb);
                }

                // 5b. 3P Idle_Natural_V2 Ground Check
                if (camMode != null) camMode.SetCameraMode(CameraViewMode.ThirdPerson);
                cam.transform.position = player.transform.position + new Vector3(1.65f, 1.25f, 2.35f);
                cam.transform.LookAt(player.transform.position + Vector3.up * 0.92f);

                if (idleClip != null)
                {
                    SampleCharacterForScreenshot(animCtrl, player.GetComponent<CharacterProceduralController>(), idleClip, 0.25f);
                    RenderAndSave(cam, 1280, 720, "Logs/Screenshots/ThirdPerson_Idle_GroundCheck.png", sb);
                }

                // 5c. 3P Crouch_Idle_V2
                var crouchIdleClip = registry.FindClip("Crouch_Idle_V2");
                if (crouchIdleClip != null)
                {
                    SampleCharacterForScreenshot(animCtrl, player.GetComponent<CharacterProceduralController>(), crouchIdleClip, 0.25f);
                    RenderAndSave(cam, 1280, 720, "Logs/Screenshots/ThirdPerson_Crouch_Idle.png", sb);
                }

                // 5d. 3P Walk_Grounded_V2 Mid-Stride
                var walkClip = registry.FindClip("Walk_Grounded_V2") ?? registry.FindClip("Walk_Forward_unity");
                if (walkClip != null)
                {
                    SampleCharacterForScreenshot(animCtrl, player.GetComponent<CharacterProceduralController>(), walkClip, 0.30f);
                    RenderAndSave(cam, 1280, 720, "Logs/Screenshots/ThirdPerson_Walk_Forward.png", sb);
                }

                // 5e. 3P Flashlight_Hold_V2
                var flashHoldClip = registry.FindClip("Flashlight_Hold_V2") ?? registry.FindClip("Flashlight_Hold");
                if (flashHoldClip != null)
                {
                    SampleCharacterForScreenshot(animCtrl, player.GetComponent<CharacterProceduralController>(), flashHoldClip, 0.25f);
                    RenderAndSave(cam, 1280, 720, "Logs/Screenshots/ThirdPerson_Flashlight_Hold.png", sb);
                }

                // 5d. DebugPanel Open at 2340x1080 (Panel left, full protagonist visible on right)
                if (canvas != null && debugPanel != null)
                {
                    if (idleClip != null)
                    {
                        SampleCharacterForScreenshot(animCtrl, player.GetComponent<CharacterProceduralController>(), idleClip, 0.25f);
                    }
                    cam.transform.position = player.transform.position + new Vector3(0.65f, 1.32f, 2.55f);
                    cam.transform.LookAt(player.transform.position + new Vector3(-0.45f, 0.95f, 0f));

                    canvas.gameObject.SetActive(true);
                    var prevMode = canvas.renderMode;
                    var prevCam = canvas.worldCamera;
                    var prevPlane = canvas.planeDistance;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = cam;
                    canvas.planeDistance = 0.35f;

                    debugPanel.SetPanelOpen(true);
                    Canvas.ForceUpdateCanvases();
                    RenderAndSave(cam, 2340, 1080, "Logs/Screenshots/DebugPanel_Open_2340x1080.png", sb);

                    debugPanel.SetPanelOpen(false);
                    canvas.renderMode = prevMode;
                    canvas.worldCamera = prevCam;
                    canvas.planeDistance = prevPlane;
                }

                animCtrl.StopIsolatedPreview();
                cam.transform.SetParent(camParent, false);
                cam.transform.localPosition = camLocalPos;
                cam.transform.localRotation = camLocalRot;
                UnityEngine.Object.DestroyImmediate(fillLightGo);
            }

            if (canvas != null) canvas.gameObject.SetActive(true);
        }

        private static void SampleCharacterForScreenshot(ProtagonistAnimationController animation,
            CharacterProceduralController procedural, AnimationClip clip, float phase)
        {
            animation.ResetAnimationState();
            animation.StartIsolatedPreview(clip, true);
            animation.SetPreviewNormalizedTime(phase);
            procedural?.InitializeIfNeeded();
            procedural?.StepProcedural(0.02f);
        }

        private static void VerifyChapter1ProductionAndPuzzleArc(StringBuilder sb, List<string> failures)
        {
            sb.AppendLine("=== Chapter I: The Arrival — Environment, Toe Alignment & Puzzle Verification ===");

            // 1. Provenance & Skybox & Zero Pink/Error Materials Check
            if (!File.Exists("Assets/Environment/ASSET_PROVENANCE.md"))
                failures.Add("ASSET_PROVENANCE.md missing in Assets/Environment/.");

            if (RenderSettings.skybox == null)
                failures.Add("The opening night sky material is missing.");

            var allRenderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
            int errorMatCount = 0;
            foreach (var r in allRenderers)
            {
                if (r == null || !r.enabled) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].shader == null || mats[i].shader.name.Contains("InternalErrorShader"))
                    {
                        errorMatCount++;
                        failures.Add($"Missing or pink error material on '{r.gameObject.name}' (slot {i}).");
                    }
                }
            }
            sb.AppendLine($"  Material Integrity: {allRenderers.Length} scene renderers checked, {errorMatCount} missing/error materials OK");

            // 2. Hero Environment Objects Check (Sedan, 3D HARPUT Sign, Detailed Door, Panel, Feştek, Socket, CRT TV)
            var sedan = GameObject.Find("Protagonist_ArrivedSedan");
            var sign = GameObject.Find("HarputEducationFacility_Sign");
            var lettering = GameObject.Find("Harput_Plaque_Lettering")?.GetComponent<MeshFilter>();
            var detailedDoor = GameObject.Find("Detailed_Entrance_DoorSet");
            var objMgr = UnityEngine.Object.FindAnyObjectByType<ChapterObjectiveManager>(FindObjectsInactive.Include);
            var panel = UnityEngine.Object.FindAnyObjectByType<ElectricalPanelInteractable>(FindObjectsInactive.Include);
            var festek = UnityEngine.Object.FindAnyObjectByType<FestekItem>(FindObjectsInactive.Include);
            // The facility panel and elevator use the same component, but only the facility socket restores power.
            var facilitySockets = UnityEngine.Object.FindObjectsByType<FestekSocketInteractable>(FindObjectsInactive.Include)
                .Where(candidate => candidate.IsFacilitySocket).ToArray();
            if (facilitySockets.Length != 1)
            {
                failures.Add($"Expected exactly one facility Feştek socket, found {facilitySockets.Length}.");
                return;
            }
            var socket = facilitySockets[0];
            sb.AppendLine($"  Facility puzzle uses {socket.name}. The elevator is verified separately.");
            var powerMgr = UnityEngine.Object.FindAnyObjectByType<FacilityPowerManager>(FindObjectsInactive.Include);
            var tvCtrl = UnityEngine.Object.FindAnyObjectByType<AbandonedTelevisionController>(FindObjectsInactive.Include);

            if (sedan == null || sedan.GetComponent<Collider>() == null)
                failures.Add("Protagonist_ArrivedSedan or its collider is missing.");
            if (sign == null || sign.GetComponentInChildren<MeshFilter>() == null ||
                lettering == null || lettering.sharedMesh == null || lettering.sharedMesh.vertexCount < 100 ||
                lettering.sharedMesh.bounds.size.z < .005f || lettering.GetComponent<MeshRenderer>().sharedMaterial.shader.name != "Standard")
                failures.Add("The modeled plaque or exact Turkish lettering is missing.");
            if (detailedDoor == null)
                failures.Add("Detailed_Entrance_DoorSet missing on SchoolEntrance_Doorway.");
            if (objMgr == null || panel == null || festek == null || powerMgr == null || tvCtrl == null)
            {
                failures.Add("One or more Chapter I gameplay/puzzle components missing in AbandonedSchool.unity.");
                return;
            }

            VerifyHeroGeometry(sedan, tvCtrl, sb, failures);

            // 3. Protagonist Toe & Sole Flat Ground Alignment Check (Sec 20)
            var player = GameObject.Find("Player_Protagonist");
            VerifyRainyOpening(player, sb, failures);
            var anim = player != null ? player.GetComponentInChildren<Animator>(true) : null;
            var animCtrl = player != null ? player.GetComponentInChildren<ProtagonistAnimationController>(true) : null;
            var procCtrl = player != null ? player.GetComponent<CharacterProceduralController>() : null;
            var fpc = player != null ? player.GetComponent<FirstPersonController>() : null;
            var flashPhys = player != null ? player.GetComponentInChildren<FlashlightPhysicalItem>(true) : null;
            var camMode = player != null ? player.GetComponent<CameraModeController>() : null;
            var registry = AssetDatabase.LoadAssetAtPath<AnimationLibraryRegistry>(ProtagonistAnimationSetup.REGISTRY_PATH);

            Vector3 initialSpawn = player != null ? player.transform.position : Vector3.zero;
            // The chapter test reopens the scene. Editor-mode stepping still needs the player's normal initialization.
            InvokePrivate(fpc, "Awake");
            camMode?.ApplyMeshVisibility(true);
            if (anim != null && animCtrl != null && procCtrl != null && registry != null)
            {
                player.transform.position = Vector3.zero;
                player.transform.rotation = Quaternion.identity;
                anim.transform.localPosition = Vector3.zero;
                anim.transform.localRotation = Quaternion.identity;
                procCtrl.InitializeIfNeeded();

                var idleV2 = registry.FindClip("Idle_Natural_V2");
                if (idleV2 != null)
                {
                    // Earlier checks can leave a full-body action active. Test the idle pose in a clean state.
                    animCtrl.ResetAnimationState();
                    procCtrl.InitializeIfNeeded();
                    animCtrl.StartIsolatedPreview(idleV2, true);
                    try
                    {
                        animCtrl.SetPreviewNormalizedTime(0.25f);
                        procCtrl.StepProcedural(0.02f);

                        Transform lToeBase = anim.GetBoneTransform(HumanBodyBones.LeftToes);
                        Transform rToeBase = anim.GetBoneTransform(HumanBodyBones.RightToes);
                        Transform lToeEnd = lToeBase != null && lToeBase.childCount > 0 ? (lToeBase.Find("LeftToe_End") ?? lToeBase.GetChild(0)) : null;
                        Transform rToeEnd = rToeBase != null && rToeBase.childCount > 0 ? (rToeBase.Find("RightToe_End") ?? rToeBase.GetChild(0)) : null;

                        if (lToeBase != null && lToeEnd != null && rToeBase != null && rToeEnd != null)
                        {
                            float lLift = lToeEnd.position.y - lToeBase.position.y;
                            float rLift = rToeEnd.position.y - rToeBase.position.y;
                            if (lLift > 0.004f || rLift > 0.004f || lToeEnd.position.y < 0.012f)
                            {
                                var leftAnkle = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                                failures.Add($"Toe alignment check failed: LeftToeLift={lLift:F4}m, RightToeLift={rLift:F4}m, LToeEndY={lToeEnd.position.y:F4}m, LAnkleY={leftAnkle.position.y:F4}m, enabled={procCtrl.enableToeAlignment}, fullOverride={animCtrl.IsFullBodyOverrideActive}.");
                            }
                            else
                            {
                                sb.AppendLine($"  Toe & Sole Alignment OK: LToeBaseY={lToeBase.position.y:F3}m -> LToeEndY={lToeEnd.position.y:F3}m (lift={lLift:F4}m), RToeEndY={rToeEnd.position.y:F3}m");
                            }
                        }
                    }
                    finally
                    {
                        animCtrl.StopIsolatedPreview();
                    }
                }
            }

            if (player != null) player.transform.position = initialSpawn;

            // Setup screenshot helper camera if rendering is available
            bool canRender = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            Camera shotCam = null;
            GameObject shotCamGo = null;
            var canvas = FindGameplayHudCanvas();
            bool prevCanvasActive = canvas != null && canvas.gameObject.activeSelf;
            if (canRender)
            {
                if (canvas != null) canvas.gameObject.SetActive(false);
                shotCamGo = new GameObject("_Chapter1_VerifyShotCam");
                shotCam = shotCamGo.AddComponent<Camera>();
                shotCam.fieldOfView = 58f;
                shotCam.nearClipPlane = 0.05f;
                shotCam.farClipPlane = 120f;
                shotCam.clearFlags = CameraClearFlags.Skybox;

                // Capture the playable arrival axis at the reference's aspect ratio.
                shotCam.fieldOfView = 60f;
                shotCam.aspect = 1280f / 592f;
                shotCamGo.transform.SetPositionAndRotation(Chapter1EnvironmentBuilder.OpeningSpawn + Vector3.up*1.70f, Quaternion.identity);
                var wetYard = UnityEngine.Object.FindAnyObjectByType<OpeningWetReflection>();
                var rain = GameObject.Find("Courtyard_Light_Rain")?.GetComponent<ParticleSystem>();
                var actorModel = player != null ? player.transform.Find("Character_Model") : null;
                var actorVisuals = actorModel != null ? actorModel.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
                var hiddenBefore = actorVisuals.Select(renderer => renderer.forceRenderingOff).ToArray();
                try
                {
                    foreach (var renderer in actorVisuals) renderer.forceRenderingOff = true;
                    rain?.Simulate(.64f,true,true);
                    wetYard?.RenderPreview(shotCam);
                    RenderAndSave(shotCam,1280,592,"Logs/Screenshots/Chapter1_Opening_Rain_Facade.png",sb);
                }
                finally
                {
                    for (int i = 0; i < actorVisuals.Length; i++) actorVisuals[i].forceRenderingOff = hiddenBefore[i];
                    wetYard?.Release();
                    if (rain != null) rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                shotCam.fieldOfView = 58f;

                // Shot 2: The Turkish plaque and closed steel entrance.
                shotCamGo.transform.position = new Vector3(-0.65f, 2.25f, -5.2f);
                shotCamGo.transform.LookAt(new Vector3(0.0f, 2.55f, -0.15f));
                RenderAndSave(shotCam, 1280, 720, "Logs/Screenshots/Chapter1_Harput_Plaque_And_Door.png", sb);
                shotCam.transform.position = new Vector3(-8.1f,1.75f,-5.8f);
                shotCam.transform.LookAt(new Vector3(-14.9f,1.65f,-17.5f));
                RenderAndSave(shotCam,1280,720,"Logs/Screenshots/Chapter1_Opening_Perimeter.png",sb);
                shotCam.fieldOfView=70f;
                shotCam.transform.position=new Vector3(0,2.6f,-46.5f);
                shotCam.transform.LookAt(new Vector3(0,4.3f,-25.05f));
                RenderAndSave(shotCam,1920,1080,"Logs/Screenshots/Academy_Closed_Gate.png",sb);
                shotCam.fieldOfView=58f;
                shotCam.transform.position=new Vector3(-.22f,3.2f,-43.8f);
                shotCam.transform.LookAt(new Vector3(0,.08f,-39.0f));
                RenderAndSave(shotCam,1280,720,"Logs/Screenshots/Academy_Fallen_Letters.png",sb);
                shotCam.transform.position=new Vector3(6.24f,1.65f,-27.05f);
                shotCam.transform.LookAt(new Vector3(6.24f,1.42f,-25.82f));
                RenderAndSave(shotCam,1280,720,"Logs/Screenshots/Academy_Cable_Panel.png",sb);

                // Shot 3: Interior Classroom 101 (Desks, B1 Whiteboard Lesson, Bookshelf, Notebook)
                var c101Fill = new GameObject("_Temp_C101_ShotLight").AddComponent<Light>();
                c101Fill.type = LightType.Spot;
                c101Fill.spotAngle = 62f;
                c101Fill.range = 14f;
                c101Fill.intensity = 2.6f;
                c101Fill.color = new Color(1.0f, 0.96f, 0.88f);
                c101Fill.transform.position = new Vector3(-3.4f, 1.68f, 7.6f);
                c101Fill.transform.LookAt(new Vector3(-6.2f, 1.15f, 3.8f));
                shotCamGo.transform.position = c101Fill.transform.position;
                shotCamGo.transform.rotation = c101Fill.transform.rotation;
                RenderAndSave(shotCam, 1280, 720, "Logs/Screenshots/Chapter1_Classroom101_B1Lesson.png", sb);
                UnityEngine.Object.DestroyImmediate(c101Fill.gameObject);
            }

            // 4. Full 13-State Chapter I Narrative & Physical Puzzle Progression Verification
            int puzzleStartFailures = failures.Count;
            InvokePrivate(objMgr, "Awake");
            InvokePrivate(powerMgr, "Awake");
            InvokePrivate(tvCtrl, "Awake");
            InvokePrivate(panel, "Awake");
            InvokePrivate(festek, "Awake");
            InvokePrivate(socket, "Awake");
            if (flashPhys != null) InvokePrivate(flashPhys, "Awake");

            if (objMgr.CurrentState != ChapterObjectiveState.Arrival)
                failures.Add($"Initial objective expected Arrival, got {objMgr.CurrentState}.");
            if (powerMgr.IsPowerRestored || tvCtrl.IsPoweredOn)
                failures.Add("Facility power or CRT TV must be OFF at Chapter I start.");
            if (festek.CurrentState != FestekItemState.CradledInPanel)
                failures.Add($"Festek expected CradledInPanel at start, got {festek.CurrentState}.");

            // Edge-case test: interacting with socket BEFORE holding Feştek must NOT restore power
            socket.Interact(null);
            if (socket.IsActivated || powerMgr.IsPowerRestored)
                failures.Add("Out-of-order socket interaction restored power without Feştek!");

            VerifyEntranceAndPresentation(player, objMgr, canvas, shotCam, sb, failures);
            VerifyChapterAudio(player, sb, failures);
            VerifyChapterDialogue(sb, failures);
            VerifyInteractionFocus(player, festek.transform, sb, failures);
            if (canRender && shotCam != null)
            {
                shotCam.transform.SetPositionAndRotation(new Vector3(0.2f, 1.61f, 2.85f), Quaternion.identity);
                RenderAndSave(shotCam, 1280, 720, "Logs/Screenshots/Chapter1_Main_Corridor.png", sb);
                shotCam.transform.position = new Vector3(-3.2f, 1.58f, 14.25f);
                shotCam.transform.LookAt(new Vector3(-6.2f, 1.54f, 10.8f));
                RenderAndSave(shotCam, 1280, 720, "Logs/Screenshots/Chapter1_Classroom102.png", sb);
                shotCam.transform.position = new Vector3(6.15f, 1.5f, 6.7f);
                shotCam.transform.LookAt(tvCtrl.transform.position + Vector3.up * 0.18f);
                RenderAndSave(shotCam, 1280, 720, "Logs/Screenshots/Chapter1_TV_Before_Power.png", sb);
            }

            objMgr.EvaluateSpatialProgression(new Vector3(0f, 0.02f, 5.0f));
            if (objMgr.CurrentState != ChapterObjectiveState.LocateElectricalPanel)
                failures.Add($"Expected LocateElectricalPanel in dark hallway, got {objMgr.CurrentState}.");

            objMgr.EvaluateSpatialProgression(new Vector3(3.85f, 0.02f, 7.8f));
            if (objMgr.CurrentState != ChapterObjectiveState.OperateElectricalPanel)
                failures.Add($"Expected OperateElectricalPanel near panel, got {objMgr.CurrentState}.");

            // Step 5-6: Pull electrical panel lever -> power stays OFF, Feştek physically drops!
            panel.ExecuteImmediateForTest();
            panel.ExecuteImmediateForTest(); // Spam resilience check
            if (!panel.HasOperated || powerMgr.IsPowerRestored)
                failures.Add("Operating panel lever either failed or prematurely restored power without Feştek.");
            if (festek.CurrentState != FestekItemState.DroppedPhysics)
                failures.Add($"Feştek did not enter DroppedPhysics after lever pull (got {festek.CurrentState}).");
            if (objMgr.CurrentState != ChapterObjectiveState.DiscoverFestek)
                failures.Add($"Expected DiscoverFestek after lever pull, got {objMgr.CurrentState}.");

            // Test Feştek out-of-bounds safety recovery onto reachable floor
            festek.transform.position = new Vector3(3.85f, -4.5f, 8.5f);
            festek.EnforceReachableSafetyBounds();
            if (festek.transform.position.y < 0.02f || festek.transform.position.y > 0.25f)
                failures.Add($"Feştek safety recovery failed: pos={festek.transform.position}");

            if (canRender && shotCam != null)
            {
                // Shot 4: Electrical Panel (Pulled Lever) + Dropped Custom Feştek on Floor under Flashlight
                var pSpot = new GameObject("_Temp_PanelSpot").AddComponent<Light>();
                pSpot.type = LightType.Spot;
                pSpot.spotAngle = 60f;
                pSpot.range = 10f;
                pSpot.intensity = 2.5f;
                pSpot.color = new Color(1.0f, 0.96f, 0.88f);
                pSpot.transform.position = new Vector3(3.85f, 1.55f, 6.75f);
                pSpot.transform.LookAt(new Vector3(3.85f, 0.72f, 8.95f));
                shotCamGo.transform.position = pSpot.transform.position;
                shotCamGo.transform.rotation = pSpot.transform.rotation;
                RenderAndSave(shotCam, 1280, 720, "Logs/Screenshots/Chapter1_Puzzle_Panel_And_DroppedFestek.png", sb);
                UnityEngine.Object.DestroyImmediate(pSpot.gameObject);
            }

            var pickupProfile = festek.GetComponent<InteractionTarget>();
            if (pickupProfile == null || !InteractionApproach.CanApproachFrom(player, pickupProfile,
                new Vector3(festek.transform.position.x, 0.025f, festek.transform.position.z - 1.2f)))
                failures.Add("The recovered floor Feştek has no clear candidate from normal walking distance.");
            // Step 7: Left-hand pickup with right-hand flashlight retained.
            var spotLight = GameObject.Find("SpotLight")?.GetComponent<Light>();
            if (flashPhys != null) flashPhys.AttachToHand();
            float droppedScale = festek.transform.lossyScale.x;
            festek.PickupIntoLeftHand(player);
            if (animCtrl == null || animCtrl.LeftHandFestekSocket == null ||
                Mathf.Abs(festek.transform.lossyScale.x - droppedScale) > 0.025f ||
                (festek.GripPoint != null && Vector3.Distance(festek.GripPoint.position, animCtrl.LeftHandFestekSocket.position) > 0.004f))
                failures.Add("Left-hand pickup changed the item's world scale or lost the grip-point alignment.");

            if (festek.CurrentState != FestekItemState.HeldInLeftHand || animCtrl == null || !festek.transform.IsChildOf(animCtrl.LeftHandFestekSocket))
                failures.Add("Feştek did not attach cleanly to LeftHand_Festek_Socket.");
            if (flashPhys == null || flashPhys.IsTransferredToLeftHand || animCtrl == null ||
                !flashPhys.transform.IsChildOf(animCtrl.RightHandSocket))
                failures.Add("Flashlight did not stay on the right while picking up Feştek.");
            if (spotLight != null && !spotLight.enabled)
                failures.Add("Flashlight SpotLight turned off during Feştek pickup.");
            if (objMgr.CurrentState != ChapterObjectiveState.LocateFestekSocket)
                failures.Add($"Expected LocateFestekSocket after Feştek pickup, got {objMgr.CurrentState}.");

            if (canRender && shotCam != null && camMode != null)
            {
                // Shot 5: 3P Dual-Hand Coordination (Left Hand holding Feştek + Right Hand holding Flashlight + Flat Shoes)
                camMode.SetCameraMode(CameraViewMode.ThirdPerson);
                player.transform.position = new Vector3(4.8f, 0.0f, 7.6f);
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (fpc != null) fpc.StepController(0.02f);
                if (procCtrl != null) procCtrl.StepProcedural(0.02f);

                var charFill = new GameObject("_Temp_DualHandFill").AddComponent<Light>();
                charFill.type = LightType.Point;
                charFill.range = 8f;
                charFill.intensity = 1.6f;
                charFill.transform.position = new Vector3(4.8f, 1.6f, 5.6f);

                shotCamGo.transform.position = new Vector3(5.35f, 1.22f, 5.55f);
                shotCamGo.transform.LookAt(new Vector3(4.8f, 0.92f, 7.6f));
                RenderAndSave(shotCam, 1280, 720, "Logs/Screenshots/Chapter1_DualHand_Festek_And_Flashlight.png", sb);

                UnityEngine.Object.DestroyImmediate(charFill.gameObject);
                camMode.SetCameraMode(CameraViewMode.FirstPerson);
            }

            // Seat, reverse, cancel, restore power, remove the quest item, then store it.
            objMgr.EvaluateSpatialProgression(new Vector3(5.65f, 0.02f, 8.0f));
            if (objMgr.CurrentState != ChapterObjectiveState.InsertFestek)
                failures.Add($"Expected InsertFestek near socket, got {objMgr.CurrentState}.");

            VerifySocketAxis(socket, failures);
            socket.ApplyRotationDelta(90f);
            if (socket.IsActivated || powerMgr.IsPowerRestored || socket.RemoveForVerification(player))
                failures.Add("An empty socket accepted a turn or removal.");
            socket.SeatForVerification(festek, player);
            if (socket.IsActivated || powerMgr.IsPowerRestored)
                failures.Add("Insertion restored power before the device was turned.");
            if (objMgr.CurrentState != ChapterObjectiveState.ActivateFestek)
                failures.Add($"Facility insertion did not advance to ActivateFestek (got {objMgr.CurrentState}).");
            socket.ApplyRotationDelta(45f);
            if (socket.IsActivated || powerMgr.IsPowerRestored || Mathf.Abs(socket.RotationProgress - 0.5f) > 0.01f ||
                Quaternion.Angle(festek.transform.localRotation, Quaternion.AngleAxis(-45f, Vector3.forward) * festek.SocketLocalRotation) > 1f ||
                (festek.InsertionAlignPoint != null && Vector3.Distance(festek.InsertionAlignPoint.position, socket.InsertionAnchor.position) > 0.004f))
                failures.Add("Partial rotation failed to keep the device centered and power off.");
            if (socket.SocketMouth != null && festek.TipReference != null)
            {
                Vector3 entryToTip = festek.TipReference.position - socket.SocketMouth.position;
                if (Vector3.Dot(entryToTip, socket.SocketMouth.forward) < 0.008f ||
                    Vector3.ProjectOnPlane(entryToTip, socket.SocketMouth.forward).magnitude > 0.006f)
                    failures.Add("The actual Feştek tip did not pass through the center of the socket opening.");
            }
            socket.ApplyRotationDelta(-65f);
            if (socket.IsActivated || powerMgr.IsPowerRestored || Mathf.Abs(socket.RotationDegrees + 20f) > 0.01f)
                failures.Add("Counterclockwise rotation did not reverse progress through zero.");
            socket.CancelAndWithdraw();
            if (socket.SocketState != FestekSocketState.Empty || powerMgr.IsPowerRestored ||
                festek.CurrentState != FestekItemState.HeldInLeftHand || animCtrl == null || !festek.transform.IsChildOf(animCtrl.LeftHandFestekSocket) ||
                objMgr.CurrentState != ChapterObjectiveState.InsertFestek ||
                (festek.GripPoint != null && Vector3.Distance(festek.GripPoint.position, animCtrl.LeftHandFestekSocket.position) > 0.004f))
                failures.Add("Cancelling a partial turn did not restore the left-hand grip and insertion objective.");

            socket.SeatForVerification(festek, player);
            socket.ApplyRotationDelta(89f);
            if (socket.IsActivated || powerMgr.IsPowerRestored)
                failures.Add("Power came on below 90 degrees.");
            if (canRender && shotCam != null)
            {
                shotCam.transform.position = new Vector3(5.79f, 1.48f, 7.55f);
                shotCam.transform.LookAt(socket.InsertionAnchor.position);
                RenderAndSave(shotCam, 1280, 720, "Logs/Screenshots/Chapter1_Festek_Partial_Turn.png", sb);
            }
            socket.ApplyRotationDelta(1f);
            socket.ApplyRotationDelta(90f);
            socket.CancelAndWithdraw();
            var mesh = tvCtrl.ScreenRenderer != null ? tvCtrl.ScreenRenderer.GetComponent<MeshFilter>()?.sharedMesh : null;
            if (mesh == null || mesh.vertexCount < 40 || tvCtrl.ScreenRenderer.name != "CRT_Display_Glass")
                failures.Add("The CRT controller is not driving the curved display mesh.");

            if (festek.CurrentState != FestekItemState.SeatedInSocket)
                failures.Add($"Expected Feştek SeatedInSocket, got {festek.CurrentState}.");
            if (!socket.IsActivated)
                failures.Add("FestekSocketInteractable did not reach Activated state.");
            if (flashPhys != null && flashPhys.IsTransferredToLeftHand)
                failures.Add("Flashlight did not return from left hand after seating Feştek.");
            if (!powerMgr.IsPowerRestored)
                failures.Add("FacilityPowerManager.IsPowerRestored is false after Feştek activation.");
            if (!tvCtrl.IsPoweredOn || tvCtrl.ScreenLocalLight == null || !tvCtrl.ScreenLocalLight.enabled)
                failures.Add("AbandonedTelevisionController or its local glow light did not activate when electricity restored.");
            var inventory = player.GetComponent<PlayerInventory>();
            var screening = tvCtrl.GetComponent<TelevisionScreening>();
            if (inventory == null || inventory.PhysicalItems.Count != 1 || !inventory.IsEquipped(festek) ||
                objMgr.CurrentState != ChapterObjectiveState.RestoreElectricity || screening == null || screening.CanInteract())
                failures.Add("Power restoration lost the originally collected item or enabled TV before Feştek handback.");
            if (!socket.RemoveForVerification(player) || socket.RemoveForVerification(player) ||
                !socket.IsActivated || !powerMgr.IsPowerRestored || !tvCtrl.IsPoweredOn || socket.SeatedFestek != null ||
                festek.CurrentState != FestekItemState.HeldInLeftHand ||
                animCtrl == null || !festek.transform.IsChildOf(animCtrl.LeftHandFestekSocket) ||
                objMgr.CurrentState != ChapterObjectiveState.ChapterMilestoneComplete || screening == null || !screening.CanInteract())
                failures.Add("Feştek handback failed or did not unlock TV with the original quest item still in hand.");
            VerifyPanelObjectiveOrder(failures);

            var entry = inventory != null ? inventory.EquippedItem : null;
            if (entry == null || inventory.PhysicalItems.Count != 1)
                failures.Add("The Feştek inventory must contain one entry.");
            else
            {
                if (!entry.Definition.IsQuestItem || entry.Definition.ItemId != "chapter1.festek" ||
                    entry.Definition.Model == null || entry.Definition.Icon == null)
                    failures.Add($"Invalid Feştek definition: id={entry.Definition.ItemId}, quest={entry.Definition.IsQuestItem}, " +
                        $"model={entry.Definition.Model != null}, icon={entry.Definition.Icon != null}.");
                if (inventory.TryCollectEquipped(entry.Definition, festek))
                    failures.Add("Feştek was collected twice.");
            }
            if (entry != null)
            {
                inventory.ToggleEquipment(entry);
                if (inventory.EquippedItem != null || festek.CurrentState != FestekItemState.Stored || festek.gameObject.activeSelf)
                    failures.Add("Storing did not retain the same inactive Feştek instance in the pocket.");
                inventory.ToggleEquipment(entry);
                if (inventory.EquippedItem != entry || festek.CurrentState != FestekItemState.HeldInLeftHand ||
                    !festek.gameObject.activeSelf || animCtrl == null || !festek.transform.IsChildOf(animCtrl.LeftHandFestekSocket))
                    failures.Add("Drawing the quest item did not restore its left-hand attachment.");
                inventory.ToggleEquipment(entry);
                if (inventory.EquippedItem != null || inventory.PhysicalItems.Count != 1 ||
                    festek.CurrentState != FestekItemState.Stored || !powerMgr.IsPowerRestored || !tvCtrl.IsPoweredOn)
                    failures.Add("Re-storing a quest item changed the power state or duplicated the entry.");
            }
            if (objMgr.CurrentState != ChapterObjectiveState.ChapterMilestoneComplete)
                failures.Add($"Expected final state ChapterMilestoneComplete, got {objMgr.CurrentState}.");
            if (fpc != null && !fpc.AllowMovement)
                failures.Add("Player movement was locked at ChapterMilestoneComplete (player must remain in control!).");

            if (failures.Count == puzzleStartFailures)
                sb.AppendLine("  Chapter I Puzzle Chain: Arrival -> Enter -> Explore -> Panel Lever -> Feştek Physics Drop & Recovery -> Left-Hand Pickup + Right-Hand Flashlight -> Socket Insert, Reverse, Withdraw, Reinsert & 90-Degree Turn -> Power Restored -> Automatic Handback -> CRT TV Available -> Optional Pocket Storage & Re-equip OK");

            VerifyChapterFinale(player, inventory, entry, festek, powerMgr, shotCam, sb, failures);

            if (canRender && shotCam != null)
            {
                // Shot 6: Powered Facility + Seated Feştek in Socket + Active CRT Television Glowing on the Right!
                tvCtrl.StepStaticEffect(0.15f);
                shotCamGo.transform.position = new Vector3(5.35f, 1.52f, 6.35f);
                shotCamGo.transform.LookAt(new Vector3(6.65f, 1.32f, 9.05f));
                RenderAndSave(shotCam, 1280, 720, "Logs/Screenshots/Chapter1_Socket_Seated_And_TV_Active.png", sb);

                UnityEngine.Object.DestroyImmediate(shotCamGo);
                if (canvas != null) canvas.gameObject.SetActive(prevCanvasActive);
            }
        }

        private static void VerifyChapterFinale(GameObject player, PlayerInventory inventory,
            PlayerInventory.PhysicalItem entry, FestekItem item, FacilityPowerManager power, Camera camera, StringBuilder log,
            List<string> failures)
        {
            var finale = UnityEngine.Object.FindAnyObjectByType<ChapterFinale>();
            if (finale == null || !finale.AssetsReady || finale.Screening == null || !finale.Screening.UsesPhysicalScreen ||
                string.IsNullOrWhiteSpace(finale.Screening.StreamingFile) ||
                !File.Exists(Path.Combine(Application.streamingAssetsPath, finale.Screening.StreamingFile)))
            {
                failures.Add("Chapter finale media, CRT renderer, animation or effect references are incomplete.");
                return;
            }
            int before = failures.Count;
            var socket = finale.ElevatorSocket;
            var threshold = finale.ElevatorThreshold;
            var blocker = threshold.Find("Elevator_Progression_Blocker")?.GetComponent<BoxCollider>();
            if (!finale.Screening.CanInteract() || socket == null || !socket.IsElevatorSocket || socket.CanInteract() ||
                blocker == null || !blocker.enabled || !Mathf.Approximately(threshold.position.z, 26.10f) ||
                ChapterFinale.IsCabInterior(Vector3.forward * 0.1f) || !ChapterFinale.IsCabInterior(Vector3.forward) ||
                finale.Awakening == null || finale.Awakening.parent.gameObject.activeSelf ||
                finale.DraggingStart == null || finale.DraggingStart.parent.gameObject.activeSelf ||
                finale.Awakening.parent == finale.DraggingStart.parent ||
                Vector3.Distance(finale.Awakening.position, finale.DraggingStart.position) < 20f)
                failures.Add("CRT and elevator progression gates, threshold or awakening room are incorrectly configured.");
            if (socket == null || blocker == null || finale.Awakening == null || finale.DraggingStart == null) return;
            VerifySocketAxis(socket, failures);
            VerifyChapterTwoSecurity(finale, failures);
            VerifyUndergroundFacility(finale.Awakening.parent, camera, log, failures);
            var lockedDoors = UnityEngine.Object.FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include);
            foreach (string id in new[] { "ClassroomDoor_Stairs_Locked", "ClassroomDoor_Awakening_Locked" })
            {
                var door = System.Array.Find(lockedDoors, candidate => candidate.name == id);
                if (door == null || !door.IsPermanentlyLocked || door.IsOpen ||
                    door.GetComponent<BoxCollider>() is not { enabled: true })
                    failures.Add($"Expected permanently locked, opaque passage and enabled blocker: {id}.");
            }

            blocker.enabled = false;
            Physics.SyncTransforms();
            Vector3 center = threshold.TransformPoint(new Vector3(0, 0, 0.55f));
            var obstructions = Physics.OverlapCapsule(center + Vector3.up * 0.38f, center + Vector3.up * 1.36f,
                0.26f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var obstruction in obstructions)
                if (!obstruction.transform.IsChildOf(player.transform))
                    failures.Add($"Open elevator path intersects {obstruction.name}.");
            blocker.enabled = true;

            if (entry != null && inventory != null && inventory.EquippedItem == null)
            {
                inventory.ToggleEquipment(entry);
                socket.AllowElevatorUse = true;
                socket.SeatForVerification(item, player);
                socket.ApplyRotationDelta(72f);
                socket.ApplyRotationDelta(-19f);
                if (socket.IsActivated || Mathf.Abs(socket.RotationDegrees - 53f) > 0.02f)
                    failures.Add("Elevator Feştek must turn both directions and remain unlocked below 90 degrees.");
                socket.CancelAndWithdraw();
                if (item.CurrentState != FestekItemState.HeldInLeftHand)
                    failures.Add("Elevator cancellation failed to return the Feştek to the hand.");
                socket.SeatForVerification(item, player);
                socket.ApplyRotationDelta(90f);
                socket.RecoverElevatorItem().MoveNext();
                if (!socket.IsActivated || socket.SeatedFestek != null || item.CurrentState != FestekItemState.HeldInLeftHand)
                    failures.Add("Elevator recovery did not return the original device after the lock.");
                inventory.StoreEquippedForCinematic().MoveNext();
                if (!power.IsPowerRestored || inventory.PhysicalItems.Count != 1 ||
                    inventory.EquippedItem != null || item.CurrentState != FestekItemState.Stored)
                    failures.Add("Elevator lock changed facility electricity or lost/duplicated the inventory item.");
            }

            if (camera != null)
            {
                var oldPosition = camera.transform.position;
                var oldRotation = camera.transform.rotation;
                camera.transform.position = threshold.TransformPoint(new Vector3(0.13f, 1.5f, -2.82f));
                camera.transform.LookAt(threshold.TransformPoint(new Vector3(0.03f, 1.3f, 0f)));
                RenderAndSave(camera, 1280, 720, "Logs/Screenshots/Chapter1_Elevator_Closed.png", log);
                camera.transform.position = threshold.TransformPoint(new Vector3(0.37f, 1.52f, 0.54f));
                camera.transform.LookAt(socket.InsertionAnchor.position);
                RenderAndSave(camera, 1280, 720, "Logs/Screenshots/Chapter1_Elevator_Interior.png", log);
                camera.transform.position = threshold.TransformPoint(new Vector3(0.10f, 1.52f, -1.06f));
                camera.transform.LookAt(threshold.TransformPoint(new Vector3(0f, 2.78f, 0.14f)));
                RenderAndSave(camera, 1024, 576, "Logs/Screenshots/Chapter1_Elevator_Upper_Entrance.png", log);
                camera.transform.position = threshold.TransformPoint(new Vector3(0.05f, 1.36f, 0.89f));
                camera.transform.LookAt(threshold.TransformPoint(new Vector3(0f, 2.42f, 1.54f)));
                RenderAndSave(camera, 1024, 576, "Logs/Screenshots/Chapter1_Elevator_Ceiling.png", log);
                var smoke = threshold.Find("Vent_Gas")?.GetComponent<ParticleSystem>();
                if (smoke != null && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    camera.transform.position = threshold.TransformPoint(new Vector3(0.30f, 1.48f, 1.85f));
                    camera.transform.LookAt(threshold.TransformPoint(new Vector3(-0.64f, 1.87f, 0.35f)));
                    smoke.Simulate(4.4f, withChildren: true, restart: true, fixedTimeStep: true);
                    RenderAndSave(camera, 1024, 576, "Logs/Screenshots/Chapter1_Elevator_Smoke.png", log);
                    smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                var corridor = finale.DraggingStart.parent.gameObject;
                corridor.SetActive(true);
                camera.transform.position = finale.DraggingStart.position + Vector3.up * 0.23f +
                    finale.DraggingStart.forward * (ChapterFinale.DraggingDistance * 0.44f);
                camera.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1f, 0.26f), Vector3.back);
                RenderAndSave(camera, 1280, 720, "Logs/Screenshots/Chapter2_Dragging_Ceiling.png", log);
                corridor.SetActive(false);
                var room = finale.Awakening.parent.gameObject;
                room.SetActive(true);
                camera.transform.SetPositionAndRotation(finale.Awakening.position + Vector3.up * 1.64f, finale.Awakening.rotation);
                RenderAndSave(camera, 1280, 720, "Logs/Screenshots/Chapter2_Awakening_Standing.png", log);
                camera.transform.rotation = finale.Awakening.rotation * Quaternion.Euler(0f, 180f, 0f);
                RenderAndSave(camera, 1024, 576, "Logs/Screenshots/Chapter2_Awakening_Locked_Door.png", log);
                room.SetActive(false);
                camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
            }
            if (failures.Count == before)
                log.AppendLine("  Finale structure, elevator traversal clearance, powered rotation and quest item continuity OK (EditMode).");
        }

        private static void VerifyChapterTwoSecurity(ChapterFinale finale, List<string> failures)
        {
            var room = finale.Awakening.parent;
            var terminal = finale.SecurityTerminal;
            var door = room.Find("Level_1_Interlocked_Door")?.GetComponent<SecurityAccessDoor>();
            var docks = new[] { room.Find("Workbench_Feştek_Dock"), room.Find("Level_1_Authorization_Socket") };

            if (terminal == null || !terminal.transform.IsChildOf(room) || terminal.IsUsable || door == null ||
                door.RequiredLevel != 1 || door.IsOpen || door.NarrativeLocked || Array.Exists(docks, dock => dock == null) ||
                room.GetComponentInChildren<FestekItem>(true) != null)
                failures.Add("The awakening room needs a disconnected terminal, two physical sockets and one separate locked Level 1 door.");
            foreach (var dock in docks)
                if (dock != null) VerifySocketAxis(dock.GetComponent<FestekSocketInteractable>(), failures);

            if (SecurityAccessDoor.GrantsAccess(0, 1, false) ||
                !SecurityAccessDoor.GrantsAccess(1, 1, false) ||
                !SecurityAccessDoor.GrantsAccess(3, 2, false) ||
                SecurityAccessDoor.GrantsAccess(3, 1, true))
                failures.Add("Security clearance or narrative lock rules returned an invalid result.");

            int generated = 0;
            var memory = new SecurityMemorySequence(() => generated++ % 4);
            for (int round = 1; round <= SecurityMemorySequence.TotalRounds; round++)
            {
                memory.BeginDemonstration();
                if (memory.Round != round || memory.Count != round || generated != round ||
                    memory.Submit(0) != SecurityMemorySequence.Result.Ignored)
                    failures.Add("The next memory round must extend the sequence exactly once and block input during demonstration.");
                memory.EnableInput();
                if (memory.Submit(1) != SecurityMemorySequence.Result.Retry || memory.CompletedRounds != round - 1)
                    failures.Add("A wrong entry lost a completed round.");
                memory.Pause();
                memory.BeginDemonstration();
                memory.EnableInput();
                for (int i = 0; i < round; i++)
                {
                    var expected = i + 1 < round ? SecurityMemorySequence.Result.Correct :
                        round == SecurityMemorySequence.TotalRounds ? SecurityMemorySequence.Result.Authorized :
                        SecurityMemorySequence.Result.RoundComplete;
                    if (memory[i] != i % 4 || memory.Submit(i % 4) != expected)
                        failures.Add($"Memory round {round} failed at color {i + 1} after replay.");
                }
            }
            memory.EnableInput();
            if (!memory.Complete || memory.Submit(0) != SecurityMemorySequence.Result.Ignored)
                failures.Add("Completed security upgrade accepted a repeated upgrade request.");

            // A perpendicular, ipsilateral elbow pole stays usable even as the authored hint crosses the axis.
            foreach (float sign in new[] { -1f, 1f })
            foreach (float pitch in new[] { -80f, -20f, 0f, 20f, 80f })
            {
                Vector3 axis = Quaternion.Euler(pitch, sign * 35f, 0f) * Vector3.forward;
                Vector3 side = Vector3.right * sign + Vector3.down * 0.55f;
                Vector3 a = ProtagonistAnimationController.ResolveArmBend(axis, side, Vector3.right * -2f, Vector3.down, Vector3.forward);
                Vector3 b = ProtagonistAnimationController.ResolveArmBend(axis, side, Vector3.right * 2f, Vector3.down, Vector3.forward);
                if (a.sqrMagnitude < 0.9f || b.sqrMagnitude < 0.9f || Vector3.Dot(a, b) <= 0f ||
                    Mathf.Abs(Vector3.Dot(a, axis)) > 0.015f || Mathf.Abs(Vector3.Dot(b, axis)) > 0.015f)
                    failures.Add("An authored hint crossing the arm axis made the pole invalid or flip.");
            }
        }

        private static void VerifyUndergroundFacility(Transform room, Camera camera, StringBuilder log, List<string> failures)
        {
            var facility = room.Find("ChapterII_Underground_Facility");
            var lift = facility != null ? facility.GetComponentInChildren<FacilityLift>(true) : null;
            var show = facility != null ? facility.GetComponentInChildren<FacilityMascot>(true) : null;
            var reception = facility != null ? facility.Find("Central_Reception") : null;
            if (facility == null || lift == null || !lift.IsConfigured || reception == null || show == null || !show.IsConfigured)
            {
                failures.Add("Underground facility, physical lift or Generic mascot reference is incomplete.");
                return;
            }
            if (FacilityLift.IsClearOfThreshold(3.48f, .32f, 3.09f) ||
                !FacilityLift.IsClearOfThreshold(3.77f, .32f, 3.09f))
                failures.Add("The freight interlock did not account for the full controller footprint.");
            for (int seed = 0; seed < 32; seed++)
            {
                var cycle = new FestekUpgradeRound(seed);
                var palette = new HashSet<int>();
                for (int round = 0; round < FestekUpgradeRound.Required; round++)
                {
                    int expected = cycle.Target;
                    palette.Add(expected);
                    cycle.Move((((expected + 1) % 4) + .5f) / 4f);
                    if (cycle.Tick(cycle.Duration, true) != FestekUpgradeRound.Outcome.Running || cycle.Age != 0f ||
                        cycle.Tick(cycle.Duration, false) != FestekUpgradeRound.Outcome.Wrong || cycle.Successes != round)
                        failures.Add("HATTES pause or wrong-match handling changed progression.");
                    cycle.Next();
                    cycle.Move((expected + .5f) / 4f);
                    var completion = cycle.Tick(cycle.Duration, false);
                    if (completion != (round == 9 ? FestekUpgradeRound.Outcome.Complete : FestekUpgradeRound.Outcome.Correct))
                        failures.Add("HATTES tenth-round completion or color zone math failed.");
                    cycle.Next();
                }
                if (!cycle.Complete || palette.Count != 4 || cycle.Tick(10f, false) != FestekUpgradeRound.Outcome.Running)
                    failures.Add("HATTES color distribution or one-time completion failed.");
            }
            var decoration = facility.GetComponentsInChildren<Transform>(true)
                .Where(node => node.name.StartsWith("V11_Prop_", StringComparison.Ordinal)).ToArray();
            if (decoration.Length != 49 || decoration.Select(node => node.name).Distinct().Count() != 27)
                failures.Add("V1.1 facility decor must contain 49 added props of 27 types.");
            foreach (var prop in decoration)
                if (prop.GetComponentsInChildren<MeshRenderer>(true).Any(renderer =>
                    renderer.sharedMaterials.Any(mat => mat == null || mat.mainTexture == null)))
                    failures.Add("A V1.1 model has an untextured material: " + prop.name);
            var receptionReports = reception.GetComponentsInChildren<DocumentPickup>(true)
                .Select(pickup => pickup.Document)
                .Where(data => data != null && data.id == CollectedDocument.ReceptionId)
                .ToArray();
            var report = receptionReports.Length == 1 ? receptionReports[0] : null;
            if (report == null || report.id != CollectedDocument.ReceptionId || report.page == null ||
                report.title != CollectedDocument.ReceptionTitle || report.body != CollectedDocument.ReceptionBody ||
                report.author != CollectedDocument.ReceptionAuthor)
                failures.Add("Missing reception report or its exact Turkish text.");
            if (facility.GetComponentsInChildren<TextMesh>(true).Length != 0)
                failures.Add("Facility signs must use printed, depth-tested geometry.");
            // The transit corridor is parented to the central exit and has its own security door.
            var doors = reception.Cast<Transform>().Select(portal => portal.GetComponent<SecurityAccessDoor>())
                .Where(door => door != null).ToArray();
            if (doors.Length != 2 || doors.Count(door => door.IsAdministration && !door.NarrativeLocked) != 1 ||
                doors.Count(door => !door.IsAdministration && door.NarrativeLocked) != 1 ||
                Array.Exists(doors, door => door.IsOpen || door.Authorized))
                failures.Add("Reception must retain the gated administration portal and the locked central exit.");
            VerifyClassroomWing(reception, failures);
            var v12 = facility.GetComponentsInChildren<Transform>(true)
                .Where(node => node.name.StartsWith("V12_Prop_", StringComparison.Ordinal)).ToArray();
            if (v12.Select(node => node.name).Distinct().Count() < 25 ||
                facility.GetComponentsInChildren<HattesTerminal>(true).Count(terminal => !terminal.IsMetroTerminal) != 2)
                failures.Add("HATTES route needs two terminals and at least 25 distinct prop types.");
            foreach (var node in v12)
                if (node.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.sharedMaterials.Any(m => m == null || m.mainTexture == null)))
                    failures.Add("Missing surface in HATTES route: " + node.name);
            foreach (var dock in facility.GetComponentsInChildren<FestekSocketInteractable>(true))
            {
                VerifySocketAxis(dock, failures);
                if (dock.IsElevatorSocket) failures.Add("A new facility dock uses the old non-removable trap socket.");
            }
            var bones = show.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (bones == null || bones.sharedMesh == null || bones.sharedMesh.GetIndexCount(0) / 3 > 250000 ||
                Array.Exists(bones.bones, bone => bone == null))
                failures.Add("The mascot skin is missing bind references or exceeds the mobile mesh budget.");
            if (bones != null && (bones.sharedMaterial == null || bones.sharedMaterial.mainTexture == null ||
                bones.sharedMaterial.GetTexture("_MetallicGlossMap") == null))
                failures.Add("The restored mascot is missing one of the decoded texture maps.");
            if (Mathf.Abs(show.SongDuration - 62.64f) > 0.15f || show.Timeline.Length != 16)
                failures.Add("The production show must use the complete original song and its sixteen cues.");
            float previous = 0f;
            foreach (var phrase in show.Timeline)
            {
                var cue = phrase.subtitle;
                if (cue.start < previous || cue.end <= cue.start || cue.end > show.SongDuration)
                    failures.Add("A mascot phrase lies outside the audio interval or overlaps its neighbour.");
                previous = cue.end;
            }

            bool initial = room.gameObject.activeSelf;
            var schoolSector = reception.Find("West_Classroom_Portal/Classroom_Interior");
            bool facilityWasActive = facility.gameObject.activeSelf;
            bool receptionWasActive = reception.gameObject.activeSelf;
            bool schoolWasActive = schoolSector != null && schoolSector.gameObject.activeSelf;
            if (facilityWasActive || receptionWasActive || schoolWasActive)
                failures.Add("Generated downstream sectors must initialize asleep.");
            room.gameObject.SetActive(true);
            facility.gameObject.SetActive(true);
            reception.gameObject.SetActive(true);
            if (schoolSector != null) schoolSector.gameObject.SetActive(true);
            Physics.SyncTransforms();
            try
            {
                for (int distance = 1; distance < 69; distance += 3)
                {
                    Vector3 ground = facility.TransformPoint(new Vector3(0, .6f, distance));
                    if (!Physics.Raycast(ground, Vector3.down, .67f) ||
                        Physics.CheckSphere(ground + Vector3.up * .35f, .28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        failures.Add($"The corridor route loses its floor or clearance near metre {distance}.");
                }
                Transform school = reception.Find("West_Classroom_Portal");
                if (school != null)
                {
                    for (float z = 1.5f; z < 53f; z += 1.25f)
                    {
                        Vector3 origin = school.TransformPoint(new Vector3(0,.75f,z));
                        if (!Physics.Raycast(origin,Vector3.down,.82f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                            Physics.CheckSphere(origin,.31f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                            failures.Add($"Classroom corridor has a floor or collision break near {z:F2} m.");
                    }
                }
                if (camera != null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    Vector3 oldPosition = camera.transform.position;
                    Quaternion oldRotation = camera.transform.rotation;
                    var cabin = facility.Find("Freight_Cabin");
                    try
                    {
                        CaptureFacilityView(camera, facility, new Vector3(0, 1.63f, 1.20f), new Vector3(0,1.40f,32f), "Corridor", log);
                        CaptureFacilityView(camera, facility, new Vector3(-1.3f, 1.67f, 64f), new Vector3(0,1.9f,69.2f), "Freight_Entrance", log);
                        CaptureFacilityView(camera, cabin, new Vector3(.25f, 1.57f, -2.21f), new Vector3(-.78f,1.38f,.66f), "Freight_Mascot", log);
                        CaptureFacilityView(camera, reception, new Vector3(-.95f, 1.67f, 2.5f), new Vector3(0,2.12f,13f), "Reception", log);
                        CaptureFacilityView(camera, reception, new Vector3(1.4f, 1.85f, 8.3f), new Vector3(-.7f,1.10f,11.6f), "Reception_Desk", log);
                        var route = reception.Find("East_Future_Clearance");
                        var conference = route != null ? route.Find("ChapterII_Conference_Hall") : null;
                        if (route != null)
                            CaptureFacilityView(camera, route, new Vector3(0,1.66f,2.1f), new Vector3(0,1.61f,23f), "V12_Administration", log);
                        if (conference != null)
                            CaptureFacilityView(camera, conference, new Vector3(.4f,2.03f,3.5f), new Vector3(-.85f,2.98f,29f), "V12_Conference", log);
                        var maintenance = route != null ? route.Find("Hattes_Maintenance_Archive") : null;
                        if (maintenance != null)
                            CaptureFacilityView(camera,maintenance,new Vector3(.1f,1.62f,.98f),new Vector3(0,1.54f,6.7f),"Maintenance",log);
                        if (school != null)
                        {
                            CaptureFacilityView(camera,school,new Vector3(0,1.62f,2.7f),new Vector3(0,1.62f,36f),"Classroom_Corridor",log);
                            var ambush = school.Find("Classroom_Interior/Classroom_Room_12");
                            if (ambush != null)
                                CaptureFacilityView(camera,ambush,new Vector3(.12f,1.57f,1.39f),new Vector3(0,2.72f,4.32f),"Vent_Classroom",log);
                        }
                    }
                    finally { camera.transform.SetPositionAndRotation(oldPosition, oldRotation); }
                }
            }
            finally
            {
                if (schoolSector != null) schoolSector.gameObject.SetActive(schoolWasActive);
                reception.gameObject.SetActive(receptionWasActive);
                facility.gameObject.SetActive(facilityWasActive);
                room.gameObject.SetActive(initial);
            }
            log.AppendLine("  Underground corridor, freight controls, Generic mascot and reception locks checked (EditMode).");
        }

        private static void CaptureFacilityView(Camera camera, Transform space, Vector3 from, Vector3 at, string name, StringBuilder log)
        {
            camera.transform.position = space.TransformPoint(from);
            camera.transform.LookAt(space.TransformPoint(at));
            RenderAndSave(camera, 1280, 720, "Logs/Screenshots/Chapter2_" + name + ".png", log);
        }

        private static void VerifyGripMounts(Animator actor, ProtagonistAnimationController animation, List<string> failures)
        {
            if (!animation.HasGripCalibration || !animation.HasObjectGraspProfiles)
            {
                failures.Add("Missing anatomical skin calibration or object-specific surface profiles.");
                return;
            }

            foreach (bool left in new[] { false, true })
            {
                Transform mount = left ? animation.LeftHandFestekSocket : animation.RightHandSocket;
                Transform wrist = actor.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                Transform index = actor.GetBoneTransform(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
                Transform middle = actor.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                Transform little = actor.GetBoneTransform(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
                Transform thumb = actor.GetBoneTransform(left ? HumanBodyBones.LeftThumbDistal : HumanBodyBones.RightThumbDistal);
                if (mount == null || mount.parent != wrist || index == null || middle == null || little == null || thumb == null)
                {
                    failures.Add($"Incorrect hand or missing anatomy for {(left ? "Feştek" : "flashlight")} mount.");
                    continue;
                }

                Vector3 along = (middle.position - wrist.position).normalized;
                Vector3 across = Vector3.ProjectOnPlane(index.position - little.position, along).normalized;
                Vector3 inward = Vector3.Cross(along, across).normalized;
                if (Vector3.Dot(inward, thumb.position - wrist.position) < 0f) inward = -inward;
                Vector3 offset = mount.position - (index.position + little.position) * 0.5f;
                float depth = Vector3.Dot(inward, offset);
                if (Vector3.Dot(mount.forward, across) < 0.85f || Vector3.Dot(mount.up, inward) < 0.85f ||
                    depth < 0.020f || depth > 0.052f || Vector3.Dot(along, offset) < 0.010f)
                    failures.Add($"Mount at {mount.name} points away from the thumb or places the cylinder outside the palm.");
            }

            // Drive the final contact on the imported bones, including a full dial turn at a fixed grip.
            Transform grip = animation.LeftHandFestekSocket;
            Transform upper = actor.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform lower = actor.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Transform hand = actor.GetBoneTransform(HumanBodyBones.LeftHand);
            if (grip != null && upper != null && lower != null && hand != null)
            {
                Quaternion upperRest = upper.localRotation;
                Quaternion lowerRest = lower.localRotation;
                Quaternion handRest = hand.localRotation;
                float upperLength = Vector3.Distance(upper.position, lower.position);
                float lowerLength = Vector3.Distance(lower.position, hand.position);
                Vector3 target = upper.position + actor.transform.forward * (upperLength + lowerLength) * 0.58f +
                    actor.transform.up * -0.10f;
                Quaternion neutral = Quaternion.LookRotation(actor.transform.forward, actor.transform.up);
                for (int angle = -25; angle <= 100; angle += 25)
                {
                    Quaternion turn = neutral * Quaternion.AngleAxis(angle, Vector3.forward);
                    animation.PoseLeftHandForDevice(target, turn, 1f, HandGripProfile.ForDevice(DeviceGripAction.Turn));
                    animation.StepPhysicalArmContacts();
                    if (Vector3.Distance(grip.position, target) > 0.015f || Quaternion.Angle(grip.rotation, turn) > 0.5f ||
                        Mathf.Abs(Vector3.Distance(upper.position, lower.position) - upperLength) > 0.005f ||
                        Mathf.Abs(Vector3.Distance(lower.position, hand.position) - lowerLength) > 0.005f)
                        failures.Add($"Physical wrist lost Feştek contact or changed arm length at {angle} degrees.");
                }
                animation.ClearPhysicalContact(PreferredInteractionHand.Left);
                upper.localRotation = upperRest;
                lower.localRotation = lowerRest;
                hand.localRotation = handRest;
            }

            var lever = GameObject.Find("Lever_Hand_Target")?.transform;
            var bar = GameObject.Find("Main_Lever_GripBar")?.GetComponent<Renderer>();
            if (lever == null || bar == null || Vector3.Distance(lever.position, bar.transform.TransformPoint(bar.localBounds.center)) > 0.004f ||
                Mathf.Abs(Vector3.Dot(lever.right, ElectricalPanelInteractable.GripAxis(bar.localBounds.size, bar.transform))) < 0.99f)
                failures.Add("The electrical lever hand contact does not follow the centre and long axis of the actual grip bar.");
        }

        private static void VerifyPanelObjectiveOrder(List<string> failures)
        {
            foreach (bool handbackFirst in new[] { true, false })
            {
                var probe = new GameObject("Panel objective order check");
                probe.SetActive(false);
                try
                {
                    var manager = probe.AddComponent<ChapterObjectiveManager>();
                    manager.AdvanceTo(ChapterObjectiveState.RestoreElectricity, null);
                    int updates = 0;
                    manager.OnObjectiveChanged += _ => updates++;

                    if (handbackFirst) manager.NotifyFestekReturnedFromPanel();
                    else manager.NotifyTelevisionActivated();
                    if (manager.IsMilestoneComplete || updates != 0)
                        failures.Add("The Chapter I panel advanced before both power and handback were ready.");

                    if (handbackFirst) manager.NotifyTelevisionActivated();
                    else manager.NotifyFestekReturnedFromPanel();
                    manager.NotifyTelevisionActivated();
                    manager.NotifyFestekReturnedFromPanel();
                    if (!manager.IsMilestoneComplete || updates != 1)
                        failures.Add("Power and automatic Feştek handback must unlock the TV exactly once, in either order.");
                }
                finally { UnityEngine.Object.DestroyImmediate(probe); }
            }
        }

        private static void VerifyClassroomWing(Transform reception, List<string> failures)
        {
            var wing = reception.Find("West_Classroom_Portal");
            if (wing == null || wing.GetComponentInChildren<ClassroomChase>(true)?.IsConfigured != true)
            {
                failures.Add("Missing classroom entrance, Tıfas rig, fallback poses or chase track.");
                return;
            }
            if (wing.GetComponentInChildren<ClassroomChase>(true)?.HasSingleKickShoe != true)
                failures.Add("The classroom close-up needs the isolated right shoe from the player mesh.");
            var rooms = wing.GetComponentsInChildren<Transform>(true)
                .Where(node => node.name.StartsWith("Classroom_Room_", StringComparison.Ordinal)).ToArray();
            if (rooms.Length != 13) failures.Add("Expected thirteen classroom interiors.");
            foreach (var room in rooms)
            {
                var names = room.GetComponentsInChildren<Transform>(true).Select(node => node.name).ToArray();
                if (names.Count(name => name == "Classroom_Student_Desk") != 8 ||
                    names.Count(name => name == "Classroom_Student_Chair") != 8 ||
                    names.Count(name => name == "Classroom_Teacher_Desk") != 1 ||
                    room.GetComponentsInChildren<DoorInteractable>(true).Length != 1)
                    failures.Add(room.name + " has incorrect furniture or door configuration.");
            }
            if (ClassroomChase.LockerExitAvailable(17.99f, true, 12f) ||
                ClassroomChase.LockerExitAvailable(21f, false, 12f) ||
                ClassroomChase.LockerExitAvailable(18f, true, 0f) ||
                !ClassroomChase.LockerExitAvailable(18f, true, 8f) ||
                ClassroomChase.LockerExitAvailable(23.99f, true, 0f) ||
                !ClassroomChase.LockerExitAvailable(24f, true, 0f))
                failures.Add("The classroom locker release needs a settled player, a wait, and a blocked-path fallback.");

            if (ClassroomChase.HatchAngle(0f) != 0f ||
                ClassroomChase.HatchAngle(ClassroomChase.VentDropStart) < 60f ||
                ClassroomChase.VentDropStart >= ClassroomChase.HatchClearTime ||
                ClassroomChase.HatchClearTime >= ClassroomChase.VentLandingTime)
                failures.Add("The side-hinged vent must open and release Tıfas in one movement.");
            int lockers = wing.GetComponentsInChildren<Transform>(true)
                .Count(node => node.name == "Classroom_Student_Locker" || node.name == "Classroom_Hiding_Locker");
            if (lockers != 26) failures.Add("Expected exactly 26 student lockers.");
            if (wing.GetComponentsInChildren<ClassroomLocker>(true).Length != lockers)
                failures.Add("A classroom locker has no hide interaction.");
            var maintenance = reception.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(node => node.name == "Hattes_Maintenance_Archive");
            if (maintenance != null)
            {
                float openingZ = maintenance.localPosition.z;
                foreach (Transform rail in maintenance.parent)
                {
                    if (rail.name != "V121_Impact_Rail" || rail.localPosition.x > 0f) continue;
                    float halfLength = rail.localScale.z * .5f;
                    if (Mathf.Abs(openingZ - rail.localPosition.z) < halfLength + .82f)
                        failures.Add("The wooden impact rail crosses the HATTES maintenance door frame.");
                }
                var torchContact = maintenance.GetComponentsInChildren<InteractionTarget>(true)
                    .FirstOrDefault(target => target.name == "Recovered_Flashlight_Display");
                if (torchContact == null || Mathf.Abs(torchContact.GuidedBend) > .001f ||
                    torchContact.RequiredPosture != RequiredInteractionPosture.Standing)
                    failures.Add("The cabinet flashlight must use a standing reach.");
                var card = maintenance.GetComponentInChildren<ElectricKeycard>(true);
                var cardTarget = card != null ? card.GetComponentInParent<InteractionTarget>(true) : null;
                if (cardTarget == null || cardTarget.Grip.pose != AuthoredGrip.CardPinch)
                    failures.Add("The recovery card needs its own plane-aligned thumb and index grip.");
                Vector3 cardSize = card != null ? ElectricKeycard.CalculateBounds(card.transform).size : Vector3.zero;
                if (Mathf.Abs(Mathf.Max(cardSize.x, Mathf.Max(cardSize.y, cardSize.z)) - ElectricKeycard.WidthMetres) > .002f)
                    failures.Add("The physical keycard failed its 85.6 mm mesh calibration.");
            }
            else failures.Add("Missing HATTES maintenance room.");

            var route = reception.GetComponent<ClassroomRoute>();
            if (route == null || route.CardDefinition == null || route.CardDefinition.Model == null || route.CardDefinition.Icon == null)
                failures.Add("Reception has no selectable keycard definition with a physical mesh and icon.");
            var latches = reception.GetComponentsInChildren<FestekDockEndpoint>(true).Where(dock => dock.OpensOnInsertion).ToArray();
            if (latches.Length != 12 || latches.Any(latch => latch.transform.parent?.name != "Captive_Cabinet_Hinge" ||
                    !latch.Socket.InsertionAnchor.IsChildOf(latch.transform)))
                failures.Add("A HATTES socket/seat does not follow its twelve physical cabinet leaves.");
        }

        private static void VerifyAtmosphereDressing(StringBuilder log, List<string> failures)
        {
            var marks = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Where(node => node.name.StartsWith("Dressing_", StringComparison.Ordinal)).ToArray();
            int types = marks.Select(node => node.name).Distinct().Count();
            if (marks.Length < 266 || types < 19)
                failures.Add($"Expected at least 266 atmosphere dressing placements and 19 asset types, got {marks.Length}/{types}.");
            foreach (var node in marks)
            {
                var renderers = node.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length == 0 || renderers.Any(renderer =>
                    renderer.sharedMaterials.Any(material => material == null || material.mainTexture == null)))
                    failures.Add($"Atmosphere prop has no textured model: {node.name}.");
            }
            foreach (string name in new[] { "Elevator_Cab_Threshold", "Freight_Cabin", "Chapter2_Dragging_Corridor" })
            {
                var enclosure = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(node => node.name == name);
                int count = enclosure != null ? enclosure.GetComponentsInChildren<Transform>(true)
                    .Count(node => node.name.StartsWith("Dressing_", StringComparison.Ordinal)) : 0;
                if (count < 6) failures.Add($"Expected intentional mounted or grounded props in {name}, found {count}.");
            }
            if (UnityEngine.Object.FindAnyObjectByType<RoomAtmosphere>(FindObjectsInactive.Include) == null)
                failures.Add("Missing camera fog volumes.");
            log.AppendLine($"  Atmosphere dressing: {marks.Length} instances, {types} distinct models.");
        }

        private static void VerifyLightingBalance(StringBuilder log, List<string> failures)
        {
            var sceneLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            Light[] LightsIn(string area, string name, bool prefix = false)
            {
                var room = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                    .FirstOrDefault(node => node.name == area);
                return room == null ? Array.Empty<Light>() : sceneLights.Where(light => light.transform.IsChildOf(room) &&
                    (prefix ? light.name.StartsWith(name, StringComparison.Ordinal) : light.name == name)).ToArray();
            }
            void Check(string area, string name, float[] levels, bool prefix = false)
            {
                var actual = LightsIn(area, name, prefix).Select(light => light.intensity).OrderBy(level => level).ToArray();
                if (actual.Length != levels.Length || actual.Where((level, i) => Mathf.Abs(level - levels[i]) > .0001f).Any())
                    failures.Add($"Unexpected light intensity in {area}/{name}: {string.Join(", ", actual)}.");
            }

            Check("Chapter2_Dragging_Corridor", "Weak_Industrial_Practical_",
                new[] { .5655f, .8845f, .8845f, .8845f, .8845f }, prefix: true);
            Check("Chapter2_Dragging_Corridor", "Wall_Sconce_Practical", new[] { .406f, .406f, .406f });
            Check("ChapterII_Service_Corridor", "Fluorescent_Practical",
                Enumerable.Repeat(.60648f, 5).Concat(Enumerable.Repeat(.90972f, 5)).Append(1.2768f).ToArray());
            Check("Freight_Cabin", "Fluorescent_Practical", new[] { 1.6188f, 1.6188f });
            Check("Freight_Cabin", "Cabin_Emergency_", new[] { .61f, .65f }, prefix: true);
            Check("Freight_Cabin", "Start_Button_Red_Glow", new[] { .38f });
            Check("Central_Reception", "Reception_Operational_Practical", Enumerable.Repeat(2.226f, 7).ToArray());

            for (int index = 1; index <= 4; index++)
            {
                string room = "Metro_Room_" + index;
                var banks = LightsIn(room, "Transit_Tube_Practical");
                if (banks.Length != 2 || banks.Any(lamp => lamp.type != LightType.Spot ||
                    lamp.spotAngle < 100f || lamp.range < 8.5f || lamp.intensity < 1.5f || lamp.intensity > 2.0f) ||
                    banks.Count(lamp => lamp.shadows != LightShadows.None) != 1)
                    failures.Add("Metro room must retain two wide modeled banks and one shadow caster: " + room);
            }
            log.AppendLine("  Metro room lighting: four two-bank coverage layouts checked.");

            var reception = UnityEngine.Object.FindObjectsByType<HattesTerminal>(FindObjectsInactive.Include)
                .Select(terminal => new SerializedObject(terminal))
                .FirstOrDefault(terminal => terminal.FindProperty("receptionSpots").arraySize > 0);
            if (reception == null)
            {
                failures.Add("Reception practical fixtures are missing from the system activation binding.");
                return;
            }

            var spots = reception.FindProperty("receptionSpots");
            var tubes = reception.FindProperty("receptionTubes");
            var boost = reception.FindProperty("receptionPoweredGain").floatValue;
            var standby = reception.FindProperty("receptionStandbyIntensity").floatValue;
            if (spots.arraySize != 8 || tubes.arraySize != 16 || Mathf.Abs(standby - .4788f) > .0001f ||
                Mathf.Abs(boost - 1.4f) > .0001f)
                failures.Add("Reception fixture standby and powered outputs are incorrectly bound.");
            var baseLights = Enumerable.Range(0, spots.arraySize)
                .Select(i => spots.GetArrayElementAtIndex(i).objectReferenceValue as Light).ToArray();
            var operational = LightsIn("Central_Reception", "Reception_Operational_Practical");
            if (baseLights.Any(spot => spot == null) || operational.Any(powered =>
                powered.gameObject.activeInHierarchy || !baseLights.Any(standbyLamp =>
                    (standbyLamp.transform.position - powered.transform.position).sqrMagnitude < .0001f &&
                    Vector3.Dot(standbyLamp.transform.forward, powered.transform.forward) > .999f)))
                failures.Add("Reception switched lighting must start off and share the modeled fixture positions.");
            log.AppendLine("  Practical lighting: dragging, service corridor, switched reception and unchanged freight cabin.");
        }

        private static void VerifyForgottenTransit(StringBuilder log, List<string> failures)
        {
            var transit = UnityEngine.Object.FindAnyObjectByType<ForgottenTransit>(FindObjectsInactive.Include);
            if (transit == null || !transit.IsConfigured)
            {
                failures.Add("Missing Forgotten Transit route, lamps or dialogue.");
                return;
            }
            var state = new SerializedObject(transit);
            var door = state.FindProperty("receptionDoor").objectReferenceValue as SecurityAccessDoor;
            var stationDoor = state.FindProperty("stationDoor").objectReferenceValue as SecurityAccessDoor;
            var route = state.FindProperty("corridor").objectReferenceValue as Transform;
            var station = state.FindProperty("station").objectReferenceValue as Transform;
            if (door == null || door.name != "North_Future_Clearance" || door.IsAdministration ||
                route.parent != door.transform || station.parent != route || route.gameObject.activeSelf || station.gameObject.activeSelf)
                failures.Add("Transit must connect to the original north reception door and use staged sectors.");
            if (stationDoor == null || stationDoor.transform.parent != route || stationDoor.IsAdministration ||
                !stationDoor.NarrativeLocked || stationDoor.IsOpen || stationDoor.Authorized ||
                !new SerializedObject(stationDoor).FindProperty("storyControlled").boolValue)
                failures.Add("ANA MERKEZ must start closed and require story authorization.");
            var authoredLamps = state.FindProperty("guidance");
            var milestones = new ForgottenTransit.Lamp[authoredLamps.arraySize];
            for (int i = 0; i < milestones.Length; i++)
            {
                var lamp = authoredLamps.GetArrayElementAtIndex(i);
                float checkpoint = lamp.FindPropertyRelative("checkpoint").floatValue;
                var source = lamp.FindPropertyRelative("source").objectReferenceValue as Light;
                var optic = lamp.FindPropertyRelative("diffuser").objectReferenceValue as Renderer;
                float output = lamp.FindPropertyRelative("output").floatValue;
                if (source == null || optic == null || !optic.transform.IsChildOf(source.transform.parent) ||
                    lamp.FindPropertyRelative("diffuserIndex").intValue < 0 || source.enabled || source.type != LightType.Spot ||
                    Mathf.Abs(output - 9f) > .0001f ||
                    (i > 0 && checkpoint <= milestones[i - 1].checkpoint))
                    failures.Add("Missing or invalid physical guidance fixture at stop " + i);
                milestones[i] = new ForgottenTransit.Lamp { checkpoint = checkpoint };
            }
            if (ForgottenTransit.NextLamp(milestones, 0f) != 0 ||
                ForgottenTransit.NextLamp(milestones, 50f) <= 0 ||
                ForgottenTransit.NextLamp(milestones, ForgottenTransit.CorridorLength) != ForgottenTransit.GuidanceCount)
                failures.Add("Transit lighting checkpoints do not advance along the route.");
            var leftDoors = station.Cast<Transform>().Where(part => part.name.StartsWith("Transit_Left_Sealed_", StringComparison.Ordinal)).ToArray();
            if (leftDoors.Length != 4 || leftDoors.Any(part => part.localPosition.x >= 0f) ||
                station.Find("Station_Transit_Train") == null || station.Find("Station_Transit_Train").localPosition.x <= 0f ||
                station.Find("Metro_Restricted_Fence_01") == null || station.Find("Restricted_Screen_Collider") == null)
                failures.Add("Transit station layout must contain four sealed doors left, a train right, and a forward barrier.");
            if (door != null) VerifyReceptionTransitVestibule(door, route, failures);
            if (stationDoor != null) VerifyTransitDoorPockets(stationDoor, failures);
            VerifyImportedMetroArt(route, station, failures);
            VerifyMetroExpansion(station, log, failures);
            VerifyRetirementOwners(transit, station, stationDoor, failures);
            VerifyMetroDressing(station, log, failures);
            var props = route.GetComponentsInChildren<Transform>(true)
                .Select(t => t.name).Where(n => n.StartsWith("TR_", StringComparison.Ordinal) && !n.EndsWith("Low", StringComparison.Ordinal))
                .Distinct().Count();
            var lines = state.FindProperty("dialogue");
            var ids = new HashSet<string>();
            for (int i = 0; i < lines.arraySize; i++)
            {
                var line = lines.GetArrayElementAtIndex(i);
                string id = line.FindPropertyRelative("id").stringValue;
                var clip = line.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                float cut = line.FindPropertyRelative("interruptAt").floatValue;
                if (!ids.Add(id) || clip == null || clip.length <= 0f ||
                    (i == 5 && (cut <= 0f || cut >= clip.length)) || (i != 5 && cut != 0f))
                    failures.Add("Transit voice recording or interruption is invalid: " + id);
            }
            if (lines.GetArrayElementAtIndex(lines.arraySize - 1).FindPropertyRelative("text").stringValue != "pekâlâ metroyu nasıl çalışacağız?")
                failures.Add("Transit does not end on the specified last line.");
            log.AppendLine($"  Forgotten Transit: {props} placed original types, {milestones.Length} guidance fixtures and {ids.Count} voiced lines.");
        }

        private static void VerifyRetirementOwners(ForgottenTransit transit, Transform station,
            SecurityAccessDoor stationDoor, List<string> failures)
        {
            var lifecycle = transit.GetComponentInChildren<SectorRetirement>(true);
            var journey = station.GetComponentInChildren<MetroJourney>(true);
            if (lifecycle == null || !lifecycle.enabled || journey == null)
            {
                failures.Add("Missing Metro sector lifecycle or moving train.");
                return;
            }
            using var configuration = new SerializedObject(journey);
            var arrival = Roots("previousArea");
            var departure = Roots("retireAfterDeparture");
            var approach = station.Find("Metro_Rail_Approach_Shell");
            if (stationDoor == null || arrival.Length == 0 ||
                arrival.Any(root => lifecycle.transform.IsChildOf(root) || station.IsChildOf(root) ||
                    stationDoor.transform.IsChildOf(root)) || !arrival.Any(root => root.name == "Transit_Fixed_Entrance_Vestibule") ||
                !arrival.Any(root => root.name == "ChapterII_Service_Corridor") ||
                !Roots("schoolOwners").Any(root => root.name == "Interior_Course_Props"))
                failures.Add("Station arrival needs explicit earlier owners with the portal, lifecycle and station kept alive.");
            if (approach == null || departure.Any(root => approach.IsChildOf(root) || journey.transform.IsChildOf(root)) ||
                !departure.Any(root => root.name == "Left_Service_And_Technical_Sectors"))
                failures.Add("Metro departure release must preserve the rail approach, tunnel and moving train.");

            Transform[] Roots(string property)
            {
                var list = configuration.FindProperty(property);
                return Enumerable.Range(0, list.arraySize)
                    .Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue as GameObject)
                    .OfType<GameObject>().Select(root => root.transform).ToArray();
            }
        }

        private static void VerifyReceptionTransitVestibule(SecurityAccessDoor door, Transform route, List<string> failures)
        {
            Transform portal = door.transform;
            Transform vestibule = portal.Find("Transit_Fixed_Entrance_Vestibule");
            var state = new SerializedObject(door);
            var leaf = state.FindProperty("leaf").objectReferenceValue as Transform;
            var stop = state.FindProperty("openPosition").objectReferenceValue as Transform;
            if (vestibule == null || !vestibule.gameObject.activeSelf || vestibule.IsChildOf(route) ||
                leaf == null || vestibule.IsChildOf(leaf) || stop == null || !Mathf.Approximately(leaf.localPosition.z, stop.localPosition.z))
            {
                failures.Add("Reception passage structure and leaf pocket must be independent of corridor activation.");
                return;
            }

            Bounds leafBounds = Chapter1EnvironmentBuilder.BoundsIn(leaf);
            if (leaf.localPosition.z + leafBounds.min.z < .13f ||
                stop.localPosition.x + leafBounds.max.x > -1.45f ||
                leaf.GetComponentsInChildren<Renderer>(true).Any(renderer =>
                    (GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & StaticEditorFlags.BatchingStatic) != 0))
                failures.Add("Reception door leaf must travel behind the façade and remain eligible for motion.");

            foreach (var pair in new[] { ("Transit_Corridor_Floor", 1), ("Transit_Corridor_Roof", 1),
                ("Transit_Reinforced_Bay_Pier", 2), ("Transit_Concrete_Retaining_Wall", 2), ("Transit_Cross_Brace", 1) })
                if (vestibule.Cast<Transform>().Count(part => part.name == pair.Item1) != pair.Item2)
                    failures.Add("Fixed transit entrance structure missing: " + pair.Item1);
        }

        private static void VerifyTransitDoorPockets(SecurityAccessDoor door, List<string> failures)
        {
            Transform portal = door.transform;
            Transform frame = portal.Find("Ana_Merkez_Fixed_Steel_Frame");
            if (frame == null)
            {
                failures.Add("ANA MERKEZ is missing its fixed steel frame.");
                return;
            }
            var state = new SerializedObject(door);
            foreach (var pair in new[] { (leaf:"leaf",stop:"openPosition"), (leaf:"secondLeaf",stop:"secondStop") })
            {
                var leaf = state.FindProperty(pair.leaf).objectReferenceValue as Transform;
                var stop = state.FindProperty(pair.stop).objectReferenceValue as Transform;
                if (leaf == null || stop == null || leaf.parent != portal || frame.IsChildOf(leaf))
                {
                    failures.Add("ANA MERKEZ leaf travel needs a separate stationary pocket.");
                    continue;
                }
                Bounds mesh = Chapter1EnvironmentBuilder.BoundsIn(leaf);
                var sweep = new Bounds(mesh.center + leaf.localPosition,mesh.size);
                sweep.Encapsulate(mesh.min + stop.localPosition);
                sweep.Encapsulate(mesh.max + stop.localPosition);
                sweep.Expand(-.001f);
                foreach (var collider in frame.GetComponentsInChildren<BoxCollider>(true))
                {
                    Matrix4x4 matrix = portal.worldToLocalMatrix * collider.transform.localToWorldMatrix;
                    Vector3 extent = collider.size * .5f;
                    Vector3 a = matrix.MultiplyVector(Vector3.right*extent.x);
                    Vector3 b = matrix.MultiplyVector(Vector3.up*extent.y);
                    Vector3 c = matrix.MultiplyVector(Vector3.forward*extent.z);
                    Vector3 size = new Vector3(Mathf.Abs(a.x)+Mathf.Abs(b.x)+Mathf.Abs(c.x),
                        Mathf.Abs(a.y)+Mathf.Abs(b.y)+Mathf.Abs(c.y),Mathf.Abs(a.z)+Mathf.Abs(b.z)+Mathf.Abs(c.z))*2f;
                    if (sweep.Intersects(new Bounds(matrix.MultiplyPoint3x4(collider.center),size)))
                        failures.Add("Fixed ANA MERKEZ frame intersects the moving leaf sweep: " + collider.name);
                }
            }
        }

        private static void VerifyMetroExpansion(Transform station, StringBuilder log, List<string> failures)
        {
            var metro = station.GetComponentInChildren<MetroExpansion>(true);
            var narration = station.GetComponentInChildren<MetroDialogue>(true);
            if (metro == null || !metro.IsConfigured || narration == null)
            {
                failures.Add("Metro expansion is not wired into the generated station sector.");
                return;
            }
            var lead = station.GetComponentInChildren<MetroCable>(true);
            var tail = lead == null ? null : new SerializedObject(lead).FindProperty("connector").objectReferenceValue as Transform;
            if (tail == null || tail.name!="XT60_Cable_Exit" || tail.parent==null ||
                tail.parent.GetComponent<MetroInteraction>()==null || Mathf.Abs(tail.localPosition.z+.036f)>.001f)
                failures.Add("Metro lead must originate at the back of the physical XT60 plug.");
            var guides = station.GetComponentsInChildren<MetroGuideLamp>(true);
            if (guides.Length != 6) failures.Add("Expected five portal guides and one boarding fixture.");
            foreach (var guide in guides)
            {
                if (!guide.IsBound) { failures.Add("Missing guide lamp binding: "+guide.name); continue; }
                var spot = guide.GetComponentInChildren<Light>(true);
                float previous = guide.Level;
                foreach (float level in new[] { 0f, .5f, 1f, 0f })
                {
                    guide.SetLevel(level);
                    if (!guide.gameObject.activeSelf || guide.GetComponentsInChildren<Renderer>(true).Length < 2 ||
                        spot == null || spot.enabled != (level > 0f) || (spot.intensity > 0f) != (level > 0f))
                        failures.Add("Invalid housing or light at level "+level+": "+guide.name);
                }
                guide.SetLevel(previous);
            }
            var clips = new SerializedObject(narration).FindProperty("lines");
            var ids = new HashSet<string>();
            for (int i = 0; i < clips.arraySize; i++)
            {
                var line = clips.GetArrayElementAtIndex(i);
                string id = line.FindPropertyRelative("id").stringValue;
                var clip = line.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                if (!ids.Add(id) || clip == null || clip.length <= 0)
                    failures.Add("Missing or duplicated metro voice: " + id);
            }
            if (ids.Count != 51) failures.Add("Expected 51 metro voice assets.");
            if (station.GetComponentsInChildren<HattesTerminal>(true).Count(terminal => terminal.IsMetroTerminal) != 3)
                failures.Add("Metro needs three HATTES computer sessions.");
            var nodes=station.GetComponentsInChildren<Transform>(true);
            foreach (string required in new[] { "Service_Entry_East_Return", "Service_Entry_East_Short", "Control_Observation_West_End",
                "Retractable_Boarding_Threshold", "Metro_Boarding_Locked_Gate" })
                if (!nodes.Any(node => node.name == required))
                    failures.Add("Metro repair geometry missing: "+required);
            var metroTrain=station.Find("Station_Transit_Train");
            if (metroTrain != null)
            {
                var middle=metroTrain.Find("Carriage_02");
                if (middle==null || middle.GetComponentsInChildren<Light>(true).Count(light => light.name=="Train_Cabin_Lamp")<4)
                    failures.Add("Metro moving passenger cabin lights missing.");
            }
            var interactionCount = metro.transform.parent.GetComponentsInChildren<MetroInteraction>(true).Length;
            // Three computer commands plus the six retired route-only physical targets
            // are now exclusively driven by the HATTES sessions.
            if (interactionCount != System.Enum.GetValues(typeof(MetroAction)).Length-9)
                failures.Add("Unexpected Metro physical interaction count: "+interactionCount);
            foreach (var part in nodes.Where(node=>node.name=="ValveBody_Measured_Mount" || node.name=="ValveWheel_Measured_Mount"))
            {
                Bounds measured=Chapter1EnvironmentBuilder.BoundsIn(part);
                float span=Mathf.Max(measured.size.x,Mathf.Max(measured.size.y,measured.size.z));
                if (span<.20f || span>.32f) failures.Add("Hydraulic valve is out of human scale: "+span);
            }
            if (nodes.Count(node=>node.name=="ValveWheel_Measured_Mount")!=1)
                failures.Add("Measured hydraulic wheel is missing.");
            var wheel=nodes.FirstOrDefault(node=>node.name=="Hydraulic_Lock_Handwheel");
            if (wheel==null || wheel.Find("Lock_Wheel_Grip")==null)
                failures.Add("Hydraulic rim grip is missing.");
            else
            {
                var rim=wheel.Find("Lock_Wheel_Grip");
                if (Mathf.Abs(rim.localPosition.magnitude-.101f)>.002f)
                    failures.Add("Hydraulic grip is not on the rim.");
            }
            var pane=nodes.FirstOrDefault(node=>node.name=="Rail_Observation_Glass");
            if (pane==null || pane.GetComponent<Collider>()==null || pane.GetComponent<MeshRenderer>()==null ||
                pane.GetComponent<MeshRenderer>().sharedMaterial.color.a>.09f ||
                pane.GetComponent<MeshRenderer>().shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off)
                failures.Add("Observation glass must be clear, non-shadow-casting and physically solid.");
            if (metroTrain!=null && metroTrain.GetComponentsInChildren<Transform>(true)
                .Any(node=>node.name=="MetroProp_industrial_pipe_lamp"))
                failures.Add("Unexpected industrial desk/guide lamp in passenger carriage.");
            var threshold=nodes.FirstOrDefault(node=>node.name=="Service_Threshold_Floor");
            if (threshold==null || Mathf.Abs(threshold.localScale.x-.265f)>.005f)
                failures.Add("Service entry threshold must span only the floor gap.");
            try
            {
                DeveloperTestSession.Begin();
                MetroProgress.PrepareTest(MetroStage.EnergyRoom);
                var state = new MetroProgress();
                state.Restore();
                if (state.Stage != MetroStage.EnergyRoom || state.Advance(MetroStage.MetroPowered) ||
                    !state.Advance(MetroStage.EnergyRoom) || state.Advance(MetroStage.EnergyRoom))
                    failures.Add("Metro progress accepted an out-of-order or repeated milestone.");
                state.Restore();
                if (state.Stage != MetroStage.CableConnected)
                    failures.Add("Metro state does not restore the latest milestone.");
                MetroProgress.PrepareTest(MetroStage.Incident);
                state.Restore();
                if (state.Stage != MetroStage.Boarding)
                    failures.Add("A journey checkpoint must restore before departure.");
            }
            finally { DeveloperTestSession.End(); }
            log.AppendLine($"  Metro Expansion: {ids.Count} local voices and {interactionCount} authored interactions.");
        }

        private static void VerifyMetroDressing(Transform station, StringBuilder log, List<string> failures)
        {
            const string path = "Assets/Environment/External/MetroDressing/";
            var models = new HashSet<string>(StringComparer.Ordinal);
            foreach (var filter in station.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                string source = AssetDatabase.GetAssetPath(filter.sharedMesh);
                if (!source.StartsWith(path, StringComparison.Ordinal)) continue;
                models.Add(source);
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null || renderer.sharedMaterials.Length == 0 ||
                    renderer.sharedMaterials.Any(material => material == null || material.mainTexture == null))
                    failures.Add("Metro dressing material is missing from " + filter.name);
            }
            // Four intentionally retired decorations: circuit board, upright hammer, cleaner and broom.
            if (models.Count != 32)
                failures.Add($"Metro dressing expects 32 distinct placed source models; found {models.Count}.");
            if (station.GetComponentsInChildren<Transform>(true).Any(node =>
                node.name=="MetroProp_cross_pein_hammer" || node.name=="MetroProp_circuit_board" ||
                node.name=="MetroProp_multi_cleaner_5_litre" || node.name=="MetroProp_plastic_broom"))
                failures.Add("Retired distribution/service decorations must not be placed again.");
            log.AppendLine($"  Metro dressing: {models.Count} distinct imported FBX models placed.");
        }

        private static void VerifyImportedMetroArt(Transform route, Transform station, List<string> failures)
        {
            if (Mathf.Abs(station.localPosition.z - ForgottenTransit.CorridorLength) > .01f ||
                route.Cast<Transform>().Count(part => part.name == "Transit_Corridor_Floor") != 11)
                failures.Add("The extended guidance corridor must have twelve connected 10 m bays.");
            var imports = route.GetComponentsInChildren<Transform>(true)
                .Where(part => part.name.StartsWith("MetroProp_", StringComparison.Ordinal)).ToArray();
            if (imports.Select(part => part.name).Distinct().Count() < 24 ||
                imports.Any(part => !part.GetComponentsInChildren<MeshRenderer>(true).Any(renderer =>
                    renderer.sharedMaterials.Any(material => material != null && material.mainTexture != null))))
                failures.Add("The cleaned metro must contain 24 distinct placed exterior catalog models with imported textures.");

            var train = station.Find("Station_Transit_Train");
            if (train == null) return; // Reported by the parent verification.
            var cars = train.Cast<Transform>().Where(part => part.name.StartsWith("Carriage_", StringComparison.Ordinal)).ToArray();
            if (cars.Length != 3 || train.Find("RailMovementMount") == null ||
                train.GetComponentsInChildren<Transform>(true).Any(part => part.gameObject.isStatic))
                failures.Add("The replacement train needs three move-ready carriage roots with no static batching.");
            foreach (var car in cars)
            {
                var parts = car.GetComponentsInChildren<Transform>(true);
                var doors = parts.FirstOrDefault(part => part.name == "DoorAssemblies");
                Bounds envelope = Chapter1EnvironmentBuilder.BoundsIn(car);
                if (doors == null || doors.childCount != 16 ||
                    doors.Cast<Transform>().Any(leaf => leaf.GetComponent<BoxCollider>() == null ||
                        leaf.Find("FutureSlidingStop") == null || leaf.Find("FutureThresholdAnchor") == null) ||
                    envelope.size.x < 2.8f || envelope.size.x > 3.15f ||
                    envelope.size.z < 18f || envelope.size.z > 20f ||
                    !parts.Any(part => part.name == "PassengerInterior") ||
                    !parts.Any(part => part.name == "RunningGear") ||
                    car.Find("InteriorFloorCollider")?.GetComponent<BoxCollider>() == null ||
                    car.Find("PassengerReferenceFrame") == null || car.GetComponent<LODGroup>()?.lodCount != 2)
                    failures.Add("A metro carriage is missing its modular doors, running gear, cabin floor or mobile LOD: " + car.name);
            }
        }

        private static void VerifyCinematicCapture(StringBuilder log, List<string> failures)
        {
            if (!DeveloperTestSession.MenuEnabled) return;
            var root = new GameObject("CI capture camera");
            float oldScale = Time.timeScale, oldStep = Time.fixedDeltaTime;
            bool oldPause = AudioListener.pause;
            try
            {
                var camera = root.AddComponent<Camera>();
                camera.fieldOfView = 61f;
                var capture = root.AddComponent<DeveloperCaptureCamera>();
                var start = new DeveloperCaptureCamera.Shot(Vector3.left,Quaternion.identity,30f);
                var end = new DeveloperCaptureCamera.Shot(Vector3.right,Quaternion.Euler(0f,90f,0f),90f);
                var midpoint = DeveloperCaptureCamera.Sample(start,end,.5f);
                if (midpoint.pose.position.sqrMagnitude > .001f || Mathf.Abs(midpoint.fov-60f) > .01f)
                    failures.Add("Cinematic route interpolation changed the authored midpoint.");

                for (int repeat = 0; repeat < 2; repeat++)
                {
                    if (!capture.Begin(camera,root.transform))
                    {
                        failures.Add("Cinematic capture did not open or re-open safely.");
                        break;
                    }
                    capture.SetSceneRate(0f);
                    capture.Play(start,end,2f);
                    capture.Advance(Vector3.zero,Vector2.zero,0f,2f);
                    if (capture.PathPlaying || capture.Current.pose.position != end.pose.position ||
                        capture.Current.fov != end.fov || Time.timeScale != 0f)
                        failures.Add("Cinematic routes should finish at the saved frame while world time is frozen.");
                    capture.SetSceneRate(.25f);
                    capture.SetFov(120f);
                    capture.Advance(Vector3.forward,Vector2.zero,3f,.1f);
                    if (capture.Current.fov != 100f || Time.timeScale != .25f ||
                        capture.Current.pose.position == end.pose.position || camera.fieldOfView != 61f)
                        failures.Add("Cinematic free camera should clamp its lens and leave the gameplay camera state intact.");
                    capture.End();
                    if (DeveloperCaptureCamera.Active)
                        failures.Add("Cinematic capture did not release gameplay input.");
                    if (!Mathf.Approximately(Time.timeScale, oldScale))
                        failures.Add($"Cinematic time scale was {Time.timeScale:R} after exit, expected {oldScale:R}.");
                    if (!Mathf.Approximately(Time.fixedDeltaTime, oldStep))
                        failures.Add($"Cinematic capture changed the physics step from {oldStep:R} to {Time.fixedDeltaTime:R}.");
                    if (AudioListener.pause != oldPause)
                        failures.Add($"Cinematic audio pause was {AudioListener.pause} after exit, expected {oldPause}.");
                    if (!Mathf.Approximately(camera.fieldOfView, 61f))
                        failures.Add($"Gameplay field of view was {camera.fieldOfView:R} after cinematic exit, expected 61.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                Time.timeScale = oldScale;
                AudioListener.pause = oldPause;
            }
            log.AppendLine("  Cinematic studio: frame interpolation, frozen path playback, free-flight and repeated session restore.");
        }

        private static void VerifyMatenFirstContact(StringBuilder log, List<string> failures)
        {
            var contact = UnityEngine.Object.FindAnyObjectByType<MatenFirstContact>(FindObjectsInactive.Include);
            if (contact == null || !contact.IsConfigured)
            {
                failures.Add("MATEN First Contact is incomplete.");
                return;
            }
            var serialized = new SerializedObject(contact);
            var lines = serialized.FindProperty("lines");
            var ids = new HashSet<string>();
            for (int i = 0; i < lines.arraySize; i++)
            {
                var line = lines.GetArrayElementAtIndex(i);
                var id = line.FindPropertyRelative("id").stringValue;
                var clip = line.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                var pages = line.FindPropertyRelative("pages");
                var ends = line.FindPropertyRelative("pageEnds");
                if (!ids.Add(id) || clip == null || clip.length <= 0f || pages.arraySize == 0 || ends.arraySize != pages.arraySize)
                    failures.Add("Missing or invalid MATEN voice, cue times or ID: " + id);
                float previous = 0f;
                for (int j = 0; j < ends.arraySize; j++)
                {
                    float end = ends.GetArrayElementAtIndex(j).floatValue;
                    if (end <= previous || end > 1f) failures.Add("Invalid MATEN subtitle order: " + id);
                    previous = end;
                }
                if (Mathf.Abs(previous - 1f) > .0001f) failures.Add("MATEN subtitles must end with the recording: " + id);
            }
            string last = lines.GetArrayElementAtIndex(lines.arraySize - 1).FindPropertyRelative("text").stringValue;
            var beam = serialized.FindProperty("greenLight").objectReferenceValue as Light;
            var optics = serialized.FindProperty("optics").objectReferenceValue as Transform;
            var stand = serialized.FindProperty("spot").objectReferenceValue as Transform;
            if (last != "ışık? derken?" || MatenFirstContact.ScanDuration != 7f)
                failures.Add("MATEN dialogue endpoint or scan duration is incorrect.");
            if (beam == null || optics == null || stand == null || !beam.transform.IsChildOf(optics) ||
                beam.enabled || beam.type != LightType.Spot || Vector3.Dot(beam.transform.forward, Vector3.down) < .99f ||
                Vector3.ProjectOnPlane(beam.transform.position - stand.position, Vector3.up).sqrMagnitude > .01f)
                failures.Add("MATEN scan spot must begin off and align with the floor target from the optical housing.");
            var speakers = serialized.FindProperty("speakers");
            for (int i = 0; i < speakers.arraySize; i++)
            {
                var speaker = speakers.GetArrayElementAtIndex(i).objectReferenceValue as AudioSource;
                if (speaker == null || speaker.spatialBlend < .95f || speaker.transform.parent == null ||
                    speaker.transform.parent.GetComponentInChildren<MeshRenderer>() == null)
                    failures.Add("MATEN dialogue needs a spatial source physically mounted to a speaker model.");
            }
            log.AppendLine($"  MATEN First Contact: {ids.Count} voice clips, physical scanner and two facility speakers.");
        }

        private static void VerifyMatenActivation(StringBuilder log, List<string> failures)
        {
            var process = new MatenActivation();
            if (!MatenActivation.IsCorrect("4828") || MatenActivation.IsCorrect("4827") ||
                MatenActivation.IsCorrect("482") || MatenActivation.IsCorrect("48280") || process.Tick(100f))
                failures.Add("MATEN password verification or locked initial state is invalid.");
            process.Restore(MatenActivation.Phase.Loading);
            process.Tick(7.99f);
            if (process.Percentage >= 70 || !process.Tick(.02f) ||
                process.Current != MatenActivation.Phase.Locked || process.Percentage != 70 ||
                process.Tick(0f) || process.Tick(3.99f) || process.Percentage != 70)
                failures.Add("MATEN must stop at exactly 70% and wait for the automatic correction.");
            if (!process.Tick(.02f) || process.Current != MatenActivation.Phase.Corrected || process.Percentage != 70 ||
                !process.Tick(1.61f) || process.Current != MatenActivation.Phase.Resuming ||
                !process.Tick(4.01f) || process.Percentage != 100 || process.Tick(30f))
                failures.Add("MATEN automatic recovery must reach exactly 100% once.");
            var lighting = UnityEngine.Object.FindAnyObjectByType<MatenLighting>(FindObjectsInactive.Include);
            if (lighting == null)
            {
                failures.Add("MATEN lighting integration is missing.");
                return;
            }
            var circuits = new SerializedObject(lighting).FindProperty("circuits");
            var fixtures = new List<(Light lamp, float baseline)>();
            var seen = new HashSet<Light>();
            for (int i = 0; i < circuits.arraySize; i++)
            {
                var circuit = circuits.GetArrayElementAtIndex(i);
                var lamps = circuit.FindPropertyRelative("Lamps");
                var baseline = circuit.FindPropertyRelative("Baseline");
                if (lamps.arraySize == 0 || lamps.arraySize != baseline.arraySize)
                    failures.Add("MATEN has an incomplete practical lighting circuit.");
                for (int j = 0; j < Mathf.Min(lamps.arraySize, baseline.arraySize); j++)
                {
                    var lamp = lamps.GetArrayElementAtIndex(j).objectReferenceValue as Light;
                    if (lamp == null || !seen.Add(lamp) || IsInside(lamp.transform, "Freight_Cabin") ||
                        IsInside(lamp.transform, "Chapter2_Dragging_Corridor"))
                        failures.Add("MATEN includes an invalid, repeated, or protected fixture.");
                    else fixtures.Add((lamp, baseline.GetArrayElementAtIndex(j).floatValue));
                }
            }
            if (fixtures.Count == 0) failures.Add("MATEN has no authored fixture output.");
            if (DeveloperTestSession.MenuEnabled)
            {
                DeveloperTestSession.Begin();
                try
                {
                    HattesProgress.Commit(HattesProgress.Started);
                    HattesProgress.Commit(MatenActivation.Lighting);
                    lighting.Refresh();
                    lighting.Refresh();
                    if (fixtures.Any(entry => Mathf.Abs(entry.lamp.intensity - entry.baseline * 1.8f) > .0001f))
                        failures.Add("MATEN lighting does not retain a single 1.8× gain on repeated refresh.");
                }
                finally { DeveloperTestSession.End(); }
            }
            log.AppendLine($"  MATEN activation timeline and {fixtures.Count} unique lamp bindings validated.");

            bool IsInside(Transform current, string area)
            {
                for (; current != null; current = current.parent)
                    if (current.name == area) return true;
                return false;
            }
        }

        private static void VerifyDestinationSafety(List<string> failures)
        {
            var floor = new GameObject("Destination Test Sector");
            var wall = new GameObject("Destination Test Obstruction");
            var actor = new GameObject("Destination Test Character");
            var anchor = new GameObject("Destination Test Anchor");
            try
            {
                var origin = new Vector3(1640f, -430f, 620f);
                floor.transform.position = origin - Vector3.up * .1f;
                floor.AddComponent<BoxCollider>().size = new Vector3(3f,.2f,3f);
                anchor.transform.position = origin + Vector3.up * .025f;
                var destination = anchor.AddComponent<DeveloperDestination>();
                destination.Configure(0, "Deneme", floor);
                var capsule = actor.AddComponent<CharacterController>();
                floor.SetActive(false);
                Physics.SyncTransforms();
                if (destination.TryGetSafePosition(capsule, out _))
                    failures.Add("An unloaded developer sector supplied an invalid destination.");
                floor.SetActive(true);
                Physics.SyncTransforms();
                if (!destination.TryGetSafePosition(capsule, out _))
                    failures.Add("An activated developer sector with clear floor could not be used.");
                wall.transform.position = origin + Vector3.up;
                wall.AddComponent<BoxCollider>().size = new Vector3(3f,2f,3f);
                Physics.SyncTransforms();
                if (destination.TryGetSafePosition(capsule, out _))
                    failures.Add("Developer teleport accepted a blocked standing capsule.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(anchor);
                UnityEngine.Object.DestroyImmediate(actor);
                UnityEngine.Object.DestroyImmediate(wall);
                UnityEngine.Object.DestroyImmediate(floor);
            }
        }

        private static void VerifyDeveloperConfiguration(StringBuilder log, List<string> failures)
        {
            var anchors = UnityEngine.Object.FindObjectsByType<DeveloperDestination>(FindObjectsInactive.Include);
            if (DeveloperTestSession.MenuEnabled && (anchors.Length != 40 ||
                !anchors.Select(a => a.Stage).OrderBy(stage => stage).SequenceEqual(Enumerable.Range(0, 40)) ||
                anchors.Any(a => a.Sector == null)))
                failures.Add("Expected 40 developer destinations with explicit sector references.");
            if (DeveloperTestSession.MenuEnabled &&
                anchors.FirstOrDefault(a => a.Stage == 7)?.Sector?.name != "ChapterII_Service_Corridor")
                failures.Add("The developer service corridor destination must bind to the actual corridor sector.");
            VerifyDestinationSafety(failures);
            var sockets = UnityEngine.Object.FindObjectsByType<FestekSocketInteractable>(FindObjectsInactive.Include);
            if (sockets.Length != 22) failures.Add("Expected twenty-two authored Feştek sockets.");
            var keep = UnityEngine.Object.FindObjectsByType<FestekDockEndpoint>(FindObjectsInactive.Include)
                .Where(endpoint => endpoint.RetainsDevice).Select(endpoint => endpoint.name).ToArray();
            string[] expectRetention = { "Workbench_Feştek_Dock", "Hattes_Upgrade_Dock", "Metro_Feştek_Şarj_Yuvası", "Metro_Charged_Festek_Transfer" };
            if (!new HashSet<string>(keep).SetEquals(expectRetention))
                failures.Add("Only the upgrade, charging and power transfer docks may retain Feştek after use.");
            foreach (var socket in sockets)
            {
                VerifySocketAxis(socket, failures);
                if (socket.GetComponent<InteractionTarget>()?.HandTarget != socket.SocketMouth)
                    failures.Add(socket.name + " approaches the seat instead of the shared socket mouth.");
            }
            VerifyConcealedSocketWashes(sockets, failures);
            log.AppendLine($"[Interaction] {anchors.Length} authoring destinations, {sockets.Length} measured sockets.");
        }

        private static void VerifyConcealedSocketWashes(FestekSocketInteractable[] sockets, List<string> failures)
        {
            foreach (var socket in sockets)
            {
                var lights = socket.GetComponentsInChildren<Light>(true);
                var mouth = socket.SocketMouth;
                if (lights.Length != 1 || mouth == null)
                {
                    failures.Add($"{socket.name} requires exactly one concealed socket light.");
                    continue;
                }

                var light = lights[0];
                Vector3 offset = light.transform.position - mouth.position;
                if (light.name != Chapter1EnvironmentBuilder.SocketWashName || light.transform.parent != mouth ||
                    light.type != LightType.Spot || light.renderMode != LightRenderMode.Auto ||
                    light.shadows != LightShadows.None || light.lightmapBakeType != LightmapBakeType.Realtime ||
                    Mathf.Abs(light.intensity - Chapter1EnvironmentBuilder.SocketWashIntensity) > .001f ||
                    Mathf.Abs(light.range - Chapter1EnvironmentBuilder.SocketWashRange) > .001f ||
                    offset.sqrMagnitude > .04f || Vector3.Dot(offset, mouth.forward) >= 0f ||
                    Vector3.Dot(light.transform.forward, mouth.forward) <= 0f ||
                    Vector3.Dot(light.transform.forward, mouth.up) >= 0f ||
                    light.GetComponentInChildren<Renderer>(true) != null)
                    failures.Add($"{socket.name} has an incorrectly mounted or visible socket light.");
            }

            if (UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Any(node => node.name == "Socket_Task_Lamp" || node.name == "Socket_Task_Practical"))
                failures.Add("An obsolete socket lamp assembly or its practical light remains in the scene.");
        }

        private static void VerifyContactObstruction(StringBuilder log, List<string> failures)
        {
            var actor = new GameObject("Verification_Player_Colliders");
            var target = new GameObject("Verification_Socket_Housing");
            var backing = new GameObject("Verification_Socket_Associated_Cover");
            var wall = new GameObject("Verification_Solid_Wall");
            var door = new GameObject("Verification_Closed_Door");
            var profile = target.AddComponent<InteractionTarget>();
            profile.ConfigureContactHousing(backing.transform);
            var sceneOrigin = new Vector3(950f,-400f,950f);
            actor.transform.position = sceneOrigin;
            target.transform.position = sceneOrigin + Vector3.forward * .54f;
            var held = new GameObject("Verification_Held_Festek");
            held.transform.SetParent(actor.transform,false);
            try
            {
                Box(actor, new Vector3(0f,1.3f,.14f), false);
                Box(held, new Vector3(0f,1.3f,.23f), false);
                Box(target, new Vector3(0f,1.3f,-.06f), false);
                backing.transform.position = sceneOrigin;
                Box(backing, new Vector3(0f,1.3f,.36f), false);
                wall.transform.position = door.transform.position = sceneOrigin;
                var wallBox = Box(wall, new Vector3(0f,1.3f,.39f), true);
                var doorBox = Box(door, new Vector3(0f,1.3f,.42f), false);
                doorBox.enabled = false;
                Vector3 eye = sceneOrigin + Vector3.up * 1.3f;
                Vector3 grip = eye + Vector3.forward * .54f;
                Physics.SyncTransforms();
                if (!Clear(out _)) failures.Add("The own housing, player, held Feştek or trigger falsely blocked insertion.");
                wallBox.isTrigger = false;
                Physics.SyncTransforms();
                if (Clear(out var obstacle) || obstacle != wallBox) failures.Add("A solid wall did not block insertion.");
                wallBox.enabled = false;
                doorBox.enabled = true;
                Physics.SyncTransforms();
                if (Clear(out obstacle) || obstacle != doorBox) failures.Add("A closed door did not block insertion.");
                if (InteractionApproach.WithinContact(new Vector3(.62f, .8f, 0f), .60f, false) ||
                    InteractionApproach.WithinContact(new Vector3(0f, .64f, 0f), .63f, true))
                    failures.Add("Contact verification accepted an out-of-range or too-high stand.");
                log.AppendLine("[Interaction] Own collision, unrelated wall, closed door and reach bounds checked.");

                bool Clear(out Collider obstruction) => InteractionApproach.ClearTargetLine(eye, grip,
                    actor.transform, target.transform, profile, out obstruction);
            }
            finally
            {
                foreach (var probe in new[] { actor, target, backing, wall, door })
                    UnityEngine.Object.DestroyImmediate(probe);
            }

            BoxCollider Box(GameObject owner, Vector3 center, bool trigger)
            {
                var box = owner.AddComponent<BoxCollider>();
                box.center = center;
                box.size = new Vector3(.12f,.42f,.046f);
                box.isTrigger = trigger;
                return box;
            }
        }

        private static void VerifySocketAxis(FestekSocketInteractable socket, List<string> failures)
        {
            var mouth = socket.SocketMouth;
            var seat = socket.InsertionAnchor;
            if (mouth == null || seat == null)
            {
                failures.Add($"Socket {socket.name} needs a measured mouth and rotation pivot.");
                return;
            }

            Vector3 axis = seat.forward;
            Vector3 separation = seat.position - mouth.position;
            if (Vector3.ProjectOnPlane(separation, axis).sqrMagnitude > 0.000001f ||
                Mathf.Abs(Vector3.Dot(separation, axis)) > 0.10f || Vector3.Angle(mouth.forward, axis) > 0.2f)
                failures.Add($"Socket {socket.name} has a non-coaxial mouth and pivot.");
        }

        private static void VerifyHeroGeometry(GameObject sedan, AbandonedTelevisionController television,
            StringBuilder log, List<string> failures)
        {
            int before = failures.Count;
            var sets = UnityEngine.Object.FindObjectsByType<AbandonedTelevisionController>(FindObjectsInactive.Include);
            var cabinet = GameObject.Find("PuzzleRight_TVCabinet");
            if (sets.Length != 1 || cabinet == null || television.transform.position.z < 7.5f ||
                television.transform.position.z > 10f)
                failures.Add("The scene must contain a single CRT in the lounge.");

            Bounds tv = Chapter1EnvironmentBuilder.BoundsIn(television.transform);
            Vector3 tvMeters = Vector3.Scale(tv.size, television.transform.lossyScale);
            if (tvMeters.x < 0.38f || tvMeters.x > 0.57f || tvMeters.y < 0.39f || tvMeters.y > 0.59f ||
                tvMeters.z < 0.30f || tvMeters.z > 0.50f || tv.center.magnitude > 0.38f)
                failures.Add($"CRT imported bounds are outside the real-world cabinet size: {tvMeters}.");
            if (cabinet != null)
            {
                var stand = Chapter1EnvironmentBuilder.BoundsIn(cabinet.transform);
                float screenBottom = television.transform.TransformPoint(tv.center.x, tv.min.y, tv.center.z).y;
                if (Mathf.Abs(screenBottom - cabinet.transform.TransformPoint(stand.center.x, stand.max.y, stand.center.z).y) > 0.03f)
                    failures.Add("CRT is floating above or intersecting the cabinet.");
            }

            if (sedan == null || GameObject.Find("Courtyard_ArrivedCar") != null)
                failures.Add("The replacement sedan or removal of the placeholder could not be verified.");
            else
            {
                var car = Chapter1EnvironmentBuilder.BoundsIn(sedan.transform);
                if (car.size.z < 4.65f || car.size.z > 5.03f || car.size.x < 1.85f || car.size.x > 2.30f ||
                    car.size.y < 1.37f || car.size.y > 1.69f || Mathf.Abs(car.min.y) > 0.02f ||
                    Vector3.Distance(sedan.transform.position, Chapter1EnvironmentBuilder.OpeningSedan) > 0.03f)
                    failures.Add($"Sedan outside verified size, ground contact or spawn location: {car.size}, min y {car.min.y:F3}.");
                if (!sedan.GetComponentsInChildren<Renderer>().Any(renderer => renderer.name == "Sedan_rubber"))
                    failures.Add("The replacement sedan is missing its tire mesh.");
                var painted = sedan.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.name == "Sedan_paint");
                if (painted == null || painted.sharedMaterials.Length < 2 ||
                    !painted.sharedMaterials.Any(m => m != null && m.name.Contains("Refinish_paint") && m.color.maxColorComponent < .1f))
                    failures.Add("The sedan's neutral black painted submesh is missing.");
                foreach (var renderer in sedan.GetComponentsInChildren<MeshRenderer>())
                {
                    Mesh mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                    if (mesh != null && (renderer.sharedMaterials.Length != mesh.subMeshCount ||
                        renderer.sharedMaterials.Any(m => m == null || m.shader == null || m.shader.name != "Standard")))
                        failures.Add($"Sedan submesh material assignment incomplete for {renderer.name}.");
                }
            }

            if (before == failures.Count)
                log.AppendLine($"  Scale regression check: one lounge CRT {tvMeters} m and grounded replacement sedan at the original spawn.");
        }

        private static void VerifyRainyOpening(GameObject player, StringBuilder log, List<string> failures)
        {
            var exterior = GameObject.Find("Exterior_Courtyard_Props");
            var entrance = GameObject.Find("SchoolEntrance_Doorway");
            var asphalt = GameObject.Find("Courtyard_AsphaltGround")?.GetComponent<MeshRenderer>();
            var rain = GameObject.Find("Courtyard_Light_Rain")?.GetComponent<ParticleSystem>();
            var recording = GameObject.Find("Ambience_Rain_On_Pavement")?.GetComponent<AudioSource>();
            if (exterior == null || entrance == null || player == null)
            {
                failures.Add("Opening courtyard, player or original entrance is missing.");
                return;
            }
            Vector3 towardDoor = (entrance.transform.position - player.transform.position);
            towardDoor.y = 0f;
            if (Vector3.Dot(player.transform.forward,towardDoor.normalized) < .999f ||
                Vector3.Distance(player.transform.position,Chapter1EnvironmentBuilder.OpeningSpawn) > .03f)
                failures.Add("The opening spawn must be on the entrance's center axis.");
            var surface = asphalt != null ? asphalt.sharedMaterial : null;
            if (surface == null || surface.shader == null || surface.shader.name != "TheLastBell/Opening Wet Asphalt" ||
                surface.GetTexture("_Roughness") == null || exterior.GetComponent<OpeningWetReflection>() == null)
                failures.Add("The sourced wet asphalt, weather mask or local reflection receiver is missing.");
            if (rain == null || rain.main.maxParticles > 620 || recording == null ||
                recording.clip == null || recording.clip.name != "Amb_RainOnPavement_CC0" || !recording.loop)
                failures.Add("Opening rain needs a bounded particle system and the licensed loop.");
            var windows = exterior.transform.Cast<Transform>()
                .Where(node => node.name == "Opening_Broken_Window" || node.name == "Opening_Intact_Window").ToArray();
            if (windows.Count(node => node.name == "Opening_Broken_Window") != 4 || windows.Length != 6 ||
                windows.Count(node => node.position.x > entrance.transform.position.x) != 3)
                failures.Add("The symmetrical facade requires six sourced window modules, four with broken panes.");
            var facade = GameObject.Find("School_FrontFacade_L")?.GetComponent<Renderer>()?.sharedMaterial;
            if (facade == null || facade.shader.name != "TheLastBell/Opening Mossed Plaster" ||
                facade.GetTexture("_MossColor") == null || facade.GetTexture("_MossNormal") == null ||
                facade.GetTexture("_MossRoughness") == null || facade.GetTexture("_MossOcclusion") == null)
                failures.Add("The facade must use the sourced moss PBR maps.");
            var accents = exterior.transform.Cast<Transform>().ToArray();
            var pipes = accents.Where(node => node.name == "Opening_Rainwater_Pipe").ToArray();
            if (pipes.Length != 2 || pipes.Any(node => node.GetComponentsInChildren<MeshRenderer>().Length < 5) ||
                Mathf.Sign(pipes[0].localPosition.x) == Mathf.Sign(pipes[1].localPosition.x))
                failures.Add("The facade needs two sourced rainwater assemblies with fittings and opposite wall anchors.");
            var vines = accents.Where(node => node.name == "Opening_Climbing_Ivy").ToArray();
            var grass = accents.Where(node => node.name == "Opening_Grass_Tuft").ToArray();
            if (vines.Length != 12 || vines.Any(node => node.GetComponent<LODGroup>()?.lodCount != 3) ||
                grass.Length != 34 || grass.Any(node => node.GetComponentInChildren<Collider>() != null))
                failures.Add("The courtyard needs the staged ivy models and grounded ornamental grass without collision.");
            var edgeProps = accents.Where(node => node.name.StartsWith("Opening_Edge_",StringComparison.Ordinal)).ToArray();
            if (edgeProps.Length != 3 || edgeProps.Any(node => node.GetComponent<BoxCollider>() == null) ||
                edgeProps.Any(node => Mathf.Abs(node.localPosition.x) < 7f))
                failures.Add("The three grounded courtyard props must stay outside the main approach.");
            float priorEnd = float.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                var slab = GameObject.Find("Path_Cobble_"+i)?.GetComponent<BoxCollider>();
                if (slab == null || Mathf.Abs(slab.bounds.center.x-entrance.transform.position.x) > .02f ||
                    slab.bounds.min.z <= priorEnd || slab.bounds.max.y > .045f)
                    failures.Add("The opening path must consist of four centered, low-profile slabs ordered toward the door.");
                if (slab != null) priorEnd = slab.bounds.max.z;
            }
            var propRoot = exterior.transform.Find("Opening_Sourced_Exterior_Props");
            var labels = propRoot == null ? Array.Empty<string>() : propRoot.Cast<Transform>()
                .Where(prop => prop.GetComponentInChildren<MeshFilter>() != null).Select(prop => prop.name).Distinct().ToArray();
            var vegetation = exterior.transform.Find("Opening_Perimeter_Growth");
            if (labels.Length < 20 || vegetation == null || vegetation.childCount < 75)
                failures.Add($"The exterior requires at least 20 sourced prop types and modeled growth clusters (found {labels.Length}).");
            VerifyCourtyardBoundary(exterior.transform,failures);
            log.AppendLine($"  Rainy opening: {labels.Length} exterior prop types, opaque perimeter, centered route and bounded reflections.");
        }

        private static void VerifyCourtyardBoundary(Transform exterior, List<string> failures)
        {
            var perimeter = exterior.Find("Opening_Opaque_Perimeter");
            if (perimeter == null || perimeter.GetComponentsInChildren<BoxCollider>().Length != 6)
            {
                failures.Add("The courtyard needs two side boundaries, two split rear boundaries, and two moving gate colliders.");
                return;
            }
            int layer = LayerMask.GetMask(OpeningWetReflection.ReflectableLayer);
            if (layer == 0 || perimeter.GetComponentsInChildren<MeshRenderer>().Length < 80 ||
                perimeter.GetComponentsInChildren<MeshRenderer>().Any(renderer =>
                    renderer.sharedMaterial == null || renderer.sharedMaterial.renderQueue >= (int)RenderQueue.Transparent))
                failures.Add("The courtyard perimeter requires opaque imported panels and a closed rear gate.");
            Physics.SyncTransforms();
            for (int side = -1; side <= 1; side += 2)
            foreach (float z in new[] {-1f,-8f,-15f,-22f})
                if (!Physics.RaycastAll(new Vector3(12f*side,2.65f,z),Vector3.right*side,4f)
                    .Any(hit => hit.collider.transform.IsChildOf(perimeter)))
                    failures.Add($"Missing courtyard side collision at {side}, {z}.");
            foreach (float x in new[] {-13.6f,-4f,0f,4f,13.6f})
                if (!Physics.RaycastAll(new Vector3(x,2.65f,-23f),Vector3.back,3f)
                    .Any(hit => hit.collider.transform.IsChildOf(perimeter)))
                    failures.Add($"Missing courtyard rear collision at {x}.");
            var arrivalActor=UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
            if(!AcademyArrivalDirector.CanBind(arrivalActor) ||
                !UnityEngine.Object.FindFirstObjectByType<SeamlessIntroManager>())
                failures.Add("Academy entry missing active intro, player, camera, interactor or child animator rig.");
            var arrival=exterior.Find("Academy_Arrival");
            var director=arrival!=null?arrival.GetComponent<AcademyArrivalDirector>():null;
            if(director==null || !director.IsConfigured)
            {
                failures.Add("Missing playable academy arrival or cable bindings.");
                return;
            }
            var glyphs=arrival.Cast<Transform>().Where(t=>t.name.StartsWith("Mounted_Glyph_",StringComparison.Ordinal)).ToArray();
            if(glyphs.Length!=11 || glyphs.Any(t=>t.GetComponent<MeshFilter>()?.sharedMesh==null ||
                t.GetComponent<MeshRenderer>().bounds.size.y<1.70f))
                failures.Add("Academy portal needs eleven visible, human-height independent beveled letters.");
            foreach(string letter in new[]{"U","İ"})
            {
                var fallen=arrival.Find("Fallen_"+letter);
                if(fallen==null || fallen.GetComponent<MeshFilter>()?.sharedMesh==null ||
                    Mathf.Abs(fallen.GetComponent<MeshRenderer>().bounds.min.y-.013f)>.03f)
                    failures.Add("Fallen "+letter+" is absent or not grounded on the approach.");
            }
            var road=arrival.Find("Academy_Approach_Road")?.GetComponent<BoxCollider>();
            foreach(float z in new[]{-26f,-34f,-41f,-47f})
                if(road==null || !Physics.RaycastAll(new Vector3(0,1,z),Vector3.down,2).Any(hit=>hit.collider==road))
                    failures.Add("Missing solid academy approach floor at "+z);
            var left=perimeter.Find("Academy_Gate_Leaf_L"); var right=perimeter.Find("Academy_Gate_Leaf_R");
            if(left==null || right==null) { failures.Add("Academy sliding leaves are missing."); return; }
            var l=left.localPosition; var r=right.localPosition;
            try
            {
                left.localPosition=l-Vector3.right*4.4f; right.localPosition=r+Vector3.right*4.4f;
                Physics.SyncTransforms();
                foreach(float x in new[]{-3.4f,0f,3.4f})
                    if(Physics.RaycastAll(new Vector3(x,1.25f,-27f),Vector3.forward,4f)
                        .Any(hit=>hit.collider.transform.IsChildOf(perimeter)))
                        failures.Add("Academy open gate has an invisible blocker at "+x);
            }
            finally { left.localPosition=l; right.localPosition=r; Physics.SyncTransforms(); }

        }

        private static void VerifyEntranceAndPresentation(GameObject player, ChapterObjectiveManager objective,
            Canvas canvas, Camera screenshot, StringBuilder log, List<string> failures)
        {
            var entrance = GameObject.Find("SchoolEntrance_Doorway")?.GetComponent<DoorInteractable>();
            var actor = player != null ? player.GetComponent<CharacterController>() : null;
            var interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
            var camera = player != null ? player.GetComponentInChildren<Camera>(true) : null;
            var mobile = UnityEngine.Object.FindAnyObjectByType<MobileControlsUI>(FindObjectsInactive.Include);
            var uiEvent = UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
            var left = entrance != null ? entrance.transform.Find("Hinge_Unity_L") : null;
            var right = entrance != null ? entrance.transform.Find("Hinge_Unity_R") : null;
            if (entrance == null || actor == null || interactor == null || camera == null || mobile == null ||
                uiEvent == null || canvas == null)
            {
                failures.Add("Entrance validation requires the player, main entrance, mobile input and scene UI.");
                return;
            }
            if (left == null || right == null || left.GetComponentInChildren<MeshRenderer>() == null ||
                right.GetComponentInChildren<MeshRenderer>() == null)
            {
                failures.Add("The main entrance is missing a visible leaf on one or both scene hinges.");
                return;
            }

            int previousFailures = failures.Count;
            VerifyFacilityEntranceSweep(entrance.transform,left,right,failures);
            VerifyLockedVestibuleDoors(interactor,failures);
            var doors = UnityEngine.Object.FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include);
            foreach (var door in doors)
            {
                var hinge = door.transform.Find("Classroom_Physical_Hinge");
                if (hinge == null) continue;
                foreach (var renderer in hinge.GetComponentsInChildren<Renderer>(true))
                    if ((GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & StaticEditorFlags.BatchingStatic) != 0)
                        failures.Add($"{door.name}: movable hardware {renderer.name} is marked for static batching.");
            }
            canvas.gameObject.SetActive(true);
            var button = GameObject.Find("Mobile_ActionButton")?.GetComponent<Button>();
            if (button == null)
            {
                failures.Add("Could not locate the actual Mobile_ActionButton.");
                return;
            }

            objective.InitializePresentation();
            var labels = canvas.GetComponentsInChildren<Text>(true);
            var chapter = labels.FirstOrDefault(label => label.name == "Chapter_Number");
            var subtitle = labels.FirstOrDefault(label => label.name == "Chapter_Subtitle");
            var objectiveLabel = labels.FirstOrDefault(label => label.name == "Objective_Label");
            if (chapter == null || chapter.text != "BÖLÜM 1" || subtitle == null || subtitle.text != "Hoş Geldin" ||
                objectiveLabel == null || objectiveLabel.text != "Binanın girişine git.")
                failures.Add("Turkish Chapter I introduction or initial objective label is missing.");
            else
            {
                var introGroup = chapter.GetComponentInParent<CanvasGroup>();
                objective.StepPresentation(0f, false);
                if (introGroup.alpha != 0f) failures.Add("Chapter title showed before gameplay took control.");
                objective.StepPresentation(1f, true);
                objective.StepPresentation(2f, true);
                if (introGroup.alpha < 0.99f || introGroup.blocksRaycasts)
                    failures.Add("Chapter title did not fade to a readable non-blocking state.");

                if (screenshot != null)
                {
                    var previousMode = canvas.renderMode;
                    var previousCamera = canvas.worldCamera;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = screenshot;
                    screenshot.transform.position = player.transform.position + new Vector3(0f, 1.64f, 0.23f);
                    screenshot.transform.LookAt(new Vector3(0.35f, 2.6f, 0f));
                    Canvas.ForceUpdateCanvases();
                    RenderAndSave(screenshot, 2340, 1080, "Logs/Screenshots/Chapter1_Spawn_Title_Objective.png", log);
                    canvas.renderMode = previousMode;
                    canvas.worldCamera = previousCamera;
                }

                objective.StepPresentation(7f, true);
                if (introGroup.alpha != 0f) failures.Add("Chapter title remained visible after its outro.");
            }

            InvokePrivate(entrance, "Awake");
            InvokePrivate(interactor, "Awake");
            InvokePrivate(mobile, "Awake");
            InvokePrivate(mobile, "Start");
            Quaternion closedL = left.localRotation;
            Quaternion closedR = right.localRotation;
            float actualStart = player.transform.position.z;
            actor.enabled = true;
            interactor.enabled = true;
            camera.transform.rotation = Quaternion.identity;
            Physics.SyncTransforms();

            // The controller walks from the actual scene spawn. Opening and crossing are separate objectives.
            for (int i = 0; i < 220 && player.transform.position.z < -1.4f; i++)
            {
                actor.Move(new Vector3(0f, -0.06f, 0.12f));
                objective.EvaluateSpatialProgression(player.transform.position);
            }
            if (actualStart > -11.5f || player.transform.position.z < -1.65f ||
                objective.CurrentState != ChapterObjectiveState.EnterBuilding)
                failures.Add($"Could not approach the entrance from the scene spawn (z={actualStart:F2} -> {player.transform.position.z:F2}).");

            InvokePrivate(interactor, "CheckForInteractable");
            if (interactor.CurrentInteractable != entrance || !button.IsInteractable())
                failures.Add("The approach range did not offer the entrance before the player touched the blocker.");

            for (int i = 0; i < 22; i++) actor.Move(new Vector3(0f, -0.04f, 0.10f));
            if (player.transform.position.z >= 0f)
                failures.Add("The character crossed the threshold while the door was closed.");

            objective.EvaluateSpatialProgression(new Vector3(0f, 0.02f, 1.2f));
            if (objective.CurrentState != ChapterObjectiveState.EnterBuilding)
                failures.Add("The entrance objective advanced without the door opening.");

            Physics.SyncTransforms();
            InvokePrivate(interactor, "CheckForInteractable");
            if (interactor.CurrentInteractable != (IInteractable)entrance || !button.IsInteractable())
                failures.Add("Closed entrance did not bind the mobile action button to the physical door.");

            var view = player.GetComponent<CameraModeController>();
            var handMesh = player.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .FirstOrDefault(renderer => renderer.name.StartsWith("AvatarBody", StringComparison.Ordinal));
            if (view == null || handMesh == null)
                failures.Add("Entrance framing needs a camera owner and the hand-bearing skin.");
            else
            {
                bool wasHidden = handMesh.forceRenderingOff;
                view.SetDoorShot(entrance.transform, 1.52f);
                if (!handMesh.forceRenderingOff) failures.Add("The entrance shot still renders the hand-bearing skin.");
                view.ClearDoorShot();
                if (handMesh.forceRenderingOff != wasHidden) failures.Add("The door shot did not restore the character renderer.");
            }

            var pointer = new PointerEventData(uiEvent) { button = PointerEventData.InputButton.Left };
            int openedEvents = 0;
            entrance.OnDoorStateChanged += open => { if (open) openedEvents++; };
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            entrance.StepDoor(0.12f);
            if (Mathf.Max(Quaternion.Angle(closedL,left.localRotation), Quaternion.Angle(closedR,right.localRotation)) < .1f)
                failures.Add("The entrance still delays hinge movement after the mobile tap.");
            entrance.StepDoor(0.58f);
            float leftTravel = Quaternion.Angle(closedL, left.localRotation);
            float rightTravel = Quaternion.Angle(closedR, right.localRotation);
            if (leftTravel < 1f || rightTravel < 1f || Mathf.Abs(leftTravel - rightTravel) < 2f)
                failures.Add("The entrance handle leaf must lead the linked leaf during the mobile press-triggered swing.");

            // A component interruption must finish an accepted opening and release the blocker.
            InvokePrivate(entrance, "OnDisable");
            entrance.StepDoor(1f);
            if (!entrance.IsOpen || openedEvents != 1 || !entrance.CanInteract() ||
                Quaternion.Angle(closedL, left.localRotation) < 85f || Quaternion.Angle(closedR, right.localRotation) < 85f)
                failures.Add("Entrance opening did not recover after interruption or emitted more than once.");

            canvas.gameObject.SetActive(false);
            if (screenshot != null)
            {
                screenshot.transform.position = new Vector3(0.16f, 1.55f, -2.55f);
                screenshot.transform.LookAt(new Vector3(0f, 1.26f, 1.3f));
                RenderAndSave(screenshot, 1280, 720, "Logs/Screenshots/Chapter1_Open_Entrance.png", log);
            }

            Physics.SyncTransforms();
            for (int i = 0; i < 26; i++)
            {
                actor.Move(new Vector3(0f, -0.05f, 0.10f));
                objective.EvaluateSpatialProgression(player.transform.position);
            }
            if (player.transform.position.z < 0.75f || objective.CurrentState != ChapterObjectiveState.ExploreInstitution ||
                (objectiveLabel != null && objectiveLabel.text != "Binayı keşfet."))
                failures.Add($"Open entrance traversal or objective update failed (z={player.transform.position.z:F2}, {objective.CurrentState}).");

            if (failures.Count == previousFailures)
                log.AppendLine("  Entrance: actual spawn approach, closed collision, mobile Button press, both hinge rotations, interruption recovery, open collision and Turkish objective update passed.");
            VerifyClassroomDoors(player, actor, interactor, camera, canvas, button, pointer, screenshot, log, failures);
            VerifyApproachObstacles(log, failures);
        }

        private static void VerifyLockedVestibuleDoors(PlayerInteractor interactor,List<string> failures)
        {
            Physics.SyncTransforms();
            for (int side = -1; side <= 1; side += 2)
            {
                string suffix = side < 0 ? "Left" : "Right";
                var door = GameObject.Find("Entrance_LockedDoor_"+suffix)?.GetComponent<LockedVestibuleDoor>();
                if (door == null || !door.CanInteract() || door.GetComponentInChildren<MeshRenderer>() == null ||
                    !Physics.Raycast(new Vector3(0f,1.2f,2.30f),Vector3.right*side,out var hit,2.2f,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                    hit.collider.GetComponentInParent<LockedVestibuleDoor>() != door)
                {
                    failures.Add($"The locked vestibule door {suffix} is missing or obstructed.");
                    continue;
                }
                string notice = null;
                void Receive(string message) => notice = message;
                interactor.OnStatusMessageTriggered += Receive;
                door.Interact(interactor);
                interactor.OnStatusMessageTriggered -= Receive;
                if (notice != "Kilitli" || !door.GetComponent<BoxCollider>().enabled)
                    failures.Add($"The vestibule door {suffix} did not report its locked state.");
            }
        }

        private static void VerifyFacilityEntranceSweep(Transform entrance, Transform left, Transform right,List<string> failures)
        {
            var masonry = new[] { "Wall_Entrance_Left","Wall_Entrance_Right","Wall_Entrance_Top" }
                .Select(name => GameObject.Find(name)?.GetComponent<BoxCollider>()).ToArray();
            var frame = entrance.GetComponentsInChildren<Transform>().FirstOrDefault(node => node.name == "Fixed_Steel_Frame");
            if (masonry.Any(wall => wall == null) || frame == null || frame.IsChildOf(left) || frame.IsChildOf(right))
            {
                failures.Add("The entrance needs three fixed masonry pieces and a frame outside both moving hinges.");
                return;
            }
            var blocker = entrance.GetComponent<BoxCollider>();
            var closedLeaf = left.GetComponent<BoxCollider>();
            if (blocker != null && closedLeaf != null)
            {
                float leafDepth = entrance.InverseTransformPoint(left.TransformPoint(closedLeaf.center)).z;
                if (Mathf.Abs(blocker.center.z-leafDepth) > .005f || blocker.size.z > closedLeaf.size.z+.005f)
                    failures.Add("The closed entrance seam blocker protrudes from the moving leaf collision plane.");
            }
            foreach (var hinge in new[] { left,right })
            {
                var leaf = hinge.GetComponent<BoxCollider>();
                if (leaf == null)
                {
                    failures.Add($"Missing moving entrance collider {hinge.name}.");
                    continue;
                }
                for (int angle = 0; angle <= 96; angle += 6)
                foreach (var wall in masonry)
                {
                    float direction = hinge == left ? -1f : 1f;
                    Quaternion swing = hinge.rotation * Quaternion.Euler(0,direction*angle,0);
                    if (Physics.ComputePenetration(leaf,hinge.position,swing,wall,wall.transform.position,wall.transform.rotation,
                        out _,out float penetration) && penetration > .012f)
                        failures.Add($"Entrance leaf {hinge.name} hits {wall.name} at {angle} degrees ({penetration:F3} m).");
                }
            }
        }

        private static void VerifyClassroomDoors(GameObject player, CharacterController actor, PlayerInteractor interactor,
            Camera camera, Canvas canvas, Button action, PointerEventData pointer, Camera screenshot, StringBuilder log,
            List<string> failures)
        {
            int before = failures.Count;
            Vector3 oldPosition = player.transform.position;
            Quaternion oldRotation = player.transform.rotation;
            Quaternion oldCamera = camera.transform.rotation;
            bool oldCanvas = canvas.gameObject.activeSelf;
            var clock = typeof(PlayerInteractor).GetField("lastInteractTime", BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (string id in new[] { "C101", "C102", "C103", "Lounge" })
            {
                var door = GameObject.Find("ClassroomDoor_" + id)?.GetComponent<DoorInteractable>();
                if (door == null)
                {
                    failures.Add("No physical door for " + id + ".");
                    continue;
                }
                InvokePrivate(door, "Awake");
                Transform arch = door.transform;
                Vector3 entry = arch.TransformPoint(new Vector3(0f, 0.025f, -1.05f));
                actor.enabled = false;
                player.transform.SetPositionAndRotation(entry, Quaternion.LookRotation(arch.forward));
                camera.transform.rotation = player.transform.rotation;
                actor.enabled = true;
                canvas.gameObject.SetActive(true);
                clock?.SetValue(interactor, float.NegativeInfinity);
                Physics.SyncTransforms();
                InvokePrivate(interactor, "CheckForInteractable");
                if (interactor.CurrentInteractable != door || !action.IsInteractable())
                {
                    failures.Add(id + " wasn't selectable from its corridor approach.");
                    continue;
                }

                if (screenshot != null && id == "C101")
                {
                    screenshot.transform.position = arch.TransformPoint(new Vector3(-0.40f, 1.40f, -1.53f));
                    screenshot.transform.LookAt(arch.TransformPoint(new Vector3(0.08f, 1.2f, 0f)));
                    RenderAndSave(screenshot, 1024, 576, "Logs/Screenshots/Chapter1_ClassroomDoor_Corridor.png", log);
                }
                ExecuteEvents.Execute(action.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                door.StepDoor(1.8f);
                Physics.SyncTransforms();
                if (!door.IsOpen) failures.Add(id + " did not open through the mobile action button.");
                for (int i = 0; i < 24; i++) actor.Move(arch.forward * 0.10f + Vector3.down * 0.035f);
                if (arch.InverseTransformPoint(player.transform.position).z < 0.37f)
                    failures.Add(id + " remains blocked after the mobile action opened its leaf.");
                if (screenshot != null && id == "C101")
                {
                    screenshot.transform.position = arch.TransformPoint(new Vector3(0.30f, 1.47f, 1.48f));
                    screenshot.transform.LookAt(arch.TransformPoint(new Vector3(-0.24f, 1.22f, 0.04f)));
                    RenderAndSave(screenshot, 1024, 576, "Logs/Screenshots/Chapter1_ClassroomDoor_Interior.png", log);
                }
                door.SetOpenImmediate(false);
            }
            actor.enabled = false;
            player.transform.SetPositionAndRotation(oldPosition, oldRotation);
            actor.enabled = true;
            camera.transform.rotation = oldCamera;
            clock?.SetValue(interactor, float.NegativeInfinity);
            canvas.gameObject.SetActive(oldCanvas);
            Physics.SyncTransforms();
            if (before == failures.Count)
                log.AppendLine("  Four existing room doors offered a mobile action and became traversable (EditMode collision and Button path).");
        }

        private static void VerifyApproachObstacles(StringBuilder log, List<string> failures)
        {
            var fixture = new GameObject("_Verification_Approach_Obstacle");
            fixture.transform.position = new Vector3(100f, 0f, 100f);
            try
            {
                GameObject Part(string name, Vector3 position)
                {
                    var part = new GameObject(name);
                    part.transform.SetParent(fixture.transform, false);
                    part.transform.localPosition = position;
                    return part;
                }
                var ground = Part("Floor", new Vector3(0f, -0.10f, 0f)).AddComponent<BoxCollider>();
                ground.size = new Vector3(6f, 0.20f, 6f);
                var walker = Part("Actor", new Vector3(0f, 0.01f, -1.78f));
                var capsule = walker.AddComponent<CharacterController>();
                capsule.height = 1.75f;
                capsule.radius = 0.29f;
                capsule.center = Vector3.up * 0.875f;
                var grip = Part("Grip", new Vector3(0f, 1.02f, 0f)).AddComponent<InteractionTarget>();
                grip.ConfigurePhysicalContact(2.35f, 0.52f, HandGripProfile.Handle);
                var obstruction = Part("Side-steppable", new Vector3(0f, 0.64f, -1.08f)).AddComponent<BoxCollider>();
                obstruction.size = new Vector3(0.25f, 1.28f, 0.33f);
                Physics.SyncTransforms();
                bool alternative = InteractionApproach.CanAcquire(walker, grip);
                obstruction.size = new Vector3(5.65f, 2.65f, 0.33f);
                obstruction.center = Vector3.up * 0.30f;
                Physics.SyncTransforms();
                bool sealedWall = !InteractionApproach.CanAcquire(walker, grip);
                if (!alternative || !sealedWall) failures.Add("Approach planning did not distinguish a small detour from a sealed wall.");
                else log.AppendLine("  Shared approach acquisition allows a short detour and rejects a solid wall.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fixture);
            }
        }

        private static void VerifyInteractionFocus(GameObject player, Transform target, StringBuilder log, List<string> failures)
        {
            var movement = player != null ? player.GetComponent<FirstPersonController>() : null;
            var interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
            if (movement == null || interactor == null)
            {
                failures.Add("Interaction focus requires the real chapter player.");
                return;
            }
            bool wasAllowed = movement.AllowMovement;
            bool wasEnabled = interactor.enabled;
            var focus = InteractionFocus.Begin(player, target, movement);
            if (focus == null)
            {
                failures.Add("Chapter interaction focus could not start.");
                return;
            }

            bool locked = !movement.AllowMovement && !interactor.enabled && focus.IsFocused;
            bool exclusive = InteractionFocus.Begin(player, target, interactor) == null;
            focus.End();
            bool restored = movement.AllowMovement == wasAllowed && interactor.enabled == wasEnabled && !focus.IsFocused;
            UnityEngine.Object.DestroyImmediate(focus);
            if (!locked || !exclusive || !restored)
                failures.Add("Interaction focus did not exclusively lock and restore the original player controls.");
            else log.AppendLine("  Interaction focus: exclusive movement and interaction lock with control restoration checked.");
        }

        private static void VerifyChapterDialogue(StringBuilder log, List<string> failures)
        {
            var dialogue = UnityEngine.Object.FindAnyObjectByType<ChapterDialogue>(FindObjectsInactive.Include);
            if (dialogue == null)
            {
                failures.Add("Chapter dialogue controller missing.");
                return;
            }
            int before = failures.Count;
            var serialized = new SerializedObject(dialogue);
            if (serialized.FindProperty("intro").objectReferenceValue == null ||
                serialized.FindProperty("entrance").objectReferenceValue == null ||
                serialized.FindProperty("objective").objectReferenceValue == null)
                failures.Add("Chapter dialogue is missing cinematic, entrance, or objective references.");
            foreach (string name in new[] { "arrival", "approach", "inside" })
            {
                var line = serialized.FindProperty(name);
                var clip = line.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                var segments = line.FindPropertyRelative("subtitles");
                if (clip == null || segments.arraySize != (name == "inside" ? 2 : 1))
                {
                    failures.Add($"Dialogue {name} clip or subtitle count is invalid.");
                    continue;
                }
                float previousEnd = 0f;
                for (int i = 0; i < segments.arraySize; i++)
                {
                    var segment = segments.GetArrayElementAtIndex(i);
                    float start = segment.FindPropertyRelative("start").floatValue;
                    float end = segment.FindPropertyRelative("end").floatValue;
                    if (start < previousEnd || start >= end || end > clip.length ||
                        string.IsNullOrEmpty(segment.FindPropertyRelative("text").stringValue))
                        failures.Add($"Dialogue {name} segment {i} does not fit the recording.");
                    previousEnd = end;
                }
            }
            if (before == failures.Count) log.AppendLine("  Dialogue: three voice clips, chapter trigger references and timed subtitle ranges verified.");
        }

        private static void VerifyChapterAudio(GameObject player, StringBuilder log, List<string> failures)
        {
            int previousFailures = failures.Count;
            var steps = player != null ? player.transform.Find("Player_Footsteps")?.GetComponent<AudioSource>() : null;
            var controller = player != null ? player.GetComponent<FirstPersonController>() : null;
            var banks = controller != null ? new SerializedObject(controller).FindProperty("surfaceSteps") : null;
            if (steps == null || steps.outputAudioMixerGroup == null || steps.outputAudioMixerGroup.name != "Footsteps" || banks == null || banks.arraySize != 8)
                failures.Add("Chapter I footstep source, mixer bus or eight surface banks are missing.");
            else
            {
                for (int i = 0; i < banks.arraySize; i++)
                {
                    var clips = banks.GetArrayElementAtIndex(i).FindPropertyRelative("clips");
                    if (clips.arraySize < 3 || Enumerable.Range(0, clips.arraySize).Any(index =>
                        clips.GetArrayElementAtIndex(index).objectReferenceValue == null))
                        failures.Add($"Surface footstep bank {i} is missing its recording variants.");
                }
            }

            foreach (string name in new[] { "Ambience_Courtyard_Wind", "Ambience_Distant_Street", "Ambience_Course_RoomTone" })
            {
                var ambience = GameObject.Find(name)?.GetComponent<AudioSource>();
                if (ambience == null || ambience.clip == null || !ambience.loop || !ambience.playOnAwake ||
                    ambience.clip.loadType != AudioClipLoadType.Streaming || ambience.outputAudioMixerGroup == null)
                    failures.Add($"Streaming ambience source not wired: {name}");
            }

            if (failures.Count == previousFailures)
                log.AppendLine("  Audio: 8 assigned surface banks, Footsteps mixer routing and 3 streaming ambience sources checked.");
        }

        private static void RenderAndSave(Camera cam, int w, int h, string path, StringBuilder sb)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prevT = cam.targetTexture;
            var prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            byte[] png = tex.EncodeToPNG();
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(path, png);

            cam.targetTexture = prevT;
            cam.ResetAspect();
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);

            sb.AppendLine($"  Screenshot: {path} ({w}x{h}, {png.Length} bytes)");
        }

        private static void InvokePrivate(object target, string methodName)
        {
            if (target == null) return;
            var m = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            m?.Invoke(target, null);
        }
    }
}
