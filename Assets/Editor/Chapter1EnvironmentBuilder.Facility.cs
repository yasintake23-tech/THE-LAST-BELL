using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const float GeneralLightingGain = 1.30f;
        private const float ServiceLightingGain = 1.40f;
        private const float ReceptionLightingGain = 1.40f;
        private const float DraggingLightingGain = 1.45f;

        private const string FacilityProps = "Assets/Environment/External/Facility/";
        private const string MascotAssets = "Assets/Environment/Original/Facility/Mascot/";

        private static void BuildUndergroundFacility(Dictionary<string, Material> mats, Transform room, SecurityAccessDoor access,
            ChapterObjectiveManager objective, ChapterDialogue voices)
        {
            Transform root = CreateGroup("ChapterII_Underground_Facility", room).transform;
            root.localPosition = new Vector3(1.13f, 0f, -3.865f);
            root.localRotation = Quaternion.Euler(0, 180, 0);
            Material shell = mats["Concrete"];
            Material pavement = mats["FloorTiles"];
            Material steel = mats["PanelSteel"];
            Material edge = mats["PanelDark"];
            Material guide = CreateSimpleStandardMat("Facility_Aged_Ochre", new Color(.52f, .37f, .14f), .08f, .28f);
            Material lit = CreateSimpleStandardMat("Facility_Fluorescent_Glass", new Color(.65f, .72f, .64f), .12f, .35f);
            lit.EnableKeyword("_EMISSION");
            lit.SetColor("_EmissionColor", new Color(.37f, .47f, .37f));
            Material red = mats["PanelRed"];

            Material stain = FloorWear("Service_Stain", new Color(.31f, .22f, .12f, .53f));
            Material crack = FloorWear("Floor_Crack", new Color(.16f, .13f, .12f, .67f));

            // Service bay surfaces need their own repeats rather than sharing a
            // full wall/floor texture scale with the elevator and reception.
            var serviceWall = Tiled("V23_OldServiceWall",shell,new Vector2(6.28f/1.8f,3.73f/1.8f),shell.color);
            var serviceFloor = Tiled("V23_OldServiceFloor",pavement,new Vector2(4.98f/1.5f,6.2454f/1.5f),pavement.color);
            var serviceRoof = Tiled("V23_OldServiceRoof",shell,new Vector2(4.98f/2.4f,6.28f/2.4f),shell.color);
            foreach (var surface in new[] {serviceWall,serviceFloor,serviceRoof})
            {
                if (surface.HasProperty("_GlossMapScale")) surface.SetFloat("_GlossMapScale",.65f);
                UnityEditor.EditorUtility.SetDirty(surface);
            }
            Transform service = CreateGroup("ChapterII_Service_Corridor",root).transform;
            for (int bay = 0; bay < 11; bay++)
            {
                float z = 3.1227f + bay * 6.2454f;
                BuildDetail("Service_Concrete_Floor", service, new Vector3(0, -.11f, z), new Vector3(4.98f, .22f, 6.2454f), serviceFloor, true);
                BuildDetail("Utility_Ceiling_Slab", service, new Vector3(0, 3.86f, z), new Vector3(4.98f, .26f, 6.28f), serviceRoof, true);
                BuildDetail("Expansion_Joint", service, new Vector3(0, .003f, z - 3.04f), new Vector3(4.66f, .006f, .024f), edge);
                foreach (int side in new[] { -1, 1 })
                {
                    BuildDetail("Concrete_Wall_Bay", service, new Vector3(side * 2.46f, 1.85f, z), new Vector3(.24f, 3.73f, 6.28f), serviceWall, true);
                    BuildDetail("Wall_Reinforcement", service, new Vector3(side * 2.27f, 1.86f, z - 2.96f), new Vector3(.12f, 3.72f, .27f), steel);
                    BuildDetail("Flush_Cable_Tray", service, new Vector3(side * 2.20f, 3.35f, z), new Vector3(.34f, .12f, 6.28f), edge);
                    Pipe(service, "Water_Main", new Vector3(side * 2.13f, 3.57f, z - 3.14f), new Vector3(side * 2.13f, 3.57f, z + 3.14f), .062f, mats["RustedMetal"]);
                    Pipe(service, "Electrical_Conduit", new Vector3(side * 2.24f, 3.05f, z - 3.14f), new Vector3(side * 2.24f, 3.05f, z + 3.14f), .022f, steel);
                    BuildDetail("Aged_Floor_Guide", service, new Vector3(side * 1.51f, .003f, z), new Vector3(.037f, .007f, 5.82f), guide);
                    if (bay < 10)
                    {
                        Transform recess = CreateGroup($"Sealed_Bay_{bay + 1:00}_{side}", service).transform;
                        recess.localPosition = new Vector3(side * 2.265f, 0, z + side * .49f);
                        recess.localRotation = Quaternion.Euler(0, side * 90f, 0);
                        BuildSealedPortal(recess, mats, $"{bay + 2:00}{(side < 0 ? "A" : "B")}", 1.23f, 2.18f);
                    }
                }
                AddPractical(service, new Vector3((bay % 2 == 0 ? -.72f : .72f), 3.69f, z), lit, edge, true,
                    bay % 3 == 0 ? new Color(.90f, .83f, .66f) : new Color(.76f, .85f, .83f), bay == 10 ? .80f : (bay % 2 == 0 ? .57f : .38f), 7.5f, focused: true, lightGain: ServiceLightingGain);
                if (bay % 2 == 0)
                    MountWallProp(service, "security_camera_02", new Vector3(-2.12f, 3.03f, z - 2.2f), 34f + bay * 6f, .38f, 2.34f, steel);
                if (bay % 3 == 0)
                    MountWallProp(service, "korean_fire_extinguisher_01", new Vector3(2.20f, .64f, z + 2.41f), -90f, .56f, 2.34f, steel);
                if (bay % 3 == 1)
                    AddProp(service, "industrial_storage_cart", new Vector3(1.85f, 0, z + 2.22f), 92f, .99f, true);
                if (bay % 4 == 2)
                    AddProp(service, "metal_tool_chest", new Vector3(-1.97f, 0, z - 2.05f), 90f, 1.10f, true);
                if (bay % 4 == 3)
                    AddProp(service, "drawer_cabinet", new Vector3(1.99f, 0, z + 2.12f), -90f, 1.34f, true);
                if (bay % 3 == 2)
                    FacilitySign(service, new Vector3(-2.328f, 2.42f, z + 1.95f), -90f,
                        bay % 2 == 0 ? "YETKİSİZ GİRİLMEZ" : "SERVİS GÜZERGÂHI", .049f, edge);
                FloorMark(service, new Vector3(bay % 2 == 0 ? -1.40f : 1.33f, .004f, z + .92f), new Vector2(1.6f, .91f), 34f * bay, stain);
                if (bay % 3 == 1)
                    FloorMark(service, new Vector3(.38f, .005f, z - 1.13f), new Vector2(1.94f, 1.02f), 51f * bay, crack);
                if (bay % 2 == 1)
                    Louver(service, new Vector3(2.316f, 2.82f, z - 1.9f), -90f, .54f, .25f, edge, steel);
            }

            AddFacilityAmbience(service, new Vector3(-1.9f, 2.67f, 12f), "Amb_Interior_RoomTone", .18f, 17f);
            AddFacilityAmbience(service, new Vector3(1.9f, 2.67f, 39f), "SFX_Fluorescent_HumLoop", .11f, 14f);
            AddFacilityAmbience(service, new Vector3(-1.9f, 2.67f, 58f), "Amb_Interior_RoomTone", .16f, 18f);

            AddPolishAmbience(service, new Vector3(2f, 2.85f, 25f), "Facility_Airflow", .18f, 18f);
            AddPolishAmbience(service, new Vector3(-2f, 3.20f, 52f), "Facility_Electrical", .13f, 16f);
            AddLocalizedCreak(service, new Vector3(-2.14f, 2.8f, 44f));
            foreach (int sign in new[] { -1, 1 })
                BuildDetail("Threshold_Concrete_Shoulder", service, new Vector3(sign * 1.52f, 1.85f, .10f),
                    new Vector3(1.78f, 3.70f, .30f), shell, true);
            BuildDetail("Threshold_Header", service, new Vector3(0, 3.10f, .10f), new Vector3(1.28f, 1.20f, .28f), shell, true);
            FacilitySign(service, new Vector3(0, 2.78f, .32f), 180f, "HARPUT  /  TEKNİK SERVİS", .073f, edge);

            DressWalkway(service, 2.32f, 4.20f, 13.05f);
            const float liftZ = 71.74f;
            Transform cabin = CreateGroup("Freight_Cabin", root).transform;
            cabin.localPosition = new Vector3(0, 0, liftZ);
            BuildDetail("Freight_Floor", cabin, new Vector3(0, -.11f, 0), new Vector3(7.20f, .22f, 6.08f), steel, true);
            BuildDetail("Freight_Roof", cabin, new Vector3(0, 4.05f, 0), new Vector3(7.22f, .22f, 6.07f), edge, true);
            var freightLighting = CreateGroup("Freight_Operational_Lighting", cabin).transform;
            foreach (int side in new[] { -1, 1 })
            {
                BuildDetail("Freight_Steel_Wall", cabin, new Vector3(side * 3.54f, 2, 0), new Vector3(.18f, 4, 6.04f), steel, true);
                foreach (float offset in new[] { -2.75f, -.85f, 1.12f, 2.75f })
                    BuildDetail("Freight_Gusset", cabin, new Vector3(side * 3.42f, 1.94f, offset), new Vector3(.14f, 3.88f, .20f), edge);
                Pipe(cabin, "Freight_Hydraulic_Line", new Vector3(side * 3.27f, 3.66f, -2.92f), new Vector3(side * 3.27f, 3.66f, 2.92f), .075f, mats["RustedMetal"]);
                Louver(cabin, new Vector3(side * 3.43f, 2.95f, 1.24f), -side * 90f, .85f, .41f, edge, steel);
                AddPractical(freightLighting, new Vector3(side * 1.58f, 3.91f, 0), lit, edge, true,
                    side < 0 ? new Color(.90f, .83f, .68f) : new Color(.73f, .83f, .84f), 1.42f, 6.8f, focused: true, lightGain: 1f);
            }
            DressCabAtmosphere(cabin, true);
            var entry = BuildFreightPortal(cabin, -2.98f, true, mats);
            var exit = BuildFreightPortal(cabin, 2.98f, false, mats);
            var containment = CabinCollider(cabin, "Freight_Closing_Safety", new Vector3(0, 1.53f, -2.77f), new Vector3(3.21f, 3.06f, .12f));
            containment.enabled = false;
            FacilitySign(cabin, new Vector3(0, 3.34f, -3.15f), 0, "YÜK ASANSÖRÜ  •  AZAMİ 3200 KG", .092f, edge);
            var display = FacilitySign(cabin, new Vector3(0, 3.29f, 2.74f), 0, "—", .22f, edge, true);
            var floors = display.gameObject.AddComponent<FacilityFloorIndicator>();
            var frames = new Texture2D[7];
            frames[0] = SignTexture("—");
            for (int floor = 1; floor < frames.Length; floor++) frames[floor] = SignTexture($"−{floor}");
            floors.Configure(display, frames);

            var power = BuildAccessDock(mats, cabin, "Freight_Power_Dock", new Vector3(3.22f, 1.32f, -1.48f), .68f,
                "Feştek’i asansörün güç yuvasına tak.");
            Transform machine = power.transform;
            power.Socket.RequireMeasuredSeat();
            var freightMouth = power.Socket.SocketMouth;
            power.Socket.InsertionAnchor.position = freightMouth.position + freightMouth.forward * .026f;
            Transform stand = FindDeep(cabin, "Freight_Power_Dock_Stand");
            // +Z is the front of the imported socket. Point it toward the cabin's centre.
            machine.localRotation = Quaternion.Euler(0, -90f, 0);
            stand.localPosition = new Vector3(2.37f, .01f, -1.48f);
            AddProp(cabin, "metal_tool_chest", new Vector3(-2.93f, 0, -1.76f), 85f, 1.03f, true);
            MountWallProp(cabin, "korean_fire_extinguisher_01", new Vector3(3.28f, .58f, 1.57f), -90f, .55f, 3.45f, steel);
            FacilitySign(cabin, new Vector3(3.416f, 1.90f, -1.48f), 90f, "YARDIMCI BESLEME", .055f, edge);
            var show = BuildFacilityMascot(cabin, voices);
            var box = show.GetComponent<BoxCollider>();
            var buttonMount = CreateGroup("Freight_Start_Panel", show.transform).transform;
            buttonMount.localPosition = box.center + new Vector3(.34f, box.size.y * .5f + .065f, box.size.z * .49f);
            buttonMount.localRotation = Quaternion.Euler(90,0,0);
            BuildDetail("Cast_Start_Plate", buttonMount, Vector3.zero, new Vector3(.27f, .34f, .12f), steel);
            var illuminatedRed=CreateSimpleStandardMat("Freight_Start_Luminous_Red",new Color(.78f,.075f,.035f),.06f,.42f,new Color(.95f,.065f,.025f)*.85f);
            var cap = Pipe(buttonMount, "Red_Start_Cap", new Vector3(0, 0, -.12f), new Vector3(0, 0, -.054f), .072f, illuminatedRed);
            CreateFinaleLight(buttonMount,"Start_Button_Red_Glow",new Vector3(0,0,-.17f),new Color(1f,.12f,.04f),.38f,.85f);
            var point = CreateGroup("Button_Grip_Contact", cap.transform).transform;
            point.position = buttonMount.TransformPoint(new Vector3(0, 0, -.121f));
            point.rotation = buttonMount.rotation * Quaternion.Euler(0, 180, 0);
            var reach = buttonMount.gameObject.AddComponent<InteractionTarget>();
            reach.Configure(point, PreferredInteractionHand.Right, "", .88f, .54f, 1f);
            reach.ConfigurePhysicalContact(2.15f, .65f, HandGripProfile.Button);
            reach.ConfigureContactHousing(show.transform);
            reach.ConfigureGuidedTouch(.53f);
            reach.ConfigureHandTiming(.74f, .10f, .84f, .80f);
            var buttonStand = CreateGroup("Freight_Button_Stand", cabin).transform;
            buttonStand.position = point.position + show.transform.forward * .62f;
            buttonStand.localPosition = new Vector3(buttonStand.localPosition.x, .01f, buttonStand.localPosition.z);
            reach.ConfigureApproach(buttonStand, null);
            var prompt = buttonMount.gameObject.AddComponent<BoxCollider>();
            prompt.center = new Vector3(0,0,-.19f); prompt.size = new Vector3(.45f, .51f, .48f); prompt.isTrigger = true;
            FacilitySign(show.transform, box.center + new Vector3(.34f, box.size.y * .5f - .12f, box.size.z * .5f + .012f), 180, "HAREKET", .045f, edge);
            var amberA = CreateFinaleLight(cabin, "Cabin_Emergency_A", new Vector3(2.9f, 2.99f, -2.20f), new Color(1f, .21f, .10f), .65f, 4.5f);
            var amberB = CreateFinaleLight(cabin, "Cabin_Emergency_B", new Vector3(-2.9f, 2.99f, 2.20f), new Color(1f, .21f, .10f), .61f, 4.5f);
            AddEmergencyLampLens(amberA,mats);
            AddEmergencyLampLens(amberB,mats);
            var motor = CreateAudioEmitter(cabin, "Freight_Shaft_Motor", new Vector3(0, 3.35f, .85f), 1.8f, 13f, "Environment");
            // Mascot lighting comes from its powered physical cabin fixtures.
            var rails = CreateAudioEmitter(cabin, "Rail_Load", new Vector3(-3.03f, .7f, 1.4f), 2f, 9f, "Environment");
            rails.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/Lift_Rail_Load.wav");
            rails.loop = true;
            var controller = buttonMount.gameObject.AddComponent<FacilityLift>();
            controller.Configure(access, power, reach, cap.transform, entry, exit, floors, new[] { amberA, amberB }, motor, rails,
                FinaleAudio("Finale/Cab_Door_Shut"), AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/Freight_Motor.wav"),
                FinaleAudio("Finale/Cab_Lock_Bolt"), show, objective, cabin, containment);
            controller.ConfigureOperationalLighting(freightLighting);
            var receptionInterlock = CabinCollider(cabin, "Reception_Closing_Interlock",
                new Vector3(0, 1.60f, 3.067f), new Vector3(3.24f,3.20f,.12f));
            receptionInterlock.enabled = false;
            controller.ConfigureReceptionInterlock(receptionInterlock);
            var reception = BuildReception(root, cabin, liftZ + 3.04f, mats, lit, guide, stain, crack, objective);
            controller.ConfigureSectors(service.gameObject,reception.gameObject);
            BuildMatenLighting(root, room, service, reception, mats, voices, objective);
            BuildForgottenTransit(reception, mats, voices, objective);
            access.ConfigureFollowingSector(root.gameObject);
            reception.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            foreach (var renderer in cabin.GetComponentsInChildren<Renderer>(true))
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & ~StaticEditorFlags.BatchingStatic);
        }

        private static void BuildMatenLighting(Transform facility, Transform awakeningRoom, Transform service, Transform reception,
            Dictionary<string, Material> mats, ChapterDialogue voices, ChapterObjectiveManager objective)
        {
            var layout = new List<MatenLighting.Circuit>();
            var assigned = new HashSet<Light>();
            var diffusers = new HashSet<Renderer>();
            var terminals = reception.GetComponentsInChildren<HattesTerminal>(true);
            var receptionTerminal = terminals.First(terminal => terminal.name.Contains("Reception"));
            Transform maintenance = FindDeep(reception, "Hattes_Maintenance_Archive");
            Transform classroom = FindDeep(reception, "Classroom_Interior");
            Transform administration = FindDeep(reception, "East_Future_Clearance");
            Transform conference = FindDeep(reception, "ChapterII_Conference_Hall");
            Transform workshop = FindDeep(reception, "ChapterII_Hattes_Workshop");
            // Reserve nested circuits first, then start the live relay sequence in reception.
            Add(workshop);
            Add(conference);
            Add(maintenance);
            Add(administration);
            Add(classroom);
            Add(reception, receptionCircuit: true);
            var receptionCircuit = layout[layout.Count - 1];
            layout.RemoveAt(layout.Count - 1);
            layout.Insert(0, receptionCircuit);
            Add(service);
            Add(awakeningRoom, directOnly: true);

            var lighting = facility.gameObject.AddComponent<MatenLighting>();
            lighting.Configure(layout.ToArray(),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Power_RelayThunk.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Fluorescent_FlickerStart.wav"));
            receptionTerminal.ConfigureMaten(lighting, BuildMatenFirstContact(reception, mats, lighting, voices, objective));

            void Add(Transform area, bool receptionCircuit = false, bool directOnly = false)
            {
                if (area == null) throw new InvalidOperationException("Missing MATEN lighting circuit area.");
                var lamps = area.GetComponentsInChildren<Light>(true)
                    .Where(lamp => (lamp.name == "Fluorescent_Practical" || lamp.name == "Wall_Sconce_Practical" ||
                        lamp.name == "Reception_Operational_Practical" || lamp.name == "Awakening_Practical") &&
                        (!directOnly || lamp.transform.parent == area) && assigned.Add(lamp)).ToArray();
                if (lamps.Length == 0) return;
                var surfaces = area.GetComponentsInChildren<Renderer>(true)
                    .Where(renderer => renderer.name == "Fluorescent_Tube" && renderer.sharedMaterial != null &&
                        renderer.sharedMaterial.IsKeywordEnabled("_EMISSION") && !directOnly && diffusers.Add(renderer)).ToArray();
                Vector3 relayPosition = receptionCircuit ? new Vector3(0f, 1.6f, 10.9f) :
                    area.InverseTransformPoint(lamps[0].transform.position);
                layout.Add(new MatenLighting.Circuit
                {
                    Lamps = lamps,
                    Baseline = lamps.Select(lamp => lamp.intensity * (receptionCircuit && lamp.name == "Fluorescent_Practical"
                        ? ReceptionLightingGain : 1f)).ToArray(),
                    Diffusers = surfaces,
                    DiffuserGain = receptionCircuit ? ReceptionLightingGain : 1f,
                    RequiresReceptionPower = receptionCircuit,
                    Relay = CreateAudioEmitter(area, "Maten_Relay", relayPosition, 2.1f, 15f, "Environment")
                });
            }
        }

        private static Transform[] BuildFreightPortal(Transform cabin, float z, bool entrance, Dictionary<string, Material> mats)
        {
            var panels = new Transform[2];
            Material steel = mats["PanelSteel"];
            foreach (int side in new[] { -1, 1 })
            {
                float direction = entrance ? 1f : -1f;
                float track = z + direction * .19f;
                BuildDetail("Freight_Pocket_Back", cabin, new Vector3(side * 2.53f, 1.6f, track - direction * .152f),
                    new Vector3(2.01f, 3.20f, .10f), steel, true);
                BuildDetail("Freight_Pocket_Face", cabin, new Vector3(side * 2.50f, 1.6f, track + direction * .161f),
                    new Vector3(2.08f, 3.20f, .10f), steel, true);
                BuildDetail("Freight_Pocket_End_Cap", cabin, new Vector3(side * 3.467f, 1.60f, track),
                    new Vector3(.14f, 3.20f, .39f), steel, true);
                BuildDetail("Freight_Captive_Guide", cabin, new Vector3(side * 1.516f, 1.56f, track + direction * .111f),
                    new Vector3(.084f, 3.152f, .025f), mats["RustedMetal"]);
                var leaf = CreateGroup(entrance ? "Shaft_Entry_Leaf" : "Reception_Exit_Leaf", cabin).transform;
                leaf.localPosition = new Vector3(side * (entrance ? 2.48f : .78f), 0, track);
                BuildDetail("Sealed_Heavy_Panel", leaf, new Vector3(side * .045f, 1.56f, 0),
                    new Vector3(1.65f, 3.12f, .13f), mats["PanelDark"], true);
                for (int rib = 0; rib < 7; rib++)
                    BuildDetail("Pressed_Locking_Rib", leaf, new Vector3(-.62f + rib * .205f, 1.60f, direction * .075f),
                        new Vector3(.045f, 2.74f, .030f), steel);
                foreach (Transform moving in leaf.GetComponentsInChildren<Transform>())
                    GameObjectUtility.SetStaticEditorFlags(moving.gameObject, 0);
                panels[side < 0 ? 0 : 1] = leaf;
            }
            float interior = entrance ? 1f : -1f;
            BuildDetail("Heavy_Crosshead", cabin, new Vector3(0, 3.566f, z), new Vector3(7.10f, .93f, .47f), steel, true);
            BuildDetail("Freight_Head_Track_Interior_Seal", cabin, new Vector3(0, 3.145f, z + interior * .295f),
                new Vector3(3.10f, .10f, .074f), mats["RustedMetal"]);
            BuildDetail("Captured_Bottom_Track", cabin, new Vector3(0, .008f, z), new Vector3(3.19f, .017f, .25f), mats["RustedMetal"]);
            return panels;
        }

        private static Transform BuildReception(Transform root, Transform cabin, float z, Dictionary<string, Material> mats,
            Material lit, Material guide, Material stain, Material crack, ChapterObjectiveManager objective)
        {
            Transform hall = CreateGroup("Central_Reception", root).transform;
            hall.localPosition = new Vector3(0, 0, z);
            Material concrete = mats["Concrete"], steel = mats["PanelSteel"], dark = mats["PanelDark"];
            for (int x = -2; x <= 2; x++)
                for (int row = 0; row < 5; row++)
                    BuildDetail("Reception_Terrazzo_Bay", hall, new Vector3(x * 5.6f, -.11f, 2.60f + row * 5.2f),
                        new Vector3(5.6f, .22f, 5.2f), mats["FloorTiles"], true);
            BuildDetail("Reception_Coffer_Slab", hall, new Vector3(0, 5.52f, 13.02f), new Vector3(28.3f, .31f, 26.2f), concrete, true);
            foreach (int side in new[] {-1, 1})
                BuildDetail("Reception_Far_Wall_Return", hall, new Vector3(side * 7.80f, 2.73f, 26.12f),
                    new Vector3(12.70f, 5.48f, .22f), concrete, true);
            BuildDetail("Reception_Far_Wall_Header", hall, new Vector3(0, 4.33f, 26.12f),
                new Vector3(2.91f, 2.29f, .22f), concrete, true);
            Transform administrationPortal = null;
            Transform classroomPortal = null;
            var receptionSpots = new List<Light>(8);
            var receptionTubes = new List<Renderer>(16);
            var nextRoute = hall.gameObject.AddComponent<ClassroomRoute>();
            nextRoute.ConfigureKeycard(BuildElectricCardDefinition(), BuildElectricCardSurfaces());
            foreach (int side in new[] { -1, 1 })
            {
                if (side < 0)
                {
                    BuildDetail("Classroom_Portal_South_Return",hall,new Vector3(-14.11f,2.73f,6.96f),
                        new Vector3(.22f,5.48f,14.04f),concrete,true);
                    BuildDetail("Classroom_Portal_North_Return",hall,new Vector3(-14.11f,2.73f,20.92f),
                        new Vector3(.22f,5.48f,10.38f),concrete,true);
                    BuildDetail("Classroom_Portal_Upper_Return",hall,new Vector3(-14.11f,4.58f,14.8f),
                        new Vector3(.22f,1.79f,1.69f),concrete,true);
                }
                BuildDetail("Reception_Entry_Return", hall, new Vector3(side * 7.90f, 2.73f, .02f), new Vector3(12.56f, 5.48f, .24f), concrete, true);
                for (int bay = 0; bay < 4; bay++)
                {
                    float p = 4.3f + 5.89f * bay;
                    BuildDetail("Reception_Column", hall, new Vector3(side * 7.75f, 2.70f, p), new Vector3(.78f, 5.40f, .87f), concrete, true);
                    BuildDetail("Steel_Column_Boot", hall, new Vector3(side * 7.75f, .18f, p), new Vector3(.93f, .36f, .95f), steel);
                    BuildDetail("Structural_Truss", hall, new Vector3(side * 7.10f, 5.06f, p), new Vector3(13.81f, .32f, .27f), steel);
                    receptionSpots.Add(AddPractical(hall, new Vector3(side * 5.08f, 5.32f, p), lit, dark, true,
                        side < 0 ? new Color(.74f,.83f,.82f) : new Color(.91f,.83f,.68f), .42f, 8.4f, focused: true, lightGain: 1f, tubeSurfaces: receptionTubes));
                    Pipe(hall, "Reception_Electrical_Main", new Vector3(side * 13.6f, 4.84f, p - 2.80f), new Vector3(side * 13.6f, 4.84f, p + 3.0f), .057f, mats["RustedMetal"]);
                    if (bay < 3)
                        AddProp(hall, "painted_wooden_bench", new Vector3(side * 11.43f, 0, p + 2.23f), side * 90f, 1.72f, true);
                }
                AddProp(hall, "drawer_cabinet", new Vector3(side * 5.70f, 0, 18.4f), 0, 1.48f, true);
                MountWallProp(hall, "security_camera_02", new Vector3(side * 13.70f, 4.45f, 23.6f), side * 115f, .43f, 14f, steel);
                MountWallProp(hall, "korean_fire_extinguisher_01", new Vector3(side * 13.84f, .64f, 2.85f), side * -90f, .56f, 14f, steel);
                MountWallProp(hall, "korean_public_payphone_01", new Vector3(side * 13.75f, .76f, 7.5f), side * -90f, .78f, 14f, steel);
                Louver(hall, new Vector3(side * 13.97f, 3.87f, 21.3f), -side * 90f, 1.36f, .48f, dark, steel);

                Transform portal = CreateGroup(side < 0 ? "West_Classroom_Portal" : "East_Future_Clearance", hall).transform;
                portal.localPosition = new Vector3(side * 13.85f, 0, 14.8f);
                portal.localRotation = Quaternion.Euler(0, side * 90f, 0);
                if (side < 0) classroomPortal = portal;
                else administrationPortal = portal;
            }
            BuildDetail("Reception_Entry_Header", hall, new Vector3(0, 4.34f, 0), new Vector3(3.22f, 2.2f, .24f), concrete, true);
            Transform main = CreateGroup("North_Future_Clearance", hall).transform;
            main.localPosition = new Vector3(0, 0, 25.88f);
            AddReceptionAccess(main, mats, "MERKEZ BLOK");
            var desk = CreateGroup("Staffed_Reception_Counter", hall).transform;
            desk.localPosition = new Vector3(0, 0, 11.89f);
            BuildDetail("Inset_Counter_Platform", desk, new Vector3(0, .055f, .03f), new Vector3(6.58f, .11f, 2.87f), dark);
            BuildDetail("Reception_Counter_Front", desk, new Vector3(0, .54f, -.85f), new Vector3(6.14f, 1.08f, .17f), steel, true);
            BuildDetail("Reception_Counter_Writing_Ledge", desk, new Vector3(0, 1.06f, -.66f), new Vector3(6.25f, .12f, .65f), mats["DarkWood"], true);
            for (int i = -3; i <= 3; i++)
            {
                BuildDetail("Counter_Recessed_Service_Panel", desk, new Vector3(i * .84f, .51f, -.95f), new Vector3(.76f, .64f, .04f), dark);
                BuildDetail("Counter_Rivet", desk, new Vector3(i * .84f, .82f, -.976f), new Vector3(.027f, .029f, .027f), mats["RustedMetal"]);
            }
            foreach (int side in new[] { -1, 1 })
            {
                BuildDetail("Counter_Return", desk, new Vector3(side * 3.03f, .53f, .21f), new Vector3(.17f, 1.06f, 2.22f), steel, true);
                BuildDetail("Counter_Return_Top", desk, new Vector3(side * 3.03f, 1.06f, .21f), new Vector3(.54f, .12f, 2.29f), mats["DarkWood"], true);
                ExistingProp(desk, "desk_lamp_arm_01", "Reception_Task_Lamp", new Vector3(side * 2.60f, 1.12f, -.54f), side * 35f, .51f);
                ExistingProp(desk, "office_notepads", "Visitor_Sign_In_Sheets", new Vector3(side * 1.77f, 1.12f, -.66f), side * 12f, .36f);
                ExistingProp(desk, "painted_wooden_chair_01", "Reception_Staff_Chair", new Vector3(side * 1.39f, .11f, .79f), 12f - side * 12f, .91f);
            }
            var console = InstantiateFbx("Assets/Environment/Original/Terminal/Security_Console.fbx", "Reception_Offline_Monitor", desk,
                new Vector3(-.45f, 1.12f, -.66f), Quaternion.Euler(0, 180, 0), Vector3.one * .76f, true);
            ApplyCabMaterials(console, mats);
            DressFacilityV11(root, cabin, hall, desk);
            DressReceptionAtmosphere(hall, desk);
            var service = BuildAdministration(hall, administrationPortal, desk, mats, lit, objective, nextRoute, receptionSpots, receptionTubes);
            var wing = BuildClassrooms(classroomPortal, mats, lit, objective);
            Transform reader = MakeCardReader(desk, mats, nextRoute);
            var click = CreateAudioEmitter(reader, "Electric_Keycard_Reader_Click", Vector3.zero, .75f, 10f, "Interactions");
            click.clip = FinaleAudio("Finale/Cab_Door_Unlock");
            if (click.clip == null) click.clip = FinaleAudio("Finale/Cab_Lock_Bolt");
            nextRoute.Configure(administrationPortal, service.entry, service.hinge, service.audio, wing.lamp.transform,
                wing.lamp, wing.door, click, wing.chase, objective, wing.sector);
            WireSectorRetirement(hall, administrationPortal, wing.sector, wing.door, wing.lamp);
            AddProp(hall, "portable_welding_cart", new Vector3(-11.63f, 0, 21.12f), 20f, 1.38f, true);
            AddProp(hall, "industrial_storage_cart", new Vector3(11.09f, 0, 22.47f), 110f, 1.11f, true);
            AddProp(hall, "metal_tool_chest", new Vector3(10.08f, 0, 24.29f), 0, 1.34f, true);
            FacilitySign(desk, new Vector3(0, .59f, -.99f), 0, "HARPUT / KARŞILAMA", .082f, dark);
            FacilitySign(hall, new Vector3(-4.39f, 3.33f, .157f), 180, "MERKEZ KARŞILAMA\nİdare   •   Derslikler   •   Merkez Blok", .085f, dark);
            FacilitySign(hall, new Vector3(4.70f, 1.70f, .158f), 180, "ZİYARETÇİ TALİMATLARI\nKayıt için karşılama bankosuna başvurun.\nGüvenlik kapıları yetki gerektirir.", .052f, dark);
            for (int row = 0; row < 4; row++)
                BuildDetail("Reception_Walkway_Marking", hall, new Vector3(-5.4f, .003f, 5.1f + row * 3.4f), new Vector3(.060f, .007f, 1.97f), guide);
            AddPolishAmbience(hall, new Vector3(-8f, 3.87f, 19f), "Facility_Airflow", .18f, 24f);
            AddPolishAmbience(hall, new Vector3(10f, 4.05f, 6f), "Facility_Electrical", .12f, 17f);
            AddLocalizedCreak(hall, new Vector3(12.82f, 3.08f, 21.4f));
            var reverb = CreateGroup("Reception_Reverb", hall).AddComponent<AudioReverbZone>();
            reverb.transform.localPosition = new Vector3(0, 2f, 13f);
            reverb.reverbPreset = AudioReverbPreset.Stoneroom;
            reverb.minDistance = 7f;
            reverb.maxDistance = 15f;
            AddFacilityAmbience(hall, new Vector3(6.18f, 4.6f, 19f), "Amb_Interior_RoomTone", .14f, 22f);
            FloorMark(hall, new Vector3(-7.2f, .004f, 15.2f), new Vector2(3.1f, 2.10f), 37f, stain);
            FloorMark(hall, new Vector3(8.4f, .004f, 6.7f), new Vector2(2.5f, 1.6f), -13f, stain);
            FloorMark(hall, new Vector3(4.65f, .005f, 19.18f), new Vector2(3.4f, 2f), 12f, crack);
            // Reception starts with the terminal as its local guide.
            return hall;
        }

        private static void AddReceptionAccess(Transform portal, Dictionary<string, Material> mats, string name)
        {
            Transform leaf = BuildSealedPortal(portal, mats, name, 2.8f, 3.12f, true);
            var mechanism = portal.gameObject.AddComponent<SecurityAccessDoor>();
            var hiddenStop = CreateGroup("Unfinished_Area_Lock", portal).transform;
            hiddenStop.localPosition = new Vector3(-3.1f, 0, 0);
            mechanism.Configure(1, true, leaf, hiddenStop, null, null, null, null);
            BuildAccessDock(mats, portal, "Reception_Authorization_Socket", new Vector3(1.68f, 1.20f, -.16f), .62f,
                "Feştek’i güvenlik kapısında kullan.", mechanism).transform.localRotation = Quaternion.Euler(0, 180, 0);
            FindDeep(portal, "Reception_Authorization_Socket_Stand").localPosition = new Vector3(1.68f, .01f, -.86f);
        }

        private static Transform BuildSealedPortal(Transform portal, Dictionary<string, Material> mats, string name, float width, float height,
            bool movable = false)
        {
            Material dark = mats["PanelDark"], steel = mats["PanelSteel"];
            Transform leaf = movable ? CreateGroup("Sealed_Tracked_Leaf", portal).transform : portal;
            BuildDetail("Sealed_Pressed_Steel_Leaf", leaf, new Vector3(0, height * .50f, 0),
                new Vector3(width, height, .094f), dark, true);
            foreach (int side in new[] { -1, 1 })
            {
                BuildDetail("Reinforced_Jamb", portal, new Vector3(side * (width * .5f + .056f), height * .5f, -.034f),
                    new Vector3(.105f, height + .10f, .21f), steel);
                BuildDetail("Door_Stiffener", leaf, new Vector3(side * width * .29f, height * .50f, -.062f),
                    new Vector3(.08f, height * .86f, .055f), steel);
            }
            BuildDetail("Lock_Sill", portal, new Vector3(0, .013f, -.023f), new Vector3(width + .32f, .026f, .28f), steel);
            BuildDetail("Sealed_Headframe", portal, new Vector3(0, height + .04f, -.028f), new Vector3(width + .31f, .15f, .22f), steel);
            BuildDetail("Mechanical_Inspection_Bridge", leaf, new Vector3(0, 1.18f, -.075f), new Vector3(width * .81f, .084f, .10f), steel);
            FacilitySign(leaf, new Vector3(0, height * .75f, -.075f), 0, name, .065f, dark);
            if (movable)
                foreach (Transform moving in leaf.GetComponentsInChildren<Transform>())
                    GameObjectUtility.SetStaticEditorFlags(moving.gameObject, 0);
            return leaf;
        }

        private static void AddLocalizedCreak(Transform parent, Vector3 at)
        {
            var emitter = CreateAudioEmitter(parent, "Structural_Creak", at, 1.8f, 12f, "Environment");
            var detail = emitter.gameObject.AddComponent<FacilityAmbientDetail>();
            detail.Configure(emitter, new[] { FinaleAudio("Finale/Cab_Motor_Fault"), FinaleAudio("Finale/Lock_Rattle") });
        }

        private static void AddPolishAmbience(Transform parent, Vector3 at, string asset, float gain, float range)
        {
            var source = CreateAudioEmitter(parent, asset, at, 1f, range, "Ambience");
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/" + asset + ".wav");
            source.loop = true;
            source.playOnAwake = true;
            source.volume = gain;
        }

        private static void AddFacilityAmbience(Transform parent, Vector3 at, string clip, float volume, float distance)
        {
            var emitter = CreateAudioEmitter(parent, clip, at, 1.2f, distance, "Ambience");
            emitter.clip = FinaleAudio(clip);
            emitter.loop = true;
            emitter.playOnAwake = true;
            emitter.volume = volume;
        }

        private static Material FloorWear(string name, Color color)
        {
            var material = CreateTransparentStandardMat("Facility_" + name, color, 0f, .18f);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Environment/Original/Facility/" + name + ".png");
            return material;
        }

        private static void FloorMark(Transform parent, Vector3 point, Vector2 size, float angle, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = material.name;
            DestroyImmediateIfPresent(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = point;
            quad.transform.localRotation = Quaternion.Euler(0, angle, 0) * Quaternion.Euler(90, 0, 0);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var render = quad.GetComponent<Renderer>();
            render.sharedMaterial = material;
            render.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(quad, StaticEditorFlags.BatchingStatic);
        }

        private static Light AddPractical(Transform parent, Vector3 at, Material tube, Material body, bool powered,
            Color? tone = null, float intensity = 1.09f, float range = 6.70f, bool focused = false,
            float lightGain = GeneralLightingGain, List<Renderer> tubeSurfaces = null)
        {
            var fitting = InstantiateFbx("Assets/Environment/External/Models/mounted_fluorescent_lights/mounted_fluorescent_lights.fbx",
                "Mounted_Ceiling_Fluorescent", parent, at, Quaternion.identity, Vector3.one, true);
            float tubeY=-.048f;
            if(fitting!=null)
            {
                var shape=BoundsIn(fitting.transform);
                var yaw=Quaternion.Euler(0,shape.size.z>shape.size.x?90f:0f,0);
                float scale=1.22f/Mathf.Max(.01f,Mathf.Max(shape.size.x,shape.size.z));
                fitting.transform.localRotation=yaw;fitting.transform.localScale=Vector3.one*scale;
                fitting.transform.localPosition=at+Vector3.up*.04f-yaw*new Vector3(shape.center.x,shape.max.y,shape.center.z)*scale;
                tubeY=.04f-shape.size.y*scale-.026f;
                foreach(var renderer in fitting.GetComponentsInChildren<Renderer>(true))
                {
                    // Preserve the original textured lamp housing material.
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            else throw new System.InvalidOperationException("Missing licensed ceiling fluorescent fixture");
            foreach(float side in new[]{-.063f,.063f})
            {
                var diffuser = Pipe(parent, "Fluorescent_Tube", at + new Vector3(-.52f, tubeY, side),
                    at + new Vector3(.52f, tubeY, side), .018f, powered ? tube : body);
                tubeSurfaces?.Add(diffuser.GetComponent<Renderer>());
            }
            if (powered)
            {
                var light = CreateFinaleLight(parent, "Fluorescent_Practical", at + Vector3.up * Mathf.Min(-.19f,tubeY-.055f), tone ?? new Color(.82f, .88f, .77f), intensity * 1.14f * lightGain, range * 1.04f);
                AimPracticalAtFloor(light, focused ? 108f : 96f, 56f);
                light.shadows = LightShadows.Soft;
                light.shadowResolution = UnityEngine.Rendering.LightShadowResolution.Low;
                return light;
            }
            return null;
        }

        private static void AimPracticalAtFloor(Light light, float opening = 111f, float inner = 65f)
        {
            light.type = LightType.Spot;
            light.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            light.renderMode = LightRenderMode.ForcePixel;
            light.spotAngle = Mathf.Min(opening, 115f);
            light.innerSpotAngle = Mathf.Min(inner, 50f);
        }

        private static GameObject Pipe(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material material)
        {
            Vector3 axis = b - a;
            var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe.name = name;
            DestroyImmediateIfPresent(pipe.GetComponent<Collider>());
            pipe.transform.SetParent(parent, false);
            pipe.transform.localPosition = (a + b) * .5f;
            pipe.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis.normalized);
            pipe.transform.localScale = new Vector3(radius * 2, axis.magnitude * .5f, radius * 2);
            pipe.GetComponent<Renderer>().sharedMaterial = material;
            pipe.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return pipe;
        }

        private static void Louver(Transform parent, Vector3 at, float yaw, float width, float height, Material recess, Material steel)
        {
            var panel = CreateGroup("Stamped_Vent_Assembly", parent).transform;
            panel.localPosition = at; panel.localRotation = Quaternion.Euler(0, yaw, 0);
            BuildDetail("Vent_Back", panel, Vector3.zero, new Vector3(width, height, .06f), recess);
            for (int i = 0; i < 6; i++)
            {
                var slat = BuildDetail("Vent_Drawn_Louvre", panel, new Vector3(0, height * (i - 2.5f) / 6, -.036f),
                    new Vector3(width * .88f, height * .10f, .042f), steel);
                slat.transform.localRotation = Quaternion.Euler(29, 0, 0);
            }
        }

        private static Texture2D SignTexture(string caption)
        {
            using var hash = SHA256.Create();
            string key = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(caption)))
                .Replace("-", "").Substring(0, 16).ToLowerInvariant();
            string path = "Assets/Environment/Original/Facility/Signs/" + key + ".png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null) return texture;

            // The source PNG can exist even when the importer has not exposed a Texture2D.
            // Retry the import, then preserve the actual printed artwork in a persistent asset.
            if (!File.Exists(path))
                throw new InvalidOperationException("Missing printed sign file: " + caption + " (" + path + ")");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null) return texture;

            string fallbackPath = Path.ChangeExtension(path, ".asset");
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(fallbackPath);
            if (texture != null) return texture;
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new InvalidOperationException("Invalid printed sign PNG: " + caption + " (" + path + ")");
            }
            texture.name = key;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.Apply(true, false);
            AssetDatabase.CreateAsset(texture, fallbackPath);
            EditorUtility.SetDirty(texture);
            Debug.LogWarning("Recovered printed sign from source PNG: " + caption);
            return texture;
        }

        private static Renderer FacilitySign(Transform parent, Vector3 at, float yaw, string caption, float size,
            Material backing, bool dynamic = false)
        {
            Transform root = CreateGroup("Mounted_Enamel_Plate", parent).transform;
            root.SetLocalPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            Texture2D ink = SignTexture(caption);
            float height = size * (caption.Count(c => c == '\n') + 1) * 1.75f;
            float width = dynamic ? .58f : Mathf.Min(3.35f, height * ink.width / ink.height);
            if (!dynamic) height = width * ink.height / ink.width;
            BuildDetail("Enamel_Plaque", root, new Vector3(0, 0, .014f),
                new Vector3(width + .018f, height + .018f, .022f), backing);
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "Printed_Enamel";
            DestroyImmediateIfPresent(face.GetComponent<Collider>());
            face.transform.SetParent(root, false);
            face.transform.localPosition = Vector3.back * .001f;
            face.transform.localScale = new Vector3(width, height, 1f);
            var material = CreateSimpleStandardMat("Print_" + ink.name, Color.white, .02f, .22f);
            material.mainTexture = ink;
            EditorUtility.SetDirty(material);
            var renderer = face.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static void FacilityMount(Transform parent, Vector3 center, float wall, Material steel)
        {
            float side = Mathf.Sign(center.x);
            float depth = wall - Mathf.Abs(center.x);
            BuildDetail("Welded_Mounting_Bracket", parent, new Vector3(center.x + side * depth * .5f, center.y, center.z),
                new Vector3(depth + .045f, .111f, .116f), steel);
        }

        private static void MountWallProp(Transform parent, string id, Vector3 at, float yaw, float span, float wall, Material steel)
        {
            AddProp(parent, id, at, yaw, span, false);
            FacilityMount(parent, at + Vector3.up * (span * .47f), wall, steel);
        }

        private static GameObject AddProp(Transform parent, string id, Vector3 at, float yaw, float targetSpan, bool solid)
        {
            string folder = FacilityProps + id + "/";
            var model = PlaceFacilityModel(folder + id + ".fbx", id, parent, at, yaw, targetSpan, solid);
            if (model == null) return null;
            ApplyFacilityFinish(model, id, folder);
            return model;
        }

        private static void ApplyFacilityFinish(GameObject model, string id, string folder)
        {
            string[] sources = Directory.GetFiles(folder).Select(path => path.Replace('\\','/')).OrderBy(path => path).ToArray();
            var diffuse = sources.Where(path => path.Contains("_diff_") && !path.EndsWith(".meta", StringComparison.Ordinal)).ToArray();
            if (diffuse.Length == 0) throw new InvalidOperationException("Missing albedo: " + id);
            string MatchMap(string prefix, string marker) => sources.FirstOrDefault(path =>
                Path.GetFileName(path).StartsWith(prefix + marker, StringComparison.OrdinalIgnoreCase) &&
                !path.EndsWith(".meta", StringComparison.Ordinal));
            var finishes = new Dictionary<string, Material>();
            Material Finish(string path)
            {
                if (finishes.TryGetValue(path, out var found)) return found;
                string stem = Path.GetFileName(path).Split(new[] {"_diff_"}, StringSplitOptions.None)[0];
                var finish = CreateCustomPbrMat("Facility_" + stem, path, MatchMap(stem, "_MetalSmooth"),
                    MatchMap(stem, "_nor_gl"), Color.white, .25f);
                var aoPath = MatchMap(stem, "_AO");
                if (aoPath != null) finish.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath));
                EditorUtility.SetDirty(finish);
                finishes.Add(path, finish);
                return finish;
            }
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string source = (slots[i] != null ? slots[i].name + " " : "") + renderer.name;
                    string best = diffuse.FirstOrDefault(path => Path.GetFileName(path).StartsWith(id + "_diff_", StringComparison.OrdinalIgnoreCase)) ?? diffuse[0];
                    int matched = 0;
                    foreach (string path in diffuse)
                    {
                        string stem = Path.GetFileName(path).Split(new[] {"_diff_"}, StringSplitOptions.None)[0];
                        string part = stem.StartsWith(id + "_", StringComparison.OrdinalIgnoreCase) ? stem.Substring(id.Length + 1) : "";
                        if (part.Length > matched && source.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            matched = part.Length;
                            best = path;
                        }
                    }
                    slots[i] = Finish(best);
                }
                renderer.sharedMaterials = slots;
            }
        }

        private static GameObject ExistingProp(Transform parent, string id, string name, Vector3 at, float yaw, float span, bool solid = false)
        {
            string prefix = "Assets/Environment/External/Models/" + id + "/" + id;
            var model = PlaceFacilityModel(prefix + ".fbx", name, parent, at, yaw, span, solid);
            if (model != null) ApplyFacilityFinish(model, id, Path.GetDirectoryName(prefix));
            return model;
        }

        private static GameObject PlaceFacilityModel(string path, string name, Transform parent, Vector3 at, float yaw, float span, bool solid)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;
            Transform pivot = CreateGroup(name, parent).transform;
            pivot.localRotation = Quaternion.Euler(0, yaw, 0);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            obj.transform.SetParent(pivot, false);
            var bounds = BoundsIn(pivot);
            float size = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (size <= .0001f) throw new InvalidOperationException("Facility prop has no mesh: " + path);
            float scale = span / size;
            pivot.localScale = Vector3.one * scale;
            pivot.localPosition = at - pivot.localRotation * (new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale);
            if (solid)
            {
                var box = pivot.gameObject.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
            }
            foreach (var child in pivot.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.BatchingStatic);
            return pivot.gameObject;
        }

        private const float TifasStandingHeight = 2.95f;

        private static void FitTifasModel(GameObject model, SkinnedMeshRenderer render, float height = TifasStandingHeight)
        {
            float standingHeight = render.bounds.size.y;
            if (standingHeight <= .001f) throw new InvalidOperationException("Tıfas has invalid standing bounds.");
            model.transform.localScale *= height / standingHeight;
        }

        private static FacilityMascot BuildFacilityMascot(Transform cabin, ChapterDialogue voices)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MascotAssets + "Tifas_Mascot.fbx");
            if (prefab == null) throw new InvalidOperationException("The user-supplied mascot production FBX is missing.");
            Transform baseStand = CreateGroup("Tifas_Service_Stage", cabin).transform;
            baseStand.localPosition = new Vector3(0f, 0, .66f);
            baseStand.localRotation = Quaternion.Euler(0, 180, 0);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.transform.SetParent(baseStand, false);
            var render = model.GetComponentInChildren<SkinnedMeshRenderer>();
            if (render == null) throw new InvalidOperationException("Tıfas has no production skin.");
            FitTifasModel(model, render);
            baseStand.position += Vector3.up * (cabin.position.y - render.bounds.min.y);
            var material = CreateCustomPbrMat("Mascot_Original_Casing", MascotAssets + "Mascot_Albedo.png", MascotAssets + "Mascot_MetallicSmoothness.png", null, Color.white, .29f);
            if (material.mainTexture == null || material.GetTexture("_MetallicGlossMap") == null)
                throw new InvalidOperationException("Tıfas texture import failed.");
            material.SetFloat("_GlossMapScale", .95f);
            render.sharedMaterial = material;
            render.quality = SkinQuality.Bone4;
            var collider = baseStand.gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(1.18f, .89f, .88f);
            collider.center = baseStand.InverseTransformPoint(cabin.TransformPoint(new Vector3(0f, .445f, .66f)));
            var speaker = CreateAudioEmitter(baseStand, "Tifas_Internal_Driver", collider.center + Vector3.up * .63f, 2.25f, 11.8f, "Dialogue");
            speaker.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/Rabbit_Welcome.mp3");
            if (speaker.clip == null) throw new InvalidOperationException("The original welcome song is missing.");
            var filter = speaker.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 6500;
            var servo = CreateAudioEmitter(baseStand, "Tifas_Servo_Deck", collider.center + Vector3.up * .83f, 1.0f, 7.2f, "Interactions");
            var mascot = baseStand.gameObject.AddComponent<FacilityMascot>();
            mascot.Configure(model.transform, speaker, servo, voices,
                FinaleAudio("Finale/Cab_Lock_Bolt"), FinaleAudio("SFX_Festek_ButtonClick"), FinaleAudio("Finale/Cab_Motor_Fault"),
                WelcomeTimeline(), AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Audio/Chapter2/Rabbit_Vocal_Envelope.bytes"));
            return mascot;
        }

        private static FacilityMascot.Phrase[] WelcomeTimeline()
        {
            return new[]
            {
                new FacilityMascot.Phrase(2.04f,4.00f,"Hey, hey, hey!",new Vector3(-6,6,0),-8,-4,13,6),
                new FacilityMascot.Phrase(4.18f,5.00f,"Hoş geldiniz!",new Vector3(-9,0,0),-22,-20,2,2),
                new FacilityMascot.Phrase(5.38f,8.82f,"Sizlere burada hizmet vermekten çok hoşlanırız!",new Vector3(-3,-9,-4),-21,-8,5,2),
                new FacilityMascot.Phrase(9.32f,13.36f,"Burası sizin için yapıldı!",new Vector3(4,7,0),-16,-5,12,3),
                new FacilityMascot.Phrase(14.28f,17.92f,"Harput’un en iyi yerinde!",new Vector3(-12,8,3),-29,-8,7,2),
                new FacilityMascot.Phrase(18.88f,23.04f,"İçeri girin, burayı keşfedin!",new Vector3(-2,-13,3),-12,-25,9,2),
                new FacilityMascot.Phrase(23.38f,27.30f,"Bilginiz yoksa sakın korkmayın!",new Vector3(2,11,-4),-10,-11,7,2),
                new FacilityMascot.Phrase(27.30f,30.22f,"Çünkü burası bilgi için!",new Vector3(-2,7,0),-30,-7,20,3),
                new FacilityMascot.Phrase(30.22f,32.48f,"Hep birlikte, hep birlikte!",new Vector3(3,4,3),-18,-20,6,5),
                new FacilityMascot.Phrase(32.86f,36.42f,"Size destek olacağız!",new Vector3(-7,0,0),-22,-24,4,2),
                new FacilityMascot.Phrase(36.88f,41.02f,"Her adımda, her kapıda!",new Vector3(-5,-9,2),-20,-13,8,5),
                new FacilityMascot.Phrase(41.02f,44.82f,"Yanınızda olacağız!",new Vector3(3,0,0),-11,-11,3,0),
                new FacilityMascot.Phrase(46.02f,48.10f,"Şimdi girin!",new Vector3(-4,13,1),-8,-27,8,2),
                new FacilityMascot.Phrase(48.10f,50.30f,"Ve her şeyden arınmış...",new Vector3(7,-7,-3),-11,-8,15,5),
                new FacilityMascot.Phrase(50.30f,55.86f,"Bu yeraltı tesisimizin tadını çıkarın!",new Vector3(-10,0,4),-30,-29,4,4),
                new FacilityMascot.Phrase(56.05f,60.30f,"Whooow! Whoouuuhhh…",new Vector3(7,-4,5),-8,-11,20,4)
            };
        }
    }
}
