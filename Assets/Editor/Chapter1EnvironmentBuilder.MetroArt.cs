using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string MetroArtPath = "Assets/Environment/External/Metro/";
        private const string TeachingAndMaintenanceArt = "Assets/Environment/External/TeachingAndMaintenance/";
        private const string MetroTrainName = "Station_Transit_Train";

        [Serializable]
        private sealed class MetroCatalog
        {
            public MetroModel[] models;
        }

        [Serializable]
        private sealed class MetroModel
        {
            public string id;
            public float span;
            public MetroSurface[] materials;
        }

        [Serializable]
        private sealed class MetroSurface
        {
            public string slot, name, albedo, normal, packed, emissionMap, alpha;
            public float[] color, emission;
            public float metallic, smoothness, cutoff;
        }

        private sealed class TransitArt
        {
            private readonly string artPath;
            private readonly string materialPrefix;
            private readonly Dictionary<string, MetroModel> models;
            private readonly Dictionary<string, Dictionary<string, Material>> finishes = new();

            public TransitArt(string artPath = MetroArtPath, string materialPrefix = "Metro_")
            {
                this.artPath = artPath;
                this.materialPrefix = materialPrefix;
                var catalog = AssetDatabase.LoadAssetAtPath<TextAsset>(artPath + "Catalog.json");
                if (catalog == null) throw new InvalidOperationException("Model catalog is missing: " + artPath);
                models = JsonUtility.FromJson<MetroCatalog>(catalog.text).models.ToDictionary(model => model.id);
            }

            public Material Surface(string id, string materialName, Vector2 tiling, Color tint)
            {
                var material = CreateSimpleStandardMat("Metro_" + materialName, tint, 0f, .25f);
                string path = MetroArtPath + "Surfaces/" + id + "/";
                ApplyMaps(material, path, "Diffuse.jpg", "surface_nor_gl.jpg", "MetallicSmoothness.png", null, .63f);
                material.mainTextureScale = tiling;
                EditorUtility.SetDirty(material);
                return material;
            }

            public Transform Place(string id, Transform parent, Vector3 position, float yaw = 0f,
                bool solid = false, bool moving = false, float size = 0f, string modelFile = null,
                bool editableHierarchy = false)
            {
                string path = artPath + id + "/";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path + (modelFile ?? id + ".fbx"));
                if (prefab == null) throw new InvalidOperationException("Missing imported metro model " + id);
                var pivot = MakeMarker(parent, (moving ? "Carriage_" : "MetroProp_") + id, position, yaw);
                var sourceFrame = MakeMarker(pivot, "SourceScale", Vector3.zero);
                // Articulated assemblies reparent imported children to scene hinges. Unity forbids
                // this on a linked model prefab instance, so those callers use an ordinary clone.
                var instance = editableHierarchy ? UnityEngine.Object.Instantiate(prefab) :
                    (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                if (editableHierarchy && PrefabUtility.IsPartOfPrefabInstance(instance))
                    PrefabUtility.UnpackPrefabInstance(instance,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                instance.transform.SetParent(sourceFrame, false);
                if (!finishes.TryGetValue(id, out var materials))
                {
                    materials = new Dictionary<string, Material>(StringComparer.Ordinal);
                    foreach (var surface in models[id].materials)
                    {
                        string name = materialPrefix + id + "_" + surface.slot;
                        Color color = new Color(surface.color[0], surface.color[1], surface.color[2], surface.color[3]).gamma;
                        var emission = new Color(surface.emission[0], surface.emission[1], surface.emission[2]).gamma;
                        if (id == "hanging_industrial_lamp" || id == "flood_lights" || id == "industrial_pipe_lamp" || surface.name == "Light")
                            emission *= .04f;
                        var material = surface.alpha == "BLEND"
                            ? CreateTransparentStandardMat(name, color, surface.metallic, surface.smoothness)
                            : CreateSimpleStandardMat(name, color, surface.metallic, surface.smoothness, emission);
                        ApplyMaps(material, path, surface.albedo, surface.normal, surface.packed, surface.emissionMap, .65f);
                        // Painted carriage panels are dielectric, not mirror metal. Their original albedo
                        // must remain visible from station bounce even when the player torch is off.
                        if((id=="MetroCab"||id=="MetroMiddle") && surface.alpha!="BLEND" && !string.IsNullOrEmpty(surface.albedo))
                        {
                            material.DisableKeyword("_METALLICGLOSSMAP");
                            material.SetFloat("_Metallic",Mathf.Min(.16f,surface.metallic));
                            material.SetFloat("_Glossiness",Mathf.Clamp(surface.smoothness,.18f,.48f));
                            material.SetFloat("_OcclusionStrength",.32f);
                        }
                        if (surface.alpha == "MASK")
                        {
                            material.SetOverrideTag("RenderType", "TransparentCutout");
                            material.SetFloat("_Mode", 1f);
                            material.SetFloat("_Cutoff", surface.cutoff);
                            material.EnableKeyword("_ALPHATEST_ON");
                            material.renderQueue = (int)RenderQueue.AlphaTest;
                        }
                        if (material.renderQueue < (int)RenderQueue.Transparent) material.enableInstancing = true;
                        EditorUtility.SetDirty(material);
                        materials.Add(surface.slot, material);
                    }
                    finishes.Add(id, materials);
                }
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var slots = renderer.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++)
                    {
                        var slot = slots[i] != null ? slots[i].name : "";
                        if (!materials.TryGetValue(slot, out Material material))
                            throw new InvalidOperationException($"Metro FBX {id}/{renderer.name} has unrecognized material '{slot}'.");
                        slots[i] = material;
                    }
                    renderer.sharedMaterials = slots;
                    bool trainCaster = moving && (renderer.name == "Body" || renderer.name == "Body_Far");
                    renderer.shadowCastingMode = trainCaster || (!moving && solid) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    if (!moving) GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
                }
                Bounds bounds = BoundsIn(sourceFrame);
                float largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                if (largest < .001f) throw new InvalidOperationException("Empty metro FBX " + id);
                float scale = (size > 0f ? size : models[id].span) / largest;
                sourceFrame.localScale = Vector3.one * scale;
                sourceFrame.localPosition = -new Vector3(bounds.center.x,bounds.min.y,bounds.center.z) * scale;
                if (solid)
                {
                    Bounds placed = BoundsIn(pivot);
                    AddTransitBox(pivot, placed.center, placed.size);
                }
                if (!moving && id != "hanging_industrial_lamp")
                {
                    var lod = pivot.gameObject.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(.018f, instance.GetComponentsInChildren<MeshRenderer>()) });
                    lod.RecalculateBounds();
                }
                return pivot;
            }

            public (Renderer renderer, int index) FixtureEmitter(Transform fixture, string modelId, string materialSlot)
            {
                var active = finishes[modelId][materialSlot];
                foreach (var renderer in fixture.GetComponentsInChildren<MeshRenderer>())
                {
                    int index = Array.IndexOf(renderer.sharedMaterials, active);
                    if (index >= 0) return (renderer, index);
                }
                throw new InvalidOperationException($"Metro fixture {fixture.name} ({modelId}) is missing emitter material {materialSlot}.");
            }

            private static void ApplyMaps(Material material, string folder, string albedo, string normal, string packed,
                string emission, float occlusion)
            {
                material.mainTexture = Load(albedo);
                var bump = Load(normal);
                material.SetTexture("_BumpMap", bump);
                if (bump != null) material.EnableKeyword("_NORMALMAP");
                var metallic = Load(packed);
                material.SetTexture("_MetallicGlossMap", metallic);
                material.SetTexture("_OcclusionMap", metallic);
                if (metallic != null)
                {
                    material.EnableKeyword("_METALLICGLOSSMAP");
                    material.SetFloat("_GlossMapScale", 1f);
                    material.SetFloat("_OcclusionStrength", occlusion);
                }
                var emissive = Load(emission);
                if (emissive != null)
                {
                    material.SetTexture("_EmissionMap", emissive);
                    material.EnableKeyword("_EMISSION");
                }

                Texture2D Load(string name)
                {
                    if (string.IsNullOrEmpty(name)) return null;
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + name);
                    if (texture == null) throw new InvalidOperationException("Missing metro material texture " + folder + name);
                    return texture;
                }
            }
        }

        private static Vector3 PracticalOpticalExit(Renderer lens, int materialSlot, Transform frame, float gap)
        {
            Bounds aperture = lens.localBounds;
            if (lens.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null &&
                materialSlot >= 0 && materialSlot < filter.sharedMesh.subMeshCount)
            {
                Bounds slot = filter.sharedMesh.GetSubMesh(materialSlot).bounds;
                if (slot.size.sqrMagnitude > .000001f) aperture = slot;
            }
            AabbInFrame(aperture, frame.worldToLocalMatrix * lens.localToWorldMatrix, out Vector3 center, out Vector3 extent);
            // The light starts beneath the imported optical surface, clear of the
            // housing. A combined renderer can also contain its rear mount and cable.
            center.y -= extent.y + gap;
            return center;
        }

        private static void AabbInFrame(Bounds bounds, Matrix4x4 matrix, out Vector3 center, out Vector3 extent)
        {
            center = matrix.MultiplyPoint3x4(bounds.center);
            Vector3 x = matrix.MultiplyVector(Vector3.right * bounds.extents.x);
            Vector3 y = matrix.MultiplyVector(Vector3.up * bounds.extents.y);
            Vector3 z = matrix.MultiplyVector(Vector3.forward * bounds.extents.z);
            extent = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
        }

        private static void AddTransitBox(Transform parent, Vector3 center, Vector3 size)
        {
            var collider = parent.gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        private static void BuildTransitDuct(TransitArt art, Transform route, Vector3 position, Material bracket)
        {
            for (int index = -1; index <= 1; index++)
                art.Place("modular_airduct_rectangular_01", route, position + Vector3.forward * (1.8f * index));
            for (int end = -1; end <= 1; end += 2)
            {
                float z = position.z + 2.165f * end;
                BuildDetail("Vent_Suspension_Crossbar", route, new Vector3(position.x,position.y-.026f,z),
                    new Vector3(.86f,.06f,.10f), bracket);
                for (int side = -1; side <= 1; side += 2)
                    BuildDetail("Vent_Threaded_Anchor", route, new Vector3(position.x+.40f*side,position.y+.30f,z),
                        new Vector3(.045f,.60f,.045f), bracket);
            }
        }

        private static void BuildTransitCorridorProps(TransitArt art, Transform route, Material bracket)
        {
            art.Place("water_manhole_cover", route, new Vector3(-1.45f,-.064f,19.13f));
            art.Place("portable_generator", route, new Vector3(-2.05f,.001f,33.2f), 18f, true);
            art.Place("industrial_pastic_container", route, new Vector3(-2.17f,0,35.77f), -12f, true);
            art.Place("plastic_crate_03", route, new Vector3(2.12f,0,67.1f), 20f, true);
            art.Place("fire_alarm", route, new Vector3(-2.523f,1.47f,48.78f), 90f);
            art.Place("fire_alarm", route, new Vector3(2.523f,1.47f,103.99f), -90f);
            for (int run = 0; run < 4; run++)
                art.Place("modular_electric_cables", route, new Vector3(-2.527f,1.61f+.614f*run,48.78f),90f);
            art.Place("exterior_aircon_unit", route, new Vector3(2.33f,2.32f,91.15f), -90f);
            BuildDetail("Vent_Unit_Wall_Cradle", route, new Vector3(2.445f,2.274f,91.15f),
                new Vector3(.44f,.09f,.91f),bracket);
        }

        private static void BuildTransitStationProps(TransitArt art, Transform station, Material bracket)
        {
            art.Place("old_military_compressor", station, new Vector3(-14.55f,0,48.2f), -6f, true);
            art.Place("propane_tank", station, new Vector3(-14.35f,0,50.11f), 6f, true);
            art.Place("flood_lights", station, new Vector3(-14.15f,0,51.05f), 25f);
            art.Place("ladder_sectioned_01", station, new Vector3(-15.215f,0,52.12f),90f);
            art.Place("steel_frame_shelves_02", station, new Vector3(-14.77f,0,25.34f),90f,true);
            art.Place("worn_metal_rack", station, new Vector3(-14.69f,0,27.92f),90f,true);
            art.Place("rusted_wheel_rim_01", station, new Vector3(-14.84f,0,29.18f),87f);
            art.Place("overhead_crane", station, new Vector3(-6.21f,6.72f,47.4f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = -6.21f + side * 5.87f;
                for (int end = -1; end <= 1; end += 2)
                    BuildDetail("Station_Crane_Hanger", station, new Vector3(x,11.895f,47.4f+end*1.38f),
                        new Vector3(.26f,2.21f,.26f),bracket);
            }

            var bench = ExistingProp(station, "metal_office_desk", "Metro_Signal_Repair_Bench",
                new Vector3(-14.58f,0,7.32f),90f,1.78f,true);
            if (bench == null) throw new InvalidOperationException("Missing existing metro workbench model.");
            Bounds benchBounds = BoundsIn(bench.transform);
            Vector3 top = bench.transform.TransformPoint(new Vector3(benchBounds.center.x, benchBounds.max.y, benchBounds.center.z));
            Vector3 reference = station.InverseTransformPoint(top);
            PlaceOnBench("bench_vice_01",-.02f,-.59f,78f);
            PlaceOnBench("retro_multimeter",-.16f,.42f,-24f);
            PlaceOnBench("small_oil_can_01",-.18f,.68f,19f);
            PlaceOnBench("flathead_screwdriver",.12f,-.28f,67f);
            PlaceOnBench("ratchet_wrench",.07f,-.02f,-7f);
            // Prior Unity inventory measured a 2 cm AABB overlap with the wrench.
            // The 8 cm shift remains within the verified bench footprint.
            PlaceOnBench("pliers",.10f,.25f,-42f);

            var drillStand = ExistingProp(station, "metal_office_desk", "Metro_Drill_Stand",
                new Vector3(-14.59f,0,16.67f),90f,1.60f,true);
            Bounds drillBounds = BoundsIn(drillStand.transform);
            Vector3 drillTop = drillStand.transform.TransformPoint(new Vector3(drillBounds.center.x, drillBounds.max.y, drillBounds.center.z));
            art.Place("drill_press_01", station, station.InverseTransformPoint(drillTop),90f,true);

            void PlaceOnBench(string id, float x, float z, float yaw) =>
                art.Place(id, station, reference + new Vector3(x,.002f,z),yaw);
        }

        private static void BuildImportedTrain(TransitArt art, Transform station, float track)
        {
            const float railHead = -.897f;
            var train = MakeMarker(station, MetroTrainName, new Vector3(track,railHead,35f));
            train.localScale = new Vector3(1.07f,1.08f,1f);
            MakeMarker(train, "RailMovementMount", Vector3.zero);
            for (int index = -1; index <= 1; index++)
            {
                string id = index == 0 ? "MetroMiddle" : "MetroCab";
                var car = art.Place(id, train, Vector3.forward * (18.85f*index), moving: true);
                car.name = $"Carriage_{index + 2:00}";
                var driver = FindDeep(car, "DriverControls");
                if (driver != null && car.InverseTransformPoint(driver.position).z * index < 0f)
                    car.localRotation = Quaternion.Euler(0f,180f,0f);
                MakeMarker(car, "PassengerReferenceFrame", new Vector3(0,1.10f,0));
                MakeMarker(car, "Coupler_Forward", new Vector3(0,.78f,9.28f));
                MakeMarker(car, "Coupler_Rear", new Vector3(0,.78f,-9.28f));

                var renderers = car.GetComponentsInChildren<MeshRenderer>(true);
                var group = car.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[]
                {
                    new LOD(.32f, renderers.Where(renderer => !renderer.name.EndsWith("_Far", StringComparison.Ordinal)).ToArray()),
                    new LOD(.018f, renderers.Where(renderer => renderer.name.EndsWith("_Far", StringComparison.Ordinal)).ToArray())
                });
                group.RecalculateBounds();

                var deck = MakeMarker(car, "InteriorFloorCollider", Vector3.zero);
                AddTransitBox(deck, new Vector3(0,1.05f,0), new Vector3(2.61f,.10f,17.50f));
                var doors = FindDeep(car, "DoorAssemblies");
                var leaves = doors.Cast<Transform>().Where(door => door.name.StartsWith("Door_", StringComparison.Ordinal)).ToArray();
                foreach (var leaf in leaves)
                {
                    Bounds geometry = BoundsIn(leaf);
                    AddTransitBox(leaf, geometry.center, geometry.size);
                    string otherName = leaf.name.Substring(0,leaf.name.Length-1) + (leaf.name.EndsWith("a", StringComparison.Ordinal) ? "b" : "a");
                    var partner = doors.Find(otherName);
                    float outwards = Mathf.Sign(car.InverseTransformPoint(leaf.position).z -
                        car.InverseTransformPoint(partner.position).z);
                    MakeMarker(leaf, "FutureSlidingStop", leaf.InverseTransformVector(car.TransformVector(Vector3.forward * (.72f * outwards))));
                    MakeMarker(leaf, "FutureThresholdAnchor", leaf.InverseTransformPoint(
                        car.TransformPoint(new Vector3(car.InverseTransformPoint(leaf.position).x,1.10f,
                            car.InverseTransformPoint(leaf.position).z))));
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    var intervals = leaves.Select(leaf =>
                    {
                        Bounds shape = BoundsIn(leaf);
                        Matrix4x4 local = car.worldToLocalMatrix * leaf.localToWorldMatrix;
                        Vector3 middle = local.MultiplyPoint3x4(shape.center);
                        float extent = Mathf.Abs(local.m20)*shape.extents.x + Mathf.Abs(local.m21)*shape.extents.y +
                            Mathf.Abs(local.m22)*shape.extents.z;
                        return (middle.x, start:middle.z-extent, end:middle.z+extent);
                    }).Where(leaf => side * leaf.x > 0).OrderBy(leaf => leaf.start).ToArray();
                    float last = -8.75f;
                    var frame = MakeMarker(car, side < 0 ? "PassengerWallLeft" : "PassengerWallRight", Vector3.zero);
                    foreach (var interval in intervals)
                    {
                        if (interval.start - last > .045f) AddPillar(last, interval.start);
                        last = Mathf.Max(last, interval.end);
                    }
                    AddPillar(last, 8.75f);

                    void AddPillar(float from, float to) =>
                        AddTransitBox(frame,new Vector3(side*1.35f,2.06f,(from+to)*.5f),
                            new Vector3(.10f,1.92f,to-from));
                }
                foreach (Transform anchor in FindDeep(car, "LightAnchors"))
                {
                    bool cabin = anchor.name.StartsWith("CabinFixture", StringComparison.Ordinal);
                    var light = CreateFinaleLight(anchor, cabin ? "Train_Cabin_Lamp" : "Train_Marker_Lamp",
                        Vector3.zero, new Color(.93f,.90f,.82f), cabin ? .48f : 1.15f, cabin ? 3.8f : 8f);
                    if (cabin) AimPracticalAtFloor(light,105f,72f);
                    else
                    {
                        light.type = LightType.Spot;
                        light.spotAngle = 39f;
                        light.innerSpotAngle = 20f;
                        light.transform.localRotation = Quaternion.Euler(0f,
                            car.InverseTransformPoint(anchor.position).z < 0f ? 180f : 0f,0f);
                    }
                    light.shadows = LightShadows.None;
                    light.enabled = false;
                }
            }
        }
    }
}
