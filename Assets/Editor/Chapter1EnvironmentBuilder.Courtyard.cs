using System;
using System.IO;
using TheLastBell.Interaction;
using TheLastBell.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string CourtyardCatalog = OpeningAssets + "Facility/";
        internal const string OpeningSignText = "HARPUT\nEĞİTİM TESİSİ";
        internal const float PerimeterHeight = 3.42f;
        internal const float EntranceOpeningHalfWidth = 1.005f;
        internal const float EntranceLintelHeight = 2.315f;

        private static TransitArt CourtyardModels() => new TransitArt(CourtyardCatalog,"Courtyard_");

        private static void ApplyEntranceWiredGlass(MeshRenderer renderer, Material glass)
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null || !slots[i].name.EndsWith("_TransitMat02",StringComparison.Ordinal)) continue;
                slots[i] = glass;
                renderer.sharedMaterials = slots;
                break;
            }
        }

        private static Transform FitCourtyardModule(TransitArt models, string id, Transform parent,
            Vector3 point, Vector3 size, float yaw = 0f)
        {
            var module = models.Place(id,parent,point,yaw,moving:true);
            Vector3 bounds = BoundsIn(module).size;
            module.localScale = new Vector3(size.x/bounds.x,size.y/bounds.y,size.z/bounds.z);
            foreach (var render in module.GetComponentsInChildren<MeshRenderer>())
                GameObjectUtility.SetStaticEditorFlags(render.gameObject,StaticEditorFlags.BatchingStatic);
            return module;
        }

        private static void BuildFacilitySign(Transform exterior, TransitArt models)
        {
            var sign = FitCourtyardModule(models,"school_plaque",exterior,
                new Vector3(0f,3.228f,-.294f),new Vector3(3.32f,.84f,.075f));
            sign.name = "HarputEducationFacility_Sign";
            const string steel = "Assets/Environment/External/Metro/Surfaces/rusty_metal_02/";
            var enamel = CreateCustomPbrMat("Opening_Worn_Sign_Enamel",steel+"Diffuse.jpg",
                steel+"MetallicSmoothness.png",steel+"surface_nor_gl.jpg",new Color(.47f,.44f,.38f),.35f);
            enamel.SetFloat("_GlossMapScale",.59f);
            foreach (var renderer in sign.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial = enamel;

            // The sourced panel carries true extruded letters seated on the front plane.
            var glyph=JsonUtility.FromJson<AcademyGlyph>(File.ReadAllText(Path.Combine(Application.dataPath,"..","Tools","Cinematics","facility_plaque.json")));
            if(glyph.letter!=OpeningSignText || glyph.vertices.Length<100)
                throw new InvalidOperationException("Invalid extruded Turkish facility text.");
            string inkPath=MAT_DIR+"/Facility_Plaque_Lettering.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(inkPath);
            if(mesh==null) { mesh=new Mesh(); AssetDatabase.CreateAsset(mesh,inkPath); }
            mesh.Clear(); mesh.vertices=glyph.vertices; mesh.triangles=glyph.triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            var label = new GameObject("Harput_Plaque_Lettering");
            label.transform.SetParent(exterior,false);
            var panels=sign.GetComponentsInChildren<MeshRenderer>();
            Bounds plaqueBounds=panels[0].bounds;
            foreach(var r in panels) plaqueBounds.Encapsulate(r.bounds);
            var center=exterior.InverseTransformPoint(plaqueBounds.center);
            var front=exterior.InverseTransformPoint(plaqueBounds.min);
            label.transform.localPosition=new Vector3(center.x,center.y,front.z-.003f);
            label.AddComponent<MeshFilter>().sharedMesh=mesh;
            var ink=label.AddComponent<MeshRenderer>();
            ink.sharedMaterial=CreateSimpleStandardMat("Harput_Extruded_Letters",new Color(.79f,.78f,.73f),.18f,.36f);
            ink.shadowCastingMode=ShadowCastingMode.On; ink.receiveShadows=true;

            // Reuse the supplier's slotted fastening plate and bolts at the panel's rail ends.
            foreach (float x in new[] {-1.48f,1.48f})
            foreach (float y in new[] {3.31f,3.99f})
            {
                var bolt = FitCourtyardModule(models,"plaque_fastener",exterior,
                    new Vector3(x,y,-.306f),new Vector3(.075f,.062f,.105f));
                bolt.name = "Opening_Plaque_Fastener";
            }
        }

        private static (Transform left, Transform right, Transform fixedFrame) BuildImportedEntrance(
            Transform doorway, TransitArt models)
        {
            FitEntranceMasonry();
            var set = models.Place("school_steel_entry",doorway,Vector3.zero,moving:true,editableHierarchy:true);
            set.name = "Detailed_Entrance_DoorSet";
            var exteriorSide = FindDeep(set,"ExteriorSide");
            var datum = FindDeep(set,"EntranceDatum");
            var leafA = FindDeep(set,"Steel_Leaf_A");
            var leafB = FindDeep(set,"Steel_Leaf_B");
            var frame = FindDeep(set,"Fixed_Steel_Frame");
            if (exteriorSide == null || datum == null || leafA == null || leafB == null || frame == null)
                throw new InvalidOperationException("The entrance asset is missing its frame, leaves or mounting anchors.");
            if (doorway.InverseTransformPoint(exteriorSide.position).z > doorway.InverseTransformPoint(datum.position).z)
                set.localRotation = Quaternion.Euler(0f,180f,0f);
            set.localPosition -= doorway.InverseTransformPoint(datum.position);
            if (doorway.InverseTransformPoint(leafA.position).x > doorway.InverseTransformPoint(leafB.position).x)
                (leafA,leafB) = (leafB,leafA);

            const string steel = "Assets/Environment/External/Metro/Surfaces/rusty_metal_02/";
            var panel = CreateCustomPbrMat("Opening_Aged_Steel_Powdercoat",steel+"Diffuse.jpg",
                steel+"MetallicSmoothness.png",steel+"surface_nor_gl.jpg",new Color(.52f,.59f,.56f),.32f);
            panel.SetFloat("_GlossMapScale",.60f);
            var glass = CreateTransparentStandardMat("Opening_Dirty_Wired_Glass",new Color(.31f,.38f,.39f,.55f),.015f,.71f);
            glass.SetTexture("_BumpMap",OpeningAsset<Texture2D>("Facility/school_steel_entry/image_4_normal.png"));
            glass.EnableKeyword("_NORMALMAP");
            // Keep the source's distinct glazing, lever, hinges and kickplate materials.
            foreach (var render in set.GetComponentsInChildren<MeshRenderer>())
            {
                if (render.name.Contains("folded panel") || render.name.Contains("edge stile"))
                {
                    render.sharedMaterial = panel;
                    render.shadowCastingMode = ShadowCastingMode.On;
                }
                ApplyEntranceWiredGlass(render,glass);
            }
            foreach (var render in frame.GetComponentsInChildren<MeshRenderer>())
                GameObjectUtility.SetStaticEditorFlags(render.gameObject,StaticEditorFlags.BatchingStatic);

            var left = MountFacilityLeaf(doorway,leafA,true);
            var right = MountFacilityLeaf(doorway,leafB,false);
            return (left,right,frame);
        }

        private static void FitEntranceMasonry()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                string name = side < 0 ? "Wall_Entrance_Left" : "Wall_Entrance_Right";
                var wall = GameObject.Find(name).transform;
                const float outer = 2.10f;
                wall.localPosition = new Vector3(side*(outer+EntranceOpeningHalfWidth)*.5f,1.75f,0f);
                wall.localScale = new Vector3(outer-EntranceOpeningHalfWidth,3.5f,.30f);
            }
            var head = GameObject.Find("Wall_Entrance_Top").transform;
            head.localPosition = new Vector3(0f,(3.5f+EntranceLintelHeight)*.5f,0f);
            head.localScale = new Vector3(EntranceOpeningHalfWidth*2f,3.5f-EntranceLintelHeight,.30f);
        }

        private static void BuildLockedEntranceSideDoors(Transform parent, TransitArt models)
        {
            const float center = 2.30f;
            const float halfWidth = .523f;
            const float head = 2.175f;
            var obscured = CreateCustomPbrMat("Vestibule_Obscured_Wired_Glass",
                CourtyardCatalog+"school_steel_entry/image_5.png",null,
                CourtyardCatalog+"school_steel_entry/image_4_normal.png",new Color(.12f,.16f,.17f),.45f);
            foreach (int side in new[] {-1,1})
            {
                string name = side < 0 ? "Wall_L_0_to_5.5" : "Wall_R_0_to_5.5";
                var wall = GameObject.Find(name);
                var old = wall.transform;
                var finish = wall.GetComponent<Renderer>().sharedMaterial;
                var frame = CreateGroup(side < 0 ? "Entrance_LockedDoor_Left" : "Entrance_LockedDoor_Right",parent).transform;
                frame.localPosition = new Vector3(side*1.93f,0f,center);
                frame.localRotation = Quaternion.Euler(0f,side*90f,0f);
                var door = models.Place("school_steel_entry",frame,Vector3.zero,moving:true,size:2.178f,
                    modelFile:"vestibule_steel_single.fbx");
                var front = FindDeep(door,"VestibuleFront");
                if (front != null && frame.InverseTransformPoint(front.position).z > 0f)
                    door.localRotation = Quaternion.Euler(0f,180f,0f);
                foreach (var mesh in door.GetComponentsInChildren<MeshRenderer>())
                {
                    ApplyEntranceWiredGlass(mesh,obscured);
                    mesh.shadowCastingMode = ShadowCastingMode.On;
                    GameObjectUtility.SetStaticEditorFlags(mesh.gameObject,StaticEditorFlags.BatchingStatic);
                }
                var blocker = frame.gameObject.AddComponent<BoxCollider>();
                blocker.center = new Vector3(0f,1.09f,0f);
                blocker.size = new Vector3(1.05f,2.18f,.23f);
                frame.gameObject.AddComponent<LockedVestibuleDoor>();

                // Retain the existing wall material and collision on both sides and above the fitted frame.
                var masonry = CreateGroup(name + "_Fitted",old.parent).transform;
                BuildDetail("Vestibule_Wall_Entry",masonry,new Vector3(side*2f,1.75f,(center-halfWidth)*.5f),
                    new Vector3(.30f,3.5f,center-halfWidth),finish,true);
                BuildDetail("Vestibule_Wall_Corridor",masonry,new Vector3(side*2f,1.75f,(5.5f+center+halfWidth)*.5f),
                    new Vector3(.30f,3.5f,5.5f-center-halfWidth),finish,true);
                BuildDetail("Vestibule_Wall_Lintel",masonry,new Vector3(side*2f,(3.5f+head)*.5f,center),
                    new Vector3(.30f,3.5f-head,2f*halfWidth),finish,true);
                wall.SetActive(false);
            }
        }

        private static Transform MountFacilityLeaf(Transform doorway, Transform leaf, bool left)
        {
            var hinge = CreateGroup(left ? "Hinge_Unity_L" : "Hinge_Unity_R",doorway).transform;
            hinge.position = leaf.position;
            leaf.SetParent(hinge,true);
            if (leaf.parent != hinge)
                throw new InvalidOperationException($"Could not mount {leaf.name} onto {hinge.name}.");
            var leafCollider = hinge.gameObject.AddComponent<BoxCollider>();
            leafCollider.center = new Vector3(left ? .454f : -.454f,1.13f,.029f);
            leafCollider.size = new Vector3(.905f,2.21f,.056f);
            return hinge;
        }

        private static void BuildCourtyardPerimeter(Transform exterior, TransitArt models)
        {
            foreach (var name in new[] {"Courtyard_Wall_Left","Courtyard_Wall_Right","Courtyard_Wall_Back_L",
                "Courtyard_Wall_Back_R","Courtyard_IronGate_PostL","Courtyard_IronGate_PostR"})
            {
                var oldWall = GameObject.Find(name);
                if (oldWall != null) oldWall.SetActive(false);
            }
            var perimeter = CreateGroup("Opening_Opaque_Perimeter",exterior).transform;
            int layer = LayerMask.NameToLayer(OpeningWetReflection.ReflectableLayer);
            // Wall segments overlap at the corners and terminate inside the building sides.
            for (int side = -1; side <= 1; side += 2)
            {
                const int bays = 8;
                const float run = 25.45f;
                for (int bay = 0; bay < bays; bay++)
                {
                    float z = -25.20f + run/bays*(bay+.5f);
                    FitCourtyardModule(models,"perimeter_panel",perimeter,new Vector3(side*14.95f,-.025f,z),
                        new Vector3(run/bays+.012f,PerimeterHeight,.50f),side*90f);
                    FitCourtyardModule(models,"perimeter_pier",perimeter,new Vector3(side*14.92f,-.026f,z-run/bays*.5f),
                        new Vector3(.52f,PerimeterHeight+.13f,.62f),side*90f);
                }
                AddWallBlocker(perimeter,"Side_Boundary",new Vector3(side*14.95f,1.65f,-12.47f),
                    new Vector3(.42f,3.40f,25.44f));
                const float rearStart = 4.25f, rearEnd = 15.20f;
                float width = (rearEnd - rearStart) / 4f;
                for (int bay = 0; bay < 4; bay++)
                {
                    float x = side*(rearStart+width*(bay+.5f));
                    FitCourtyardModule(models,"perimeter_panel",perimeter,new Vector3(x,-.025f,-25.05f),
                        new Vector3(width+.02f,PerimeterHeight,.50f));
                    FitCourtyardModule(models,"perimeter_pier",perimeter,new Vector3(side*(rearStart+width*bay),-.026f,-25.06f),
                        new Vector3(.52f,PerimeterHeight+.13f,.62f));
                }
                AddWallBlocker(perimeter,"Rear_Boundary",new Vector3(side*(rearStart+rearEnd)*.5f,1.65f,-25.05f),
                    new Vector3(rearEnd-rearStart,3.40f,.45f));
            }
            foreach (var render in perimeter.GetComponentsInChildren<MeshRenderer>())
            {
                render.gameObject.layer = layer;
                if (render.name.EndsWith("_Blocks",StringComparison.Ordinal))
                    render.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        private static void AddWallBlocker(Transform parent, string name, Vector3 point, Vector3 size)
        {
            var boundary = CreateGroup(name,parent);
            boundary.transform.localPosition = point;
            boundary.AddComponent<BoxCollider>().size = size;
        }

        private static void DressAbandonedFacility(Transform exterior, TransitArt models)
        {
            var details = CreateGroup("Opening_Sourced_Exterior_Props",exterior).transform;
            var props = new (string id, float x, float y, float z, float yaw, float size, bool solid)[]
            {
                ("modular_street_seating",-7.7f,0,-1.12f,180f,2.02f,true),
                ("planter_box_01",-5.83f,0,-.83f,9f,.91f,true),
                ("planter_pot_clay",-5.03f,0,-1.27f,-12f,.26f,false),
                ("watering_can_metal_01",-5.60f,0,-1.49f,33f,.43f,false),
                ("security_camera_01",-2.80f,2.86f,-.48f,-24f,.37f,false),
                ("garden_hose_wall_mounted_01",9.44f,.68f,-.438f,0f,.53f,false),
                ("modular_industrial_pipes_01",10.34f,.014f,-.42f,0f,1.89f,false),
                ("modular_airduct_circular_01",11.97f,2.58f,-.302f,0f,.54f,false),
                ("barrel_03",12.67f,0,-1.18f,-33f,.85f,true),
                ("tool_cart",11.88f,0,-2.44f,162f,1.21f,true),
                ("metal_jug",12.83f,0,-1.74f,112f,.29f,false),
                ("fire_hydrant",13.72f,0,-12.54f,27f,.77f,true),
                ("plastic_monobloc_chair_01",-12.25f,0,-9.79f,147f,.86f,true),
                ("outdoor_table_chair_set_01",-13.31f,0,-7.71f,90f,1.79f,true),
                ("can_rusted",-12.89f,0,-9.13f,117f,.14f,false),
                ("dry_branches_medium_01",13.45f,0,-5.79f,56f,1.27f,false),
                ("dead_quiver_branch_01",-13.66f,0,-20.31f,218f,.47f,false),
                ("shrub_02",13.81f,-.09f,-4.15f,19f,1.16f,false),
                ("shrub_03",-13.61f,0,-2.42f,37f,.54f,false),
                ("wet_leaf_litter",1.29f,.018f,-10.49f,73f,.26f,false)
            };
            foreach (var prop in props)
            {
                var placed = models.Place(prop.id,details,new Vector3(prop.x,prop.y,prop.z),prop.yaw,prop.solid,size:prop.size);
                if (prop.id == "security_camera_01" || prop.id == "garden_hose_wall_mounted_01" ||
                    prop.id == "modular_industrial_pipes_01" || prop.id == "modular_airduct_circular_01")
                {
                    float back = float.NegativeInfinity;
                    foreach (var hardware in placed.GetComponentsInChildren<MeshRenderer>())
                        back = Mathf.Max(back,details.InverseTransformPoint(hardware.bounds.max).z);
                    placed.localPosition += Vector3.forward * (OpeningWallFace+.006f-back);
                }
                if (prop.id != "shrub_02" && prop.id != "shrub_03") continue;
                var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/OpeningCourtyardFoliage.shader");
                foreach (var renderer in placed.GetComponentsInChildren<MeshRenderer>())
                {
                    var material = renderer.sharedMaterial;
                    material.shader = shader;
                    material.SetFloat("_UsePacked",1f);
                    material.SetFloat("_Cutoff",.38f);
                    material.color = new Color(.78f,.82f,.72f);
                    EditorUtility.SetDirty(material);
                }
            }

            DressPerimeterGrowth(exterior,models);
        }

        private static void DressPerimeterGrowth(Transform exterior, TransitArt models)
        {
            var growth = CreateGroup("Opening_Perimeter_Growth",exterior).transform;
            var grass = OpeningFoliage("Opening_Grass","Grass",new Color(.89f,.90f,.73f),.38f,true);
            var fern = CreatePolyHavenMaterial("fern_02",true);
            var ivy = OpeningFoliage("Opening_Ivy","Ivy",new Color(.87f,.91f,.72f),.49f,false);
            var random = new System.Random(4217);
            float Next01() => (float)random.NextDouble();

            // Clusters occupy runoff and sheltered corners. The worn middle of the yard stays clear.
            var pockets = new (float x, float z, int tufts)[]
            {
                (-13.9f,-2.7f,7),(-14.23f,-5.0f,6),(-14.22f,-12.31f,6),(-13.94f,-22.12f,7),
                (14.05f,-5.11f,7),(14.24f,-9.68f,6),(13.88f,-17.51f,5),(13.91f,-23.11f,7),
                (-3.61f,-.82f,4),(4.93f,-.91f,4)
            };
            foreach (var pocket in pockets)
            for (int i = 0; i < pocket.tufts; i++)
            {
                float x = pocket.x + (Next01()-.5f)*.49f;
                float z = pocket.z + (Next01()-.5f)*1.56f;
                string variant = i % 3 == 0 ? "mid_b" : "tall_a";
                var tuft = PlaceFacilityModel(OpeningAssets+OpeningWeathering+"Opening_Grass_"+variant+".fbx",
                    "Opening_Edge_Tuft",growth,new Vector3(x,0,z),Next01()*360f,.24f+Next01()*.20f,false);
                foreach (var render in tuft.GetComponentsInChildren<MeshRenderer>())
                {
                    render.sharedMaterial = grass;
                    render.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            foreach (var plant in new[] { new Vector3(-14.22f,0,-3.41f),new Vector3(-14.10f,0,-21.79f),
                new Vector3(14.2f,0,-8.91f),new Vector3(14.13f,0,-16.40f),new Vector3(14.20f,0,-22.66f) })
            {
                var cluster = PlaceFacilityModel("Assets/Environment/External/Models/fern_02/fern_02.fbx",
                    "Opening_Edge_Fern",growth,plant,Next01()*360f,.61f,false);
                AssignPolyHavenMats(cluster,fern,null);
            }

            foreach (var spot in new[] { (-14.71f,-2.19f,1.40f),(-14.71f,-5.16f,.94f),(-14.71f,-21.92f,1.60f),
                (14.71f,-5.25f,1.65f),(14.71f,-8.87f,1.0f),(14.71f,-17.85f,1.11f),(14.71f,-23.1f,1.48f) })
            {
                var substrate = CreateGroup("Opening_Perimeter_Ivy",growth).transform;
                substrate.localPosition = new Vector3(spot.Item1,0f,spot.Item2);
                substrate.localRotation = Quaternion.Euler(0f,spot.Item1<0f ? -90f : 90f,0f);
                MountOpeningModel(substrate,"OpeningIvy_LOD1","Wall_Vine",spot.Item3,-.022f,ivy,false);
            }

            foreach (var leaf in new[] { (-1.04f,-6.41f),(1.05f,-8.1f),(1.19f,-11.4f),(-5.0f,-1.11f),
                (-13.66f,-4.9f),(13.7f,-5.84f),(12.61f,-3.97f),(13.39f,-17.15f),(-13.67f,-22.31f) })
                models.Place("wet_leaf_litter",growth,new Vector3(leaf.Item1,.002f,leaf.Item2),Next01()*360f,size:.18f+Next01()*.12f);
        }
    }
}
