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
// RankLooks.Auras adds each kind's top-rank aura (a RankAura child: motes drifting up round the body in its rank III colour).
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

    // Kind, and its aura's two colours (rank III's).
    static readonly (string Kind, Color From, Color To)[] AuraColours =
    {
        ("MushroomMinionFighter", new Color(1f, 0.32f, 0.22f, 0.75f), new Color(1f, 0.62f, 0.3f, 0.6f)),
        ("MushroomMinionArcher", new Color(1f, 0.32f, 0.22f, 0.75f), new Color(1f, 0.62f, 0.3f, 0.6f)),
        ("MushroomGuardianFighter", new Color(1f, 0.32f, 0.22f, 0.75f), new Color(1f, 0.62f, 0.3f, 0.6f)),
    };
    static readonly string[] Held = { "Bow", "Arrow", "Spear", "Sword", "Shield", "Axe", "Dagger", "Staff", "Weapon" };
    const string SporeWisps = "Assets/_Game/Content/Enemies/_Shared/Effects/SporeWisps.prefab";

    public static string Auras()
    {
        var wisps = AssetDatabase.LoadAssetAtPath<GameObject>(SporeWisps) ?? throw new Exception("missing " + SporeWisps);
        Material material = wisps.GetComponentInChildren<ParticleSystemRenderer>(true)?.sharedMaterial ?? throw new Exception("no wisp material");
        var report = new StringBuilder();
        foreach (var k in AuraColours)
            report.AppendLine(Aura(k.Kind, k.From, k.To, material));
        return report.ToString();
    }

    // A RankAura child on the entity prefab (rebuilt if there): a looping, world-space particle system over the body's bounds,
    // off by default (RankLook turns it on at the top rank).
    static string Aura(string kind, Color from, Color to, Material material)
    {
        string path = $"{Enemies}{kind}/{kind}.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!root.TryGetComponent(out RankLook look))
                throw new Exception(kind + ": no RankLook (run All)");
            Transform old = root.transform.Find("RankAura");
            if (old != null)
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            // The body's height, measured on a throwaway copy (posing this one would save the idle pose into the prefab).
            (float bottom, float top) = Measure(path, kind);
            float height = top - bottom;
            float radius = height * 0.3f;
            Vector3 centre = new(0f, (top + bottom) * 0.5f, 0f);

            var go = new GameObject("RankAura");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = centre;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f * height, 0.1f * height);
            main.startColor = new ParticleSystem.MinMaxGradient(from, to);
            main.gravityModifier = -0.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 40;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 9f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            shape.radiusThickness = 0.3f;
            shape.scale = new Vector3(1f, 1f, Mathf.Max(1f, height / (2f * shape.radius)));
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.SetActive(false);

            var so = new SerializedObject(look);
            so.FindProperty("_topRankAura").objectReferenceValue = go;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return $"{kind}: aura {height:0.00} m tall, radius {shape.radius:0.00} at {centre}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Bottom and top (root space) of a prefab's skinned meshes in its idle pose, from their baked meshes (a renderer's bounds
    // are far too loose); held meshes and eye dots left out, as EnemyStatsTable measures. Never saved.
    static (float Bottom, float Top) Measure(string path, string kind)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
            var baked = new Mesh();
            Animator animator = root.GetComponentInChildren<Animator>();
            AnimationClip idle = animator != null && animator.runtimeAnimatorController != null
                ? animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("idle"))
                : null;
            if (idle != null)
                idle.SampleAnimation(animator.gameObject, 0f);
            foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (skin.name.StartsWith("EyeGlow") || skin.sharedMesh == null || Held.Any(h => skin.name.Contains(h)))
                    continue;
                skin.BakeMesh(baked, true);
                foreach (Vector3 vertex in baked.vertices)
                {
                    float y = root.transform.InverseTransformPoint(skin.transform.TransformPoint(vertex)).y;
                    bottom = Mathf.Min(bottom, y);
                    top = Mathf.Max(top, y);
                }
            }
            UnityEngine.Object.DestroyImmediate(baked);
            if (top <= bottom)
                throw new Exception(kind + ": no skinned mesh");
            return (bottom, top);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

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
