using System.Collections;
using TheLastBell.Gameplay;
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
        [SerializeField] private GameObject followingSector;
        public void ConfigureFollowingSector(GameObject sector) => followingSector = sector;
        private bool authorized;
        private Vector3 closedPosition;

        private void Awake()
        {
            if (leaf != null) closedPosition = leaf.localPosition;
        }

        internal void SetOpenForDeveloper(bool open)
        {
            if (!DeveloperTestSession.Active || narrativeLocked || leaf == null) return;
            StopAllCoroutines();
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
            if (!administration || !HattesProgress.Has(HattesProgress.Administration)) return;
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

        public bool Accepts(FestekItem item) => item != null && GrantsAccess(item.SecurityLevel, requiredLevel, narrativeLocked || (administration && !HattesProgress.Has(HattesProgress.Started)));

        public void Authorize(FestekItem item)
        {
            if (authorized || !Accepts(item)) return;
            authorized = true;
            if (followingSector != null) followingSector.SetActive(true);
            StartCoroutine(Open());
        }

        private void OnEnable()
        {
            if (authorized && !IsOpen) StartCoroutine(Open());
        }

        private IEnumerator Open()
        {
            if (indicator != null)
            {
                var values = new MaterialPropertyBlock();
                var green = new Color(0.15f, 0.82f, 0.45f);
                indicator.GetPropertyBlock(values);
                values.SetColor("_Color", green);
                values.SetColor("_EmissionColor", green);
                indicator.SetPropertyBlock(values);
            }
            if (motor != null && unlock != null) motor.PlayOneShot(unlock, 0.72f);
            yield return new WaitForSeconds(0.27f);
            if (motor != null && travel != null) motor.PlayOneShot(travel, 0.63f);
            Vector3 closed = leaf.localPosition;
            for (float t = 0f; t < 1.30f; t += Time.deltaTime)
            {
                leaf.localPosition = Vector3.Lerp(closed, openPosition.localPosition, Mathf.SmoothStep(0f, 1f, t / 1.30f));
                yield return null;
            }
            leaf.localPosition = openPosition.localPosition;
            IsOpen = true;
            if (administration) HattesProgress.Commit(HattesProgress.Administration);
        }
    }
}
