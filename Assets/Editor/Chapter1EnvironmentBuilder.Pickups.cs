using System;
using UnityEditor;
using TheLastBell.Interaction;
using UnityEngine;
using TheLastBell.Player;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string RealPickups = "Assets/Environment/Original/Pickups/";

        private static InventoryItemDefinition BuildElectricCardDefinition()
        {
            const string path = "Assets/Resources/Inventory/Inventory_ElectricKeycard.asset";
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Inventory"))
                AssetDatabase.CreateFolder("Assets/Resources", "Inventory");
            var item = AssetDatabase.LoadAssetAtPath<InventoryItemDefinition>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<InventoryItemDefinition>();
                AssetDatabase.CreateAsset(item, path);
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(RealPickups + "Electric_Access_Card.fbx");
            if (model == null) throw new InvalidOperationException("Missing electric access card production mesh.");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(RealPickups + "Electric_Card_Inventory.png");
            item.Configure("chapter2.electric-card", "Elektrik Kartı", "Resepsiyondaki elektrik kartı okuyucusunda kullan.",
                null, model, HandGripProfile.Paper, true, icon, HandGripProfile.Paper);
            EditorUtility.SetDirty(item);
            return item;
        }

        private static Material[] BuildElectricCardSurfaces()
        {
            var face = CreateSimpleStandardMat("Electric_Keycard_Print", new Color(.91f,.89f,.84f), .04f, .31f);
            face.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(RealPickups + "Electric_Card_Label.png");
            EditorUtility.SetDirty(face);
            return new[]
            {
                face,
                CreateSimpleStandardMat("Electric_Keycard_Laminate", new Color(.54f,.54f,.48f), .04f, .33f),
                CreateSimpleStandardMat("Electric_Keycard_Contact_Chip", new Color(.65f,.49f,.26f), .68f, .35f),
                CreateSimpleStandardMat("Electric_Keycard_Magnetic_Stripe", new Color(.069f,.064f,.057f), .16f, .24f)
            };
        }

        private static void BuildServiceFlashlight(Transform parent)
        {
            var source = InstantiateFbx(RealPickups + "Service_Flashlight.fbx", "Service_Flashlight_Assembly",
                parent, Vector3.zero, Quaternion.identity, Vector3.one, false);
            if (source == null) throw new InvalidOperationException("Missing flashlight production mesh.");
            Material anodised = CreateSimpleStandardMat("Service_Flashlight_Anodised", new Color(.12f,.145f,.15f), .72f, .38f);
            Material rubber = CreateSimpleStandardMat("Service_Flashlight_Rubber", new Color(.059f,.064f,.057f), .09f, .24f);
            Material lens = CreateSimpleStandardMat("Service_Flashlight_Optic", new Color(.39f,.49f,.48f), .29f, .83f);
            foreach (var part in source.GetComponentsInChildren<MeshRenderer>(true))
                part.sharedMaterial = part.name.Contains("Lens") ? lens :
                    part.name.Contains("Rubber") || part.name.Contains("Grip") || part.name.Contains("Seal") ? rubber : anodised;
        }

        private static void ReplaceFlashlightVisual(FlashlightController flashlight)
        {
            var old = flashlight.transform.Find("Flashlight_Mesh");
            if (old != null)
                foreach (var part in old.GetComponentsInChildren<Renderer>(true)) part.enabled = false;
            var previous = flashlight.transform.Find("Service_Flashlight_Assembly");
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            BuildServiceFlashlight(flashlight.transform);
        }
    }
}
