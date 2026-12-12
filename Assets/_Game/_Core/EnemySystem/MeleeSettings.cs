using System.Collections.Generic;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Tuning of the Melee subtree (hunt a target, chase, swing; wander when there's none), read by its tasks. Damage per blow
    // is the AttackDamage stat.
    [CreateAssetMenu(fileName = "MeleeSettings", menuName = "Aipocalypse/Enemies/Melee Settings")]
    public sealed class MeleeSettings : ScriptableObject
    {
        [Min(0.1f), Tooltip("Seconds between two target choices while hunting (sooner when the target can't be targeted any more)")]
        public float RetargetInterval = 1f;
        [Range(0, TargetSelector.MaxBreachCandidates), Tooltip("With no path to its target, it attacks the weakest of this many " +
            "nearest standing barriers (fence segments, gates). 0 = never; it also needs a Fence weight in the definition's Targets")]
        public int BreachCandidates = 5;
        [Range(0, 10), Tooltip("Once a way in is open (a gap, an open gate) it stops hitting a barrier and goes through, unless this " +
            "many of its own blows or fewer would break it: then it finishes the job first")]
        public int FinishBreachBlows = 2;
        [Min(0f), Tooltip("With a way in open, metres the walk through it may add to going straight at the target before it breaks " +
            "its own way in instead (the gap is on the far side)")]
        public float GapDetour = 15f;
        [Range(0f, 1f), Tooltip("With a way in open, this share of the enemies hunting keep breaking a second one: those at the fence " +
            "for whom the open way is furthest")]
        public float BreakerShare = 0.34f;
        [Min(0), Tooltip("At least this many keep breaking while a way in is open (never all of them: a lone one takes the gap)")]
        public int MinBreakers = 1;
        [Min(0f), Tooltip("Metres a new breach keeps from an open way in, so breakers make another gap instead of widening the first")]
        public float GapSpacing = 6f;
        [Min(0f), Tooltip("Within this many metres of a way in it fits through (wider than its body), it always goes through instead " +
            "of breaking a new one. Ways in narrower than its body it widens instead")]
        public float GapNear = 8f;
        [Min(0f), Tooltip("Metres from the target where it takes its fighting stance and sprints")]
        public float EngageRadius = 5f;
        [Min(0.1f), Tooltip("Move speed multiplier while hunting from afar (an EnemyStats modifier on MoveSpeed)")]
        public float ApproachSpeedMultiplier = 1.6f;
        [Min(1f), Tooltip("Move speed multiplier inside EngageRadius")] public float ChaseSpeedMultiplier = 2.5f;
        [Min(0f), Tooltip("Metres the target must move before the chase re-paths; far away, a tenth of the distance if that's more")]
        public float RepathDistance = 0.5f;
        [Min(0.5f), Tooltip("Metres from the target where an enemy without an attack slot (AttackSlots) waits its turn, on its own " +
            "spot round the target so a crowd surrounds instead of queueing")]
        public float HoldDistance = 3.5f;
        [Min(0f), Tooltip("Seconds a waiting enemy keeps its spot round the target before it picks another; 0 = it keeps it")]
        public float HoldShuffleTime = 4f;
        [Min(0f), Tooltip("Metres from its objective (the farm's middle, for a raider that hasn't noticed the player) where it counts " +
            "as arrived and roams there instead")]
        public float ObjectiveRadius = 10f;
        [Range(0f, 60f), Tooltip("Most degrees an enemy's approach turns off the straight line (each picks its own side and amount), so a group fans out instead of running single file")]
        public float FlankAngle = 30f;
        [Min(0f), Tooltip("Metres from the target beyond which the approach keeps its full angle; it straightens towards the target from here in to EngageRadius")]
        public float FlankFadeDistance = 25f;

        [Header("Attacks (against the player; fences and the farm get the swing below)")]
        [Tooltip("What it can do: each with its range, warning, clip, lunge and recovery. Empty = the single swing below")]
        public List<EnemyAttack> Attacks = new();
        [Min(1), Tooltip("Tokens its attacks cost on the AttackDirector: a heavy counts as 2")] public int TokenCost = 1;

        [Header("Fighting style (against the player)")]
        [Tooltip("Metres from the target it circles at while it waits its turn (min, max); x = 0: it closes straight in")]
        public Vector2 CircleBand = Vector2.zero;
        [Tooltip("Seconds it pauses between moves while circling (min, max): the hesitation that makes it read as wary")]
        public Vector2 Hesitation = new(0.3f, 0.9f);
        [Range(0f, 120f), Tooltip("Most degrees round the target one circling move covers")] public float CircleStep = 50f;
        [Range(0f, 1f), Tooltip("How much its circling prefers spots out of the player's view (their sides and back) and away " +
            "from other enemies, so a pair splits and one flanks; 0 = any spot")]
        public float FlankPreference = 0.6f;
        [Min(0f), Tooltip("Seconds after a hit (or while aimed at from afar) during which its circling prefers spots the player " +
            "can't see (behind a rock, a tree): it ducks into cover, then comes out to attack. 0 = never")]
        public float CoverWhenShot = 0f;
        [Min(0.1f), Tooltip("Move speed multiplier while circling")] public float CircleSpeedMultiplier = 1.4f;
        [Min(0f), Tooltip("Chance per second it dodges (a Maneuver attack) while the player aims at it; 0 = never")] public float DodgeChance;
        [Min(0f), Tooltip("Seconds between two dodges")] public float DodgeCooldown = 3f;
        [Range(0, 3), Tooltip("From this rank up (EnemyRankSettings; 1 = every rank, an unranked kind counts as I) it jukes while " +
            "closing in under fire (hit, or aimed at from afar): quick diagonal legs left and right, so it isn't a straight-line " +
            "target. 0 = never")]
        public int JukeFromRank;
        [Range(10f, 70f), Tooltip("Degrees off the straight line each juke leg runs")] public float JukeAngle = 40f;
        [Tooltip("Seconds of one juke leg before it cuts the other way (min, max)")] public Vector2 JukeTime = new(0.55f, 0.95f);
        [Min(0f), Tooltip("Metres from the target inside which it stops juking and goes straight in")] public float JukeMinDistance = 4f;
        [Range(1f, 30f), Tooltip("Degrees off the player's facing that count as aimed at")] public float AimedAngle = 8f;
        [Min(0f), Tooltip("Seconds a hit-and-run attack (EnemyAttack.Retreat) backs off for")] public float RetreatTime = 1.6f;
        [Min(0f), Tooltip("Seconds an exchange lasts once it lands its first swing in close: inside its CircleBand it stays in, " +
            "guard up, follows a step back and swings again as attacks come off cooldown, instead of backing out after each one; " +
            "then it breaks off to circle. 0 = it backs out after every swing")]
        public float PressTime;
        [Min(0f), Tooltip("Metres it never comes closer to the player than (it steps back if pushed inside), so it doesn't clip into them")]
        public float PersonalSpace = 1f;
        [Min(0f), Tooltip("Seconds the player must be out of its reach (up on a rock or a roof, nowhere it can stand within a blow) " +
            "before it stops trying: a thrower then keeps its throwing range, the others back off to cover and wait")]
        public float OutOfReachDelay = 1.5f;
        [Tooltip("Metres from the player it backs off to while they're out of reach (min, max); it prefers a spot they can't see")]
        public Vector2 OutOfReachBackOff = new(8f, 12f);
        [Min(0f), Tooltip("Seconds it waits out of reach before it leaves them (back to its own business); 0 = it never leaves")]
        public float OutOfReachGiveUp = 15f;
        [Min(0f), Tooltip("Seconds after leaving in which it doesn't spot the player again (a hit or a shot at it still does)")]
        public float OutOfReachIgnore = 20f;

        [Header("Morale (against the player)")]
        [Range(0f, 1f), Tooltip("Share of its health below which it flees for FleeTime, once a life (a squeal, then it runs); 0 = never")]
        public float FleeBelow;
        [Min(0f)] public float FleeTime = 3f;
        [Tooltip("It leads: when it dies, the others near it (AlertRadius × 1.5) rout for RoutTime")] public bool Leads;
        [Min(0f), Tooltip("Seconds its followers run when it dies")] public float RoutTime = 4f;
        [Min(0f), Tooltip("Metres a fleeing or routed enemy runs out to from the player")] public float FleeDistance = 18f;
        [Min(0.1f), Tooltip("Move speed multiplier while it walks in with its guard up (an intact shield) and no turn to attack")]
        public float GuardedApproachMultiplier = 1f;
        [Min(0.1f), Tooltip("Attack rate multiplier once its guard is broken (a shield lost): shorter warnings and cooldowns, it fights angry")]
        public float GuardBrokenMultiplier = 1f;

        [Header("Ambush (the Ambush tree)")]
        [Min(0f), Tooltip("Metres its body sinks into the ground while it lies in wait at home")] public float HideDepth = 1f;
        [Min(0f), Tooltip("Metres from home it walks back to before it hides again")] public float HideAtHome = 1.5f;

        [Header("Swing")]
        [Min(0.1f), Tooltip("Metres from the target (horizontal) a swing starts at")] public float AttackRange = 1.5f;
        [Min(0.1f), Tooltip("Seconds a swing takes, standing (cover the attack clips)")] public float AttackDuration = 1.2f;
        [Min(0f), Tooltip("Seconds after a swing before the next one")] public float AttackCooldown = 0.6f;
        [Min(0f), Tooltip("Seconds into the swing clip the blow lands; stepping out of reach before then dodges it")]
        public float HitTime = 0.5f;
        [Min(0f), Tooltip("Seconds of warning before each swing: it plants its feet, its eyes flare (EnemySystemSettings.WarningEyes) " +
            "and it growls while the clip's draw-back (WindUpClip) plays slowed down; the blow lands WindUp + HitTime - WindUpClip " +
            "after it starts. 0 = no warning")]
        public float WindUp;
        [Min(0f), Tooltip("Seconds of the swing clip's start (its draw-back, at most HitTime) stretched over WindUp")]
        public float WindUpClip;
        [Min(0.1f), Tooltip("Metres the blow reaches when it lands")] public float HitReach = 2f;
        [Range(10f, 360f), Tooltip("Degrees in front of the enemy the blow covers when it lands")] public float HitArc = 90f;

        void OnValidate()
        {
            HitTime = Mathf.Min(HitTime, AttackDuration);
            HitReach = Mathf.Max(HitReach, AttackRange);
            HoldDistance = Mathf.Max(HoldDistance, AttackRange + 0.5f);
        }
    }
}
