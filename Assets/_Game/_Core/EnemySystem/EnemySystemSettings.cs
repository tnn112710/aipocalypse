using System.Collections.Generic;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.NavigationSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // The enemy system's budgets and catalogue: shared by every enemy kind in a scene.
    [CreateAssetMenu(fileName = "EnemySystemSettings", menuName = "Aipocalypse/Enemies/Enemy System Settings")]
    public sealed class EnemySystemSettings : ScriptableObject
    {
        [Min(0.01f), Tooltip("Seconds between two thinks of one enemy's behaviour tree, at any frame rate. Lower = sharper, costlier")]
        public float ThinkInterval = 1f / 15f;
        [Min(1), Tooltip("Most trees ticked in one frame; a crowd past this thinks a little slower instead of spiking the frame")]
        public int MaxThinksPerFrame = 200;
        [Min(0f), Tooltip("Enemies farther than this from the player (m) think only every FarThinkInterval; 0 = all think at ThinkInterval")]
        public float FarThinkDistance = 60f;
        [Min(0.01f), Tooltip("Seconds between two thinks of a far enemy (it keeps walking in between)")]
        public float FarThinkInterval = 0.25f;

        [Header("Fights")]
        [SerializeField, Tooltip("How many enemies may close in on one target at once (AttackSlots); a kind without an entry is unlimited")]
        Dictionary<TargetKind, int> _attackersPerTarget = new() { { TargetKind.Player, 3 } };

        [Header("Spawning")]
        [Tooltip("Kinds this scene can spawn by name (enemy.spawn). Budgets, pooling and group spread: SpawnSystemSettings")]
        public List<EnemySpawnCard> Cards = new();
        [Tooltip("Fights made of roles this scene can play by name (lab.encounter)")]
        public List<EncounterRecipe> Encounters = new();

        [Header("Hearing the player move (EnemyHearing): share of an enemy's HearingRange their steps carry")]
        [Range(0f, 1f), Tooltip("Sprinting")] public float SprintNoise = 0.4f;
        [Range(0f, 1f), Tooltip("Walking or running")] public float WalkNoise = 0.12f;
        [Range(0f, 1f), Tooltip("Sneaking (crouched)")] public float CrouchNoise = 0f;
        [Min(0.05f), Tooltip("Seconds between two checks of the player's steps")] public float StepNoiseInterval = 0.4f;
        [Range(0f, 1f), Tooltip("A gunshot heard within this share of its reach (HearingRange × the shot's loudness) is close: the " +
            "enemy runs to search where it came from instead of walking (user, 2026-12-11)")]
        public float CloseShotShare = 0.4f;

        [Header("Big bodies (BodySizeGraphs)")]
        [SerializeField, Tooltip("Body radius (m) of each size class past Normal: the scene gets a graph for each, walkable for that " +
            "width, and enemies of that size (EnemyDefinition.Size) path only on it. Empty = everyone walks the scene's own graphs")]
        Dictionary<BodySize, float> _bodyRadius = new() { { BodySize.Large, 1.2f }, { BodySize.Huge, 2.4f } };

        [Header("Toughness")]
        [Tooltip("The rifle every kind's KillTime band is measured with (EnemyToughnessTests)")]
        public WeaponSystem.GunDefinition ReferenceGun;
        [Range(0.1f, 1f), Tooltip("Headshots must kill in at most this share of the body kill time (EnemyToughnessTests): " +
            "playing well pays")]
        public float HeadKillShare = 0.45f;

        [Header("Looks")]
        [Tooltip("Added to every enemy renderer: the night highlight (a light only enemies receive) picks them by it")]
        public RenderingLayerMask RenderingLayer;

        [Header("Sound")]
        [Tooltip("Eye material while an enemy winds up a blow (MeleeSettings.WindUp): one warning cue for every enemy, bright by " +
            "day too")]
        public Material WarningEyes;
        [Min(1), Tooltip("Most enemy footsteps played per second, all enemies together")] public int MaxFootstepsPerSecond = 12;
        [Tooltip("A puff kicked up at each stride of a running enemy, at its size (user, 2026-12-12); empty = none")]
        public Effects.PooledEffect FootDust;
        [Min(0f), Tooltip("Metres from the player within which strides kick up dust")] public float FootDustRange = 35f;
        [Min(0f), Tooltip("m/s: slower strides kick up none (a walk); a lunge or charge always does")] public float FootDustMinSpeed = 2.2f;
        [Min(0), Tooltip("Most dust puffs per second, all enemies together")] public int MaxFootDustPerSecond = 20;
        [Min(0), Tooltip("Most enemy voice lines (cries, shouts, calls) started per second, all enemies together; wind-up growls and " +
            "death cries always play but count. 0 = no cap")]
        public int MaxVoicesPerSecond = 6;

        [Header("Loot")]
        [Min(0), Tooltip("Most bodies left lying with loot; past this the oldest sinks with its loot. All of them sink at dawn")]
        public int MaxLootBodies = 20;
        [Min(0f), Tooltip("Seconds an emptied body lies before it sinks")] public float LootedBodySinkDelay = 3f;
        [Min(0), Tooltip("Auto-collected loot (Tokens) bursts out of a killed enemy as up to this many pickups instead of " +
            "waiting in the body. 0 = it stays in the body")]
        public int LootBurstPieces = 5;
        [Min(0f), Tooltip("Sideways speed of the burst (m/s)")] public float LootBurstSpeed = 2.5f;
        [Min(0f), Tooltip("Upward speed of the burst (m/s)")] public float LootBurstLift = 4f;
        [Min(0f), Tooltip("Height above the body's feet the burst starts (m)")] public float LootBurstHeight = 0.9f;
        [Min(0f), Tooltip("A kill within this many metres of the same loot still lying from earlier kills adds to it instead of " +
            "throwing new pickups (fewer pickups, none made once the pool is empty); 0 = always new ones")]
        public float LootMergeRadius = 4f;
        [Min(0), Tooltip("Pooled pickups of each burst item (Tokens) made when the scene starts, so kills don't instantiate them")]
        public int LootPrewarm = 25;

        [Header("Attack director (AttackDirector): who may start an attack on one target")]
        [Min(0), Tooltip("Melee attacks under way on one target at once (a heavy counts as 2)")] public int MeleeTokens = 2;
        [Min(0), Tooltip("Throws and shots under way on one target at once")] public int RangedTokens = 2;
        [Min(0), Tooltip("Charges and leaps under way on one target at once")] public int ChargeTokens = 1;
        [Min(0f), Tooltip("Seconds between two attacks starting on one target, so blows come one after another, never together")]
        public float MinAttackGap = 0.35f;
        [Min(0f), Tooltip("Seconds between two melee or charge attacks starting on one target (user, 2026-12-11: a group strikes one " +
            "after another, a beat apart, so each can be read and dodged); each gap is longer by up to MeleeGapJitter of itself")]
        public float MeleeAttackGap = 0.8f;
        [Tooltip("Off: melee attacks on one target are only MinAttackGap apart (no beat between them)")] public bool AttackRhythm = true;
        [Range(0f, 1f)] public float MeleeGapJitter = 0.3f;
        [Min(0), Tooltip("This many attacks started within BurstWindow give the target a breather; 0 = never")] public int BurstAttacks = 4;
        [Min(0.1f), Tooltip("Seconds the burst is counted over")] public float BurstWindow = 5f;
        [Min(0f), Tooltip("Seconds of the breather: no new attack starts on that target")] public float Breather = 1.5f;
        [Tooltip("A higher rank waiting for its turn goes first: lower ranks don't start an attack on that target until it has " +
            "(user, 2026-12-12: the rank III acts, the rank I minions wait)")]
        public bool RanksGoFirst = true;
        [Min(0f), Tooltip("Seconds a higher rank's refused turn holds lower ranks back")] public float RankClaimTime = 0.8f;

        [Header("Bodies (an unaware enemy that sees a fresh body searches round it in a hurry and calls its neighbours; user, 2026-12-11)")]
        [Tooltip("Off: enemies ignore bodies")] public bool NoticeBodies = true;

        [Header("Concealment")]
        [Tooltip("Off: crouching and grass don't slow how fast enemies spot the player")] public bool Concealment = true;
        [Range(0.05f, 1f), Tooltip("The spot meter fills this much as fast while the player crouches")] public float CrouchSpotScale = 0.6f;
        [Range(0.05f, 1f), Tooltip("× this more for a crouched player in full grass cover (IPlayer.Cover; between, in proportion)")]
        public float GrassSpotScale = 0.4f;
        [Min(0f), Tooltip("Share of its kind's SpotRange within which it sees a body (in its view cone or within FeelRange)")]
        public float BodySightShare = 1f;
        [Min(0.1f), Tooltip("Seconds between two looks for bodies")] public float BodyLookInterval = 0.5f;

        [Header("Combat music (CombatMusic; user, 2026-12-11)")]
        [Tooltip("Off: no combat music")] public bool CombatMusicOn = true;
        [Tooltip("Loops while enemies hunt the player, louder the more; empty = no combat music")] public Ami.BroAudio.SoundID CombatMusic;
        [Min(1f), Tooltip("Metres from the player an alerted enemy counts")] public float CombatMusicRange = 40f;
        [Range(0f, 1f), Tooltip("Volume with one enemy hunting; full from CombatMusicFullAt")] public float CombatMusicLow = 0.45f;
        [Min(1)] public int CombatMusicFullAt = 4;
        [Min(0f), Tooltip("Seconds with none hunting before it fades out")] public float CombatMusicCalmDelay = 4f;
        [Min(0.1f)] public float CombatMusicFadeIn = 1.5f;
        [Min(0.1f)] public float CombatMusicFadeOut = 3f;

        [Header("Framework parts (2026-12-12): each switches off on its own")]
        [Tooltip("Reactions of kinds without their own (EnemyDefinition.Reactions); empty = the built-in ones")]
        public EnemyReactions DefaultReactions;
        [Tooltip("Off: no packs (a group spawned together shares what it knows, has a leader and roles)")] public bool Packs = true;
        [Min(0f), Tooltip("Metres within which a packmate's death is noticed (ReactionTrigger.AllyKilled)")] public float AllyKilledRadius = 15f;
        [Tooltip("Off: no factions, home ground, leash or sleep (EnemyEcology)")] public bool Ecology = true;
        [Tooltip("Which factions fight each other; empty = none do")] public FactionTable Factions;
        [Min(0f), Tooltip("Metres within which an enemy goes for a hostile faction's creature")] public float HostileRange = 20f;
        [Tooltip("Spot weights of kinds without their own (EnemyDefinition.Spots)")] public SpotWeights DefaultSpots;

        [Header("Detail levels (130): far enemies look less often and skip cosmetic work")]
        [Tooltip("Off: every enemy at full detail")] public bool DetailLevels = true;
        [Min(0f), Tooltip("Metres from the player past which an enemy is at mid detail")] public float MidDetailDistance = 30f;
        [Min(0f), Tooltip("Metres past which it is at far detail")] public float FarDetailDistance = 60f;
        [Min(1f), Tooltip("Its looks for the player come this much less often at mid detail")] public float MidSenseScale = 1.5f;
        [Min(1f), Tooltip("And at far detail")] public float FarSenseScale = 3f;

        [Header("Ground markers (135): where a big blow will land shows on the ground during its warning")]
        [Tooltip("Off: no ground markers")] public bool GroundMarkers = true;
        [Tooltip("The marker (a decal or flat ring, scaled to the blow's reach)")] public Effects.PooledEffect GroundMarker;
        [Min(0f), Tooltip("Bodies this tall (scale) or more mark every blow; others only attacks with MarksGround")] public float MarkGroundFromScale = 2f;

        [Header("Canopy (156): tree crowns hide the player from flyers above them")]
        [Tooltip("Off: tree crowns hide nothing")] public bool Canopy = true;
        [Min(0f), Tooltip("Metres the eye must be above the player for crowns to hide them")] public float CanopyMinHeight = 4f;

        [Header("Last kill of a fight (KillSlowMotion)")]
        [Range(0.05f, 1f), Tooltip("Time scale for a moment when the player kills the last enemy in play; 1 = off")]
        public float LastKillTimeScale = 0.35f;
        [Min(0f), Tooltip("Real seconds the slow-down lasts")] public float LastKillSlowTime = 0.45f;

        // Its looks for the player come this much less often at detail level `detail` (0 full, 1 mid, 2 far).
        public float SenseScale(int detail) => !DetailLevels || detail <= 0 ? 1f : detail == 1 ? MidSenseScale : FarSenseScale;

        public IReadOnlyDictionary<TargetKind, int> AttackersPerTarget => _attackersPerTarget;
        public IReadOnlyDictionary<BodySize, float> BodyRadius => _bodyRadius;

#if UNITY_EDITOR
        // Setup scripts and tests only.
        public void SetAttackersPerTarget(TargetKind kind, int count) => _attackersPerTarget[kind] = count;
#endif
    }
}
