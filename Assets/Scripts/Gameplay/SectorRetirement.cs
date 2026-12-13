using System;
using System.Collections;
using System.Collections.Generic;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.Profiling;

namespace TheLastBell.Gameplay
{
    [DefaultExecutionOrder(120)]
    public sealed class SectorRetirement : MonoBehaviour
    {
        [Serializable]
        public sealed class Sector
        {
            public string key;
            public GameObject root;
            public string completeFlag;
            public Transform threshold;
            public Vector3 exitDirection = Vector3.back;
            public float clearance = .25f;
            [NonSerialized] public string diagnostic;
            public SecurityAccessDoor securityDoor;
            public DoorInteractable swingDoor;
            public Light remainingGuide;
        }

        private const string Prefix = "TLB.Sector.";
        private static readonly HashSet<string> retired = new HashSet<string>();
        private readonly HashSet<string> closing = new HashSet<string>();
        private static SectorRetirement instance;
        public static bool HasRetiredWorld { get; private set; }
        private static bool TestWorld => DeveloperTestSession.Active || DeveloperTestSession.LabMode;
        [SerializeField] private Sector[] sectors;
        [SerializeField] private Transform actor;
        private CharacterController capsule;
        private PlayerInteractor interactor;
        private PlayerInventory inventory;
        private bool testSessionLogged;
        private float nextCheck;
        private bool releasing;
        private bool backgrounded;

        private void OnApplicationPause(bool paused) => backgrounded = paused;

        // Native allocator totals are not the same as Android process RAM.
        // Sample PSS only at retirement boundaries, never every frame.
        private static long AndroidPssKiB()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var debug = new AndroidJavaClass("android.os.Debug"))
                    return debug.CallStatic<long>("getPss");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SectorRetirement] Android PSS unavailable: " + e.Message);
            }
