using System.Collections;
using TheLastBell.Cinematics;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    public sealed class ClassroomRoute : MonoBehaviour
    {
        public const string Revealed = "MaintenanceRevealed";
        public const string Torch = "MaintenanceTorch";
        public const string Card = "MaintenanceCard";
        public const string CardUsed = "ClassroomsPowered";
        public const string Finished = "ClassroomsTifasCleared";
        [SerializeField] private Transform administration, serviceEntry, spotlight, serviceHinge;
        [SerializeField] private Light authorizedLight;
        [SerializeField] private DoorInteractable classroomDoor;
        [SerializeField] private ClassroomChase chase;
        [SerializeField] private GameObject classroomSector;
        [SerializeField] private AudioSource serviceDoorAudio, readerAudio;
        [SerializeField] private ChapterObjectiveManager objective;
        [SerializeField] private InventoryItemDefinition cardDefinition;
        [SerializeField] private Material[] cardSurfaces;
        private FirstPersonController actor;
        private PlayerInventory actorInventory;
        private bool syncedCard;
        public InventoryItemDefinition CardDefinition => cardDefinition;

        public void ConfigureKeycard(InventoryItemDefinition definition, Material[] surfaces)
        {
            cardDefinition = definition;
            cardSurfaces = surfaces;
        }

        public ElectricKeycard CreateCardVisual(Transform parent)
        {
            var item = new GameObject("Elektrik_Karti");
            item.transform.SetParent(parent, false);
            var model = Instantiate(cardDefinition.Model, item.transform, false);
            ElectricKeycard.CalibrateModel(item.transform, model.transform);
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>(true))
                part.sharedMaterial = cardSurfaces[part.name.Contains("Face") ? 0 : part.name.Contains("Chip") ? 2 :
                    part.name.Contains("Stripe") ? 3 : 1];
            return item.AddComponent<ElectricKeycard>();
        }
        private bool revealing;
        private bool torchRestored;
        private string shown;

        public bool OwnsObjective => HattesProgress.Has(Revealed);
        public bool HasTorch => HattesProgress.Has(Torch);
        public bool HasKeycard => HattesProgress.Has(Card) && !AccessGranted;
        public bool AccessGranted => HattesProgress.Has(CardUsed);

        public void Configure(Transform route, Transform entry, Transform pivot, AudioSource gateAudio,
            Transform schoolLight, Light lamp, DoorInteractable door, AudioSource cardAudio,
            ClassroomChase sequence, ChapterObjectiveManager objectives, GameObject sector)
        {
            administration = route;
            serviceEntry = entry;
            serviceHinge = pivot;
            serviceDoorAudio = gateAudio;
            spotlight = schoolLight;
            authorizedLight = lamp;
            classroomDoor = door;
            readerAudio = cardAudio;
            chase = sequence;
            classroomSector = sector;
            objective = objectives;
        }

        private void Start()
        {
            if (OwnsObjective && serviceHinge != null) serviceHinge.localRotation = Quaternion.Euler(0, 102f, 0);
            if (authorizedLight != null)
                authorizedLight.enabled = AccessGranted && classroomDoor != null && !classroomDoor.IsPermanentlyLocked;
            // A retired classroom sector is already destroyed or releasing. Never reactivate it.
            if (classroomSector != null && !SectorRetirement.IsRetired("Classrooms"))
                classroomSector.SetActive(AccessGranted);
            if (AccessGranted && classroomDoor != null && !classroomDoor.IsPermanentlyLocked)
                classroomDoor.SetOpenImmediate(true);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (actor == null) actor = FindFirstObjectByType<FirstPersonController>();
            if (actor == null || administration == null || !FacilityLift.ReceptionEnteredThisSession) return;
            if (HattesProgress.Has(Finished) || SectorRetirement.IsRetired("Classrooms")) return;
            if (actorInventory == null) actorInventory = actor.GetComponent<PlayerInventory>();
            if (!syncedCard && actorInventory != null)
            {
                SyncCard(actorInventory);
                syncedCard = true;
            }
            if (HasTorch && !torchRestored)
            {
                var torch = FindFirstObjectByType<FlashlightPhysicalItem>(FindObjectsInactive.Include);
                if (torch != null) { torch.RestoreFromServiceCabinet(); torchRestored = true; }
            }

            if (!OwnsObjective)
            {
                Vector3 position = administration.InverseTransformPoint(actor.transform.position);
                var inventory = actor.GetComponent<PlayerInventory>();
                bool returning = Vector3.Dot(actor.transform.forward, -administration.forward) > .16f;
                if (!revealing && returning && position.z > 9.7f && position.z < 13.75f && Mathf.Abs(position.x) < 2.1f &&
                    HattesProgress.Has(HattesProgress.Software) && inventory != null && inventory.HasAvailableHattesDevice)
                {
                    var focus = InteractionFocus.BeginDoor(actor.gameObject, serviceEntry, this, .25f);
                    if (focus != null) StartCoroutine(Reveal(focus));
                }
                return;
            }

            if (chase != null && chase.OwnsObjective) return;
            if (classroomDoor == null) return;
            string next = !HasTorch && !HasKeycard && !AccessGranted ? "Açılan odaya gir. Feneri ve elektrik kartını bul."
                : !HasTorch ? "Bakım dolabındaki feneri al."
                : !AccessGranted && !HasKeycard ? "Elektrik kartını bul."
                : !AccessGranted ? "Resepsiyona dön. Elektrik Kartı’nı envanterden seç ve okut."
                : !classroomDoor.IsOpen ? "Derslikler kapısını aç." : "Derslikleri araştır.";
            SetObjective(next);
        }

        private IEnumerator Reveal(InteractionFocus focus)
        {
            revealing = true;
            HattesProgress.Commit(Revealed);
            SetObjective("Açılan odaya gir.");
            actor.GetComponentInChildren<ProtagonistAnimationController>()?.TriggerImpactFlinch();
            Quaternion origin = serviceHinge.localRotation;
            Vector3 awayFromDoor = Vector3.ProjectOnPlane(actor.transform.position - serviceEntry.position, Vector3.up).normalized;
            if (awayFromDoor.sqrMagnitude < .1f) awayFromDoor = -serviceEntry.forward;
            float walked = 0f;
            bool latchReleased = false;
            for (float t = 0f; t < 1.85f; t += Time.deltaTime)
            {
                float retreat = .43f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .72f, t));
                actor.MoveForInteraction(awayFromDoor * (retreat - walked), Time.deltaTime);
                walked = retreat;
                if (!latchReleased && t >= .23f)
                {
                    latchReleased = true;
                    serviceDoorAudio?.Play();
                }
                float open = .09f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.23f, .49f, t)) +
                    .91f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.50f, 1.79f, t));
                serviceHinge.localRotation = Quaternion.Slerp(origin, Quaternion.Euler(0, 102f, 0), open);
                yield return null;
            }
            serviceHinge.localRotation = Quaternion.Euler(0, 102f, 0);
            focus.End();
            revealing = false;
        }

        public bool CollectCard(ElectricKeycard card, PlayerInventory inventory)
        {
            if (card == null || inventory == null || HasKeycard || AccessGranted) return false;
            bool added = inventory.CanCollectEquipped(cardDefinition, card)
                ? card.TryEquip(inventory.gameObject) && inventory.TryCollectEquipped(cardDefinition, card)
                : inventory.TryCollectStored(cardDefinition, card);
            if (added) HattesProgress.Commit(Card);
            return added;
        }

        private void SyncCard(PlayerInventory inventory)
        {
            var existing = inventory.FindElectricKeycard();
            if (!HasKeycard)
            {
                if (existing != null) existing.Consume(inventory);
                return;
            }
            if (existing != null || cardDefinition == null) return;
            var restored = CreateCardVisual(transform);
            if (!inventory.TryCollectStored(cardDefinition, restored)) Destroy(restored.gameObject);
        }

        public void CollectTorch()
        {
            HattesProgress.Commit(Torch);
            var torch = FindFirstObjectByType<FlashlightPhysicalItem>(FindObjectsInactive.Include);
            if (torch != null) { torch.RestoreFromServiceCabinet(); torchRestored = true; }
        }

        public void UseCard()
        {
            if (!HasKeycard || AccessGranted) return;
            HattesProgress.Commit(CardUsed);
            if (classroomSector != null) classroomSector.SetActive(true);
            if (authorizedLight != null) authorizedLight.enabled = true;
            if (readerAudio != null) readerAudio.Play();
            SetObjective("Derslikler kapısını aç.");
            if (actor != null)
            {
                var focus = InteractionFocus.Begin(actor.gameObject, spotlight, this, reserveHeading: true);
                if (focus != null)
                {
                    focus.AlignOnce(spotlight.position);
                    StartCoroutine(HoldLook(focus));
                }
            }
        }

        private static IEnumerator HoldLook(InteractionFocus focus)
        {
            yield return new WaitForSeconds(3f);
            focus.End();
        }

        private void SetObjective(string text)
        {
            if (shown == text) return;
            shown = text;
            objective?.SetFinaleObjective(text);
        }

        internal void PrepareForDeveloper(int stage, PlayerInventory inventory)
        {
            if (!DeveloperTestSession.Active) return;
            HattesProgress.SetForTest(HattesProgress.Software, stage >= 13);
            HattesProgress.SetForTest(Revealed, stage >= 13);
            HattesProgress.SetForTest(Torch, stage >= 14);
            HattesProgress.SetForTest(Card, stage >= 14);
            HattesProgress.SetForTest(CardUsed, stage >= 15);
            HattesProgress.SetForTest(Finished, stage >= 18);
            actorInventory = inventory;
            SyncCard(inventory);
            syncedCard = true;
            torchRestored = stage >= 14;
            if (serviceHinge != null)
                serviceHinge.localRotation = OwnsObjective ? Quaternion.Euler(0, 102f, 0) : Quaternion.identity;
            if (authorizedLight != null) authorizedLight.enabled = AccessGranted;
            if (classroomSector != null) classroomSector.SetActive(AccessGranted);
            if (classroomDoor != null) classroomDoor.SetOpenImmediate(AccessGranted);
            if (chase != null)
            {
                chase.ResetEncounter();
                if (stage == 17) chase.OfferLockerTest();
            }
            shown = null;
        }
    }
}
