using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using UnityEngine;

namespace TheLastBell.Interaction
{
    public sealed class SecurityAccessDoor : MonoBehaviour
    {
        [SerializeField, Min(0)] private int requiredLevel = 1;
        [SerializeField] private bool narrativeLocked;
        [SerializeField] private Transform leaf;
        [SerializeField] private Transform openPosition;
        [SerializeField] private Renderer indicator;
        [SerializeField] private AudioSource motor;
        [SerializeField] private AudioClip unlock;
        [SerializeField] private AudioClip travel;
        [SerializeField] private AudioClip retirementTravel, retirementLatch;
        public void ConfigureRetirementAudio(AudioClip closing, AudioClip latch)
        {
            retirementTravel = closing;
            retirementLatch = latch;
        }
        [SerializeField] private GameObject followingSector;
        [SerializeField] private FestekSocketInteractable authorizationSocket;
        public void ConfigureAuthorizationSocket(FestekSocketInteractable socket) => authorizationSocket = socket;
        public void ConfigureFollowingSector(GameObject sector) => followingSector = sector;
        [SerializeField] private bool storyControlled;
        [SerializeField] private Transform secondLeaf, secondStop;
        [SerializeField] private float travelSeconds = 1.30f;
        private Vector3 secondClosed;
        private bool authorized;
        private bool permanentlyLocked;
        public bool PermanentlyLocked => permanentlyLocked;
        private Vector3 closedPosition;
        private bool leafInitialized;
        private InteractionFocus doorFocus;

        private void Awake() => InitializeLeaf();

        private void InitializeLeaf()
        {
            if (leafInitialized || leaf == null) return;
            closedPosition = leaf.localPosition;
            if (secondLeaf != null) secondClosed = secondLeaf.localPosition;
            leafInitialized = true;
        }

        internal void SetOpenForDeveloper(bool open)
        {
            if (!DeveloperTestSession.Active || narrativeLocked || permanentlyLocked || leaf == null) return;
            InitializeLeaf();
            StopAllCoroutines();
            ReleaseDoorFrame();
            authorized = IsOpen = open;
            leaf.localPosition = open ? openPosition.localPosition : closedPosition;
            if (followingSector != null) followingSector.SetActive(open);
            if (administration) HattesProgress.SetForTest(HattesProgress.Administration, open);
        }

        [SerializeField] private bool administration;
        public bool IsAdministration => administration;
        public void ConfigureAdministration() => administration = true;
        private void Start()
        {
            if (permanentlyLocked || !administration || !HattesProgress.Has(HattesProgress.Administration)) return;
            authorized = true;
            leaf.localPosition = openPosition.localPosition;
            IsOpen = true;
        }

        public bool NarrativeLocked => narrativeLocked;
        public bool Authorized => authorized;
        public bool IsOpen { get; private set; }
        public int RequiredLevel => requiredLevel;

        public void Configure(int level, bool storyLock, Transform movingLeaf, Transform destination,
            Renderer lamp, AudioSource speaker, AudioClip bolt, AudioClip motion)
        {
            requiredLevel = level;
            narrativeLocked = storyLock;
            leaf = movingLeaf;
            openPosition = destination;
            indicator = lamp;
            motor = speaker;
            unlock = bolt;
            travel = motion;
        }

        public static bool GrantsAccess(int itemLevel, int required, bool storyLock) =>
            !storyLock && itemLevel >= required;

        public bool Accepts(FestekItem item) => !permanentlyLocked && item != null && GrantsAccess(item.SecurityLevel, requiredLevel, narrativeLocked || (administration && !HattesProgress.Has(HattesProgress.Started)));

        public void Authorize(FestekItem item)
        {
            if (authorized || permanentlyLocked || !Accepts(item)) return;
            authorized = true;
            if (followingSector != null) followingSector.SetActive(true);
            StartCoroutine(Open());
        }