#endif
            return -1;
        }

        private static string MemorySample()
        {
            long allocated = Profiler.GetTotalAllocatedMemoryLong();
            long reserved = Profiler.GetTotalReservedMemoryLong();
            long managed = Profiler.GetMonoUsedSizeLong();
            long pss = AndroidPssKiB();
            return $"allocatedBytes={allocated}, reservedBytes={reserved}, managedBytes={managed}, androidPssKiB={(pss >= 0 ? pss.ToString() : "unavailable")}";
        }

        public void Configure(Transform player, Sector[] items) { actor = player; sectors = items; }
        public static bool IsRetired(string key) => !TestWorld && !string.IsNullOrEmpty(key) && retired.Contains(key);
        public static void MarkRetiredWorld() { if (!TestWorld) HasRetiredWorld = true; }
        private static bool Stored(string key) => !string.IsNullOrEmpty(key) && PlayerPrefs.GetInt(Prefix + key, 0) == 1;

        private void Awake()
        {
            instance = this;
            retired.Clear();
            HasRetiredWorld = false;
        }

        private void Start()
        {
            if (actor == null)
            {
                var player = FindFirstObjectByType<FirstPersonController>();
                if (player != null) actor = player.transform;
            }
            if (actor != null)
            {
                capsule = actor.GetComponent<CharacterController>();
                interactor = actor.GetComponent<PlayerInteractor>();
                inventory = actor.GetComponent<PlayerInventory>();
            }
            Debug.Log($"[SectorRetirement] active={isActiveAndEnabled}, actor={actor != null}, sectors={sectors?.Length ?? 0}");
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            retired.Clear();
            HasRetiredWorld = false;
        }

        private void Update()
        {
            if (sectors == null || actor == null || backgrounded || Time.timeScale <= 0f || Time.time < nextCheck) return;
            nextCheck = Time.time + .25f;
            if (TestWorld)
            {
                if (!testSessionLogged) Debug.Log("[SectorRetirement] Destruction suspended in isolated developer session.");
                testSessionLogged = true;
                return;
            }
            testSessionLogged = false;
            foreach (var sector in sectors)
            {
                if (sector == null || sector.root == null || IsRetired(sector.key) || closing.Contains(sector.key)) continue;
                if (!HattesProgress.Has(sector.completeFlag))
                {
                    Report(sector, $"waiting for {sector.completeFlag}");
                    continue;
                }
                if (sector.key == "Administration" && (!HattesProgress.Has(ClassroomRoute.Torch) ||
                    inventory == null || inventory.IsTransferring || !inventory.HasAvailableHattesDevice))
                {
                    Report(sector, "waiting for recovered flashlight and available Feştek");
                    continue;
                }
                if (!Crossed(sector))
                {
                    Report(sector, "waiting for the player capsule to clear the reception side");
                    continue;
                }
                string blocked = ReleaseBlock(sector.root);
                if (blocked != null)
                {
                    Report(sector, blocked);
                    continue;
                }
                Report(sector, "eligible; closing and locking");
                closing.Add(sector.key);
                StartCoroutine(Retire(sector, Stored(sector.key)));
            }
        }

        private static void Report(Sector sector, string reason)
        {
            if (sector.diagnostic == reason) return;
            sector.diagnostic = reason;
            Debug.Log($"[SectorRetirement] {sector.key}: {reason}");
        }

        private bool Crossed(Sector sector)
        {
            if (actor == null || sector.threshold == null) return false;
            Vector3 away = Vector3.ProjectOnPlane(sector.exitDirection, Vector3.up);
            if (away.sqrMagnitude < .0001f) return false;
            Vector3 center = capsule != null ? capsule.transform.TransformPoint(capsule.center) : actor.position;
            float radius = capsule != null ? capsule.radius * Mathf.Max(Mathf.Abs(capsule.transform.lossyScale.x), Mathf.Abs(capsule.transform.lossyScale.z)) : .4f;
            return Vector3.Dot(center - sector.threshold.position, away.normalized) > sector.clearance + radius;
        }

        // The CharacterController is not parented to its current room.
        private bool Occupies(GameObject root)
        {
            if (root == null || actor == null) return true;
            if (actor.IsChildOf(root.transform)) return true;
            Bounds player = capsule != null && capsule.enabled ? capsule.bounds : new Bounds(actor.position + Vector3.up*.9f, new Vector3(.8f,1.8f,.8f));
            foreach (var collider in root.GetComponentsInChildren<Collider>())
            {
                if (!collider.enabled || collider.isTrigger || !collider.bounds.Intersects(player)) continue;
                // Use the individual solid collider only after the exit-plane test.
                // A combined box over two wings can cover otherwise safe reception floor.
                return true;
            }
            Vector3 feet = new Vector3(player.center.x, player.min.y + .15f, player.center.z);
            if (Physics.Raycast(feet, Vector3.down, out var ground, .5f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && ground.collider.transform.IsChildOf(root.transform)) return true;
            return false;
        }

        private string ReleaseBlock(GameObject root)
        {
            if (root == null || actor == null || transform.IsChildOf(root.transform)) return "invalid or lifecycle owner";
            if (Occupies(root)) return "capsule or supporting floor belongs to this sector";
            if (root.GetComponentInChildren<FirstPersonController>(true) != null ||
                root.GetComponentInChildren<PlayerInventory>(true) != null ||
                root.GetComponentInChildren<FestekItem>(true) != null ||
                root.GetComponentInChildren<FlashlightPhysicalItem>(true) != null ||
                root.GetComponentInChildren<ChapterDialogue>(true) != null ||
                root.GetComponentInChildren<ChapterObjectiveManager>(true) != null ||
                root.GetComponentInChildren<MetroJourney>(true) != null ||
                root.GetComponentInChildren<MetroTunnel>(true) != null ||
                root.GetComponentInChildren<MetroExpansion>(true) != null)
                return "contains a shared gameplay owner or carried item";
            return null;
        }

        private IEnumerator Retire(Sector sector, bool restore)
        {
            try
            {
                if (TestWorld || sector.root == null || !Crossed(sector) || ReleaseBlock(sector.root) != null) yield break;
                // A permanent lock already makes the previous world unsuitable for a
                // developer jump. Route test requests through scene reconstruction now.
                MarkRetiredWorld();
                if (sector.securityDoor != null)
                {
                    if (restore) sector.securityDoor.RestorePermanentClosure();
                    else yield return sector.securityDoor.ClosePermanently(() => !TestWorld && Crossed(sector));
                }
                else if (sector.swingDoor != null)
                {
                    if (restore) sector.swingDoor.ClosePermanently();
                    else yield return sector.swingDoor.CloseForRetirement(interactor, () => !TestWorld && Crossed(sector));
                }
                if ((sector.securityDoor != null && !sector.securityDoor.PermanentlyLocked) ||
                    (sector.swingDoor != null && !sector.swingDoor.IsPermanentlyLocked))
                {
                    Report(sector, "player returned to the doorway; waiting for another clear exit");
                    yield break;
                }
                while (!TestWorld && sector.root != null && (!Crossed(sector) || Occupies(sector.root))) yield return null;
                if (TestWorld || sector.root == null || ReleaseBlock(sector.root) != null) yield break;
                if (sector.securityDoor != null && sector.securityDoor.IsOpen) yield break;
                if (sector.swingDoor != null && sector.swingDoor.IsOpen) yield break;
                if (sector.remainingGuide != null) sector.remainingGuide.enabled = false;
                Report(sector, "locked; waiting for asset release");
                yield return ReleaseAll(new[] { sector.root });
                if (sector.root != null) yield break;
                sector.root = null;
                retired.Add(sector.key);
                PlayerPrefs.SetInt(Prefix + sector.key, 1);
                PlayerPrefs.Save();
                Report(sector, "retired");
            }
            finally { closing.Remove(sector.key); }
        }

        public static Coroutine ReleaseSet(GameObject[] roots)
        {
            if (TestWorld || roots == null || roots.Length == 0) return null;
            if (instance == null) instance = FindFirstObjectByType<SectorRetirement>(FindObjectsInactive.Include);
            if (instance == null || !instance.isActiveAndEnabled)
            {
                Debug.LogWarning("[SectorRetirement] Cannot release requested roots: lifecycle not active.");
                return null;
            }
            return instance.StartCoroutine(instance.ReleaseAll(roots));
        }

        private IEnumerator ReleaseAll(GameObject[] roots)
        {
            while ((releasing || backgrounded || Time.timeScale <= 0f) && !TestWorld) yield return null;
            if (TestWorld) yield break;
            releasing = true;
            try
            {
                var pending = new List<GameObject>();
                var names = new List<string>();
                foreach (var root in roots)
                {
                    string block = ReleaseBlock(root);
                    if (block != null)
                    {
                        if (root != null) Debug.Log($"[SectorRetirement] release blocked for {root.name}: {block}");
                        continue;
                    }
                    if (!pending.Contains(root)) pending.Add(root);
                }
                // If both a parent and child were authored in the list, release
                // the owner once. The parent already passed the safety checks.
                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    var root = pending[i];
                    if (pending.Exists(other => other != root && root.transform.IsChildOf(other.transform)))
                        pending.RemoveAt(i);
                    else names.Add(root.name);
                }
                if (pending.Count == 0) yield break;
                long before = Profiler.GetTotalAllocatedMemoryLong();
                string beforeSample = MemorySample();
                MarkRetiredWorld();
                foreach (var root in pending) if (root != null) { root.SetActive(false); Destroy(root); }
                yield return null;
                Debug.Log($"[SectorRetirement] Destroyed {pending.Count} roots; awaiting unused assets.");
                var unload = Resources.UnloadUnusedAssets();
                while (!unload.isDone) yield return null;
                long after = Profiler.GetTotalAllocatedMemoryLong();
                string afterSample = MemorySample();
                Debug.Log($"[SectorRetirement] {pending.Count} roots ({string.Join(", ", names)}): allocated memory {before / 1048576f:F1} MB -> {after / 1048576f:F1} MB. Shared assets may remain.");
                Debug.Log($"[SectorRetirement] memory BEFORE [{beforeSample}] AFTER [{afterSample}]. Allocator totals and process PSS are separate measurements.");
            }
            finally { releasing = false; }
        }

        public static void ForgetAll()
        {
            retired.Clear();
            HasRetiredWorld = false;
            PlayerPrefs.DeleteKey(Prefix + "Administration");
            PlayerPrefs.DeleteKey(Prefix + "Classrooms");
            if (instance != null && instance.sectors != null)
                foreach (var sector in instance.sectors)
                    if (sector != null && !string.IsNullOrEmpty(sector.key)) PlayerPrefs.DeleteKey(Prefix + sector.key);
            PlayerPrefs.Save();
        }
    }
}
