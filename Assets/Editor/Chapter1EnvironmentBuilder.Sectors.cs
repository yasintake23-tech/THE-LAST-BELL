using System;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using UnityEditor;
using UnityEngine;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        /// <summary>
        /// Registers the completed area sectors with the runtime lifecycle. Each sector owns
        /// one interior group, one door and one exit threshold on the reception side.
        /// </summary>
        private static void WireSectorRetirement(Transform hall, Transform administrationPortal,
            GameObject classroomSector, DoorInteractable classroomDoor, Light classroomGuide)
        {
            var adminRoot = FindDeep(administrationPortal, "Administration_Sector_Interior");
            if (adminRoot == null)
                throw new InvalidOperationException("Administration sector interior group is missing.");
            if (classroomSector == null)
                throw new InvalidOperationException("Classroom sector root is missing.");
            var adminDoor = administrationPortal.GetComponent<SecurityAccessDoor>();
            if (adminDoor == null)
                throw new InvalidOperationException("Administration door has no SecurityAccessDoor.");

            var lifecycle = CreateGroup("Sector_Lifecycle", hall);
            var retirement = lifecycle.AddComponent<SectorRetirement>();
            var actor = GameObject.FindWithTag("Player");
            if (actor == null) throw new InvalidOperationException("Player tag missing for sector retirement.");
            var adminThreshold = MakeMarker(administrationPortal, "Administration_Exit_Threshold", Vector3.zero);
            var classroomThreshold = MakeMarker(classroomDoor.transform, "Classroom_Exit_Threshold", Vector3.zero);
            retirement.Configure(actor.transform, new[]
            {
                // Card use in reception proves the maintenance trip is finished.
                new SectorRetirement.Sector
                {
                    key = "Administration",
                    root = adminRoot.gameObject,
                    completeFlag = ClassroomRoute.CardUsed,
                    threshold = adminThreshold,
                    exitDirection = -administrationPortal.forward,
                    clearance = .25f,
                    securityDoor = adminDoor
                },
                new SectorRetirement.Sector
                {
                    key = "Classrooms",
                    root = classroomSector,
                    completeFlag = ClassroomRoute.Finished,
                    threshold = classroomThreshold,
                    exitDirection = -classroomDoor.transform.forward,
                    clearance = .25f,
                    swingDoor = classroomDoor,
                    remainingGuide = classroomGuide
                }
            });
            EditorUtility.SetDirty(retirement);
        }
    }
}
