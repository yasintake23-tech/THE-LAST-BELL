using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Interaction
{
    public sealed class DocumentPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private CollectedDocument document;
        [SerializeField] private InteractionTarget target;
        [SerializeField] private Transform page;
        [SerializeField] private AudioSource rustle;
        private PhysicalContact contact;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private Renderer paper;
        private MaterialPropertyBlock pulse;
        [SerializeField] private Renderer[] corners;
        private Transform viewer;
        private float nextViewerCheck;
        public void ConfigureCorners(Renderer[] markers) => corners = markers;

        private void Update()
        {
            if (corners == null) return;
            if (viewer == null && Time.unscaledTime >= nextViewerCheck)
            {
                nextViewerCheck = Time.unscaledTime + .5f;
                var cam = Camera.main; if (cam != null) viewer = cam.transform;
            }
            bool nearby = contact == null && FacilityLift.ReceptionEnteredThisSession && viewer != null && (viewer.position - transform.position).sqrMagnitude < 6.25f;
            float glow = .20f + .75f * (.5f + .5f * Mathf.Sin(Time.time * 3f));
            pulse ??= new MaterialPropertyBlock();
            pulse.SetColor("_EmissionColor", new Color(1f,.73f,.27f) * glow);
            foreach (var corner in corners) if (corner != null) { corner.enabled = nearby; if (nearby) corner.SetPropertyBlock(pulse); }
        }
        public CollectedDocument Document => document;

        public void Configure(CollectedDocument data, InteractionTarget reach, Transform paper, AudioSource sound)
        {
            document = data; target = reach; page = paper; rustle = sound;
        }

        private void Awake()
        {
            paper = page.GetComponent<Renderer>();
            restPosition = page.localPosition;
            restRotation = page.localRotation;
            if (document.IsCollected) gameObject.SetActive(false);
        }

        internal void RefreshForDeveloper()
        {
            if (DeveloperTestSession.Active && contact == null && document != null)
                gameObject.SetActive(!document.IsCollected);
        }

        public string GetInteractionPrompt() => "Raporu al";
        public bool CanInteract() => contact == null && !document.IsCollected && FacilityLift.ReceptionEnteredThisSession;

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract() || interactor == null) return;
            var actor = interactor.GetComponentInChildren<ProtagonistAnimationController>(true);
            if (actor == null || actor.AnimatorComponent == null) return;
            if (actor.IsHoldingFestek)
            {
                interactor.ShowStatusMessage("Raporu almak için Feştek’i cebine koy.");
                return;
            }
            Transform wrist = actor.AnimatorComponent.GetBoneTransform(HumanBodyBones.LeftHand);
            if (wrist == null) return;
            contact = PhysicalContact.TryBegin(interactor.gameObject, target, this);
            if (contact != null) StartCoroutine(Collect(wrist, interactor));
        }

        private IEnumerator Collect(Transform wrist, PlayerInteractor interactor)
        {
            while (!contact.Ready && !contact.Failed)
            {
                contact.Step(Time.deltaTime);
                yield return null;
            }

            if (!contact.Ready)
            {
                contact.End();
                contact = null;
                interactor.ShowStatusMessage("Rapora uzanılamadı.");
                yield break;
            }

            contact.BeginExecution();
            if (corners != null) foreach (var corner in corners) if (corner != null) corner.enabled = false;
            paper?.SetPropertyBlock(null);
            if (rustle != null) rustle.Play();
            Vector3 start = wrist.position;
            Quaternion rotation = wrist.rotation;
            page.SetParent(wrist, true);
            var pose = interactor.GetComponentInChildren<ProtagonistAnimationController>(true);
            Vector3 lift = Vector3.up * .19f - interactor.transform.forward * .21f;
            for (float elapsed = 0f; elapsed < .53f; elapsed += Time.deltaTime)
            {
                float amount = Mathf.SmoothStep(0f, 1f, elapsed / .53f);
                pose.SetPhysicalWrist(PreferredInteractionHand.Left, start + lift * amount, rotation,
                    HandGripProfile.Paper, 1f);
                yield return null;
            }
            document.Collect();
            page.SetParent(transform, true);
            contact.End();
            contact = null;
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (contact == null) return;
            StopAllCoroutines();
            contact.End();
            contact = null;
            page.SetParent(transform, false);
            page.SetLocalPositionAndRotation(restPosition, restRotation);
        }
    }
}
