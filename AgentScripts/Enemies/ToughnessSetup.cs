using System.Text;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.WeaponSystem;
using UnityEditor;
using UnityEngine;

// Toughness data for the Kobolds (EnemyToughnessTests checks it): each kind's KillTime band and loot rolls, the reference
// rifle, the 2.5 × head hitbox (headshots pay), and the Thief ducking into cover when shot.
// Run: unity command script run --file AgentScripts/Enemies/ToughnessSetup.cs --entry ToughnessSetup.Apply
public static class ToughnessSetup
{
    const string Enemies = "Assets/_Game/Content/Enemies/";
    const float HeadMultiplier = 2.5f;

    static readonly (string Name, Vector2 KillTime, int LootRolls)[] Kinds =
    {
        ("KoboldThief", new Vector2(0.5f, 1f), 1),
        ("KoboldWarrior", new Vector2(1f, 2f), 2),
        ("KoboldKnight", new Vector2(1.5f, 3f), 3),
        ("KoboldWarchief", new Vector2(5f, 10f), 5),
    };

    public static string Apply()
    {
        var report = new StringBuilder();
        var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>("Assets/_Game/Data/Enemies/EnemySystemSettings.asset");
        settings.ReferenceGun = AssetDatabase.LoadAssetAtPath<GunDefinition>("Assets/_Game/Content/Weapons/AK47/AK47.asset");
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
        report.Append($"reference gun {settings.ReferenceGun?.name}; ");
        foreach (var (name, killTime, rolls) in Kinds)
        {
            var kind = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{Enemies}{name}/{name}.asset");
            if (kind == null)
            {
                report.Append($"{name}: no definition; ");
                continue;
            }
            kind.KillTime = killTime;
            kind.LootRolls = rolls;
            EditorUtility.SetDirty(kind);
            AssetDatabase.SaveAssetIfDirty(kind);
            report.Append($"{name}: band {killTime}, {rolls} loot rolls; ");
        }
        var thief = AssetDatabase.LoadAssetAtPath<MeleeSettings>($"{Enemies}KoboldThief/KoboldThief_Melee.asset");
        thief.CoverWhenShot = 2.5f;
        EditorUtility.SetDirty(thief);
        AssetDatabase.SaveAssetIfDirty(thief);
        foreach (string name in new[] { "KoboldKnight", "KoboldWarrior", "KoboldThief" })
        {
            string path = $"{Enemies}{name}/{name}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            int heads = 0;
            foreach (Hitbox box in root.GetComponentsInChildren<Hitbox>(true))
                if (box.Zone == HitZone.Head)
                {
                    box.Configure(HitZone.Head, HeadMultiplier, true);
                    heads++;
                }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            report.Append($"{name}: {heads} head ×{HeadMultiplier}; ");
        }
        return report.ToString();
    }
}
