using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.EnemySystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The Kobolds' combat kits (user's picks, 2026-12-09: survival hunt, durable and deadly), safe to re-run. Seeds the stat and
// melee assets (the source of truth afterwards: tune them in the Inspector, re-run only to reset):
//   Knight  — the shield guard: walks in behind its shield and waits its turn; jab, stepping slash, shield-bash charge (4 m),
//             overhead smash. Losing the shield (ArmorPlate, KoboldHitZones) makes it attack faster.
//   Warrior — the lancer: circles at 4.5-6.5 m, dodges when aimed at, lunges 3 m from range; thrust and wide sweep up close.
//   Morale  — the Knight leads (its death routs the others near it); the Warrior flees below 20% health, the Thief below 30%.
//   Thief   — the skirmisher and pinner: circles at 6-10 m at a run, throws daggers from 7-16 m, darts in for a slash, twin
//             slash or leaping strike and backs off after each; dodges when aimed at.
// Clip numbers are the attack lines of each animspec (AgentScripts/Characters/Kobolds); timings measured by Clips().
// Also makes the dagger (Content/Enemies/_Shared/Projectiles: Dagger.prefab, Dagger_Projectile, KoboldThief_Throw) and sets each
// prefab's EnemyAnimator attack count and the Thief's launch point.
// unity command script run --file AgentScripts/Enemies/KoboldCombatKits.cs --entry KoboldCombatKits.All
public static class KoboldCombatKits
{
    const string Enemies = "Assets/_Game/Content/Enemies/";
    const string Projectiles = Enemies + "_Shared/Projectiles/";
    const string Pack = "Assets/_StoreAssets/Characters/NHance/KoboldPack/";

    static EnemyAttack A(string name, int clip, Vector2 range, float windUp, float windUpClip, float hit, float duration, float recovery,
        float cooldown, float damage, float reach, float arc, float weight, float lunge = 0f, AttackToken token = AttackToken.Melee,
        bool interruptible = true, bool retreat = false) => new()
        {
            Name = name, Kind = AttackKind.Strike, Clip = clip, Range = range, WindUp = windUp, WindUpClip = windUpClip, HitTime = hit,
            Duration = duration, Recovery = recovery, Cooldown = cooldown, DamageScale = damage, Reach = reach, Arc = arc, Weight = weight,
            Lunge = lunge, Token = token, Interruptible = interruptible, Retreat = retreat,
        };

    static EnemyAttack Dodge(int clip, float duration, float back, float side, float weight = 1f) => new()
    {
        Name = "Dodge", Kind = AttackKind.Maneuver, Clip = clip, Range = new Vector2(0f, 30f), WindUp = 0f, WindUpClip = 0f, HitTime = 0f,
        Duration = duration, Recovery = 0.1f, Cooldown = 0f, Back = back, Side = side, Weight = weight,
    };

