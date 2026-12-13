using System;
using System.Collections.Generic;
using TheLastBell.Cinematics;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using UnityEditor;
using UnityEngine;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const float MaintenanceDoorZ = 11.40f;
        private const float ClassroomHallHalfWidth = 2.62f;
        private const float ClassroomBay = 7.40f;
        private const float ClassroomHallLength = 54.10f;
        private const int AmbushBay = 5;
        private const float HatchHalfWidth = 1.66f;
        private const float HatchCentreZ = 4.30f;
        private const float HatchHalfLength = 2.13f;

        private static (Transform entry, Transform hinge, AudioSource audio) BuildMaintenanceRoom(Transform administration,
            Dictionary<string, Material> mats, Material tube, ClassroomRoute route)
        {
            var room = MakeMarker(administration, "Hattes_Maintenance_Archive", new Vector3(-2.28f,0,MaintenanceDoorZ), -90f);
            Material wall = mats["Concrete"], steel = mats["PanelSteel"], trim = mats["RustedMetal"], dark = mats["PanelDark"];
            BuildDetail("Maintenance_Floor",room,new Vector3(0,-.11f,4.16f),new Vector3(7.3f,.22f,8.42f),mats["FloorTiles"],true);
            BuildDetail("Maintenance_Roof",room,new Vector3(0,3.81f,4.16f),new Vector3(7.55f,.25f,8.45f),wall,true);
            BuildDetail("Maintenance_Back",room,new Vector3(0,1.85f,8.32f),new Vector3(7.55f,3.72f,.25f),wall,true);
            foreach (int side in new[] {-1,1})
            {
                BuildDetail("Maintenance_Side",room,new Vector3(side*3.66f,1.85f,4.18f),new Vector3(.25f,3.72f,8.45f),wall,true);
                // Match the corridor wall at the side of the opening.
                BuildDetail("Maintenance_Front_Return",room,new Vector3(side*2.24f,1.85f,.068f),new Vector3(2.95f,3.72f,.25f),wall,true);
                BuildDetail("Maintenance_Frame_Jamb",room,new Vector3(side*.755f,1.18f,.019f),new Vector3(.144f,2.36f,.31f),trim,true);
                for (int bay = 0; bay < 6; bay++)
                {
                    var cabinet = MakeMarker(room, "HATTES_Cabinet_" + side + "_" + bay,
                        new Vector3(side*2.89f,0,1.08f+1.15f*bay), side*90f);
                    int reward = side == -1 && bay == 2 ? 1 : side == 1 && bay == 4 ? 2 : 0;
                    BuildHattesArchiveCabinet(cabinet,mats,route,reward);
                }
            }
            BuildDetail("Maintenance_Transom",room,new Vector3(0,3.001f,.04f),new Vector3(1.53f,1.43f,.25f),wall,true);
            var door = MakeMarker(room,"Maintenance_Door_Hinge",new Vector3(.665f,0,-.026f));
            BuildDetail("Armored_Maintenance_Leaf",door,new Vector3(-.665f,1.143f,0),new Vector3(1.32f,2.286f,.14f),steel,true);
            foreach (float y in new[] {.48f,1.77f})
                BuildDetail("Maintenance_Leaf_Stiffener",door,new Vector3(-.66f,y,-.078f),new Vector3(1.25f,.091f,.055f),trim);
            SetMoving(door);

            BuildDetail("Monitor_Bench_Deck",room,new Vector3(0,1.02f,7.78f),new Vector3(4.15f,.16f,.91f),steel,true);
            BuildDetail("Monitor_Top_Shelf",room,new Vector3(0,1.85f,8.02f),new Vector3(4.12f,.095f,.67f),steel,true);
            foreach (float x in new[]{-1.91f,0,1.91f})
            {
                BuildDetail("Monitor_Bench_Strut",room,new Vector3(x,.50f,7.96f),new Vector3(.13f,1.02f,.58f),trim,true);
                BuildDetail("Monitor_Shelf_Stiffener",room,new Vector3(x,1.51f,8.03f),new Vector3(.071f,.70f,.21f),trim);
            }
            for (int row = 0; row < 2; row++)
            for (int column = 0; column < 4; column++)
            {
                var monitor = InstantiateFbx("Assets/Environment/Original/Terminal/Security_Console.fbx", "Inactive_Stacked_Monitor",
                    room,new Vector3(-1.51f + column*.99f,row==0?1.10f:1.90f,row==0?7.66f:7.87f),
                    Quaternion.Euler(0f,180f,0f),Vector3.one*.74f,true);
                ApplyCabMaterials(monitor,mats);
            }
            AddPractical(room, new Vector3(-.95f,3.61f,3.0f), tube, dark, true,
                new Color(.72f,.83f,.79f), .88f, 5.9f, focused: true);
            AddPractical(room, new Vector3(1.12f,3.61f,6.1f), tube, dark, true,
                new Color(.93f,.80f,.59f), 1.16f, 6.6f, focused: true);
            DressArchiveAtmosphere(room);
            FacilitySign(room,new Vector3(0,2.55f,-.133f),0,"HATTES / BAKIM",.056f,dark);
            var audio = CreateAudioEmitter(room,"Maintenance_Door_Track",new Vector3(0,1.15f,0),.83f,10f,"Interactions");
            audio.clip = AtmosphereAudio("Facility_Metal_Access.wav") ?? FinaleAudio("SFX_Door_HeavyHingeOpen");
            return (MakeMarker(room,"Maintenance_Reveal_Focus",new Vector3(0,1.28f,0)), door, audio);
        }

        private static void BuildHattesArchiveCabinet(Transform cabinet, Dictionary<string, Material> mats, ClassroomRoute route, int reward)
        {
            Material steel=mats["PanelSteel"], structure=mats["RustedMetal"], dark=mats["PanelDark"];
            BuildDetail("Cabinet_Armor_Back",cabinet,new Vector3(0,1.11f,.62f),new Vector3(1.02f,2.22f,.10f),steel,true);
            BuildDetail("Cabinet_Anchored_Plinth",cabinet,new Vector3(0,.09f,.33f),new Vector3(1.04f,.18f,.71f),structure,true);
            BuildDetail("Cabinet_Armor_Top",cabinet,new Vector3(0,2.16f,.32f),new Vector3(1.04f,.15f,.71f),steel,true);
            foreach (int side in new[]{-1,1})
            {
                BuildDetail("Cabinet_Armor_Side",cabinet,new Vector3(side*.47f,1.11f,.33f),new Vector3(.092f,2.24f,.69f),steel,true);
                BuildDetail("Cabinet_Return_Lip",cabinet,new Vector3(side*.429f,1.11f,.047f),new Vector3(.041f,2.10f,.079f),structure);
            }
            foreach (float y in new[]{.64f,1.32f,1.79f})
                BuildDetail("Cabinet_Load_Shelf",cabinet,new Vector3(0,y,.34f),new Vector3(.85f,.062f,.55f),structure,true);
            var leaf = MakeMarker(cabinet,"Captive_Cabinet_Hinge",new Vector3(-.455f,0,-.024f));
            BuildDetail("Cabinet_Reinforced_Leaf",leaf,new Vector3(.455f,1.13f,0),new Vector3(.91f,2.03f,.09f),dark,true);
            foreach (float y in new[]{.31f,1.95f})
            {
                Pipe(leaf,"Cabinet_Hinge_Pin",new Vector3(-.012f,y-.083f,-.05f),new Vector3(-.012f,y+.083f,-.05f),.037f,structure);
                BuildDetail("Cabinet_Horizontal_Rib",leaf,new Vector3(.453f,y,-.065f),new Vector3(.88f,.084f,.054f),steel);
            }
            BuildDetail("Cabinet_Bolt_Channel",leaf,new Vector3(.821f,1.11f,.057f),new Vector3(.069f,1.98f,.076f),steel);
            var dock = BuildAccessDock(mats,leaf,"HATTES_Cabinet_Socket",new Vector3(.577f,1.13f,-.115f),.48f,
                "Feştek’i HATTES kilidine tak.");
            dock.ConfigureHattesLatch();
            dock.transform.localRotation=Quaternion.Euler(0,180,0);
            var stand = leaf.Find("HATTES_Cabinet_Socket_Stand");
            stand.SetParent(cabinet,false);
            stand.localPosition=new Vector3(.14f,.005f,-.61f);
            SetMoving(leaf);

            GameObject sample = null;
            if (reward != 0)
            {
                var item = MakeMarker(cabinet,reward == 1 ? "Recovered_Flashlight_Display" : "Electric_Keycard_Display",new Vector3(0,1.353f,.205f));
                Transform model;
                if (reward == 1)
                {
                    model = MakeMarker(item,"Torch_Recovery_Model",new Vector3(0,.0265f,0),90);
                    model.localRotation *= Quaternion.Euler(-2.25f,0,180f);
                    BuildServiceFlashlight(model);
                }
                else
                {
                    model = route.CreateCardVisual(item).transform;
                    model.localPosition = new Vector3(0,.003f,0);
                }
                var trigger = item.gameObject.AddComponent<BoxCollider>();
                trigger.size = new Vector3(.25f,.22f,.22f);
                trigger.isTrigger = true;
                var grip = MakeMarker(item,"Recovery_Finger_Contact",new Vector3(0,.031f,-.009f));
                grip.SetPositionAndRotation(model.position, model.rotation);
                Vector3 standPoint = reward == 1 ? new Vector3(-.12f,.01f,-.29f) : new Vector3(0,.01f,-.38f);
                var target = SetRouteContact(item,grip,MakeMarker(cabinet,"Reward_Stand",standPoint),
                    flashlight: reward == 1);
                var pickup = item.gameObject.AddComponent<ClassroomRoutePickup>();
                pickup.Configure(route,target,reward == 1 ? ClassroomRoutePickup.ItemKind.Flashlight : ClassroomRoutePickup.ItemKind.Keycard,model);
                sample = item.gameObject;
            }
            var audio = CreateAudioEmitter(cabinet,"Cabinet_Bolt_Audio",new Vector3(.37f,1.17f,-.08f),.75f,5.5f,"Interactions");
            audio.clip = FinaleAudio("Finale/Cab_Lock_Bolt");
            cabinet.gameObject.AddComponent<HattesCabinet>().Configure(dock,leaf,audio,sample);
        }

        private static Transform MakeCardReader(Transform desk, Dictionary<string, Material> mats, ClassroomRoute route)
        {
            var reader = MakeMarker(desk,"Reception_Electric_Card_Reader",new Vector3(.72f,1.13f,-.89f));
            BuildDetail("Card_Reader_Foot",reader,new Vector3(0,.021f,.053f),new Vector3(.17f,.041f,.17f),mats["RustedMetal"]);
            BuildDetail("Card_Reader_Housing",reader,new Vector3(0,.063f,.083f),new Vector3(.139f,.067f,.128f),mats["PanelSteel"]);
            foreach (float y in new[]{.044f,.083f})
                BuildDetail("Card_Reader_Slot_Lip",reader,new Vector3(0,y,-.003f),new Vector3(.139f,.025f,.046f),mats["PanelSteel"]);
            BuildDetail("Card_Reader_Slot_Dark_Interior",reader,new Vector3(0,.063f,.017f),new Vector3(.090f,.014f,.008f),mats["PanelDark"]);
            var standby = CreateSimpleStandardMat("Card_Reader_Amber_Standby", new Color(.49f,.29f,.12f), .05f, .38f,
                new Color(.32f,.155f,.04f));
            BuildDetail("Card_Reader_Standby_Diode", reader, new Vector3(.054f,.092f,.049f),
                new Vector3(.008f,.009f,.022f), standby);
            var readerGlow = CreateFinaleLight(reader, "Card_Reader_Pulse", new Vector3(.054f,.105f,-.02f), new Color(1f,.53f,.12f), 0f, .65f);
            readerGlow.shadows = LightShadows.Hard;
            var mouth = MakeMarker(reader,"Electric_Card_Insertion",new Vector3(0,.063f,-.024f));
            var hand = MakeMarker(reader,"Card_Pinch_Contact",new Vector3(0,.063f,-.075f));
            var stand = MakeMarker(desk,"Electric_Reader_Stand",new Vector3(.70f,.006f,-1.44f));
            var hit = reader.gameObject.AddComponent<BoxCollider>();
            hit.center=new Vector3(0,.14f,-.095f); hit.size=new Vector3(.34f,.33f,.29f); hit.isTrigger=true;
            var target = SetRouteContact(reader, hand, stand);
            target.ConfigureHandTiming(.64f, .11f, .77f, .72f);
            reader.gameObject.AddComponent<ClassroomRoutePickup>().Configure(route, target,
                ClassroomRoutePickup.ItemKind.Reader,null,mouth);
            return reader;
        }

        private static InteractionTarget SetRouteContact(Transform owner, Transform hand, Transform stand, bool flashlight = false)
        {
            var target = owner.gameObject.AddComponent<InteractionTarget>();
            target.Configure(hand,flashlight ? PreferredInteractionHand.Right : PreferredInteractionHand.Left,"",1.11f,.56f,1);
            target.ConfigurePhysicalContact(1.85f,.56f,flashlight ? HandGripProfile.Flashlight : HandGripProfile.Card);
            target.ConfigureApproach(stand,null,posture: RequiredInteractionPosture.Standing);
            target.ConfigureGuidedTouch(0f);
            if (flashlight) target.ConfigureHandTiming(.65f, .13f, .72f, .73f);
            else target.ConfigureHandTiming(.59f, .08f, .73f, .68f);
            return target;
        }

        private static (DoorInteractable door, Light lamp, ClassroomChase chase, GameObject sector) BuildClassrooms(Transform vestibule,
            Dictionary<string, Material> mats, Material lit, ChapterObjectiveManager objective)
        {
            Material concrete=mats["Concrete"], dark=mats["PanelDark"], floor=mats["FloorTiles"], paint=mats["PaintedWood"];
            var entrance = CreateClassroomDoor("Derslikler",0,0,paint,mats,vestibule);
            entrance.transform.localRotation=Quaternion.identity;
            entrance.RequireClassroomCard();
            BuildWallPair(vestibule,5.48f,3.72f,1.48f,mats);
            FacilitySign(vestibule,new Vector3(0,2.67f,-.335f),0,"DERSLİKLER",.098f,dark);
            var lamp = CreateFinaleLight(vestibule,"Derslikler_Access_Light",new Vector3(.84f,2.62f,-.58f),new Color(.55f,1f,.72f),.52f * GeneralLightingGain,2.8f);
            lamp.enabled = false;
            MountLicensedLamp(vestibule,"industrial_caged_sconce",new Vector3(.84f,2.70f,-.34f),.25f);
            AimPracticalAtFloor(lamp,100f,48f);
            Transform sector = MakeMarker(vestibule,"Classroom_Interior",Vector3.zero);
            vestibule = sector;
            BuildDetail("Classroom_Hall_Floor",vestibule,new Vector3(0,-.11f,26.92f),new Vector3(5.46f,.22f,54.4f),floor,true);
            BuildDetail("Classroom_Hall_Roof",vestibule,new Vector3(0,3.83f,27f),new Vector3(5.51f,.24f,54.31f),concrete,true);
            BuildDetail("Classroom_Hall_Seal",vestibule,new Vector3(0,1.86f,ClassroomHallLength),new Vector3(5.50f,3.72f,.22f),concrete,true);

            Transform ambush = null;
            DoorInteractable ambushDoor = null;
            for (int side = -1; side <= 1; side += 2)
            {
                for(int bay = 0; bay < 7; bay++)
                {
                    float z = 4.90f + bay * ClassroomBay;
                    if (side < 0 && bay == 6)
                    {
                        BuildDetail("Classroom_Hall_End_Solid_Bay",vestibule,new Vector3(side*ClassroomHallHalfWidth,1.86f,z),
                            new Vector3(.22f,3.72f,ClassroomBay+.025f),concrete,true);
                        continue;
                    }
                    int number = bay == 6 ? 13 : bay * 2 + (side < 0 ? 1 : 2);
                    var classroom = MakeMarker(vestibule,$"Classroom_Room_{number:00}",new Vector3(side*ClassroomHallHalfWidth,0,z), side*90f);
                    var door = BuildClassroomRoom(classroom,mats,lit,number,side == 1 && bay == AmbushBay);
                    if (side == 1 && bay == AmbushBay) { ambush = classroom; ambushDoor = door; }
                }
                BuildDetail("Classroom_Hall_Beginning_Return",vestibule,new Vector3(side*ClassroomHallHalfWidth,1.86f,.60f),
                    new Vector3(.22f,3.72f,1.24f),concrete,true);
                BuildDetail("Classroom_Hall_End_Return",vestibule,new Vector3(side*ClassroomHallHalfWidth,1.86f,53.55f),
                    new Vector3(.22f,3.72f,1.20f),concrete,true);
                Pipe(vestibule,"School_Wall_Surface_Conduit",new Vector3(side*2.46f,3.53f,.28f),new Vector3(side*2.46f,3.53f,53.99f),.061f,mats["RustedMetal"]);
            }
            for (int j = 0; j < 8; j++)
            {
                Color tone = j % 3 == 0 ? new Color(.91f,.79f,.62f) : new Color(.71f,.82f,.81f);
                AddPractical(vestibule, new Vector3(j % 2 == 0 ? -.62f : .62f, 3.64f, 2.2f + 6.88f * j),
                    lit, dark, true, tone, j % 2 == 0 ? .48f : .29f, 6.9f, focused: true);
            }
            AtmosphereBed(vestibule, new Vector3(-1.95f, 2.8f, 34.1f), true, .14f, 14f);

            for (int i=0;i<6;i++)
            {
                StudentLocker(vestibule,mats,-1,1.74f+.43f*i);
                StudentLocker(vestibule,mats,-1,13.61f+.43f*i);
                StudentLocker(vestibule,mats,1,29.04f+.43f*i);
            }
            var hiding = StudentLocker(vestibule,mats,-1,35.76f,true);
            foreach (var spot in new (int side,float z)[]{(1,8.2f),(-1,17.7f),(1,22.65f),(-1,24.18f),(1,37.08f),(-1,45.40f),(-1,48.85f)})
                StudentLocker(vestibule,mats,spot.side,spot.z);
            DressWalkway(vestibule, 2.50f, 2.80f, 10.35f);
            var chase = BuildClassroomChase(vestibule,ambush,ambushDoor,hiding,mats,lit,objective);
            sector.gameObject.SetActive(false);
            return (entrance,lamp,chase,sector.gameObject);
        }

        private static DoorInteractable BuildClassroomRoom(Transform room, Dictionary<string, Material> mats, Material tube, int number,
            bool unusual)
        {
            Material shell=mats["Plaster"], wall=mats["Concrete"], dark=mats["PanelDark"];
            bool projectionRoom = number == 2 && !unusual;
            var door = CreateClassroomDoor($"Derslik{number:00}",0,0,mats["PaintedWood"],mats,room);
            door.transform.localRotation = Quaternion.identity;
            float clearance = unusual ? 1.72f : 1.48f;
            if (unusual) door.transform.localScale = new Vector3(clearance / 1.48f, 1f, 1f);
            BuildWallPair(room,ClassroomBay+.025f,3.72f,clearance,mats);
            BuildDetail("Classroom_Tile_Slab",room,new Vector3(0,-.11f,3.56f),new Vector3(7.42f,.22f,7.32f),mats["FloorTiles"],true);
            if (unusual)
            {
                const float ceilingHalfWidth = 3.73f;
                const float ceilingBack = 7.23f;
                foreach (int side in new[]{-1,1})
                    BuildDetail("Ambush_Hatch_Ceiling_Return",room,new Vector3(side*(HatchHalfWidth+ceilingHalfWidth)*.5f,3.83f,HatchCentreZ),
                        new Vector3(ceilingHalfWidth-HatchHalfWidth,.24f,2f*HatchHalfLength),wall,true);
                float frontEdge = HatchCentreZ-HatchHalfLength;
                float rearEdge = HatchCentreZ+HatchHalfLength;
                BuildDetail("Ambush_Ceiling_Doorway_Section",room,new Vector3(0,3.83f,(frontEdge-.095f)*.5f),
                    new Vector3(7.46f,.24f,frontEdge+.095f),wall,true);
                BuildDetail("Ambush_Ceiling_Back_Section",room,new Vector3(0,3.83f,(rearEdge+ceilingBack)*.5f),
                    new Vector3(7.46f,.24f,ceilingBack-rearEdge),wall,true);
            }
            else BuildDetail("Classroom_Ceiling_Slab",room,new Vector3(0,3.83f,3.56f),new Vector3(7.46f,.24f,7.35f),wall,true);
            BuildDetail("Classroom_Teaching_Wall",room,new Vector3(0,1.86f,7.15f),new Vector3(7.46f,3.72f,.24f),shell,true);
            foreach(int side in new[]{-1,1})
                BuildDetail("Classroom_Depth_Wall",room,new Vector3(side*3.66f,1.86f,3.56f),new Vector3(.15f,3.72f,7.27f),shell,true);
            FacilitySign(room,new Vector3(0,2.70f,-.170f),0,$"DERSLİK {number:00}",.061f,dark);
            float boardX = projectionRoom ? -2.05f : -.39f;
            BuildDetail("Classroom_Chalkboard_Frame",room,new Vector3(boardX,1.99f,7.01f),new Vector3(2.66f,1.14f,.09f),mats["DarkWood"]);
            BuildDetail("Classroom_Chalkboard",room,new Vector3(boardX,1.99f,6.953f),new Vector3(2.50f,1.02f,.04f),dark);
            foreach(int side in new[]{-1,1})
            for(int j=0;j<4;j++)
            {
                float x = side * (1.91f + (j%2)*.31f);
                float z = 1.56f+j*1.23f;
                var desk = ExistingProp(room,"SchoolDesk_01","Classroom_Student_Desk",new Vector3(x,0,z),0,1.06f,true);
                // The media table in classroom 02 must remain clear for the
                // projector. Move its two former stationery details to distinct,
                // previously undecorated student desks, using their measured tops.
                bool mediaStudyDesk = projectionRoom && ((side > 0 && j == 0) || (side < 0 && j == 1));
                if (desk != null && ((number + j + (side > 0 ? 1 : 0)) % 2 == 0 || mediaStudyDesk))
                    OnDesk(room, desk.transform, number + 2 * j + (side > 0 ? 1 : 0), .13f * side, .12f);
                ExistingProp(room,"SchoolChair_01","Classroom_Student_Chair",new Vector3(x,.003f,z-.50f),0,.86f,true);
            }
            Vector3 teacherPosition = projectionRoom ? new Vector3(0f,0f,3.75f) : new Vector3(2.11f,0f,6.21f);
            var teacher = ExistingProp(room,projectionRoom ? "metal_office_desk" : "WoodenTable_01",
                "Classroom_Teacher_Desk",teacherPosition,180,1.44f,true);
            if (projectionRoom) DressProjectionRoom(room, teacher.transform);
            DressClassroomDetails(room, !projectionRoom && teacher != null ? teacher.transform : null, number);
            AddPractical(room, new Vector3(-1.75f, 3.59f, 3.52f), tube, dark, false,
                new Color(.73f, .83f, .82f), .65f, 5.6f);
            AddPractical(room, new Vector3(1.73f, 3.59f, 4.46f), tube, dark, true,
                new Color(.89f, .81f, .66f), unusual ? .47f : .32f, 5.8f, focused: true);
            return door;
        }

        private static void DressProjectionRoom(Transform room, Transform table)
        {
            var art = new TransitArt(TeachingAndMaintenanceArt, "Teaching_");
            var screen = art.Place("projector_screen", room, new Vector3(0f,0f,6.47f), solid:true);
            Face(screen, Centre(screen,"projector_screen_frame"), Centre(screen,"projector_screen"), Vector3.back);
            if (MetroBoundsInFrame(screen, room).max.z > 7.03f)
                throw new System.InvalidOperationException("The projection screen clips into the teaching wall.");

            Bounds support = MetroBoundsInFrame(table, room);
            Vector3 at = new Vector3(support.center.x, support.max.y + .002f, support.center.z);
            var projector = art.Place("filmstrip_projector_8mm", room, at);
            Face(projector, Centre(projector,"filmstrip_projector_8mm_takeup_holder"),
                Centre(projector,"filmstrip_projector_8mm_feed_holder"), screen.localPosition - at);
            Bounds footprint = MetroBoundsInFrame(projector, room);
            if (footprint.min.x < support.min.x || footprint.max.x > support.max.x ||
                footprint.min.z < support.min.z || footprint.max.z > support.max.z)
                throw new System.InvalidOperationException("The projection equipment must fit on the media table.");

            Vector3 Centre(Transform prop, string part)
            {
                foreach (var renderer in prop.GetComponentsInChildren<MeshRenderer>())
                    if (renderer.name == part) return room.InverseTransformPoint(renderer.bounds.center);
                throw new System.InvalidOperationException($"Imported projection equipment missing {part}.");
            }

            static void Face(Transform prop, Vector3 rear, Vector3 front, Vector3 direction)
            {
                Vector3 supplied = Vector3.ProjectOnPlane(front - rear, Vector3.up);
                float heading = Vector3.SignedAngle(supplied, Vector3.ProjectOnPlane(direction, Vector3.up), Vector3.up);
                prop.localRotation = Quaternion.Euler(0f, heading, 0f);
            }
        }

        private static void BuildWallPair(Transform frame,float span,float height,float opening,Dictionary<string,Material> mats)
        {
            foreach (int side in new[]{-1,1})
                BuildDetail("Classroom_Framed_Wall_Return",frame,new Vector3(side*(span+opening)*.25f,height*.50f,.022f),
                    new Vector3((span-opening)*.50f,height,.25f),mats["Concrete"],true);
            BuildDetail("Classroom_Joined_Lintel",frame,new Vector3(0,(height+2.22f)*.5f,.022f),
                new Vector3(opening,height-2.22f,.25f),mats["Concrete"],true);
        }

        private static (Transform inside, Transform hinge, Transform outside) StudentLocker(Transform corridor,
            Dictionary<string,Material> mats,int side,float z,bool hiding=false)
        {
            var shell = MakeMarker(corridor,hiding ? "Classroom_Hiding_Locker" : "Classroom_Student_Locker",
                new Vector3(side*2.02f,0,z),side*90f);
            float width = hiding ? .75f : .405f;
            float depth = hiding ? .57f : .44f;
            Material steel=mats["PanelSteel"], edge=mats["RustedMetal"], dark=mats["PanelDark"];
            BuildDetail("Locker_Sheet_Back",shell,new Vector3(0,.99f,depth),new Vector3(width,1.98f,.051f),edge,true);
            BuildDetail("Locker_Top",shell,new Vector3(0,1.978f,depth*.5f),new Vector3(width,.044f,depth),steel,true);
            BuildDetail("Locker_Recessed_Base",shell,new Vector3(0,.075f,depth*.5f),new Vector3(width,.15f,depth),steel,true);
            foreach(int sign in new[]{-1,1})
                BuildDetail("Locker_Standing_Side",shell,new Vector3(sign*width*.482f,.99f,depth*.5f),new Vector3(.037f,1.98f,depth),steel,true);
            var hinge = MakeMarker(shell,"Locker_Swing_Pivot",new Vector3(width*.48f,0,-.025f));
            float cx=-width*.48f;
            BuildDetail("Locker_Door_Upper",hinge,new Vector3(cx,1.771f,0),new Vector3(width*.93f,.410f,.044f),steel,true);
            BuildDetail("Locker_Door_Lower",hinge,new Vector3(cx,.502f,0),new Vector3(width*.93f,.99f,.044f),steel,true);
            foreach(int sign in new[]{-1,1})
                BuildDetail("Locker_Door_Stile",hinge,new Vector3(cx+sign*width*.395f,1.286f,0),new Vector3(width*.13f,.60f,.044f),steel,true);
            for(int l=0;l<8;l++)
            {
                // The hiding door has an inspection slit between the lower and upper banks.
                float height = l < 2 ? 1.027f + .065f*l : 1.253f + .052f*(l-2);
                BuildDetail("Locker_Louvre",hinge,new Vector3(cx,height,0),
                    new Vector3(width*.674f,.032f,.062f),hiding ? dark : steel,true);
            }
            BuildDetail("Locker_Latch",hinge,new Vector3(cx-width*.36f,.90f,-.035f),new Vector3(.07f,.16f,.057f),edge);
            SetMoving(hinge);
            if (hiding)
            {
                FacilitySign(shell,new Vector3(0,2.15f,-.085f),0,"SAKLAN",.078f,dark);
                MountLicensedLamp(shell,"industrial_wall_sconce",new Vector3(0,2.12f,-.20f),.19f);
                var lockerLamp=CreateFinaleLight(shell,"Locker_Guidance_Amber",new Vector3(0,2.01f,-.28f),new Color(.98f,.55f,.20f),.25f * GeneralLightingGain,1.9f);
                AimPracticalAtFloor(lockerLamp,92f,43f);
            }
            var inside=MakeMarker(shell,"Locker_Look_Anchor",new Vector3(0,.147f,depth-.16f),180);
            var outside=MakeMarker(shell,"Locker_Entry_Anchor",new Vector3(0,.012f,-.77f),180);
            shell.gameObject.AddComponent<ClassroomLocker>().Configure(inside, hinge, outside);
            return (inside,hinge,outside);
        }

        private static ClassroomChase BuildClassroomChase(Transform corridor, Transform room, DoorInteractable door,
            (Transform inside, Transform hinge, Transform outside) hiding, Dictionary<string,Material> mats, Material lit, ChapterObjectiveManager objectives)
        {
            var grilleBasis = MakeMarker(room, "Ambush_Ceiling_Duct", new Vector3(0,3.62f,HatchCentreZ));
            foreach (int side in new[]{-1,1})
            {
                BuildDetail("Ambush_Grate_Side_Frame", grilleBasis, new Vector3(side*HatchHalfWidth,.017f,0),
                    new Vector3(.10f,.15f,HatchHalfLength*2f+.13f),mats["PanelDark"]);
                BuildDetail("Ambush_Grate_End_Frame", grilleBasis, new Vector3(0,.017f,side*HatchHalfLength),
                    new Vector3(HatchHalfWidth*2f,.15f,.10f),mats["PanelDark"]);
                BuildDetail("Ambush_Duct_Inside_Wall", grilleBasis, new Vector3(side*(HatchHalfWidth+.065f),1.23f,0),
                    new Vector3(.16f,2.46f,HatchHalfLength*2f+.13f),mats["PanelDark"]);
                BuildDetail("Ambush_Duct_Inside_End", grilleBasis, new Vector3(0,1.23f,side*(HatchHalfLength+.065f)),
                    new Vector3(HatchHalfWidth*2f,.16f+2.3f,.16f),mats["PanelDark"]);
            }
            BuildDetail("Ambush_Duct_Occluding_Top",grilleBasis,new Vector3(0,2.51f,0),
                new Vector3(2f * HatchHalfWidth + .26f,.20f,HatchHalfLength*2f+.25f),mats["PanelDark"]);
            float hingeX = HatchHalfWidth - .035f;
            var grille = MakeMarker(grilleBasis,"Ambush_Vent_Grille_Hinge",new Vector3(hingeX,-.063f,0));
            float leafWidth = 2f * (HatchHalfWidth - .08f);
            float leafDepth = 2f * (HatchHalfLength - .08f);
            BuildDetail("Ambush_Hatch_Dust_Shield",grille,new Vector3(-leafWidth*.5f,.012f,0),
                new Vector3(leafWidth,.044f,leafDepth),mats["PanelDark"]);
            for(int rib=0; rib<19; rib++)
                BuildDetail("Ambush_Grate_Rib",grille,new Vector3(-leafWidth*.5f,-.023f,(rib-9)*.205f),
                    new Vector3(leafWidth,.040f,.061f),mats["RustedMetal"]);
            foreach (float span in new[] {-1.06f, 1.06f})
                Pipe(grilleBasis,"Ambush_Grate_Hinge_Barrel",
                    new Vector3(hingeX,-.05f,span-.13f),new Vector3(hingeX,-.05f,span+.13f),.055f,mats["RustedMetal"]);
            SetMoving(grille);
            var controller=MakeMarker(corridor,"Classroom_Chase_Director",Vector3.zero);
            var actor=MakeMarker(controller,"Tifas_Crawl_Mechanical_Base",Vector3.zero);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(MascotAssets + "Tifas_Mascot.fbx");
            var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.transform.SetParent(actor,false);
            var render=model.GetComponentInChildren<SkinnedMeshRenderer>();
            render.sharedMaterial=CreateCustomPbrMat("Mascot_Original_Casing",MascotAssets+"Mascot_Albedo.png",MascotAssets+"Mascot_MetallicSmoothness.png",null,Color.white,.29f);
            render.sharedMaterial.SetFloat("_GlossMapScale",.95f);
            render.quality=SkinQuality.Bone4;
            render.updateWhenOffscreen=false;
            FitTifasModel(model, render, 3.55f);
            Bounds cullBounds = render.localBounds;
            cullBounds.Expand(cullBounds.size.y * .7f);
            render.localBounds = cullBounds;
            var motor=CreateAudioEmitter(actor,"Tifas_Crawl_Plant_and_Metal",Vector3.zero,.75f,13f,"Interactions");
            var robot=actor.gameObject.AddComponent<TifasCrawl>();
            var fa=new Transform[15]; var fb=new Transform[15];
            for(int i=0;i<15;i++) { fa[i]=FindDeep(model.transform,$"bone_{10+i}"); fb[i]=FindDeep(model.transform,$"bone_{29+i}"); }
            robot.Configure(model.transform,FindDeep(model.transform,"MascotNeck"),FindDeep(model.transform,"MascotHead"),FindDeep(model.transform,"MascotJaw"),
                FindDeep(model.transform,"UpperA"),FindDeep(model.transform,"ElbowA"),FindDeep(model.transform,"WristA"),
                FindDeep(model.transform,"UpperB"),FindDeep(model.transform,"ElbowB"),FindDeep(model.transform,"WristB"),
                fa,fb,new Vector3(-.1758f,-.5000f,-.1649f),new Vector3(.1758f,-.2032f,.1496f),
                motor,ClassroomAudio("Tifas_Crawl_Palm.wav"));
            if (!robot.IsConfigured) throw new InvalidOperationException("Tıfas crawl arm, head or hand rig is missing.");
            actor.gameObject.SetActive(false);

            float bay = 4.90f + ClassroomBay*AmbushBay;
            var track=new[]
            {
                MakeMarker(room,"Chase_Track_Landing",new Vector3(0,.006f,HatchCentreZ+.27f)),
                MakeMarker(room,"Chase_Track_PreBrace",new Vector3(0,.006f,1.10f)),
                MakeMarker(corridor,"Chase_Track_Doorway",new Vector3(2.42f,.006f,bay)),
                MakeMarker(corridor,"Chase_Track_Clear_Jamb",new Vector3(1.12f,.006f,bay)),
                MakeMarker(corridor,"Chase_Track_Corridor_Turn",new Vector3(.56f,.006f,bay-2.14f)),
                MakeMarker(corridor,"Chase_Track_Pass_Locker",new Vector3(.50f,.006f,29.4f))
            };
            var brace=MakeMarker(room,"Tifas_Physical_Jamb_Contact",new Vector3(.64f,.62f,.035f));
            var lip=MakeMarker(grilleBasis,"Tifas_Grille_Hand_Contact",new Vector3(-.65f,.23f,-.55f));
            var alert=MakeMarker(room,"Ambush_Floor_Trigger",new Vector3(0,0,1.60f));
            var checkpoint=MakeMarker(corridor,"Classrooms_Retry_Checkpoint",new Vector3(0,.018f,1.51f));
            var music=CreateAudioEmitter(controller,"Classrooms_Chase_Score",Vector3.zero,.80f,5f,"Music");
            music.spatialBlend=0;
            music.clip=ClassroomAudio("Tifas_Classroom_Pursuit.ogg");
            music.volume=.64f;
            music.loop=true;
            music.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
            motor.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
            AddPolishAmbience(room,new Vector3(.35f,3.38f,HatchCentreZ),"Facility_Airflow",.26f,12.5f);
            AddFacilityAmbience(corridor,new Vector3(-1.5f,2.05f,27f),"Amb_Interior_RoomTone",.29f,17f);
            AddPolishAmbience(corridor,new Vector3(1.45f,2.88f,45f),"Facility_Airflow",.18f,20f);
            var breath=CreateAudioEmitter(controller,"Hiding_Cloth_and_Breath",Vector3.zero,1f,1f,"Interactions");
            breath.spatialBlend=0f;
            var search=MakeMarker(corridor,"Tifas_Face_Locker_Mark",
                new Vector3(-.54f,.006f,corridor.InverseTransformPoint(hiding.outside.position).z+.06f));
            var result=controller.gameObject.AddComponent<ClassroomChase>();
            var scream=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/Tifas_Chase_Stinger.wav");
            var roar=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/Tifas_Classroom_Roar.wav");
            if (roar == null) throw new InvalidOperationException("The Tıfas classroom roar is missing.");
            result.Configure(robot,alert,grille,lip,brace,hiding.inside,hiding.hinge,hiding.outside,checkpoint,track,door,
                corridor.GetComponentsInChildren<DoorInteractable>(true),
                HumanoidMotion("Walk_Backward_V2"),HumanoidMotion("Fall_Forward_V2"),HumanoidMotion("Get_Up_V2"),motor,music,
                AtmosphereAudio("Classroom_Metal_Hatch.wav") ?? ClassroomAudio("Tifas_Vent_Scrape.wav"),scream,roar,FinaleAudio("Finale/Collapse_Impact"),
                ClassroomAudio("Tifas_Cabinet_Landing.wav"),ClassroomAudio("Tifas_Kick_Contact.wav"),
                ClassroomAudio("Tifas_Kick_Recoil.wav"),objectives);
            foreach (var usableLocker in corridor.GetComponentsInChildren<ClassroomLocker>(true))
                usableLocker.Bind(result);
            result.ConfigureLockerSearch(search, breath, FinaleAudio("Finale/Distressed_Breath_Foley"),
                FinaleAudio("Finale/Drag_Textile_Concrete"));
            var player = GameObject.Find("Player_Protagonist");
            var animator = player != null ? player.GetComponentInChildren<Animator>(true) : null;
            if (animator != null && animator.isHuman)
            {
                var thigh = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                if (thigh != null)
                    result.ConfigureKickLeg(BuildKickSkin(player.transform, thigh, "outfit_shoes", "Classroom_Right_Shoe"),
                        BuildKickSkin(player.transform, thigh, "outfit_bottom", "Classroom_Right_Trouser"));
            }
            return result;
        }

        private static SkinnedMeshRenderer BuildKickSkin(Transform player, Transform thigh, string outfit, string cue)
        {
            SkinnedMeshRenderer source = null;
            foreach (var renderer in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.name == cue)
                    UnityEngine.Object.DestroyImmediate(renderer.gameObject);
                else if (renderer.name == outfit && renderer.sharedMesh != null)
                    source = renderer;
            }
            if (source == null) return null;

            var original = source.sharedMesh;
            var bones = source.bones;
            var weights = original.boneWeights;
            var belongsToRight = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                belongsToRight[i] = bones[i] != null && (bones[i] == thigh || bones[i].IsChildOf(thigh));
            var rightVertex = new bool[weights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                var weight = weights[i];
                float total = Contribution(weight.boneIndex0, weight.weight0) + Contribution(weight.boneIndex1, weight.weight1) +
                    Contribution(weight.boneIndex2, weight.weight2) + Contribution(weight.boneIndex3, weight.weight3);
                rightVertex[i] = total > .49f;
            }
            float Contribution(int index, float weight) => index >= 0 && index < belongsToRight.Length && belongsToRight[index]
                ? weight : 0f;

            var shotMesh = UnityEngine.Object.Instantiate(original);
            shotMesh.name = cue;
            int visible = 0;
            for (int sub = 0; sub < original.subMeshCount; sub++)
            {
                int[] indices = original.GetTriangles(sub);
                var rightIndices = new List<int>();
                for (int index = 0; index + 2 < indices.Length; index += 3)
                {
                    int u = indices[index], v = indices[index+1], w = indices[index+2];
                    int right = (rightVertex[u] ? 1 : 0) + (rightVertex[v] ? 1 : 0) + (rightVertex[w] ? 1 : 0);
                    if (right < 2) continue;
                    rightIndices.Add(u);
                    rightIndices.Add(v);
                    rightIndices.Add(w);
                    visible++;
                }
                shotMesh.SetTriangles(rightIndices, sub, false);
            }
            if (visible == 0)
            {
                UnityEngine.Object.DestroyImmediate(shotMesh);
                return null;
            }
            string path = MAT_DIR + "/" + cue + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(shotMesh, path);
                saved = shotMesh;
            }
            else
            {
                EditorUtility.CopySerialized(shotMesh, saved);
                UnityEngine.Object.DestroyImmediate(shotMesh);
            }
            var instance = new GameObject(cue).AddComponent<SkinnedMeshRenderer>();
            instance.transform.SetParent(source.transform.parent, false);
            instance.transform.SetLocalPositionAndRotation(source.transform.localPosition, source.transform.localRotation);
            instance.transform.localScale = source.transform.localScale;
            instance.sharedMesh = saved;
            instance.sharedMaterials = source.sharedMaterials;
            instance.bones = bones;
            instance.rootBone = source.rootBone;
            instance.localBounds = source.localBounds;
            instance.updateWhenOffscreen = true;
            instance.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            instance.enabled = false;
            return instance;
        }

        private static AudioClip ClassroomAudio(string file)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/" + file)
                ?? throw new InvalidOperationException("Missing classroom encounter audio: " + file);
        }

        private static Transform MakeMarker(Transform parent,string name,Vector3 position,float yaw=0f)
        {
            var marker=CreateGroup(name,parent).transform;
            marker.SetLocalPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            return marker;
        }

        private static void SetMoving(Transform group)
        {
            foreach (var local in group.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(local.gameObject,0);
        }
    }
}
