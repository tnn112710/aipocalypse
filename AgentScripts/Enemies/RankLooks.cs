using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MB13.Aipocalypse.Core.EnemySystem;
using UnityEditor;
using UnityEngine;

// Ranks in the pack's colours (user, 2026-12-12: green I, blue II, red III, red always the top rank): fills each ranked kind's
// RankLook from the colour prefabs of its vendor model. A renderer takes the materials of the renderer with its name in that
// rank's prefab; one the prefab lacks or leaves empty (a weapon we armed, the Guardian's material-less prefabs) swaps its
// materials by colour code in the name (M_MushroomMinion_Body_Rd -> _Gn) when that material exists. Also drops the kind's
// EliteLook (ranks replace elites). Safe to re-run.
// unity command script run --file AgentScripts/Enemies/RankLooks.cs --entry RankLooks.All
public static class RankLooks
{
    const string Enemies = "Assets/_Game/Content/Enemies/";
    const string Nature = "Assets/_StoreAssets/Characters/NHance/NatureBundle/Prefabs/";

    // Kind, the colour code its own materials end with, and ranks I-III: colour prefab and code.
    static readonly (string Kind, string Own, (string Prefab, string Code)[] Ranks)[] Kinds =
    {
        ("MushroomMinionFighter", "_Rd", new[]
        {
            (Nature + "MushroomMinion/MushroomMinion_Fighter_Gn.prefab", "_Gn"),
            (Nature + "MushroomMinion/MushroomMinion_Fighter_Bl.prefab", "_Bl"),
            (Nature + "MushroomMinion/MushroomMinion_Fighter_Rd.prefab", "_Rd"),
        }),
        ("MushroomMinionArcher", "_Gn", new[]
        {
            (Nature + "MushroomMinion/MushroomMinion_Archer_Gn.prefab", "_Gn"),
            (Nature + "MushroomMinion/MushroomMinion_Archer_Bl.prefab", "_Bl"),
            (Nature + "MushroomMinion/MushroomMinion_Archer_Rd.prefab", "_Rd"),
        }),
        ("MushroomGuardianFighter", "_Or", new[]
        {
            (Nature + "MushroomGuardian/MushroomGuardian_Gn.prefab", "_Gn"),
            (Nature + "MushroomGuardian/MushroomGuardian_Bl.prefab", "_Bl"),
            (Nature + "MushroomGuardian/MushroomGuardian_Rd.prefab", "_Rd"),
        }),
    };

    public static string All()
    {
        var report = new StringBuilder();
        foreach (var k in Kinds)
            report.AppendLine(Build(k.Kind, k.Own, k.Ranks));
        return report.ToString();
    }

    static string Build(string kind, string own, (string Prefab, string Code)[] ranks)
    {
        string path = $"{Enemies}{kind}/{kind}.prefab";
        var named = ranks.Select(r =>
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(r.Prefab) ?? throw new Exception("missing " + r.Prefab);
            return prefab.GetComponentsInChildren<Renderer>(true).GroupBy(x => x.name).ToDictionary(g => g.Key, g => g.First());
        }).ToArray();
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform model = root.transform.Find("Model") ?? throw new Exception(kind + ": no Model child");
            var swaps = new List<(Renderer renderer, Material[][] ranks)>();
            var missing = new List<string>();
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                // Not the night-eye dots (EnemyEyes: their own material, swapped by the brain), nor effects.
                if (renderer is ParticleSystemRenderer || renderer.sharedMaterials.Any(m => m != null && m.shader != null && m.shader.name.Contains("EyeGlow")))
                    continue;
                var perRank = new Material[ranks.Length][];
                for (int r = 0; r < ranks.Length; r++)
                {
                    perRank[r] = named[r].TryGetValue(renderer.name, out Renderer match) && match.sharedMaterials.Length > 0 && match.sharedMaterials.All(m => m != null)
                        ? match.sharedMaterials
                        : renderer.sharedMaterials.Select(m => Recolour(m, own, ranks[r].Code)).ToArray();
                    if (perRank[r].Any(m => m == null))
                        missing.Add($"{renderer.name} rank {r + 1}");
                }
                if (perRank.Any(list => !list.SequenceEqual(renderer.sharedMaterials)))
                    swaps.Add((renderer, perRank));
            }
            if (missing.Count > 0)
                throw new Exception($"{kind}: no material for {string.Join(", ", missing)}");
            if (root.TryGetComponent(out EliteLook elite))
                UnityEngine.Object.DestroyImmediate(elite);
            if (!root.TryGetComponent(out RankLook look))
                look = root.AddComponent<RankLook>();
            var so = new SerializedObject(look);
            SerializedProperty list = so.FindProperty("_swaps");
            list.arraySize = swaps.Count;
            for (int i = 0; i < swaps.Count; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Renderer").objectReferenceValue = swaps[i].renderer;
                SerializedProperty rankList = entry.FindPropertyRelative("Ranks");
                rankList.arraySize = ranks.Length;
                for (int r = 0; r < ranks.Length; r++)
                {
                    SerializedProperty mats = rankList.GetArrayElementAtIndex(r).FindPropertyRelative("List");
                    mats.arraySize = swaps[i].ranks[r].Length;
                    for (int m = 0; m < swaps[i].ranks[r].Length; m++)
                        mats.GetArrayElementAtIndex(m).objectReferenceValue = swaps[i].ranks[r][m];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return $"{kind}: {swaps.Count} renderers in {string.Join(" / ", ranks.Select(r => r.Code.TrimStart('_')))} " +
                $"({string.Join(", ", swaps.Select(s => s.renderer.name + ": " + string.Join("|", s.ranks.Select(x => string.Join("+", x.Select(m => m.name))))))})";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // The same material in another colour, by its name's colour code, when the pack has it; else itself.
    static Material Recolour(Material material, string from, string to)
    {
        if (material == null || !material.name.EndsWith(from) || from == to)
            return material;
        string path = AssetDatabase.GetAssetPath(material);
        string other = Path.Combine(Path.GetDirectoryName(path), material.name.Substring(0, material.name.Length - from.Length) + to + ".mat").Replace('\\', '/');
        return AssetDatabase.LoadAssetAtPath<Material>(other) ?? material;
    }
}
