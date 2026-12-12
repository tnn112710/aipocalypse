// Placeholder enemy kinds (user, 2026-12-12: "create many placeholder enemies presets/prefabs with cubes, capsules; no need of
// animations, then later we can reuse with our reworking"): primitives built by EnemyKit from the recipes below, one per new
// behaviour the framework supports, to try and tune them before their models exist. Later a real model takes a recipe's
// numbers (its _Melee, _Flight, _Rage… assets) and its builder only adds what is about the model.
//   Charger   — a beast that charges from 5-12 m (a committed lunge; a dodged charge stumbles it), gores up close.
//   Ambusher  — lies buried at home (the Ambush tree) until the player comes within 6 m, then pounces.
//   Summoner  — keeps 9-14 m away, calls Packlings (SummonEffect), war-cries (BuffEffect) and throws bolts.
//   Packling  — ranked I-III fodder in packs of 3-5: the highest rank leads; its death routs the rest (LeaderDied).
//   Spitter   — ranged support: spits from 6-18 m and prefers high ground (SpotWeights.Height; marked Perch spots).
//   Bat       — a pure flyer in flocks of 3-4: swoops to bite (AirMove.Swoop); a broken wing crashes it.
//   Drake     — a hybrid: bites and tail-swipes on the ground (a tail swipe likes a target behind it: AttackScore.ByAngle),
//               takes off when hurt or when the player climbs out of reach, spits volleys and swoops from the air, lands
//               when its flight stamina runs out or it's tired (RageSettings), crashes when a wing breaks.
//   Giant     — a 6 m boss: slams (its chest opens while it slams: Exposed), sweeps, stomps; rages then tires (its chest
//               opens while tired too); its left arm breaks (ArmBroken: no more overhead smash); a boss bar with two phases
//               (Packlings join below half); leashed to its home ground (EcologySettings).
// Run: unity command script run --file AgentScripts/Enemies/Placeholders.cs --entry Placeholders.All [--args '[true]' to reseed]
using System.Collections.Generic;
using System.Text;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.NavigationSystem;
using MB13.Aipocalypse.Editor.Enemies;
using MB13.Aipocalypse.Editor.Localization;
using UnityEditor;
using UnityEngine;

public static class Placeholders
{
    const string Projectiles = EnemyKit.Shared + "/Projectiles/";

    public static string All(bool reseed = false)
    {
        var report = new StringBuilder();
        // The Packling first: the Summoner and the Giant call it.
        foreach (EnemyRecipe recipe in new[] { Packling(), Charger(), Ambusher(), Spitter(), Bat(), Drake() })
            report.AppendLine(EnemyKit.Placeholder(recipe, reseed));
        report.AppendLine(EnemyKit.Placeholder(Summoner(), reseed));
        report.AppendLine(EnemyKit.Placeholder(Giant(), reseed));
        return report.ToString();
    }

    // One attack: timings in seconds (no clip: WindUpClip 0, the "clip" is the hit and the recovery).
    static EnemyAttack A(string name, AttackKind kind, Vector2 range, float windUp, float hit, float duration, float recovery, float cooldown,
        float damage, float reach, float arc, float weight = 1f) => new()
    {
        Name = name,
        Kind = kind,
        Range = range,
        WindUp = windUp,
        WindUpClip = 0f,
        HitTime = hit,
        Duration = duration,
        Recovery = recovery,
        Cooldown = cooldown,
        DamageScale = damage,
        Reach = reach,
        Arc = arc,
        Weight = weight,
        Ranks = Vector2Int.zero,
    };

    static AnimationCurve Curve(params (float x, float y)[] keys)
    {
        var curve = new AnimationCurve();
        foreach ((float x, float y) in keys)
            curve.AddKey(new Keyframe(x, y));
        return curve;
    }

