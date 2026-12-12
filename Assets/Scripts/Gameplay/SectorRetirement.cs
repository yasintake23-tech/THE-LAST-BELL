using System;
using System.Collections;
using System.Collections.Generic;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.Profiling;

namespace TheLastBell.Gameplay
{
    /// <summary>
    /// Sector lifecycle for the linear story. A completed area is sealed, locked and then
    /// released: the sector roots are destroyed so Unity can free the meshes, materials,
    /// textures and clips those objects were the only owners of, and the released memory is
    /// logged. Only the geometry is touched; player, inventory, save data, objectives and
    /// dialogue stay alive.
    /// </summary>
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
            public float clearance = 1.6f;
            public SecurityAccessDoor securityDoor;
            public DoorInteractable swingDoor;
        }

        private const string Prefix = "TLB.Sector.";
        private static readonly HashSet<string> retired = new HashSet<string>();
        private static SectorRetirement instance;

        [SerializeField] private Sector[] sectors;
        [SerializeField] private Transform actor;
        private float nextCheck;

        public void Configure(Transform player, Sector[] items)
        {
            actor = player;
            sectors = items;
        }

        public static bool IsRetired(string key) =>
            !string.IsNullOrEmpty(key) && retired.Contains(key);

        private static bool Stored(string key) =>
            !string.IsNullOrEmpty(key) && PlayerPrefs.GetInt(Prefix + key, 0) == 1;

        private void Awake()
        {
            instance = this;
            retired.Clear();
            if (sectors == null) return;
            foreach (var sector in sectors)
                if (sector != null && Stored(sector.key)) retired.Add(sector.key);
        }

        private void Start()
        {
            if (actor == null)
            {
                var player = FindFirstObjectByType<FirstPersonController>();
                if (player != null) actor = player.transform;
            }
            if (sectors == null) return;
            // A save that already passed this area must never show it again. The door is put
            // in its locked pose and the interior is released on the next frame, after the
            // other systems have finished their own Start pass.
            foreach (var sector in sectors)
            {
                if (sector == null || !IsRetired(sector.key) || sector.root == null) continue;
                Lock(sector);
                sector.root.SetActive(false);
                StartCoroutine(ReleaseLater(sector));
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Update()
        {
            if (sectors == null || actor == null || Time.time < nextCheck) return;
            nextCheck = Time.time + .4f;
            foreach (var sector in sectors)
            {
                if (sector == null || sector.root == null || IsRetired(sector.key)) continue;
                if (!HattesProgress.Has(sector.completeFlag) || !Crossed(sector)) continue;
                StartCoroutine(Retire(sector));
            }
        }

        /// <summary>True when the player has fully left the area, past the threshold point.</summary>
        private bool Crossed(Sector sector)
        {
            if (sector.threshold == null) return true;
            Vector3 planar = Vector3.ProjectOnPlane(actor.position - sector.threshold.position, Vector3.up);
            if (planar.magnitude <= sector.clearance) return false;
            Vector3 away = Vector3.ProjectOnPlane(sector.exitDirection, Vector3.up);
            return away.sqrMagnitude < .0001f || Vector3.Dot(planar.normalized, away.normalized) > .25f;
        }

        private IEnumerator Retire(Sector sector)
        {
            if (sector == null || sector.root == null || IsRetired(sector.key)) yield break;
            // Mark the key first: no second coroutine and no restore may race this pass.
            retired.Add(sector.key);
            yield return Close(sector);
            if (sector.root == null) yield break;
            PlayerPrefs.SetInt(Prefix + sector.key, 1);
            PlayerPrefs.Save();
            sector.root.SetActive(false);
            yield return ReleaseLater(sector);
            Debug.Log($"[SectorRetirement] '{sector.key}' emekliye ayrıldı.");
        }

        private IEnumerator Close(Sector sector)
        {
            if (sector.securityDoor != null) yield return sector.securityDoor.ClosePermanently();
            else if (sector.swingDoor != null) sector.swingDoor.ClosePermanently();
        }

        private void Lock(Sector sector)
        {
            if (sector.securityDoor != null) sector.securityDoor.LockPermanently();
            if (sector.swingDoor != null) sector.swingDoor.ClosePermanently();
        }

        private IEnumerator ReleaseLater(Sector sector)
        {
            var root = sector.root;
            if (root == null) yield break;
            yield return null;
            yield return Release(root);
            sector.root = null;
        }

        /// <summary>
        /// Destroys the given roots and asks Unity to free every asset they alone referenced.
        /// Nothing is released while the player occupies one of the roots.
        /// </summary>
        public static Coroutine ReleaseSet(GameObject[] roots)
        {
            if (roots == null || roots.Length == 0) return null;
            if (instance == null)
                instance = FindFirstObjectByType<SectorRetirement>(FindObjectsInactive.Include);
            if (instance == null)
            {
                foreach (var root in roots) if (root != null) root.SetActive(false);
                return null;
            }
            return instance.StartCoroutine(instance.ReleaseAll(roots));
        }

        private IEnumerator ReleaseAll(GameObject[] roots)
        {
            var pending = new List<GameObject>();
            var names = new List<string>();
            foreach (var root in roots)
            {
                if (root == null) continue;
                if (actor != null && actor.IsChildOf(root.transform)) yield break;
                pending.Add(root);
                names.Add(root.name);
            }
            if (pending.Count == 0) yield break;
            long before = Profiler.GetTotalAllocatedMemoryLong();
            foreach (var root in pending) root.SetActive(false);
            yield return null;
            foreach (var root in pending) if (root != null) Destroy(root);
            yield return null;
            var unload = Resources.UnloadUnusedAssets();
            while (!unload.isDone) yield return null;
            long after = Profiler.GetTotalAllocatedMemoryLong();
            Debug.Log($"[SectorRetirement] {pending.Count} kök serbest bırakıldı ({string.Join(", ", names)}): " +
                $"{before / 1048576f:F1} MB -> {after / 1048576f:F1} MB ({(after - before) / 1048576f:+#0.0;-#0.0;0} MB).");
        }

        private IEnumerator Release(GameObject root)
        {
            if (root == null) yield break;
            if (actor != null && actor.IsChildOf(root.transform)) yield break;
            string name = root.name;
            long before = Profiler.GetTotalAllocatedMemoryLong();
            root.SetActive(false);
            yield return null;
            Destroy(root);
            yield return null;
            var unload = Resources.UnloadUnusedAssets();
            while (!unload.isDone) yield return null;
            long after = Profiler.GetTotalAllocatedMemoryLong();
            Debug.Log($"[SectorRetirement] '{name}' serbest bırakıldı: " +
                $"{before / 1048576f:F1} MB -> {after / 1048576f:F1} MB ({(after - before) / 1048576f:+#0.0;-#0.0;0} MB).");
        }

        /// <summary>New Game must forget every retirement so the story can be replayed.</summary>
        public static void ForgetAll()
        {
            var manager = instance != null
                ? instance
                : FindFirstObjectByType<SectorRetirement>(FindObjectsInactive.Include);
            retired.Clear();
            if (manager?.sectors == null) return;
            foreach (var sector in manager.sectors)
                if (sector != null && !string.IsNullOrEmpty(sector.key))
                    PlayerPrefs.DeleteKey(Prefix + sector.key);
            PlayerPrefs.Save();
        }
    }
}
