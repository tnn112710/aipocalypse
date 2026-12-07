using System.IO;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.LocalizationSystem;
using MB13.Aipocalypse.Editor.Localization;
using UnityEditor;
using UnityEngine;

// Creates or updates the player armour items in Content/Items/Armour/ (proposal of 2026-12-07: Padded Vest -20%,
// Plate Vest -35% and 6 kg, Helmet -10%; damage taken never below x0.4, ArmourRule), handed out by the Creature Lab's
// lab.kit. Each has a world prefab built like Backpack.prefab (root WorldItem + BoxCollider, World > Model) showing Castle
// Bravo's armour plate: a stand-in for all three until vest and helmet models and icons are chosen. Then collects the Item
// Catalog. Import the Items CSV first (its rows item.padded_vest / plate_vest / helmet).
// Run: unity command script run --file AgentScripts/Inventory/ArmourSetup.cs --entry ArmourSetup.Build
public static class ArmourSetup
{
    const string Folder = "Assets/_Game/Content/Items/Armour";
    const string PlatePath = "Assets/_StoreAssets/Weapons/Castle Bravo/Low Poly Weapon Bundle Pack 5/Prefabs/Low Poly Series V 6/Items/Armor Plate_A.prefab";

    public static string Build()
    {
        Directory.CreateDirectory(Folder);
        Piece("PaddedVest", "item.padded_vest", ItemCategory.Body, 0.2f, 3f, 40);
        Piece("PlateVest", "item.plate_vest", ItemCategory.Body, 0.35f, 6f, 90);
        Piece("Helmet", "item.helmet", ItemCategory.Head, 0.1f, 1.2f, 30);
        var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Game/Data/Equipment/ItemCatalog.asset");
        int collected = catalog.Collect();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssetIfDirty(catalog);
        return $"armour items in {Folder}; item catalog collected {collected}";
    }

    static void Piece(string name, string key, ItemCategory slot, float reduction, float weight, int value)
    {
        string path = $"{Folder}/{name}.asset";
        var piece = AssetDatabase.LoadAssetAtPath<ArmourDefinition>(path);
        if (piece == null)
        {
            piece = UnityEngine.ScriptableObject.CreateInstance<ArmourDefinition>();
            AssetDatabase.CreateAsset(piece, path);
        }
        var so = new SerializedObject(piece);
        so.FindProperty("_slot").intValue = (int)slot;
        so.FindProperty("_reduction").floatValue = reduction;
        so.FindProperty("_weight").floatValue = weight;
        so.FindProperty("_value").intValue = value;
        LocalizationKit.Set(so.FindProperty("_displayName"), Loc.ItemsTable, key);
        so.FindProperty("_prefab").objectReferenceValue = Prefab(name, piece);
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(piece);
    }

    // Root (WorldItem holding the piece, BoxCollider) > World > Model (the plate's mesh and materials), saved next to it.
    static WorldItem Prefab(string name, ArmourDefinition piece)
    {
        var plate = AssetDatabase.LoadAssetAtPath<GameObject>(PlatePath) ?? throw new System.Exception("missing " + PlatePath);
        MeshFilter source = plate.GetComponentInChildren<MeshFilter>();
        var root = new GameObject(name);
        var world = new GameObject("World").transform;
        world.SetParent(root.transform, false);
        var model = new GameObject("Model");
        model.transform.SetParent(world, false);
        model.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        model.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
        model.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
        Bounds bounds = model.GetComponent<MeshRenderer>().bounds;
        var collider = root.AddComponent<BoxCollider>();
        collider.center = bounds.center;
        collider.size = bounds.size + Vector3.one * 0.02f;
        collider.isTrigger = true;
        var item = root.AddComponent<WorldItem>();
        var so = new SerializedObject(item);
        so.FindProperty("_definition").objectReferenceValue = piece;
        so.FindProperty("_worldModel").objectReferenceValue = world.gameObject;
        so.ApplyModifiedPropertiesWithoutUndo();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab");
        Object.DestroyImmediate(root);
        return saved.GetComponent<WorldItem>();
    }
}
