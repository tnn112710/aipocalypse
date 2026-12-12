using System;
using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.NavigationSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Editor.Enemies
{
    // The shape of a placeholder body (EnemyKit.Placeholder): primitives that read as a role from afar, no animation.
    public enum PlaceholderShape
    {
        // A capsule with a head: soldiers, casters.
        Biped,
        // A long box on its legs with a head in front: chargers, hounds.
        Beast,
        // A squat sphere: ambushers, slimes.
        Blob,
        // A sphere with two wings (breakable): bats, drakes.
        Winged,
        // A huge capsule with arms (breakable) and a chest weak spot: giants, bosses.
        Giant,
    }

    // A weak spot or breakable part on a placeholder: a primitive collider with its Hitbox (and BreakablePart when Health > 0).
    [Serializable]
    public sealed class PartRecipe
    {
        public string Name = "Part";
        [Tooltip("Centre in the body's metres (feet at 0, forward +z)")] public Vector3 Centre;
        public Vector3 Size = Vector3.one * 0.4f;
        public HitZone Zone = HitZone.WeakSpot;
        public float Multiplier = 2f;
        public bool Critical = true;
        [Tooltip("A weak spot that opens only with these tags (Hitbox.OpenWhile)")] public CreatureTag OpenWhile;
        public float ClosedMultiplier = 0.4f;
        [Tooltip("Damage that breaks it; 0 = never breaks")] public float Health;
        public PartBreak Break = new();
        public Color Colour = new(1f, 0.85f, 0.2f);
    }

    // A kind built by EnemyKit from data (115): its folder, body, stats, tree, attacks and framework parts. Placeholders give
    // a Shape (primitives); model kinds give their own builder the shared steps. Each Configure hook runs on its asset when
    // the kind is (re)seeded, so tuning stays in the assets afterwards.
    public sealed class EnemyRecipe
    {
        public string Name;
        public PlaceholderShape Shape = PlaceholderShape.Biped;
        [Tooltip("Metres tall (the body; feet at 0)")] public float Height = 1.8f;
        public float Width = 0.8f;
        public Color Colour = new(0.55f, 0.55f, 0.6f);
        public float Health = 100f, Speed = 3f, Damage = 10f, Threat = 1f;
        public Vector2 SizeRange = Vector2.one;
        public Vector2 KillTime;
        public float MaxBlow;
        public int LootRolls = 1;
        public BodySize Size = BodySize.Normal;
        public float AgentRadius = 0.45f;
        public float TurnSpeed = 300f, TurnInPlace = 200f;
        // The tree its behaviour runs: Melee (most), Ranged, Ambush, or Wander.
        public string Tree = "Melee";
        // EnemyReactionSettings in Data/Enemies: EnemyReactionSettings (medium), EnemyReaction_Light, _Heavy, _Boss.
        public string Reaction = "EnemyReactionSettings";
        // Its rank table in Data/Enemies (EnemyRanks…); empty = unranked.
        public string Ranks;
        // Its sounds borrowed from a kind (no new SoundIDs): Content/Enemies/<SoundsFrom>/<SoundsFrom>_Sounds.asset.
        public string SoundsFrom = "KoboldWarrior";
        public Vector2Int Group = new(1, 1);
        public List<PartRecipe> Parts = new();
        public Func<List<EnemyAttack>> Attacks;
        public Action<MeleeSettings> Melee;
        public Action<RangedSettings> Ranged;
        public Action<EnemyDefinition> Definition;
        public Action<RageSettings> Rage;
        public Action<FlightSettings> Flight;
        public Action<EcologySettings> Ecology;
        public Action<SpotWeights> Spots;
        public Action<EnemyReactions> Reactions;
        public Action<BossSettings> Boss;
    }
}