        public void ConfigureStoryDrive(AudioSource speaker, AudioClip bolt, AudioClip motion, float seconds,
            Transform pairedLeaf = null, Transform pairedStop = null)
        {
            storyControlled = true;
            motor = speaker; unlock = bolt; travel = motion; travelSeconds = seconds;
            secondLeaf = pairedLeaf; secondStop = pairedStop;
        }

        internal void SignalStoryPreparation(AudioClip relay)
        {
            if (!storyControlled || authorized || motor == null || relay == null) return;
            motor.PlayOneShot(relay, .5f);
            if (indicator == null) return;
            var glow = new MaterialPropertyBlock();
            indicator.GetPropertyBlock(glow);
            glow.SetColor("_EmissionColor", new Color(.62f,.23f,.032f));
            indicator.SetPropertyBlock(glow);
        }

        internal void OpenFromStory()
        {
            if (!storyControlled || authorized || permanentlyLocked || !isActiveAndEnabled) return;
            authorized = true;
            if (followingSector != null) followingSector.SetActive(true);
            StartCoroutine(Open());
        }

        internal void RestoreStoryDoor(bool open)
        {
            if (!storyControlled || permanentlyLocked) return;
            InitializeLeaf();
            StopAllCoroutines();
            authorized = IsOpen = open;
            leaf.localPosition = open ? openPosition.localPosition : closedPosition;
            if (secondLeaf != null) secondLeaf.localPosition = open ? secondStop.localPosition : secondClosed;
            if (open) ApplyOpenIndicator();
            else if (indicator != null) indicator.SetPropertyBlock(null);
            if (followingSector != null) followingSector.SetActive(open);
        }

        public IEnumerator CloseForMetro()
        {
            if (!storyControlled || permanentlyLocked || leaf == null) yield break;
            InitializeLeaf();
            StopAllCoroutines();
            ReleaseDoorFrame();
            if (motor != null && travel != null) motor.PlayOneShot(travel,.5f);
            Vector3 start = leaf.localPosition;
            Vector3 pairedStart = secondLeaf != null ? secondLeaf.localPosition : Vector3.zero;
            float duration = Mathf.Max(.4f,travelSeconds);
            for (float t=0f;t<duration;t+=Time.deltaTime)
            {
                float blend = Mathf.SmoothStep(0f,1f,t/duration);
                leaf.localPosition = Vector3.Lerp(start,closedPosition,blend);
                if (secondLeaf != null) secondLeaf.localPosition = Vector3.Lerp(pairedStart,secondClosed,blend);
                yield return null;
            }
            leaf.localPosition = closedPosition;
            if (secondLeaf != null) secondLeaf.localPosition = secondClosed;
            IsOpen = false;
            if (indicator != null) indicator.SetPropertyBlock(null);
        }

        private void OnEnable()
        {
            if (permanentlyLocked) return;
            if (authorized && !IsOpen) StartCoroutine(Open());
        }

        /// <summary>
        /// Closes the leaf on its authored travel and locks the door for the rest of the run.
        /// The sector lifecycle uses this when a completed area is retired.
        /// </summary>
        public void LockPermanently()
        {
            permanentlyLocked = true;
            narrativeLocked = true;
            authorized = false;
            if (authorizationSocket != null) authorizationSocket.SetInsertionEnabled(false);
        }

        public void RestorePermanentClosure()
        {
            LockPermanently();
            StopAllCoroutines();
            ReleaseDoorFrame();
            InitializeLeaf();
            if (leaf != null) leaf.localPosition = closedPosition;
            if (secondLeaf != null) secondLeaf.localPosition = secondClosed;
            IsOpen = false;
            if (indicator != null) indicator.SetPropertyBlock(null);
        }

