using System.Collections.Generic;
using UnityEngine;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private static void DressAdministrationV121(Transform route, Dictionary<string, Material> mats)
        {
            Material steel = mats["PanelSteel"], wood = mats["DarkWood"], edge = mats["RustedMetal"];
            const float wall = 2.28f;
            foreach (float x in new[] { -wall, wall })
            {
                float side = Mathf.Sign(x);
                const float railStart = .08f, railEnd = 23.88f, openingHalfSpan = .88f;
                if (side < 0f)
                {
                    Rail(railStart, MaintenanceDoorZ - openingHalfSpan);
                    Rail(MaintenanceDoorZ + openingHalfSpan, railEnd);
                }
                else Rail(railStart, railEnd);

                void Rail(float from, float to)
                {
                    BuildDetail("V121_Impact_Rail", route, new Vector3(x - side * .055f, .89f, (from + to) * .5f),
                        new Vector3(.11f,.115f,to - from), wood);
                }
                for (int bay = 0; bay < 4; bay++)
                {
                    float z = 2.45f + bay * 6.15f;
                    BuildDetail("V121_Thermal_Ceiling_Tray_Anchor", route, new Vector3(side * 1.70f,3.58f,z),
                        new Vector3(.36f,.27f,.10f),edge);
                    BuildDetail("V121_Corridor_Impact_Rail_Plate", route, new Vector3(x - side * .041f,.89f,z),
                        new Vector3(.083f,.19f,.18f),steel);
                }
                for (int bay = 0; bay < 3; bay++)
                {
                    float z = 6.3f + bay * 6.45f;
                    BuildDetail("V121_Enamel_Wainscot_Section", route, new Vector3(x - side * .013f,.44f,z),
                        new Vector3(.032f,.84f,1.62f), mats["PaintedWood"]);
                }
            }

            // The fire and notice stations are built onto the wall finish, clear of door swings.
            BuildDetail("V121_Noticeboard_Cork_Face", route, new Vector3(-2.24f,1.78f,10.05f),
                new Vector3(.092f,.35f,.76f),wood);
            BuildDetail("V121_Noticeboard_Recess", route, new Vector3(-2.184f,1.78f,10.05f),
                new Vector3(.028f,.28f,.69f),mats["CoursePaper"]);
            FacilitySign(route, new Vector3(-2.164f,1.79f,10.05f), -90f,
                "ZİYARETÇİ TALİMATLARI\nKayıt için karşılama bankosuna başvurun.\nGüvenlik kapıları yetki gerektirir.",
                .023f, steel);
            BuildDetail("V121_Fire_Call_Point_Flush_Mount", route, new Vector3(2.226f,1.42f,19.94f),
                new Vector3(.111f,.14f,.145f),mats["PanelRed"]);
            BuildDetail("V121_Fire_Call_Point_Inset", route, new Vector3(2.166f,1.42f,19.94f),
                new Vector3(.018f,.060f,.085f),mats["CoursePaper"]);
        }

        private static void DressConferenceV121(Transform hall, Dictionary<string, Material> mats)
        {
            Material dark = mats["PanelDark"], steel = mats["PanelSteel"], metal = mats["RustedMetal"];
            Material fabric = CreateAcgMaterial("PaintedWood009C", new Vector2(1.5f,1.5f),
                new Color(.39f,.23f,.20f), .12f, "Mat_Conference_Claret_Acoustic_Finish");
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 9.85f;
                BuildDetail("V121_Speaker_Ceiling_Spread_Plate", hall, new Vector3(x,8.034f,31.08f),
                    new Vector3(.78f,.13f,.46f),steel);
                foreach (float dx in new[] { -.246f, .246f })
                    Pipe(hall,"V121_Speaker_Suspension_Rod",new Vector3(x+dx,5.75f,31.08f),
                        new Vector3(x+dx,8.01f,31.08f),.021f,metal);

                BuildDetail("V121_Stage_Curtain_Track", hall, new Vector3(side * 7.22f - 1.44f,7.44f,32.30f),
                    new Vector3(4.08f,.072f,.31f),steel);
                BuildDetail("V121_Acoustic_Track_Soffit_Bracket", hall, new Vector3(side * 7.22f - 1.44f,7.76f,32.30f),
                    new Vector3(.092f,.70f,.18f),steel);
                for (int fold = 0; fold < 15; fold++)
                {
                    float curtainX = side * (5.37f + fold * .253f) - 1.44f;
                    var pleat = BuildDetail("V121_Stage_Acoustic_Pleat",hall,new Vector3(curtainX,4.06f,32.27f),
                        new Vector3(.27f,6.70f,.16f),fabric);
                    pleat.transform.localRotation = Quaternion.Euler(0, fold % 2 == 0 ? 23 : -23, 0);
                }

                for (int bay = 0; bay < 5; bay++)
                {
                    float z = 2.3f + bay * 6.8f;
                    BuildDetail("V121_Vent_Seam_Collar", hall, new Vector3(side*10.4f,7.26f,z),
                        new Vector3(1.43f,.53f,.058f),dark);
                    BuildDetail("V121_Duct_Hanger", hall, new Vector3(side*10.4f,7.81f,z),
                        new Vector3(.10f,.65f,.17f),steel);
                    for (int tube = -1; tube <= 1; tube += 2)
                        Pipe(hall,"V121_Practical_Threaded_Stem",new Vector3(side*5.91f+tube*.48f,7.67f,z+1.1f),
                            new Vector3(side*5.91f+tube*.48f,8.10f,z+1.1f),.013f,steel);
                }
                BuildDetail("V121_Stage_Catwalk_Anchor",hall,new Vector3(side*6.25f,7.82f,27.13f),
                    new Vector3(.102f,.57f,.33f),metal);
            }

            BuildDetail("V121_Stage_Lighting_Bar",hall,new Vector3(0,7.53f,27.13f),
                new Vector3(12.7f,.14f,.18f),steel);
            foreach (float x in new[] { -5f,-2.5f,2.5f,5f })
            {
                Pipe(hall,"V121_Stage_Lighting_Can",new Vector3(x,7.40f,27.13f),
                    new Vector3(x,7.10f,27.42f),.118f,dark);
                Pipe(hall,"V121_Stage_Lighting_Trim_Ring",new Vector3(x,7.113f,27.414f),
                    new Vector3(x,7.09f,27.453f),.122f,metal);
            }

            foreach (float x in new[] { -5.48f,2.60f })
            {
                BuildDetail("V121_Projection_Screen_Wall_Brace", hall, new Vector3(x,5.77f,33.35f),
                    new Vector3(.11f,.13f,1.38f), steel);
                BuildDetail("V121_Projection_Screen_Wall_Plate", hall, new Vector3(x,5.77f,33.86f),
                    new Vector3(.32f,.33f,.10f), dark);
            }
            BuildDetail("V121_Stage_Front_Wiring_Recess",hall,new Vector3(-1.10f,.27f,24.815f),
                new Vector3(.52f,.30f,.040f),steel);
            FacilitySign(hall, new Vector3(0,2.65f,.145f),180f,"ÇIKIŞ",.13f,steel);
            if (fabric.mainTexture == null || fabric.GetTexture("_BumpMap") == null)
                Debug.LogWarning("Konferans akustik yüzeyinin PBR dokuları eksik.");
        }

        private static void DressWorkshopV121(Transform room, float top, float front, Dictionary<string, Material> mats)
        {
            Material steel = mats["PanelSteel"], dark = mats["PanelDark"], metal = mats["RustedMetal"];
            BuildDetail("V121_Electronics_Instrument_Back_Rail",room,new Vector3(.21f,top+.05f,7.24f),
                new Vector3(1.43f,.098f,.18f),metal);
            BuildDetail("V121_Instrument_Connection_Box",room,new Vector3(.63f,top+.102f,7.18f),
                new Vector3(.36f,.205f,.20f),steel);
            for (int i = 0; i < 4; i++)
            {
                float x = .51f + i * .071f;
                Pipe(room,"V121_Instrument_Patch_Jack",new Vector3(x,top+.14f,7.078f),
                    new Vector3(x,top+.14f,7.052f),.021f,dark);
            }
            BuildDetail("V121_Socket_Lead_Strain_Relief",room,new Vector3(.62f,top+.11f,front+.025f),
                new Vector3(.071f,.048f,.094f),dark);
            BuildDetail("V121_Electronics_Small_Parts_Tray",room,new Vector3(-.66f,top+.018f,7.12f),
                new Vector3(.28f,.036f,.20f),steel);
            foreach (float x in new[] { -.77f,-.64f,-.52f })
                Pipe(room,"V121_Spare_Panel_Ferrule",new Vector3(x,top+.042f,7.12f),
                    new Vector3(x,top+.076f,7.12f),.025f,metal);
            for (int bay = 0; bay < 3; bay++)
            {
                float z = 1.1f + bay * 2.5f;
                foreach (float x in new[] { -1.84f,1.84f })
                    BuildDetail("V121_Conduit_Ceiling_Cleat",room,new Vector3(x,3.468f,z),
                        new Vector3(.156f,.29f,.092f),steel);
            }
        }
    }
}
