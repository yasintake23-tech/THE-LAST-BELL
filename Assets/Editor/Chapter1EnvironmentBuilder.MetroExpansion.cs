using System;
using System.Collections.Generic;
using System.Linq;
using TheLastBell.Cinematics;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string MetroExpansionAudio = "Assets/Audio/Chapter2/Maten/Metro/";
        private const string MetroExpansionCAD = "Assets/Environment/External/MetroExpansion/CAD/";
        private static readonly string[] MetroRoomSigns =
            { "METRO KONTROL MERKEZİ", "ENERJİ ODASI", "ELEKTRİK DAĞITIM MERKEZİ", "GÜZERGÂH KONTROL MERKEZİ", "RAY BAKIM SERVİSİ" };

        [Serializable] private sealed class MetroVoiceDocument { public MetroVoiceEntry[] lines; }
        [Serializable] private sealed class MetroVoiceEntry { public string cue, speaker, text, file; }

        private static void BuildMetroExpansion(Transform station, Transform actor, TransitArt art, TransitArt dressing, TransitArt hardware,
            Dictionary<string, Material> mats, Material concrete, Material shell, Material ceiling, Material steel, Material floor,
            ChapterDialogue captions, ChapterObjectiveManager objectives, AudioSource playerVoice, AudioSource[] stationSpeakers,
            Func<string, Transform, Vector3, float, bool, GameObject> prop,
            Func<Transform, Vector3, float, float, AudioSource> speaker,
            Func<Transform, Vector3, float, float, float, bool, Light> lightBank)
        {
            var root = MakeMarker(station, "Metro_Expansion_V1", Vector3.zero);
            var metro = root.gameObject.AddComponent<MetroExpansion>();
            var dialogue = root.gameObject.AddComponent<MetroDialogue>();
            var journey = root.gameObject.AddComponent<MetroJourney>();
            var voiceAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(MetroExpansionAudio + "Dialogue.json");
            var voices = JsonUtility.FromJson<MetroVoiceDocument>(voiceAsset.text).lines.Select(l =>
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MetroExpansionAudio + l.file + ".ogg");
                if (clip == null) throw new InvalidOperationException("Metro dialogue clip missing: " + l.file);
                return new MatenFirstContact.Line { id = l.file, cue = l.cue, speaker = l.speaker, text = l.text, clip = clip, temporary = true };
            }).ToArray();
            if (voices.Length != 51) throw new InvalidOperationException("Metro dialogue bank must contain 51 lines.");

            var speakers = new List<AudioSource>(stationSpeakers);
            var rooms = new Transform[5];
            var doors = new MetroMechanism[5];
            var lights = new MetroGuideLamp[6];
            var centres = new[] { 12.3f, 23.13f, 33.96f, 44.79f, 51.4f };
            var widths = new[] { 1.67f, 1.83f, 1.99f, 2.15f, 1.6f };
            var heights = new[] { 2.58f, 2.86f, 2.58f, 2.86f, 2.58f };
            var actions = new[] { MetroAction.OpenControlRoom, MetroAction.OpenEnergyRoom, MetroAction.OpenDistributionRoom,
                MetroAction.OpenRouteRoom, MetroAction.OpenService };
            var sectorRoot = MakeMarker(root, "Left_Service_And_Technical_Sectors", Vector3.zero);
            var rubber = CreateSimpleStandardMat("MetroExpansion_CableRubber", new Color(.085f,.078f,.067f), 0f,.23f);
            var amber = CreateSimpleStandardMat("MetroExpansion_PlugHousing", new Color(.20f,.15f,.065f), 0f,.15f);
            var metroConsoleSteel=CreateSimpleStandardMat("MetroExpansion_ConsoleFinish",new Color(.28f,.30f,.29f),.10f,.24f);
            var aged = CreateSimpleStandardMat("MetroExpansion_OxidizedContact", new Color(.20f,.18f,.14f), .65f,.21f);
            var clean = CreateSimpleStandardMat("MetroExpansion_ReplacementContact", new Color(.53f,.58f,.48f), .7f,.41f);
            const string valvePath = "Assets/Environment/External/MetroExpansion/Valve/";
            var valveSurface = CreateCustomPbrMat("Metro_Service_Valve",valvePath+"Albedo.jpg",valvePath+"MetalSmooth.png",
                valvePath+"Normal.jpg",Color.white,.38f);
            var valveAo = AssetDatabase.LoadAssetAtPath<Texture2D>(valvePath+"Occlusion.jpg");
            valveSurface.SetTexture("_OcclusionMap", valveAo);
            EditorUtility.SetDirty(valveSurface);
            var glass = CreateTransparentStandardMat("MetroExpansion_InspectionGlass", new Color(.88f,.94f,.96f,.065f), 0f,.24f);
            glass.SetOverrideTag("RenderType","Transparent");
            EditorUtility.SetDirty(glass);
            var stationFixtures = station.Cast<Transform>().Where(t => t.name == "Transit_Twin_Tube_Luminaire")
                .SelectMany(t => t.GetComponentsInChildren<Light>()).ToArray();

            float cursor = .08f;
            for (int i = 0; i < centres.Length; i++)
            {
                float z = centres[i], width = widths[i], height = heights[i];
                float left = z - width * .5f, right = z + width * .5f;
                Wall(cursor, left, 0f, 13.05f);
                Wall(left, right, height, 13.05f);
                cursor = right;
                Transform portal;
                if (i < 4)
                    portal = station.Find("Transit_Left_Sealed_" + (i + 1));
                else
                {
                    portal = MakeMarker(root, "Metro_Rail_Service_Portal", new Vector3(-15.14f,0,z), -90f);
                    var moving=MakeMarker(portal,"Sealed_Tracked_Leaf",Vector3.zero);
                    BuildDetail("Rail_Service_Steel_Leaf",moving,new Vector3(0,height*.5f,0),
                        new Vector3(width,height,.10f),mats["PanelDark"],true);
                    foreach (int side in new[] {-1,1})
                        BuildDetail("Service_Bulkhead_Steel_Jamb",portal,new Vector3(side*(width*.5f+.045f),height*.5f,-.02f),
                            new Vector3(.09f,height+.08f,.24f),steel,true);
                    BuildDetail("Service_Bulkhead_Header",portal,new Vector3(0,height+.055f,0),
                        new Vector3(width+.18f,.11f,.24f),steel,true);
                    BuildDetail("Service_Door_Grip",moving,new Vector3(width*.32f,1.17f,-.085f),
                        new Vector3(.16f,.055f,.07f),steel);
                }
                var leaf = portal.Find("Sealed_Tracked_Leaf");
                // The sealed portal art carries decorative stiffener bars and a lock case that
                // stand proud of the leaf face. On a swinging leaf they sweep through the fixed
                // jambs and the adjacent wall, which is the reported "wooden bars" flash. Only
                // the pressed leaf and its own lock hardware may move.
                foreach (var decoration in leaf.GetComponentsInChildren<Transform>(true))
                    if (decoration.name is "Station_Door_Formed_Stiffener" or "Station_Door_Lock_Case")
                        UnityEngine.Object.DestroyImmediate(decoration.gameObject);
                // Flush every remaining leaf detail with the leaf front so nothing can clip the
                // frame during the swing. The pressed leaf front sits at local z = -.047.
                foreach (var detail in leaf.GetComponentsInChildren<Transform>(true))
                    if (detail != leaf && detail.localPosition.z < -.045f)
                        detail.localPosition = new Vector3(detail.localPosition.x, detail.localPosition.y, -.044f);
                // Pivot the swing 14 cm inside the room. The leaf keeps its exact closed pose but
                // its arc now clears the jamb, headframe and sill completely.
                var hinge = MakeMarker(portal,"Metro_Side_Hinge",new Vector3(-width*.5f,0,.14f));
                leaf.SetParent(hinge,true);
                doors[i] = new MetroMechanism { part = hinge, turn = new Vector3(0,-92f,0) };
                SetMoving(hinge);
                if (leaf.Cast<Transform>().Any(child => child.name is "Station_Door_Formed_Stiffener" or "Station_Door_Lock_Case"))
                    throw new InvalidOperationException("Moving metro door still carries sealed-door trim: " + portal.name);
                // Handle follows the leaf, while the approach reference and structural jambs remain fixed.
                var handle = MakeMarker(leaf, "Metro_Physical_Door_Handle", new Vector3(.37f,1.18f,-.18f));
                var doorHit = portal.GetComponentInChildren<BoxCollider>();
                var handleHit = leaf.gameObject.AddComponent<BoxCollider>();
                handleHit.center = new Vector3(0,height*.5f,-.16f);
                handleHit.size = new Vector3(width,height,.23f);
                handleHit.isTrigger = true;
                Bind(leaf, handle, portal, new Vector3(.12f,0,-.81f), actions[i], "Kapıyı aç", HandGripProfile.Handle, doorHit?.transform);
                FacilitySign(portal,new Vector3(0,height+.28f,-.17f),0,MetroRoomSigns[i],.083f,mats["PanelDark"]);
                lights[i] = Guide(root,new Vector3(-15.29f,height+.54f,z),90f, i == 4 ? 2.9f : 3.8f);
                rooms[i] = MakeMarker(sectorRoot,"Metro_Room_" + (i + 1),new Vector3(-15.45f,0,z), 90f);
                if (i < 4)
                {
                    float length = i == 2 ? 12.8f : 9.8f;
                    float span = i == 2 ? 9.6f : 8.0f;
                    ShellRoom(rooms[i], length, span, i == 2 ? 4.35f : 3.5f, width, i);
                    speakers.Add(speaker(rooms[i],new Vector3(-span*.45f,2.65f,-length+.16f),180f,12f));
                }
            }
            Wall(cursor,78.3f,0f,13.05f);
            var energySafetyFloor = art.Surface("rubber_tiles", "EnergyInsulatingFloor",
                new Vector2(4f,4.9f), new Color(.83f,.86f,.85f));
            rooms[1].Find("Metro_Room_Finished_Slab").GetComponent<Renderer>().sharedMaterial = energySafetyFloor;

            var controlRoom = rooms[0];
            float controlDesk = DeskTop(controlRoom,new Vector3(-1.72f,0,-6.7f),2.25f);
            float offlineDesk = DeskTop(controlRoom,new Vector3(2.03f,0,-7.28f),2.05f);
            float meetingTop = DeskTop(controlRoom,new Vector3(0,0,-3.35f),2.05f);
            PropModel(controlRoom,"office_notepads",new Vector3(.35f,meetingTop,-3.35f),8f,.34f,false);
            dressing.Place("metal_stool_01",controlRoom,new Vector3(-1.05f,0,-3.35f),90f,solid:true,size:.74f);
            dressing.Place("metal_stool_03",controlRoom,new Vector3(1.05f,0,-3.35f),-90f,solid:true,size:.74f);
            PropModel(controlRoom,"office_notepads",new Vector3(2.48f,offlineDesk,-7.13f),-12f,.42f,false);
            ConsoleHousing(controlRoom,new Vector3(2.05f,offlineDesk,-7.25f),false);
            var control = Monitor(controlRoom,new Vector3(-1.72f,controlDesk,-6.62f),11);
            InstallMetroComputer(control,controlRoom,new Vector3(-1.72f,0,-5.54f),MetroAction.UseControl);
            DressMetroControl(dressing, controlRoom, controlDesk, offlineDesk);
            var transferHinge = MakeMarker(controlRoom,"Metro_Transfer_Access_Panel",new Vector3(-.45f,1.07f,-9.46f));
            hardware.Place("metro_control_enclosure",transferHinge,new Vector3(0,-.29f,0),size:.68f,moving:true);
            var coverHandle = MakeMarker(transferHinge,"Transfer_Cover_TwoHand_Grip",new Vector3(0,.08f,.085f));
            MakeHit(transferHinge,Vector3.zero,new Vector3(.68f,.72f,.24f));
            Bind(transferHinge,coverHandle,controlRoom,new Vector3(-.45f,0,-8.72f),MetroAction.RemoveAccessPanel,
                "Güç panosunu çıkar",HandGripProfile.Handle);
            SetMoving(transferHinge);
            var transferSound = CreateAudioEmitter(transferHinge, "Metro_Panel_Release_Audio",
                new Vector3(0,.08f,.08f), .85f, 7f, "Interactions");
            metro.ConfigureTransferPanelAudio(transferSound, RailSfx("Transfer_Panel_Release"));
            var transferMotion = new MetroMechanism { part = transferHinge, shift = new Vector3(.81f,-.54f,.25f), turn = new Vector3(19f,62f,0) };
            var transfer = BuildAccessDock(mats,controlRoom,"Metro_Charged_Festek_Transfer",new Vector3(-.45f,1.07f,-9.53f),.53f,"Şarj edilmiş Feştek’i tak");
            transfer.RetainDeviceForUpgrade();
            art.Place("modular_electric_cables",controlRoom,new Vector3(-.79f,1.34f,-9.55f),90f,size:1.52f);

            var energyRoom = rooms[1];
            art.Place("portable_generator",energyRoom,new Vector3(-2.62f,0,-4.33f),90f,solid:true,size:1.35f);
            art.Place("modular_airduct_rectangular_01",energyRoom,new Vector3(0,3.0f,-6.6f),90f,size:2.4f);
            DressMetroEnergy(dressing, energyRoom);
            var chargingBox = MakeMarker(energyRoom,"Charge_Connection_Box",new Vector3(-.33f,0,-9.32f));
            float chargeFront = WallCabinetFront(energyRoom,-.33f,-9.68f,"metro_control_enclosure",.64f,1.19f);
            chargingBox.localPosition = new Vector3(-.33f,0,chargeFront+.025f);
            float energyDesk=DeskTop(energyRoom,new Vector3(1.80f,0,-6.75f),1.60f);
            var energy = Monitor(energyRoom,new Vector3(1.80f,energyDesk,-6.75f),13);
            var source = MakeMarker(energyRoom,"Generator_Hardwired_End",new Vector3(-2.1f,.58f,-4.63f));
            var plug = CAD(energyRoom,"Plug",new Vector3(-1.31f,.018f,-4.96f),Quaternion.Euler(90f,0,0),5.9f,amber);
            // KiCad XT60 is longitudinal along +Y. CAD rotates it onto local +Z.
            plug.localRotation=Quaternion.Euler(0f,134f,0f);
            var tail=MakeMarker(plug,"XT60_Cable_Exit",new Vector3(0,0,-.036f));
            MakeHit(plug,Vector3.zero,new Vector3(.24f,.21f,.22f));
            Bind(plug,plug,energyRoom,new Vector3(-1.08f,0,-4.55f),MetroAction.PickUpCable,"Kabloyu al",CableGrip(AuthoredGrip.Pickup));
            BuildDetail("Charge_Receptacle_Mount",energyRoom,new Vector3(-.35f,.84f,chargeFront+.015f),
                new Vector3(.22f,.19f,.04f),metroConsoleSteel);
            var receptacle = CAD(energyRoom,"Receptacle",new Vector3(-.35f,.84f,chargeFront+.035f),Quaternion.Euler(90f,0,0),5.9f,steel);
            var socket = MakeMarker(receptacle,"Cabinet_XT60_Seat",new Vector3(0,0,.038f),180f);
            MakeHit(receptacle,Vector3.forward*.10f,new Vector3(.45f,.46f,.40f));
            var alignment = MakeMarker(receptacle,"XT60_PreSeat",new Vector3(0,0,.138f),180f);
            Bind(receptacle,alignment,energyRoom,new Vector3(-.35f,0,chargeFront+.62f),MetroAction.ConnectCable,"Kabloyu bağla",CableGrip(AuthoredGrip.Seat));
            var charging = BuildAccessDock(mats,energyRoom,"Metro_Feştek_Şarj_Yuvası",new Vector3(.70f,1.07f,-9.53f),.59f,"Feştek’i şarj yuvasına tak");
            charging.RetainDeviceForUpgrade();
            var vent = MakeMarker(energyRoom,"Charging_Device_Ventilation",new Vector3(.85f,2.71f,-9.40f));
            var fanHousing = TurbinePart(vent,"TurbineHousing",steel);
            var fanRotor = TurbinePart(vent,"TurbineRotor",mats["PanelSteel"]);
            var fanAudio = CreateAudioEmitter(fanHousing.transform,"Charger_Exhaust_Fans",Vector3.zero,1.0f,7f,"Environment");
            fanAudio.clip = AtmosphereAudio("Facility_Extract_Vent.ogg");
            fanAudio.loop = true;
            var ventilation = vent.gameObject.AddComponent<MetroVentMotor>();
            ventilation.Configure(fanRotor.transform,fanAudio);
            var lead = MakeMarker(energyRoom,"Generator_Power_Lead",Vector3.zero);
            CableStrip(lead);
            var cross = CableStrip(MakeMarker(lead,"Cross_Section",Vector3.zero,90f));
            var leadPhysics = lead.gameObject.AddComponent<MetroCable>();
            leadPhysics.Configure(source,tail,actor,cross);

            var distributionRoom = rooms[2];
            var breakers = new GameObject[3];
            var breakerFronts = new float[3];
            string[] labels = { "AYDINLATMA", "GÜVENLİK SİSTEMLERİ", "METRO GÜÇ HATTI" };
            for (int i = 0; i < breakers.Length; i++)
            {
                float x = -2.95f + 2.95f * i;
                float front = breakerFronts[i] = WallCabinetFront(distributionRoom,x,-12.655f,"metro_breaker_cabinet",0f,2.22f);
                FacilitySign(distributionRoom,new Vector3(x,2.46f,-12.49f),180f,labels[i],.088f,mats["PanelDark"]);
                BuildDetail("Breaker_Control_Mount",distributionRoom,new Vector3(x,1.22f,front+.012f),
                    new Vector3(.26f,.19f,.035f),metroConsoleSteel);
                var p = CAD(distributionRoom,"Button",new Vector3(x,1.22f,front+.038f),Quaternion.Euler(0,180f,0),4,steel);
                Button(p,distributionRoom,new Vector3(x,0,front+.86f),(MetroAction)((int)MetroAction.LightingSwitch + i),labels[i] + " — başlat");
                BuildDetail("Breaker_Indicator_Base",distributionRoom,new Vector3(x+.16f,1.38f,front+.012f),
                    new Vector3(.065f,.065f,.035f),metroConsoleSteel);
                var indicator = MakeMarker(distributionRoom,"Cabinet_Indicator_Mount",new Vector3(x+.16f,1.38f,front+.033f));
                breakers[i] = MakeMarker(indicator,"Circuit_Confirmed_Light",Vector3.zero).gameObject;
                var lamp = CreateFinaleLight(breakers[i].transform,"Confirmation",Vector3.zero,new Color(.12f,.92f,.31f),.68f,.93f);
                lamp.shadows = LightShadows.None;
            }
            art.Place("steel_frame_shelves_02",distributionRoom,new Vector3(-3.85f,0,-8.2f),90f,solid:true,size:2.05f);
            art.Place("industrial_pastic_container",distributionRoom,new Vector3(-3.75f,0,-6.9f),size:.48f);
            float fuseBench = DeskTop(distributionRoom,new Vector3(-2.75f,0,-5.8f),1.75f);
            new TransitArt(TeachingAndMaintenanceArt,"Maintenance_").Place("screwdrivers_02",
                distributionRoom, new Vector3(-3.31f,fuseBench+.002f,-5.91f), 16f);
            var fusePanelRoot = MakeMarker(distributionRoom,"Power_Unit_Fuse_Door",new Vector3(2.64f,1.30f,breakerFronts[2]+.065f));
            var body = CAD(fusePanelRoot,"Schurter",new Vector3(-.09f,0,0),Quaternion.Euler(0,0,90f),10f,aged);
            MakeHit(fusePanelRoot,Vector3.zero,new Vector3(.43f,.45f,.22f));
            Bind(fusePanelRoot,body,distributionRoom,new Vector3(2.64f,0,breakerFronts[2]+.93f),MetroAction.OpenFusePanel,
                "Sigorta kapağını aç",HandGripProfile.Handle);
            var fuseMotion = new MetroMechanism { part = fusePanelRoot, shift = new Vector3(-.19f,0,.15f), turn = new Vector3(0,82f,0) };
            var fuseSlot = MakeMarker(distributionRoom,"Power_Fuse_Cartridge_Seat",new Vector3(2.64f,1.3f,breakerFronts[2]+.08f));
            var brokenFuse = CAD(distributionRoom,"Fuse",fuseSlot.localPosition,Quaternion.identity,7.4f,aged);
            MakeHit(brokenFuse,Vector3.zero,new Vector3(.25f,.24f,.23f));
            Bind(brokenFuse,brokenFuse,distributionRoom,new Vector3(2.64f,0,breakerFronts[2]+1.01f),MetroAction.WithdrawFuse,"Arızalı sigortayı çıkar",HandGripProfile.Handle);
            MakeHit(fuseSlot,Vector3.zero,new Vector3(.19f,.21f,.17f));
            Bind(fuseSlot,fuseSlot,distributionRoom,new Vector3(2.64f,0,breakerFronts[2]+1.02f),MetroAction.InsertFuse,"Yedek sigortayı tak",HandGripProfile.Handle);
            var spareFuse = CAD(distributionRoom,"Fuse",new Vector3(-2.98f,fuseBench+.025f,-5.70f),Quaternion.Euler(4f,-28f,0),7.4f,clean);
            MakeHit(spareFuse,Vector3.zero,new Vector3(.26f,.19f,.22f));
            Bind(spareFuse,spareFuse,distributionRoom,new Vector3(-2.98f,0,-4.86f),MetroAction.TakeSpareFuse,"Yedek sigortayı al",HandGripProfile.Handle);
            StoreablePart(spareFuse,"MetroSpareFuse","Yedek Sigorta","Metro güç hattındaki arızalı sigortanın yerine takılır.","Fuse",HandGripProfile.Handle);
            float statusDesk=DeskTop(distributionRoom,new Vector3(-.20f,0,-8.10f),1.50f);
            var distribution = Monitor(distributionRoom,new Vector3(-.20f,statusDesk,-8.10f),14);
            FacilitySign(distributionRoom,new Vector3(4.63f,1.78f,-5.33f),90f,
                "BAŞLATMA SIRASI\n1. AYDINLATMA    2. GÜVENLİK SİSTEMLERİ    3. METRO GÜÇ HATTI",.053f,mats["PanelDark"]);
            BuildMetroReport(distributionRoom,new Vector3(-2.43f,fuseBench+.015f,-5.85f));
            DressMetroDistribution(dressing, distributionRoom);

            var routeRoom = rooms[3];
            float routingDesk = DeskTop(routeRoom,new Vector3(0,0,-6.76f),2.25f);
            PropModel(routeRoom,"office_notepads",new Vector3(.72f,routingDesk,-6.62f),12f,.43f,false);
            art.Place("worn_metal_rack",routeRoom,new Vector3(3.28f,0,-4.32f),90f,solid:true,size:1.66f);
            var route = Monitor(routeRoom,new Vector3(0,routingDesk,-6.73f),11);
            var routeOptions = new Text[3];
            string[] names = { "SERVİS İSTASYONU", "DEPOLAMA MERKEZİ", "ANA MERKEZ" };
            for (int i = 0; i < 3; i++)
            {
                // Retain serialized readout references for save/scene compatibility; never place a second world-space menu.
                routeOptions[i] = ScreenText(route.transform.parent.parent,Vector3.zero,.55f,.145f,11);
                routeOptions[i].text = names[i];
                routeOptions[i].enabled = false;
            }
            float firstFront = WallCabinetFront(routeRoom,-2.48f,-9.655f,"metro_control_enclosure",.58f,1.36f);
            float secondFront = WallCabinetFront(routeRoom,2.56f,-9.655f,"metro_control_enclosure",.58f,1.36f);
            // These are fixed network cabinets, not duplicate quest controls.
            CAD(routeRoom,"Terminal",new Vector3(-2.48f,1.13f,firstFront+.015f),Quaternion.identity,8.5f,steel);
            CAD(routeRoom,"Terminal",new Vector3(2.56f,1.13f,secondFront+.015f),Quaternion.identity,8.5f,steel);
            var dataModule = CAD(routeRoom,"DataModule",new Vector3(2.42f,.10f,secondFront+.46f),Quaternion.identity,3.1f,clean);
            // Legacy serialized instance only; no physical pickup in the new PC handshake.
            dataModule.gameObject.SetActive(false);
            StoreablePart(dataModule,"MetroDataModule","Veri Modülü","İkinci güzergâh terminalini etkinleştirir.","DataModule",HandGripProfile.Card);
            var dataSlot = MakeMarker(routeRoom,"Second_Terminal_Data_Seat",new Vector3(2.56f,.93f,secondFront+.24f));
            dataSlot.gameObject.SetActive(false);
            art.Place("modular_electric_cables",routeRoom,new Vector3(-.43f,1.23f,-8.42f),size:3.35f);

            InstallMetroComputer(route,routeRoom,new Vector3(0,0,-5.63f),MetroAction.SelectMainCenter);
            DressMetroRoute(dressing, routeRoom);
            var (serviceEntrance, barrier, manual, serviceScreen) = Service();
            var mast = station.Find("TR_SignalMast");
            var mastLens = mast.GetComponentInChildren<MeshRenderer>();
            int signalSlot = Array.FindIndex(mastLens.sharedMaterials,m=>m != null &&
                (m.name.Contains("Signal") || m.name.Contains("Amber")));
            var railSignal = CreateFinaleLight(mast,"Rail_Path_Signal",new Vector3(0,1.82f,-.18f),
                new Color(.84f,.16f,.10f),.92f,3.2f);
            railSignal.shadows = LightShadows.None;
            var boarding = MakeMarker(root,"Metro_Boarding_Indicator",Vector3.zero).gameObject;
            var effects = CreateAudioEmitter(root,"Metro_Station_Systems",new Vector3(-8f,1.6f,34f),3f,30f,"Interactions");
            BuildJourney(boarding.transform);
            dialogue.Configure(voices,captions,playerVoice,speakers.ToArray());
            metro.Configure(actor,station,dialogue,objectives,journey,doors,fuseMotion,transferMotion,barrier,manual,
                plug,socket,leadPhysics,brokenFuse,spareFuse,fuseSlot,dataModule,dataSlot,charging,transfer,serviceEntrance,
                boarding,rooms.Select(t=>t.gameObject).ToArray(),lights,breakers,stationFixtures,control,energy,distribution,
                serviceScreen,route,routeOptions,ventilation,railSignal,mastLens,signalSlot,effects,AtmosphereAudio("Facility_Metal_Access.wav"),
                MetroSfx("Facility_Electrical"),FinaleAudio("Finale/Cab_Motor_Fault"),MetroSfx("Freight_Motor"));
            metro.ConfigureActionAudio(
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Door_HeavyHingeOpen.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Door_HandleLatch.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Festek_Pickup.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Festek_ButtonClick.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/Lift_Rail_Load.wav"));

            float WallCabinetFront(Transform room,float x,float wall,string id,float bottom,float size)
            {
                var cabinet = hardware.Place(id,room,new Vector3(x,bottom,wall),solid:true,size:size);
                Bounds bounds = BoundsIn(cabinet);
                cabinet.localPosition += Vector3.forward * (.012f-bounds.min.z);
                return cabinet.localPosition.z + bounds.max.z;
            }

            LineRenderer CableStrip(Transform target)
            {
                var strip = target.gameObject.AddComponent<LineRenderer>();
                strip.sharedMaterial = rubber;
                strip.alignment = LineAlignment.View;
                strip.useWorldSpace = true;
                strip.widthMultiplier = .032f;
                strip.numCornerVertices = 6;
                strip.numCapVertices = 5;
                strip.shadowCastingMode = ShadowCastingMode.Off;
                strip.receiveShadows = false;
                return strip;
            }

            HandGripProfile CableGrip(AuthoredGrip pose)
            {
                var profile = HandGripProfile.Handle;
                profile.pose = pose;
                profile.objectRadius = .024f;
                profile.palmPad = .012f;
                profile.gripAheadOfKnuckles = .010f;
                profile.closure = .76f;
                profile.elbowOffset = new Vector3(.36f,.65f,.16f);
                return profile;
            }

            void StoreablePart(Transform model,string id,string title,string details,string cad,HandGripProfile grip)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources/Inventory"))
                    AssetDatabase.CreateFolder("Assets/Resources","Inventory");
                string path = $"Assets/Resources/Inventory/Inventory_{id}.asset";
                var definition = AssetDatabase.LoadAssetAtPath<InventoryItemDefinition>(path);
                if (definition == null)
                {
                    definition = ScriptableObject.CreateInstance<InventoryItemDefinition>();
                    AssetDatabase.CreateAsset(definition,path);
                }
                var preview = AssetDatabase.LoadAssetAtPath<GameObject>(MetroExpansionCAD+cad+".obj");
                definition.Configure("metro."+id,title,details,null,preview,grip,true);
                EditorUtility.SetDirty(definition);
                model.gameObject.AddComponent<MetroQuestItem>().Configure(definition);
            }

            void Wall(float from, float to, float bottom, float top)
            {
                if (to <= from + .001f) return;
                BuildDetail("Station_Left_Envelope",station,new Vector3(-15.5f,(top+bottom)*.5f,(from+to)*.5f),
                    new Vector3(.42f,top-bottom,to-from),concrete,true);
            }

            void ShellRoom(Transform room,float length,float width,float height,float opening,int index)
            {
                // Separate wall/floor variants use the actual architectural dimensions.
                // Reuse existing licensed texture maps; no new texture allocations.
                Color wallTone = index switch
                {
                    0 => new Color(.91f,.93f,.91f), // control: slightly green-grey plaster
                    1 => new Color(.92f,.88f,.81f), // generator: warmer stained wall
                    2 => new Color(.86f,.89f,.92f), // distribution: cool concrete
                    _ => new Color(.91f,.92f,.94f)
                };
                Material sourceWall = index == 2 ? ceiling : concrete;
                var sideWall = Tiled("V23_Room"+index+"_Side",sourceWall,new Vector2(length/1.8f,height/1.8f),wallTone);
                var backWall = Tiled("V23_Room"+index+"_Back",sourceWall,new Vector2((width+.38f)/1.8f,height/1.8f),wallTone);
                var slab = Tiled("V23_Room"+index+"_Slab",floor,new Vector2(width/1.9f,(length+.48f)/1.9f),floor.color);
                var soffit = Tiled("V23_Room"+index+"_Soffit",ceiling,new Vector2((width+.38f)/2.4f,(length+.38f)/2.4f),ceiling.color);
                float run = (width-opening)*.5f;
                var returnWall = Tiled("V23_Room"+index+"_Return",sourceWall,new Vector2(run/1.8f,height/1.8f),wallTone);
                slab.SetFloat("_GlossMapScale",.60f);
                sideWall.SetFloat("_GlossMapScale",.62f);
                backWall.SetFloat("_GlossMapScale",.62f);
                returnWall.SetFloat("_GlossMapScale",.62f);
                foreach (var mat in new[] { slab, sideWall, backWall, returnWall }) EditorUtility.SetDirty(mat);
                BuildDetail("Metro_Room_Finished_Slab",room,new Vector3(0,-.17f,-length*.5f),
                    new Vector3(width,.34f,length+.48f),slab,true);
                BuildDetail("Metro_Room_Concrete_Ceiling",room,new Vector3(0,height+.13f,-length*.5f),
                    new Vector3(width+.38f,.26f,length+.38f),soffit,true);
                BuildDetail("Metro_Room_Back_Wall",room,new Vector3(0,height*.5f,-length),
                    new Vector3(width+.38f,height,.29f),backWall,true);
                foreach (int side in new[] {-1,1})
                {
                    BuildDetail("Metro_Room_Concrete_Return",room,new Vector3(side*width*.5f,height*.5f,-length*.5f),
                        new Vector3(.29f,height,length),sideWall,true);
                    BuildDetail("Metro_Room_Front_Return",room,new Vector3(side*(opening*.5f+run*.5f),height*.5f,-.18f),
                        new Vector3(run,height,.28f),returnWall,true);
                    art.Place("modular_electric_cables",room,new Vector3(side*(width*.5f-.23f),height-.34f,-length*.64f),90f,size:2.98f);
                }
                // Keep the original two modeled fixtures. Broad, overlapping
                // beams lift the aisle and walls without doubling pixel lights.
                var front = lightBank(room,new Vector3(-.67f,height,-length*.30f),1.85f,9.8f,112f,false);
                var rear = lightBank(room,new Vector3(.72f,height,-length*.75f),1.65f,9.5f,108f,true);
                front.innerSpotAngle=48f;
                rear.innerSpotAngle=46f;
                front.color=index==1 ? new Color(.98f,.88f,.72f) : new Color(.83f,.92f,1f);
                rear.color=index==2 ? new Color(.79f,.90f,1f) : new Color(.94f,.94f,.84f);
                // Existing licensed alarm housings, mounted by mesh bounds on
                // an empty entrance-side wall bay; no new interaction/collider.
                int mountSide = index % 2 == 0 ? -1 : 1;
                float inside = mountSide*(width*.5f-.145f);
                var alarm=art.Place("fire_alarm",room,new Vector3(inside,1.55f,-1.35f),-mountSide*90f,size:.22f);
                Bounds fit=MetroBoundsInFrame(alarm,room);
                float edge=mountSide>0?fit.max.x:fit.min.x;
                alarm.localPosition += Vector3.right*(inside-mountSide*.006f-edge);
            }

            MetroGuideLamp Guide(Transform parent, Vector3 at, float yaw, float intensity, bool boardingLamp=false)
            {
                var fixture = dressing.Place("security_light",parent,at,yaw,moving:true,size:boardingLamp ? .23f : .34f);
                fixture.name = boardingLamp ? "Metro_Boarding_Guide_Light" : "Metro_Door_Guide_Fixture";
                var (lens,slot) = dressing.FixtureEmitter(fixture,"security_light","TransitMat02");
                var material = lens.sharedMaterials[slot];
                material.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(material);
                Bounds hull = MetroBoundsInFrame(fixture,parent);
                float wallEdge = boardingLamp ? hull.max.x : hull.min.x;
                fixture.localPosition += Vector3.right * (at.x - wallEdge);
                Vector3 exit = PracticalOpticalExit(lens, slot, parent, .021f);
                var lamp = CreateFinaleLight(parent,boardingLamp ? "Boarding_Threshold_Guidance" : "Metro_Physical_Guide",
                    exit,boardingLamp ? new Color(.68f,.94f,.79f) : new Color(.30f,.88f,.54f),
                    intensity,boardingLamp ? 3.5f : 5.1f);
                lamp.transform.SetParent(fixture,true);
                AimPracticalAtFloor(lamp,65f,boardingLamp ? 35f : 42f);
                var guide = fixture.gameObject.AddComponent<MetroGuideLamp>();
                guide.Configure(lamp,lens,slot);
                return guide;
            }

            void Bind(Transform target,Transform grip,Transform space,Vector3 stand,MetroAction a,string text,
                HandGripProfile profile,Transform housing = null)
            {
                var approach = MakeMarker(space,a + "_Approach",stand);
                var contact = target.gameObject.AddComponent<InteractionTarget>();
                contact.Configure(grip,PreferredInteractionHand.Left,"",.87f,.64f,1f);
                contact.ConfigureApproach(approach,null);
                contact.ConfigurePhysicalContact(2.21f,.85f,profile);
                float relativeHeight = grip.position.y - space.TransformPoint(stand).y;
                if (relativeHeight < .50f && a != MetroAction.InspectCamera)
                {
                    contact.ConfigureGuidedTouch(.72f);
                    contact.ConfigureHandTiming(.78f,.18f,.70f,.84f);
                    contact.ConfigureApproach(approach,null,posture:RequiredInteractionPosture.Crouching);
                }
                if (a==MetroAction.ConnectCable)
                {
                    contact.ConfigureGuidedTouch(.22f);
                    contact.ConfigureApproach(approach,null,posture:RequiredInteractionPosture.Crouching);
                }
                if (housing != null) contact.ConfigureContactHousing(housing);
                target.gameObject.AddComponent<MetroInteraction>().Configure(metro,a,text);
            }

            void Button(Transform target,Transform space,Vector3 stand,MetroAction a,string text)
            {
                MakeHit(target,Vector3.forward*.06f,new Vector3(.44f,.38f,.36f));
                Bind(target,target,space,stand,a,text,HandGripProfile.Button);
            }

            GameObject ConsoleHousing(Transform parent,Vector3 at,bool live)
            {
                var body = InstantiateFbx("Assets/Environment/Original/Terminal/Security_Console.fbx","HATTES_CRT_Console",parent,
                    at,Quaternion.identity,Vector3.one,false);
                foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>())
                {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        string n = materials[i].name.ToLowerInvariant();
                        materials[i] = n.Contains("glass") || n.Contains("screen") ? mats["PanelDark"] : metroConsoleSteel;
                    }
                    renderer.sharedMaterials = materials;
                }
                Bounds consoleBounds = BoundsIn(body.transform);
                MakeHit(body.transform,consoleBounds.center,consoleBounds.size,false);
                if (live)
                {
                    var glow = CreateFinaleLight(body.transform,"CRT_Surface_Spill",new Vector3(0,.38f,.25f),
                        new Color(.21f,.78f,.43f), .27f,1.33f);
                    glow.shadows = LightShadows.None;
                }
                return body;
            }

            Text Monitor(Transform parent,Vector3 at,int fontSize)
            {
                var body = ConsoleHousing(parent,at,true);
                return ScreenText(body.transform,new Vector3(0,.401f,.231f),.54f,.306f,fontSize);
            }

            void InstallMetroComputer(Text readout, Transform room, Vector3 stand, MetroAction action)
            {
                Transform canvas = readout.transform.parent;
                Transform housing = canvas.parent;
                var screen = MakeMarker(housing,"Metro_HATTES_Screen",canvas.localPosition+Vector3.forward*.04f);
                screen.localRotation = canvas.localRotation;
                var target = MakeMarker(housing,"Metro_HATTES_Interaction",screen.localPosition);
                MakeHit(target,Vector3.forward*.045f,new Vector3(.65f,.40f,.24f));
                var reach = target.gameObject.AddComponent<InteractionTarget>();
                reach.Configure(screen,PreferredInteractionHand.Either,"",1.0f,0f,1f);
                reach.ConfigurePhysicalContact(2.15f,.83f,HandGripProfile.Device);
                reach.ConfigureApproach(MakeMarker(room,"Metro_HATTES_Approach",stand),null);
                reach.ConfigureContactHousing(housing);
                var audio = CreateAudioEmitter(housing,"HATTES_Computer_Audio",Vector3.zero,.5f,4f,"Interactions");
                var terminal = target.gameObject.AddComponent<HattesTerminal>();
                terminal.Configure(reach,screen,audio,null,null,objectives);
                terminal.ConfigureMetro(metro,action,readout);
                readout.enabled = false;
            }

            (GameObject,MetroMechanism,MetroMechanism,Text) Service()
            {
                const float startX = -17.43f;
                const float endZ = 99f;
                var serviceSector = MakeMarker(root,"Rail_Maintenance_Service_Sector",Vector3.zero);
                var ambient = CreateAudioEmitter(serviceSector,"Rail_Service_Extract",new Vector3(startX,2.82f,74f),
                    3.4f,24f,"Environment");
                ambient.clip = AtmosphereAudio("Facility_Extract_Vent.ogg");
                ambient.loop = true;
                ambient.playOnAwake = true;
                ambient.volume = .17f;
                AddLocalizedCreak(serviceSector,new Vector3(startX-.9f,2.6f,81f));
                var threshold = MakeMarker(serviceSector,"Service_Threshold",new Vector3(-15.5625f,0,51.4f));
                BuildDetail("Service_Threshold_Floor",threshold,new Vector3(0,-.173f,0),new Vector3(.265f,.34f,1.60f),floor,true);
                for (int i = 0; i < 7; i++)
                {
                    float z = 53f+i*6.6f;
                    BuildDetail("Service_Concrete_Slab",serviceSector,new Vector3(startX,-.17f,z),new Vector3(3.47f,.34f,6.6f),floor,true);
                    BuildDetail("Service_RC_Soffit",serviceSector,new Vector3(startX,3.69f,z),new Vector3(3.70f,.27f,6.61f),ceiling,true);
                    BuildDetail("Service_Long_West_Wall",serviceSector,new Vector3(startX-1.76f,1.80f,z),new Vector3(.28f,3.6f,6.61f),concrete,true);
                    if (i == 0) BuildDetail("Service_Threshold_Return",serviceSector,new Vector3(startX,1.8f,49.65f),new Vector3(3.7f,3.6f,.23f),concrete,true);
                    if (i >= 1)
                        BuildDetail("Service_Long_East_Wall",serviceSector,new Vector3(startX+1.76f,1.8f,z),new Vector3(.28f,3.6f,6.61f),concrete,true);
                    else
                    {
                        BuildDetail("Service_Entry_East_Return",serviceSector,new Vector3(startX+1.76f,1.8f,54.25f),new Vector3(.28f,3.6f,4.12f),concrete,true);
                        BuildDetail("Service_Entry_East_Short",serviceSector,new Vector3(startX+1.76f,1.8f,50.15f),new Vector3(.28f,3.6f,.90f),concrete,true);
                    }
                    if (i % 2 == 0)
                    {
                        lightBank(serviceSector,new Vector3(startX+.39f,3.57f,z),3.0f,7.6f,106f,false);
                        art.Place("modular_airduct_rectangular_01",serviceSector,new Vector3(startX-.95f,3.18f,z),90f,size:2.4f);
                    }
                    if (i % 2 == 1)
                        lightBank(serviceSector,new Vector3(startX+.39f,3.57f,z),2.15f,7.2f,104f,false);
                    if (i % 3 == 1) art.Place("industrial_pastic_container",serviceSector,new Vector3(startX-1.05f,0,z),90f,size:.42f);
                    if (i % 2 == 0)
                    {
                        var conduit=art.Place("modular_electric_cables",serviceSector,
                            new Vector3(startX+1.35f,2.78f,z),0f,size:1.30f);
                        Bounds fit=MetroBoundsInFrame(conduit,serviceSector);
                        conduit.localPosition += Vector3.right*(startX+1.60f-fit.max.x);
                    }
                    BuildDetail("Service_Arch_Girder",serviceSector,new Vector3(startX,3.43f,z-3.1f),new Vector3(3.67f,.22f,.32f),steel);
                }
                var found = AddProp(serviceSector,"security_camera_02",new Vector3(startX-.71f,0,68.2f),32f,.32f,false).transform;
                SetMoving(found);
                MakeHit(found,Vector3.zero,new Vector3(.32f,.23f,.34f));
                Bind(found,found,serviceSector,new Vector3(startX,0,67.62f),MetroAction.InspectCamera,
                    "Hasarlı güvenlik kamerasını incele",HandGripProfile.Handle);
                AddProp(serviceSector,"industrial_storage_cart",new Vector3(startX-.91f,0,74.8f),0,.88f,true);
                art.Place("old_military_compressor",serviceSector,new Vector3(startX-1.04f,0,59.4f),90f,solid:true,size:.76f);
                BuildDetail("Service_Observation_Threshold_Slab",serviceSector,new Vector3(startX,-.17f,96.205f),
                    new Vector3(3.47f,.34f,.61f),floor,true);
                BuildDetail("Service_Observation_Threshold_Roof",serviceSector,new Vector3(startX,3.69f,96.205f),
                    new Vector3(3.70f,.27f,.61f),ceiling,true);
                foreach (float side in new[] {-1f,1f})
                    BuildDetail("Service_Observation_Threshold_Wall",serviceSector,new Vector3(startX+side*1.76f,1.8f,96.205f),
                        new Vector3(.28f,3.6f,.61f),concrete,true);
                BuildDetail("Control_Observation_Slab",serviceSector,new Vector3(-5.62f,-.17f,endZ),new Vector3(27.20f,.34f,4.98f),floor,true);
                BuildDetail("Control_Observation_Soffit",serviceSector,new Vector3(-5.62f,3.72f,endZ),new Vector3(27.20f,.27f,4.98f),ceiling,true);
                BuildDetail("Control_Observation_Back",serviceSector,new Vector3(-5.62f,1.8f,endZ+2.49f),new Vector3(27.20f,3.6f,.26f),concrete,true);
                BuildDetail("Control_Observation_West_End",serviceSector,new Vector3(-19.22f,1.8f,endZ),new Vector3(.28f,3.6f,4.98f),concrete,true);
                BuildDetail("Control_Observation_Front",serviceSector,new Vector3(-3.99f,1.8f,endZ-2.49f),new Vector3(23.53f,3.6f,.26f),concrete,true);
                BuildDetail("Observation_Concrete_Window_Sill",serviceSector,new Vector3(7.70f,.45f,endZ),new Vector3(.26f,.9f,4.98f),concrete,true);
                BuildDetail("Observation_Concrete_Window_Header",serviceSector,new Vector3(7.70f,3.08f,endZ),new Vector3(.26f,1.04f,4.98f),concrete,true);
                // Transparent side through which the track mechanism is observed.
                var pane=BuildDetail("Rail_Observation_Glass",serviceSector,new Vector3(7.70f,1.73f,endZ),new Vector3(.025f,1.68f,5.02f),glass,true);
                var paneRenderer=pane.GetComponent<MeshRenderer>();
                paneRenderer.shadowCastingMode=ShadowCastingMode.Off;
                paneRenderer.receiveShadows=false;
                // Glass remains a physical barrier but no longer casts an opaque shadow.
                foreach (float offset in new[] {-2.49f,0f,2.49f})
                    BuildDetail("Observation_Glass_Mullion",serviceSector,new Vector3(7.70f,1.74f,endZ+offset),
                        new Vector3(.075f,1.72f,.045f),steel);
                for (int i=0;i<4;i++) lightBank(serviceSector,
                    new Vector3(i == 3 ? 6.48f : -16f+i*7.2f,3.57f,endZ),5.6f,9.2f,110f,false);
                speakers.Add(speaker(serviceSector,new Vector3(4.6f,2.7f,endZ+2.34f),0f,15f));
                DressMetroService(dressing, serviceSector, startX, endZ);
                float barrierDesk = DeskTop(serviceSector,new Vector3(6.91f,0,endZ+1.39f),1.84f);
                var panel = Monitor(serviceSector,new Vector3(6.91f,barrierDesk,endZ+1.43f),15);
                panel.transform.parent.parent.localRotation = Quaternion.Euler(0,180f,0);
                InstallMetroComputer(panel,serviceSector,new Vector3(6.9f,0,endZ+.35f),MetroAction.OperateBarrier);
                var valve = MakeMarker(serviceSector,"Service_Manual_Hydraulic_Lock",new Vector3(7.45f,1.19f,endZ-.88f),90f);
                BuildDetail("Hydraulic_Sill_Mount",serviceSector,new Vector3(7.56f,1.04f,endZ-.88f),
                    new Vector3(.20f,.29f,.28f),steel,true);
                dressing.Place("modular_pipes_plastic_01",serviceSector,new Vector3(7.53f,.10f,endZ-1.02f),90f,size:.80f);
                ValveMesh(valve,"ValveBody",Vector3.zero,.30f,false);
                var wheel = MakeMarker(valve,"Hydraulic_Lock_Handwheel",new Vector3(0,0,-.142f));
                ValveMesh(wheel,"ValveWheel",Vector3.zero,.24f,true);
                MakeHit(wheel,Vector3.zero,new Vector3(.30f,.30f,.18f));
                var edge = MakeMarker(wheel,"Lock_Wheel_Grip",new Vector3(0,.101f,0),180f);
                var wheelGrip=HandGripProfile.Handle;
                wheelGrip.pose=AuthoredGrip.Turn;
                wheelGrip.closure=.94f;
                Bind(wheel,edge,serviceSector,new Vector3(6.82f,0,endZ-.88f),MetroAction.ReleaseBarrierLock,
                    "Hidrolik kilidi çevir",wheelGrip,valve);
                var barrierLeaf = MakeMarker(root,"Rail_Lift_Mechanical_Leaf",new Vector3(11.68f,-1.1f,endZ+.62f));
                prop("TR_SecurityScreen",barrierLeaf,Vector3.zero,0,true);
                prop("TR_HatchDrive",root,new Vector3(14.62f,2.94f,endZ+.62f),0,true);
                SetMoving(barrierLeaf);
                return (serviceSector.gameObject,new MetroMechanism { part=barrierLeaf,shift=Vector3.up*5.20f },
                    new MetroMechanism { part=wheel,turn=new Vector3(0,0,330f) },panel);
            }

            GameObject ValveMesh(Transform parent,string id,Vector3 point,float span,bool moving)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(valvePath+id+".fbx");
                if (prefab == null) throw new InvalidOperationException("Missing wheel asset: "+id);
                var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                body.transform.SetParent(parent,false);
                body.transform.localPosition = point;
                var mount=MakeMarker(parent,id+"_Measured_Mount",point);
                body.transform.SetParent(mount,false);
                body.transform.localPosition=Vector3.zero;
                var bounds=BoundsIn(mount);
                if (id=="ValveWheel")
                {
                    // The flattest imported axis is the normal of the wheel. Align it with
                    // the mechanism's local Z rotation axis before measuring its diameter.
                    Vector3 axes=bounds.size;
                    if (axes.x<axes.z && axes.x<=axes.y) body.transform.localRotation=Quaternion.Euler(0,90f,0)*body.transform.localRotation;
                    else if (axes.y<axes.z && axes.y<axes.x) body.transform.localRotation=Quaternion.Euler(90f,0,0)*body.transform.localRotation;
                    bounds=BoundsIn(mount);
                }
                float measured=LongestSide(bounds.size);
                if (measured<.0001f) throw new InvalidOperationException("Empty valve model: "+id);
                body.transform.localScale *= span/measured;
                var fitted=BoundsIn(mount);
                body.transform.localPosition -= fitted.center;
                if (Mathf.Abs(LongestSide(BoundsIn(mount).size)-span)>.004f)
                    throw new InvalidOperationException("Incorrect valve physical span: "+id);
                foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = valveSurface;
                if (moving) SetMoving(body.transform);
                return body;
            }

            void BuildJourney(Transform boardingRoute)
            {
                var train = station.Find(MetroTrainName);
                var car = train.Find("Carriage_02");
                Bounds trainBounds=MetroBoundsInFrame(train,station);
                float leftClear=trainBounds.min.x-.28f, rightClear=trainBounds.max.x+.28f;
                foreach (string id in new[] { "TR_TractionControl","TR_TrackJunction","TR_SignalMast","TR_SwitchMotor" })
                {
                    var obj=station.Find(id);
                    if (obj!=null) KeepRightOfTrack(obj,station,rightClear);
                }
                var drive=root.Find("TR_HatchDrive");
                if (drive!=null) KeepRightOfTrack(drive,station,rightClear);
                var assembly = FindDeep(car,"DoorAssemblies");
                var firstLeaf = assembly.Cast<Transform>().Where(t=>t.name.StartsWith("Door_") &&
                    car.InverseTransformPoint(t.position).x < 0).OrderBy(t=>Mathf.Abs(car.InverseTransformPoint(t.position).z)).First();
                string partnerName=firstLeaf.name.Substring(0,firstLeaf.name.Length-1)+(firstLeaf.name.EndsWith("a",StringComparison.Ordinal)?"b":"a");
                var pairedLeaf=assembly.Find(partnerName);
                if (pairedLeaf==null) throw new InvalidOperationException("Metro boarding door partner missing.");
                var leaves = new[] { firstLeaf,pairedLeaf };
                if (leaves.Length != 2) throw new InvalidOperationException("Metro boarding leaf pair not found.");
                float z = leaves.Average(t=>station.InverseTransformPoint(t.position).z);
                var motion = new List<MetroMechanism>();
                foreach (var leaf in leaves)
                {
                    var limit = leaf.Find("FutureSlidingStop");
                    motion.Add(new MetroMechanism { part=leaf,shift=leaf.parent.InverseTransformVector(limit.position-leaf.position) });
                }
                foreach (Transform rail in station.Cast<Transform>().Where(t=>t.name=="TR_PlatformGuard").ToArray())
                    if (Mathf.Abs(rail.localPosition.z-z) < 3.1f) DestroyImmediateIfPresent(rail.gameObject);
                DestroyImmediateIfPresent(station.Find("Station_Platform_Rail_Collider").gameObject);
                Guard(0f,z-1.15f,station);
                Guard(z+1.15f,60f,station);
                var gate = MakeMarker(root,"Metro_Boarding_Locked_Gate",Vector3.zero);
                Guard(z-1.15f,z+1.15f,gate);
                float deckX = station.InverseTransformPoint(car.TransformPoint(new Vector3(-1.30f,1.10f,0))).x;
                float deckY = station.InverseTransformPoint(car.TransformPoint(new Vector3(0,1.10f,0))).y;
                float bridgeStart=9.94f, bridgeEnd=deckX+.20f;
                float bridgeSpan=Mathf.Max(.38f,bridgeEnd-bridgeStart);
                var step = MakeMarker(boardingRoute,"Retractable_Boarding_Threshold",new Vector3((bridgeStart+bridgeEnd)*.5f,deckY-.04f,z));
                var metalDeck = prop("TR_DrainGrating",step,new Vector3(0,-.054f,0),90,false);
                metalDeck.transform.localScale = new Vector3(.78f,1f,.78f);
                MakeHit(step,Vector3.zero,new Vector3(bridgeSpan,.08f,1.48f),false);
                // Travel with the fixed header above the sliding pair, never with a leaf.
                float doorZ = leaves.Average(t=>car.InverseTransformPoint(t.position).z);
                lights[5] = Guide(car,new Vector3(-1.374f,3.17f,doorZ),-90f,1.1f,true);
                var pa = speaker(car,new Vector3(1.22f,2.47f,-1.38f),90f,12f);
                var railway = CreateAudioEmitter(train,"Metro_Bogie_Motion_Audio",Vector3.up*.56f,2.3f,19f,"Environment");
                railway.dopplerLevel = 0f;
                railway.volume = .62f;
                foreach (int side in new[] {-1,1})
                {
                    var vestibule = MakeMarker(car,"Closed_Passenger_Vestibule",new Vector3(0,2.06f,side*8.39f));
                    MakeHit(vestibule,Vector3.zero,new Vector3(2.55f,1.89f,.105f),false);
                }
                // Dedicated moving practicals: independent of imported fixture LOD and station retirement.
                for (int lampIndex=0;lampIndex<4;lampIndex++)
                {
                    var lamp = CreateFinaleLight(car,"Train_Cabin_Lamp",new Vector3(0,2.85f,-6f+lampIndex*4f),
                        new Color(.93f,.91f,.84f),.38f,3.35f);
                    AimPracticalAtFloor(lamp,120f,85f);
                    lamp.shadows=LightShadows.None;
                    lamp.enabled=false;
                }
                var window = MakeMarker(car,"Tifas_Window_End",new Vector3(1.374f,2.29f,3.8f),-90f);
                var handLeft = MakeMarker(window,"Tifas_Window_Grip_L",new Vector3(-.44f,-.18f,-.04f));
                var handRight = MakeMarker(window,"Tifas_Window_Grip_R",new Vector3(.44f,-.18f,-.04f));
                var mascot = WindowMascot(car);
                var sparks = MakeMarker(car,"Metro_Rail_Spark_Emission",new Vector3(.92f,.03f,3.92f)).gameObject.AddComponent<ParticleSystem>();
                var particleMain = sparks.main;
                particleMain.playOnAwake = false;
                particleMain.loop = false;
                particleMain.duration = .92f;
                particleMain.simulationSpace = ParticleSystemSimulationSpace.World;
                particleMain.gravityModifier = .63f;
                particleMain.startLifetime = new ParticleSystem.MinMaxCurve(.25f,.62f);
                particleMain.maxParticles = 58;
                particleMain.startSpeed = new ParticleSystem.MinMaxCurve(1.3f,3.6f);
                particleMain.startSize = new ParticleSystem.MinMaxCurve(.015f,.039f);
                particleMain.startColor = new Color(1f,.66f,.25f);
                var sparkRenderer = sparks.GetComponent<ParticleSystemRenderer>();
                const string sparkMaterialPath = MAT_DIR + "/Metro_Rail_Sparks.mat";
                var sparkShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/FacilityLocalizedHaze.shader");
                if (sparkShader == null) throw new InvalidOperationException("Missing rail spark shader.");
                var sparkMaterial = AssetDatabase.LoadAssetAtPath<Material>(sparkMaterialPath);
                if (sparkMaterial == null)
                {
                    sparkMaterial = new Material(sparkShader);
                    AssetDatabase.CreateAsset(sparkMaterial, sparkMaterialPath);
                }
                sparkMaterial.shader = sparkShader;
                sparkMaterial.SetColor("_Tint", new Color(1f,.54f,.16f));
                sparkMaterial.SetFloat("_Dust", 1f);
                EditorUtility.SetDirty(sparkMaterial);
                sparkRenderer.sharedMaterial = sparkMaterial;
                sparkRenderer.shadowCastingMode = ShadowCastingMode.Off;
                sparkRenderer.receiveShadows = false;
                sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                sparkRenderer.lengthScale = 2.7f;
                sparkRenderer.velocityScale = .15f;
                var emission = sparks.emission;
                emission.rateOverTime = 0;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f,(short)26), new ParticleSystem.Burst(.36f,(short)22) });
                var spray = sparks.shape;
                spray.angle = 27f;
                spray.rotation = new Vector3(-57f,158f,0f);
                var tunnelRoot = MakeMarker(root,"Metro_Track_Tunnel_Pool",Vector3.zero);
                var tunnel = tunnelRoot.gameObject.AddComponent<MetroTunnel>();
                var pool = new Transform[13];
                for (int i=0;i<pool.Length;i++)
                {
                    var tile = MakeMarker(tunnelRoot,"Track_Pooled_Segment_"+i,Vector3.forward*(MetroTunnel.FirstBoundary+i*MetroTunnel.SegmentLength));
                    pool[i]=tile;
                    BuildDetail("Track_Service_Slab",tile,new Vector3(11.68f,-1.35f,9f),new Vector3(8.33f,.37f,18.02f),shell);
                    BuildDetail("Track_Tunnel_Soffit",tile,new Vector3(11.68f,5.81f,9f),new Vector3(8.35f,.36f,18.02f),ceiling);
                    foreach (int side in new[] {-1,1})
                        BuildDetail("Track_Tunnel_Concrete_Lining",tile,new Vector3(11.68f+side*4.02f,2.25f,9f),
                            new Vector3(.22f,6.91f,18.02f),concrete);
                    for (int j=0;j<3;j++) prop("TR_RailBayLow",tile,new Vector3(11.68f,-1.035f,3f+6f*j),0,false);
                    var tray=prop("TR_CableTrayHanger",tile,new Vector3(14.65f,5.15f,9f),90f,false);
                    tray.transform.localScale *= .45f;
                    KeepRightOfTrack(tray.transform,tile,rightClear);
                    var cableA=art.Place("modular_electric_cables",tile,new Vector3(15.0f,3.95f,4.5f),0f,moving:true,size:1.65f);
                    var cableB=art.Place("modular_electric_cables",tile,new Vector3(15.0f,3.95f,13.5f),0f,moving:true,size:1.65f);
                    KeepRightOfTrack(cableA,tile,rightClear);
                    KeepRightOfTrack(cableB,tile,rightClear);
                    var duct=art.Place("modular_airduct_rectangular_01",tile,new Vector3(8.12f,4.75f,9f),0f,moving:true,size:1.35f);
                    Bounds ductBounds=MetroBoundsInFrame(duct,tile);
                    if (ductBounds.max.x>leftClear)
                        duct.localPosition += Vector3.left*(ductBounds.max.x-leftClear);
                    if (i % 3 == 0)
                    {
                        var emergency = art.Place("industrial_pipe_lamp",tile,new Vector3(15.35f,2.38f,9f),-90f,moving:true,size:.42f);
                        var glow = CreateFinaleLight(emergency,"Tunnel_Emergency_Practical",new Vector3(0,.06f,.19f),
                            new Color(.82f,.71f,.46f),.85f,5.3f);
                        glow.shadows = LightShadows.None;
                    }
                    if (i % 2 == 0) lightBank(tile,new Vector3(8.40f,5.62f,8f),2.0f,5.5f,48f,false);
                    SetMoving(tile);
                }
                tunnel.Configure(station,pool);
                var retire = station.Cast<Transform>().Where(t =>
                    t != root && t != train && t.name != "Metro_Rail_Approach_Shell").Select(t => t.gameObject).Concat(
                    new[] { sectorRoot.gameObject, serviceEntrance }).ToArray();
                SetMoving(train);
                int carriageLayer = LayerMask.NameToLayer("MetroCarriage");
                if (carriageLayer >= 0)
                {
                    foreach (var renderer in train.GetComponentsInChildren<Renderer>(true))
                        if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer) renderer.gameObject.layer=carriageLayer;
                    // Exclude station and tunnel lighting from the carriage geometry, not
                    // only pooled tunnel lights. Keep real cabin fixtures on the train.
                    foreach (var light in station.GetComponentsInChildren<Light>(true))
                        if (!light.transform.IsChildOf(train)) light.cullingMask &= ~(1 << carriageLayer);
                    int passengerMask=1<<carriageLayer;
                    foreach (var renderer in actor.GetComponentsInChildren<Renderer>(true))
                        passengerMask |= 1<<renderer.gameObject.layer;
                    foreach (var light in train.GetComponentsInChildren<Light>(true))
                        if (light.name=="Train_Cabin_Lamp") light.cullingMask=passengerMask;
                }
                journey.Configure(train,car,window,handLeft,handRight,step,gate.gameObject,motion.ToArray(),
                    car.GetComponentsInChildren<Light>(true).Where(l=>l.name=="Train_Cabin_Lamp").ToArray(),
                    retire,tunnel,mascot,sparks,pa,railway,RailSfx("Rail_Carriage_Rumble_CC0"),RailSfx("Rail_Metal_Scrape_CC0"),
                    FinaleAudio("Finale/Cab_Motor_Fault"),FinaleAudio("Finale/Collapse_Impact"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>(MetroExpansionAudio+"WakeConcern.ogg"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>(MetroExpansionAudio+"WakeUp.ogg"));
                var leavesAudio = CreateAudioEmitter(car, "Metro_Leaf_Motion_Audio",
                    car.InverseTransformPoint(leaves[0].position) + Vector3.up * 1.3f, 1.2f, 12f, "Interactions");
                leavesAudio.dopplerLevel = 0f;
                journey.ConfigureCarriageDoorAudio(leavesAudio, RailSfx("Carriage_Leaf_Closing"));
                journey.ConfigureExtraAudio(
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/Finale/Cab_Door_Shut.wav"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/Finale/Shaft_Orchestral_Tension.wav"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/Tifas_Crawl_Palm.wav"));

                var vocal=CreateAudioEmitter(window,"Tifas_Window_Voice",new Vector3(0,.21f,-.41f),1.5f,9f,"Environment");
                var strike=CreateAudioEmitter(window,"Tifas_Glass_Contact",Vector3.zero,1.4f,7f,"Environment");
                vocal.dopplerLevel=strike.dopplerLevel=0f;
                AudioClip Effect(string file)
                {
                    var sample=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/"+file+".wav");
                    if (!sample) throw new InvalidOperationException("Missing window effect "+file);
                    return sample;
                }
                journey.ConfigureWindow(vocal,strike,Effect("Tifas_Window_Growl"),Effect("Tifas_Classroom_Roar"),
                    Effect("Tifas_Kick_Recoil"),Effect("Tifas_Window_Hit_A"),Effect("Tifas_Window_Hit_B"));

                void KeepRightOfTrack(Transform obj,Transform frame,float limit)
                {
                    Bounds measured=MetroBoundsInFrame(obj,frame);
                    // Shrink decorative hardware only when it cannot fit between the swept
                    // carriage envelope and the inner retaining wall. No train scaling here.
                    float available=15.58f-limit;
                    if (available>.05f && measured.size.x>available)
                    {
                        obj.localScale *= available/measured.size.x;
                        measured=MetroBoundsInFrame(obj,frame);
                    }
                    float shift=limit-measured.min.x;
                    if (shift>0f) obj.position += frame.TransformVector(Vector3.right*shift);
                    else if (measured.max.x>15.58f && available>0f)
                        obj.position += frame.TransformVector(Vector3.left*(measured.max.x-15.58f));
                }

                void Guard(float from,float to,Transform target)
                {
                    var plate = MakeMarker(target,"Platform_Protective_Collider",new Vector3(10.11f,.73f,(from+to)*.5f));
                    MakeHit(plate,Vector3.zero,new Vector3(.08f,1.46f,to-from),false);
                }
            }
        }

        private static GameObject TurbinePart(Transform parent,string id,Material material)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TransitModels+"MetroMotor/"+id+".fbx");
            if (prefab == null) throw new InvalidOperationException("Missing turbine mesh: "+id);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.transform.SetParent(parent,false);
            model.transform.localScale = Vector3.one*.41f;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial=material;
            return model;
        }

        private static BoxCollider MakeHit(Transform t,Vector3 center,Vector3 size,bool trigger = true)
        {
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = center; box.size = size; box.isTrigger = trigger;
            return box;
        }

        private static Transform CAD(Transform parent,string name,Vector3 at,Quaternion rotation,float factor,Material surface)
        {
            var pivot = MakeMarker(parent,name,at);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MetroExpansionCAD+name+".obj");
            if (prefab == null) throw new InvalidOperationException("Missing KiCad model: "+name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.transform.SetParent(pivot,false);
            model.transform.localRotation = rotation;
            model.transform.localScale *= factor;
            // Normalize the actual imported mesh in the pivot frame: source unit scales vary.
            float span = name switch
            {
                "Button" => .065f, "Plug" => .075f, "Receptacle" => .075f,
                "Terminal" => .23f, "DataModule" => .10f, "DataPort" => .12f,
                "Fuse" => .14f, "Schurter" => .23f, _ => 0f
            };
            if (span>0f)
            {
                Bounds bounds=BoundsIn(pivot);
                float measured=LongestSide(bounds.size);
                if (measured<.0001f) throw new InvalidOperationException("Empty CAD mesh: "+name);
                model.transform.localScale *= span/measured;
                model.transform.localPosition -= BoundsIn(pivot).center;
            }
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = surface;
            return pivot;
        }

        private static float DeskTop(Transform room,Vector3 at,float size)
        {
            GameObject desk = PropModel(room,"metal_office_desk",at,180f,size);
            var bounds = BoundsIn(desk.transform);
            return room.InverseTransformPoint(desk.transform.TransformPoint(bounds.center + Vector3.up*bounds.extents.y)).y;
        }

        private static GameObject PropModel(Transform parent,string id,Vector3 at,float yaw,float scale,bool solid = true)
        {
            var instance = ExistingProp(parent,id,"Metro_"+id,at,yaw,scale,solid);
            return instance != null ? instance : throw new InvalidOperationException("Metro workstation asset not found: "+id);
        }

        private static Text ScreenText(Transform parent,Vector3 at,float width,float height,int fontSize)
        {
            var go = new GameObject("HATTES_World_Screen",typeof(RectTransform),typeof(Canvas));
            go.transform.SetParent(parent,false);
            go.transform.localPosition=at;
            go.transform.localRotation=Quaternion.Euler(0,180f,0);
            go.transform.localScale=Vector3.one*.002f;
            go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var panel = (RectTransform)go.transform;
            panel.sizeDelta = new Vector2(width,height)/.002f;
            var copy = new GameObject("Screen_Copy",typeof(RectTransform),typeof(Text));
            copy.transform.SetParent(go.transform,false);
            var rt = (RectTransform)copy.transform;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.one*4;
            rt.offsetMax = Vector2.one*-4;
            var text = copy.GetComponent<Text>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize=fontSize;
            text.color=new Color(.46f,1f,.65f);
            text.alignment=TextAnchor.MiddleCenter;
            text.raycastTarget=false;
            return text;
        }

        private static AudioClip RailSfx(string name) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/Metro/" + name + ".ogg")
            ?? throw new InvalidOperationException("Missing Metro railway audio: " + name);

        private static AudioClip MetroSfx(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/"+name+".wav");

        private static void BuildMetroReport(Transform room,Vector3 at)
        {
            const string path = "Assets/Resources/Documents/report_002_metro_maintenance.asset";
            var doc = AssetDatabase.LoadAssetAtPath<CollectedDocument>(path);
            if (doc == null)
            {
                doc = ScriptableObject.CreateInstance<CollectedDocument>();
                AssetDatabase.CreateAsset(doc,path);
            }
            doc.id = CollectedDocument.MetroMaintenanceId;
            doc.title = "BAKIM RAPORU — HATTES SYSTEMS";
            doc.body = "Ana merkeze ulaşım hattında meydana gelen enerji dalgalanmaları nedeniyle metro sistemi geçici olarak devre dışı bırakılmıştır.\n\n" +
                "Enerji dağıtımı yeniden başlatılmadan önce arızalı sigortaların değiştirilmesi zorunludur.\n\n" +
                "Tünellerden gelen tanımlanamayan mekanik sesler nedeniyle gece bakım işlemleri askıya alınmıştır.";
            doc.author = "";
            EditorUtility.SetDirty(doc);
            var report = MakeMarker(room,"Metro_Bakım_Raporu",at);
            var paperModel = PropModel(report,"office_notepads",Vector3.zero,3f,.24f,false);
            SetMoving(paperModel.transform);
            Transform paper = paperModel.GetComponentInChildren<MeshRenderer>().transform;
            MakeHit(report,Vector3.zero,new Vector3(.25f,.12f,.32f));
            var reach = report.gameObject.AddComponent<InteractionTarget>();
            reach.Configure(report,PreferredInteractionHand.Left,"",.85f,.65f,1f);
            reach.ConfigurePhysicalContact(1.75f,.5f,HandGripProfile.Paper);
            reach.ConfigureApproach(MakeMarker(room,"Metro_Report_Approach",new Vector3(at.x,0,at.z+.95f)),null);
            var audio = CreateAudioEmitter(report,"Paper_Handling",Vector3.zero,.4f,3f,"Interactions");
            audio.clip = MetroSfx("Reception_Paper");
            report.gameObject.AddComponent<DocumentPickup>().Configure(doc,reach,paper,audio);
        }

        private static TifasCrawl WindowMascot(Transform car)
        {
            var puppet = MakeMarker(car,"Metro_Tifas_Outside",new Vector3(2f,-1f,2.48f));
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(MascotAssets + "Tifas_Mascot.fbx");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.transform.SetParent(puppet,false);
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterial = CreateCustomPbrMat("Mascot_Original_Casing",MascotAssets+"Mascot_Albedo.png",
                MascotAssets+"Mascot_MetallicSmoothness.png",null,Color.white,.29f);
            skin.quality=SkinQuality.Bone4;
            FitTifasModel(model,skin,3.55f);
            var fingersA = new Transform[15];
            var fingersB = new Transform[15];
            for (int i=0;i<15;i++) { fingersA[i]=FindDeep(model.transform,$"bone_{10+i}"); fingersB[i]=FindDeep(model.transform,$"bone_{29+i}"); }
            var robot = puppet.gameObject.AddComponent<TifasCrawl>();
            robot.Configure(model.transform,FindDeep(model.transform,"MascotNeck"),FindDeep(model.transform,"MascotHead"),
                FindDeep(model.transform,"MascotJaw"),FindDeep(model.transform,"UpperA"),FindDeep(model.transform,"ElbowA"),
                FindDeep(model.transform,"WristA"),FindDeep(model.transform,"UpperB"),FindDeep(model.transform,"ElbowB"),
                FindDeep(model.transform,"WristB"),fingersA,fingersB,new Vector3(-.1758f,-.5000f,-.1649f),
                new Vector3(.1758f,-.2032f,.1496f),null,null);
            if (!robot.IsConfigured) throw new InvalidOperationException("Window Tıfas rig is incomplete.");
            puppet.gameObject.SetActive(false);
            return robot;
        }
    }
}
