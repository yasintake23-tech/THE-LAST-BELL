namespace TheLastBell.Gameplay
{
    public sealed class MatenActivation
    {
        public enum Phase { Ready, Loading, Locked, Corrected, Resuming, Complete }
        public const string Reception = "MatenReception";
        public const string Lighting = "MatenLighting";

        public static bool Available => HattesProgress.Has(ClassroomRoute.Finished) && HattesProgress.Has(Reception);
        public static bool IsCorrect(string digits) => digits == "4828";

        public Phase Current { get; private set; }
        public float Elapsed { get; private set; }
        public int Percentage => (int)Progress;
        public float Progress => Current switch
        {
            Phase.Loading => Elapsed / 8f * 70f,
            Phase.Locked or Phase.Corrected => 70,
            Phase.Resuming => 70 + Elapsed / 4f * 30f,
            Phase.Complete => 100,
            _ => 0
        };

        public void Restore(Phase phase) { Current = phase; Elapsed = 0f; }

        public bool Tick(float seconds)
        {
            float duration = Current switch
            {
                Phase.Loading => 8f, Phase.Locked => 4f, Phase.Corrected => 1.6f, Phase.Resuming => 4f, _ => 0f
            };
            if (duration == 0f || seconds <= 0f) return false;
            Elapsed += seconds;
            if (Elapsed < duration) return false;
            Restore((Phase)((int)Current + 1));
            return true;
        }

        public static Phase SavedPhase
        {
            get
            {
                for (var phase = Phase.Complete; phase > Phase.Ready; phase--)
                    if (HattesProgress.Has(Key(phase))) return phase;
                return Phase.Ready;
            }
        }

        public static void Save(Phase phase) => HattesProgress.Commit(Key(phase));

        internal static void PrepareForDeveloper(bool atReception, bool complete)
        {
            HattesProgress.SetForTest(Reception, atReception);
            HattesProgress.SetForTest(Lighting, complete);
            for (var phase = Phase.Loading; phase <= Phase.Complete; phase++)
                HattesProgress.SetForTest(Key(phase), complete);
        }

        internal static void ClearSavedProgress()
        {
            HattesProgress.Clear(Reception);
            HattesProgress.Clear(Lighting);
            for (var phase = Phase.Loading; phase <= Phase.Complete; phase++) HattesProgress.Clear(Key(phase));
        }

        private static string Key(Phase phase) => "Maten" + phase;
    }
}
