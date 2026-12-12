using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.WeaponSystem;
using UnityEditor;
using UnityEngine;

// Refreshes the "Built kinds" table of docs/technicals/ENEMY_STATS.md from the enemy assets (user, 2026-12-12: one table of
// every enemy's main stats, with a column to mark which go into the game): each kind's size, ranks, health, damage, run
// speed, the reference rifle's body-hit kill time and loot, per rank for ranked kinds. The "In game" column is the user's:
// kept by kind name. Everything outside the markers is hand-written and left alone.
// unity command script run --file AgentScripts/Enemies/EnemyStatsTable.cs --entry EnemyStatsTable.Write
public static class EnemyStatsTable
{
    const string Doc = "docs/technicals/ENEMY_STATS.md";
    const string Start = "<!-- built:start -->", End = "<!-- built:end -->";
    const string SettingsPath = "Assets/_Game/Data/Enemies/EnemySystemSettings.asset";

    public static string Write()
    {
        string path = Path.Combine(Directory.GetCurrentDirectory(), Doc);
        string text = File.Exists(path) ? File.ReadAllText(path) : "";
        int from = text.IndexOf(Start), to = text.IndexOf(End);
        if (from < 0 || to < from)
            return $"{Doc}: no {Start} ... {End} markers";
        Dictionary<string, string> marks = Marks(text.Substring(from, to - from));
        var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>(SettingsPath);
        GunDefinition gun = settings != null ? settings.ReferenceGun : null;

        var rows = new StringBuilder();
        rows.AppendLine(Start);
        rows.AppendLine($"| Kind | Height (m) | Rank | HP | Damage / hit | Run (m/s) | {(gun != null ? gun.name : "Rifle")} body kill (s) | Loot rolls | Moves | In game |");
        rows.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        int count = 0;
        foreach ((EnemyDefinition definition, GameObject prefab) in Kinds())
        {
            count++;
            string mark = marks.TryGetValue(definition.name, out string kept) ? kept : "no";
            float health = definition.BaseStat(EnemyStat.MaxHealth), damage = definition.BaseStat(EnemyStat.AttackDamage);
            float run = definition.BaseStat(EnemyStat.MoveSpeed) * (definition.Melee != null ? definition.Melee.ChaseSpeedMultiplier : 1f);
            float height = Height(prefab);
            Vector2 size = definition.SizeRange.x > 0f && definition.SizeRange.y > 0f ? definition.SizeRange : Vector2.one;
            if (definition.Ranks == null)
            {
                string elite = definition.Elite != null ? $" (elite {definition.Elite.Chance:P0}: HP ×{definition.Elite.HealthMultiplier}, dmg ×{definition.Elite.DamageMultiplier})" : "";
                rows.AppendLine($"| {definition.name} | {Range(height * size.x, height * size.y)} | —{elite} | {health:0} | {damage:0} | {run:0.#} | {Kill(health, gun)} | " +
                    $"{definition.LootRolls} | {Moves(definition, 0)} | {mark} |");
                continue;
            }
            for (int rank = 1; rank <= EnemyRankSettings.Count; rank++)
            {
                EnemyRankSettings.Rank row = definition.Ranks.Get(rank);
                float hp = health * row.HealthMultiplier;
                string name = rank == 1 ? definition.name : "";
                rows.AppendLine($"| {name} | {Range(height * size.x * row.Scale, height * size.y * row.Scale)} | {EnemyRankSettings.Numeral(rank)} ({row.Weight:0}) | {hp:0} | " +
                    $"{damage * row.DamageMultiplier:0} | {run * row.SpeedMultiplier:0.#} | {Kill(hp, gun)} | {definition.LootRolls + row.ExtraLootRolls} | " +
                    $"{Moves(definition, rank)} | {(rank == 1 ? mark : "")} |");
            }
        }
        rows.Append(End);
        File.WriteAllText(path, text.Substring(0, from) + rows + text.Substring(to + End.Length));
        return $"{Doc}: {count} built kinds";
    }

