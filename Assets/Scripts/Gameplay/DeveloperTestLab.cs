using System.Collections.Generic;
using System.Linq;
using TheLastBell.Cinematics;
using TheLastBell.Player;
using TheLastBell.Interaction;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    // A remote, session-only arena in the existing gameplay scene. Actual story interactions
    // remain in their original sectors, reachable through the developer destination menu.
    public sealed class DeveloperTestLab : MonoBehaviour
    {
        public static DeveloperTestLab Instance { get; private set; }
        private static readonly Vector3 Origin = new(1000f, 0f, 1000f);
        private FirstPersonController player;
        private Material floorMaterial, wallMaterial, stripeMaterial;
        private readonly List<GameObject> spawned = new();
        private readonly List<MeshFilter> catalog = new();
        private TifasCrawl robotSource, robot;
        private Vector3 robotFloor, robotHeading;
        private bool crawl, follow;
        private float clock;
        private int selected;
        private string message = "HİLE menüsünden test seç.";
        private const int SpawnLimit = 32;
        public static void Install(FirstPersonController actor)
        {
            if (!DeveloperTestSession.LabMode || actor == null || Instance != null) return;
            var lab = new GameObject("Developer_Test_Lab").AddComponent<DeveloperTestLab>();
            Instance = lab;
            lab.player = actor;
            lab.Build();
            lab.Enter();
        }

        private void Build()
        {
            // Collect actual scene models before making the arena; unique meshes avoid repeated props.
            catalog.AddRange(FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(x => x.sharedMesh != null && x.GetComponent<MeshRenderer>() != null &&
                    !x.transform.IsChildOf(player.transform))
                .GroupBy(x => x.sharedMesh).Select(g => g.First())
                .OrderBy(x => x.name));
            robotSource = FindObjectsByType<TifasCrawl>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(x => x.IsConfigured);

            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            floorMaterial = new Material(shader) { color = new Color(.23f,.27f,.29f) };
            wallMaterial = new Material(shader) { color = new Color(.48f,.52f,.55f) };
            stripeMaterial = new Material(shader) { color = new Color(.85f,.62f,.16f) };
            Block("Arena floor 80x60", new(0,-.25f,0), new(80,.5f,60), floorMaterial);
            Block("North wall", new(0,2.5f,30), new(80,5,.4f), wallMaterial);
            Block("South wall", new(0,2.5f,-30), new(80,5,.4f), wallMaterial);
            Block("East wall", new(40,2.5f,0), new(.4f,5,60), wallMaterial);
            Block("West wall", new(-40,2.5f,0), new(.4f,5,60), wallMaterial);
            // Open center for motion capture and a long obstacle lane on either side.
            for (int i = 0; i < 5; i++)
            {
                Block("West obstacle "+i, new(-25,1f,-20+i*10), new(8,2,.45f), wallMaterial);
                Block("East obstacle "+i, new(25,1f,-20+i*10), new(8,2,.45f), wallMaterial);
            }
            for (int i = -3; i <= 3; i++)
                Block("Lane marking", new(i*10,.008f,0), new(.08f,.016f,56), stripeMaterial);
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    var lamp = new GameObject("Lab overhead light").AddComponent<Light>();
                    lamp.transform.SetParent(transform);
                    lamp.transform.position = Origin + new Vector3(x*25,8,z*19);
                    lamp.transform.rotation = Quaternion.Euler(90,0,0);
                    lamp.type = LightType.Spot;
                    lamp.spotAngle = 135;
                    lamp.range = 35;
                    lamp.intensity = 3f;
                    lamp.shadows = LightShadows.None;
                }
        }

        private void Block(string title, Vector3 center, Vector3 size, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = title;
            obj.transform.SetParent(transform);
            obj.transform.position = Origin + center;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = material;
        }

        private bool InArena()
        {
            if (player == null) return false;
            Vector3 p = player.transform.position - Origin;
            return Mathf.Abs(p.x) < 40 && Mathf.Abs(p.z) < 30 && Mathf.Abs(p.y) < 10;
        }

        public void Enter()
        {
            if (player == null) return;
            DeveloperTestSession.Begin();
            if (!InArena())
            {
                player.RelocateForDeveloper(Origin + new Vector3(0,.03f,-18), Quaternion.identity);
                player.SetCrouch(false);
                player.GetComponent<CameraModeController>()?.SetCameraMode(CameraViewMode.FirstPerson);
                Physics.SyncTransforms();
            }
            if (ChapterObjectiveManager.Instance != null)
            {
                ChapterObjectiveManager.Instance.PrepareForDeveloper(ChapterObjectiveState.ChapterMilestoneComplete);
                ChapterObjectiveManager.Instance.SetFinaleObjective("TEST LAB — HİLE / ANİM. menülerini kullan.");
            }
        }

        public string Select(int delta)
        {
            if (catalog.Count == 0) return "Model bulunamadı.";
            selected = (selected + delta + catalog.Count) % catalog.Count;
            return message = $"Model {selected+1}/{catalog.Count}: {catalog[selected].name} (görsel kopya)";
        }

        private Vector3 SpawnPosition(float distance)
        {
            Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
            Vector3 p = player.transform.position + forward * distance;
            return Origin + new Vector3(Mathf.Clamp(p.x-Origin.x,-36,36),.04f,Mathf.Clamp(p.z-Origin.z,-26,26));
        }

        public void SpawnSelected()
        {
            if (catalog.Count == 0) return;
            var source = catalog[selected];
            if (source == null) { message = "Model artık mevcut değil."; return; }
            SpawnVisual(source.transform, source.name);
        }

        public void SpawnNamed(string key)
        {
            Component source = key == "Festek" ? FindFirstObjectByType<FestekItem>(FindObjectsInactive.Include) :
                key == "Flashlight" ? (Component)FindFirstObjectByType<FlashlightPhysicalItem>(FindObjectsInactive.Include) :
                FindFirstObjectByType<HattesTerminal>(FindObjectsInactive.Include);
            if (source == null) { message = "Model bulunamadı: "+key; return; }
            SpawnVisual(source.transform, key);
        }

        // Copy only visual components. Never duplicate story scripts, singleton objects or inventory state.
        private void SpawnVisual(Transform source, string title)
        {
            if (spawned.Count >= SpawnLimit) { message = "Sınır: 32. Önce arenayı temizle."; return; }
            var root = new GameObject("Lab visual: "+title);
            root.transform.SetParent(transform);
            root.transform.position = SpawnPosition(3f);
            var meshes = source.GetComponentsInChildren<MeshFilter>(true);
            foreach (var item in meshes.Take(120))
            {
                var renderer = item.GetComponent<MeshRenderer>();
                if (renderer == null || item.sharedMesh == null) continue;
                var part = new GameObject(item.name);
                part.transform.SetParent(root.transform,false);
                part.transform.localPosition = Quaternion.Inverse(source.rotation) * (item.transform.position-source.position);
                part.transform.localRotation = Quaternion.Inverse(source.rotation)*item.transform.rotation;
                part.transform.localScale = item.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = item.sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            }
            var renderers = root.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) { Destroy(root); message = "Statik mesh bulunamadı."; return; }
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            root.transform.position += Vector3.up*(Origin.y+.04f-bounds.min.y);
            spawned.Add(root);
            message = title+" oluşturuldu (görsel kopya).";
        }

        public void SpawnRobot(bool animate, bool chase)
        {
            if (robotSource == null) { message = "Tıfas rig bulunamadı."; return; }
            if (robot != null) { robot.gameObject.SetActive(false); Destroy(robot.gameObject); }
            // The configured source is a self-contained rig + audio emitter, not the chase director.
            var staging = new GameObject("Inactive rig staging");
            staging.SetActive(false);
            var copy = Instantiate(robotSource.gameObject, staging.transform);
            copy.SetActive(false);
            copy.transform.SetParent(transform,false);
            copy.transform.localScale = robotSource.transform.lossyScale;
            Destroy(staging);
            robot = copy.GetComponent<TifasCrawl>();
            robotFloor = SpawnPosition(7f);
            robotHeading = Vector3.ProjectOnPlane(player.transform.position-robotFloor,Vector3.up).normalized;
            if (robotHeading.sqrMagnitude < .5f) robotHeading = Vector3.back;
            copy.transform.SetPositionAndRotation(robotFloor,Quaternion.LookRotation(robotHeading));
            copy.SetActive(true);
            robot.ResetStride();
            clock = 0f;
            crawl = animate;
            follow = chase;
            message = chase ? "Tıfas takip önizlemesi (hasar yok)." : animate ? "Tıfas sürünme animasyonu." : "Tıfas dik poz.";
        }

        private void LateUpdate()
        {
            if (!InArena() || robot == null || Time.timeScale <= 0f) return;
            clock += Time.deltaTime;
            if (follow)
            {
                Vector3 delta = Vector3.ProjectOnPlane(player.transform.position-robotFloor,Vector3.up);
                if (delta.sqrMagnitude > .1f) robotHeading = delta.normalized;
                if (delta.magnitude > 2.1f)
                {
                    Vector3 next = robotFloor + robotHeading*Time.deltaTime*2.1f;
                    if (!Physics.SphereCast(robotFloor+Vector3.up*.6f,.4f,robotHeading,out _,.65f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                        robotFloor = next;
                }
            }
            if (crawl) robot.Pose(robotFloor,robotHeading,clock,0f,1f);
            else robot.Perform(robotFloor,robotHeading,0f,0f,0f,0f,0f,null,null,0f);
        }

        public void Clear()
        {
            foreach (var obj in spawned) if (obj != null) { obj.SetActive(false); Destroy(obj); }
            spawned.Clear();
            if (robot != null) { robot.gameObject.SetActive(false); Destroy(robot.gameObject); }
            robot = null;
            message = "Arena temizlendi.";
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (floorMaterial != null) Destroy(floorMaterial);
            if (wallMaterial != null) Destroy(wallMaterial);
            if (stripeMaterial != null) Destroy(stripeMaterial);
        }

        private void OnGUI()
        {
            if (!InArena() || DeveloperCaptureCamera.Active || Time.timeScale <= 0f) return;
            GUI.Label(new Rect(Screen.width*.30f,Screen.height*.025f,Screen.width*.40f,Screen.height*.07f),
                "TEST LAB | "+message);
        }
    }
}
