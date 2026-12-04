using System;
using TheLastBell.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string OpeningAssets = "Assets/Environment/External/Opening/";
        internal static readonly Vector3 OpeningSpawn = new Vector3(0f,.02f,-15.02f);
        private const string RainClip = "Assets/Audio/Chapter1/Amb_RainOnPavement_CC0.ogg";

        private static T OpeningAsset<T>(string file) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(OpeningAssets+file);
            if (asset == null) throw new InvalidOperationException("Missing licensed opening asset: " + file);
            return asset;
        }

        private static Material OpeningPlaster()
        {
            const string name = "Opening_Cracked_Plaster";
            var material = CreateSimpleStandardMat(name,new Color(.63f,.66f,.66f),0f,.22f);
            material.mainTexture = OpeningAsset<Texture2D>("Cracked_Wall_2k_Color.jpg");
            material.SetTexture("_BumpMap",OpeningAsset<Texture2D>("Cracked_Wall_2k_nor_gl.jpg"));
            material.SetTexture("_MetallicGlossMap",OpeningAsset<Texture2D>("Cracked_Wall_MetallicSmoothness.png"));
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICGLOSSMAP");
            material.SetFloat("_GlossMapScale",.87f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void FitOpeningGround(Transform exterior)
        {
            var yard = GameObject.Find("Courtyard_AsphaltGround").GetComponent<MeshRenderer>();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/OpeningWetAsphalt.shader");
            if (shader == null) throw new InvalidOperationException("Missing opening wet asphalt shader.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MAT_DIR + "/Opening_Wet_Asphalt.mat");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material,MAT_DIR+"/Opening_Wet_Asphalt.mat");
            }
            material.shader = shader;
            material.mainTexture = OpeningAsset<Texture2D>("Asphalt025C_1K-JPG_Color.jpg");
            material.mainTextureScale = new Vector2(7.5f,6.25f);
            material.SetTexture("_BumpMap",OpeningAsset<Texture2D>("Asphalt025C_1K-JPG_NormalGL.jpg"));
            material.SetTexture("_Roughness",OpeningAsset<Texture2D>("Asphalt025C_1K-JPG_Roughness.jpg"));
            material.SetTexture("_OcclusionMap",OpeningAsset<Texture2D>("Asphalt025C_1K-JPG_AmbientOcclusion.jpg"));
            material.color = new Color(.72f,.74f,.77f);
            EditorUtility.SetDirty(material);
            yard.sharedMaterial = material;

            const string concrete = "Assets/Environment/External/Metro/Surfaces/concrete_floor_02/";
            var slab = CreateCustomPbrMat("Opening_Walkway",concrete+"Diffuse.jpg",concrete+"MetallicSmoothness.png",
                concrete+"surface_nor_gl.jpg",new Color(.68f,.70f,.69f),.42f);
            slab.mainTextureScale = new Vector2(.93f,1.67f);
            EditorUtility.SetDirty(slab);
            var limits = new[] { (-15.4f,-10.38f),(-9.63f,-6.67f),(-6.15f,-3.24f),(-2.87f,-.72f) };
            for (int i = 0; i < limits.Length; i++)
            {
                var panel = GameObject.Find("Path_Cobble_" + i).transform;
                var (from,to) = limits[i];
                panel.localPosition = new Vector3(0f,.009f,(from+to)*.5f);
                panel.localScale = new Vector3(1.86f,.018f,to-from);
                panel.GetComponent<Renderer>().sharedMaterial = slab;
            }
            var observer = exterior.gameObject.AddComponent<OpeningWetReflection>();
            int mask = LayerMask.GetMask(OpeningWetReflection.ReflectableLayer);
            if (mask == 0) throw new InvalidOperationException("Missing opening reflection layer.");
            observer.Configure(yard,mask,0f);
        }

        private static void FitOpeningFacade(Transform exterior, Material trim, Material backing)
        {
            var plaster = OpeningPlaster();
            for (int side = -1; side <= 1; side += 2)
            {
                var wall = GameObject.Find(side < 0 ? "School_FrontFacade_L" : "School_FrontFacade_R");
                var finish = Tiled(side < 0 ? "Opening_Plaster_Left" : "Opening_Plaster_Right",plaster,
                    new Vector2(3.12f,1.19f),Color.white);
                finish.color = plaster.color;
                finish.mainTextureOffset = side < 0 ? new Vector2(.17f,.07f) : new Vector2(.59f,.16f);
                wall.GetComponent<Renderer>().sharedMaterial = finish;
            }
            var header = Tiled("Opening_Plaster_Header",plaster,new Vector2(.97f,.35f),plaster.color);
            GameObject.Find("School_FrontFacade_Top").GetComponent<Renderer>().sharedMaterial = header;

            var sash = CreateSimpleStandardMat("Opening_Weathered_Window_Sash",new Color(.38f,.38f,.36f),.15f,.30f);
            sash.mainTexture = OpeningAsset<Texture2D>("Window_Atlas_Color.png");
            sash.SetTexture("_BumpMap",OpeningAsset<Texture2D>("Window_Atlas_normal.png"));
            var packed = OpeningAsset<Texture2D>("Window_Atlas_MetallicSmoothness.png");
            sash.SetTexture("_MetallicGlossMap",packed);
            sash.SetTexture("_OcclusionMap",packed);
            sash.SetFloat("_OcclusionStrength",.65f);
            sash.SetFloat("_GlossMapScale",.77f);
            sash.EnableKeyword("_NORMALMAP");
            sash.EnableKeyword("_METALLICGLOSSMAP");
            EditorUtility.SetDirty(sash);
            var glass = CreateTransparentStandardMat("Opening_Wet_Window_Glass",new Color(.17f,.22f,.23f,.62f),.02f,.75f);
            for (int side = -1; side <= 1; side += 2)
            for (int bay = 0; bay < 3; bay++)
            {
                float x = side*(3.57f+3.57f*bay);
                bool broken = bay != (side < 0 ? 1 : 2);
                string id = broken ? "OpeningWindow_Broken" : "OpeningWindow_Intact";
                var window = InstantiateFbx(OpeningAssets+id+".fbx",broken ? "Opening_Broken_Window" : "Opening_Intact_Window",
                    exterior,new Vector3(x,2.40f,-.405f),Quaternion.identity,Vector3.one,true);
                if (window == null) throw new InvalidOperationException("Missing facade module " + id);
                var sideMarker = FindDeep(window.transform,"ExteriorSide");
                if (sideMarker == null) throw new InvalidOperationException("Missing window exterior axis " + id);
                Bounds bounds = BoundsIn(window.transform);
                float uniformScale = 2.12f / bounds.size.x;
                var yaw = window.transform.InverseTransformPoint(sideMarker.position).z > bounds.center.z ? 180f : 0f;
                if (broken && ((bay+side)&1) == 0)
                    window.transform.localScale = new Vector3(-uniformScale,uniformScale,uniformScale);
                else window.transform.localScale = Vector3.one*uniformScale;
                window.transform.localRotation = Quaternion.Euler(0f,yaw,0f);
                window.transform.localPosition -= window.transform.localRotation * Vector3.Scale(bounds.center,window.transform.localScale);
                int reflectionLayer = LayerMask.NameToLayer(OpeningWetReflection.ReflectableLayer);
                foreach (var render in window.GetComponentsInChildren<MeshRenderer>())
                {
                    render.gameObject.layer = reflectionLayer;
                    var slots = render.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++)
                        slots[i] = slots[i] != null && slots[i].name.Contains("Glass") ? glass : sash;
                    render.sharedMaterials = slots;
                    render.shadowCastingMode = ShadowCastingMode.Off;
                }

                // The glass cavity is shallow. The original wall remains the gameplay boundary.
                BuildDetail("Opening_Window_Dark_Recess",exterior,new Vector3(x,2.40f,-.255f),
                    new Vector3(2.05f,1.60f,.035f),backing);
                BuildDetail("Opening_Concrete_Window_Sill",exterior,new Vector3(x,1.515f,-.379f),
                    new Vector3(2.25f,.09f,.36f),trim);
                BuildDetail("Opening_Concrete_Window_Lintel",exterior,new Vector3(x,3.284f,-.34f),
                    new Vector3(2.24f,.09f,.21f),trim);
            }
        }

        private static void FinishOpeningReflection(Transform exterior)
        {
            int layer = LayerMask.NameToLayer(OpeningWetReflection.ReflectableLayer);
            foreach (string name in new[] { "School_FrontFacade_L","School_FrontFacade_R","School_FrontFacade_Top",
                "SchoolEntrance_Doorway","Courtyard_Wall_Left","Courtyard_Wall_Right" })
            {
                var node = GameObject.Find(name);
                if (node == null) continue;
                foreach (var mesh in node.GetComponentsInChildren<MeshRenderer>(true)) mesh.gameObject.layer = layer;
            }
            Transform sign = exterior.Find("HarputEnglishCourse_3DSign");
            foreach (var mesh in exterior.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mesh.name.StartsWith("Opening_",StringComparison.Ordinal) ||
                    (sign != null && mesh.transform.IsChildOf(sign)) ||
                    mesh.name == "Roof_Parapet" || mesh.name == "Roof_DripEdge" || mesh.name == "Facade_Base" ||
                    mesh.name == "Entrance_Canopy" || mesh.name == "Entrance_Pilaster")
                    mesh.gameObject.layer = layer;
            }
        }
    }
}