        public IEnumerator ClosePermanently(System.Func<bool> clearance = null)
        {
            if (leaf == null || permanentlyLocked) yield break;
            InitializeLeaf();
            StopAllCoroutines();
            ReleaseDoorFrame();
            AudioClip closure = retirementTravel != null ? retirementTravel : travel;
            if (motor != null && closure != null) motor.PlayOneShot(closure, .5f);
            Vector3 start = leaf.localPosition;
            Vector3 pairedStart = secondLeaf != null ? secondLeaf.localPosition : Vector3.zero;
            float duration = Mathf.Max(.4f, travelSeconds);
            bool reopening = false;
            for (float t = 0f; t < duration;)
            {
                if (!reopening && clearance != null && !clearance())
                {
                    reopening = true;
                    if (motor != null)
                    {
                        motor.Stop();
                        if (travel != null && t > 0f) motor.PlayOneShot(travel, .36f);
                    }
                }
                t = Mathf.Clamp(t + (reopening ? -Time.deltaTime : Time.deltaTime), 0f, duration);
                float blend = Mathf.SmoothStep(0f, 1f, t / duration);
                leaf.localPosition = Vector3.Lerp(start, closedPosition, blend);
                if (secondLeaf != null) secondLeaf.localPosition = Vector3.Lerp(pairedStart, secondClosed, blend);
                if (reopening && t <= 0f)
                {
                    // A player who turns back must be able to cross again before the latch commits.
                    if (!IsOpen && isActiveAndEnabled) StartCoroutine(Open());
                    yield break;
                }
                if (t >= duration) break;
                yield return null;
            }
            LockPermanently();
            leaf.localPosition = closedPosition;
            if (secondLeaf != null) secondLeaf.localPosition = secondClosed;
            IsOpen = false;
            if (indicator != null) indicator.SetPropertyBlock(null);
            AudioClip bolt = retirementLatch != null ? retirementLatch : unlock;
            if (motor != null && bolt != null) motor.PlayOneShot(bolt, .58f);
        }

        private void ApplyOpenIndicator()
        {
            if (indicator == null) return;
            var values = new MaterialPropertyBlock();
            var green = new Color(.15f,.82f,.45f);
            indicator.GetPropertyBlock(values);
            values.SetColor("_Color", green);
            values.SetColor("_EmissionColor", green);
            indicator.SetPropertyBlock(values);
        }

        private IEnumerator Open()
        {
            ApplyOpenIndicator();
            if (motor != null && unlock != null) motor.PlayOneShot(unlock, 0.72f);
            yield return new WaitForSeconds(0.27f);
            if (Application.isPlaying && !storyControlled)
            {
                var player = FindAnyObjectByType<FirstPersonController>();
                var activeFocus = player != null ? player.GetComponent<InteractionFocus>() : null;
                // The socket keeps its existing shot through the Feştek hand-back.
                for (float wait = 0; activeFocus?.IsFocused == true && wait < 2f; wait += Time.deltaTime)
                    yield return null;
                if (player != null && Vector3.Distance(player.transform.position, transform.position) < 4.2f)
                    doorFocus = InteractionFocus.BeginDoor(player.gameObject, transform, this);
            }
            if (motor != null && travel != null) motor.PlayOneShot(travel, 0.63f);
            Vector3 closed = leaf.localPosition;
            Vector3 secondStart = secondLeaf != null ? secondLeaf.localPosition : Vector3.zero;
            for (float t = 0f; t < travelSeconds; t += Time.deltaTime)
            {
                float fraction = t / travelSeconds;
                leaf.localPosition = Vector3.Lerp(closed, openPosition.localPosition, Mathf.SmoothStep(0f, 1f, fraction));
                if (secondLeaf != null)
                    secondLeaf.localPosition = Vector3.Lerp(secondStart, secondStop.localPosition,
                        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, 1f, fraction)));
                yield return null;
            }
            leaf.localPosition = openPosition.localPosition;
            if (secondLeaf != null) secondLeaf.localPosition = secondStop.localPosition;
            IsOpen = true;
            ReleaseDoorFrame();
            if (administration) HattesProgress.Commit(HattesProgress.Administration);
        }
        private void OnDisable() => ReleaseDoorFrame();

        private void ReleaseDoorFrame()
        {
            if (doorFocus != null && doorFocus.IsOwnedBy(this)) doorFocus.End();
            doorFocus = null;
        }
    }
}
