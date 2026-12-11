using MB13.Aipocalypse.Core.Effects;
using Sirenix.OdinInspector;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // How an enemy kind takes hits and dies: its weight class (Stagger), knockback from DamageInfo.Force, the flinch on every
    // hit and the hit stop, hit animations, how long the body stays, and its blood (pooled hit effects).
    [CreateAssetMenu(fileName = "EnemyReactionSettings", menuName = "Aipocalypse/Enemies/Enemy Reaction Settings")]
    public sealed class EnemyReactionSettings : ScriptableObject
    {
        [InlineEditor, Tooltip("Weight class: push scale and the stagger meter (flinch, stagger). Empty = full push, hits only twitch")]
        public StaggerProfile Stagger;
        [Min(0f), Tooltip("Push speed (m/s) per N·s of hit force. The push slides about speed / Drag metres")]
        public float KnockbackPerForce = 1.6f;
        [Min(0.1f), Tooltip("How fast the push dies out (1/s): higher = shorter, snappier slide")]
        public float KnockbackDrag = 8f;
        [Min(0f), Tooltip("Fastest push (m/s), whatever lands in one frame (a full shotgun blast)")]
        public float MaxKnockbackSpeed = 8f;
        [Min(0f), Tooltip("The killing hit pushes this many times harder, so a body is thrown back by a heavy shot")]
        public float KillPushScale = 2.6f;
        [Tooltip("The killing push is also scaled by a random factor in this range, so no two bodies fall the same")]
        public Vector2 KillPushRandom = new(0.85f, 1.25f);
        [Min(0f), Tooltip("Fastest push (m/s) of a killing hit: above the normal cap, so a heavier gun (a Desert Eagle, a full shotgun " +
            "blast, later rockets and heavy ammo: their Knockback) still throws a body further than a rifle")]
        public float MaxKillKnockbackSpeed = 14f;

        [Header("Hit flash"), Min(0f), Tooltip("Seconds the body lights up when hit; 0 = no flash")]
        public float HitFlashTime = 0.07f;
        [ColorUsage(false, true), Tooltip("Written to the property below on the body's skinned meshes while it flashes")]
        public Color HitFlashColor = new(1.4f, 1.4f, 1.4f, 1f);
        [Tooltip("Colour property of the body's shader the flash writes (its emission)")]
        public string HitFlashProperty = "_EmissionColor";
        [ColorUsage(false, true), Tooltip("Written to the same property while it's staggered and can be finished (the shove's finisher); " +
            "black = no glow")]
        public Color StaggerGlowColor = new(0.25f, 0.55f, 1.6f, 1f);

        [Min(0f), Tooltip("A killing hit pushes at least this share of full push, however heavy the kind (PushScale), so a body " +
            "is still thrown back by a big shot")]
        public float KillPushFloor = 0.6f;

        [Header("Flinch on every hit (HitFlinch: a spring on the struck bone, over the animation)")]
        [Min(0f), Tooltip("Degrees one unit of stagger power (an AK round) knocks the struck bone back, before the spring; 0 = none")]
        public float FlinchDegrees = 9f;
        [Min(0f), Tooltip("Most stagger power one hit counts (a shotgun blast's pellets each count)")] public float FlinchPowerCap = 3f;
        [Min(0f), Tooltip("Headshots knock the head this many times harder")] public float FlinchHeadScale = 1.6f;
        [Min(0f), Tooltip("Furthest a bone is bent (degrees), however much fire lands")] public float FlinchMaxDegrees = 28f;
        [Min(0.1f), Tooltip("How fast it springs back (Hz): higher = snappier")] public float FlinchFrequency = 3.5f;
        [Range(0.05f, 1f), Tooltip("Damping ratio: below 1 it overshoots a little before settling")] public float FlinchDamping = 0.45f;
        [Tooltip("Generic rigs only (humanoids use their head, chest, spine and thighs): bone names for head, chest, spine, left " +
            "thigh, right thigh; empty = that slot has none")]
        public string[] FlinchBones = new string[0];

        [Header("Hit stop on the struck enemy (its Animator freezes; real seconds)")]
        [Min(0f), Tooltip("A critical hit (headshot, weak spot)")] public float HitStopCritical = 0.05f;
        [Min(0f), Tooltip("A melee blow")] public float HitStopMelee = 0.08f;
        [Min(0f), Tooltip("The killing hit")] public float HitStopKill = 0.08f;
        [Min(0f), Tooltip("Gunshots freeze the pose longer the harder the frame's hits were (all of a shotgun blast's pellets add up; user, " +
            "2026-12-11): seconds per unit of stagger power above HitStopPowerFloor, at most HitStopPowerMax. A rifle round ~1.5, a " +
            "Desert Eagle 2.4, a full shotgun blast ~3, later rockets far more")]
        public float HitStopPerPower = 0.03f;
        [Tooltip("Off: gunshots freeze the pose only on criticals and kills, however heavy")] public bool WeaponHitStop = true;
        [Min(0f)] public float HitStopPowerFloor = 1.2f;
        [Min(0f)] public float HitStopPowerMax = 0.12f;

        [Header("Point blank (a shotgun's close-range bonus)")]
        [Tooltip("Off: no point-blank stagger or extra push")] public bool PointBlank = true;
        [Min(0f), Tooltip("Metres from the shooter within which a heavy enough blast staggers it outright")] public float PointBlankRange = 3f;
        [Min(0f), Tooltip("Stagger power of one frame's gunshots (a shotgun blast's pellets added up) that staggers it point blank")]
        public float PointBlankPower = 2.6f;
        [Min(1f), Tooltip("The point-blank blast also pushes this many times harder")] public float PointBlankPush = 1.6f;

        [Min(0f), Tooltip("Push speed (m/s) at which a hit plays the heavy reaction instead of the light one")]
        public float HeavyHitSpeed = 4f;
        [Min(0f), Tooltip("Seconds a body lies after dying before it sinks")]
        public float CorpseTime = 6f;
        [Min(0.01f), Tooltip("Seconds it takes to sink out of sight, then it's disabled")]
        public float SinkTime = 2f;
        [Min(0f), Tooltip("Metres it sinks")]
        public float SinkDepth = 1.2f;

        [Header("Hit effects (pooled; empty = none)")]
        [Tooltip("At the hit point, facing back along the shot")] public PooledEffect HitEffect;
        [Tooltip("A hit on a critical hitbox (headshot); empty = HitEffect")] public PooledEffect CriticalEffect;
        [Tooltip("Added on the killing hit")] public PooledEffect KillEffect;
        [Tooltip("Lingers on the body until it sinks (a Mushroom's spore wisps, a Kobold's drips; user, 2026-12-11); empty = none")]
        public PooledEffect CorpseEffect;

        [Header("Tumble (a heavy kill throws the body off its feet; user, 2026-12-11)")]
        [Tooltip("Off: every death plays its clip where it stands")] public bool Tumble = true;
        [Min(0f), Tooltip("Power of the killing hit (its stagger power, a shotgun blast's pellets added up, times the square root of the " +
            "kind's push scale) from which the body is thrown up and tipped back: a rifle round never, a Desert Eagle or a shotgun " +
            "blast on light and medium kinds, a heavy kind only to something like a rocket, a boss never")]
        public float TumblePower = 1.6f;
        [Min(0f), Tooltip("Upward m/s per unit of that power, at most TumbleMaxLift")] public float TumbleLift = 1.3f;
        [Min(0f)] public float TumbleMaxLift = 4f;
        [Range(0f, 90f), Tooltip("Degrees it tips back at the top of the arc (upright again as it lands into its death clip)")]
        public float TumbleTilt = 40f;
        [Min(0), Tooltip("Copies of each effect made with each enemy of the kind (prewarmed before a raid), so a fight's " +
            "first hits don't instantiate them")]
        public int EffectPrewarm = 12;
    }
}