    static RangedSettings Shot(string name, string projectile, float speed, float aim)
    {
        string folder = $"{EnemyKit.Placeholders}/{name}";
        System.IO.Directory.CreateDirectory(folder);
        var shot = EnemyKit.LoadOrCreate<RangedSettings>($"{folder}/{name}_Shot.asset");
        shot.Projectile = AssetDatabase.LoadAssetAtPath<ProjectileDefinition>(Projectiles + projectile);
        shot.StraightSpeed = speed;
        shot.MaxLobSpeed = speed * 1.2f;
        shot.AimHeight = aim;
        shot.Spread = 3f;
        shot.MinRange = 3f;
        shot.MaxRange = 22f;
        EnemyKit.Save(shot);
        return shot;
    }

    static EnemyRecipe Packling() => new()
    {
        Name = "Placeholder_Packling",
        Shape = PlaceholderShape.Biped,
        Height = 1.1f,
        Width = 0.55f,
        Colour = new Color(0.55f, 0.45f, 0.3f),
        Health = 60f,
        Speed = 3.4f,
        Damage = 8f,
        Ranks = "EnemyRanks",
        Reaction = "EnemyReaction_Light",
        Group = new Vector2Int(3, 5),
        AgentRadius = 0.35f,
        Attacks = () => new List<EnemyAttack>
        {
            A("Swipe", AttackKind.Strike, new(0f, 1.6f), 0.45f, 0.15f, 0.5f, 0.4f, 1.5f, 1f, 1.7f, 100f),
            A("Lunge", AttackKind.Strike, new(2.5f, 4.5f), 0.55f, 0.2f, 0.6f, 0.6f, 4f, 1.2f, 1.8f, 80f, 0.6f),
        },
        Melee = melee =>
        {
            melee.CircleBand = new Vector2(3.5f, 5.5f);
            melee.FleeBelow = 0.2f;
            melee.Attacks[1].Lunge = 2.5f;
        },
        Ecology = ecology =>
        {
            ecology.Faction = EnemyFaction.Beasts;
            ecology.Leash = 40f;
        },
    };

    static EnemyRecipe Charger() => new()
    {
        Name = "Placeholder_Charger",
        Shape = PlaceholderShape.Beast,
        Height = 1.4f,
        Width = 0.9f,
        Colour = new Color(0.7f, 0.35f, 0.2f),
        Health = 260f,
        Speed = 4.2f,
        Damage = 18f,
        Reaction = "EnemyReaction_Heavy",
        Group = new Vector2Int(1, 2),
        AgentRadius = 0.6f,
        Attacks = () =>
        {
            EnemyAttack charge = A("Charge", AttackKind.Strike, new(5f, 12f), 0.9f, 0.6f, 1f, 0.8f, 6f, 1.6f, 3.5f, 90f, 2f);
            charge.Lunge = 9f;
            charge.Token = AttackToken.Charge;
            charge.Interruptible = false;
            charge.MissStumble = 2.2f;
            charge.Push = 900f;
            charge.MarksGround = true;
            charge.Score.ByDistance = Curve((5f, 0.6f), (8f, 1.5f), (12f, 0.8f));
            EnemyAttack gore = A("Gore", AttackKind.Strike, new(0f, 2f), 0.55f, 0.2f, 0.6f, 0.5f, 2f, 1f, 2f, 110f);
            gore.Push = 300f;
            return new List<EnemyAttack> { charge, gore };
        },
        Melee = melee => melee.CircleBand = new Vector2(7f, 11f),
        Ecology = ecology => ecology.Faction = EnemyFaction.Beasts,
    };

