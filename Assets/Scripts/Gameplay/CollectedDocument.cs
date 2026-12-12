using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class CollectedDocument : ScriptableObject
    {
        public const string ReceptionId = "report_001_reception";
        public const string MetroMaintenanceId = "report_002_metro_maintenance";
        public const string ReceptionTitle = "Rapor 1: Resepsiyon";
        public const string ReceptionBody = "2 gündür burda çalışıyorum çalışanlar bana çok garip davranıyor neyin olup olmadığını bilmiyorum ama her şey fazla ürkünç sebebini kesinlikle bilmiyorum umarım başımıza bir şey gelmez.";
        public const string ReceptionAuthor = "Yazan: ███████████";

        public string id;
        public string title;
        [TextArea] public string body;
        public string author;
        public Texture2D page;

        private static string StorageKey(string documentId) => "CollectedDocument." + documentId;
        public static bool HasCollected(string documentId) => DeveloperTestSession.Read(StorageKey(documentId));
        internal static void ClearCollected(string documentId) => PlayerPrefs.DeleteKey(StorageKey(documentId));
        public bool IsCollected => !string.IsNullOrEmpty(id) && HasCollected(id);
        public bool Collect()
        {
            if (string.IsNullOrEmpty(id) || IsCollected) return false;
            DeveloperTestSession.Write(StorageKey(id), true);
            return true;
        }
    }
}
