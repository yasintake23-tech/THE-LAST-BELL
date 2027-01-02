using System;
using System.Collections.Generic;
using System.Linq;
using TheLastBell.Cinematics;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string TransitModels = "Assets/Environment/Original/Transit/";
        private const string TransitAudio = "Assets/Audio/Chapter2/Maten/Transit/";
        private const float StationLength = 78f;
        private const float StationWidth = 31f;
        private const float StationCeiling = 13f;

        [Serializable] private sealed class TransitModel { public string id; public float span; }
        [Serializable] private sealed class TransitModelCatalog { public TransitModel[] models; }

        private static void BuildForgottenTransit(Transform hall, Dictionary<string, Material> mats,
            ChapterDialogue subtitles, ChapterObjectiveManager objectives)
        {
            var existing = FindDeep(hall, "North_Future_Clearance");
            var receptionDoor = existing.GetComponent<SecurityAccessDoor>();
            var route = MakeMarker(existing, "Maten_Transit_Corridor", Vector3.zero);
            var vestibule = MakeMarker(existing, "Transit_Fixed_Entrance_Vestibule", Vector3.zero);
            // The reception wall's near face is at +.13. Put the moving leaf behind it,
            // so it disappears into the wall pocket and never travels across its visible face.
            const float pocketDepth = .28f;
            existing.Find("Sealed_Tracked_Leaf").localPosition = Vector3.forward * pocketDepth;
            existing.Find("Unfinished_Area_Lock").localPosition = new Vector3(-3.1f, 0f, pocketDepth);
            var station = MakeMarker(route, "Harp_Transit_Station", Vector3.forward * ForgottenTransit.CorridorLength);
            var catalog = AssetDatabase.LoadAssetAtPath<TextAsset>(TransitModels + "ModelDimensions.json");
            var dimensions = JsonUtility.FromJson<TransitModelCatalog>(catalog.text).models.ToDictionary(m => m.id, m => m.span);
            var art = new TransitArt();
            var dressing = new TransitArt(MetroDressingPath, "MetroDressing_");
            var hardware = new TransitArt("Assets/Environment/External/MetroHardware/", "MetroHardware_");
            // Tints are near white because the aged 2026-12-11 surface maps carry their own
            // grime. A dark tint on a dark albedo collapsed the Metro rooms to muddy grey.
            var shell = art.Surface("concrete_wall_008", "RetainingConcrete", new(1f, 1f), new Color(.93f,.91f,.86f));
            var oxide = art.Surface("rusty_metal_02", "CorrodedSteel", new(1f, 1f), new Color(.87f,.86f,.81f));
            var dark = mats["PanelDark"];
            var steel = art.Surface("metal_plate", "TrackSteel", new(1f, 1f), new Color(.95f,.94f,.91f));
            var optics = CreateSimpleStandardMat("Transit_Optical_Diffuser", new Color(.70f,.75f,.72f), .14f,.53f,
                new Color(.12f,.13f,.11f));
            var metalGlass = CreateSimpleStandardMat("Transit_Dirty_Glazing", new Color(.08f,.135f,.145f), .28f,.77f);
            var paint = Tiled("Enamel", oxide, new(.7f,.85f), new Color(.42f,.48f,.36f));
            var signal = CreateSimpleStandardMat("Transit_Signal_Amber_Glass", new Color(.55f,.25f,.08f),.15f,.62f,
                new Color(.29f,.095f,.018f));
            var alloy = CreateSimpleStandardMat("Transit_Cut_Alloy", new Color(.45f,.47f,.46f), .8f,.43f);
            var palette = new Dictionary<string, Material>
            {
                ["Steel"] = steel, ["Oxide"] = oxide, ["Rubber"] = dark, ["Glass"] = metalGlass,
                ["Enamel"] = paint, ["Signal"] = signal, ["Lens"] = optics, ["Concrete"] = shell, ["Alloy"] = alloy
            };
            // Smoother formwork faces serve as the visual field. Retain the stained
            // set around damp piers and use construction joints on alternate bays.
            var corridorWall = art.Surface("concrete_wall_007", "PassageBoardForm", new(4.6f, 2.1f),
                new Color(.87f,.88f,.85f));
            var corridorFloor = Tiled("CorridorFloor", art.Surface("concrete_floor_02", "TrafficFloor", Vector2.one, Color.white), new(2.4f,3.2f), new Color(.91f,.90f,.86f));
            var girderPaint = art.Surface("rusty_painted_metal", "WeatheredEnamel", new(2.3f,.8f), new Color(.89f,.88f,.83f));
            var platformFloor = art.Surface("concrete_floor_painted", "PlatformFloor", new(6.8f,2.8f), new Color(.89f,.88f,.85f));
            var stationWall = art.Surface("concrete_wall_009", "VaultFormwork", new(5.4f,7.2f),
                new Color(.87f,.89f,.88f));
            var corridorCeiling = Tiled("ServiceCeiling", shell, new(2f,1.6f), new Color(.85f,.86f,.83f));
            var roof = Tiled("CofferCeiling", shell, new(7.4f,2.5f), new Color(.81f,.83f,.80f));
            // Shared repeats for actual repeated architectural bay sizes.
            // All variants share the source PBR texture references.
            var stainedBay = Tiled("V23_DampBay",shell,new Vector2(10f/1.8f,4.47f/1.8f),shell.color);
            var transitRoofBay = Tiled("V23_TransitRoofBay",corridorCeiling,new Vector2(6.4f/2.4f,10f/2.4f),corridorCeiling.color);
            var vaultBay = Tiled("V23_VaultBay",roof,new Vector2(31.24f/3f,9.77f/3f),roof.color);
            var platformBay = Tiled("V23_PlatformBay",platformFloor,new Vector2(25.42f/2.4f,9.75f/2.4f),platformFloor.color);
            var vaultPier = Tiled("V23_VaultPier",stationWall,new Vector2(.94f/1.8f,12.35f/1.8f),stationWall.color);
            foreach (var surface in new[] {stainedBay, transitRoofBay, vaultBay, platformBay, vaultPier})
            {
                surface.SetFloat("_GlossMapScale",.65f);
                EditorUtility.SetDirty(surface);
            }
            var yellow = CreateSimpleStandardMat("Transit_Worn_Yellow", new Color(.57f,.41f,.17f), .04f,.30f);
            var haze = AssetDatabase.LoadAssetAtPath<Shader>("Assets/FacilityLocalizedHaze.shader");
            if (haze == null) throw new InvalidOperationException("Transit needs the mobile dust shader.");
            const string dustPath = MAT_DIR + "/Transit_Optical_Dust.mat";
            var dustMaterial = AssetDatabase.LoadAssetAtPath<Material>(dustPath);
            if (dustMaterial == null) { dustMaterial = new Material(haze); AssetDatabase.CreateAsset(dustMaterial, dustPath); }
            dustMaterial.SetFloat("_Dust", 1f);
            dustMaterial.SetColor("_Tint", new Color(.17f,.17f,.15f));
            EditorUtility.SetDirty(dustMaterial);

            var depotSound = FinaleAudio("Finale/Cab_Lock_Bolt");
            var motorClip = FinaleAudio("SFX_Door_HeavyHingeOpen");
            var relayClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Power_RelayThunk.wav");
            var receptionMotor = CreateAudioEmitter(existing, "Transit_Existing_Reception_Door_Motor", new Vector3(0,2.93f,-.10f),
                2.2f, 17f, "Interactions");
            receptionDoor.ConfigureStoryDrive(receptionMotor, depotSound, motorClip, 2.85f);
            receptionDoor.ConfigureFollowingSector(route.gameObject);
            Pipe(existing,"Transit_Reception_Pendant_Support", new Vector3(0,3.67f,-.81f),
                new Vector3(0,5.40f,-.81f),.035f,steel);
            // Keep the threshold readable without flattening its wet concrete to white.
            var welcome = Lamp(existing, new Vector3(0,3.67f,-.81f), 4.6f, 10f, 78f, true);
            var lamps = new ForgottenTransit.Lamp[ForgottenTransit.GuidanceCount];
            var routeSpeakers = new List<AudioSource>();

            for (int bay = 0; bay < ForgottenTransit.CorridorLength / 10; bay++)
            {
                float z = 5f + bay * 10f;
                Transform envelope = bay == 0 ? vestibule : route;
                // Only the walkable floor starts at the threshold. The first visible
                // supports sit behind the full thickness of the reception wall (+.35).
                float wallStart = bay == 0 ? .35f : z - 5f;
                float wallLength = z + 5f - wallStart;
                float wallCenter = wallStart + wallLength * .5f;
                BuildDetail("Transit_Corridor_Floor", envelope, new Vector3(0,-.145f,z), new Vector3(6.40f,.29f,10f), corridorFloor, true);
                BuildDetail("Transit_Corridor_Roof", envelope,new Vector3(0,4.52f,wallCenter), new Vector3(6.40f,.38f,wallLength), transitRoofBay,true);
                for (int side = -1; side <= 1; side += 2)
                {
                    bool alcove = bay > 0 && bay < ForgottenTransit.CorridorLength / 10 - 1 && (bay + side) % 3 == 1;
                    float x = side * (alcove ? 3.06f : 2.66f);
                    BuildDetail("Transit_Concrete_Retaining_Wall", envelope,new Vector3(x,2.23f,wallCenter),new Vector3(.24f,4.47f,wallLength),
                        bay % 3 == 0 ? stainedBay : corridorWall,true);
                    BuildDetail("Transit_Reinforced_Bay_Pier", envelope,new Vector3(side*2.66f,2.19f,wallStart+.24f),
                        new Vector3(alcove ? 1.08f : .72f,4.39f,.42f),girderPaint,true);
                    BuildDetail("Transit_Kick_Protection", route,new Vector3(x - side*.14f,.40f,z),
                        new Vector3(.06f,.77f,9.62f),oxide);
                    Pipe(route,"Transit_Supply_Conduit",new Vector3(side*2.39f,3.64f,z-5f),new Vector3(side*2.39f,3.64f,z+5f),
                        .042f, oxide);
                    if (alcove)
                    {
                        for (int end = -1; end <= 1; end += 2)
                            BuildDetail("Transit_Alcove_Wall_Return",route,new Vector3(side*2.856f,2.23f,z+end*4.95f),
                                new Vector3(.44f,4.47f,.10f),corridorWall,true);
                        MountWallProp(route,"utility_box_02",new Vector3(side*2.78f,.92f,z+.7f),-side*90f,.48f,2.94f,steel);
                        Prop("TR_DrainGrating",route,new Vector3(side*2.05f,-.047f,z+1.55f));
                    }
                }
                BuildDetail("Transit_Cross_Brace", envelope, new Vector3(0,4.22f,wallStart+.24f), new Vector3(5.37f,.23f,.25f),girderPaint);
                Prop("TR_CableTrayHanger", route, new Vector3(-1.66f,4.34f,z-1.6f));
                if (bay % 2 == 0) BuildTransitDuct(art, route, new Vector3(1.68f,3.77f,z+2.39f), steel);
                if (bay % 2 == 0) routeSpeakers.Add(Speaker(route, new Vector3(-2.52f,3.50f,z-2f), -90f, 19f));
                if (bay % 3 == 0)
                {
                    float wall = bay > 0 ? 2.94f : 2.54f;
                    var mount = new Vector3(wall-.175f,3.08f,z+3.5f);
                    var fixture = AddProp(route,"industrial_wall_sconce",mount,-90f,.36f,false);
                    if (fixture == null) throw new InvalidOperationException("Missing transit wall sconce.");
                    FacilityMount(route,mount+Vector3.up*.14f,wall,steel);
                    var lamp = CreateFinaleLight(fixture.transform,"Transit_Wall_Practical",
                        fixture.transform.InverseTransformPoint(route.TransformPoint(mount+new Vector3(-.13f,.12f,0f))),
                        new Color(.79f,.87f,.83f),.5875f,4.8f);
                    AimPracticalAtFloor(lamp,87f,48f);
                    AtmosphereBed(route,new Vector3(2.13f,3.05f,z+2.2f), bay % 2 == 0, .17f, 16f);
                    AddLocalizedCreak(route,new Vector3(-2.21f,2.4f,z+1.7f));
                }
                if (bay % 3 == 1)
                    FacilitySign(route, new Vector3(-2.51f,2.47f,z+1.48f),90f, "SERVİS GEÇİDİ\nANA MERKEZ",.085f,dark);
                for (int dash = 0; dash < 3; dash++)
                    BuildDetail("Transit_Corridor_Worn_Lane",route,new Vector3(.92f,.007f,z-3.2f+dash*2.75f),
                        new Vector3(.038f,.013f,1.04f),yellow);
                if (bay == 2 || bay == 6)
                {
                    Prop("TR_FireCabinet",route,new Vector3(-2.43f,1.31f,z),-90f);
                    Prop("TR_EmergencyPhone",route,new Vector3(2.43f,1.49f,z-.86f),90f);
                }
            }
            for (int i = 0; i < lamps.Length; i++)
            {
                float z = 4.6f + i * (ForgottenTransit.CorridorLength - 12f) / (lamps.Length - 1);
                lamps[i] = Lamp(route,new Vector3(i % 2 == 0 ? -.32f : .32f,4.33f,z), 9f, 12.4f, 68f, true);
                lamps[i].checkpoint = z + 1.02f;
            }

            var portal = MakeMarker(route, "Transit_Ana_Merkez_Portal", Vector3.forward * (ForgottenTransit.CorridorLength - .1f));
            var frame = MakeMarker(portal,"Ana_Merkez_Fixed_Steel_Frame",Vector3.zero);
            var enclosure = Tiled("AnaMerkez_Galvanized", steel, new(2.4f,1f), new Color(.48f,.54f,.54f));
            BuildDetail("Portal_Service_Lintel", frame, new Vector3(0,4.20f,0),new Vector3(5.48f,.55f,.52f),shell,true);
            for (int side = -1; side <= 1; side += 2)
            {
                // The panels run between the front and rear cheeks with a clear throat throughout travel.
                BuildDetail("Portal_Front_Pocket_Cheek", frame, new Vector3(side*3.10f,1.89f,-.31f),
                    new Vector3(2.16f,3.78f,.15f),enclosure,true);
                BuildDetail("Portal_Rear_Pocket_Cheek", frame, new Vector3(side*3.10f,1.89f,.20f),
                    new Vector3(2.16f,3.78f,.13f),enclosure,true);
                BuildDetail("Portal_Front_Pocket_Lip", frame, new Vector3(side*2.046f,1.89f,-.327f),
                    new Vector3(.078f,3.78f,.16f),alloy);
                BuildDetail("Portal_Threshold_Sensor",frame,new Vector3(side*2.14f,.46f,-.405f),
                    new Vector3(.089f,.24f,.061f),signal);
                Prop("TR_HatchDrive",frame,new Vector3(side*1.26f,3.96f,-.20f));
            }
            BuildDetail("Portal_Captive_Upper_Rail",frame,new Vector3(0,3.84f,-.08f),new Vector3(5.35f,.12f,.30f),enclosure);
            BuildDetail("Portal_Swept_Sill",frame,new Vector3(0,.006f,0),new Vector3(5.35f,.011f,.46f),alloy);
            FacilitySign(frame,new Vector3(0,4.14f,-.282f),0,"ANA MERKEZ",.26f,dark);
            CeilingBank(portal,new Vector3(0,4.33f,-1.18f),2.55f*1.25f,7.3f,62f,false);
            Transform left = PortalLeaf(-1), right = PortalLeaf(1);
            var leftStop = MakeMarker(portal,"Left_Captive_Pocket",new Vector3(-3.09f,0,0));
            var rightStop = MakeMarker(portal,"Right_Captive_Pocket",new Vector3(3.09f,0,0));
            var stationDoor = portal.gameObject.AddComponent<SecurityAccessDoor>();
            var statusLens = BuildDetail("Portal_Authorization_Lens", portal, new Vector3(1.53f,4.09f,-.306f),
                new Vector3(.116f,.080f,.027f),signal).GetComponent<Renderer>();
            stationDoor.Configure(1,true,left,leftStop,statusLens,null,null,null);
            var drive = CreateAudioEmitter(portal,"Modular_Door_Drive",new Vector3(0,3.62f,-.27f),2.7f,17f,"Interactions");
            stationDoor.ConfigureStoryDrive(drive,depotSound,motorClip,3.85f,right,rightStop);
            stationDoor.ConfigureRetirementAudio(RailSfx("Carriage_Leaf_Closing"), RailSfx("Station_Lock_Seat"));
            stationDoor.ConfigureFollowingSector(station.gameObject);

            BuildTransitCorridorProps(art, route, steel);
            var stationSpeakers = BuildStation();
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(TransitAudio + "Dialogue.json");
            var script = JsonUtility.FromJson<MatenFirstContact.Script>(text.text);
            if (script?.lines?.Length != ForgottenTransit.TotalLines) throw new InvalidOperationException("Incomplete transit dialogue.");
            foreach (var line in script.lines)
            {
                var studio = AssetDatabase.LoadAssetAtPath<AudioClip>(TransitAudio + "Professional/" + line.id + ".wav");
                line.temporary = studio == null;
                line.clip = studio ?? AssetDatabase.LoadAssetAtPath<AudioClip>(TransitAudio + "Temporary/" + line.id + ".ogg");
                if (line.clip == null) throw new InvalidOperationException("Missing transit recording " + line.id);
            }
            Transform actor = GameObject.FindWithTag("Player").transform;
            var playerVoice = actor.Find("Maten_Player_Voice").GetComponent<AudioSource>();
            var roomWall = art.Surface("plaster_grey_04", "TechnicalRoomPaint", new(4.8f,2.3f),
                new Color(.92f,.94f,.93f));
            var roomCeiling = Tiled("TechnicalRoomCeiling", shell, new(1.6f,1.2f), new Color(.88f,.89f,.90f));
            var roomFloor = art.Surface("concrete_floor_02","TechnicalRoomFloor",new(2.4f,2.8f),new Color(.84f,.86f,.87f));
            BuildMetroExpansion(station, actor, art, dressing, hardware, mats, roomWall, shell, roomCeiling, girderPaint, roomFloor,
                subtitles, objectives, playerVoice, stationSpeakers, Prop, Speaker, CeilingBank);

            var transit = hall.gameObject.AddComponent<ForgottenTransit>();
            transit.Configure(route,station,actor,receptionDoor,stationDoor,welcome,lamps,relayClip,subtitles,objectives,
                playerVoice,routeSpeakers.ToArray(),stationSpeakers,script.lines);
            var previousArea = new List<GameObject>();
            // Leave the generated transform spine and the closed station portal in place.
            // Siblings below ChapterFinale own obsolete physical geometry.
            for (Transform keep = station; keep.parent != null &&
                keep.parent.name != "Chapter1_Gameplay_Systems"; keep = keep.parent)
                foreach (Transform sibling in keep.parent)
                    if (sibling != keep && sibling != portal && !actor.IsChildOf(sibling) &&
                        sibling.GetComponentInChildren<ChapterDialogue>(true) == null &&
                        sibling.GetComponentInChildren<ChapterObjectiveManager>(true) == null &&
                        sibling.GetComponentInChildren<SectorRetirement>(true) == null)
                        previousArea.Add(sibling.gameObject);
            var journey = station.GetComponentInChildren<MetroJourney>(true);
            journey.ConfigurePreviousArea(transit,previousArea.ToArray());
            // Filter by exact bound dialogue clips, not folder contents. Protect any shared
            // clip used for the journey, the scrape exchange or the incident reaction.
            var arrivalSpeech = new HashSet<AudioClip>(script.lines.Take(ForgottenTransit.CorridorLines).Select(line => line.clip));
            var departureSpeech = new HashSet<AudioClip>(script.lines.Skip(ForgottenTransit.CorridorLines).Select(line => line.clip));
            var retained = new HashSet<AudioClip>();
            CollectSpeech(hall.GetComponentInChildren<MatenFirstContact>(true),false);
            CollectSpeech(station.GetComponentInChildren<MetroDialogue>(true),true);
            arrivalSpeech.ExceptWith(departureSpeech);
            arrivalSpeech.ExceptWith(retained);
            departureSpeech.ExceptWith(retained);
            journey.ConfigurePriorSpeech(OrderedClips(arrivalSpeech), OrderedClips(departureSpeech));

            AudioClip[] OrderedClips(HashSet<AudioClip> bank) =>
                bank.Where(clip => clip != null).OrderBy(clip => clip.name, StringComparer.Ordinal).ToArray();

            void CollectSpeech(MonoBehaviour owner,bool metro)
            {
                if (owner==null) return;
                using var data=new SerializedObject(owner);
                var bank=data.FindProperty("lines");
                for (int i=0;i<bank.arraySize;i++)
                {
                    var entry=bank.GetArrayElementAtIndex(i);
                    var clip=entry.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                    var cue=entry.FindPropertyRelative("cue").stringValue;
                    if (metro && (cue is "Journey" or "Scrape" || entry.FindPropertyRelative("id").stringValue=="Metro_48"))
                        retained.Add(clip);
                    else if (metro) departureSpeech.Add(clip);
                    else arrivalSpeech.Add(clip);
                }
            }
            station.gameObject.SetActive(false);
            route.gameObject.SetActive(false);

            Transform PortalLeaf(int side)
            {
                var leaf = MakeMarker(portal, "Modular_Transit_Leaf_" + side, new Vector3(side*.99f,0,0));
                BuildDetail("Continuous_Portal_Core", leaf, new Vector3(0,1.87f,0),
                    new Vector3(1.98f,3.70f,.19f),enclosure,true);
                for (int plate = 0; plate < 4; plate++)
                {
                    float y = .48f + plate*.91f;
                    BuildDetail("Pressed_Steel_Module",leaf,new Vector3(0,y,-.126f),
                        new Vector3(1.91f,.85f,.064f),enclosure);
                    BuildDetail("Pressed_Steel_Seam",leaf,new Vector3(0,y+.404f,-.157f),
                        new Vector3(1.88f,.023f,.017f),dark);
                }
                SetMoving(leaf);
                return leaf;
            }

            AudioSource[] BuildStation()
            {
                const float edge = 10.22f;
                const float track = 11.68f;
                for (int bay = 0; bay < 8; bay++)
                {
                    float z = 4.875f + bay * 9.75f;
                    BuildDetail("Station_Admin_Side_Slab",station,new Vector3(-2.72f,-.19f,z),new Vector3(25.42f,.38f,9.75f),platformBay,true);
                    BuildDetail("Station_Track_Slab",station,new Vector3(11.35f,-1.33f,z),new Vector3(8.8f,.32f,9.77f),shell,true);
                    BuildDetail("Station_Right_Retaining_Wall",station,new Vector3(StationWidth*.5f,5.94f,z),new Vector3(.37f,14.2f,9.77f),
                        stationWall,true);

                    BuildDetail("Station_Overburden_Vault",station,new Vector3(0,StationCeiling+.25f,z),new Vector3(31.24f,.50f,9.77f),vaultBay,true);
                    BuildDetail("Station_Portal_Girder",station,new Vector3(0,12.3f,z-4.64f),
                        new Vector3(31.14f,.95f,.86f),girderPaint);
                    BuildDetail("Station_Platform_Riser",station,new Vector3(9.93f,-.55f,z),
                        new Vector3(.21f,1.15f,9.75f),girderPaint,true);
                    BuildDetail("Station_Platform_Formed_Coping",station,new Vector3(edge-.168f,-.046f,z),
                        new Vector3(.336f,.092f,9.75f),steel,true);
                    for (int column = 0; column < 3; column++)
                    {
                        float x = column == 0 ? -12.2f : column == 1 ? -3.87f : 14.77f;
                        BuildDetail("Station_Vault_Column",station,new Vector3(x,6.17f,z-4.53f),new Vector3(.84f,12.35f,.94f),
                            vaultPier,true);
                        BuildDetail("Station_Column_Shoe",station,new Vector3(x,.31f,z-4.53f),new Vector3(1.06f,.63f,1.07f),
                            oxide,true);
                    }
                    if (bay < 6)
                    {
                        SuspendedStationBank(new Vector3(-3.7f,9.94f,z),2.35f,22f,110f,true,StationCeiling);
                        SuspendedStationBank(new Vector3(10.2f,8.87f,z+.34f),bay % 2 == 0 ? 1.85f : 1.25f,20f,105f,false,StationCeiling);
                        Prop("TR_DrainGrating",station,new Vector3(edge-.58f,-.047f,z+1.0f));
                    }
                    else
                    {
                        Pipe(station,"Restricted_Suspended_Main",new Vector3(-7.92f,10.25f,z-5f),new Vector3(-7.92f,10.25f,z+5f),.12f,oxide);
                        BuildTransitDuct(art,station,new Vector3(1.87f,12.28f,z),steel);
                    }
                    for (int cable = 0; cable < 2; cable++)
                    {
                        float x = 4.89f + cable*.12f;
                        Pipe(station,"Station_Overhead_Feeder",new Vector3(x,12.87f,z-4.875f),
                            new Vector3(x,12.87f,z+4.875f),.033f,steel);
                    }
                    BuildDetail("Station_Feeder_Cleat",station,new Vector3(4.95f,12.922f,z),
                        new Vector3(.28f,.16f,.085f),steel);
                }

                // The entry faces inward. +X is the player's right when following the route.
                foreach (int side in new[] {-1,1})
                    BuildDetail("Station_Entry_Bulkhead_Wing",station,new Vector3(side*8.93f,6.42f,.31f),
                        new Vector3(13.16f,13.10f,.37f),stationWall,true);
                BuildDetail("Station_Entry_Bulkhead_Header",station,new Vector3(0,8.34f,.31f),
                    new Vector3(4.72f,9.52f,.37f),stationWall,true);
                BuildDetail("Station_Engineered_Rear_Buffer_Wall", station, new Vector3(11.11f,1.31f,.075f),
                    new Vector3(8.62f,4.96f,.30f),stationWall,true);
                BuildDetail("Tunnel_Upper_Transition_Bulkhead",station,new Vector3(11.27f,9.44f,78f),
                    new Vector3(9.04f,7.18f,.38f),stationWall,true);
                BuildDetail("Tunnel_Side_Transition_Return",station,new Vector3(7.11f,3f,78f),
                    new Vector3(1.12f,6.18f,.38f),stationWall,true);
                BuildDetail("Station_Restricted_End_Wall",station,new Vector3(-4.3f,6.42f,78f),
                    new Vector3(22.2f,13.1f,.38f),stationWall,true);

                for (int i = 0; i < 20; i++) Prop("TR_PlatformGuard",station,new Vector3(edge-.11f,0,1.5f+i*3f),90f);
                BuildDetail("Station_Platform_Rail_Collider",station,new Vector3(edge-.11f,.75f,29.99f),new Vector3(.085f,1.5f,60f),dark,true)
                    .GetComponent<Renderer>().enabled = false;
                BuildDetail("Station_Platform_Warning_Stripe",station,new Vector3(edge-.58f,.006f,29.99f),new Vector3(.18f,.012f,60f),yellow);
                BuildMetroRestrictedFence(dressing, station);
                BuildDetail("Restricted_Screen_Return",station,new Vector3(7.66f,1.56f,58.65f),new Vector3(5.14f,3.12f,.18f),girderPaint,true);
                BuildDetail("Restricted_Screen_Collider",station,new Vector3(-3.90f,2.20f,58.65f),new Vector3(24.1f,4.40f,.10f),dark,true)
                    .GetComponent<Renderer>().enabled = false;
                FacilitySign(station,new Vector3(-5.93f,2.36f,58.51f),0,"YETKİSİZ GİRİLMEZ",.125f,dark);

                var railApproach = MakeMarker(station, "Metro_Rail_Approach_Shell", Vector3.zero);
                var ballast = art.Surface("gravel_floor_02", "Ballast", new(1.7f,2.5f), new Color(.46f,.47f,.44f));
                for (int i = 0; i < 13; i++)
                    BuildDetail("Track_Ballast_Bed", station, new Vector3(track,-1.155f,3f+i*6f),
                        new Vector3(3.16f,.06f,6f),ballast);
                for (int i = 0; i < 20; i++)
                {
                    var at = new Vector3(track,-1.035f,3f+i*6f);
                    if (i < 13) WithLod("TR_RailBay", "TR_RailBayLow", station, at);
                    else Prop("TR_RailBayLow", railApproach, at);
                }
                Prop("TR_RailBayLow",railApproach,new Vector3(track,-1.035f,121.21f)).transform.localScale =
                    new Vector3(1f,1f,.402f);
                Prop("TR_EndBuffer",station,new Vector3(track,-1.03f,1.36f),180f);
                BuildImportedTrain(art, station, track);
                Prop("TR_TractionControl",station,new Vector3(14.02f,-1.15f,36.93f),90f);
                Prop("TR_TrackJunction",station,new Vector3(13.79f,-.66f,54.32f),90f);
                Prop("TR_SignalMast",station,new Vector3(13.45f,-1.16f,47.24f));
                Prop("TR_SwitchMotor",station,new Vector3(13.64f,-1.12f,45.71f));
                for (int i = 0; i < 3; i++)
                {
                    float z = 85.4f + i * 14.8f;
                    BuildDetail("Station_Track_Tunnel_Roof",railApproach,new Vector3(track,5.84f,z),new Vector3(8.35f,.36f,14.84f),roof,true);
                    BuildDetail("Station_Track_Tunnel_Floor",railApproach,new Vector3(track,-1.38f,z),new Vector3(8.35f,.44f,14.84f),shell,true);
                    foreach (int side in new[] {-1,1})
                    {
                        float wallX = track + side * 4.02f;
                        if (side < 0 && i == 1)
                        {
                            var sections = new[] { new Vector2(z-7.42f,96.49f),new Vector2(101.51f,z+7.42f) };
                            foreach (var r in sections)
                                BuildDetail("Station_Track_Observation_Jamb",railApproach,new Vector3(wallX,2.25f,(r.x+r.y)*.5f),
                                    new Vector3(.21f,6.9f,r.y-r.x),stationWall,true);
                            BuildDetail("Station_Track_Observation_Lintel",railApproach,new Vector3(wallX,4.64f,99f),
                                new Vector3(.21f,2.12f,5.02f),stationWall,true);
                            BuildDetail("Station_Track_Observation_Plinth",railApproach,new Vector3(wallX,-.14f,99f),
                                new Vector3(.21f,2.12f,5.02f),stationWall,true);
                        }
                        else
                            BuildDetail("Station_Track_Tunnel_Wall",railApproach,new Vector3(wallX,2.25f,z),
                                new Vector3(.21f,6.9f,14.84f),stationWall,true);
                    }
                    BuildDetail("Station_Tunnel_Ridge",railApproach,new Vector3(track,5.34f,z-7.3f),new Vector3(8.12f,.98f,.61f),girderPaint);
                }

                CeilingBank(station,new Vector3(9.6f,5.66f,81.5f),2.2f*1.3f,10f,56f,false);
                CeilingBank(station,new Vector3(13.72f,5.66f,93.5f),1.26f*1.3f,8.5f,48f,false);
                CeilingBank(station,new Vector3(-11.43f,12.98f,68.72f),2.3f*1.3f,17f,56f,false);

                var sealedPortalMaterials = new Dictionary<string, Material>(mats)
                {
                    ["PanelDark"] = girderPaint, ["PanelSteel"] = steel
                };
                for (int index = 0; index < 4; index++) LeftPortal(index, 12.3f+index*10.83f);
                FacilitySign(station,new Vector3(2.8f,4.55f,10.04f),0,"YERALTI AKTARMA İSTASYONU",.165f,dark);
                BuildDetail("Station_Sign_Hanger",station,new Vector3(2.80f,8.71f,10.10f),new Vector3(.12f,8.23f,.16f),oxide);
                BuildDetail("Station_Suspended_Info_Rail",station,new Vector3(3.32f,4.67f,10.13f),new Vector3(2.95f,.09f,.17f),steel);
                Prop("TR_ExtractTurbine",station,new Vector3(-14.85f,9.7f,36.7f),-90f);
                BuildDetail("Station_Extract_Pipe_Anchor",station,new Vector3(-15.15f,9.7f,36.7f),new Vector3(.35f,1.34f,1.48f),oxide);
                AddProp(station,"industrial_storage_cart",new Vector3(-14.35f,0,19.83f),90f,1.60f,true);
                dressing.Place("hand_truck", station, new Vector3(-14.40f,0,21.20f), 77f, solid:true, size:1.40f);
                Prop("TR_PlatformBench",station,new Vector3(-8.7f,0,27.0f),0,true);
                Prop("TR_PlatformBench",station,new Vector3(-8.1f,0,41.7f),180,true);
                AtmosphereBed(station,new Vector3(12.4f,3.0f,54.7f),true,.18f,36f);
                AtmosphereBed(station,new Vector3(-14.3f,4.0f,34.7f),false,.18f,32f);
                AddLocalizedCreak(station,new Vector3(13.9f,4.7f,34f));
                AddLocalizedCreak(station,new Vector3(-13.44f,5.36f,55f));
                BuildTransitStationProps(art, station, steel);
                return new[] {Speaker(station,new Vector3(-3.44f,3.42f,10.09f),-90f,29f),
                    Speaker(station,new Vector3(-3.44f,3.42f,29.59f),-90f,28f)};

                void LeftPortal(int index, float z)
                {
                    var door = MakeMarker(station,"Transit_Left_Sealed_" + (index+1), new Vector3(-15.14f,0,z),-90f);
                    float w = 1.67f + index*.16f, h = 2.58f + (index % 2)*.28f;
                    Transform leaf = BuildSealedPortal(door,sealedPortalMaterials,"KAPI "+(index+1).ToString("00"),w,h,true);
                    for (int bar=0; bar<2+index; bar++)
                        BuildDetail("Station_Door_Formed_Stiffener",leaf,new Vector3((bar+.5f)/(2+index)*w-w*.5f,.83f+index*.22f,-.084f),
                            new Vector3(.094f,.62f + index*.12f,.09f),oxide);
                    BuildDetail("Station_Door_Lock_Case",leaf,new Vector3(w*.34f,1.19f,-.095f),new Vector3(.25f,.32f,.16f),steel);
                    SetMoving(leaf);
                    if (index % 2 == 0)
                        Prop("TR_FireCabinet",station,new Vector3(-15.12f,1.35f,z-1.88f),-90f);
                }
            }

            GameObject Prop(string id, Transform parent, Vector3 at, float turn = 0f, bool solid = false)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TransitModels + id + ".fbx");
                if (prefab == null) throw new InvalidOperationException("Missing transit model " + id);
                var wrapper = MakeMarker(parent, id, at, turn);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                model.transform.SetParent(wrapper,false);
                var measured = BoundsIn(wrapper);
                float span = Mathf.Max(measured.size.x, measured.size.y, measured.size.z);
                if (span < .0001f) throw new InvalidOperationException("Empty transit model " + id);
                model.transform.localScale *= dimensions[id] / span;
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                {
                    var slots = renderer.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++)
                    {
                        string key = slots[i] != null ? slots[i].name.Split('.')[0] : "";
                        slots[i] = palette.TryGetValue(key, out var material) ? material : steel;
                    }
                    renderer.sharedMaterials = slots;
                    renderer.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
                }
                if (solid)
                {
                    Bounds bounds = BoundsIn(wrapper);
                    var collider = wrapper.gameObject.AddComponent<BoxCollider>();
                    collider.center = bounds.center;
                    collider.size = bounds.size;
                }
                return wrapper.gameObject;
            }

            void WithLod(string nearModel, string farModel, Transform parent, Vector3 at)
            {
                var high = Prop(nearModel, parent, at);
                var nearRenderers = high.GetComponentsInChildren<MeshRenderer>();
                var low = Prop(farModel, high.transform, Vector3.zero);
                var group = high.AddComponent<LODGroup>();
                group.SetLODs(new[] {new LOD(.15f, nearRenderers), new LOD(.012f, low.GetComponentsInChildren<MeshRenderer>())});
                group.RecalculateBounds();
            }

            AudioSource Speaker(Transform parent, Vector3 at, float yaw, float range)
            {
                bool cabin = parent.name == "Carriage_02";
                var mounting = MakeMarker(parent,"Transit_PA_Mount",at,yaw);
                var body = hardware.Place("metro_pa_horn",mounting,Vector3.down*(cabin ? .09f : .13f),
                    moving:cabin,size:cabin ? .20f : .28f);
                Bounds bounds = BoundsIn(body);
                body.localPosition += Vector3.back*bounds.max.z;
                if (!cabin)
                    Pipe(mounting,"Transit_PA_Conduit",new Vector3(0,0,.024f),new Vector3(0,.70f,.024f),.021f,oxide);
                var source = CreateAudioEmitter(body,"Transit_PA_Driver",new Vector3(0,bounds.center.y,bounds.min.z),3.3f,range,"Dialogue");
                source.rolloffMode = AudioRolloffMode.Linear;
                source.dopplerLevel = 0f;
                source.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 139f;
                source.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 5480f;
                var reflection = source.gameObject.AddComponent<AudioEchoFilter>();
                reflection.delay = parent == station ? 89f : 52f;
                reflection.wetMix = .075f; reflection.dryMix = .98f; reflection.decayRatio = .22f;
                return source;
            }

            ForgottenTransit.Lamp Lamp(Transform parent, Vector3 at, float output, float range, float angle, bool dust)
            {
                float drop = parent == route ? .59f : .68f;
                var body = art.Place("hanging_industrial_lamp",parent,at-Vector3.up*drop,size:drop);
                var (renderer, lensIndex) = art.FixtureEmitter(body, "hanging_industrial_lamp", "TransitMat00");
                Vector3 opticalExit = PracticalOpticalExit(renderer, lensIndex, body, .026f);
                var source = CreateFinaleLight(body,"Transit_Physical_Guidance_Spot",
                    opticalExit,new Color(.96f,.98f,1f),0,range);
                AimPracticalAtFloor(source,angle,angle*.54f);
                source.shadows = LightShadows.Soft;
                source.shadowResolution = LightShadowResolution.Low;
                source.enabled = false;
                var relay = CreateAudioEmitter(body,"Transit_Optical_Ballast",Vector3.down*.12f,1.5f,9f,"Environment");
                var particles = dust ? AddScannerDust(source.transform) : null;
                if (particles != null)
                {
                    var system = particles.main;
                    system.maxParticles = 24;
                    var emission = particles.emission; emission.rateOverTime = 6f;
                    particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = dustMaterial;
                }
                return new ForgottenTransit.Lamp { source=source, diffuser=renderer, diffuserIndex=lensIndex,
                    relay=relay, output=output, particles=particles };
            }

            void SuspendedStationBank(Vector3 at, float gain, float range, float opening, bool shadows, float ceiling)
            {
                CeilingBank(station,at,gain,range,opening,shadows);
                for (int side = -1; side <= 1; side += 2)
                    Pipe(station,"Station_Luminaire_Suspension",at+new Vector3(side*.57f,0,0),
                        new Vector3(at.x+side*.57f,ceiling,at.z),.019f,steel);
            }

            Light CeilingBank(Transform parent, Vector3 mountingPlane, float gain, float range, float opening, bool shadows)
            {
                var fixture = MakeMarker(parent,"Transit_Twin_Tube_Luminaire",mountingPlane);
                var tubes = InstantiateFbx("Assets/Environment/External/Models/mounted_fluorescent_lights/mounted_fluorescent_lights.fbx",
                    "PolyHaven_Fluorescent_Tubes",fixture,Vector3.zero,Quaternion.identity,Vector3.one,false);
                if (tubes == null) throw new InvalidOperationException("Missing licensed transit ceiling fixture.");
                var bounds = BoundsIn(tubes.transform);
                float scale = 1.55f / Mathf.Max(bounds.size.x,bounds.size.z);
                var yaw = Quaternion.Euler(0f,bounds.size.z > bounds.size.x ? 90f : 0f,0f);
                tubes.transform.localRotation = yaw;
                tubes.transform.localScale = Vector3.one * scale;
                tubes.transform.localPosition = new Vector3(0,-.085f,0) -
                    yaw * new Vector3(bounds.center.x,bounds.max.y,bounds.center.z) * scale;
                AssignPolyHavenMats(tubes,mats["mounted_fluorescent_lights"],mats["FluorescentTubeGlass"]);
                // The source is a sheet of variants. Keep the two evenly spaced center tubes.
                var strips = tubes.GetComponentsInChildren<MeshRenderer>(true);
                var pair = strips.Where(strip => strip.name.EndsWith("_c",StringComparison.Ordinal) ||
                    strip.name.EndsWith("_e",StringComparison.Ordinal)).ToArray();
                if (pair.Length != 2) throw new InvalidOperationException("The transit luminaire needs two visible tube meshes.");
                foreach (var renderer in strips)
                {
                    renderer.enabled = pair.Contains(renderer);
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    if (renderer.enabled) GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
                }
                BuildDetail("Folded_Steel_Luminaire_Tray",fixture,new Vector3(0,-.039f,0),
                    new Vector3(1.67f,.078f,.49f),steel);
                Vector3 leftTube = PracticalOpticalExit(pair[0], -1, fixture, .038f);
                Vector3 rightTube = PracticalOpticalExit(pair[1], -1, fixture, .038f);
                var lamp = CreateFinaleLight(fixture,"Transit_Tube_Practical", (leftTube + rightTube) * .5f,
                    new Color(.90f,.92f,.95f),gain,range);
                AimPracticalAtFloor(lamp,Mathf.Max(85f,opening),Mathf.Max(52f,opening*.58f));
                if (shadows)
                {
                    lamp.shadows = LightShadows.Soft;
                    lamp.shadowResolution = LightShadowResolution.Low;
                }
                return lamp;
            }
        }

        private static Material Tiled(string name, Material source, Vector2 tiling, Color tint)
        {
            var result = CreateSimpleStandardMat("Maten_Transit_" + name, tint, 0f,.3f);
            result.CopyPropertiesFromMaterial(source);
            result.color = tint;
            result.mainTextureScale = tiling;
            EditorUtility.SetDirty(result);
            return result;
        }
    }
}
