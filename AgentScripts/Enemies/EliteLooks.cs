using System;
using System.IO;
using System.Linq;
using System.Text;
using MB13.Aipocalypse.Core.EnemySystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Elites in another colour of their model (user, 2026-12-11): fills each kind's EliteLook from a colour prefab of the same
// vendor model. A renderer takes the materials of the renderer with its name in that prefab; one the prefab lacks (a weapon
// we armed) swaps its materials by colour code in the name (M_Sword_1H_Kobold_Bk -> _Rd) when that material exists.
// Safe to re-run. unity command script run --file AgentScripts/Enemies/EliteLooks.cs --entry EliteLooks.All
public static class EliteLooks
{
    const string Enemies = "Assets/_Game/Content/Enemies/";
    const string Kobolds = "Assets/_StoreAssets/Characters/NHance/KoboldPack/Prefabs/";
    const string Nature = "Assets/_StoreAssets/Characters/NHance/NatureBundle/Prefabs/";

    // Kind, its elite colour prefab, its own colour code, the elite's (darker or angrier than the plain look).
    static readonly (string Kind, string Prefab, string From, string To)[] Kinds =
    {
        ("KoboldKnight", Kobolds + "KoboldKnight/Kobold_Knight_Rd.prefab", "_Bk", "_Rd"),
        ("KoboldWarrior", Kobolds + "KoboldWarrior/Kobold_Warrior_Bk.prefab", "_Rd", "_Bk"),
        ("KoboldThief", Kobolds + "KoboldThief/Kobold_Thief_Bk.prefab", "_Gn", "_Bk"),
        ("MushroomMinionFighter", Nature + "MushroomMinion/MushroomMinion_Fighter_Bl.prefab", "_Rd", "_Bl"),
        ("MushroomMinionArcher", Nature + "MushroomMinion/MushroomMinion_Archer_Rd.prefab", "_Gn", "_Rd"),
        ("MushroomGuardianFighter", Nature + "MushroomGuardian/MushroomGuardian_Rd.prefab", "_Or", "_Rd"),
    };

    public static string All()
    {
        var report = new StringBuilder();
        foreach (var k in Kinds)
            report.AppendLine(Build(k.Kind, k.Prefab, k.From, k.To));
        return report.ToString();
    }

    static string Build(string kind, string elitePath, string from, string to)
    {
        string path = $"{Enemies}{kind}/{kind}.prefab";
        var elite = AssetDatabase.LoadAssetAtPath<GameObject>(elitePath) ?? throw new Exception("missing " + elitePath);
        var named = elite.GetComponentsInChildren<Renderer>(true).GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First());
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform model = root.transform.Find("Model");
            var swaps = new System.Collections.Generic.List<(Renderer, Material[])>();
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                // Not the night-eye dots (EnemyEyes: their own material, swapped by the brain).
                if (renderer is ParticleSystemRenderer || renderer.sharedMaterials.Any(m => m != null && m.shader != null && m.shader.name.Contains("EyeGlow")))
                    continue;
                Material[] materials = named.TryGetValue(renderer.name, out Renderer match) && match.sharedMaterials.All(m => m != null)
                    ? match.sharedMaterials
                    : renderer.sharedMaterials.Select(m => Recolour(m, from, to)).ToArray();
                if (!materials.SequenceEqual(renderer.sharedMaterials))
                    swaps.Add((renderer, materials));
            }
            if (!root.TryGetComponent(out EliteLook look))
                look = root.AddComponent<EliteLook>();
            var so = new SerializedObject(look);
            SerializedProperty list = so.FindProperty("_swaps");
            list.arraySize = swaps.Count;
            for (int i = 0; i < swaps.Count; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Renderer").objectReferenceValue = swaps[i].Item1;
                SerializedProperty mats = entry.FindPropertyRelative("Elite");
                mats.arraySize = swaps[i].Item2.Length;
                for (int m = 0; m < swaps[i].Item2.Length; m++)
                    mats.GetArrayElementAtIndex(m).objectReferenceValue = swaps[i].Item2[m];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return $"{kind}: {swaps.Count} renderers to {Path.GetFileNameWithoutExtension(elitePath)} ({string.Join(", ", swaps.Select(s => s.Item1.name))})";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // The same material in the elite colour, by its name's colour code, when the pack has it; else itself.
    static Material Recolour(Material material, string from, string to)
    {
        if (material == null || !material.name.EndsWith(from))
            return material;
        string path = AssetDatabase.GetAssetPath(material);
        string other = Path.Combine(Path.GetDirectoryName(path), material.name.Substring(0, material.name.Length - from.Length) + to + ".mat").Replace('\\', '/');
        return AssetDatabase.LoadAssetAtPath<Material>(other) ?? material;
    }
}