    public static string All()
    {
        var report = new StringBuilder();
        RangedSettings throwing = Dagger(report);

        Kit(report, "KoboldKnight", health: 400f, damage: 22f, attacks: new List<EnemyAttack>
        {
            A("Jab", 0, new(0f, 1.8f), 0.6f, 0.12f, 0.25f, 1f, 0.35f, 1.2f, 1f, 2.2f, 100f, 3f),
            A("Stepping slash", 1, new(1.4f, 3f), 0.7f, 0.12f, 0.28f, 1f, 0.5f, 3f, 1.3f, 2.3f, 90f, 2f, lunge: 1.2f),
            A("Shield bash", 2, new(3.5f, 6.5f), 0.9f, 0.2f, 0.53f, 1.33f, 1.2f, 6f, 1.2f, 2f, 70f, 2f, lunge: 4f, token: AttackToken.Charge, interruptible: false),
            A("Overhead smash", 3, new(0f, 2.4f), 1f, 0.85f, 1.17f, 2f, 0.8f, 5f, 1.8f, 2.4f, 80f, 1f, lunge: 1f, interruptible: false),
        }, melee =>
        {
            melee.CircleBand = Vector2.zero;
            melee.HoldDistance = 3.2f;
            melee.EngageRadius = 6f;
            melee.GuardedApproachMultiplier = 1.1f;
            melee.GuardBrokenMultiplier = 1.35f;
            melee.DodgeChance = 0f;
            melee.AttackCooldown = 0.4f;
            melee.PersonalSpace = 1.1f;
            melee.Leads = true;
            melee.RoutTime = 4f;
            melee.FleeBelow = 0f;
        }, attackClips: 4, threat: 3f);

        Kit(report, "KoboldWarrior", health: 300f, damage: 20f, attacks: new List<EnemyAttack>
        {
            A("Thrust", 0, new(0f, 2.6f), 0.7f, 0.25f, 0.4f, 1.33f, 0.5f, 1.6f, 1f, 3f, 60f, 2f, lunge: 0.5f),
            A("Sweep", 1, new(0f, 2.4f), 0.65f, 0.2f, 0.38f, 1.33f, 0.6f, 3f, 1.1f, 2.6f, 150f, 1f, lunge: 0.7f),
            A("Lunge", 2, new(3.2f, 6.2f), 0.8f, 0.2f, 0.56f, 1.33f, 1.3f, 4.5f, 1.5f, 3f, 50f, 3f, lunge: 3.2f, token: AttackToken.Charge, interruptible: false),
            Dodge(3, 1f, 1.6f, 1.2f),
        }, melee =>
        {
            melee.CircleBand = new Vector2(4.5f, 6.5f);
            melee.Hesitation = new Vector2(0.4f, 1f);
            melee.CircleStep = 45f;
            melee.CircleSpeedMultiplier = 1.1f;
            melee.EngageRadius = 8f;
            melee.DodgeChance = 0.6f;
            melee.DodgeCooldown = 3f;
            melee.RetreatTime = 1.4f;
            melee.PressTime = 3.5f;
            melee.AttackCooldown = 0.5f;
            melee.PersonalSpace = 1.3f;
            melee.FleeBelow = 0.2f;
            melee.FleeTime = 2.5f;
        }, attackClips: 4, threat: 2f);

        Kit(report, "KoboldThief", health: 150f, damage: 10f, attacks: new List<EnemyAttack>
        {
            A("Slash", 0, new(0f, 1.6f), 0.45f, 0.12f, 0.29f, 1.23f, 0.2f, 1f, 1f, 2f, 120f, 2f, retreat: true),
            A("Twin slash", 1, new(1f, 2.8f), 0.5f, 0.15f, 0.44f, 1.67f, 0.4f, 3f, 1.4f, 2.2f, 110f, 2f, lunge: 1f, retreat: true),
            A("Leaping strike", 2, new(3f, 5.5f), 0.6f, 0.2f, 0.56f, 1.47f, 0.8f, 5f, 1.6f, 2.2f, 90f, 2f, lunge: 2.5f, token: AttackToken.Charge, interruptible: false, retreat: true),
            new EnemyAttack
            {
                Name = "Dagger throw", Kind = AttackKind.Throw, Clip = 3, Range = new Vector2(7f, 16f), WindUp = 0.6f, WindUpClip = 0.3f, HitTime = 0.68f,
                Duration = 1f, Recovery = 0.3f, Cooldown = 4f, DamageScale = 1.5f, Weight = 2f, Token = AttackToken.Ranged, Throw = throwing,
            },
            Dodge(4, 1.23f, 1.5f, 1.5f),
        }, melee =>
        {
            melee.CircleBand = new Vector2(6f, 10f);
            melee.Hesitation = new Vector2(0.25f, 0.7f);
            melee.CircleStep = 60f;
            melee.CircleSpeedMultiplier = 5f;
            melee.EngageRadius = 10f;
            melee.DodgeChance = 0.9f;
            melee.DodgeCooldown = 2.5f;
            melee.RetreatTime = 1.8f;
            melee.AttackCooldown = 0.3f;
            melee.PersonalSpace = 0.9f;
            melee.FleeBelow = 0.3f;
            melee.FleeTime = 3f;
        }, attackClips: 5, threat: 1.5f, launchBone: HumanBodyBones.RightHand);
        return report.ToString();
    }

    static void Kit(StringBuilder report, string kind, float health, float damage, List<EnemyAttack> attacks, Action<MeleeSettings> style,
        int attackClips, float threat, HumanBodyBones launchBone = HumanBodyBones.LastBone)
    {
        var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{Enemies}{kind}/{kind}.asset") ?? throw new Exception("no definition " + kind);
        definition.Threat = threat;
        definition.SetBaseStat(EnemyStat.MaxHealth, health);
        definition.SetBaseStat(EnemyStat.AttackDamage, damage);
        EditorUtility.SetDirty(definition);
        AssetDatabase.SaveAssetIfDirty(definition);

        MeleeSettings melee = definition.Melee ?? throw new Exception("no melee settings " + kind);
        melee.Attacks = attacks;
        style(melee);
        EditorUtility.SetDirty(melee);
        AssetDatabase.SaveAssetIfDirty(melee);

        string path = $"{Enemies}{kind}/{kind}.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var animator = root.GetComponent<EnemyAnimator>();
            var so = new SerializedObject(animator);
            so.FindProperty("_attacks").intValue = attackClips;
            if (launchBone != HumanBodyBones.LastBone)
                so.FindProperty("_launchPoint").objectReferenceValue = animator.Animator.GetBoneTransform(launchBone);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        report.AppendLine($"{kind}: {health} HP, {damage} damage, {attacks.Count} attacks ({string.Join(", ", attacks.Select(a => a.Name))}), {attackClips} clips");
    }

