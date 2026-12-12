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
            GameObject classroomSector, DoorInteractable classroomDoor)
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
            var adminThreshold = MakeMarker(hall, "Administration_Exit_Threshold", new Vector3(11.4f, 0f, 14.8f));
            var classroomThreshold = MakeMarker(hall, "Classroom_Exit_Threshold", new Vector3(-11.4f, 0f, 14.8f));
            retirement.Configure(actor.transform, new[]
            {
                // Both interiors are only unused after the classroom encounter, because the
                // service room and the HATTES workshop share that corridor.
                new SectorRetirement.Sector
                {
                    key = "Administration",
                    root = adminRoot.gameObject,
                    completeFlag = ClassroomRoute.Finished,
                    threshold = adminThreshold,
                    exitDirection = Vector3.left,
                    clearance = 1.4f,
                    securityDoor = adminDoor
                },
                new SectorRetirement.Sector
                {
                    key = "Classrooms",
                    root = classroomSector,
                    completeFlag = ClassroomRoute.Finished,
                    threshold = classroomThreshold,
                    exitDirection = Vector3.right,
                    clearance = 1.4f,
                    swingDoor = classroomDoor
                }
            });
            EditorUtility.SetDirty(retirement);
        }
    }
}
