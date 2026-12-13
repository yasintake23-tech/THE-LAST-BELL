using TheLastBell.Cinematics;
using TheLastBell.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string AtmosphereAudioPath = "Assets/Audio/Chapter2/Atmosphere/";
        private static readonly string[] StudyDeskDetails =
            { "decorative_book_set_01", "clipboard", "binder_notebook", "office_notepads" };

        private static void WireRoomAtmosphere(Transform root)
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            var atmosphere = camera.GetComponent<RoomAtmosphere>() ?? camera.gameObject.AddComponent<RoomAtmosphere>();
            RoomAtmosphere.Zone Zone(string name, Vector3 center, Vector3 size, float density, Color tone, bool practicalDust = false, float indirectFill = 0f) =>
                new RoomAtmosphere.Zone
                {
                    room = FindDeep(root, name),
                    space = new Bounds(center, size),
                    fogDensity = density,
                    fogColor = tone,
                    practicalDust = practicalDust,
                    indirectFill = indirectFill
                };
            atmosphere.ConfigureEntrance(GameObject.Find("SchoolEntrance_Doorway")?.transform);
            atmosphere.ConfigureHaze(AssetDatabase.LoadAssetAtPath<Shader>("Assets/FacilityLocalizedHaze.shader"));
            Color steel = new Color(.065f, .089f, .093f);
            Color dust = new Color(.118f, .102f, .083f);
            atmosphere.Configure(new[]
            {
                Zone("Elevator_Cab_Threshold", new Vector3(0, 1.2f, 1.24f), new Vector3(2.29f, 2.5f, 2.55f), .017f, steel),
                Zone("Chapter2_Dragging_Corridor", new Vector3(0, 1.35f, 0), new Vector3(3.2f, 2.7f, 21f), .035f, steel, practicalDust: true),
                Zone("Freight_Cabin", new Vector3(0, 2f, 0), new Vector3(6.9f, 4f, 5.96f), .019f, dust),
                Zone("ChapterII_Service_Corridor", new Vector3(0, 1.8f, 34.1f), new Vector3(4.65f, 3.7f, 68.2f), .009f, steel, indirectFill: .37f),
                Zone("Central_Reception", new Vector3(0, 2.6f, 13f), new Vector3(27.9f, 5.2f, 26f), .015f, dust, indirectFill: .58f),
                Zone("Hattes_Maintenance_Archive", new Vector3(0,1.84f,4.18f), new Vector3(7.14f,3.68f,8.26f), .030f, steel, indirectFill: .44f),
                Zone("East_Future_Clearance", new Vector3(0,1.84f,12f), new Vector3(4.50f,3.68f,23.75f), .032f, steel, indirectFill: .40f),
                Zone("Chapter2_Awakening_Only", new Vector3(0,1.36f,0), new Vector3(3.99f,2.72f,5.18f), .017f, dust),
                Zone("Classroom_Interior", new Vector3(0, 1.8f, 27f), new Vector3(20f, 3.8f, 54f), .021f, steel, indirectFill: .43f),
                Zone("ChapterII_Conference_Hall", new Vector3(0, 4f, 17f), new Vector3(27.8f, 8f, 34f), .027f, steel, indirectFill: .50f),
                Zone("ChapterII_Hattes_Workshop", new Vector3(0, 1.8f, 3.91f), new Vector3(4.1f, 3.6f, 7.8f), .017f, dust, indirectFill: .60f),
                Zone("Maten_Transit_Corridor", new Vector3(0, 2.15f, ForgottenTransit.CorridorLength * .5f), new Vector3(6.4f, 4.6f, ForgottenTransit.CorridorLength), .0112f, steel, indirectFill: .32f),
                Zone("Carriage_02", new Vector3(0,2.0f,0), new Vector3(2.9f,2.1f,17.6f), .007f, steel),
                // These are the measured original school floor volumes, in the
                // unchanged world-aligned Interior_Course_Props frame. Do not
                // include the exterior or the elevator/dragging exposures.
                Zone("Interior_Course_Props", new Vector3(0,1.75f,13f), new Vector3(4f,3.5f,26f), .012f, steel, indirectFill: .30f),
                Zone("Interior_Course_Props", new Vector3(-6f,1.75f,6f), new Vector3(8f,3.5f,7f), .010f, dust, indirectFill: .38f),
                Zone("Interior_Course_Props", new Vector3(-6f,1.75f,14f), new Vector3(8f,3.5f,7f), .012f, steel, indirectFill: .33f),
                Zone("Interior_Course_Props", new Vector3(6f,1.75f,14f), new Vector3(8f,3.5f,7f), .014f, steel, indirectFill: .26f),
                Zone("Puzzle_Electrical_Festek_TV", new Vector3(6f,1.75f,6f), new Vector3(8f,3.5f,7f), .012f, dust, indirectFill: .34f),
                Zone("Metro_Room_1", new Vector3(0,1.75f,-4.9f), new Vector3(8f,3.5f,9.8f), .016f, dust, indirectFill: .62f),
                Zone("Metro_Room_2", new Vector3(0,1.75f,-4.9f), new Vector3(8f,3.5f,9.8f), .021f, steel, indirectFill: .57f),
                Zone("Metro_Room_3", new Vector3(0,2.17f,-6.4f), new Vector3(9.6f,4.35f,12.8f), .017f, steel, indirectFill: .58f),
                Zone("Metro_Room_4", new Vector3(0,1.75f,-4.9f), new Vector3(8f,3.5f,9.8f), .015f, dust, indirectFill: .63f),
                Zone("Rail_Maintenance_Service_Sector", new Vector3(-17.43f,1.8f,73f), new Vector3(3.5f,3.6f,47f), .018f, steel, indirectFill: .37f),
                Zone("Rail_Maintenance_Service_Sector", new Vector3(-5.62f,1.8f,99f), new Vector3(27.20f,3.6f,4.98f), .014f, dust, indirectFill: .56f),
                Zone("Harp_Transit_Station", new Vector3(0, 6.2f, 42f), new Vector3(31f, 15f, 84f), .0085f, dust, indirectFill: .46f)
            });
        }

        private static AudioClip AtmosphereAudio(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>(AtmosphereAudioPath + file);

        private static void AtmosphereBed(Transform parent, Vector3 point, bool ventilation, float gain, float range)
        {
            var clip = AtmosphereAudio(ventilation ? "Facility_Extract_Vent.ogg" : "Facility_Distant_Machines.ogg");
            if (clip == null) return;
            var source = CreateAudioEmitter(parent, ventilation ? "Recorded_Extract_Fan" : "Recorded_Machine_Room",
                point, gain * range * .1f, range, "Environment");
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = true;
            source.volume = gain;
            source.priority = 175;
            source.dopplerLevel = 0f;
        }

        private static GameObject SetDressing(Transform parent, string id, Vector3 point, float span, float yaw = 0f, bool solid = false)
        {
            GameObject prop = id is "clipboard" or "binder_notebook" or "office_notepads"
                ? ExistingProp(parent, id, "Dressing_" + id, point, yaw, span, solid)
                : AddProp(parent, id, point, yaw, span, solid);
            if (prop == null) throw new System.InvalidOperationException("Missing dressing model " + id);
            prop.name = "Dressing_" + id;
            // Repeated portable props share meshes and instanced materials between rooms.
            foreach (Transform part in prop.GetComponentsInChildren<Transform>(true))
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(part.gameObject) & ~StaticEditorFlags.BatchingStatic;
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, flags);
            }
            var renderers = prop.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var renderer in renderers)
            {
                if (span < .42f) renderer.shadowCastingMode = ShadowCastingMode.Off;
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && !material.enableInstancing)
                    {
                        material.enableInstancing = true;
                        EditorUtility.SetDirty(material);
                    }
            }
            if (span <= .25f && renderers.Length > 0)
            {
                var lod = prop.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.009f, renderers) });
                lod.RecalculateBounds();
            }
            return prop;
        }

        private static void Props(Transform parent,
            params (string asset, float x, float y, float z, float metres, float angle, bool solid)[] marks)
        {
            foreach (var mark in marks)
                SetDressing(parent, mark.asset, new Vector3(mark.x, mark.y, mark.z), mark.metres, mark.angle, mark.solid);
        }

        private static void OnDesk(Transform room, Transform desk, int style, float x = 0f, float z = 0f)
        {
            if (desk == null) return;
            Bounds shape = BoundsIn(desk);
            Vector3 top = shape.center + new Vector3(shape.size.x * x, shape.extents.y, shape.size.z * z);
            Vector3 at = room.InverseTransformPoint(desk.TransformPoint(top));
            SetDressing(room, StudyDeskDetails[style % StudyDeskDetails.Length], at, .145f + (style % 3) * .025f, (style * 73) % 360);
        }

        private static void WallDressing(Transform room, string id, float side, float innerWall, float y, float z, float size)
        {
            // FBX mounts are aligned by their actual mesh bounds, after rotating toward the room.
            var prop = SetDressing(room, id, new Vector3(side * innerWall, y, z), size, side * -90f).transform;
            Bounds bounds = BoundsIn(prop);
            Quaternion turn = prop.localRotation;
            float thickness = Mathf.Abs((turn * Vector3.right).x) * bounds.extents.x +
                Mathf.Abs((turn * Vector3.forward).x) * bounds.extents.z;
            prop.localPosition -= Vector3.right * side * (thickness * prop.localScale.x + .004f);
            if(id.Contains("sconce") && (room.name.Contains("Awakening") || room.name.Contains("Maintenance") || room.name.Contains("Workshop") || room.name.Contains("Dragging")))
            {
                var lamp=CreateFinaleLight(room,"Wall_Sconce_Practical",prop.localPosition-Vector3.right*side*.14f+Vector3.up*(size*.42f),new Color(.87f,.76f,.58f),.28f * (room.name.Contains("Dragging") ? DraggingLightingGain : GeneralLightingGain),2.75f);
                lamp.type=LightType.Spot;lamp.spotAngle=105f;lamp.innerSpotAngle=55f;
                lamp.transform.localRotation=Quaternion.LookRotation(Vector3.down-Vector3.right*side*.35f,Vector3.up);
            }
        }

        private static void DressCabAtmosphere(Transform room, bool freight)
        {
            float wall = freight ? 3.45f : 1.12f;
            float start = freight ? -2.34f : .37f;
            float spacing = freight ? 1.02f : .405f;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int slot = 0; slot < 5; slot++)
                {
                    if (slot == 2 || slot == 4) continue;
                    string asset = slot == 1 ? "industrial_caged_sconce" : slot == 3 ? "industrial_wall_sconce" : "utility_box_02";
                    float y = freight ? (slot == 1 || slot == 3 ? 2.95f : 2.14f) :
                        (slot == 1 || slot == 3 ? 2.08f : 1.91f);
                    WallDressing(room, asset, side, wall, y, start + slot * spacing, freight ? .31f : .18f);
                }
            }
            AtmosphereBed(room, new Vector3(-wall + .25f, freight ? 3.24f : 2.05f, freight ? 1.65f : 1.45f), true, .105f, 5.9f);
        }

        private static void DressDraggingAtmosphere(Transform room)
        {
            for (int i = 0; i < 5; i++)
            {
                if (i == 1 || i == 3) continue;
                float z = -8.96f + i * 4.45f;
                WallDressing(room, "industrial_wall_sconce", -1, 1.60f, 1.85f, z, .27f);
                WallDressing(room, "utility_box_02", 1, 1.60f, 1.18f + (i % 2) * .41f, z + .46f, .37f);
            }
            Props(room,
                ("plastic_crate_02", 1.24f, 0, -6.83f, .37f, 14, true),
                ("metal_jerrycan_green", -1.31f, 0, 1.54f, .33f, 12, true),
                ("wooden_crate_01", 1.24f, 0, 6.73f, .50f, -12, true));
            AtmosphereBed(room, new Vector3(.9f, 2.36f, 1.7f), true, .17f, 11.8f);
        }

        private static void DressSchoolAtmosphere(Transform classrooms, Transform lounge, Transform courtyard)
        {
            DressWalkway(classrooms, 1.86f, 2.14f, 4.29f);
            // Existing approved school desk models: their imported tops determine
            // the resting point. Keep the first student's notebook and teacher's
            // clipboard unchanged and use the other empty desks.
            OnDesk(classrooms, FindDeep(classrooms,"C101_RealDesk_1"), 2, .12f, -.08f);
            OnDesk(classrooms, FindDeep(classrooms,"C101_RealDesk_3"), 3, -.10f, .09f);
            Props(courtyard,
                ("wooden_crate_01", -8.61f, 0, -1.72f, .56f, 14, true),
                ("wooden_crate_02", -9.38f, 0, -2.16f, .74f, -11, true),
                ("plastic_crate_02", -8.44f, 0, -2.36f, .43f, 19, true),
                ("metal_jerrycan_green", -8.98f, 0, -1.72f, .41f, 90, true),
                ("dustpan", -9.35f, 0, -1.66f, .30f, 33, false),
                ("plastic_crate_01", 8.67f, 0, -2.96f, .43f, 10, true),
                ("folding_wooden_stool", 8.32f, 0, -2.43f, .52f, -8, true),
                ("bleach_bottle", 8.85f, 0, -2.48f, .28f, 65, true),
                ("garden_gloves_01", 9.24f, 0, -2.76f, .24f, 22, false),
                ("painted_wooden_stool", 9.37f, 0, -2.18f, .42f, 14, true));
            var desk = FindDeep(lounge, "Lounge_RealWoodenTable");
            OnDesk(lounge, desk, 0, -.15f, .24f);
            OnDesk(lounge, desk, 3, .23f, -.24f);
            Props(lounge,
                ("plastic_crate_01", 8.77f, 0, 5.52f, .39f, 11, true),
                ("wooden_crate_01", 9.26f, 0, 5.97f, .36f, 12, true),
                ("dustpan", 9.27f, 0, 6.13f, .23f, 35, false),
                ("folding_wooden_stool", 7.54f, 0, 3.16f, .48f, 7, true),
                ("painted_wooden_stool", 7.72f, 0, 4.31f, .44f, -19, true),
                ("bleach_bottle", 9.55f, 0, 5.76f, .22f, 0, true),
                ("garden_gloves_01", 8.94f, 0, 5.78f, .22f, 68, false),
                ("decorative_book_set_01", 5.06f, 0, 3.08f, .24f, 82, false),
                ("plastic_crate_02", 7.44f, 0, 2.9f, .35f, 17, true));

            for (int room = 0; room < 3; room++)
            {
                float side = room == 2 ? 1f : -1f;
                float z = room == 0 ? 3.0f : 11.05f;
                var arrangement = MakeMarker(classrooms, $"School_Classroom_Dressing_{room + 1}", new Vector3(0, 0, z));
                Props(arrangement,
                    ("wooden_crate_02", side * 8.45f, 0, 5.30f, .47f, 14, true),
                    ("plastic_crate_02", side * 8.85f, 0, 5.75f, .34f, -14, true),
                    ("dustpan", side * 8.90f, 0, 5.42f, .22f, 68, false),
                    ("bleach_bottle", side * 9.12f, 0, 5.69f, .24f, 25, true),
                    ("painted_wooden_stool", side * 9.36f, 0, 5.31f, .41f, 19, true));
            }
        }

        private static void DressClassroomDetails(Transform room, Transform teacher, int number)
        {
            OnDesk(room, teacher, number, -.21f, .05f);
            OnDesk(room, teacher, number + 1, .21f, -.08f);
            Props(room,
                (number % 2 == 0 ? "folding_wooden_stool" : "painted_wooden_stool", -3.03f, 0, 6.37f, .42f, 14 * number, true),
                ("plastic_crate_02", -3.22f, 0, 6.78f, .39f, -13 * number, true),
                ("wooden_stool_02", 3.20f, 0, 6.65f, .42f, -12, true));
        }

        private static void DressWalkway(Transform room, float wall, float from, float spacing)
        {
            for (int bay = 0; bay < 5; bay++)
            {
                float position = from + bay * spacing;
                WallDressing(room, "industrial_wall_sconce", -1, wall, 2.29f, position, .24f);
                WallDressing(room, bay % 2 == 0 ? "utility_box_02" : "industrial_caged_sconce",
                    1, wall, bay % 2 == 0 ? 1.91f : 2.39f, position + .46f, .29f);
            }
            AtmosphereBed(room, new Vector3(-wall + .45f, 2.65f, from + spacing * 1.65f), false, .14f, 15f);
        }

        private static void DressReceptionAtmosphere(Transform hall, Transform desk)
        {
            Props(hall,
                ("wooden_crate_02", -11.51f, 0, 4.64f, .65f, 15, true),
                ("plastic_crate_01", -12.52f, 0, 5.18f, .44f, 3, true),
                ("folding_wooden_stool", 12.7f, 0, 8.70f, .54f, 72, true),
                ("wooden_stool_02", -12.42f, 0, 11.55f, .35f, 39, true),
                ("bleach_bottle", 11.45f, 0, 5.19f, .32f, 58, true),
                ("dustpan", 11.92f, 0, 5.52f, .35f, 31, false),
                ("wooden_crate_01", 10.21f, 0, 3.58f, .55f, 31, true),
                ("plastic_crate_02", -9.21f, 0, 24.25f, .53f, 13, true));
            Props(desk,
                ("decorative_book_set_01", -2.35f, 1.12f, -.69f, .24f, 9, false),
                ("binder_notebook", 2.23f, 1.12f, -.62f, .24f, 159, false),
                ("garden_gloves_01", 3.01f, 1.12f, .83f, .20f, 33, false));
            AtmosphereBed(hall, new Vector3(12.1f, 4.1f, 20.1f), true, .17f, 13f);
        }

        private static void DressAwakeningAtmosphere(Transform room)
        {
            for (int i = 0; i < 3; i++)
            {
                WallDressing(room, "industrial_wall_sconce", -1, 2f, 1.95f, -1.83f + i * 1.52f, .27f);
                WallDressing(room, "utility_box_02", 1, 2f, 1.85f + i * .15f, -1.80f + i * 1.50f, .24f);
            }
            Props(room,
                ("painted_wooden_stool", -1.73f, 0, 1.93f, .38f, 20, true),
                ("plastic_crate_01", 1.73f, 0, 1.16f, .35f, 14, true),
                ("wooden_crate_02", 1.66f, 0, 1.65f, .40f, -76, true),
                ("bleach_bottle", 1.83f, 0, 1.96f, .23f, 18, true),
                ("dustpan", -1.78f, 0, 1.51f, .23f, 42, false));
            AtmosphereBed(room, new Vector3(-1.2f, 2.53f, 1.25f), true, .17f, 4.3f);
        }

        private static void DressArchiveAtmosphere(Transform room)
        {
            Props(room,
                ("wooden_crate_01", -1.78f, 0, 7.15f, .45f, 34, true),
                ("plastic_crate_01", 1.67f, 0, 7.04f, .44f, -14, true),
                ("metal_jerrycan_green", 1.18f, 0, 7.34f, .33f, 18, true),
                ("painted_wooden_stool", -1.52f, 0, 6.83f, .39f, -33, true),
                ("dustpan", -1.91f, 0, .46f, .33f, 13, false),
                ("folding_wooden_stool", 1.97f, 0, .38f, .39f, 12, true),
                ("garden_gloves_01", -1.31f, 1.10f, 7.41f, .18f, 16, false),
                ("pipe_wrench", 1.42f, 1.10f, 7.44f, .25f, -18, false));
            WallDressing(room, "utility_box_02", -1, 3.53f, 2.58f, 7.25f, .43f);
            WallDressing(room, "industrial_caged_sconce", 1, 3.53f, 2.92f, 6.86f, .34f);
            AtmosphereBed(room, new Vector3(-1.8f, 3.25f, 7.43f), false, .15f, 7f);
        }

        private static void DressConferenceAtmosphere(Transform room)
        {
            Props(room,
                ("wooden_crate_02", -11.63f, 0, 4.54f, .67f, 13, true),
                ("wooden_crate_01", -12.24f, 0, 4.83f, .50f, 20, true),
                ("decorative_book_set_01", -12.15f, 0, 5.26f, .28f, 30, false),
                ("painted_wooden_stool", 12.37f, 0, 5.16f, .52f, 42, true),
                ("wooden_stool_02", 12.71f, 0, 6.11f, .38f, 90, true),
                ("plastic_crate_02", 12.69f, 0, 5.54f, .48f, 10, true),
                ("metal_jerrycan_green", 12.63f, 0, 14.71f, .37f, 51, true),
                ("dustpan", -12.52f, 0, 14.16f, .35f, 60, false),
                ("office_notepads", -11.96f, 0, 16.89f, .27f, 52, false),
                ("folding_wooden_stool", -12.42f, 0, 19.25f, .58f, 42, true));
            AtmosphereBed(room, new Vector3(12f, 5.6f, 23.0f), true, .14f, 21f);
        }

        private static void DressOfficeWorkshopAtmosphere(Transform room, float top)
        {
            Props(room,
                ("plastic_crate_01", 1.73f, 0, .68f, .40f, 18, true),
                ("wooden_crate_01", 1.67f, 0, 1.29f, .45f, 80, true),
                ("metal_jerrycan_green", 1.77f, 0, 1.88f, .36f, 56, true),
                ("plastic_crate_02", -1.79f, 0, 1.25f, .38f, 2, true),
                ("dustpan", -1.73f, 0, .72f, .27f, 28, false),
                ("bleach_bottle", -1.82f, 0, 1.73f, .26f, 52, true),
                ("garden_gloves_01", .93f, top, 6.38f, .17f, 124, false),
                ("pipe_wrench", -.95f, top, 6.40f, .22f, 29, false));
            WallDressing(room, "industrial_caged_sconce", 1, 2.08f, 2.29f, 5.60f, .31f);
            WallDressing(room, "utility_box_02", -1, 2.08f, 2.07f, 5.76f, .28f);
            AtmosphereBed(room, new Vector3(1.55f, 2.89f, 4.9f), true, .18f, 5.2f);
        }
    }
}
