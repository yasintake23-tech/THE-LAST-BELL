using TheLastBell.Interaction;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    public static class HattesProgress
    {
        private const string Prefix = "ChapterII.V12.";
        public static bool Has(string flag) => DeveloperTestSession.Read(Prefix + flag);
        public static void Commit(string flag) => DeveloperTestSession.Write(Prefix + flag, true);
        internal static void SetForTest(string flag, bool value)
        {
            if (DeveloperTestSession.Active) DeveloperTestSession.Write(Prefix + flag, value);
        }

        internal static void Clear(string flag) => DeveloperTestSession.Write(Prefix + flag, false);

        public const string Tutorial = "ReportRead";
        public const string Started = "SystemsOnline";
        public const string Administration = "AdministrationOpen";
        public const string Software = "HattesSoftware";

        public static bool CanAccessHattes(FestekItem item) => item != null && item.HasHattesSoftware;
    }
}
