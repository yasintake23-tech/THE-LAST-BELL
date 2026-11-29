using TheLastBell.Interaction;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    public static class HattesProgress
    {
        private const string Prefix = "ChapterII.V12.";
        public static bool Has(string flag) => PlayerPrefs.GetInt(Prefix + flag) == 1;
        public static void Commit(string flag)
        {
            PlayerPrefs.SetInt(Prefix + flag, 1);
            PlayerPrefs.Save();
        }

        public const string Tutorial = "ReportRead";
        public const string Started = "SystemsOnline";
        public const string Administration = "AdministrationOpen";
        public const string Software = "HattesSoftware";

        public static bool CanAccessHattes(FestekItem item) => item != null && item.HasHattesSoftware;
    }
}
