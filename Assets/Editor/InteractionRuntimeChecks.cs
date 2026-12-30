using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TheLastBell.Cinematics;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using TheLastBell.Player;
using TheLastBell.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastBell.Editor
{
    // Separate Play Mode pass. The Android build's existing Edit Mode suite remains available.
    [InitializeOnLoad]
    public static class InteractionRuntimeChecks
    {
        private const string Pending = "TheLastBell.InteractionRuntimeChecks.Pending";
        private const string Level = "Assets/Scenes/AbandonedSchool.unity";

        static InteractionRuntimeChecks() => EditorApplication.playModeStateChanged += OnPlayModeChange;

        [MenuItem("The Last Bell/Tests/Mobile interaction Play Mode")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            MobileSetupHelper.ApplyMobileFixes();
            ProtagonistAnimationSetup.SetupAll();
            Chapter1EnvironmentBuilder.SetupChapter1();
            EditorSceneManager.OpenScene(Level);
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChange(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
            SessionState.SetBool(Pending, false);
            var player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>(FindObjectsInactive.Include);
            if (player == null)
            {
                Debug.LogError("[InteractionRuntimeChecks] Player is missing.");
                EditorApplication.ExitPlaymode();
                return;
            }
            player.StartCoroutine(Report(Scenarios(player)));
        }

        private static IEnumerator Scenarios(FirstPersonController player)
        {
            // Enter the chapter normally. Scene reloads isolate the two pickup postures and approach directions.
            yield return CompleteElectricalPuzzle(player, crouching: false, side: -1f);
            SceneManager.sceneLoaded += StartCrouchingScenario;
            SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().name);
        }

        private static void StartCrouchingScenario(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= StartCrouchingScenario;
            var player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>(FindObjectsInactive.Include);
            if (player == null)
            {
                Debug.LogError("[InteractionRuntimeChecks] Player missing after scene reload.");
                EditorApplication.ExitPlaymode();
                return;
            }
            player.StartCoroutine(Report(CompleteElectricalPuzzle(player, crouching: true, side: 1f), enterSecondScene: true));
        }

        private static IEnumerator CompleteElectricalPuzzle(FirstPersonController player, bool crouching, float side)
        {
            var intro = UnityEngine.Object.FindAnyObjectByType<SeamlessIntroManager>(FindObjectsInactive.Include);
            var arrival=UnityEngine.Object.FindAnyObjectByType<AcademyArrivalDirector>();
            yield return Until(() => player.isActiveAndEnabled && (intro == null || intro.IsIntroFinished ||
                (arrival && arrival.CanUsePanel)), 30f, "Intro or driver exit");
            if(arrival && arrival.CanUsePanel)
            {
                var panel=UnityEngine.Object.FindAnyObjectByType<AcademyArrivalPanel>();
                Require(panel && !arrival.Connected && !intro.IsIntroFinished, "Premature courtyard entry");
                PlaceFixture(player, panel.transform.position+Vector3.back*1.4f-Vector3.up*1.32f,Vector3.forward);
                yield return null;
                panel.Interact(player.GetComponent<PlayerInteractor>());
                for(int index=0;index<3;index++)
                {
                    yield return Until(()=>arrival.ReadyForCable,10f,"Cable focus");
                    Require(!intro.IsIntroFinished && !arrival.Connected,"Gate unlocked before third contact");
                    arrival.ChooseCable(index);
                }
                yield return Until(()=>arrival.Connected,6f,"All three plugs");
                yield return Until(()=>intro.IsIntroFinished,50f,"Return to car and park");
                Require(!arrival.InProgress && !MetroCheckpoint.PendingAcademyArrival &&
                    player.transform.position.z>-24.68f && player.AllowMovement,"Parking handoff");
            }
            var input = player.GetComponent<PlayerInteractor>();
            var inventory = player.GetComponent<PlayerInventory>();
            var entrance = GameObject.Find("SchoolEntrance_Doorway").GetComponent<DoorInteractable>();
            var classroom = GameObject.Find("ClassroomDoor_C101").GetComponent<DoorInteractable>();
            var lever = UnityEngine.Object.FindAnyObjectByType<ElectricalPanelInteractable>();
            var item = UnityEngine.Object.FindAnyObjectByType<FestekItem>();
            var facility = UnityEngine.Object.FindAnyObjectByType<FacilityPowerManager>();
            var socket = UnityEngine.Object.FindObjectsByType<FestekSocketInteractable>(FindObjectsInactive.Include).Single(s => s.IsFacilitySocket);

            var animation = player.GetComponentInChildren<ProtagonistAnimationController>(true);
            if (!crouching)
            {
                Require(player.GetComponent<CameraModeController>().CurrentMode == CameraViewMode.FirstPerson &&
                    Camera.main != null && Camera.main.transform.IsChildOf(player.transform),
                    "Gameplay did not start in first person.");
                yield return VerifyRenderedFlashlight(player);
                yield return VerifyDoorCameraReturn(player);
                yield return VerifyBagNavigation();
            }
            PlaceFixture(player, new Vector3(0f, 0.04f, -1.6f), Vector3.forward);
            IEnumerator CheckFreeSwing(DoorInteractable door)
            {
                var held = inventory.EquippedItem;
                var cameraOwner = Camera.main.transform.parent;
                yield return TapWhenOffered(input, door);
                yield return Until(() =>
                {
                    Require(player.AllowMovement && input.enabled && !animation.OwnsUpperBodyContact &&
                        inventory.EquippedItem == held && !inventory.IsTransferring &&
                        Camera.main.transform.parent == cameraOwner,
                        door.name + " took control or changed equipment during an ordinary swing.");
                    return door.IsOpen;
                }, 9f, door.name + " opening");
            }
            yield return CheckFreeSwing(entrance);

            PlaceFixture(player, new Vector3(0f, 0.04f, 2.2f), Vector3.forward);
            yield return null;
            PlaceFixture(player, new Vector3(0f, 0.04f, 4.4f), Vector3.forward);
            yield return null;
            PlaceFixture(player, classroom.transform.TransformPoint(new Vector3(0f, 0.035f, -1.28f)), classroom.transform.forward);
            yield return CheckFreeSwing(classroom);

            PoseNear(player, lever.LeverInteractionTarget, 0f);
            yield return TapWhenOffered(input, lever);
            yield return Until(() => item.HasLanded && player.AllowMovement, 10f, "Lever and physical release");

            var grip = item.GripPoint != null ? item.GripPoint.position : item.transform.position;
            Vector3 mark = grip + new Vector3(side * 0.48f, 0f, -0.56f);
            mark.y = 0.035f;
            PlaceFixture(player, mark, Vector3.ProjectOnPlane(grip - mark, Vector3.up));
            player.SetCrouch(crouching);
            yield return null;
            if (crouching)
            {
                yield return TapWhenOffered(input, item);
                item.enabled = false;
                yield return Until(() => player.AllowMovement && input.enabled, 2f, "Interrupted pickup input recovery");
                Require(inventory.PhysicalItems.Count == 0, "Interrupted pickup incorrectly granted the item.");
                item.enabled = true;
            }
            yield return TapWhenOffered(input, item, repeat: true);

            float previousYaw = player.transform.eulerAngles.y;
            float totalTurn = 0f;
            float elapsed = 0f;
            while (item.CurrentState != FestekItemState.HeldInLeftHand && elapsed < 8f)
            {
                player.MobileLookInput = new Vector2(30f, -20f);
                yield return null;
                float yaw = player.transform.eulerAngles.y;
                totalTurn += Mathf.Abs(Mathf.DeltaAngle(previousYaw, yaw));
                previousYaw = yaw;
                elapsed += Time.deltaTime;
            }
            Require(item.CurrentState == FestekItemState.HeldInLeftHand, "Pickup did not complete.");
            Require(totalTurn <= 188f, $"Excessive rotation during pickup: {totalTurn:F1}°");
            Require(inventory.PhysicalItems.Count == 1 && inventory.IsEquipped(item), "Duplicate or missing quest item.");
            yield return Until(() => player.AllowMovement, 2f, "Pickup input recovery");

            PoseNear(player, socket.GetComponent<InteractionTarget>(), 0f);
            yield return TapWhenOffered(input, socket);
            yield return Until(() => UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>() != null, 9f, "Socket insertion");
            Require(!facility.IsPowerRestored, "Power restored before the player rotated the device.");
            Require(socket.SocketMouth != null && item.TipReference != null &&
                Vector3.Dot(socket.SocketMouth.forward, item.TipReference.position - socket.SocketMouth.position) > 0f,
                "Feştek tip did not enter along the opening before the UI appeared.");
            TurnMobileDial(UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>(), socket, facility);
            yield return Until(() => facility.IsPowerRestored && player.AllowMovement, 9f, "Facility power restoration");
            yield return Until(() => !socket.SeatedFestek && inventory.IsEquipped(item) && player.AllowMovement, 9f, "Automatic powered withdrawal");
            Require(inventory.PhysicalItems.Count == 1, "Withdrawal created a second item.");
            var television = UnityEngine.Object.FindAnyObjectByType<TelevisionScreening>();
            Require(ChapterObjectiveManager.Instance.IsMilestoneComplete && television != null && television.CanInteract(),
                "The TV must become available without storing Feştek.");
            var pocketButton = GameObject.Find("Inventory_Open")?.GetComponent<Button>();
            Require(pocketButton != null && pocketButton.IsInteractable(), "Inventory button missing.");
            Click(pocketButton.gameObject);
            yield return Until(() => GameObject.Find("Toggle_Equipment")?.GetComponent<Button>()?.IsInteractable() == true,
                2f, "Open inventory for optional storage");
            Click(GameObject.Find("Toggle_Equipment"));
            yield return Until(() => item.CurrentState == FestekItemState.Stored && player.AllowMovement, 5f, "Optional pocket storage");
            Require(television.CanInteract(), "Optional storage re-locked the TV.");
            Debug.Log($"[InteractionRuntimeChecks] Electrical chain passed. Crouch={crouching}, pickup turn={totalTurn:F1}°.");
            if (!crouching) yield return VerifySecurityStation(player, input, inventory, item);
        }

        private static IEnumerator VerifySecurityStation(FirstPersonController player, PlayerInteractor input, PlayerInventory inventory, FestekItem item)
        {
            // Isolate Chapter II input after exercising Chapter I up to television unlock.
            var finale = UnityEngine.Object.FindAnyObjectByType<ChapterFinale>();
            var room = finale.Awakening.parent;
            room.gameObject.SetActive(true);
            var terminal = finale.SecurityTerminal;
            var door = room.GetComponentInChildren<SecurityAccessDoor>();
            var stationSocket = room.Find("Workbench_Feştek_Dock").GetComponent<FestekSocketInteractable>();
            var doorSocket = room.Find("Level_1_Authorization_Socket").GetComponent<FestekSocketInteractable>();
            PlaceFixture(player, finale.Awakening.position, finale.Awakening.forward);
            terminal.BeginChapter(player.gameObject);
            Click(GameObject.Find("Inventory_Open"));
            yield return Until(() => GameObject.Find("Toggle_Equipment")?.GetComponent<Button>()?.IsInteractable() == true,
                2f, "Inventory selection");
            Click(GameObject.Find("Toggle_Equipment"));
            yield return Until(() => inventory.IsEquipped(item) && player.AllowMovement, 4f, "Feştek equipment");

            PlaceBefore(player, doorSocket);
            yield return TapWhenOffered(input, doorSocket);
            yield return Until(() => UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>() != null, 9f, "Unupgraded door insertion");
            TurnSecurityDial(UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>());
            yield return Until(() => doorSocket.SeatedFestek == null && player.AllowMovement &&
                item.CurrentState == FestekItemState.DroppedPhysics, 5f, "Rejected Feştek ejection");
            Require(!door.Authorized && inventory.PhysicalItems.Count == 0, "Rejected device opened door or stayed duplicated in inventory.");
            yield return new WaitForSeconds(1.6f);
            Vector3 itemFloor = item.transform.position;
            itemFloor.y = player.transform.position.y;
            PlaceFixture(player, itemFloor + new Vector3(0f, 0f, 0.65f), -Vector3.forward);
            yield return TapWhenOffered(input, item);
            yield return Until(() => inventory.IsEquipped(item) && player.AllowMovement, 8f, "Retrieve rejected device");

            PlaceBefore(player, stationSocket);
            yield return TapWhenOffered(input, stationSocket);
            yield return Until(() => UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>() != null, 9f, "Terminal insertion");
            Require(!terminal.IsUsable, "Terminal powered before rotation.");
            TurnSecurityDial(UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>());
            yield return Until(() => terminal.IsUsable && player.AllowMovement, 8f, "Physical terminal docking");
            Require(ReferenceEquals(stationSocket.SeatedFestek, item), "Docking did not retain the original Feştek.");

            PlaceBefore(player, terminal);
            yield return TapWhenOffered(input, terminal);
            yield return Until(() => GameObject.Find("Onayla") != null, 6f, "Terminal controls");
            PressTerminal("Onayla");
            Require(ScreenSays(terminal, "İbrahim Arslan"), "Information menu omitted the device record.");
            PressTerminal("Onayla");
            PressTerminal("Aşağı");
            PressTerminal("Onayla");
            yield return Until(() => ScreenSays(terminal, "FEŞTEK SAĞLAM!") && ScreenSays(terminal, "100%"),
                7f, "Live integrity diagnostic");
            PressTerminal("Onayla");
            PressTerminal("Yukarı");
            PressTerminal("Onayla");
            Require(ScreenSays(terminal, "erişim yetkisi yok"), "Security menu indicated Level 1 access too early.");
            PressTerminal("Onayla");
            PressTerminal("Aşağı");
            PressTerminal("Aşağı");
            PressTerminal("Onayla");

            for (int round = 1; round <= SecurityMemorySequence.TotalRounds; round++)
            {
                if (round == 2)
                {
                    PressTerminal("Terminal_Exit");
                    yield return Until(() => !terminal.IsOpen && player.AllowMovement, 2f, "Exit during demonstration");
                    Require(terminal.CompletedRounds == 1, "Exit discarded a completed round.");
                    yield return TapWhenOffered(input, terminal);
                    yield return Until(() => GameObject.Find("Onayla") != null, 6f, "Resume terminal");
                }
                var observed = new List<int>();
                yield return ObserveColors(terminal, round, observed);
                int selected = 0;
                if (round == 1)
                {
                    SelectColor(ref selected, (observed[0] + 1) % 4);
                    PressTerminal("Onayla");
                    yield return Until(() => ScreenSays(terminal, "Hatalı sıra."), 2f, "Incorrect color feedback");
                    Require(terminal.CompletedRounds == 0, "Incorrect color advanced the round.");
                    observed.Clear();
                    yield return ObserveColors(terminal, 1, observed);
                    selected = 0;
                }
                foreach (int color in observed)
                {
                    SelectColor(ref selected, color);
                    PressTerminal("Onayla");
                    yield return new WaitForSecondsRealtime(0.62f);
                }

                int completed = round;
                yield return Until(() => terminal.CompletedRounds == completed, 2f, $"Memory round {round}");
            }

            yield return Until(() => !terminal.IsOpen && player.AllowMovement && item.SecurityLevel == 1, 6f, "Level 1 completion");
            PlaceBefore(player, stationSocket);
            yield return TapWhenOffered(input, stationSocket);
            yield return Until(() => !terminal.IsUsable && player.AllowMovement && item.CurrentState == FestekItemState.HeldInLeftHand,
                7f, "Retrieve upgraded device");
            PlaceBefore(player, doorSocket);
            yield return TapWhenOffered(input, doorSocket);
            yield return Until(() => UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>() != null, 9f, "Upgraded door insertion");
            TurnSecurityDial(UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>());
            yield return Until(() => door.IsOpen && player.AllowMovement, 8f, "Authorize and open Level 1 door");
            yield return Until(() => doorSocket.SeatedFestek == null && player.AllowMovement, 7f, "Automatic return after authorization");
            Require(door.IsOpen && item.SecurityLevel == 1 && inventory.PhysicalItems.Count == 1 &&
                ReferenceEquals(inventory.EquippedItem?.Definition, inventory.PhysicalItems[0].Definition) &&
                inventory.IsEquipped(item), "Authorization changed ownership, clearance or item identity.");
            Debug.Log("[InteractionRuntimeChecks] Level 1 station passed via world interactions and mobile controls.");
            yield return VerifyHattesStation(player, input, inventory, item);
        }

        private static IEnumerator VerifyHattesStation(FirstPersonController player, PlayerInteractor input, PlayerInventory inventory, FestekItem item)
        {
            bool persisted = HattesProgress.Has(HattesProgress.Software);
            DeveloperTestSession.Begin();
            DeveloperTestSession.Write("ChapterII.V12.HattesSoftware", false);
            var socket = UnityEngine.Object.FindObjectsByType<FestekSocketInteractable>(FindObjectsInactive.Include)
                .Single(candidate => candidate.name == "Hattes_Upgrade_Dock");
            for (Transform current = socket.transform; current != null; current = current.parent)
                if (!current.gameObject.activeSelf) current.gameObject.SetActive(true);
            var terminal = socket.transform.parent.Find("Hattes_Technical_Console").GetComponent<HattesTerminal>();
            var dock = socket.GetComponent<FestekDockEndpoint>();
            try
            {
                PlaceBefore(player, socket);
                yield return TapWhenOffered(input, socket);
                yield return Until(() => UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>() != null, 9f, "Workshop insertion");
                Require(!dock.IsConnected && socket.SeatedFestek == item, "Workshop powered before rotation.");
                TurnSecurityDial(UnityEngine.Object.FindAnyObjectByType<FestekRotationControl>());
                yield return Until(() => dock.IsConnected && player.AllowMovement, 8f, "Workshop rotary activation");
                PlaceBefore(player, terminal);
                yield return TapWhenOffered(input, terminal);
                yield return Until(() => GameObject.Find("FEŞTEK GÜNCELLEMESİ") != null, 7f, "Workshop computer");
                Click(GameObject.Find("FEŞTEK GÜNCELLEMESİ"));
                string[] colors = { "KIRMIZI", "MAVİ", "YEŞİL", "SARI" };
                for (int round = 0; round < FestekUpgradeRound.Required; round++)
                {
                    if (round > 0) yield return new WaitForSeconds(.35f);
                    HattesDragField field = null;
                    Text clue = null;
                    yield return Until(() =>
                    {
                        field = UnityEngine.Object.FindAnyObjectByType<HattesDragField>();
                        clue = field != null ? field.transform.parent.GetComponentsInChildren<Text>()
                            .FirstOrDefault(text => text.text.StartsWith("HEDEF: ", StringComparison.Ordinal)) : null;
                        return clue != null;
                    }, 2f, "Live target");
                    int target = Array.FindIndex(colors, color => clue.text.StartsWith("HEDEF: " + color, StringComparison.Ordinal));
                    Require(target >= 0, "No Turkish target color.");
                    DragHattes(field, (target + .5f) / 4f);
                    int progress = round + 1;
                    yield return Until(() => GameObject.Find("HATTES_Overlay").GetComponentsInChildren<Text>()
                        .Any(text => text.text == $"GÜNCELLEME: {progress}/10"), 6f, "Workshop color match");
                }
                Require(item.HasHattesSoftware && item.SecurityLevel == 1, "HATTES flag or security clearance incorrect.");
                Click(GameObject.Find("ÇIKIŞ"));
                yield return Until(() => player.AllowMovement, 3f, "Workshop computer exit");
                PlaceBefore(player, socket);
                yield return TapWhenOffered(input, socket);
                yield return Until(() => !dock.IsConnected && inventory.IsEquipped(item) && player.AllowMovement, 8f, "Workshop device retrieval");
                Require(inventory.PhysicalItems.Count == 1, "Workshop created or lost an item.");
            }
            finally { DeveloperTestSession.End(); }
            Require(persisted == HattesProgress.Has(HattesProgress.Software), "Test modified the normal saved upgrade.");
        }

        private static void DragHattes(HattesDragField field, float normalized)
        {
            var rect = (RectTransform)field.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null,
                    rect.TransformPoint(Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, normalized), rect.rect.center.y, 0)),
                pointerId = 411,
                button = PointerEventData.InputButton.Left
            };
            ExecuteEvents.Execute(field.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(field.gameObject, pointer, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(field.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        private static IEnumerator ObserveColors(FestekSecurityTerminal terminal, int round, List<int> colors)
        {
            string[] labels = { "MAVİ", "SARI", "KIRMIZI", "YEŞİL" };
            yield return Until(() => ScreenSays(terminal, $"Tur {round}/{SecurityMemorySequence.TotalRounds}") &&
                ScreenSays(terminal, "GÖSTERİM"), 9f, "Memory demonstration");
            var indicator = terminal.GetComponentsInChildren<Text>(true).Single(text => text.transform.parent.name == "Current color");
            for (int i = 0; i < round; i++)
            {
                yield return Until(() => Array.Exists(labels, label => indicator.text.EndsWith(label, StringComparison.Ordinal)),
                    2f, "Display a color");
                colors.Add(Array.FindIndex(labels, label => indicator.text.EndsWith(label, StringComparison.Ordinal)));
                yield return Until(() => indicator.text == "—", 2f, "Clear demonstrated color");
            }
            yield return Until(() => ScreenSays(terminal, "SIRA SENDE"), 2f, "Accept player colors");
        }

        private static void SelectColor(ref int selected, int color)
        {
            while (selected != color)
            {
                PressTerminal("Sağ");
                selected = (selected + 1) % 5;
            }
        }

        private static bool ScreenSays(FestekSecurityTerminal terminal, string value) =>
            terminal.GetComponentsInChildren<Text>().Any(label => label.text.IndexOf(value, StringComparison.Ordinal) >= 0);

        private static void PressTerminal(string name)
        {
            var button = GameObject.Find(name);
            Require(button != null && button.GetComponent<Button>()?.IsInteractable() == true, "Missing terminal control " + name);
            Click(button);
        }

        private static void PlaceBefore(FirstPersonController player, Component target)
        {
            var pose = target.GetComponent<InteractionTarget>();
            var stand = pose.StandAnchor.position;
            PlaceFixture(player, stand, pose.HandTarget.position - stand);
        }

        private static IEnumerator VerifyBagNavigation()
        {
            yield return Until(() => GameObject.Find("Inventory_Open") != null, 3f, "Bag HUD button");
            Click(GameObject.Find("Inventory_Open"));
            Require(Time.timeScale <= 0f && GameObject.Find("Envanter sayfası") != null &&
                GameObject.Find("Notlar sayfası") == null, "Opening the HUD bag did not show the inventory on pause.");
            Click(GameObject.Find("NOTLAR"));
            Require(GameObject.Find("Notlar sayfası") != null && GameObject.Find("Envanter sayfası") == null,
                "Notes and inventory are both visible.");
            Click(GameObject.Find("KAPAT"));
            Require(Time.timeScale > 0f && GameObject.Find("Document_Bag") == null, "Closing the HUD bag left gameplay paused.");

            MobileControlsUI.Instance.SetPaused(true);
            Click(GameObject.Find("Bag"));
            Require(GameObject.Find("Document_Bag") != null, "The pause menu did not open the shared bag.");
            Click(GameObject.Find("KAPAT"));
            Require(Time.timeScale <= 0f && GameObject.Find("Document_Bag") == null,
                "Closing a bag opened from pause resumed gameplay.");
            MobileControlsUI.Instance.ResumeGame();
        }

        private static IEnumerator VerifyDoorCameraReturn(FirstPersonController player)
        {
            var camera = Camera.main;
            var owner = player.GetComponent<CameraModeController>();
            var frame = new GameObject("Door camera handoff fixture");
            Vector3 forward = camera.transform.forward;
            forward.y = 0f;
            Vector3 start = camera.transform.position;
            frame.transform.position = start + Quaternion.AngleAxis(72f, Vector3.up) * forward.normalized * 2f -
                Vector3.up * 1.52f;
            try
            {
                owner.SetDoorShot(frame.transform, 1.52f);
                yield return new WaitForSecondsRealtime(.40f);
                Quaternion shot = camera.transform.rotation;
                owner.ClearDoorShot();
                yield return new WaitForEndOfFrame();
                Require(Quaternion.Angle(shot, camera.transform.rotation) < 14f,
                    "The next rendered frame jumped out of the door shot.");
                yield return new WaitForSecondsRealtime(.75f);
                Quaternion game = Quaternion.Euler(player.DesiredLookPitch, player.DesiredLookYaw, 0f);
                Require(Quaternion.Angle(game, camera.transform.rotation) < 1.5f,
                    "The door handoff retained camera ownership.");
            }
            finally
            {
                owner.ClearDoorShot();
                UnityEngine.Object.Destroy(frame);
            }
        }

        private static IEnumerator VerifyRenderedFlashlight(FirstPersonController player)
        {
            var camera = Camera.main;
            var light = player.GetComponentInChildren<FlashlightController>(true);
            Require(camera != null && light != null, "Camera or held flashlight is missing.");
            PlaceFixture(player, new Vector3(0f, 0.05f, -12f), Vector3.forward);
            var target = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            target.name = "Torch alignment fixture";
            target.transform.localScale = Vector3.one * 0.36f;
            try
            {
                var headings = new[] { Vector2.zero, new Vector2(0f, -25f), new Vector2(0f, 35f),
                    new Vector2(-35f, 0f), new Vector2(35f, 0f) };
                foreach (var heading in headings)
                {
                    player.SetScriptedGazeOverride(true, heading.x, heading.y, 1f);
                    yield return new WaitForSeconds(0.42f);
                    Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
                    target.transform.position = ray.GetPoint(2.35f);
                    Physics.SyncTransforms();
                    yield return new WaitForSeconds(0.12f);
                    ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
                    Require(target.GetComponent<Collider>().Raycast(ray, out var hit, 4f),
                        $"Test surface missed the center of the rendered camera at {heading}.");
                    Require(light.Lens != null && light.Lens.IsChildOf(light.transform) &&
                        Vector3.Angle(light.Lens.forward, hit.point - light.Lens.position) < 5f,
                        $"Held flashlight missed the rendered aim point at {heading}.");
                }
            }
            finally
            {
                player.SetScriptedGazeOverride(false, 0f, 0f);
                UnityEngine.Object.Destroy(target);
            }
        }

        private static IEnumerator TapWhenOffered(PlayerInteractor input, IInteractable target, bool repeat = false)
        {
            yield return Until(() => input.CurrentInteractable == target &&
                GameObject.Find("Mobile_ActionButton")?.GetComponent<Button>()?.IsInteractable() == true, 3f,
                $"Mobile action for {(target as Component)?.name}");
            var button = GameObject.Find("Mobile_ActionButton");
            Click(button);
            if (repeat) Click(button);
        }

        private static void Click(GameObject button)
        {
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(button, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static void TurnMobileDial(FestekRotationControl dial, FestekSocketInteractable socket, FacilityPowerManager facility)
        {
            var rect = (RectTransform)dial.transform;
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pointerId = 92 };
            Vector2 Point(float angle) => RectTransformUtility.WorldToScreenPoint(null,
                rect.TransformPoint(new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * 67f,
                    18f + Mathf.Sin(angle * Mathf.Deg2Rad) * 67f, 0f)));
            data.position = Point(95f);
            ExecuteEvents.Execute(dial.gameObject, data, ExecuteEvents.pointerDownHandler);
            data.position = Point(65f);
            ExecuteEvents.Execute(dial.gameObject, data, ExecuteEvents.dragHandler);
            data.position = Point(82f);
            ExecuteEvents.Execute(dial.gameObject, data, ExecuteEvents.dragHandler);
            Require(Mathf.Abs(socket.RotationDegrees - 13f) < 2f && !facility.IsPowerRestored,
                "The actual mobile dial did not reverse without locking.");
            foreach (float angle in new[] { 55f, 24f, -10f })
            {
                data.position = Point(angle);
                ExecuteEvents.Execute(dial.gameObject, data, ExecuteEvents.dragHandler);
            }
            ExecuteEvents.Execute(dial.gameObject, data, ExecuteEvents.pointerUpHandler);
        }

        private static void TurnSecurityDial(FestekRotationControl dial)
        {
            var rect = (RectTransform)dial.transform;
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pointerId = 93 };
            Vector2 Point(float angle) => RectTransformUtility.WorldToScreenPoint(null,
                rect.TransformPoint(new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * 67f,
                    18f + Mathf.Sin(angle * Mathf.Deg2Rad) * 67f, 0f)));
            data.position = Point(95f);
            ExecuteEvents.Execute(dial.gameObject, data, ExecuteEvents.pointerDownHandler);
            foreach (float angle in new[] { 65f, 35f, 5f, -20f })
            {
                data.position = Point(angle);
                ExecuteEvents.Execute(dial.gameObject, data, ExecuteEvents.dragHandler);
            }
            ExecuteEvents.Execute(dial.gameObject, data, ExecuteEvents.pointerUpHandler);
        }

        private static IEnumerator Until(Func<bool> ready, float seconds, string action)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
            Require(ready(), action + " did not complete.");
        }

        private static void PoseNear(FirstPersonController player, InteractionTarget target, float side)
        {
            Vector3 mark = target.HandTarget.position +
                           target.transform.forward * 1.25f + target.transform.right * side;
            mark.y = 0.035f;
            PlaceFixture(player, mark, target.HandTarget.position - mark);
        }

        private static void PlaceFixture(FirstPersonController player, Vector3 position, Vector3 heading)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(heading, Vector3.up)));
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        private static IEnumerator Report(IEnumerator scenario, bool enterSecondScene = false)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(scenario);
            while (stack.Count > 0)
            {
                object result = null;
                try
                {
                    var run = stack.Peek();
                    if (run.MoveNext()) result = run.Current;
                    else { stack.Pop(); continue; }
                }
                catch (Exception error)
                {
                    Debug.LogError("[InteractionRuntimeChecks] " + error);
                    EditorApplication.ExitPlaymode();
                    break;
                }
                if (result is IEnumerator nested) stack.Push(nested);
                else yield return result;
            }
            if (enterSecondScene) EditorApplication.ExitPlaymode();
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