    // The Thief's throwing dagger: the Kobold sword mesh on a copy of the spear projectile, and its throw settings.
    static RangedSettings Dagger(StringBuilder report)
    {
        string prefabPath = Projectiles + "Dagger.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            AssetDatabase.CopyAsset(Projectiles + "Spear.prefab", prefabPath);
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                if (child.name != "Trail")
                    Object.DestroyImmediate(child.gameObject);
            var mesh = AssetDatabase.LoadAllAssetsAtPath(Pack + "Meshes/Weapons/Sword_1H_Kobold.fbx").OfType<Mesh>().FirstOrDefault()
                ?? throw new Exception("no sword mesh");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Pack + "Materials/Weapons/M_Sword_1H_Kobold_Gn.mat");
            var model = new GameObject("Dagger_Model", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(root.transform, false);
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            model.GetComponent<MeshRenderer>().sharedMaterial = material;
            model.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // The blade's long axis onto +Z (the flight direction), tip first: the mesh's far end from its grip (its origin).
            Bounds b = mesh.bounds;
            Vector3 size = b.size;
            Vector3 axis = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
            if (Vector3.Dot(b.center, axis) < 0f)
                axis = -axis;
            const float scale = 0.6f;
            model.transform.localRotation = Quaternion.FromToRotation(axis, Vector3.forward);
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = -(model.transform.localRotation * (b.center * scale));
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        string projectilePath = Projectiles + "Dagger_Projectile.asset";
        if (AssetDatabase.LoadAssetAtPath<ProjectileDefinition>(projectilePath) == null)
            AssetDatabase.CopyAsset(Projectiles + "Spear_Projectile.asset", projectilePath);
        var projectile = AssetDatabase.LoadAssetAtPath<ProjectileDefinition>(projectilePath);
        projectile.Visual = AssetDatabase.LoadAssetAtPath<PooledEffect>(prefabPath);
        projectile.Radius = 0.1f;
        projectile.Knockback = 1f;
        EditorUtility.SetDirty(projectile);
        AssetDatabase.SaveAssetIfDirty(projectile);

        string throwPath = Enemies + "KoboldThief/KoboldThief_Throw.asset";
        var throwing = AssetDatabase.LoadAssetAtPath<RangedSettings>(throwPath);
        if (throwing == null)
        {
            throwing = ScriptableObject.CreateInstance<RangedSettings>();
            AssetDatabase.CreateAsset(throwing, throwPath);
        }
        throwing.Projectile = projectile;
        throwing.MaxRange = 18f;
        throwing.MinRange = 4f;
        throwing.StraightSpeed = 22f;
        throwing.LobAngle = new Vector2(25f, 40f);
        throwing.MaxLobSpeed = 25f;
        throwing.AimHeight = 1.2f;
        EditorUtility.SetDirty(throwing);
        AssetDatabase.SaveAssetIfDirty(throwing);
        report.AppendLine($"dagger: {prefabPath}, {projectilePath}, {throwPath}");
        return throwing;
    }

    // Each attack clip's length and when the weapon hand moves fastest (the blow), and how far the clip carries the hips (the
    // lunge the body must make, since enemies don't use root motion).
    public static string Clips()
    {
        var report = new StringBuilder();
        Measure(report, "Meshes/KoboldKnight/Kobold_Knight.fbx", "Prefabs/KoboldKnight/Kobold_Knight_Bk.prefab",
            "Combat_Defend_Attack", "Combat_Defend_Attack01", "Combat_Defend_ShieldBash", "Combat_Defend_AttackSpecial");
        Measure(report, "Meshes/KoboldWarrior/Kobold_Warrior.fbx", "Prefabs/KoboldWarrior/Kobold_Warrior_Rd.prefab",
            "Combat_2HL_Attack", "Combat_2HL_Attack02", "Combat_2HL_AttackSpecial", "Combat_2HL_Dodge");
        Measure(report, "Meshes/KoboldThief/Kobold_Thief.fbx", "Prefabs/KoboldThief/Kobold_Thief_Gn.prefab",
            "Combat_1H_Attack", "Combat_1H_AttackDual01", "Combat_1H_AttackSpecial", "Spell_Unarmed_Forward_Start", "Combat_Defend_Dodge");
        return report.ToString();
    }

    static void Measure(StringBuilder report, string fbx, string prefabPath, params string[] clips)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(Pack + fbx).OfType<AnimationClip>().ToDictionary(c => c.name);
        var preview = new PreviewRenderUtility();
        try
        {
            GameObject go = preview.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(Pack + prefabPath));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Animator animator = go.GetComponentInChildren<Animator>();
            if (!animator.hasTransformHierarchy)
                AnimatorUtility.DeoptimizeTransformHierarchy(animator.gameObject);
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand), hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            foreach (string name in clips)
            {
                AnimationClip clip = all[name];
                const int steps = 60;
                Vector3 last = default, firstHip = default;
                float fastest = 0f, at = 0f;
                for (int i = 0; i <= steps; i++)
                {
                    float t = clip.length * i / steps;
                    clip.SampleAnimation(go, t);
                    Vector3 position = hand.position - go.transform.position;
                    if (i == 0)
                        firstHip = hips.position;
                    else if ((position - last).magnitude > fastest)
                    {
                        fastest = (position - last).magnitude;
                        at = t;
                    }
                    last = position;
                }
                report.AppendLine($"{name}: {clip.length:0.00} s, blow at {at:0.00} s, travels {(hips.position - firstHip).z:0.00} m");
            }
        }
        finally
        {
            preview.Cleanup();
        }
    }
}
