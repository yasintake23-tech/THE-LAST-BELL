using TheLastBell.Cinematics;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    public static class MetroCheckpoint
    {
        public const string PendingAcademyArrivalPref = "TLB_PendingAcademyArrival";
        public static bool PendingAcademyArrival => PlayerPrefs.GetInt(PendingAcademyArrivalPref, 0) == 1;
        public static void MarkAcademyArrivalPending() { PlayerPrefs.SetInt(PendingAcademyArrivalPref, 1); PlayerPrefs.Save(); }
        public static void ClearAcademyArrivalPending() { PlayerPrefs.SetInt(PendingAcademyArrivalPref, 0); PlayerPrefs.Save(); }
        private static bool resumeRequested;

        public static void RequestContinue()
        {
            resumeRequested = !DeveloperTestSession.LabMode && !DeveloperTestSession.Active &&
                HattesProgress.Has(ForgottenTransit.StationFinished) &&
                HattesProgress.Has(MetroProgress.Key(MetroStage.ControlRoom));
        }

        public static void StartNewGame()
        {
            resumeRequested = false;
            DeveloperTestSession.EndLab();
            SectorRetirement.ForgetAll();
            // New Game starts a fresh story while leaving player settings intact.
            // Otherwise previously cleared sectors could retire during a new run.
            foreach (string flag in new[] { HattesProgress.Tutorial, HattesProgress.Started, HattesProgress.Administration,
                HattesProgress.Software, TheLastBell.Cinematics.AcademyArrivalDirector.CompletedFlag, "FreightSealed", ClassroomRoute.Revealed, ClassroomRoute.Torch,
                ClassroomRoute.Card, ClassroomRoute.CardUsed, ClassroomRoute.Finished })
                HattesProgress.Clear(flag);
            MatenActivation.ClearSavedProgress();
            MatenFirstContact.ClearSavedProgress();
            ForgottenTransit.ClearSavedProgress();
            CollectedDocument.ClearCollected(CollectedDocument.ReceptionId);
            CollectedDocument.ClearCollected(CollectedDocument.MetroMaintenanceId);
            for (var stage = MetroStage.ControlRoom; stage <= MetroStage.Complete; stage++)
                HattesProgress.Clear(MetroProgress.Key(stage));
            for (int i = 0; i < 5; i++) HattesProgress.Clear("MetroV1.Door" + i);
            HattesProgress.Clear(MetroProgress.EarlyFuse);
            PlayerPrefs.Save();
        }

        public static bool TryResume(FirstPersonController player)
        {
            if (!resumeRequested || player == null) return false;
            resumeRequested = false;
            var metro = Find<MetroExpansion>();
            var transit = Find<ForgottenTransit>();
            var lift = Find<FacilityLift>();
            var finale = Find<ChapterFinale>();
            var festek = Find<FestekItem>();
            var flashlight = Find<FlashlightPhysicalItem>();
            var inventory = player.GetComponent<PlayerInventory>();
            var capsule = player.GetComponent<CharacterController>();
            if (metro == null || transit == null || lift == null || finale == null ||
                festek == null || flashlight == null || inventory == null || capsule == null) return false;

            Transform station = metro.StationRoot;
            for (var node = station; node != null; node = node.parent) node.gameObject.SetActive(true);
            Physics.SyncTransforms();
            var marker = new GameObject("Metro_Continue_Safe_Position");
            var anchor = marker.AddComponent<DeveloperDestination>();
            marker.transform.SetPositionAndRotation(station.TransformPoint(new Vector3(0f,.025f,8.3f)), station.rotation);
            anchor.Configure(0, "Metro", station.gameObject);
            bool safe = anchor.TryGetSafePosition(capsule, out Vector3 floor);
            Object.Destroy(marker);
            if (!safe)
            {
                Debug.LogError("Metro kayıt noktası için güvenli zemin bulunamadı.");
                return false;
            }

            DeveloperTestSession.BeginCheckpointRestore();
            try
            {
                finale.PrepareForDeveloper(30);
                lift.PrepareForDeveloper(true);
                Find<ClassroomRoute>()?.PrepareForDeveloper(30, inventory);
                inventory.RecoverFestekForTest(festek, false);
                festek.SetTestClearance(1);
                flashlight.SetForDeveloper(true);
                transit.ResetForDeveloper();
            }
            finally { DeveloperTestSession.End(); }

            player.RelocateForDeveloper(floor, station.rotation);
            ChapterObjectiveManager.Instance?.PrepareForDeveloper(ChapterObjectiveState.ChapterMilestoneComplete);
            metro.FinishCheckpointRestore();
            festek.SetMetroChargeAppearance(metro.Stage is >= MetroStage.Charged and < MetroStage.MetroPowered);
            return true;
        }

        private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
    }
}