    static EnemyRecipe Ambusher() => new()
    {
        Name = "Placeholder_Ambusher",
        Shape = PlaceholderShape.Blob,
        Height = 1f,
        Width = 1.2f,
        Colour = new Color(0.35f, 0.45f, 0.25f),
        Health = 140f,
        Speed = 3.6f,
        Damage = 16f,
        Tree = "Ambush",
        AgentRadius = 0.55f,
        Attacks = () =>
        {
            EnemyAttack pounce = A("Pounce", AttackKind.Strike, new(0f, 4f), 0.35f, 0.25f, 0.5f, 0.9f, 3f, 1.3f, 1.8f, 100f);
            pounce.Lunge = 3f;
            pounce.Push = 500f;
            return new List<EnemyAttack> { pounce, A("Bite", AttackKind.Strike, new(0f, 1.6f), 0.45f, 0.15f, 0.4f, 0.4f, 1.2f, 0.8f, 1.6f, 90f) };
        },
        Melee = melee =>
        {
            melee.CircleBand = Vector2.zero;
            melee.HideDepth = 0.8f;
        },
        Definition = definition =>
        {
            // It only notices a player who comes close (or makes noise, or hits it).
            definition.SpotRange = 6f;
            definition.NightSpotRange = 5f;
            definition.FeelRange = 4f;
        },
    };

    static EnemyRecipe Spitter() => new()
    {
        Name = "Placeholder_Spitter",
        Shape = PlaceholderShape.Blob,
        Height = 1.2f,
        Width = 0.9f,
        Colour = new Color(0.4f, 0.75f, 0.3f),
        Health = 90f,
        Speed = 2.6f,
        Damage = 12f,
        Group = new Vector2Int(1, 2),
        Attacks = () =>
        {
            EnemyAttack spit = A("Spit", AttackKind.Throw, new(6f, 18f), 0.7f, 0.3f, 0.6f, 0.4f, 2.2f, 1f, 1f, 360f);
            spit.Throw = Shot("Placeholder_Spitter", "Dagger_Projectile.asset", 20f, 1.1f);
            spit.Token = AttackToken.Ranged;
            spit.Score.ByHeight = Curve((-2f, 0.8f), (0f, 1f), (3f, 1.6f));
            return new List<EnemyAttack> { spit };
        },
        Melee = melee => melee.CircleBand = new Vector2(9f, 14f),
        Spots = spots =>
        {
            spots.ShootRange = new Vector2(8f, 16f);
            spots.Height = 0.6f;
            spots.Sight = 2f;
        },
    };

    static EnemyRecipe Summoner() => new()
    {
        Name = "Placeholder_Summoner",
        Shape = PlaceholderShape.Biped,
        Height = 1.9f,
        Width = 0.7f,
        Colour = new Color(0.45f, 0.3f, 0.65f),
        Health = 180f,
        Speed = 2.8f,
        Damage = 14f,
        Threat = 2f,
        Attacks = () =>
        {
            EnemyAttack summon = A("Summon", AttackKind.Cast, new(4f, 24f), 1.2f, 0.4f, 0.8f, 0.6f, 14f, 0f, 1f, 360f, 2f);
            summon.Effects.Add(new SummonEffect
            {
                Card = AssetDatabase.LoadAssetAtPath<EnemySpawnCard>($"{EnemyKit.Placeholders}/Placeholder_Packling/Placeholder_Packling_Card.asset"),
                Count = 2,
                MaxAlive = 4,
            });
            summon.Token = AttackToken.Ranged;
            EnemyAttack cry = A("War cry", AttackKind.Cast, new(0f, 24f), 0.8f, 0.3f, 0.6f, 0.5f, 16f, 0f, 1f, 360f);
            cry.Effects.Add(new BuffEffect { Stat = EnemyStat.AttackDamage, Multiply = 1.3f, Seconds = 8f, Radius = 12f });
            cry.Token = AttackToken.Ranged;
            // It cries when its allies are near (they get the buff).
            cry.Score.ByAllies = Curve((0f, 0.1f), (2f, 1f), (4f, 2f));
            EnemyAttack bolt = A("Bolt", AttackKind.Throw, new(5f, 18f), 0.6f, 0.3f, 0.6f, 0.4f, 2.5f, 1f, 1f, 360f);
            bolt.Throw = Shot("Placeholder_Summoner", "Spear_Projectile.asset", 22f, 1.2f);
            bolt.Token = AttackToken.Ranged;
            return new List<EnemyAttack> { summon, cry, bolt };
        },
        Melee = melee => melee.CircleBand = new Vector2(9f, 14f),
        Ecology = ecology => ecology.Faction = EnemyFaction.Beasts,
    };

