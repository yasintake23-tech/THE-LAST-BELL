using System;

namespace TheLastBell.Gameplay
{
    public enum MetroStage
    {
        Arrival, ControlRoom, EnergyRoom, CableConnected, Charged, DistributionRoom,
        FusePanelOpen, SpareFuseCollected, FaultyFuseRemoved, FuseInstalled, DistributionRestored,
        PowerPanelRemoved, MetroPowered, ServiceAccess, BarrierDiagnosed, BarrierUnlocked, BarrierRaised,
        RouteRoom, MainCenterSelected, FirstTerminalOnline, ModuleCollected, ModuleInstalled,
        RouteApproved, Boarding, InsideCarriage, Journey, Incident, Complete
    }

    // Each committed transition is a stable checkpoint. Carrying objects and partial
    // switch sequences are rebuilt from that checkpoint instead of being serialized.
    public sealed class MetroProgress
    {
        private const string Prefix = "MetroV1.";
        public MetroStage Stage { get; private set; }

        public void Restore()
        {
            Stage = MetroStage.Arrival;
            while (Stage < MetroStage.Complete && HattesProgress.Has(Key(Stage + 1)))
                Stage++;
            if (Stage is >= MetroStage.InsideCarriage and < MetroStage.Complete)
            {
                // The train is instantiated at its station berth on a fresh load.
                // Never restore an actor directly into a moving-frame checkpoint.
                Stage = MetroStage.Boarding;
            }
        }

        public bool Advance(MetroStage expected)
        {
            if (Stage != expected || Stage == MetroStage.Complete) return false;
            Stage++;
            HattesProgress.Commit(Key(Stage));
            return true;
        }

        public static void PrepareTest(MetroStage stage)
        {
            for (var flag = MetroStage.ControlRoom; flag <= MetroStage.Complete; flag++)
                HattesProgress.SetForTest(Key(flag), flag <= stage);
            for (int i = 0; i < 5; i++) HattesProgress.SetForTest("MetroV1.Door" + i, false);
            HattesProgress.SetForTest("MetroV1.Door0", stage > MetroStage.ControlRoom);
            HattesProgress.SetForTest("MetroV1.Door1", stage > MetroStage.EnergyRoom);
            HattesProgress.SetForTest("MetroV1.Door2", stage > MetroStage.DistributionRoom);
            HattesProgress.SetForTest("MetroV1.Door3", stage >= MetroStage.RouteRoom);
            HattesProgress.SetForTest("MetroV1.Door4", stage >= MetroStage.BarrierDiagnosed);
        }

        public static string Key(MetroStage stage) => Prefix + Enum.GetName(typeof(MetroStage), stage);
    }
}
