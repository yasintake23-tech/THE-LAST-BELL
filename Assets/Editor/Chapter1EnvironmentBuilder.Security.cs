using System.Collections.Generic;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private static FestekSecurityTerminal BuildSecurityStation(Dictionary<string, Material> mats, Transform room,
            ChapterObjectiveManager objective, ChapterDialogue voices)
        {
            var desk = InstantiateFbx("Assets/Environment/External/Models/metal_office_desk/metal_office_desk.fbx",
                "Security_Workbench", room, new Vector3(-0.95f, 0f, -2.02f), Quaternion.identity, Vector3.one, true);
            Vector3 rotationRoot = desk.transform.localPosition;
            var deskBounds = BoundsIn(desk.transform);
            bool sideOn = deskBounds.size.z > deskBounds.size.x;
            if (sideOn) desk.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            desk.transform.localScale = sideOn
                ? new Vector3(0.76f / deskBounds.size.x, 0.82f / deskBounds.size.y, 1.78f / deskBounds.size.z)
                : new Vector3(1.78f / deskBounds.size.x, 0.82f / deskBounds.size.y, 0.76f / deskBounds.size.z);
            desk.transform.localPosition = rotationRoot - room.InverseTransformVector(desk.transform.TransformVector(
                new Vector3(deskBounds.center.x, deskBounds.min.y, deskBounds.center.z)));
            AssignPolyHavenMats(desk, mats["metal_office_desk"], null);
            BuildDetail("Workbench_Collision", room, new Vector3(-0.95f, 0.405f, -2.02f),
                new Vector3(1.77f, 0.81f, 0.73f), mats["PanelDark"], true).GetComponent<Renderer>().enabled = false;

            var console = InstantiateFbx("Assets/Environment/Original/Terminal/Security_Console.fbx", "Awakening_Security_Console",
                room, new Vector3(-1.18f, 0.82f, -2.13f), Quaternion.identity, Vector3.one, true);
            foreach (var renderer in console.GetComponentsInChildren<MeshRenderer>(true))
            {
                string name = renderer.gameObject.name;
                renderer.sharedMaterial = name.Contains("Frame") || name.Contains("Surround") ? mats["metal_office_desk"] :
                    name.Contains("Fastener") ? mats["RustedMetal"] :
                    name.Contains("Keycap") || name.Contains("Spacebar") ? mats["PanelSteel"] : mats["PanelDark"];
            }
            Transform screen = CreateGroup("Terminal_Physical_Glass_Surface", room).transform;
            screen.localPosition = new Vector3(-1.18f, 1.222f, -1.909f);
            screen.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var glow = CreateFinaleLight(room, "Security_Monitor_Green_Glow", screen.localPosition + new Vector3(0,0,.10f), new Color(.23f,.78f,.43f), .34f * GeneralLightingGain, 1.35f);
            glow.type = LightType.Spot;
            glow.transform.rotation = Quaternion.LookRotation(-screen.forward + Vector3.down * .4f, Vector3.up);
            glow.spotAngle = 110f; glow.innerSpotAngle = 70f;
            glow.shadows = LightShadows.Hard;
            var consoleTrigger = screen.gameObject.AddComponent<BoxCollider>();
            consoleTrigger.size = new Vector3(0.78f, 0.49f, 0.018f);
            consoleTrigger.isTrigger = true;
            var terminalApproach = screen.gameObject.AddComponent<InteractionTarget>();
            terminalApproach.Configure(screen, PreferredInteractionHand.Either, "", 1f, 0f, 1f);
            terminalApproach.ConfigurePhysicalContact(2.15f, 0.83f, HandGripProfile.Device);
            var stand = CreateGroup("View_Console_Stand", room).transform;
            stand.localPosition = new Vector3(-1.15f, 0.01f, -0.91f);
            terminalApproach.ConfigureApproach(stand, null);
            terminalApproach.ConfigureContactHousing(console.transform);
            var computer = screen.gameObject.AddComponent<FestekSecurityTerminal>();

            var door = BuildChapterTwoSecurityDoor(mats, room);
            BuildUndergroundFacility(mats, room, door, objective, voices);
            var dock = BuildAccessDock(mats, room, "Workbench_Feştek_Dock", new Vector3(-0.34f, 0.95f, -1.67f), 0.52f,
                "Feştek’i terminale yerleştir.");
            dock.RetainDeviceForUpgrade();
            var speaker = CreateAudioEmitter(room, "Terminal_Physical_Speaker", screen.localPosition, 0.94f, 4.5f, "Interactions");
            var motor = CreateAudioEmitter(room, "Terminal_Cooling_Fan", new Vector3(-1.2f, 0.97f, -2.22f), 0.85f, 3.5f, "Environment");
            motor.clip = FinaleAudio("Amb_Interior_RoomTone");
            motor.volume = 0.13f;
            motor.loop = true;
            computer.Configure(dock, door, terminalApproach, screen, speaker, motor,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Environment/Original/Terminal/Festek_Projection.png"), objective);
            AddTerminalCable(room, mats["PanelDark"], new Vector3(-1.48f, 0.96f, -2.33f),
                new Vector3(-1.59f, 0.84f, -2.42f), new Vector3(-1.72f, 0.78f, -2.48f),
                new Vector3(-1.79f, 0.36f, -2.50f), new Vector3(-1.86f, 0.12f, -2.50f));
            AddTerminalCable(room, mats["PanelDark"], new Vector3(-1.03f, 0.845f, -2.32f),
                new Vector3(-0.77f, 0.834f, -2.31f), new Vector3(-0.42f, 0.837f, -2.06f),
                new Vector3(-0.35f, 0.91f, -1.81f));
            return computer;
        }

        // CC0 Poly Haven industrial sconces already imported with PBR maps.
        // Keep the authored mesh and its finish, rather than replacing it with a box.
        private static void MountLicensedLamp(Transform parent,string asset,Vector3 at,float span)
        {
            var model=AddProp(parent,asset,at,0f,span,false);
            if(model==null) throw new System.InvalidOperationException("Missing licensed lamp: "+asset);
            model.transform.localPosition += at-parent.InverseTransformPoint(model.GetComponentInChildren<Renderer>().bounds.center);
            foreach(var part in model.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(part.gameObject,0);
            foreach(var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        internal const string SocketWashName = "Socket_Concealed_Wash";
        internal const float SocketWashIntensity = .28f;
        internal const float SocketWashRange = .56f;

        private static void AddConcealedSocketWash(Transform mouth)
        {
            // Aim across the face from the recessed upper edge. Keep the offsets in metres
            // as sockets are imported at different scales. The mouth carries the light with the leaf.
            var root = CreateGroup(SocketWashName, mouth);
            Vector3 source = mouth.position + mouth.up * .115f - mouth.forward * .105f;
            Vector3 face = mouth.position - mouth.up * .065f + mouth.forward * .025f;
            root.transform.SetPositionAndRotation(source, Quaternion.LookRotation(face - source, mouth.up));
            var light = root.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(.92f, .96f, 1f);
            light.intensity = SocketWashIntensity;
            light.range = SocketWashRange;
            light.spotAngle = 104f;
            light.innerSpotAngle = 32f;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            light.renderMode = LightRenderMode.Auto;
        }

        private static void AddEmergencyLampLens(Light light,Dictionary<string,Material> mats)
        {
            // The fixture must not rotate when the optical axis changes.
            var parent=light.transform.parent;
            var marker=CreateGroup("Caged_Emergency_Fitting",parent).transform;
            marker.localPosition=light.transform.localPosition+Vector3.up*.10f;
            MountLicensedLamp(marker,"industrial_caged_sconce",Vector3.zero,.30f);
            light.type=LightType.Spot;
            light.spotAngle=105f; light.innerSpotAngle=48f;
            light.transform.rotation=Quaternion.LookRotation(Vector3.down+parent.forward*.16f,Vector3.forward);
        }

        private static void AddTerminalCable(Transform room, Material skin, params Vector3[] points)
        {
            var cable = CreateGroup("Terminal_Shielded_Lead", room).AddComponent<LineRenderer>();
            cable.useWorldSpace = false;
            cable.positionCount = points.Length;
            cable.SetPositions(points);
            cable.startWidth = cable.endWidth = 0.016f;
            cable.numCornerVertices = 4;
            cable.sharedMaterial = skin;
            cable.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static FestekDockEndpoint BuildAccessDock(Dictionary<string, Material> mats, Transform room,
            string name, Vector3 position, float scale, string prompt, SecurityAccessDoor access = null)
        {
            var model = InstantiateFbx("Assets/Environment/Original/Electrical/FestekSocket_Unit.fbx", name, room,
                position, Quaternion.identity, Vector3.one * scale, false);
            ApplyLiftSocketMaterials(model, mats);
            var bounds = BoundsIn(model.transform);
            var trigger = model.AddComponent<BoxCollider>();
            trigger.center = bounds.center;
            trigger.size = bounds.size + Vector3.one * 0.08f;
            trigger.isTrigger = true;
            var seat = BuildSocketAnchors(model.transform, out var mouth);
            var audio = CreateAudioEmitter(model.transform, "Socket_Contact_Audio", Vector3.zero, 0.62f, 5f, "Interactions");
            var socket = model.AddComponent<FestekSocketInteractable>();
            socket.Configure(seat, FindDeep(model.transform, "Socket_StatusLens")?.GetComponent<Renderer>(),
                null, audio, FinaleAudio("SFX_Festek_SocketInsert"), FinaleAudio("SFX_Festek_ButtonClick"));
            socket.ConfigureMouth(mouth);
            var stand = CreateGroup(name + "_Stand", room).transform;
            stand.localPosition = new Vector3(position.x, 0.01f, position.z + (access == null ? 0.60f : 0.69f));
            model.GetComponent<InteractionTarget>().ConfigureApproach(stand, null);
            var endpoint = model.AddComponent<FestekDockEndpoint>();
            endpoint.Configure(socket, audio, prompt, access);
            if (access != null) access.ConfigureAuthorizationSocket(socket);
            return endpoint;
        }

        private static SecurityAccessDoor BuildChapterTwoSecurityDoor(Dictionary<string, Material> mats, Transform room)
        {
            const float x = 1.13f;
            const float z = -2.61f;
            BuildDetail("Security_Wall_Left", room, new Vector3(-0.845f, 1.36f, z), new Vector3(2.71f, 2.74f, 0.24f), mats["Concrete"], true);
            BuildDetail("Security_Wall_Right", room, new Vector3(1.95f, 1.36f, z), new Vector3(0.51f, 2.74f, 0.24f), mats["Concrete"], true);
            BuildDetail("Security_Lintel", room, new Vector3(x, 2.53f, z), new Vector3(1.3f, 0.40f, 0.29f), mats["Concrete"], true);
            var door = CreateGroup("Level_1_Interlocked_Door", room).transform;
            door.localPosition = new Vector3(x, 0, z);
            var leaf = InstantiateFbx("Assets/Environment/Original/Elevator/Elevator_Leaf.fbx", "Security_Reinforced_Sliding_Leaf",
                door, new Vector3(0f, 1.18f, 0.045f), Quaternion.identity, new Vector3(1.24f, 1f, 1f), false);
            ApplyCabMaterials(leaf, mats);
            var plate = leaf.AddComponent<BoxCollider>();
            var fit = BoundsIn(leaf.transform);
            plate.center = fit.center;
            plate.size = fit.size;
            var pocket = CreateGroup("Security_Pocket_Travel", door).transform;
            pocket.localPosition = new Vector3(-1.33f, 1.18f, 0.045f);
            foreach (float side in new[] { -1f, 1f })
                BuildDetail("Door_Machined_Vertical_Track", door, new Vector3(side * 0.633f, 1.19f, 0.156f),
                    new Vector3(0.09f, 2.37f, 0.096f), mats["RustedMetal"]);
            BuildDetail("Door_Recessed_Header_Rail", door, new Vector3(0, 2.31f, 0.164f),
                new Vector3(1.38f, 0.11f, 0.09f), mats["PanelSteel"]);
            BuildDetail("Clearance_Number_Plaque", door, new Vector3(0, 2.50f, 0.149f),
                new Vector3(0.23f, 0.27f, 0.022f), mats["RustedMetal"]);
            var mark = new GameObject("Security_Level_1", typeof(RectTransform), typeof(Canvas));
            mark.transform.SetParent(door, false);
            mark.transform.localPosition = new Vector3(0f, 2.50f, 0.163f);
            mark.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            mark.transform.localScale = Vector3.one * 0.002f;
            var markRect = mark.GetComponent<RectTransform>();
            markRect.sizeDelta = new Vector2(110, 128);
            mark.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var number = new GameObject("Door_Number", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            number.transform.SetParent(mark.transform, false);
            number.rectTransform.sizeDelta = markRect.sizeDelta;
            number.alignment = TextAnchor.MiddleCenter;
            number.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            number.fontSize = 87;
            number.fontStyle = FontStyle.Bold;
            number.raycastTarget = false;
            number.text = "1";
            number.color = new Color(0.84f, 0.81f, 0.69f);
            var state = BuildDetail("Door_Status_Diode", door, new Vector3(0.28f, 2.48f, 0.169f),
                new Vector3(0.085f, 0.029f, 0.03f), CreateSimpleStandardMat("Security_Standby_Lens",
                    new Color(0.69f, 0.17f, 0.09f), 0.08f, 0.45f)).GetComponent<Renderer>();
            state.sharedMaterial.EnableKeyword("_EMISSION");
            var motor = CreateAudioEmitter(door, "Lock_and_Track_Audio", new Vector3(0f, 1.67f, 0.12f), 0.88f, 7f, "Interactions");
            var mechanism = door.gameObject.AddComponent<SecurityAccessDoor>();
            mechanism.Configure(1, false, leaf.transform, pocket, state, motor, FinaleAudio("Finale/Cab_Lock_Bolt"),
                FinaleAudio("SFX_Door_HeavyHingeOpen"));
            BuildAccessDock(mats, room, "Level_1_Authorization_Socket", new Vector3(0.25f, 1.12f, -2.44f), 0.53f,
                "Feştek’i kapı yuvasına yerleştir.", mechanism);
            BuildDetail("Security_Threshold_Floor", room, new Vector3(x, -0.10f, -3.19f),
                new Vector3(1.4f, 0.20f, 1.35f), mats["FloorTiles"], true);
            BuildDetail("Security_Threshold_Soffit", room, new Vector3(x, 2.55f, -3.22f),
                new Vector3(1.37f, 0.31f, 1.39f), mats["Concrete"], true);
            foreach (float side in new[] { -1f, 1f })
                BuildDetail("Security_Threshold_Return", room, new Vector3(x + side * 0.70f, 1.27f, -3.24f),
                    new Vector3(0.19f, 2.58f, 1.28f), mats["Concrete"], true);
            return mechanism;
        }
    }
}