    static EnemyRecipe Bat() => new()
    {
        Name = "Placeholder_Bat",
        Shape = PlaceholderShape.Winged,
        Height = 0.5f,
        Width = 0.45f,
        Colour = new Color(0.25f, 0.2f, 0.3f),
        Health = 30f,
        Speed = 3.5f,
        Damage = 6f,
        Group = new Vector2Int(3, 4),
        Reaction = "EnemyReaction_Light",
        AgentRadius = 0.3f,
        Parts =
        {
            new PartRecipe { Name = "WingL", Centre = new Vector3(-0.45f, 0.3f, 0f), Size = new Vector3(0.5f, 0.05f, 0.35f), Zone = HitZone.Limb,
                Multiplier = 1f, Critical = false, Health = 12f, Break = new PartBreak { Stagger = 0f, Grants = CreatureTag.WingBroken } },
            new PartRecipe { Name = "WingR", Centre = new Vector3(0.45f, 0.3f, 0f), Size = new Vector3(0.5f, 0.05f, 0.35f), Zone = HitZone.Limb,
                Multiplier = 1f, Critical = false, Health = 12f, Break = new PartBreak { Stagger = 0f, Grants = CreatureTag.WingBroken } },
        },
        Attacks = () =>
        {
            EnemyAttack swoop = A("Swoop bite", AttackKind.Strike, new(0f, 7f), 0.5f, 0.35f, 0.6f, 0.5f, 2.5f, 1f, 1.8f, 120f);
            swoop.AirMove = AirMove.Swoop;
            swoop.Mode = AttackMode.Air;
            return new List<EnemyAttack> { swoop };
        },
        Melee = melee => melee.CircleBand = new Vector2(3f, 7f),
        Flight = flight =>
        {
            flight.CanLand = false;
            flight.StartsFlying = true;
            flight.CruiseHeight = new Vector2(2.5f, 4.5f);
            flight.SpeedMultiplier = 1.6f;
            flight.Acceleration = 14f;
            flight.Radius = 0.3f;
            flight.Stamina = 0f;
        },
    };

