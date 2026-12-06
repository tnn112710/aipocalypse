using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>Rarity tier of a fish. Controls how likely it is picked from the pool of a <see cref="FishableArea"/>.</summary>
    public enum FishRarity
    {
        Common,
        Uncommon,
        Rare
    }

    /// <summary>Static data describing one kind of fish.</summary>
    [CreateAssetMenu(fileName = "New Fish", menuName = "Sunfish Creations/Fishing/Fish Data")]
    public class FishData : ScriptableObject
    {
        private const float DefaultMinWeightKg = 1f;
        private const float DefaultMaxWeightKg = 5f;
        private const int DefaultMinNibbles = 2;
        private const int DefaultMaxNibbles = 6;
        private const float DefaultMinNibbleInterval = 1f;
        private const float DefaultMaxNibbleInterval = 4f;
        private const float DefaultStrikeWindowSeconds = 3f;
        private const float DefaultTugOfWarStrikeWindowSeconds = 20f;
        private const float MinStrikeWindowSeconds = 0.1f;
        private const string BiteHeader = "Bite";
        private const string StrikeWindowLabel = "Strike Window Seconds";
        private const float DefaultHangAnchorHeight = 0.6f;
        private const float DefaultHoldStiffness = 150f;
        private const float DefaultFlopIntensity = 1f;
        private const float DefaultMinFleeAngle = 40f;
        private const float DefaultMaxFleeAngle = 140f;
        private const float MinFleeAngleLimit = 0f;
        private const float MaxFleeAngleLimit = 180f;
        private const float DefaultFleeSpeed = 2f;
        private const float DefaultMinStruggleSeconds = 2f;
        private const float DefaultMaxStruggleSeconds = 3f;
        private const float DefaultMinTiredSeconds = 2f;
        private const float DefaultMaxTiredSeconds = 3f;

        /// <summary>Fin Chase erratic value used when no fish is available.</summary>
        public const float DefaultFinChaseErratic = 0.3f;

        /// <summary>Fin Chase catch zone size used when no fish is available.</summary>
        public const float DefaultFinChaseCatchZoneSize = 0.3f;

        [Header("Identity")]
        [Tooltip("Display name of the fish.")]
        public string fishName = "Fish";

        [Tooltip("Icon used by future UI.")]
        public Sprite icon;

        [Tooltip("Rarity tier. Controls how likely this fish is picked from the pool.")]
        public FishRarity rarity = FishRarity.Common;

        [Tooltip("Prefab spawned when the fish is hooked.")]
        public GameObject fishPrefab;

        [Header("Weight")]
        [Tooltip("Minimum and maximum weight in kilograms.")]
        [MinMaxRange]
        public Vector2 weightKgRange = new Vector2(DefaultMinWeightKg, DefaultMaxWeightKg);

        [Header("Nibbling")]
        [Tooltip("Minimum and maximum number of nibbles before the bite.")]
        [MinMaxRange]
        public Vector2Int nibbleCountRange = new Vector2Int(DefaultMinNibbles, DefaultMaxNibbles);

        [Tooltip("Minimum and maximum seconds between nibbles.")]
        [MinMaxRange]
        public Vector2 nibbleIntervalRange = new Vector2(DefaultMinNibbleInterval, DefaultMaxNibbleInterval);

        // Each fishing mode keeps its own strike window value; the Inspector shows only the one for the current mode,
        // always under the same label.
        [Header(BiteHeader)]
        [ShowForFishingMode(FishingMode.Simple)]
        [InspectorLabel(StrikeWindowLabel)]
        [Tooltip("Simple mode: seconds the player has to press Use and hook the fish after it bites.")]
        [Min(MinStrikeWindowSeconds)]
        public float simpleStrikeWindowSeconds = DefaultStrikeWindowSeconds;

        [Header(BiteHeader)]
        [ShowForFishingMode(FishingMode.Reeling)]
        [InspectorLabel(StrikeWindowLabel)]
        [Tooltip("Reeling mode: seconds the player has to reel the fish in after it bites before it escapes.")]
        [Min(MinStrikeWindowSeconds)]
        public float reelingStrikeWindowSeconds = DefaultStrikeWindowSeconds;

        [Header(BiteHeader)]
        [ShowForFishingMode(FishingMode.TugOfWar)]
        [InspectorLabel(StrikeWindowLabel)]
        [Tooltip("Tug of War mode: seconds the fight lasts before the fish escapes. Holding Reel during the Struggle stage drains it faster.")]
        [Min(MinStrikeWindowSeconds)]
        public float tugOfWarStrikeWindowSeconds = DefaultTugOfWarStrikeWindowSeconds;

        [Header(BiteHeader)]
        [ShowForFishingMode(FishingMode.FinChase)]
        [InspectorLabel(StrikeWindowLabel)]
        [Tooltip("Fin Chase mode: seconds the player has to hook the fish after it bites.")]
        [Min(MinStrikeWindowSeconds)]
        public float finChaseStrikeWindowSeconds = DefaultStrikeWindowSeconds;

        [Header("Tug of War")]
        [ShowForFishingMode(FishingMode.TugOfWar)]
        [Tooltip("Range of angles the fish flees at, relative to the player. 0 is left, 90 is straight ahead, 180 is right.")]
        [MinMaxRange(MinFleeAngleLimit, MaxFleeAngleLimit)]
        public Vector2 fleeRangeAngle = new Vector2(DefaultMinFleeAngle, DefaultMaxFleeAngle);

        [ShowForFishingMode(FishingMode.TugOfWar)]
        [Tooltip("Speed in meters per second at which the fish runs away during the Struggle stage.")]
        [Min(0f)]
        public float fleeSpeed = DefaultFleeSpeed;

        [ShowForFishingMode(FishingMode.TugOfWar)]
        [Tooltip("Seconds the Struggle stage lasts.")]
        [MinMaxRange]
        public Vector2 struggleDurationRange = new Vector2(DefaultMinStruggleSeconds, DefaultMaxStruggleSeconds);

        [ShowForFishingMode(FishingMode.TugOfWar)]
        [Tooltip("Seconds the Tired stage lasts, during which the player can reel freely.")]
        [MinMaxRange]
        public Vector2 tiredDurationRange = new Vector2(DefaultMinTiredSeconds, DefaultMaxTiredSeconds);

        [Header("Fin Chase")]
        [ShowForFishingMode(FishingMode.FinChase)]
        [Tooltip("How hard this fish is to follow in Fin Chase. 0 = calm and easy, 1 = wild and hard.")]
        [Range(0f, 1f)]
        public float finChaseErratic = DefaultFinChaseErratic;

        [ShowForFishingMode(FishingMode.FinChase)]
        [Tooltip("How big the catch zone is in Fin Chase, as a fraction of the bar. 0.3 = a third of the bar. Bigger = easier.")]
        [Range(0.1f, 1f)]
        public float finChaseCatchZoneSize = DefaultFinChaseCatchZoneSize;

        [Header("Holding")]
        [Tooltip("Hang Point: where the hand grabs the fish (local to the fish, unscaled). This point is placed on the character's Fish Holder, and the fish swings around it. Edit it with Preview In Hand.")]
        public Vector3 hangAnchorLocalPosition = new Vector3(0f, DefaultHangAnchorHeight, 0f);

        [Tooltip("World scale of the fish while it is pulled in and held. Edit it with Preview In Hand.")]
        public Vector3 heldScale = Vector3.one;

        [Tooltip("Rotation of the fish relative to the character's Fish Holder while it is held. Edit it with Preview In Hand.")]
        public Vector3 heldRotationEuler;

        [Tooltip("How firmly the fish keeps its held rotation. 0 lets it hang and swing freely from the Hang Point (the held rotation is not used); higher values make it wobble less.")]
        [Min(0f)]
        public float holdStiffness = DefaultHoldStiffness;

        [Tooltip("How the body moves once caught. Flop: a regular fish that arcs while pulled in and flops in the hand. Writhe: a long, eel-like body (such as a moray) that curls and writhes slowly instead.")]
        public CaughtFishMotion caughtMotion = CaughtFishMotion.Flop;

        [Tooltip("How strongly the fish bends and spasms after it is caught: arcing while pulled in, flopping in the hand. 0 keeps it stiff.")]
        [Range(0f, 1f)]
        public float flopIntensity = DefaultFlopIntensity;

        /// <summary>True when the fish keeps its held rotation instead of hanging freely.</summary>
        public bool KeepsHeldRotation => holdStiffness > 0f;

        /// <summary>World scale of the fish while held, with a zero scale treated as one.</summary>
        public Vector3 HeldScale => heldScale == Vector3.zero ? Vector3.one : heldScale;

        /// <summary>Returns the seconds the strike window stays open for the given fishing mode.</summary>
        /// <param name="mode">Fishing mode in use.</param>
        public float GetStrikeWindowSeconds(FishingMode mode)
        {
            switch (mode)
            {
                case FishingMode.Reeling:
                    return reelingStrikeWindowSeconds;
                case FishingMode.TugOfWar:
                    return tugOfWarStrikeWindowSeconds;
                case FishingMode.FinChase:
                    return finChaseStrikeWindowSeconds;
                default:
                    return simpleStrikeWindowSeconds;
            }
        }

        /// <summary>Rolls a random weight in kilograms.</summary>
        public float RollWeight()
        {
            return Random.Range(weightKgRange.x, weightKgRange.y);
        }

        /// <summary>Rolls how many nibbles happen before the bite.</summary>
        public int RollNibbleCount()
        {
            return Random.Range(nibbleCountRange.x, nibbleCountRange.y + 1);
        }

        /// <summary>Rolls the seconds until the next nibble.</summary>
        public float RollNibbleInterval()
        {
            return Random.Range(nibbleIntervalRange.x, nibbleIntervalRange.y);
        }

        /// <summary>Rolls how many seconds the Struggle stage lasts.</summary>
        public float RollStruggleDuration()
        {
            return Random.Range(struggleDurationRange.x, struggleDurationRange.y);
        }

        /// <summary>Rolls how many seconds the Tired stage lasts.</summary>
        public float RollTiredDuration()
        {
            return Random.Range(tiredDurationRange.x, tiredDurationRange.y);
        }

        /// <summary>Rolls the flee angle in degrees relative to the player (0 left, 90 forward, 180 right).</summary>
        public float RollFleeAngle()
        {
            return Random.Range(fleeRangeAngle.x, fleeRangeAngle.y);
        }
    }
}
