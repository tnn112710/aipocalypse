using System;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What an attack draws from the AttackDirector before it starts: only so many of each may be under way on one target.
    public enum AttackToken
    {
        Melee,
        Ranged,
        // A charge or leap that covers ground: rarer than a swing.
        Charge,
    }

    public enum AttackKind
    {
        // A blow that lands if the target is still within Reach and Arc at HitTime.
        Strike,
        // Throws Throw's projectile at HitTime.
        Throw,
        // A move that hurts nothing (a dodge, a hop back); needs no token, played when it's aimed at.
        Maneuver,
    }

    // One attack of a kind (MeleeSettings.Attacks): when it can be used, its warning, its clip, the ground it covers and how open
    // it leaves the attacker after. Times are seconds; the clip is the controller's attack state at AttackIndex Clip.
    [Serializable]
    public sealed class EnemyAttack
    {
        public string Name = "Swing";
        public AttackKind Kind = AttackKind.Strike;
        [Min(0f), Tooltip("Relative chance among the attacks ready to use (chance = weight / total)")] public float Weight = 1f;
        [Tooltip("Metres from the target it starts from (min, max): it closes in or backs off into this band first")]
        public Vector2 Range = new(0f, 1.6f);
        [Min(0), Tooltip("The controller's attack state (AttackIndex): the animspec's attack lines, from 0")] public int Clip;

        [Header("Timing")]
        [Min(0f), Tooltip("Seconds of warning (eyes flare, growl, the clip's draw-back slowed down). 0 = none (maneuvers)")]
        public float WindUp = 0.6f;
        [Min(0f), Tooltip("Seconds of the clip's start (its draw-back) stretched over WindUp")] public float WindUpClip = 0.15f;
        [Min(0f), Tooltip("Seconds into the clip the blow lands, or the throw lets go")] public float HitTime = 0.3f;
        [Min(0.1f), Tooltip("The clip's length (it stands while it plays)")] public float Duration = 1f;
        [Min(0f), Tooltip("Seconds it stays open after the clip (planted, slow to turn): the window to punish it")] public float Recovery = 0.4f;
        [Min(0f), Tooltip("Seconds before this attack can be used again")] public float Cooldown = 2f;

        [Header("Hit")]
        [Min(0f), Tooltip("Multiplies the AttackDamage stat")] public float DamageScale = 1f;
        [Min(0.1f), Tooltip("Metres the blow reaches when it lands")] public float Reach = 2f;
        [Range(10f, 360f), Tooltip("Degrees in front of it the blow covers")] public float Arc = 100f;
        [Tooltip("Throws: what it throws, how fast and where it aims (the projectile, speeds, aim height)")] public RangedSettings Throw;
        [Tooltip("Left on the ground at its feet when the blow lands, hit or miss (a ground pound's spore cloud); empty = none")]
        public GroundHazard Hazard;
        [Min(0f), Tooltip("Strikes: push (N·s) along its facing on what the blow hits. The player is thrown back at push / " +
            "PlayerMovementTuning.KnockMass m/s, and knocked down from its KnockdownSpeed (a tackle); 0 = none")]
        public float Push;
        [Min(0f), Tooltip("Strikes: seconds it stumbles (a stagger) when the blow misses, instead of its recovery: a dodged " +
            "charge leaves it open; 0 = it just recovers")]
        public float MissStumble;

        [Header("Movement")]
        [Min(0f), Tooltip("Metres it travels forward from the end of the warning to the blow (the clip's own travel: the body follows it)")]
        public float Lunge;
        [Min(0f), Tooltip("Maneuvers: metres it hops back")] public float Back;
        [Min(0f), Tooltip("Maneuvers: metres it hops to a side (picked at random)")] public float Side;

        [Header("Rules")]
        public AttackToken Token = AttackToken.Melee;
        [Tooltip("A stumble or a flinch stopping it during the warning cancels it; off = only a full stagger does (a committed charge)")]
        public bool Interruptible = true;
        [Tooltip("Hit and run: it backs off to its circling band after (MeleeSettings.RetreatTime)")] public bool Retreat;

        [Header("Ranks (EnemyRankSettings)")]
        [Tooltip("Ranks that use it (I = 1 to III = 3): a rank's extra moves. An unranked kind counts as rank I; (0, 0) = every rank")]
        public Vector2Int Ranks = new(1, EnemyRankSettings.Count);
        [Tooltip("Name of the attack it flows straight into, keeping its token and skipping its own cooldown (a combo's next blow); " +
            "a follow-up with Weight 0 is never picked on its own")]
        public string FollowUp;
        [Tooltip("Chance it follows up, at ranks I, II, III (0 = never)")] public Vector3 FollowUpChance;
        [Min(1), Tooltip("Throws: projectiles let go at once, fanned out (a volley)")] public int Shots = 1;
        [Min(0f), Tooltip("Throws: degrees between two projectiles of a volley")] public float ShotFan = 6f;
        [Tooltip("Throws: aims where the target is heading (its RangedSettings.Lead share) instead of where it stands")] public bool Leads;

        // Seconds from the start of the warning to the blow, and to the end of its recovery.
        public float TimeToHit => WindUp + HitTime - Mathf.Min(WindUpClip, HitTime);
        public float TotalTime => WindUp + Duration - Mathf.Min(WindUpClip, HitTime) + Recovery;

        public bool InRange(float distance) => distance >= Range.x && distance <= Range.y;

        // Whether a life of `rank` (0 = unranked, counts as I) uses it.
        public bool UsedAt(int rank)
        {
            if (Ranks.y <= 0)
                return true;
            int r = Mathf.Max(1, rank);
            return r >= Ranks.x && r <= Ranks.y;
        }

        public float FollowUpChanceAt(int rank) => Mathf.Clamp(rank, 1, EnemyRankSettings.Count) switch
        {
            1 => FollowUpChance.x,
            2 => FollowUpChance.y,
            _ => FollowUpChance.z,
        };
    }
}