    static EnemyRecipe Drake() => new()
    {
        Name = "Placeholder_Drake",
        Shape = PlaceholderShape.Winged,
        Height = 1.6f,
        Width = 1.1f,
        Colour = new Color(0.25f, 0.45f, 0.4f),
        Health = 450f,
        Speed = 3.2f,
        Damage = 20f,
        Threat = 3f,
        Reaction = "EnemyReaction_Heavy",
        Size = BodySize.Large,
        AgentRadius = 0.8f,
        Parts =
        {
            new PartRecipe { Name = "WingL", Centre = new Vector3(-1.1f, 1f, 0f), Size = new Vector3(1.2f, 0.08f, 0.8f), Zone = HitZone.Limb,
                Multiplier = 1f, Critical = false, Health = 120f, Break = new PartBreak { Stagger = 1.5f, Grants = CreatureTag.WingBroken } },
            new PartRecipe { Name = "WingR", Centre = new Vector3(1.1f, 1f, 0f), Size = new Vector3(1.2f, 0.08f, 0.8f), Zone = HitZone.Limb,
                Multiplier = 1f, Critical = false, Health = 120f, Break = new PartBreak { Stagger = 1.5f, Grants = CreatureTag.WingBroken } },
        },
        Attacks = () =>
        {
            RangedSettings spitShot = Shot("Placeholder_Drake", "Dagger_Projectile.asset", 18f, 1f);
            EnemyAttack bite = A("Bite", AttackKind.Strike, new(0f, 2.4f), 0.55f, 0.2f, 0.6f, 0.5f, 2f, 1f, 2.4f, 90f);
            bite.Mode = AttackMode.Ground;
            EnemyAttack tail = A("Tail swipe", AttackKind.Strike, new(0f, 3f), 0.6f, 0.25f, 0.7f, 0.6f, 4f, 1.2f, 3f, 200f, 0.5f);
            tail.Mode = AttackMode.Ground;
            tail.Push = 600f;
            tail.Score.ByAngle = Curve((0f, 0.2f), (90f, 1f), (180f, 4f));
            EnemyAttack spit = A("Spit", AttackKind.Throw, new(5f, 16f), 0.7f, 0.3f, 0.6f, 0.4f, 3f, 0.8f, 1f, 360f);
            spit.Throw = spitShot;
            spit.Token = AttackToken.Ranged;
            EnemyAttack volley = A("Spit volley", AttackKind.Throw, new(5f, 18f), 0.9f, 0.3f, 0.6f, 0.6f, 5f, 0.7f, 1f, 360f);
            volley.Throw = spitShot;
            volley.Shots = 3;
            volley.ShotFan = 9f;
            volley.Mode = AttackMode.Air;
            volley.Token = AttackToken.Ranged;
            EnemyAttack swoop = A("Swoop claw", AttackKind.Strike, new(0f, 9f), 0.7f, 0.4f, 0.7f, 0.6f, 4f, 1.3f, 2.6f, 120f);
            swoop.AirMove = AirMove.Swoop;
            swoop.Mode = AttackMode.Air;
            swoop.Push = 500f;
            EnemyAttack dive = A("Dive slam", AttackKind.Strike, new(0f, 10f), 1.1f, 0.5f, 0.8f, 1.2f, 12f, 1.8f, 3.5f, 360f, 0.6f);
            dive.AirMove = AirMove.DiveLand;
            dive.Mode = AttackMode.Air;
            dive.Push = 800f;
            dive.MarksGround = true;
            dive.Requires = CreatureTag.Enraged;
            return new List<EnemyAttack> { bite, tail, spit, volley, swoop, dive };
        },
        Melee = melee => melee.CircleBand = new Vector2(4f, 8f),
        Flight = flight =>
        {
            flight.CanLand = true;
            flight.StartsFlying = false;
            flight.CruiseHeight = new Vector2(5f, 7f);
            flight.SpeedMultiplier = 1.5f;
            flight.Acceleration = 7f;
            flight.Radius = 1f;
            flight.Stamina = 15f;
            flight.GroundTime = new Vector2(8f, 12f);
            flight.TakeOffBelowHealth = 0.7f;
            flight.TakeOffWhenTargetAbove = 2.5f;
            flight.LandDistance = 6f;
        },
        Rage = rage =>
        {
            rage.GainPerHealthShare = 3f;
            rage.EnragedTime = 12f;
            rage.TiredTime = 6f;
            rage.RoarTime = 1.2f;
        },
        Ecology = ecology =>
        {
            ecology.Faction = EnemyFaction.Dragons;
            ecology.Leash = 50f;
        },
    };

