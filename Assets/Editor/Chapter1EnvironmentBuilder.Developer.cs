using TheLastBell.Cinematics;
using TheLastBell.Gameplay;
using UnityEngine;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private static void BuildDeveloperDestinations(Transform root, Transform actor)
        {
            if (!DeveloperTestSession.MenuEnabled) return;
            var old = root.Find("Developer_Test_Destinations");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform anchors = CreateGroup("Developer_Test_Destinations", root).transform;
            var finale = root.GetComponent<ChapterFinale>();
            Transform hall = FindDeep(root, "Central_Reception");
            Transform admin = FindDeep(hall, "East_Future_Clearance");
            Transform conference = FindDeep(admin, "ChapterII_Conference_Hall");
            Transform workshop = FindDeep(conference, "ChapterII_Hattes_Workshop");
            Transform freight = FindDeep(root, "Freight_Cabin");
            Transform service = FindDeep(root, "ChapterII_Service_Corridor");
            Transform classrooms = FindDeep(hall, "West_Classroom_Portal");
            Transform previousExterior = root.parent.Find("Exterior_Courtyard_Props");
            Transform previousPuzzle = root.parent.Find("Puzzle_Electrical_Festek_TV");
            Anchor(0, "Oyun Başlangıcı", actor.position, actor.eulerAngles.y, previousExterior);
            Anchor(1, "Okul Girişi", new Vector3(0f, .025f, -.85f), 0f, previousExterior);
            Anchor(2, "Elektrik Panosu", new Vector3(3.89f, .025f, 8.11f), 0f, previousPuzzle);
            Anchor(3, "Televizyon Odası", new Vector3(6.46f, .025f, 7.22f), 30f, previousPuzzle);
            Anchor(4, "Bölüm I Asansörü", finale.ElevatorThreshold.TransformPoint(new Vector3(0,.025f,1.10f)), finale.ElevatorThreshold.eulerAngles.y, finale.ElevatorThreshold);
            Anchor(5, "Bölüm II Uyanış Odası", finale.Awakening.position, finale.Awakening.eulerAngles.y, finale.Awakening.parent);
            At(6, "Güvenlik Bilgisayarı", finale.SecurityTerminal.transform.parent, new Vector3(-1.13f,.025f,-.87f), 180f);
            At(7, "Seviye 1 Koridoru", service, new Vector3(0,.025f,4.90f));
            At(8, "Tıfas Asansörü", freight, new Vector3(1.35f,.025f,-.85f), 65f);
            At(9, "Resepsiyon", hall, new Vector3(0,.025f,5.4f));
            At(10, "İdareci Koridoru", admin, new Vector3(0,.025f,3.5f));
            At(11, "Konferans Salonu", conference, new Vector3(0,.025f,3.6f));
            At(12, "Feştek Güncelleme Odası", workshop, new Vector3(0,.025f,4.43f));
            Transform maintenance = FindDeep(admin,"Hattes_Maintenance_Archive");
            Transform ambush = FindDeep(classrooms,"Classroom_Room_12");
            At(13, "HATTES Bakım Odası", maintenance, new Vector3(0,.025f,2.10f));
            At(14, "Resepsiyon Kart Okuyucusu", hall, new Vector3(.70f,.025f,9.43f));
            At(15, "Derslikler Koridoru", classrooms, new Vector3(0,.025f,1.51f));
            At(16, "Tıfas Takibi Başlangıcı", ambush, new Vector3(0,.025f,.42f));
            At(17, "Öğrenci Saklanma Dolabı", classrooms, new Vector3(-1.19f,.025f,35.76f),-90);

            At(18, "MATEN — Resepsiyona Dönüş", classrooms, new Vector3(0,.025f,1.51f), 180f);
            At(19, "MATEN — Şifre Doğrulama", hall, new Vector3(.70f,.025f,9.43f));
            At(20, "MATEN — Aktifleştirme Sonrası", hall, new Vector3(0,.025f,5.4f));

            At(21, "MATEN — İlk İletişim", hall, new Vector3(.4f,.025f,9.42f));
            At(22, "MATEN — Yeşil Tarama", hall, new Vector3(0,.025f,5.72f));
            At(23, "MATEN — Tarama Sonrası", hall, MatenScannerFeet);
            At(24, "MATEN — Konuşma Sonu", hall, MatenScannerFeet);

            Transform transit = FindDeep(hall, "Maten_Transit_Corridor");
            Transform platform = FindDeep(transit, "Harp_Transit_Station");
            At(25, "MATEN — Işığı Takip Et", hall, new Vector3(3.8f,.025f,18.3f));
            At(26, "MATEN — Yönlendirme Koridoru", transit, new Vector3(0,.025f,2.4f));
            At(27, "MATEN — Koridor Sonu", transit, new Vector3(0,.025f,ForgottenTransit.CorridorLength - 15.9f));
            At(28, "Ana Merkez — Giriş Kapısı", transit, new Vector3(0,.025f,ForgottenTransit.CorridorLength - 4.8f));
            At(29, "Yeraltı Metro İstasyonu", platform, new Vector3(0,.025f,4.2f));
            At(30, "Metro — Konuşma Sonrası", platform, new Vector3(0,.025f,8.3f));

            At(31, "Metro — Kontrol Merkezi", FindDeep(platform,"Metro_Room_1"), new Vector3(-1.6f,.025f,-4.5f),180f);
            At(32, "Metro — Kablo ve Şarj", FindDeep(platform,"Metro_Room_2"), new Vector3(-.85f,.025f,-3.92f),204f);
            At(33, "Metro — Şarjlı Feştek ve Dağıtım", FindDeep(platform,"Metro_Room_3"), new Vector3(0,.025f,-3.9f),180f);
            At(34, "Metro — Güç Aktarımı", FindDeep(platform,"Metro_Room_1"), new Vector3(0,.025f,-4.7f),180f);
            At(35, "Metro — Ray Bakım Koridoru", FindDeep(platform,"Rail_Maintenance_Service_Sector"), new Vector3(-17.3f,.025f,54f),0f);
            At(36, "Metro — Bariyer ve Manuel Kilit", FindDeep(platform,"Rail_Maintenance_Service_Sector"), new Vector3(6.50f,.025f,98.08f),90f);
            At(37, "Metro — Güzergâh Merkezi", FindDeep(platform,"Metro_Room_4"), new Vector3(0,.025f,-4.5f),180f);
            Transform carriage = FindDeep(platform,"Carriage_02");
            At(38, "Metro — Vagon ve Yolculuk", carriage, new Vector3(0,1.13f,.8f),0f);
            At(39, "Metro — Tıfas Pencere Önizlemesi", carriage, new Vector3(0,1.13f,2.48f),90f);

            void At(int index, string label, Transform frame, Vector3 local, float yaw = 0f)
            {
                Anchor(index, label, frame.TransformPoint(local), frame.eulerAngles.y + yaw, frame == classrooms ? FindDeep(classrooms, "Classroom_Interior") : frame);
            }

            void Anchor(int index, string label, Vector3 position, float yaw, Transform sector)
            {
                var anchor = CreateGroup("Dev_" + index.ToString("00"), anchors).AddComponent<DeveloperDestination>();
                anchor.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                anchor.Configure(index, label, sector.gameObject);
            }
        }
    }
}
