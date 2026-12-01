using System;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using UnityEditor;
using UnityEngine;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private static void DressFacilityV11(Transform corridor, Transform cabin, Transform hall, Transform desk)
        {
            Decor(corridor, "utility_box_01", -2.06f, 0, 4.9f, .48f, 90);
            Decor(corridor, "cardboard_box_01", -1.86f, 0, 5.49f, .38f, -18);
            Decor(corridor, "power_box_01", 2.17f, 1.48f, 8.1f, .61f, -90, wall: 2.34f);
            Decor(corridor, "metal_toolbox", 1.93f, 0, 14.42f, .60f, 90);
            Decor(corridor, "medical_box", -2.13f, 1.21f, 18.25f, .37f, 90, wall: 2.34f);
            Decor(corridor, "metal_stool_02", -1.92f, 0, 23.7f, .52f, 27, true);
            Decor(corridor, "wooden_bucket_01", 1.92f, 0, 27.25f, .36f, 20);
            Decor(corridor, "multi_cleaner_bottle", 1.99f, 0, 27.77f, .24f, -27);
            Decor(corridor, "plastic_bottle_gallon", 1.94f, 0, 28.19f, .33f, 19);
            Decor(corridor, "power_box_01", -2.17f, 1.45f, 33.3f, .61f, 90, wall: 2.34f);
            Decor(corridor, "metal_trash_can", -1.93f, 0, 38.42f, .63f, 0, true);
            Decor(corridor, "industrial_wall_lamp", 2.17f, 2.62f, 42.65f, .35f, -90, wall: 2.34f);
            Decor(corridor, "utility_box_01", -2.0f, 0, 49.8f, .44f, 86);
            Decor(corridor, "korean_fire_extinguisher_01", -2.16f, .68f, 60.3f, .55f, 90, wall: 2.34f);
            Decor(corridor, "metal_toolbox", 1.96f, 0, 65.1f, .54f, -86);

            Decor(cabin, "power_box_01", -3.24f, 1.6f, -1.95f, .72f, 90, wall: 3.45f);
            Decor(cabin, "wooden_bucket_01", 3.03f, 0, -2.37f, .38f, 22);
            Decor(cabin, "metal_toolbox", -3.08f, 0, 2.04f, .54f, 0);
            Decor(cabin, "utility_box_01", -3.08f, 0, 2.58f, .42f, 6);
            Decor(cabin, "medical_box", 3.16f, 1.57f, .14f, .46f, -90, wall: 3.45f);
            Decor(cabin, "industrial_wall_lamp", -3.28f, 2.49f, 1.04f, .35f, 90, wall: 3.45f);
            Decor(cabin, "multi_cleaner_bottle", 3.16f, 0, -2.82f, .21f, 52);
            Decor(cabin, "measuring_tape_01", -2.75f, 0, 2.48f, .12f, 112);

            Decor(hall, "wooden_bookshelf_worn", -12.95f, 0, 10.8f, 1.92f, 90, true);
            Decor(hall, "painted_wooden_shelves", 12.93f, 0, 11.5f, 1.77f, -90, true);
            Decor(hall, "wooden_bucket_01", 12.9f, 0, 13.01f, .38f, 12);
            Decor(hall, "multi_cleaner_bottle", 13.15f, 0, 12.62f, .25f, 30);
            Decor(hall, "Sofa_01", -11.1f, 0, 9.31f, 1.80f, 90, true);
            Decor(hall, "metal_trash_can", 10.81f, 0, 6.19f, .67f, 9, true);
            Decor(hall, "painted_wooden_cabinet", 12.31f, 0, 24.4f, 1.52f, -90, true);
            Decor(hall, "cardboard_box_01", -6.37f, 0, 19.85f, .60f, 24);
            Decor(hall, "cardboard_box_01", -5.7f, 0, 19.91f, .46f, -9);
            Decor(hall, "plastic_bottle_gallon", 12.83f, 0, 8.97f, .47f, 49);
            Decor(hall, "wall_clock", -13.84f, 2.82f, 9.1f, .40f, 90, wall: 14f);
            Decor(hall, "power_box_01", 13.76f, 1.48f, 16.8f, .65f, -90, wall: 14f);
            Decor(hall, "SchoolChair_01", -8.65f, 0, 8.97f, .89f, 145, true);
            Decor(hall, "SchoolChair_01", -9.54f, 0, 8.24f, .89f, 21, true);
            Decor(hall, "WoodenTable_01", 10.7f, 0, 12.7f, 1.23f, 86, true);
            Decor(hall, "metal_stool_02", 9.91f, 0, 13.46f, .56f, -8, true);
            Decor(hall, "drawer_cabinet", 7.78f, 0, 25.13f, 1.42f, 180, true);
            Decor(hall, "medical_box", -13.72f, 1.31f, 17.49f, .46f, 90, wall: 14f);
            Decor(hall, "metal_toolbox", 11.33f, 0, 25.31f, .57f, -3);
            Decor(desk, "classic_laptop", 1.15f, 1.12f, -.60f, .34f, 164);
            Decor(desk, "clipboard", -.97f, 1.12f, -.73f, .31f, -16);
            Decor(desk, "binder_notebook", 2.12f, 1.12f, -.67f, .32f, 13);
            Decor(desk, "vintage_radio_transceiver", 3.03f, 1.12f, .65f, .40f, -86);
            Decor(desk, "book_encyclopedia_set_01", -3.03f, 1.12f, .76f, .36f, 90);
            Decor(desk, "adjustable_wrench", 3.04f, 1.12f, .12f, .21f, 75);
            Decor(desk, "measuring_tape_01", -3.03f, 1.12f, .12f, .105f, -26);
            BuildReceptionReport(desk);
        }

        private static void Decor(Transform parent, string id, float x, float y, float z, float span, float yaw,
            bool solid = false, float wall = 0)
        {
            var at = new Vector3(x, y, z);
            string external = FacilityProps + id + "/" + id + ".fbx";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(external) != null
                ? AddProp(parent, id, at, yaw, span, solid)
                : ExistingProp(parent, id, id, at, yaw, span, solid);
            if (model == null) throw new InvalidOperationException("Missing V1.1 model: " + id);
            model.name = "V11_Prop_" + id;
            if (wall > 0)
            {
                var steel = CreateSimpleStandardMat("Facility_GraphiteHardware", new Color(.15f, .18f, .17f), .28f, .32f);
                FacilityMount(parent, at + Vector3.up * (span * .47f), wall, steel);
            }
        }

        private static void BuildReceptionReport(Transform desk)
        {
            const string dataPath = "Assets/Resources/Documents/report_001_reception.asset";
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Documents")) AssetDatabase.CreateFolder("Assets/Resources", "Documents");
            var data = AssetDatabase.LoadAssetAtPath<CollectedDocument>(dataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<CollectedDocument>();
                AssetDatabase.CreateAsset(data, dataPath);
            }
            data.id = CollectedDocument.ReceptionId;
            data.title = CollectedDocument.ReceptionTitle;
            data.body = CollectedDocument.ReceptionBody;
            data.author = CollectedDocument.ReceptionAuthor;
            data.page = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Environment/Original/Facility/Reception_Report.png");
            EditorUtility.SetDirty(data);

            var report = CreateGroup("Reception_Report", desk).transform;
            report.localPosition = new Vector3(.15f, 1.124f, -.70f);
            var page = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediateIfPresent(page.GetComponent<Collider>());
            page.transform.SetParent(report, false);
            page.transform.localRotation = Quaternion.Euler(90, 0, 0);
            page.transform.localScale = new Vector3(.210f, .292f, 1f);
            var paper = CreateSimpleStandardMat("Reception_Printed_Report", Color.white, 0, .15f);
            paper.mainTexture = data.page;
            paper.EnableKeyword("_EMISSION");
            paper.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(paper);
            page.GetComponent<Renderer>().sharedMaterial = paper;

            var collider = report.gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(.25f, .055f, .31f);
            collider.isTrigger = true;
            var tip = CreateGroup("Paper_Pinch", report).transform;
            tip.localPosition = new Vector3(-.045f, .008f, -.113f);
            tip.localRotation = Quaternion.Euler(-58f, 180f, 0f);
            var stand = CreateGroup("Paper_Approach", desk).transform;
            stand.localPosition = new Vector3(.24f, .005f, -1.34f);
            var reach = report.gameObject.AddComponent<InteractionTarget>();
            reach.Configure(tip, PreferredInteractionHand.Left, "", .86f, .65f, 1f);
            reach.ConfigurePhysicalContact(1.75f, .50f, HandGripProfile.Paper);
            reach.ConfigureHandTiming(.61f, .14f, .81f, .75f);
            reach.ConfigureApproach(stand, null);
            var rustle = CreateAudioEmitter(desk, "Rapor_Hışırtı", report.localPosition, .4f, 3f, "Interactions");
            rustle.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter2/Reception_Paper.wav");
            var pickup = report.gameObject.AddComponent<DocumentPickup>();
            pickup.Configure(data, reach, page.transform, rustle);
            var markerMaterial = CreateSimpleStandardMat("Report_Corner_Indicator", Color.black, 0f, 0f, new Color(1f,.73f,.27f));
            var markers = new System.Collections.Generic.List<Renderer>();
            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                foreach (bool horizontal in new[] { true, false })
                {
                    var marker = BuildDetail("Report_Corner_Indicator", report,
                        horizontal ? new Vector3(x*.090f,.007f,z*.143f) : new Vector3(x*.106f,.007f,z*.127f),
                        horizontal ? new Vector3(.035f,.0015f,.003f) : new Vector3(.003f,.0015f,.034f), markerMaterial);
                    var renderer = marker.GetComponent<Renderer>();
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.enabled = false; markers.Add(renderer);
                }
            }
            pickup.ConfigureCorners(markers.ToArray());
        }
    }
}