    static EnemyRecipe Giant() => new()
    {
        Name = "Placeholder_Giant",
        Shape = PlaceholderShape.Giant,
        Height = 6f,
        Width = 2.2f,
        Colour = new Color(0.5f, 0.5f, 0.45f),
        Health = 3000f,
        Speed = 2f,
        Damage = 30f,
        Threat = 8f,
        MaxBlow = 60f,
        LootRolls = 5,
        Reaction = "EnemyReaction_Boss",
        Size = BodySize.Huge,
        AgentRadius = 1.6f,
        TurnSpeed = 90f,
        TurnInPlace = 60f,
        Parts =
        {
            new PartRecipe { Name = "Chest", Centre = new Vector3(0f, 3.4f, 0.95f), Size = new Vector3(1f, 1f, 0.3f), Zone = HitZone.WeakSpot,
                Multiplier = 3f, Critical = true, OpenWhile = CreatureTag.Exposed | CreatureTag.Tired, ClosedMultiplier = 0.3f,
                Colour = new Color(1f, 0.4f, 0.1f) },
            new PartRecipe { Name = "ArmL", Centre = new Vector3(-1.5f, 3.2f, 0f), Size = new Vector3(0.7f, 2.4f, 0.7f), Zone = HitZone.Limb,
                Multiplier = 0.8f, Critical = false, Health = 400f, Break = new PartBreak { Stagger = 3f, Grants = CreatureTag.ArmBroken },
                Colour = new Color(0.4f, 0.4f, 0.36f) },
            new PartRecipe { Name = "ArmR", Centre = new Vector3(1.5f, 3.2f, 0f), Size = new Vector3(0.7f, 2.4f, 0.7f), Zone = HitZone.Limb,
                Multiplier = 0.8f, Critical = false, Colour = new Color(0.4f, 0.4f, 0.36f) },
        },
        Attacks = () =>
        {
            EnemyAttack slam = A("Slam", AttackKind.Strike, new(0f, 5.5f), 1.4f, 0.4f, 1f, 1.6f, 6f, 2f, 5f, 120f, 1.5f);
            slam.Grants = CreatureTag.Exposed;
            slam.MarksGround = true;
            slam.Push = 1200f;
            slam.Interruptible = false;
            EnemyAttack overhead = A("Overhead smash", AttackKind.Strike, new(0f, 6f), 1.6f, 0.5f, 1.2f, 1.4f, 9f, 2.5f, 6f, 60f);
            overhead.BlockedBy = CreatureTag.ArmBroken;
            overhead.Push = 1500f;
            overhead.Interruptible = false;
            EnemyAttack sweep = A("Sweep", AttackKind.Strike, new(0f, 6f), 1f, 0.35f, 0.9f, 1f, 4f, 1.2f, 6f, 200f);
            sweep.Push = 900f;
            EnemyAttack stomp = A("Stomp", AttackKind.Strike, new(0f, 3.5f), 0.9f, 0.3f, 0.8f, 1f, 5f, 1.4f, 4f, 360f);
            stomp.Push = 700f;
            stomp.Score.ByAngle = Curve((0f, 0.5f), (120f, 1f), (180f, 3f));
            return new List<EnemyAttack> { slam, overhead, sweep, stomp };
        },
        Melee = melee =>
        {
            melee.CircleBand = Vector2.zero;
            melee.HoldDistance = 5f;
        },
        Rage = rage =>
        {
            rage.GainPerHealthShare = 2.5f;
            rage.EnragedTime = 15f;
            rage.TiredTime = 8f;
            rage.RoarTime = 1.8f;
            rage.RoarUnhurt = true;
        },
        Ecology = ecology =>
        {
            ecology.Faction = EnemyFaction.None;
            ecology.Leash = 30f;
            ecology.LeashGrace = 5f;
        },
        Boss = boss =>
        {
            boss.Title = LocalizationKit.Ref(MB13.Aipocalypse.Core.LocalizationSystem.Loc.CreaturesTable, "enemy.boss.placeholder_giant");
            boss.Phases = new List<BossSettings.Phase>
            {
                new() { Name = "Fresh", StartsBelow = 1f, RoarTime = 0f },
                new()
                {
                    Name = "Wounded", StartsBelow = 0.5f, AttackRate = 1.25f, RoarTime = 2f,
                    Adds = AssetDatabase.LoadAssetAtPath<EnemySpawnCard>($"{EnemyKit.Placeholders}/Placeholder_Packling/Placeholder_Packling_Card.asset"),
                    AddCount = 3,
                },
            };
        },
    };
}
