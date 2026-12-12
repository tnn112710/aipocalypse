using System.Collections.Generic;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.EquipmentSystem;
using Sirenix.OdinInspector;
using MB13.Aipocalypse.Core.NavigationSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // One kind of enemy: its base stats, how it takes hits, and the behaviour tuning its tree's tasks read. Lives with the
    // enemy in Content/Enemies/<Name>/; behaviour and reaction tuning can be shared by several kinds.
    [CreateAssetMenu(fileName = "Enemy", menuName = "Aipocalypse/Enemies/Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Base value of each stat (MaxHealth, MoveSpeed in m/s, AttackDamage per blow); runtime modifiers apply on top (EnemyStats)")]
        Dictionary<EnemyStat, float> _stats = new() { { EnemyStat.MaxHealth, 100f }, { EnemyStat.MoveSpeed, 2f }, { EnemyStat.AttackDamage, 0f } };
        [SerializeField, Tooltip("What it hunts and how much it prefers each kind (TargetSelector: weight per metre); none = it hunts nothing")]
        Dictionary<TargetKind, float> _targets = new() { { TargetKind.Player, 1f } };
        [Range(0f, 0.5f), Tooltip("Each life's MoveSpeed is scaled by a random 1 ± this, so a group strings out instead of moving in step")]
        public float SpeedVariance = 0.12f;
        [Tooltip("Each life's body size is the prefab's scale times a random factor in this range (1, 1 = always the same), so a " +
            "group of small ones isn't a row of clones. Elites scale on top")]
        public Vector2 SizeRange = Vector2.one;
        [Min(0.05f), Tooltip("Metres from a destination that count as arrived")] public float StopDistance = 0.3f;
        [Tooltip("How wide it is for the ground it fits through: Large and Huge path on graphs of their own (EnemySystemSettings." +
            "BodyRadius), so a giant doesn't squeeze between trees. Its FollowerEntity radius should match")]
        public BodySize Size = BodySize.Normal;
        [Min(0f), Tooltip("Degrees per second it turns while walking and on the spot; 0 = the FollowerEntity's own. Big bodies turn " +
            "slowly, which is their opening")]
        public float TurnSpeed;
        [Range(0f, 1f), Tooltip("Camera shake (trauma) each of its steps gives the player up close (a giant's tread); 0 = none")]
        public float StepShake;
        [Min(0f), Tooltip("Metres at which its steps stop shaking the camera")] public float StepShakeRadius = 15f;
        [Min(0f), Tooltip("Seconds a spawned enemy stands still before it starts thinking, while its appear clip plays (placed enemies don't)")]
        public float AppearTime = 1f;
        [Min(0f), Tooltip("Up to this many seconds more, at random per enemy, so a group doesn't set off together")]
        public float AppearJitter = 0.5f;
        [Min(0f), Tooltip("Radius (m) of grass it bends around its feet, through the scene's GrassBendField; 0 = none")] public float GrassBendRadius = 0.6f;
        [Min(0f), Tooltip("Threat points it adds to an encounter (EncounterRecipe budgets): fodder 1, soldiers 2, elites 3, heavies 5")]
        public float Threat = 1f;
        [Min(0f), Tooltip("Most damage one of its melee blows deals, after its rank and the attack's DamageScale (user, 2026-12-12: no " +
            "single blow takes most of the player's health); 0 = no cap")]
        public float MaxBlowDamage;
        [Tooltip("Seconds of steady body hits from the reference rifle (EnemySystemSettings.ReferenceGun, perfect aim, no armour) " +
            "this kind should take to kill (min, max): its toughness band, checked by EnemyToughnessTests. Toughness should come " +
            "from armour and weak spots more than from health. (0, 0) = unchecked")]
        public Vector2 KillTime;
        [Tooltip("A ranked kind's KillTime bands at ranks II and III (KillTime is rank I's): each rank stays a fight, not a sponge. (0, 0) = unchecked")]
        public Vector2 KillTimeII, KillTimeIII;

        [Header("Senses")]
        [Min(0f), Tooltip("Metres within which it can spot the player: in its view cone (or within FeelRange) with nothing solid " +
            "in the way (a fence is seen through). 0 = it always knows where the player is")]
        public float SpotRange = 20f;
        [Min(0f), Tooltip("SpotRange when the player stands in the dark (the player's Darkness 1 at night, blended by it at dusk)")]
        public float NightSpotRange = 15f;
        [Range(10f, 360f), Tooltip("Width of its view cone in degrees; it doesn't spot what's outside it (beyond FeelRange)")]
        public float SightAngle = 130f;
        [Min(0f), Tooltip("Metres all round within which it spots the player even behind it")] public float FeelRange = 2.5f;
        [Range(0f, 1f), Tooltip("Spotting speed at the edge of the view cone, as a share of straight ahead (side vision is slower)")]
        public float SideSpotShare = 0.35f;
        [Tooltip("Seconds of a clear view it takes to spot the player: x up close, y at SpotRange. The meter fades out of view")]
        public Vector2 SpotTime = new(0.25f, 1.6f);
        [Min(1f), Tooltip("Spotting runs this many times faster while it is searching (it heard or felt something)")]
        public float SuspiciousSpotMultiplier = 1.5f;
        [Range(0f, 1f), Tooltip("Share of the spot meter at which a glimpse makes it suspicious: it stops and searches the spot")]
        public float SuspectAt = 0.35f;
        [Tooltip("Seconds a calm one stops and turns to look when it glimpses the player (min, max): a double take, so a player in " +
            "the open isn't missed just because it wandered on; 0 = it keeps wandering")]
        public Vector2 GlanceTime = new(1.2f, 2f);
        [Tooltip("Seconds it stands and stares towards a noise before going to search it (min, max)")]
        public Vector2 ReactTime = new(0.8f, 1.5f);
        [Tooltip("Seconds it stands, faces the player and roars when it spots them, before it moves (min, max); shorter when it " +
            "was already searching in a hurry")]
        public Vector2 SpottedTime = new(0.7f, 1.1f);
        [Min(0f), Tooltip("Metres around it within which enemies come to search when it spots the player or is hit (one hop: " +
            "they don't pass it on)")]
        public float AlertRadius = 12f;
        [Min(0f), Tooltip("Metres within which it hears a normal gunshot (× the gun's loudness: a suppressor carries less) and " +
            "searches where it came from. 0 = deaf")]
        public float HearingRange = 30f;
        [Min(0f), Tooltip("A shot whose line passes within this many metres of it (a bullet flying past, an impact beside it) " +
            "makes it run to search the shooter, however far away. 0 = never")]
        public float ShotAtRadius = 3f;
        [Tooltip("How far off its guess of where a noise came from is, per metre of distance: x a sound heard, y shot at or hit")]
        public Vector2 GuessError = new(0.35f, 0.2f);
        [Min(0f), Tooltip("The most a guess is off, in metres")] public float MaxGuessError = 10f;
        [Min(0f), Tooltip("Seconds without a sight of the player (out of 1.5 × SpotRange, or behind something) before it forgets " +
            "them and goes back to its objective or roams")]
        public float LoseSightTime = 6f;
        [Min(0f), Tooltip("When it loses sight of the player it runs to where they were going: their last seen spot plus this " +
            "many seconds of their last seen velocity, then searches there")]
        public float LostSightLead = 0.8f;
        [Min(0f), Tooltip("Seconds it searches after losing the player or hearing something: it goes to where it last saw or " +
            "heard them and looks round (the Melee tree); 0 = it forgets at once")]
        public float SearchTime = 8f;
        [Tooltip("Seconds after a search runs out (it gave up and went back to its own business) before it comes back once to " +
            "check the spot (min, max); 0 = never")]
        public Vector2 RecheckDelay = new(15f, 30f);
        [Tooltip("What blocks its sight; its own layer (other enemies) and barriers never do")]
        public LayerMask SightBlockers = Physics.DefaultRaycastLayers;
        [InlineEditor, Tooltip("Its elite tier (chance, stats, mark); empty = never elite. Ignored when it has Ranks")] public EliteSettings Elite;
        [InlineEditor, Tooltip("Its ranks I-III (size, stats, stagger, loot; colour from its RankLook): set, every life is a rank and " +
            "never elite; empty = unranked (bosses)")]
        public EnemyRankSettings Ranks;
        [Required, InlineEditor, Tooltip("Knockback, hit reactions and how long the body stays (EnemyBody)")] public EnemyReactionSettings Reaction;
        [Required, InlineEditor, Tooltip("Read by the Wander subtree's tasks")] public WanderSettings Wander;
        [InlineEditor, Tooltip("Read by the Melee subtree's tasks; empty for kinds that don't fight (they ignore the player)")]
        public MeleeSettings Melee;
        [InlineEditor, Tooltip("Read by the Ranged subtree's tasks; empty for kinds that don't throw or shoot")]
        public RangedSettings Ranged;
        [InlineEditor, Tooltip("Glances, fidgets and leaning of an animated model (EnemyAnimator); empty for unanimated kinds")]
        public EnemyAnimationSettings Animation;
        [InlineEditor, Tooltip("Voice, swing, impact and footsteps (EnemyVoice); empty = silent")] public EnemySoundSet Sounds;
        [InlineEditor, Tooltip("What its body holds when it dies (searched through its LootContainer); empty = nothing")]
        public LootTable Loot;
        [Tooltip("Left where it dies (a Mushroom Minion's spore burst: HazardField); empty = none")] public GroundHazard DeathHazard;
        [Min(1), Tooltip("Times its Loot is rolled when it dies: tougher kinds carry more (ammo back for the ammo spent on them)")]
        public int LootRolls = 1;
        [InlineEditor, Tooltip("A boss: its phases and boss bar (BossSettings); empty = not a boss")] public BossSettings Boss;

        [Header("Framework parts (each empty = off for this kind)")]
        [InlineEditor, Tooltip("What it does when something happens (EnemyReactions); empty = EnemySystemSettings.DefaultReactions")]
        public EnemyReactions Reactions;
        [InlineEditor, Tooltip("The monster loop: damage fills a rage meter, then it's Enraged, then Tired (RageSettings)")] public RageSettings Rage;
        [InlineEditor, Tooltip("It flies (FlightSettings; the prefab needs AirLegs): a flyer, or a hybrid that takes off and lands")]
        public FlightSettings Flight;
        [InlineEditor, Tooltip("Its faction, home ground, leash and sleep (EcologySettings)")] public EcologySettings Ecology;
        [InlineEditor, Tooltip("How it scores spots to hold, flank or shoot from (SpotQuery); empty = EnemySystemSettings.DefaultSpots")]
        public SpotWeights Spots;

        public IReadOnlyDictionary<TargetKind, float> Targets => _targets;

        public float BaseStat(EnemyStat stat) => _stats != null && _stats.TryGetValue(stat, out float value) ? value : 0f;
        public bool HasBaseStat(EnemyStat stat) => _stats != null && _stats.ContainsKey(stat);

#if UNITY_EDITOR
        // Setup scripts and tests only: runtime code never writes definitions.
        public void SetBaseStat(EnemyStat stat, float value)
        {
            _stats ??= new Dictionary<EnemyStat, float>();
            _stats[stat] = value;
        }

        public void SetTargetWeight(TargetKind kind, float weight)
        {
            _targets ??= new Dictionary<TargetKind, float>();
            _targets[kind] = weight;
        }
#endif
    }
}
