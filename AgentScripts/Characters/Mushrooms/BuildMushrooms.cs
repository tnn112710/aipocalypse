// Builds the Mushroom folk (NHance Nature Bundle; user, 2026-12-11) as fightable enemies on the current enemy system, the
// same way BuildKobolds and KoboldCombatKits build the Kobolds:
//   Mushroom Minion Fighter  — bare fists, a small rusher in pairs: circles close, darts in for a hook, a cross or a lunging
//                              punch, presses a short exchange, dodges when aimed at.
//   Mushroom Minion Archer   — a bow: keeps 12-18 m away and shoots arrows (arcing past cover), backs off and dodges when rushed.
//   Mushroom Guardian Fighter— heavy melee, higher damage: walks straight in and keeps swinging (hook, backhand, uppercut, a
//                              two-handed smash, a ground pound all round it, a lunging uppercut from range); its cap takes
//                              bullets badly (armour), its face doesn't; it leads (its death routs the minions near it).
// Sizes (user, 2026-12-11): the minions 1.2-1.4 m to the top of the cap, the Guardian 1.7 m (0.94). Ranks (user, 2026-12-12:
// I green, II blue, III red; EnemyRankSettings, colours by AgentScripts/Enemies/RankLooks.cs) grow them: a rank I minion is
// 1.2-1.3 m (body scale 0.756 x a 0.92-1.0 roll per life, EnemyDefinition.SizeRange), x1.12 at II, x1.25 at III; the Guardian
// 1.7 / 1.9 / 2.1 m. Each rank adds a move (EnemyAttack.Ranks, FollowUp): the Fighter's hook flows into a cross (I: half
// the time), then a finishing hook (II), and a charging tackle (III); the Archer's arrows lead the target from II and loose a
// three-arrow volley at III; the Guardian's ground pound leaves a spore cloud from II and pounds twice at III.
// Order:
//   1. BuildMushrooms.BowCarry (the Archer's bow-carry clip and mask its animspec's grip layer uses; needs its model, so on a
//      fresh checkout run All once first)
//   2. CharacterKit.BuildLocomotionController for each AgentScripts/Characters/Mushrooms/<Name>.animspec.txt
//   3. unity command script run --file AgentScripts/Characters/Mushrooms/BuildMushrooms.cs --entry BuildMushrooms.All
// The stats are tuned in the kind's ScriptableObjects afterwards (<Name>.asset, <Name>_Melee.asset, <Name>_Sounds.asset,
// the Archer's <Name>_Shot.asset): the tables below only seed them when they're created; `--args '[true]'` writes them again.
// Re-running upgrades the prefabs in place (LoadPrefabContents keeps file IDs); model prefabs are only created when missing.
// Voices (user, 2026-12-11: "find better voices"): MushroomMinion_* (small chittering creature, Olivier Girardot Monster SFX
// Pack) for both minions, MushroomGuardian_* (woody treant and behemoth, AAR Creature Pack), built by Voices().
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.LocalizationSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using MB13.Aipocalypse.Editor.Localization;
using Pathfinding;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BuildMushrooms
{
    const string Enemies = "Assets/_Game/Content/Enemies";
    const string Template = Enemies + "/WanderCapsule/WanderCapsule.prefab";
    const string MeleeTree = Enemies + "/_Shared/Melee.asset";
    const string Projectiles = Enemies + "/_Shared/Projectiles/";
    const string Data = "Assets/_Game/Data/Enemies";
    const string Pack = "Assets/_StoreAssets/Characters/NHance/NatureBundle/";
    const string Audio = "Assets/_Game/Data/Audio/";
    const string Loot = "Assets/_Game/Data/Loot/EnemyLoot.asset";
    const string EyeMaterial = Enemies + "/_Shared/EyeGlow/EyeGlow_Kobold.mat";
    const float HeadMultiplier = 2.5f, LimbMultiplier = 0.75f;

    sealed class Kind
    {
        public string Name, Vendor;
        // Body scale of the entity root (the unscaled model's height is about 1.72 m to the minion's cap, 1.81 m to the
        // Guardian's) and the per-life size roll on top of it.
        public float BodyScale = 1f;
        public Vector2 SizeRange = Vector2.one;
        // Hit colliders in the unscaled model's metres (root space): the body capsule from BodyBottom up to BodyTop, the
        // critical face sphere on the head bone (offset in bind-pose world axes), the cap box on the cap bone.
        public float BodyBottom, BodyTop, BodyRadius;
        public Vector3 FaceOffset;
        public float FaceRadius, LegRadius;
        public string CapBone;
        public Vector3 CapCentre, CapSize;
        // Cap hits: Body (the minions': their cap is the biggest thing to hit, so the small face is the only critical) or Armor
        // (the Guardian's cap shrugs bullets off).
        public HitZone CapZone = HitZone.Body;
        public float CapMultiplier = 1f;
        // A cap that cracks (user, 2026-12-12: item 93): damage on it (after CapMultiplier) that breaks it, 0 = never. Broken, it
        // reels for CapStagger s (glowing: the finisher can take it), stays on, and hits there deal CapExposed as a weak spot.
        public float CapBreak;
        public float CapStagger = 2.5f;
        public float CapExposed = 1.6f;
        // In the world: agent radius (m), turn speeds (°/s).
        public float AgentRadius = 0.4f, TurnSpeed = 360f, TurnInPlace = 200f, DefinitionTurnSpeed;
        public float Health, Speed, Damage, Threat = 1f;
        public Vector2 KillTime, KillTimeII, KillTimeIII;
        // Its rank table in Data/Enemies (EnemyRanks: the minions; EnemyRanks_Heavy: big ones, already tough, grow less;
        // EnemyRanks_Ranged: shooters that keep away and dodge, grow less).
        public string Ranks = "EnemyRanks";
        // The most one melee blow deals (EnemyDefinition.MaxBlowDamage); 0 = no cap.
        public float MaxBlow;
        public int LootRolls = 1, Fidgets = 1, AttackClips;
        public string Reaction = "Medium";
        public float AppearTime = 1.2f, StrideLength = 0.8f;
        public float Approach, Chase;
        public bool HideBow;
        // The Archer: its arrow shows only while it draws (EnemyAnimator._drawHeldProjectile), and its grip layer (the bow turned
        // upright in the hand, BowCarry) lets go for the shot.
        public bool NockedArrow;
        public int[] GripFreeAttacks = Array.Empty<int>();
        public HumanBodyBones LaunchBone = HumanBodyBones.LastBone;
        // Left where it dies (a spore burst; EnemyDefinition.DeathHazard), by name in Content/Enemies/_Shared/Hazards.
        public string DeathHazard;
        // Its voice set (Data/Audio/Enemies/<Voice>_Attack / _Hurt / _Shout / _Death, Voices()).
        public string Voice;
        public Func<RangedSettings, List<EnemyAttack>> Attacks;
        public Action<MeleeSettings> Style;
    }

    static EnemyAttack A(string name, int clip, Vector2 range, float windUp, float windUpClip, float hit, float duration, float recovery,
        float cooldown, float damage, float reach, float arc, float weight, float lunge = 0f, AttackToken token = AttackToken.Melee,
        bool interruptible = true, bool retreat = false) => new()
        {
            Name = name, Kind = AttackKind.Strike, Clip = clip, Range = range, WindUp = windUp, WindUpClip = windUpClip, HitTime = hit,
            Duration = duration, Recovery = recovery, Cooldown = cooldown, DamageScale = damage, Reach = reach, Arc = arc, Weight = weight,
            Lunge = lunge, Token = token, Interruptible = interruptible, Retreat = retreat,
        };

    // Only from rank `from` to `to` (EnemyAttack.Ranks).
    // A blow that throws what it hits (EnemyAttack.Push, N·s) and stumbles when it misses (MissStumble, s).
    static EnemyAttack Heavy(float push, float missStumble, EnemyAttack attack)
    {
        attack.Push = push;
        attack.MissStumble = missStumble;
        return attack;
    }

    static EnemyAttack At(int from, int to, EnemyAttack attack)
    {
        attack.Ranks = new Vector2Int(from, to);
        return attack;
    }

    // Flows into `next` with these chances at ranks I, II, III (a combo's next blow; EnemyAttack.FollowUp).
    static EnemyAttack Then(string next, Vector3 chances, EnemyAttack attack)
    {
        attack.FollowUp = next;
        attack.FollowUpChance = chances;
        return attack;
    }

    // The Guardian's ground pound leaves a spore cloud round it.
    static EnemyAttack Pound(EnemyAttack attack)
    {
        attack.Hazard = Hazard("SporePound", radius: 3.5f, duration: 5f, delay: 0.6f, damagePerSecond: 7f, "SporeCloud_Large");
        return attack;
    }

    const string Hazards = Enemies + "/_Shared/Hazards/";
    const string Effects = Enemies + "/_Shared/Effects/";

    // A GroundHazard asset, created or updated: a spore cloud that hurts the player standing in it (HazardField).
    static GroundHazard Hazard(string name, float radius, float duration, float delay, float damagePerSecond, string cloud)
    {
        var hazard = LoadOrCreate<GroundHazard>($"{Hazards}{name}.asset");
        hazard.Radius = radius;
        hazard.Height = 2f;
        hazard.Duration = duration;
        hazard.Delay = delay;
        hazard.DamagePerSecond = damagePerSecond;
        hazard.TickInterval = 0.5f;
        hazard.Visual = AssetDatabase.LoadAssetAtPath<PooledEffect>($"{Effects}{cloud}.prefab") ?? throw new Exception("no " + cloud + " (HitJuiceSetup.Spores)");
        EditorUtility.SetDirty(hazard);
        AssetDatabase.SaveAssetIfDirty(hazard);
        return hazard;
    }

    // The kind's weight class with spores for blood: a copy of the shared reaction of that class (stagger, push), its hit,
    // critical and kill effects swapped for HitJuiceSetup.Spores' puffs.
    static EnemyReactionSettings SporeReaction(string weight)
    {
        string source = weight == "Medium" ? $"{Data}/EnemyReactionSettings.asset" : $"{Data}/EnemyReaction_{weight}.asset";
        string path = $"{Data}/EnemyReaction_Mushroom_{weight}.asset";
        var shared = AssetDatabase.LoadAssetAtPath<EnemyReactionSettings>(source) ?? throw new Exception("no " + source);
        var reaction = AssetDatabase.LoadAssetAtPath<EnemyReactionSettings>(path);
        if (reaction == null)
        {
            reaction = Object.Instantiate(shared);
            AssetDatabase.CreateAsset(reaction, path);
        }
        else
        {
            EditorUtility.CopySerialized(shared, reaction);
            reaction.name = System.IO.Path.GetFileNameWithoutExtension(path);
        }
        reaction.HitEffect = AssetDatabase.LoadAssetAtPath<PooledEffect>(Effects + "Spore_Hit.prefab");
        reaction.CriticalEffect = AssetDatabase.LoadAssetAtPath<PooledEffect>(Effects + "Spore_Headshot.prefab");
        reaction.KillEffect = AssetDatabase.LoadAssetAtPath<PooledEffect>(Effects + "Spore_Kill.prefab");
        reaction.CorpseEffect = AssetDatabase.LoadAssetAtPath<PooledEffect>(Effects + "SporeWisps.prefab");
        if (reaction.HitEffect == null)
            throw new Exception("no spore effects (HitJuiceSetup.Spores)");
        EditorUtility.SetDirty(reaction);
        AssetDatabase.SaveAssetIfDirty(reaction);
        return reaction;
    }

    static EnemyAttack Dodge(int clip, float duration, float back, float side) => new()
    {
        Name = "Dodge", Kind = AttackKind.Maneuver, Clip = clip, Range = new Vector2(0f, 30f), WindUp = 0f, WindUpClip = 0f, HitTime = 0f,
        Duration = duration, Recovery = 0.1f, Cooldown = 0f, Back = back, Side = side, Weight = 1f,
    };

    // Seeds (first guesses for the lab; reach and lunge in world metres, clip times from MushroomClips.cs). Reference rifle:
    // the AK47 kills in (ceil(HP / 20) - 1) x 0.1 s of body hits (EnemyToughnessTests).
    static readonly Kind[] Kinds =
    {
        new()
        {
            Name = "MushroomMinionFighter", Vendor = Pack + "Prefabs/MushroomMinion/MushroomMinion_Fighter_Rd.prefab",
            BodyScale = 0.756f, SizeRange = new Vector2(0.923f, 1f), HideBow = true,
            BodyBottom = 0.55f, BodyTop = 1.05f, BodyRadius = 0.26f, FaceOffset = new Vector3(0f, 0.08f, 0.1f), FaceRadius = 0.2f, LegRadius = 0.08f,
            CapBone = "hat", CapCentre = new Vector3(0f, -0.08f, 0f), CapSize = new Vector3(0.95f, 0.36f, 0.9f),
            AgentRadius = 0.32f, TurnSpeed = 540f, TurnInPlace = 300f,
            // Medium reactions (not Light): a rusher whose every flinch stalls it never reaches a steady shooter (lab bot, 2026-12-11).
            DeathHazard = "SporeBurst",
            Health = 260f, Speed = 1f, Damage = 12f, Threat = 1.2f, KillTime = new Vector2(0.8f, 1.5f), KillTimeII = new Vector2(1.6f, 2.4f),
            KillTimeIII = new Vector2(2.6f, 3.6f), LootRolls = 1,
            Reaction = "Medium", AppearTime = 1.4f, StrideLength = 0.7f, Approach = 4.2f, Chase = 4.2f, AttackClips = 3, Voice = "MushroomMinion",
            Attacks = _ => new List<EnemyAttack>
            {
                Then("Combo cross", new Vector3(0.5f, 1f, 1f), A("Hook", 0, new(0f, 1.3f), 0.45f, 0.2f, 0.51f, 1.33f, 0.3f, 1f, 1f, 1.5f, 110f, 2f)),
                A("Cross", 1, new(0f, 1.5f), 0.45f, 0.2f, 0.53f, 1.33f, 0.3f, 1.6f, 1.1f, 1.6f, 100f, 2f, lunge: 0.5f),
                A("Lunging punch", 1, new(2.4f, 4.2f), 0.6f, 0.2f, 0.53f, 1.33f, 0.7f, 4.5f, 1.4f, 1.6f, 80f, 2f, lunge: 2.6f,
                    token: AttackToken.Charge, interruptible: false),
                // Combo blows (weight 0: only as a follow-up): a quick cross, then at II a heavier finishing hook that leaves it open.
                Then("Combo finisher", new Vector3(0f, 0.85f, 1f), A("Combo cross", 1, new(0f, 1.8f), 0.3f, 0.2f, 0.53f, 1.33f, 0.25f, 1.6f, 1f, 1.6f, 100f, 0f, lunge: 0.4f)),
                At(2, 3, A("Combo finisher", 0, new(0f, 1.8f), 0.3f, 0.2f, 0.51f, 1.33f, 0.7f, 2f, 1.35f, 1.6f, 120f, 0f, lunge: 0.4f)),
                // Rank III: a charge from 4.5-6.5 m (its 5 m lunge + 1.7 m reach) behind a long, loud warning; can't be stopped, leaves it open long.
                // A hit throws you down (480 N·s = 6 m/s, past the knockdown speed); dodged, it stumbles past (user, 2026-12-12: item 94).
                At(3, 3, Heavy(480f, 1.5f, A("Charging tackle", 1, new(4.5f, 6.5f), 0.85f, 0.2f, 0.53f, 1.33f, 1.2f, 7f, 1.8f, 1.7f, 70f, 2.5f,
                    lunge: 5f, token: AttackToken.Charge, interruptible: false))),
                Dodge(2, 1.73f, 1.4f, 1.4f),
            },
            Style = melee =>
            {
                melee.CircleBand = new Vector2(3.5f, 5.5f);
                melee.Hesitation = new Vector2(0.2f, 0.6f);
                melee.CircleStep = 60f;
                melee.CircleSpeedMultiplier = 4.2f;
                melee.EngageRadius = 7f;
                melee.HoldDistance = 3f;
                melee.DodgeChance = 0.5f;
                melee.DodgeCooldown = 3f;
                melee.RetreatTime = 1.2f;
                melee.PressTime = 2.5f;
                melee.AttackCooldown = 0.4f;
                melee.PersonalSpace = 0.8f;
                melee.FleeBelow = 0f;
                // Rank III jukes in under fire (user, 2026-12-12: item 95).
                melee.JukeFromRank = 3;
            },
        },
        new()
        {
            Name = "MushroomMinionArcher", Vendor = Pack + "Prefabs/MushroomMinion/MushroomMinion_Archer_Gn.prefab",
            BodyScale = 0.756f, SizeRange = new Vector2(0.923f, 1f),
            BodyBottom = 0.55f, BodyTop = 1.05f, BodyRadius = 0.26f, FaceOffset = new Vector3(0f, 0.08f, 0.1f), FaceRadius = 0.2f, LegRadius = 0.08f,
            CapBone = "hat", CapCentre = new Vector3(0f, 0.05f, 0f), CapSize = new Vector3(0.9f, 0.6f, 0.9f),
            AgentRadius = 0.32f, TurnSpeed = 450f, TurnInPlace = 300f,
            Health = 160f, Speed = 1f, Damage = 14f, Threat = 1.5f, KillTime = new Vector2(0.5f, 1f), KillTimeII = new Vector2(0.9f, 1.4f),
            KillTimeIII = new Vector2(1.2f, 2f), Ranks = "EnemyRanks_Ranged", LootRolls = 1,
            Reaction = "Light", AppearTime = 1.4f, StrideLength = 0.7f, Approach = 4.2f, Chase = 4.2f, AttackClips = 2, Voice = "MushroomMinion",
            LaunchBone = HumanBodyBones.RightHand, NockedArrow = true, GripFreeAttacks = new[] { 0, 1 },
            Attacks = shot => new List<EnemyAttack>
            {
                // Rank I aims where you stand; from II it leads you; III adds a volley of three behind a longer draw.
                new()
                {
                    Name = "Arrow", Kind = AttackKind.Throw, Clip = 0, Range = new Vector2(8f, 26f), WindUp = 0.7f, WindUpClip = 0.3f, HitTime = 0.62f,
                    Duration = 1.1f, Recovery = 0.4f, Cooldown = 2.2f, DamageScale = 1f, Weight = 3f, Token = AttackToken.Ranged, Throw = shot,
                    Ranks = new Vector2Int(1, 1),
                },
                new()
                {
                    Name = "Aimed arrow", Kind = AttackKind.Throw, Clip = 0, Range = new Vector2(8f, 26f), WindUp = 0.7f, WindUpClip = 0.3f, HitTime = 0.62f,
                    Duration = 1.1f, Recovery = 0.4f, Cooldown = 2.2f, DamageScale = 1f, Weight = 3f, Token = AttackToken.Ranged, Throw = shot,
                    Ranks = new Vector2Int(2, 3), Leads = true,
                },
                new()
                {
                    Name = "Volley", Kind = AttackKind.Throw, Clip = 0, Range = new Vector2(8f, 22f), WindUp = 1.1f, WindUpClip = 0.3f, HitTime = 0.62f,
                    Duration = 1.1f, Recovery = 0.8f, Cooldown = 6f, DamageScale = 0.8f, Weight = 2f, Token = AttackToken.Ranged, Throw = shot,
                    Ranks = new Vector2Int(3, 3), Leads = true, Shots = 3, ShotFan = 7f,
                },
                Dodge(1, 1.73f, 1.8f, 1.6f),
            },
            Style = melee =>
            {
                melee.CircleBand = new Vector2(12f, 18f);
                melee.Hesitation = new Vector2(0.4f, 1f);
                melee.CircleStep = 40f;
                melee.CircleSpeedMultiplier = 1.15f;
                melee.EngageRadius = 24f;
                melee.HoldDistance = 12f;
                melee.DodgeChance = 0.7f;
                melee.DodgeCooldown = 2.5f;
                melee.RetreatTime = 2f;
                melee.AttackCooldown = 0.5f;
                melee.PersonalSpace = 1f;
                melee.CoverWhenShot = 0.5f;
                melee.FleeBelow = 0.25f;
                melee.FleeTime = 3f;
            },
        },
        new()
        {
            Name = "MushroomGuardianFighter", Vendor = Pack + "Prefabs/MushroomGuardian/MushroomGuardian_Or.prefab",
            BodyScale = 0.94f,
            BodyBottom = 0.5f, BodyTop = 0.88f, BodyRadius = 0.42f, FaceOffset = new Vector3(0f, -0.02f, 0.1f), FaceRadius = 0.22f, LegRadius = 0.14f,
            CapBone = "hat_02", CapCentre = new Vector3(0f, 0.02f, 0.02f), CapSize = new Vector3(1f, 0.42f, 1f),
            CapZone = HitZone.Armor, CapMultiplier = 0.4f, CapBreak = 200f,
            AgentRadius = 0.5f, TurnSpeed = 220f, TurnInPlace = 140f, DefinitionTurnSpeed = 160f,
            Health = 900f, Speed = 0.6f, Damage = 35f, Threat = 5f, KillTime = new Vector2(3.5f, 6f), KillTimeII = new Vector2(5f, 7f),
            KillTimeIII = new Vector2(6.5f, 8.5f), Ranks = "EnemyRanks_Heavy", MaxBlow = 60f, LootRolls = 4, Fidgets = 2,
            Reaction = "Heavy", AppearTime = 1.4f, StrideLength = 1f, Approach = 5.17f, Chase = 5.17f, AttackClips = 5, Voice = "MushroomGuardian",
            Attacks = _ => new List<EnemyAttack>
            {
                A("Hook", 0, new(0f, 2f), 0.7f, 0.2f, 0.32f, 1f, 0.5f, 1.6f, 1f, 2.3f, 110f, 3f),
                A("Backhand", 1, new(0f, 2f), 0.7f, 0.2f, 0.35f, 1f, 0.5f, 2.2f, 1f, 2.3f, 130f, 2f),
                A("Uppercut", 2, new(0f, 1.8f), 0.8f, 0.2f, 0.28f, 1f, 0.6f, 3f, 1.25f, 2.1f, 90f, 2f, lunge: 0.6f),
                A("Double smash", 3, new(0f, 2.4f), 1f, 0.3f, 0.4f, 1f, 1f, 5f, 1.8f, 2.7f, 90f, 1.5f, lunge: 1f, interruptible: false),
                // Rank I pounds the ground; from II the pound leaves a spore cloud; at III it pounds again at once, wider.
                At(1, 1, A("Ground pound", 4, new(0f, 3.4f), 0.6f, 0.4f, 0.76f, 1f, 1.2f, 8f, 1.4f, 3.6f, 360f, 1.5f, interruptible: false)),
                At(2, 3, Then("Second pound", new Vector3(0f, 0f, 1f),
                    Pound(A("Spore pound", 4, new(0f, 3.4f), 0.6f, 0.4f, 0.76f, 1f, 1.2f, 8f, 1.4f, 3.6f, 360f, 1.5f, interruptible: false)))),
                At(3, 3, A("Second pound", 4, new(0f, 4.2f), 0.35f, 0.4f, 0.76f, 1f, 1.4f, 8f, 1.6f, 4.4f, 360f, 0f, interruptible: false)),
                A("Lunging uppercut", 2, new(3.2f, 5.8f), 0.9f, 0.2f, 0.28f, 1f, 1.3f, 6f, 1.5f, 2.3f, 70f, 2f, lunge: 3.5f,
                    token: AttackToken.Charge, interruptible: false),
            },
            Style = melee =>
            {
                melee.CircleBand = Vector2.zero;
                melee.HoldDistance = 3.5f;
                melee.EngageRadius = 7f;
                melee.DodgeChance = 0f;
                melee.AttackCooldown = 0.5f;
                melee.PressTime = 4f;
                melee.PersonalSpace = 1.3f;
                melee.Leads = true;
                melee.RoutTime = 4f;
                melee.FleeBelow = 0f;
                melee.TokenCost = 2;
            },
        },
    };

    const string Olivier = "Assets/_StoreAssets/Audio/Olivier Girardot/Monster_SFX_Pack_2020_2/";
    const string Aar = "Assets/_StoreAssets/Audio/Audio Alchemy Room/AAR Creature Pack/";

    // Each voice: entity name, volume, pitch, the shared per-role cap (the Kobolds' role groups: a crowd doesn't drown the fight),
    // and its clips (folder + file name prefix).
    static readonly (string Name, float Volume, float Pitch, string Role, int Cap, (string folder, string prefix)[] Clips)[] VoiceSets =
    {
        ("MushroomMinion_Attack", 0.85f, 1f, "Attack", 4, new[] { (Olivier + "Cute Creature/", "Cute Creature_1"), (Olivier + "Cute Creature/", "Cute Creature_10 - Growl"),
            (Olivier + "Cute Creature/", "Cute Creature_11 - Growl"), (Olivier + "Cute Creature/", "Cute Creature_12 - Growl"), (Olivier + "Cute Creature/", "Cute Creature_14 - Growl") }),
        ("MushroomMinion_Hurt", 0.8f, 1.05f, "Hurt", 3, new[] { (Olivier + "Cute Creature/", "Tiny Screechy Monster_1"), (Olivier + "Cute Creature/", "Tiny Screechy Monster_2"),
            (Olivier + "Cute Creature/", "Tiny Screechy Monster_3"), (Olivier + "Cute Creature/", "Tiny Screechy Monster_4"), (Olivier + "Cute Creature/", "Tiny Screechy Monster_5") }),
        ("MushroomMinion_Shout", 0.95f, 1f, "Shout", 2, new[] { (Olivier + "Cute Creature/", "Cute Creature_13 - Aggressive"), (Olivier + "Cute Creature/", "Cute Creature_15 - Aggressive"),
            (Olivier + "Cute Creature/", "Tiny Screechy Monster_6"), (Olivier + "Cute Creature/", "Tiny Screechy Monster_7") }),
        ("MushroomMinion_Death", 0.9f, 1f, "Death", 3, new[] { (Olivier + "Cute Creature/", "Cute Creature_9 - Dying"), (Aar + "Die/", "Die_Imp 01") }),
        ("MushroomGuardian_Attack", 0.95f, 0.9f, "Attack", 4, new[] { (Aar + "Attack/", "Attack_Treant") }),
        ("MushroomGuardian_Hurt", 0.85f, 0.95f, "Hurt", 3, new[] { (Aar + "Hurt/", "Hurt_Treant") }),
        ("MushroomGuardian_Shout", 1f, 0.95f, "Shout", 2, new[] { (Aar + "Roar/", "Roar_Behemoth") }),
        ("MushroomGuardian_Death", 1f, 0.9f, "Death", 3, new[] { (Aar + "Die/", "Die_Treant") }),
    };

    // The Mushroom voice entities in the Enemies library, on the enemies' 3D range (as BuildKobolds.Voices builds the Kobolds').
    public static string Voices()
    {
        var library = AssetDatabase.LoadAssetAtPath<Ami.BroAudio.Data.AudioAsset>(Audio + "Enemies.asset") ?? throw new Exception("no Enemies library");
        var spatial = AssetDatabase.LoadAssetAtPath<Ami.BroAudio.Data.SpatialSetting>(Audio + "Enemies/Enemy_Spatial.asset");
        var built = new List<string>();
        foreach (var set in VoiceSets)
        {
            string[] clips = set.Clips.SelectMany(c => Directory.GetFiles(c.folder, c.prefix + "*.wav").Where(f => System.IO.Path.GetFileNameWithoutExtension(f) == c.prefix
                || System.IO.Path.GetFileNameWithoutExtension(f).StartsWith(c.prefix + "_") || System.IO.Path.GetFileNameWithoutExtension(f).StartsWith(c.prefix + " ")))
                .Select(f => f.Replace('\\', '/')).Distinct().OrderBy(f => f).ToArray();
            if (clips.Length == 0)
                throw new Exception("no clips for " + set.Name);
            string path = $"{Audio}Enemies/{set.Name}.asset";
            var entity = AssetDatabase.LoadAssetAtPath<Ami.BroAudio.Data.AudioEntity>(path);
            if (entity == null)
            {
                entity = Ami.BroAudio.Data.AudioEntity.CreateNewInstance(library, set.Name, Ami.BroAudio.BroAudioType.SFX);
                AssetDatabase.CreateAsset(entity, path);
            }
            var so = new SerializedObject(entity);
            so.FindProperty("<AudioType>k__BackingField").intValue = (int)Ami.BroAudio.BroAudioType.SFX;
            so.FindProperty("<Loop>k__BackingField").boolValue = false;
            so.FindProperty("<MasterVolume>k__BackingField").floatValue = set.Volume;
            so.FindProperty("<Pitch>k__BackingField").floatValue = set.Pitch;
            so.FindProperty("MulticlipsPlayMode").intValue = (int)(clips.Length > 1 ? Ami.BroAudio.Data.MulticlipsPlayMode.Shuffle : Ami.BroAudio.Data.MulticlipsPlayMode.Single);
            so.FindProperty("<PitchRandomRange>k__BackingField").floatValue = 0.08f;
            so.FindProperty("<RandomFlags>k__BackingField").intValue = 1;
            SerializedProperty list = so.FindProperty("Clips");
            list.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("AudioClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(clips[i]) ?? throw new Exception("missing " + clips[i]);
                element.FindPropertyRelative("Volume").floatValue = 1f;
            }
            so.FindProperty("<SpatialSetting>k__BackingField").objectReferenceValue = spatial;
            so.FindProperty("_group").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{Audio}Enemies/Kobold_{set.Role}_Group.asset")
                ?? throw new Exception("no Kobold_" + set.Role + "_Group (BuildKobolds.Voices)");
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(entity);
            built.Add($"{set.Name} ({clips.Length})");
        }
        return "voices: " + string.Join(", ", built);
    }

    // The Archer's bow carry (its animspec's grip layer): the pack's clips never key the bow bone (weapon_l, under the left hand),
    // so outside the bow clips it keeps its bind angle and sticks out sideways. This clip keys only weapon_l, turned so the bow
    // hangs upright in the hand at idle (a little forward), and the mask lets nothing else through: the arm still swings with
    // the clip under it. EnemyAnimator._gripFreeAttacks lets go for the shot, whose own hand turn holds the bow.
    public static string BowCarry()
    {
        const string folder = Enemies + "/MushroomMinionArcher/";
        const string fbx = Pack + "Meshes/MushroomMinion/MushroomMinion.fbx";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Model/MushroomMinionArcher_Model.prefab") ?? throw new Exception("build the Archer's model first");
        var preview = new PreviewRenderUtility();
        Quaternion local;
        string path;
        try
        {
            GameObject go = preview.InstantiatePrefabInScene(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().First(c => c.name == "idle");
            idle.SampleAnimation(go, 0f);
            Transform[] all = go.GetComponentsInChildren<Transform>(true);
            Transform weapon = all.First(t => t.name == "weapon_l"), up = all.First(t => t.name == "bow_up"), down = all.First(t => t.name == "bow_down");
            Transform bowString = all.First(t => t.name == "bow_string");
            Vector3 axis = (up.position - down.position).normalized;
            Vector3 wanted = (Vector3.up + go.transform.forward * 0.2f).normalized;
            Quaternion stand = Quaternion.FromToRotation(axis, wanted);
            // Then turned round its length so the string faces the body, as an archer carries it (user, 2026-12-12: it faced out).
            Vector3 stringSide = Vector3.ProjectOnPlane(stand * (bowString.position - weapon.position), wanted);
            Vector3 body = go.transform.position + Vector3.up * weapon.position.y;
            Vector3 inward = Vector3.ProjectOnPlane(body - weapon.position, wanted);
            Quaternion roll = stringSide.sqrMagnitude > 1e-6f && inward.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(stringSide, inward) : Quaternion.identity;
            Quaternion world = roll * stand * weapon.rotation;
            local = Quaternion.Inverse(weapon.parent.rotation) * world;
            path = AnimationUtility.CalculateTransformPath(weapon, go.transform);
        }
        finally
        {
            preview.Cleanup();
        }

        Directory.CreateDirectory(folder + "Animations");
        string clipPath = folder + "Animations/MushroomMinionArcher_BowCarry.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }
        clip.ClearCurves();
        string[] props = { "localRotation.x", "localRotation.y", "localRotation.z", "localRotation.w" };
        float[] values = { local.x, local.y, local.z, local.w };
        for (int i = 0; i < 4; i++)
            clip.SetCurve(path, typeof(Transform), props[i], AnimationCurve.Constant(0f, 1f, values[i]));
        // The left hand closed round the bow (the pack's HandsClosed pose: its finger muscles), not open under it (user,
        // 2026-12-12: the carry looked wrong).
        AnimationClip closed = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().First(c => c.name == "HandsClosed");
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(closed).Where(b => b.type == typeof(Animator) && b.propertyName.StartsWith("LeftHand.")))
        {
            float value = AnimationUtility.GetEditorCurve(closed, binding).Evaluate(0f);
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, 1f, value));
        }
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        AssetDatabase.SaveAssetIfDirty(clip);

        string maskPath = folder + "MushroomMinionArcher_BowCarry.mask";
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, maskPath);
        }
        for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            mask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.LeftFingers);
        mask.transformCount = 0;
        mask.AddTransformPath(prefab.transform, true);
        for (int i = 0; i < mask.transformCount; i++)
            mask.SetTransformActive(i, mask.GetTransformPath(i) == path);
        EditorUtility.SetDirty(mask);
        AssetDatabase.SaveAssetIfDirty(mask);

        // The ready stance's mask: both arms, fingers and weapon bones (the pack's Combat_Bow_Ready kept while the legs walk).
        string readyPath = folder + "MushroomMinionArcher_BowReady.mask";
        var ready = AssetDatabase.LoadAssetAtPath<AvatarMask>(readyPath);
        if (ready == null)
        {
            ready = new AvatarMask();
            AssetDatabase.CreateAsset(ready, readyPath);
        }
        for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            ready.SetHumanoidBodyPartActive(part, part is AvatarMaskBodyPart.LeftArm or AvatarMaskBodyPart.RightArm
                or AvatarMaskBodyPart.LeftFingers or AvatarMaskBodyPart.RightFingers);
        ready.transformCount = 0;
        ready.AddTransformPath(prefab.transform, true);
        for (int i = 0; i < ready.transformCount; i++)
        {
            string bone = ready.GetTransformPath(i);
            ready.SetTransformActive(i, bone.EndsWith("/weapon_l") || bone.EndsWith("/weapon_r"));
        }
        EditorUtility.SetDirty(ready);
        AssetDatabase.SaveAssetIfDirty(ready);
        return $"{clipPath}: {path} at {local.eulerAngles}, left fingers closed; {maskPath}; {readyPath}";
    }

    // `reseed`: write the tables over the kinds' stat assets (otherwise only new assets get them).
    public static string All(bool reseed = false)
    {
        if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(MeleeTree) == null)
            return "no Melee subtree";
        var report = new StringBuilder();
        report.AppendLine(Voices());
        RangedSettings shot = Arrow(report);
        Scene active = SceneManager.GetActiveScene();
        Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(temp);
        try
        {
            foreach (Kind k in Kinds)
                report.AppendLine(Build(k, reseed, shot));
        }
        finally
        {
            if (active.IsValid())
                SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(temp, true);
        }
        report.AppendLine(ListCards());
        return report.ToString();
    }

    static string Build(Kind k, bool reseed, RangedSettings shot)
    {
        string folder = $"{Enemies}/{k.Name}";
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{folder}/{k.Name}.controller");
        if (controller == null)
            return $"{k.Name}: no controller (build AgentScripts/Characters/Mushrooms/{k.Name}.animspec.txt first)";
        GameObject model = ModelPrefab(k, folder);
        EnemyDefinition definition = Definition(k, folder, reseed, shot);
        string path = $"{folder}/{k.Name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            CreateEntity(k, path, model);
        string upgraded = Upgrade(k, path, definition, controller);
        Card(k, folder, path);
        return upgraded;
    }

    // <Name>_Model.prefab: the vendor model, unpacked, no controller, culled off screen.
    static GameObject ModelPrefab(Kind k, string folder)
    {
        string path = $"{folder}/Model/{k.Name}_Model.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;
        Directory.CreateDirectory($"{folder}/Model");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(k.Vendor) ?? throw new Exception("missing " + k.Vendor));
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.name = $"{k.Name}_Model";
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        instance.transform.localScale = Vector3.one;
        foreach (MonoBehaviour script in instance.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
            Object.DestroyImmediate(script);
        var animator = instance.GetComponent<Animator>() ?? throw new Exception(k.Name + ": the Animator isn't on the model's root");
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullCompletely;
        foreach (SkinnedMeshRenderer skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            skin.updateWhenOffscreen = false;
        // The Fighter prefabs carry the archer's bow mesh (unseen, still skinned every frame): drop it.
        if (k.HideBow)
            foreach (SkinnedMeshRenderer bow in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.name == "Bow").ToArray())
                Object.DestroyImmediate(bow.gameObject);
        foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(collider);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
        Object.DestroyImmediate(instance);
        return saved;
    }

    // The kind's stat assets: created and seeded from the table, then left to the Inspector unless `reseed`.
    static EnemyDefinition Definition(Kind k, string folder, bool reseed, RangedSettings shot)
    {
        string definitionPath = $"{folder}/{k.Name}.asset";
        bool seed = reseed || AssetDatabase.LoadAssetAtPath<EnemyDefinition>(definitionPath) == null;
        if (!seed)
            return AssetDatabase.LoadAssetAtPath<EnemyDefinition>(definitionPath);

        var melee = LoadOrCreate<MeleeSettings>($"{folder}/{k.Name}_Melee.asset");
        List<EnemyAttack> attacks = k.Attacks(shot);
        // The single-swing fields (fallbacks when the list is empty) follow the first blow (an archer: a shove's 1.5 m).
        EnemyAttack first = attacks.FirstOrDefault(a => a.Kind == AttackKind.Strike) ?? A("Shove", 0, new(0f, 1.5f), 0.5f, 0.2f, 0.5f, 1f, 0.3f, 2f, 0.5f, 1.6f, 90f, 1f);
        melee.AttackRange = Mathf.Max(first.Range.y, 0.5f);
        melee.HitReach = first.Reach;
        melee.HitArc = first.Arc;
        melee.AttackDuration = first.Duration;
        melee.HitTime = first.HitTime;
        melee.WindUp = first.WindUp;
        melee.WindUpClip = first.WindUpClip;
        melee.ApproachSpeedMultiplier = k.Approach;
        melee.ChaseSpeedMultiplier = k.Chase;
        melee.Attacks = attacks;
        k.Style(melee);
        EditorUtility.SetDirty(melee);

        var sounds = LoadOrCreate<EnemySoundSet>($"{folder}/{k.Name}_Sounds.asset");
        var so = new SerializedObject(sounds);
        Sound(so, "Swing", "Enemies/Enemy_Swing");
        Sound(so, "Impact", "Enemies/Enemy_Impact");
        Sound(so, "Footstep", "Enemies/Enemy_Step_Grass");
        foreach (string role in new[] { "Attack", "Hurt", "Shout", "Death" })
            Sound(so, role, $"Enemies/{k.Voice}_{role}");
        so.FindProperty("StrideLength").floatValue = k.StrideLength;
        so.ApplyModifiedPropertiesWithoutUndo();

        var definition = LoadOrCreate<EnemyDefinition>(definitionPath);
        definition.SetBaseStat(EnemyStat.MaxHealth, k.Health);
        definition.SetBaseStat(EnemyStat.MoveSpeed, k.Speed);
        definition.SetBaseStat(EnemyStat.AttackDamage, k.Damage);
        definition.SetTargetWeight(TargetKind.Player, 1f);
        definition.SizeRange = k.SizeRange;
        definition.TurnSpeed = k.DefinitionTurnSpeed;
        definition.AppearTime = k.AppearTime;
        definition.AppearJitter = 0.3f;
        definition.StopDistance = 0.3f;
        definition.GrassBendRadius = k.AgentRadius;
        definition.Threat = k.Threat;
        definition.KillTime = k.KillTime;
        definition.KillTimeII = k.KillTimeII;
        definition.KillTimeIII = k.KillTimeIII;
        definition.MaxBlowDamage = k.MaxBlow;
        definition.LootRolls = k.LootRolls;
        // The user's sight picks (2026-12-10): 30 m by day, 15 m at night.
        definition.SpotRange = 30f;
        definition.NightSpotRange = 15f;
        // Ranks replace the elite roll (user, 2026-12-12).
        definition.Elite = null;
        definition.Ranks = AssetDatabase.LoadAssetAtPath<EnemyRankSettings>($"{Data}/{k.Ranks}.asset") ?? throw new Exception($"no {k.Ranks} (EnemyRanksSetup.Seed)");
        definition.Reaction = SporeReaction(k.Reaction);
        definition.DeathHazard = k.DeathHazard != null ? Hazard(k.DeathHazard, radius: 2f, duration: 4f, delay: 0.5f, damagePerSecond: 5f, "SporeCloud_Small") : null;
        definition.Wander = AssetDatabase.LoadAssetAtPath<WanderSettings>($"{Data}/WanderSettings.asset");
        definition.Melee = melee;
        definition.Animation = AssetDatabase.LoadAssetAtPath<EnemyAnimationSettings>($"{Data}/EnemyAnimationSettings.asset");
        definition.Sounds = sounds;
        definition.Loot = AssetDatabase.LoadAssetAtPath<LootTable>(Loot);
        EditorUtility.SetDirty(definition);
        foreach (ScriptableObject asset in new ScriptableObject[] { melee, sounds, definition })
            AssetDatabase.SaveAssetIfDirty(asset);
        return definition;
    }

    static void Sound(SerializedObject set, string field, string entity)
    {
        SerializedProperty id = set.FindProperty(field) ?? throw new Exception("no sound field " + field);
        id.FindPropertyRelative("_entity").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{Audio}{entity}.asset")
            ?? throw new Exception("no sound " + entity);
    }

    // The capsule's working enemy (FollowerEntity, mover, tree, brain, collider, Enemy layer) with the model instead.
    static void CreateEntity(Kind k, string path, GameObject modelPrefab)
    {
        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Template));
        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        root.name = k.Name;
        Transform capsule = root.transform.Find("Capsule");
        if (capsule != null)
            Object.DestroyImmediate(capsule.gameObject);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
        model.name = "Model";
        SetLayer(model, root.layer);
        root.AddComponent<EnemyAnimator>();
        root.AddComponent<EnemyBody>();
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    // Everything the builder owns on the entity, applied in place.
    static string Upgrade(Kind k, string path, EnemyDefinition definition, RuntimeAnimatorController controller)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.transform.localScale = Vector3.one * k.BodyScale;
            Transform model = root.transform.Find("Model");
            model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var enemyAnimator = new SerializedObject(root.GetComponent<EnemyAnimator>());
            enemyAnimator.FindProperty("_animator").objectReferenceValue = animator;
            enemyAnimator.FindProperty("_fidgets").intValue = k.Fidgets;
            enemyAnimator.FindProperty("_deaths").intValue = 1;
            enemyAnimator.FindProperty("_attacks").intValue = k.AttackClips;
            enemyAnimator.FindProperty("_celebrations").intValue = 1;
            enemyAnimator.FindProperty("_sideDeaths").arraySize = 0;
            enemyAnimator.FindProperty("_hitHold").floatValue = 0f;
            enemyAnimator.FindProperty("_launchPoint").objectReferenceValue = k.LaunchBone != HumanBodyBones.LastBone ? animator.GetBoneTransform(k.LaunchBone) : null;
            Transform arrow = k.NockedArrow ? model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Arrow_MushroomMinion") : null;
            if (k.NockedArrow && arrow == null)
                throw new Exception(k.Name + ": no Arrow_MushroomMinion in the right hand");
            enemyAnimator.FindProperty("_heldProjectile").objectReferenceValue = arrow != null ? arrow.gameObject : null;
            enemyAnimator.FindProperty("_drawHeldProjectile").boolValue = k.NockedArrow;
            SerializedProperty free = enemyAnimator.FindProperty("_gripFreeAttacks");
            free.arraySize = k.GripFreeAttacks.Length;
            for (int i = 0; i < k.GripFreeAttacks.Length; i++)
                free.GetArrayElementAtIndex(i).intValue = k.GripFreeAttacks[i];
            enemyAnimator.ApplyModifiedPropertiesWithoutUndo();
            var body = new SerializedObject(root.GetComponent<EnemyBody>());
            body.FindProperty("_visual").objectReferenceValue = model;
            body.ApplyModifiedPropertiesWithoutUndo();
            var brain = new SerializedObject(root.GetComponent<EnemyBrain>());
            brain.FindProperty("_definition").objectReferenceValue = definition;
            brain.ApplyModifiedPropertiesWithoutUndo();
            var tree = new SerializedObject(root.GetComponent<Opsive.BehaviorDesigner.Runtime.BehaviorTree>());
            tree.FindProperty("m_Subtree").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MeleeTree);
            tree.FindProperty("m_GraphName").stringValue = "Melee";
            tree.ApplyModifiedPropertiesWithoutUndo();
            // A* scales the agent by the root's scale: author its shape in the unscaled model's metres.
            var follower = new SerializedObject(root.GetComponent<FollowerEntity>());
            follower.FindProperty("shape.radius").floatValue = k.AgentRadius / k.BodyScale;
            follower.FindProperty("shape.height").floatValue = 2f / k.BodyScale;
            follower.FindProperty("movement.follower.rotationSpeed").floatValue = k.TurnSpeed;
            follower.FindProperty("movement.follower.maxRotationSpeed").floatValue = Mathf.Max(k.TurnSpeed, 180f);
            follower.FindProperty("movement.follower.maxOnSpotRotationSpeed").floatValue = k.TurnInPlace;
            follower.FindProperty("movement.debugFlags").intValue = 0;
            follower.ApplyModifiedPropertiesWithoutUndo();

            string zones = HitZones(k, root, animator);
            LootBody(root);
            string eyes = Eyes(k, root);

            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            float chase = definition.BaseStat(EnemyStat.MoveSpeed) * definition.Melee.ChaseSpeedMultiplier;
            return saved ? $"{path}: scale {k.BodyScale} x {k.SizeRange.x}-{k.SizeRange.y}, {definition.BaseStat(EnemyStat.MaxHealth)} hp, " +
                $"{definition.BaseStat(EnemyStat.AttackDamage)} dmg, chase {chase:0.0} m/s, {definition.Melee.Attacks.Count} attacks; {zones}; {eyes}" : "failed to save " + path;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Hit colliders placed from the bind pose so they ride the bones (KoboldHitZones' layout): the body capsule on the root,
    // a capsule on each leg bone (Limb), the critical face sphere on the head bone (Head), the cap box on the cap bone.
    static string HitZones(Kind k, GameObject root, Animator animator)
    {
        var capsule = root.GetComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.height = k.BodyTop - k.BodyBottom;
        capsule.center = new Vector3(0f, (k.BodyTop + k.BodyBottom) * 0.5f, 0f);
        capsule.radius = k.BodyRadius;

        foreach (string side in new[] { "Left", "Right" })
        {
            Transform upper = animator.GetBoneTransform(side == "Left" ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            Transform lower = animator.GetBoneTransform(side == "Left" ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            Transform foot = animator.GetBoneTransform(side == "Left" ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            Limb(root, upper, lower.position, k.LegRadius, root.layer);
            Limb(root, lower, foot.position, k.LegRadius * 0.85f, root.layer);
        }

        Transform head = animator.GetBoneTransform(HumanBodyBones.Head) ?? throw new Exception(k.Name + ": no head bone");
        if (!head.TryGetComponent(out SphereCollider face))
            face = head.gameObject.AddComponent<SphereCollider>();
        face.center = head.InverseTransformPoint(head.position + root.transform.TransformVector(k.FaceOffset));
        face.radius = k.FaceRadius * k.BodyScale / Mathf.Max(0.0001f, head.lossyScale.x);
        if (!head.TryGetComponent(out Hitbox faceBox))
            faceBox = head.gameObject.AddComponent<Hitbox>();
        faceBox.Configure(HitZone.Head, HeadMultiplier, true);
        head.gameObject.layer = root.layer;

        Transform cap = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == k.CapBone) ?? throw new Exception($"{k.Name}: no {k.CapBone} bone");
        if (!cap.TryGetComponent(out BoxCollider box))
            box = cap.gameObject.AddComponent<BoxCollider>();
        // Bind-pose world axes (the cap bone may be rolled): the box is axis-aligned in the root's frame at bind pose.
        Vector3 scale = cap.lossyScale;
        box.center = cap.InverseTransformPoint(cap.position + root.transform.TransformVector(k.CapCentre));
        Vector3 worldSize = root.transform.TransformVector(k.CapSize);
        Vector3 local = cap.InverseTransformVector(worldSize);
        box.size = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
        if (!cap.TryGetComponent(out Hitbox capBox))
            capBox = cap.gameObject.AddComponent<Hitbox>();
        capBox.Configure(k.CapZone, k.CapMultiplier, k.CapZone == HitZone.Head);
        cap.gameObject.layer = root.layer;
        // The cap stays on (user, 2026-12-11: no more shooting it off); a cap that cracks keeps its mesh.
        cap.TryGetComponent(out BreakablePart part);
        if (k.CapBreak <= 0f)
        {
            if (part != null)
                Object.DestroyImmediate(part, true);
        }
        else
        {
            if (part == null)
                part = cap.gameObject.AddComponent<BreakablePart>();
            part.Configure(k.CapBreak, null, new PartBreak { Stagger = k.CapStagger }, exposedMultiplier: k.CapExposed);
        }
        EditorUtility.SetDirty(root);
        return $"face ×{HeadMultiplier}, cap {k.CapZone} ×{k.CapMultiplier}" + (k.CapBreak > 0f ? $" (cracks at {k.CapBreak}, then ×{k.CapExposed})" : "") +
            $", legs ×{LimbMultiplier}";
    }

    // A capsule along `bone` to `end` (the next joint), on the bone so it follows the pose; radius in the model's metres.
    static void Limb(GameObject root, Transform bone, Vector3 end, float radius, int layer)
    {
        if (!bone.TryGetComponent(out CapsuleCollider capsule))
            capsule = bone.gameObject.AddComponent<CapsuleCollider>();
        Vector3 local = bone.InverseTransformPoint(end);
        Vector3 abs = new(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
        capsule.direction = abs.x >= abs.y && abs.x >= abs.z ? 0 : abs.y >= abs.z ? 1 : 2;
        float r = radius * root.transform.lossyScale.x / Mathf.Max(0.0001f, bone.lossyScale.x);
        capsule.radius = r;
        capsule.center = local * 0.5f;
        capsule.height = local.magnitude + 2f * r;
        if (!bone.TryGetComponent(out Hitbox hitbox))
            hitbox = bone.gameObject.AddComponent<Hitbox>();
        hitbox.Configure(HitZone.Limb, LimbMultiplier, false);
        bone.gameObject.layer = layer;
    }

    // Night eyes on the shared Kobold eye material: EnemyEyes finds the rig's eye bones.
    static string Eyes(Kind k, GameObject root)
    {
        var style = LoadOrCreate<EyeGlowStyle>($"{Data}/EyeGlow/{k.Name}Eyes.asset");
        style.Material = AssetDatabase.LoadAssetAtPath<Material>(EyeMaterial) ?? throw new Exception("no " + EyeMaterial);
        style.Offset = new Vector3(0f, 0.05f, 0.15f);
        style.Spacing = 0.2f;
        EditorUtility.SetDirty(style);
        AssetDatabase.SaveAssetIfDirty(style);
        if (!root.TryGetComponent(out EnemyEyes eyes))
            eyes = root.AddComponent<EnemyEyes>();
        var so = new SerializedObject(eyes);
        so.FindProperty("_style").objectReferenceValue = style;
        so.ApplyModifiedPropertiesWithoutUndo();
        return eyes.Place();
    }

    // The body is searched for its definition's loot, "Mushroom" in the Creatures table.
    static void LootBody(GameObject root)
    {
        Transform search = root.transform.Find("LootSearch");
        if (search == null)
        {
            search = new GameObject("LootSearch") { layer = 0 }.transform;
            search.SetParent(root.transform, false);
        }
        if (!search.TryGetComponent(out BoxCollider box))
            box = search.gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        float scale = root.transform.localScale.y;
        box.center = new Vector3(0f, 0.35f / scale, 0f);
        box.size = new Vector3(1.6f, 0.7f, 1.6f) / scale;
        box.enabled = false;
        if (!root.TryGetComponent(out LootContainer loot))
            loot = root.AddComponent<LootContainer>();
        var so = new SerializedObject(loot);
        LocalizationKit.Set(so.FindProperty("_label"), Loc.CreaturesTable, "enemy.mushroom");
        so.FindProperty("_capacity").intValue = 6;
        so.FindProperty("_contents").ClearArray();
        so.FindProperty("_hideWhenEmpty").boolValue = true;
        so.FindProperty("_searchCollider").objectReferenceValue = box;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // The Archer's arrow: the pack's arrow mesh on a copy of the spear projectile, and its shot settings (a flat shot with a
    // clear line, an arc over cover).
    static RangedSettings Arrow(StringBuilder report)
    {
        string prefabPath = Projectiles + "Arrow.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            AssetDatabase.CopyAsset(Projectiles + "Spear.prefab", prefabPath);
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                if (child.name != "Trail")
                    Object.DestroyImmediate(child.gameObject);
            const string fbx = Pack + "Meshes/MushroomMinion/Weapons/Arrow_MushroomMinion.FBX";
            Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().FirstOrDefault() ?? throw new Exception("no arrow mesh in " + fbx);
            var material = AssetDatabase.LoadAssetAtPath<Material>(Pack + "Materials/MushroomMinion/M_MushroomMinion_Weapon_Gn.mat");
            var model = new GameObject("Arrow_Model", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(root.transform, false);
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            model.GetComponent<MeshRenderer>().sharedMaterial = material;
            model.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // The shaft's long axis onto +Z (the flight direction), the head first: the end farther from the mesh's origin
            // when the origin sits at the nock, else the bigger end (the head is wider than the feathers' tip... checked in play).
            Bounds b = mesh.bounds;
            Vector3 size = b.size;
            Vector3 axis = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
            if (Vector3.Dot(b.center, axis) < 0f)
                axis = -axis;
            float length = Vector3.Dot(size, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)));
            // About 0.8 m in the world, a little over a minion's arm span.
            float scale = length > 0.0001f ? 0.8f / length : 1f;
            model.transform.localRotation = Quaternion.FromToRotation(axis, Vector3.forward);
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = -(model.transform.localRotation * (b.center * scale));
            // A trail long enough to read where it came from (user, 2026-12-11: arrow warning).
            TrailRenderer trail = root.GetComponentInChildren<TrailRenderer>(true);
            if (trail != null)
            {
                trail.time = 0.45f;
                trail.startWidth = 0.07f;
                trail.endWidth = 0f;
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            report.Append($"arrow: mesh {length:0.00} long on {axis}, scale {scale:0.00}; ");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        string projectilePath = Projectiles + "Arrow_Projectile.asset";
        if (AssetDatabase.LoadAssetAtPath<ProjectileDefinition>(projectilePath) == null)
            AssetDatabase.CopyAsset(Projectiles + "Spear_Projectile.asset", projectilePath);
        var projectile = AssetDatabase.LoadAssetAtPath<ProjectileDefinition>(projectilePath);
        projectile.Visual = AssetDatabase.LoadAssetAtPath<PooledEffect>(prefabPath);
        projectile.Radius = 0.08f;
        projectile.Knockback = 0.8f;
        // Its whistle a little earlier and wider than the spear's, so a shot from behind is heard in time.
        projectile.FlyByRadius = 6f;
        projectile.FlyByLead = 0.8f;
        var projectileSo = new SerializedObject(projectile);
        Sound(projectileSo, "FlyBy", "Enemies/FlyBy_Arrow");
        projectileSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(projectile);
        AssetDatabase.SaveAssetIfDirty(projectile);

        string shotPath = Enemies + "/MushroomMinionArcher/MushroomMinionArcher_Shot.asset";
        var shot = AssetDatabase.LoadAssetAtPath<RangedSettings>(shotPath);
        if (shot == null)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(shotPath));
            shot = ScriptableObject.CreateInstance<RangedSettings>();
            AssetDatabase.CreateAsset(shot, shotPath);
        }
        shot.Projectile = projectile;
        shot.MaxRange = 28f;
        shot.MinRange = 4f;
        shot.StraightSpeed = 30f;
        shot.LobAngle = new Vector2(12f, 30f);
        shot.MaxLobSpeed = 32f;
        shot.AimHeight = 1.2f;
        shot.Friends = LayerMask.GetMask("Enemy");
        var shotSo = new SerializedObject(shot);
        Sound(shotSo, "WindUp", "Enemies/Ranged_BowDraw");
        Sound(shotSo, "Launch", "Enemies/Ranged_BowShoot");
        shotSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(shot);
        AssetDatabase.SaveAssetIfDirty(shot);
        report.AppendLine($"{prefabPath}, {projectilePath}, {shotPath}");
        return shot;
    }

    static void Card(Kind k, string folder, string prefabPath)
    {
        var card = LoadOrCreate<EnemySpawnCard>($"{folder}/{k.Name}_Card.asset");
        var so = new SerializedObject(card);
        SerializedProperty variants = so.FindProperty("_variants");
        variants.arraySize = 1;
        variants.GetArrayElementAtIndex(0).FindPropertyRelative("key").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<Spawnable>();
        variants.GetArrayElementAtIndex(0).FindPropertyRelative("value").floatValue = 1f;
        so.FindProperty("GroupSize").vector2IntValue = new Vector2Int(1, 1);
        so.FindProperty("Placement.FallBackToAnchor").boolValue = true;
        so.FindProperty("Placement.MaxSlope").floatValue = 90f;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(card);
    }

    static string ListCards()
    {
        var enemySettings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>($"{Data}/EnemySystemSettings.asset");
        var spawnSettings = AssetDatabase.LoadAssetAtPath<SpawnSystemSettings>("Assets/_Game/Data/Spawning/SpawnSystemSettings.asset");
        int added = 0;
        foreach (Kind k in Kinds)
        {
            var card = AssetDatabase.LoadAssetAtPath<EnemySpawnCard>($"{Enemies}/{k.Name}/{k.Name}_Card.asset");
            if (card == null)
                continue;
            if (!enemySettings.Cards.Contains(card))
            {
                enemySettings.Cards.Add(card);
                added++;
            }
            if (!spawnSettings.Cards.Contains(card))
                spawnSettings.Cards.Add(card);
        }
        EditorUtility.SetDirty(enemySettings);
        EditorUtility.SetDirty(spawnSettings);
        AssetDatabase.SaveAssetIfDirty(enemySettings);
        AssetDatabase.SaveAssetIfDirty(spawnSettings);
        return $"cards listed ({added} new)";
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayer(child.gameObject, layer);
    }

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null)
            return asset;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }
}
