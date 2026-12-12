// The enemy framework's shared data (user, 2026-12-12: items 115-158) and what of it applies to today's kinds:
//   Data/Enemies/Reactions_Default (the built-in reactions as an asset to tune), Spots_Default (SpotQuery weights for kinds
//   without their own: throwers find spots with a line, high ground scores), Factions (Beasts and Dragons fight; today's
//   Kobolds and Mushrooms have no faction until the user picks one), the ground marker (the lobbed-projectile ring).
//   Today's kinds: ground markers on their big committed blows, attack scores where a situation favours a move, and the
//   rage loop on the Kobold Warchief (the lab's test boss).
// Run: unity command script run --file AgentScripts/Enemies/FrameworkSetup.cs --entry FrameworkSetup.Apply
using System.Collections.Generic;
using System.Text;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Editor.Enemies;
using UnityEditor;
using UnityEngine;

public static class FrameworkSetup
{
    public static string Apply()
    {
        var report = new StringBuilder();
        var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>($"{EnemyKit.Data}/EnemySystemSettings.asset");

        var reactions = EnemyKit.LoadOrCreate<EnemyReactions>($"{EnemyKit.Data}/Reactions_Default.asset");
        if (reactions.Rules.Count == 0)
            reactions.Rules = EnemyReactions.DefaultRules();
        var spots = EnemyKit.LoadOrCreate<SpotWeights>($"{EnemyKit.Data}/Spots_Default.asset");
        var factions = EnemyKit.LoadOrCreate<FactionTable>($"{EnemyKit.Data}/Factions.asset");
        if (factions.Hostile.Count == 0)
            factions.Hostile.Add(new FactionTable.Pair { A = EnemyFaction.Beasts, B = EnemyFaction.Dragons });
        settings.DefaultReactions = reactions;
        settings.DefaultSpots = spots;
        settings.Factions = factions;
        settings.GroundMarker = AssetDatabase.LoadAssetAtPath<PooledEffect>($"{EnemyKit.Shared}/Projectiles/LandingMarker.prefab");
        EnemyKit.Save(reactions, spots, factions, settings);
        report.AppendLine($"settings: reactions {reactions.Rules.Count} rules, spots, factions {factions.Hostile.Count} pair(s), marker {settings.GroundMarker != null}");

        Mark("MushroomGuardianFighter", report, "Double smash", "Ground pound", "Spore pound", "Second pound");
        Mark("MushroomMinionFighter", report, "Charging tackle");
        Mark("KoboldKnight", report, "Overhead smash");
        Mark("KoboldWarchief", report, "Overhead smash");
        Mark("KoboldThief", report, "Leaping strike");

        Score("KoboldThief", "Dagger throw", report, score => score.ByHeight = Curve((-2f, 0.7f), (0f, 1f), (3f, 2.5f)));
        Score("MushroomGuardianFighter", "Ground pound", report, score => score.ByAngle = Curve((0f, 0.6f), (90f, 1f), (180f, 2.5f)));
        Score("MushroomMinionFighter", "Charging tackle", report, score => score.ByDistance = Curve((3f, 0.6f), (5f, 1.4f), (7f, 1f)));

        string folder = $"{EnemyKit.Enemies}/KoboldWarchief";
        var warchief = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{folder}/KoboldWarchief.asset");
        if (warchief != null && warchief.Rage == null)
        {
            var rage = EnemyKit.LoadOrCreate<RageSettings>($"{folder}/KoboldWarchief_Rage.asset");
            rage.GainPerHealthShare = 2.5f;
            rage.EnragedTime = 12f;
            rage.TiredTime = 6f;
            warchief.Rage = rage;
            EnemyKit.Save(rage, warchief);
            report.AppendLine("KoboldWarchief: rage loop");
        }
        return report.ToString();
    }

    static void Mark(string kind, StringBuilder report, params string[] attacks) =>
        Edit(kind, report, attacks, attack => attack.MarksGround = true, "marks ground");

    static void Score(string kind, string attack, StringBuilder report, System.Action<AttackScore> set) =>
        Edit(kind, report, new[] { attack }, a => set(a.Score), "scored");

    static void Edit(string kind, StringBuilder report, string[] names, System.Action<EnemyAttack> change, string what)
    {
        var melee = AssetDatabase.LoadAssetAtPath<MeleeSettings>($"{EnemyKit.Enemies}/{kind}/{kind}_Melee.asset");
        if (melee == null)
        {
            report.AppendLine($"{kind}: no melee settings");
            return;
        }
        var done = new List<string>();
        foreach (EnemyAttack attack in melee.Attacks)
            if (System.Array.IndexOf(names, attack.Name) >= 0)
            {
                change(attack);
                done.Add(attack.Name);
            }
        EnemyKit.Save(melee);
        report.AppendLine($"{kind}: {what} {string.Join(", ", done)}");
    }

    static AnimationCurve Curve(params (float x, float y)[] keys)
    {
        var curve = new AnimationCurve();
        foreach ((float x, float y) in keys)
            curve.AddKey(new Keyframe(x, y));
        return curve;
    }
}