    // Kind name → its "In game" cell, from the old table.
    static Dictionary<string, string> Marks(string table)
    {
        var marks = new Dictionary<string, string>();
        foreach (string line in table.Split('\n'))
        {
            string[] cells = line.Split('|').Select(c => c.Trim()).ToArray();
            if (cells.Length < 4 || string.IsNullOrEmpty(cells[1]) || cells[1] == "Kind" || cells[1].StartsWith("---"))
                continue;
            marks[cells[1]] = cells[cells.Length - 2];
        }
        return marks;
    }

    static IEnumerable<(EnemyDefinition, GameObject)> Kinds() =>
        AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Content/Enemies" })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p != null && p.TryGetComponent(out EnemyBrain brain) && brain.Definition != null)
            .Select(p => (p.GetComponent<EnemyBrain>().Definition, p))
            .GroupBy(k => k.Definition).Select(g => g.First())
            .OrderBy(k => k.Definition.Boss != null).ThenBy(k => k.Definition.name);

    // Height of the prefab as built (its scale, no size roll): the top of its body's visible skinned meshes (not what it holds)
    // in its idle's first frame, baked (their bounds are the vendor's, often far too big), in a preview scene so the open
    // scene isn't touched.
    static float Height(GameObject prefab)
    {
        GameObject instance = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
        try
        {
            instance.transform.position = Vector3.zero;
            Animator animator = instance.GetComponentInChildren<Animator>();
            AnimationClip idle = animator != null && animator.runtimeAnimatorController != null
                ? animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("idle"))
                : null;
            if (idle != null)
                idle.SampleAnimation(animator.gameObject, 0f);
            float top = 0f;
            var mesh = new Mesh();
            foreach (SkinnedMeshRenderer skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (skin.name.StartsWith("EyeGlow") || skin.sharedMesh == null || Held.Any(h => skin.name.Contains(h)))
                    continue;
                skin.BakeMesh(mesh, true);
                foreach (Vector3 vertex in mesh.vertices)
                    top = Mathf.Max(top, skin.transform.TransformPoint(vertex).y);
            }
            Object.DestroyImmediate(mesh);
            // Unanimated kinds (placeholders of primitives): the top of their plain meshes.
            if (top <= 0f)
                foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>(false))
                    if (!renderer.name.StartsWith("EyeGlow"))
                        top = Mathf.Max(top, renderer.bounds.max.y);
            return top;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(instance);
        }
    }

    // Meshes it holds, not part of its height.
    static readonly string[] Held = { "Bow", "Arrow", "Spear", "Sword", "Shield", "Axe", "Dagger", "Staff", "Weapon" };

    static string Range(float low, float high) => Mathf.Abs(high - low) < 0.05f ? $"{low:0.0#}" : $"{low:0.0#}–{high:0.0#}";

    static string Kill(float health, GunDefinition gun) =>
        gun != null && gun.Fire.Damage > 0f ? $"{(Mathf.Ceil(health / gun.Fire.Damage) - 1f) * gun.Fire.SecondsPerShot:0.0}" : "—";

    // Its attacks at `rank` (0 = unranked): names, a follow-up shown as "a → b".
    static string Moves(EnemyDefinition definition, int rank)
    {
        if (definition.Melee == null || definition.Melee.Attacks.Count == 0)
            return "—";
        IEnumerable<EnemyAttack> used = definition.Melee.Attacks.Where(a => a.Kind != AttackKind.Maneuver && a.Weight > 0f && a.UsedAt(rank));
        return string.Join(", ", used.Select(a => Chain(definition.Melee.Attacks, a, rank)));
    }

    static string Chain(List<EnemyAttack> attacks, EnemyAttack attack, int rank)
    {
        string name = attack.Name.ToLowerInvariant();
        for (int i = 0; i < 3 && !string.IsNullOrEmpty(attack.FollowUp) && attack.FollowUpChanceAt(rank) > 0f; i++)
        {
            float chance = attack.FollowUpChanceAt(rank);
            attack = attacks.FirstOrDefault(a => a.Name == attack.FollowUp && a.UsedAt(rank));
            if (attack == null)
                break;
            name += chance < 1f ? $" → ({chance:P0}) {attack.Name.ToLowerInvariant()}" : $" → {attack.Name.ToLowerInvariant()}";
        }
        return Regex.Replace(name, @"\|", "/");
    }
}
