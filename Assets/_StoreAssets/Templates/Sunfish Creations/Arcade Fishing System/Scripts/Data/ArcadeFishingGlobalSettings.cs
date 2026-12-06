using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Project-wide settings of the Arcade Fishing System. Loaded from a Resources asset so the values ship in builds.
    /// Edit it from Tools > Sunfish Creations > Arcade Fishing > Global Settings or Project Settings > Sunfish Creations > Arcade Fishing.
    /// </summary>
    public class ArcadeFishingGlobalSettings : ScriptableObject
    {
        /// <summary>Asset name inside a Resources folder.</summary>
        public const string ResourceName = "Arcade Fishing Global Settings";

        /// <summary>Serialized name of the fishing mode field, used by editor tooling.</summary>
        public const string FishingModeFieldName = nameof(fishingMode);

        /// <summary>Serialized name of the cast mode field, used by editor tooling.</summary>
        public const string CastModeFieldName = nameof(castMode);

        /// <summary>Serialized name of the start mode field, used by editor tooling.</summary>
        public const string StartModeFieldName = nameof(startMode);

        /// <summary>Serialized name of the bite source field, used by editor tooling.</summary>
        public const string BiteSourceFieldName = nameof(biteSource);

        /// <summary>Serialized name of the tutorial display mode field, used by editor tooling.</summary>
        public const string TutorialDisplayModeFieldName = nameof(tutorialDisplayMode);

        private const string LogPrefix = "[ArcadeFishingGlobalSettings]";
        private const FishingMode DefaultFishingMode = FishingMode.FinChase;
        private const FishingCastMode DefaultCastMode = FishingCastMode.Aimed;
        private const FishingStartMode DefaultStartMode = FishingStartMode.EquippedRod;
        private const FishBiteSource DefaultBiteSource = FishBiteSource.SwimmingFish;
        private const TutorialDisplayMode DefaultTutorialDisplayMode = TutorialDisplayMode.PlayerPrefs;

        [Tooltip("Simple: pressing Use during a bite hooks the fish. Reeling: hold the Reel input to drag the bobber to shore; the fish is hooked when it is close enough. TugOfWar: like Reeling, but the fish also runs away in bursts and the player steers against it. FinChase: hold Reel to keep a catch zone over a moving fish on a bar until the catch meter is full (needs a Fishing Fin Chase component).")]
        [SerializeField] private FishingMode fishingMode = DefaultFishingMode;

        [Tooltip("Aimed: hold Use to charge while a preview shows where the bobber lands along the camera direction, release to cast there (needs a Fishing Cast Aim component). Fixed: pressing Use casts right away to a water spot picked in front of the character.")]
        [SerializeField] private FishingCastMode castMode = DefaultCastMode;

        [Tooltip("EquippedRod: the player equips a fishing rod item and uses it. SpawnedRod: the player presses the fish prompt inside a Fishing Trigger Area and a rod is spawned in hand.")]
        [SerializeField] private FishingStartMode startMode = DefaultStartMode;

        [Tooltip("Swimming Fish: a wandering fish (Swimming Fish component) has to notice the bobber and swim to it before it nibbles. Fishable Water: the Fishable Area the bobber landed in picks a fish from its pool, which nibbles after the area's initial delay.")]
        [SerializeField] private FishBiteSource biteSource = DefaultBiteSource;

        [Tooltip("How often the tutorial of the fishing mode is shown when a rod is picked up or the fish prompt is pressed. Always: every time. Every Session: once per gameplay session. Player Prefs: once, then saved in PlayerPrefs so it stays hidden after a restart. Never: no tutorial.")]
        [SerializeField] private TutorialDisplayMode tutorialDisplayMode = DefaultTutorialDisplayMode;

        private static ArcadeFishingGlobalSettings cachedInstance;
        private static bool hasWarnedMissingAsset;

        /// <summary>How a biting fish is hooked.</summary>
        public FishingMode FishingMode => fishingMode;

        /// <summary>How the bobber is cast.</summary>
        public FishingCastMode CastMode => castMode;

        /// <summary>How the player starts a fishing session.</summary>
        public FishingStartMode StartMode => startMode;

        /// <summary>What makes a fish nibble and bite the bobber.</summary>
        public FishBiteSource BiteSource => biteSource;

        /// <summary>Fishing mode of the settings asset, or <see cref="FishingMode.FinChase"/> when the asset is missing.</summary>
        public static FishingMode CurrentFishingMode
        {
            get
            {
                ArcadeFishingGlobalSettings settings = Instance;
                return settings != null ? settings.fishingMode : DefaultFishingMode;
            }
        }

        /// <summary>Cast mode of the settings asset, or <see cref="FishingCastMode.Aimed"/> when the asset is missing.</summary>
        public static FishingCastMode CurrentCastMode
        {
            get
            {
                ArcadeFishingGlobalSettings settings = Instance;
                return settings != null ? settings.castMode : DefaultCastMode;
            }
        }

        /// <summary>Start mode of the settings asset, or <see cref="FishingStartMode.EquippedRod"/> when the asset is missing.</summary>
        public static FishingStartMode CurrentStartMode
        {
            get
            {
                ArcadeFishingGlobalSettings settings = Instance;
                return settings != null ? settings.startMode : DefaultStartMode;
            }
        }

        /// <summary>Bite source of the settings asset, or <see cref="FishBiteSource.SwimmingFish"/> when the asset is missing.</summary>
        public static FishBiteSource CurrentBiteSource
        {
            get
            {
                ArcadeFishingGlobalSettings settings = Instance;
                return settings != null ? settings.biteSource : DefaultBiteSource;
            }
        }

        /// <summary>How often the tutorial is shown.</summary>
        public TutorialDisplayMode TutorialDisplayMode => tutorialDisplayMode;

        /// <summary>Tutorial display mode of the settings asset, or <see cref="TutorialDisplayMode.PlayerPrefs"/> when the asset is missing.</summary>
        public static TutorialDisplayMode CurrentTutorialDisplayMode
        {
            get
            {
                ArcadeFishingGlobalSettings settings = Instance;
                return settings != null ? settings.tutorialDisplayMode : DefaultTutorialDisplayMode;
            }
        }

        /// <summary>True when the current fishing mode is driven by the Reel input instead of the Use press.</summary>
        public static bool UsesReelInput
        {
            get
            {
                FishingMode mode = CurrentFishingMode;
                return mode == FishingMode.Reeling || mode == FishingMode.TugOfWar || mode == FishingMode.FinChase;
            }
        }

        /// <summary>The settings asset loaded from Resources, or null when none exists.</summary>
        public static ArcadeFishingGlobalSettings Instance
        {
            get
            {
                if (cachedInstance == null)
                {
                    cachedInstance = Resources.Load<ArcadeFishingGlobalSettings>(ResourceName);
                    if (cachedInstance == null && !hasWarnedMissingAsset)
                    {
                        hasWarnedMissingAsset = true;
                        Debug.LogWarning($"{LogPrefix} No '{ResourceName}' asset in a Resources folder. Using defaults. Create it from Tools > Sunfish Creations > Arcade Fishing > Global Settings.");
                    }
                }

                return cachedInstance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            // Play Mode can start without a domain reload, so reset here: the cache and the warning flag would otherwise survive between Play sessions.
            cachedInstance = null;
            hasWarnedMissingAsset = false;
        }
    }
}
