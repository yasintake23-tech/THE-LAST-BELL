using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class CollectedDocument : ScriptableObject
    {
        public const string ReceptionId = "report_001_reception";
        public const string ReceptionTitle = "Rapor 1: Resepsiyon";
        public const string ReceptionBody = "2 gündür burda çalışıyorum çalışanlar bana çok garip davranıyor neyin olup olmadığını bilmiyorum ama her şey fazla ürkünç sebebini kesinlikle bilmiyorum umarım başımıza bir şey gelmez.";
        public const string ReceptionAuthor = "Yazan: ███████████";

        public string id;
        public string title;
        [TextArea] public string body;
        public string author;
        public Texture2D page;

        private string StorageKey => "CollectedDocument." + id;
        public bool IsCollected => !string.IsNullOrEmpty(id) && PlayerPrefs.GetInt(StorageKey) == 1;
        public bool Collect()
        {
            if (string.IsNullOrEmpty(id) || IsCollected) return false;
            PlayerPrefs.SetInt(StorageKey, 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
