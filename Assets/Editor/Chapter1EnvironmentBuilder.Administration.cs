using System;
using System.Collections.Generic;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using UnityEditor;
using UnityEngine;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private static (Transform entry, Transform hinge, AudioSource audio) BuildAdministration(Transform reception, Transform portal, Transform desk,
            Dictionary<string, Material> mats, Material lit, ChapterObjectiveManager objective, ClassroomRoute route, List<Light> receptionSpots, List<Renderer> receptionTubes)
        {
            Material concrete = mats["Concrete"];
            Material metal = mats["PanelSteel"];
            Material dark = mats["PanelDark"];
            // The door frame and its leaf stay on the portal; every interior part moves into
            // one owned group so the sector lifecycle can release it as a unit.
            Transform doorPortal = portal;
            portal = CreateGroup("Administration_Sector_Interior", doorPortal).transform;
            BuildDetail("Administration_Wall_South_Return", reception, new Vector3(14.11f,2.73f,6.63f),
                new Vector3(.22f,5.48f,13.50f),concrete,true);
            BuildDetail("Administration_Wall_North_Return", reception, new Vector3(14.11f,2.73f,21.17f),
                new Vector3(.22f,5.48f,9.84f),concrete,true);
            BuildDetail("Administration_Entrance_Header", reception, new Vector3(14.11f,4.29f,14.8f),
                new Vector3(.22f,2.35f,2.95f),concrete,true);
            Transform leaf = BuildSealedPortal(doorPortal,mats,"İDARECİ KAPISI",2.90f,3.12f,true);
            var pocket = CreateGroup("Administration_Leaf_Travel", doorPortal).transform;
            pocket.localPosition = new Vector3(-3.02f,0,0);
            var lockAudio = CreateAudioEmitter(doorPortal,"Administration_Lock",new Vector3(.7f,1.29f,-.18f),.9f,9f,"Interactions");
            var door = doorPortal.gameObject.AddComponent<SecurityAccessDoor>();
            door.Configure(1,false,leaf,pocket,null,lockAudio,FinaleAudio("Finale/Cab_Lock_Bolt"),FinaleAudio("SFX_Door_HeavyHingeOpen"));
            door.ConfigureAdministration();
            door.ConfigureRetirementAudio(RailSfx("Carriage_Leaf_Closing"), RailSfx("Station_Lock_Seat"));
            var authorization = BuildAccessDock(mats,doorPortal,"Administration_Authorization",new Vector3(1.88f,1.27f,-.20f),.63f,
                "Feştek’i İdareci kapısının yuvasına tak.",door);
            authorization.transform.localRotation = Quaternion.Euler(0,180,0);
            FindDeep(doorPortal,"Administration_Authorization_Stand").localPosition = new Vector3(1.88f,.01f,-.94f);
            authorization.gameObject.SetActive(false);

            var operation = CreateGroup("Administration_Switched_Lighting",portal);
            for (int axis = 0; axis < 4; axis++)
            {
                float z = 3f + axis * 5.85f;
                AddPractical(operation.transform,new Vector3(.48f,3.67f,z),lit,dark,true,
                    new Color(.91f,.86f,.70f),1.08f,7f,true);
            }
            // Reception lighting must outlive the completed administration interior.
            var receptionOperation = CreateGroup("Reception_Switched_Lighting",reception);
            for (int bay = 0; bay < 4; bay++)
            foreach (int side in new[] { -1, 1 })
            {
                if (bay == 2 && side < 0) continue;
                // BuildReception emits fixtures a side at a time. Share the exact optical origin.
                var fixture = receptionSpots[bay + (side < 0 ? 0 : 4)];
                var lamp = CreateFinaleLight(receptionOperation.transform,"Reception_Operational_Practical",
                    receptionOperation.transform.InverseTransformPoint(fixture.transform.position),
                    side<0?new Color(.74f,.83f,.82f):new Color(.91f,.83f,.68f),1.59f * ReceptionLightingGain,9.35f);
                AimPracticalAtFloor(lamp,105f,48f);
                lamp.shadows=LightShadows.Soft;
                lamp.shadowResolution=UnityEngine.Rendering.LightShadowResolution.Low;
            }
            operation.SetActive(false);
            receptionOperation.SetActive(false);
            var computer = MakeHattesTerminal(desk,new Vector3(-.46f,1.12f,-.72f),null,objective, FindDeep(desk, "Reception_Offline_Monitor"));
            computer.ConfigureSystems(receptionOperation,door,authorization.gameObject,portal);
            computer.ConfigureAdministrationLighting(operation);
            computer.ConfigureReceptionFixtures(receptionSpots.ToArray(), receptionTubes.ToArray(), ReceptionLightingGain);
            computer.SetFollowingRoute(route);
            FacilitySign(desk,new Vector3(-.46f,.82f,-.956f),0,"MERKEZİ KONTROL SİSTEMİ",.025f,dark);

            DressWalkway(portal, 2.26f, 2.05f, 4.30f);
            BuildDetail("Administration_Passage_Slab",portal,new Vector3(0,-.13f,12.075f),new Vector3(4.81f,.26f,23.90f),mats["FloorTiles"],true);
            BuildDetail("Administration_Ceiling",portal,new Vector3(0,3.82f,11.99f),new Vector3(4.87f,.22f,24.05f),concrete,true);
            for (int side = -1; side <= 1; side += 2)
            {
                if (side > 0)
                    BuildDetail("Administration_Solid_Return",portal,new Vector3(2.39f,1.85f,11.99f),
                        new Vector3(.22f,3.7f,24.10f),concrete,true);
                else
                {
                    BuildDetail("Administration_Maintenance_Room_Before",portal,new Vector3(-2.39f,1.85f,5.29f),
                        new Vector3(.22f,3.7f,10.64f),concrete,true);
                    BuildDetail("Administration_Maintenance_Room_After",portal,new Vector3(-2.39f,1.85f,18.12f),
                        new Vector3(.22f,3.7f,11.86f),concrete,true);
                }
                Pipe(portal,"Administration_Shielded_Service",new Vector3(side*2.13f,3.44f,.29f),
                    new Vector3(side*2.13f,3.44f,23.83f),.063f,mats["RustedMetal"]);
                BuildDetail("Administration_Cable_Tray",portal,new Vector3(side*1.70f,3.5f,12f),
                    new Vector3(.29f,.15f,23.8f),metal);
                string[] rooms = side < 0 ? new[]{"İDARE 01","ARŞİV","PERSONEL"} : new[]{"İDARE 02","KAYIT","SERVİS"};
                for (int bay = 0; bay < rooms.Length; bay++)
                {
                    if (side < 0 && bay == 1) continue;
                    var sealedDoor = CreateGroup("Administration_Sealed_Office",portal).transform;
                    sealedDoor.SetLocalPositionAndRotation(new Vector3(side*2.23f,0,4.8f+bay*6.6f),
                        Quaternion.Euler(0,side*90,0));
                    BuildSealedPortal(sealedDoor,mats,rooms[bay],1.18f,2.27f);
                }
            }
            DecorV12(portal,"security_camera_02",-2.10f,2.87f,1.98f,.39f,32,wall:2.28f);
            DecorV12(portal,"korean_fire_extinguisher_01",2.08f,.63f,3.01f,.54f,-90,wall:2.28f);
            DecorV12(portal,"metal_toolbox",-2f,0,7.02f,.47f,19);
            DecorV12(portal,"utility_box_01",-1.97f,0,8.13f,.58f,0);
            DecorV12(portal,"power_box_01",2.04f,1.38f,6.16f,.60f,-90,wall:2.28f);
            DecorV12(portal,"metal_trash_can",1.92f,0,9.2f,.57f,-14,true);
            DecorV12(portal,"industrial_storage_cart",-1.79f,0,13.55f,.86f,90,true);
            DecorV12(portal,"cardboard_box_01",-1.98f,0,14.29f,.45f,-6);
            DecorV12(portal,"drawer_cabinet",1.99f,0,16.4f,1.09f,-90,true);
            DecorV12(portal,"medical_box",-2.08f,1.2f,20.7f,.38f,90,wall:2.28f);
            DecorV12(portal,"wall_clock",2.12f,2.21f,21.7f,.35f,-90,wall:2.28f);
            DecorV12(portal,"portable_welding_cart",1.87f,0,22.58f,.86f,-90,true);
            FacilitySign(portal,new Vector3(0,2.72f,.44f),0,"İDARE / RESEPSİYON",.071f,dark);
            AddPolishAmbience(portal,new Vector3(-2f,3f,12f),"Facility_Airflow",.17f,15f);
            var emergencyNavigation=CreateFinaleLight(portal,"Emergency_Navigation",new Vector3(1.4f,2.7f,22.3f),new Color(.91f,.44f,.29f),.14f * GeneralLightingGain,2.5f);
            AddEmergencyLampLens(emergencyNavigation,mats);
            DressAdministrationV121(portal, mats);
            computer.ConfigureWorkshop(BuildConferenceV12(portal,mats,lit,objective));
            return BuildMaintenanceRoom(portal,mats,lit,route);
        }

        private static void PassageDoor(Transform boundary,float width,float height,Dictionary<string, Material> mats,string label)
        {
            Material concrete=mats["Concrete"];
            const float opening=1.25f;
            var motion=CreateClassroomDoor(label,0,0,mats["PaintedWood"],mats,boundary);
            motion.transform.localRotation=Quaternion.identity;
            foreach (int side in new[] {-1,1})
                BuildDetail("Passage_Wall_Return",boundary,new Vector3(side*(width+opening)*.25f,height*.5f,0),
                    new Vector3((width-opening)*.5f,height,.22f),concrete,true);
            BuildDetail("Passage_Lintel_Mass",boundary,new Vector3(0,(height+2.24f)*.5f,0),
                new Vector3(opening,height-2.24f,.21f),concrete,true);
            FacilitySign(boundary,new Vector3(0,2.63f,-.14f),0,label,.083f,mats["PanelDark"]);
        }

        private static HattesTerminal BuildConferenceV12(Transform portal,Dictionary<string, Material> mats,Material lit,ChapterObjectiveManager objective)
        {
            var hall = CreateGroup("ChapterII_Conference_Hall",portal).transform;
            hall.localPosition = Vector3.forward * 24f;
            DressConferenceAtmosphere(hall);
            var rear = CreateGroup("Conference_Entry_Boundary",hall).transform;
            PassageDoor(rear,28,8.1f,mats,"KONFERANS SALONU");
            Material shell=mats["Concrete"], dark=mats["PanelDark"], steel=mats["PanelSteel"];
            for (int section = 0; section < 5; section++)
            {
                float z=3.4f+section*6.8f;
                BuildDetail("Conference_Floor_Bay",hall,new Vector3(0,-.10f,z),new Vector3(28.2f,.20f,6.8f),mats["FloorTiles"],true);
                BuildDetail("Conference_Roof_Bay",hall,new Vector3(0,8.23f,z),new Vector3(28.2f,.28f,6.8f),shell,true);
                foreach (int side in new[] {-1,1})
                {
                    BuildDetail("Conference_Long_Wall",hall,new Vector3(side*14.01f,4.04f,z),
                        new Vector3(.22f,8.10f,6.8f),shell,true);
                    BuildDetail("Ventilation_Trunk",hall,new Vector3(side*10.4f,7.26f,z),new Vector3(1.38f,.48f,6.8f),steel);
                    Pipe(hall,"Conference_Cable_Conduit",new Vector3(side*12.7f,6.85f,z-3.4f),
                        new Vector3(side*12.7f,6.85f,z+3.4f),.072f,mats["RustedMetal"]);
                    for (int rib=0; rib<4; rib++)
                        BuildDetail("Angled_Acoustic_Baffle",hall,new Vector3(side*13.82f,3.78f,z-2.46f+rib*1.64f),
                            new Vector3(.23f,3.29f,1.51f),section%2==0?mats["DarkWood"]:dark);
                    AddPractical(hall, new Vector3(side * 5.91f, 7.65f, z), lit, dark, section != 2 || side > 0,
                        section == 4 ? new Color(.94f,.80f,.62f) : new Color(.72f,.81f,.82f), 1.14f, 11.5f, focused: true);
                }
            }
            var chairs = ExistingProp(hall,"SchoolChair_01","Conference_Seat_Reference",new Vector3(-9.72f,0,6.4f),0,.91f,true);
            if (chairs == null) throw new InvalidOperationException("Missing conference chair.");
            for (int row=0; row<10; row++)
            for (int column=0; column<14; column++)
            {
                if (row==0 && column==0) continue;
                var copy = UnityEngine.Object.Instantiate(chairs,hall.transform,false);
                copy.name="Conference_Seat";
                float x = column<7 ? -9.72f+column*1.16f : 2.76f+(column-7)*1.16f;
                copy.transform.localPosition = chairs.transform.localPosition + new Vector3(x+9.72f,0,row*1.55f);
            }
            BuildDetail("Presentation_Stage",hall,new Vector3(-1.44f,.29f,28.38f),
                new Vector3(17.50f,.58f,7.12f),mats["DarkWood"],true);
            for(int step=0;step<3;step++)
            {
                float rise=.145f*(step+1);
                BuildDetail("Stage_Stair",hall,new Vector3(-6.8f,rise*.5f,24.1f+step*.29f),
                    new Vector3(2.7f,rise,.30f),mats["DarkWood"],true);
            }
            BuildDetail("Presentation_Projection_Frame",hall,new Vector3(-1.44f,4.31f,32.67f),
                new Vector3(9.45f,4.62f,.164f),dark);
            BuildDetail("Projection_Cloth",hall,new Vector3(-1.44f,4.32f,32.56f),
                new Vector3(9.1f,4.29f,.055f),mats["CoursePaper"]);
            FacilitySign(hall,new Vector3(-1.44f,6.92f,32.53f),0,"HARPUT / KONFERANS",.104f,dark);
            DecorV12(hall,"painted_wooden_cabinet",-4.58f,.58f,27.36f,1.19f,0,true);
            DecorV12(hall,"vintage_radio_transceiver",-3.8f,.58f,28.73f,.37f,0);
            BuildDetail("Lectern_Tapered_Base",hall,new Vector3(-3.02f,.64f,27.62f),
                new Vector3(.64f,.12f,.47f),steel,true);
            BuildDetail("Lectern_Front_Enclosure",hall,new Vector3(-3.02f,1.18f,27.72f),
                new Vector3(.51f,1.16f,.12f),mats["DarkWood"],true);
            var plate = BuildDetail("Lectern_Angled_Reading_Surface",hall,new Vector3(-3.02f,1.78f,27.61f),
                new Vector3(.66f,.095f,.49f),mats["DarkWood"]);
            plate.transform.localRotation = Quaternion.Euler(-12,0,0);
            Pipe(hall,"Lectern_Microphone_Gooseneck",new Vector3(-2.83f,1.83f,27.76f),
                new Vector3(-2.83f,2.12f,27.63f),.013f,steel);
            Pipe(hall,"Lectern_Microphone_Capsule",new Vector3(-2.83f,2.12f,27.63f),
                new Vector3(-2.83f,2.14f,27.54f),.025f,dark);
            foreach(float side in new[]{-1f,1f})
            {
                BuildDetail("Conference_Column_Speaker",hall,new Vector3(side*9.85f,4.81f,31.08f),
                    new Vector3(.74f,1.98f,.48f),dark);
                Louver(hall,new Vector3(side*9.85f,4.81f,30.837f),0,.64f,1.86f,dark,steel);
                AddPractical(hall, new Vector3(side*5.6f,7.65f,25.3f), lit, dark, true,
                    new Color(.96f,.79f,.61f), .62f, 9.5f, focused: true);
            }
            DecorV12(hall,"classic_laptop",4.82f,.58f,28.33f,.40f,0);
            DecorV12(hall,"painted_wooden_bench",-11.75f,0,4.54f,1.80f,90,true);
            DecorV12(hall,"binder_notebook",-11.37f,0,12.13f,.29f,22);
            DecorV12(hall,"book_encyclopedia_set_01",11.37f,0,18.93f,.38f,-20);
            DecorV12(hall,"plastic_bottle_gallon",12.42f,0,22.21f,.45f,37);
            DecorV12(hall,"wooden_bucket_01",-12.16f,0,20.28f,.35f,14);
            DecorV12(hall,"multi_cleaner_bottle",-12.21f,0,20.97f,.26f,34);
            DecorV12(hall,"metal_stool_02",5.55f,.58f,29.35f,.59f,26,true);
            DecorV12(hall,"korean_public_payphone_01",13.71f,1.03f,3.31f,.58f,-90,wall:13.9f);
            DecorV12(hall,"industrial_wall_lamp",-13.72f,3.95f,24.54f,.50f,90,wall:13.9f);
            DecorV12(hall,"wooden_bookshelf_worn",12.09f,0,29.48f,1.64f,-9,true);
            AddLocalizedCreak(hall,new Vector3(10,7.1f,23));
            AddPolishAmbience(hall,new Vector3(-11,6.3f,14),"Facility_Airflow",.18f,23);
            var reverb=CreateGroup("Conference_Stone_Reverb",hall).AddComponent<AudioReverbZone>();
            reverb.transform.localPosition=new Vector3(0,3,17);
            reverb.reverbPreset=AudioReverbPreset.Stoneroom; reverb.minDistance=8; reverb.maxDistance=20;
            var wing=CreateGroup("Conference_Stage_Wing",hall).transform;
            wing.localPosition=new Vector3(10.7f,0,34);
            PassageDoor(wing,4.3f,8.1f,mats,"TEKNİK BAKIM");
            BuildDetail("Conference_Back_Wall_Stage",hall,new Vector3(-2.72f,4.04f,34),
                new Vector3(22.56f,8.1f,.22f),shell,true);
            BuildDetail("Conference_Back_Wall_East_Return",hall,new Vector3(13.47f,4.04f,34),
                new Vector3(1.25f,8.1f,.22f),shell,true);
            DressConferenceV121(hall, mats);
            return BuildHattesWorkshop(wing,mats,lit,objective);
        }

        private static HattesTerminal BuildHattesWorkshop(Transform wing,Dictionary<string, Material> mats,Material lit, ChapterObjectiveManager objective)
        {
            var room = CreateGroup("ChapterII_Hattes_Workshop",wing).transform;
            Material shell=mats["Concrete"], dark=mats["PanelDark"], steel=mats["PanelSteel"];
            BuildDetail("Technical_Room_Floor",room,new Vector3(0,-.11f,3.91f),new Vector3(4.32f,.22f,7.82f),mats["FloorTiles"],true);
            BuildDetail("Technical_Room_Soffit",room,new Vector3(0,3.67f,3.91f),new Vector3(4.45f,.27f,7.94f),shell,true);
            BuildDetail("Technical_Room_Back_Wall",room,new Vector3(0,1.79f,7.82f),new Vector3(4.44f,3.58f,.23f),shell,true);
            foreach(int side in new[] {-1,1})
            {
                BuildDetail("Technical_Room_Side_Wall",room,new Vector3(side*2.19f,1.79f,3.91f),
                    new Vector3(.21f,3.58f,7.95f),shell,true);
                Pipe(room,"Workshop_Overhead_Service",new Vector3(side*1.84f,3.33f,.1f),
                    new Vector3(side*1.84f,3.33f,7.73f),.058f,steel);
            }
            AddPractical(room, new Vector3(-.7f, 3.47f, 2.8f), lit, dark, true,
                new Color(.71f,.80f,.79f), .8f, 5.8f, focused: true);
            AddPractical(room, new Vector3(.63f, 3.47f, 6.4f), lit, dark, true,
                new Color(.94f,.80f,.58f), 1.36f, 6.6f, focused: true);
            var bench = DecorV12(room,"metal_office_desk",0,0,6.8f,2.00f,180,true);
            Bounds benchBounds = BoundsIn(bench.transform);
            float top = room.InverseTransformPoint(bench.transform.TransformPoint(new Vector3(0, benchBounds.max.y, 0))).y;
            float front = room.InverseTransformPoint(bench.transform.TransformPoint(new Vector3(0, 0, benchBounds.max.z))).z;
            front = Mathf.Min(front, room.InverseTransformPoint(bench.transform.TransformPoint(new Vector3(0, 0, benchBounds.min.z))).z);
            DecorV12(room,"painted_wooden_shelves",-1.67f,0,2.88f,1.66f,90,true);
            DecorV12(room,"adjustable_wrench",-.79f,top,6.71f,.21f,43);
            DecorV12(room,"measuring_tape_01",.84f,top,6.66f,.12f,13);
            DecorV12(room,"clipboard",-.75f,top,6.92f,.29f,-29);
            // The optical inspection tool replaces desk clutter beside the upgrade dock.
            // It is set back on the rear of the measured bench footprint.
            Bounds worktop = MetroBoundsInFrame(bench.transform, room);
            float toolSize = Mathf.Min(.43f, worktop.size.z - .08f);
            var microscope = new TransitArt(MetroDressingPath, "MetroDressing_").Place("industrial_microscope",
                room, new Vector3(worktop.center.x + worktop.extents.x * .68f, top,
                    worktop.max.z - toolSize * .55f), 180f, size: toolSize);
            Bounds instrument = MetroBoundsInFrame(microscope, room);
            if (instrument.min.x < worktop.min.x || instrument.max.x > worktop.max.x ||
                instrument.min.z < worktop.min.z || instrument.max.z > worktop.max.z ||
                Mathf.Abs(instrument.min.y - top) > .009f)
                throw new InvalidOperationException("The optics inspection tool is outside the HATTES worktop.");
            DecorV12(room,"power_box_01",1.97f,1.42f,2.39f,.57f,-90,wall:2.08f);
            DecorV12(room,"metal_tool_chest",1.56f,0,4.23f,.92f,-90,true);
            DecorV12(room,"painted_wooden_chair_01",-1.55f,0,4.94f,.76f,35,true);
            DecorV12(room,"desk_lamp_arm_01",-.91f,top,7.08f,.41f,21);
            var terminalModel=InstantiateFbx("Assets/Environment/Original/Terminal/Security_Console.fbx","Hattes_Upgrade_Monitor",
                room,new Vector3(-.28f,top,6.88f),Quaternion.Euler(0,180,0),Vector3.one*.76f,true);
            ApplyCabMaterials(terminalModel,mats);
            var socket=BuildAccessDock(mats,room,"Hattes_Upgrade_Dock",new Vector3(.62f,top+.13f,front-.06f),.56f,
                "Feştek’i güncelleme yuvasına tak.");
            socket.RetainDeviceForUpgrade();
            socket.transform.localRotation=Quaternion.Euler(0,180,0);
            FindDeep(room,"Hattes_Upgrade_Dock_Stand").localPosition = new Vector3(.62f,.005f,front-.41f);
            BuildDetail("Upgrade_Dock_Bolted_Saddle", room, new Vector3(.62f,top-.12f,front-.012f),
                new Vector3(.37f,.245f,.13f), steel);
            BuildDetail("Upgrade_Dock_Support_Tray", room, new Vector3(.62f,top+.005f,front-.076f),
                new Vector3(.40f,.04f,.24f), dark);
            AddTerminalCable(room,dark,new Vector3(.62f,top+.10f,front+.033f),new Vector3(.65f,top+.018f,front+.13f),
                new Vector3(.35f,top+.018f,6.94f),new Vector3(-.12f,top+.06f,6.98f));
            var terminal = MakeHattesTerminal(room,new Vector3(-.28f,top,front-.018f),socket,objective,terminalModel.transform);
            // Glass position is calibrated from the same FBX as the original security terminal.
            FacilitySign(room,new Vector3(0,2.14f,7.67f),0,"FEŞTEK GÜNCELLEMESİ",.082f,dark);
            DressWorkshopV121(room, top, front, mats);
            DressOfficeWorkshopAtmosphere(room, top);
            return terminal;
        }

        private static HattesTerminal MakeHattesTerminal(Transform parent,Vector3 at,FestekDockEndpoint dock,ChapterObjectiveManager objective, Transform housing)
        {
            var station=CreateGroup(dock==null?"Reception_Central_Control":"Hattes_Technical_Console",parent).transform;
            station.localPosition=at;
            var target=CreateGroup("Keyboard_Physical_Contact",station).transform;
            target.SetLocalPositionAndRotation(new Vector3(.01f,.073f,-.065f),Quaternion.Euler(-28,180,0));
            var stand=CreateGroup("Computer_Safe_Stand",station).transform;
            stand.localPosition=new Vector3(.14f,-at.y+.006f,dock == null ? -1.02f : -.83f);
            var glass=CreateGroup("Monitor_Camera_Target",station).transform;
            glass.position = housing.TransformPoint(new Vector3(0,.402f,.225f));
            glass.rotation = housing.rotation * Quaternion.Euler(0,180,0);
            var glow = CreateFinaleLight(station, "Monitor_Green_Glow", station.InverseTransformPoint(glass.position - glass.forward * .10f), new Color(.24f,.88f,.48f), dock == null ? .38f : .18f * GeneralLightingGain, 1.35f);
            glow.type = LightType.Spot;
            glow.transform.rotation = Quaternion.LookRotation(-glass.forward + Vector3.down * .4f, Vector3.up);
            glow.spotAngle = 110f; glow.innerSpotAngle = 70f;
            glow.shadows = LightShadows.Hard;
            var hit=station.gameObject.AddComponent<BoxCollider>();
            hit.center=station.InverseTransformPoint(glass.position); hit.size=new Vector3(.59f,.37f,.08f); hit.isTrigger=true;
            var reach=station.gameObject.AddComponent<InteractionTarget>();
            reach.Configure(glass,PreferredInteractionHand.Either,"",1f,0f,1f);
            reach.ConfigurePhysicalContact(2.15f,.83f,HandGripProfile.Device);
            reach.ConfigureApproach(stand,null);
            reach.ConfigureContactHousing(housing);
            var speaker=CreateAudioEmitter(station,"Terminal_Relay",new Vector3(0,.22f,.08f),1,6,"Interactions");
            var terminal=station.gameObject.AddComponent<HattesTerminal>();
            terminal.Configure(reach,glass,speaker,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Environment/Original/Terminal/Festek_Projection.png"),dock,objective);
            return terminal;
        }

        private static GameObject DecorV12(Transform parent,string id,float x,float y,float z,float span,float yaw,
            bool solid=false,float wall=0)
        {
            int child=parent.childCount;
            Decor(parent,id,x,y,z,span,yaw,solid,wall);
            var prop = parent.GetChild(child).gameObject;
            prop.name="V12_Prop_"+id;
            return prop;
        }
    }
}
