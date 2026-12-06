using System;
using System.Collections.Generic;
using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>How the Fin Chase catch progress is shown to the player.</summary>
    public enum FinChaseProgressDisplay
    {
        /// <summary>A meter next to the bar.</summary>
        UIOnly,

        /// <summary>The bobber moves closer to the shore as the player gets closer to the catch.</summary>
        BobberOnly,

        /// <summary>Both the meter and the bobber.</summary>
        UIAndBobber
    }

    /// <summary>
    /// Fin Chase mode. After the bite, a fish moves up and down a bar and the player holds the Reel input
    /// to keep a catch zone over it. The catch progress fills while the fish is inside the zone and drains while it's outside.
    /// A full meter hooks the fish; an empty one lets it escape.
    /// </summary>
    [ShowForFishingMode(FishingMode.FinChase)]
    public class FishingFinChase : MonoBehaviour
    {
        private const string LogPrefix = "[FishingFinChase]";
        private const float MinCatchZoneSize = 0.05f;
        private const float MaxCatchZoneSize = 1f;
        private const float RetargetIntervalVariation = 0.4f;
        private const float MinJumpFraction = 0.5f;
        private const float MinJumpDistanceLimit = 0f;
        private const float MaxJumpDistanceLimit = 1f;
        private const float MinBounceSpeed = 0.05f;
        private const float JitterSeedRange = 1000f;
        private const float PerlinCenter = 0.5f;
        private const float JumpUpChance = 0.5f;
        private const float PausedStrikeTimerMultiplier = 0f;
        private const float NormalStrikeTimerMultiplier = 1f;
        private const float DefaultJitterAmplitude = 0.04f;
        private const float DefaultJitterFrequency = 6f;
        private const float DefaultLiftAcceleration = 3f;
        private const float DefaultGravity = 2.5f;
        private const float DefaultMaxZoneSpeed = 1.5f;
        private const float DefaultBottomBounce = 0.35f;
        private const float DefaultStartProgress = 0.3f;
        private const float DefaultFillRate = 0.3f;
        private const float DefaultDrainRate = 0.2f;
        private const float DefaultStartGracePeriod = 1.5f;
        private static readonly Vector2 DefaultRetargetInterval = new Vector2(0.3f, 1.6f);
        private static readonly Vector2 DefaultJumpDistance = new Vector2(0.15f, 0.8f);
        private static readonly Vector2 DefaultMoveSmoothTime = new Vector2(0.12f, 0.7f);

        [Header("References")]
        [Tooltip("Fishing session of this character. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingSession session;

        [Tooltip("Caster that provides the retrieval point. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingCaster caster;

        [Tooltip("Reeler whose Reel input lifts the catch zone. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingReeler reeler;

        [Header("Progress Display")]
        [Tooltip("Where the player sees how close they are to catching the fish.\n" +
            "UI Only: a meter next to the bar.\n" +
            "Bobber Only: the bobber moves closer to the shore as you get closer.\n" +
            "UI And Bobber: both.")]
        [SerializeField] private FinChaseProgressDisplay progressDisplay = FinChaseProgressDisplay.UIAndBobber;

        [Header("Modifiers")]
        [Tooltip("Assets that make some fish harder or easier, like the Fin Chase Rarity Modifier.")]
        [SerializeField] private List<FinChaseModifier> modifiers = new List<FinChaseModifier>();

        [Header("Fish Icon Movement")]
        [Tooltip("Seconds before the fish icon picks a new spot on the bar. Wild fish use the min, calm fish the max.")]
        [MinMaxRange]
        [SerializeField] private Vector2 retargetInterval = DefaultRetargetInterval;

        [Tooltip("How far up or down the bar the fish icon can jump in one move, 1 = the whole bar. Calm fish use the min, wild fish the max.")]
        [MinMaxRange(MinJumpDistanceLimit, MaxJumpDistanceLimit)]
        [SerializeField] private Vector2 jumpDistance = DefaultJumpDistance;

        [Tooltip("Seconds the fish icon takes to slide to its new spot. Wild fish use the min, calm fish the max.")]
        [MinMaxRange]
        [SerializeField] private Vector2 moveSmoothTime = DefaultMoveSmoothTime;

        [Tooltip("How much the fish icon shakes up and down for the wildest fish. Calmer fish shake less. 0 = no shaking.")]
        [Range(0f, 0.2f)]
        [SerializeField] private float jitterAmplitude = DefaultJitterAmplitude;

        [Tooltip("How fast the fish icon shakes. Higher = faster shaking.")]
        [Range(0f, 20f)]
        [SerializeField] private float jitterFrequency = DefaultJitterFrequency;

        [Header("Catch Zone")]
        [Tooltip("How fast the catch zone speeds up going up while Reel is held. Higher = goes up faster.")]
        [Min(0f)]
        [SerializeField] private float liftAcceleration = DefaultLiftAcceleration;

        [Tooltip("How fast the catch zone falls when Reel is released. Higher = falls faster.")]
        [Min(0f)]
        [SerializeField] private float gravity = DefaultGravity;

        [Tooltip("The top speed of the catch zone, in bars per second.")]
        [Min(0f)]
        [SerializeField] private float maxZoneSpeed = DefaultMaxZoneSpeed;

        [Tooltip("How much the catch zone bounces when it hits the bottom. 0 = no bounce, 1 = full bounce.")]
        [Range(0f, 1f)]
        [SerializeField] private float bottomBounce = DefaultBottomBounce;

        [Header("Catch Progress")]
        [Tooltip("How full the meter is when the chase starts. 0 = empty, 1 = full.")]
        [Range(0f, 1f)]
        [SerializeField] private float startProgress = DefaultStartProgress;

        [Tooltip("How fast the meter fills per second while the fish is in the catch zone. Higher = easier.")]
        [Min(0f)]
        [SerializeField] private float fillRate = DefaultFillRate;

        [Tooltip("How fast the meter empties per second while the fish is outside the catch zone. Higher = harder.")]
        [Min(0f)]
        [SerializeField] private float drainRate = DefaultDrainRate;

        [Tooltip("Seconds at the start where the meter can't go down, so the player has time to find the fish. 0 = no grace time.")]
        [Min(0f)]
        [SerializeField] private float startGracePeriod = DefaultStartGracePeriod;

        private readonly List<IFinChaseModifier> runtimeModifiers = new List<IFinChaseModifier>();
        private FishableArea currentArea;
        private FinChaseSettings settings;
        private float fishTarget;
        private float fishBasePosition;
        private float fishVelocity;
        private float retargetTimer;
        private float jitterSeed;
        private float zoneVelocity;
        private float graceTimer;
        private Vector3 bobberProgressStart;
        private Vector3 bobberProgressEnd;
        private bool hasBobberProgressPath;
        private float bobberPathProgress;

        /// <summary>True while a chase is running.</summary>
        public bool IsChasing { get; private set; }

        /// <summary>Difficulty values resolved for the current chase (after modifiers).</summary>
        public FinChaseSettings CurrentSettings => settings;

        /// <summary>Fish position on the bar, 0 (bottom) to 1 (top).</summary>
        public float FishPosition { get; private set; }

        /// <summary>Bottom of the catch zone on the bar, 0 to 1.</summary>
        public float ZonePosition { get; private set; }

        /// <summary>Height of the catch zone as a fraction of the bar.</summary>
        public float ZoneSize => settings.CatchZoneSize;

        /// <summary>Catch progress, 0 (fish escapes) to 1 (fish hooked).</summary>
        public float Progress { get; private set; }

        /// <summary>True when the catch progress should be shown as a UI meter.</summary>
        public bool ShowsUIProgress => progressDisplay != FinChaseProgressDisplay.BobberOnly;

        /// <summary>True when the fish is inside the catch zone.</summary>
        public bool IsFishInsideZone => FishPosition >= ZonePosition && FishPosition <= ZonePosition + settings.CatchZoneSize;

        private bool UsesBobberProgress => progressDisplay != FinChaseProgressDisplay.UIOnly;

        /// <summary>Raised when a chase starts.</summary>
        public event Action ChaseStarted;

        /// <summary>Raised when a chase ends for any reason (won, lost or interrupted).</summary>
        public event Action ChaseEnded;

        /// <summary>Raised when the player fills the meter and the fish is hooked.</summary>
        public event Action ChaseWon;

        /// <summary>Raised when the meter runs empty and the fish gets away.</summary>
        public event Action ChaseLost;

        private void Awake()
        {
            if (session == null)
            {
                session = FishingComponentLookup.Find<FishingSession>(this);
            }

            if (caster == null)
            {
                caster = FishingComponentLookup.Find<FishingCaster>(this);
            }

            if (reeler == null)
            {
                reeler = FishingComponentLookup.Find<FishingReeler>(this);
            }

            if (session == null || reeler == null)
            {
                Debug.LogWarning($"{LogPrefix} Missing FishingSession or FishingReeler. Disabling.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            session.StrikeWindowOpened += OnStrikeWindowOpened;
            session.StrikeWindowClosed += OnStrikeWindowClosed;
        }

        private void OnDisable()
        {
            session.StrikeWindowOpened -= OnStrikeWindowOpened;
            session.StrikeWindowClosed -= OnStrikeWindowClosed;
            StopChase();
        }

        /// <summary>Adds a runtime modifier (for example from the equipped rod or the player skill). Applied from the next chase.</summary>
        /// <param name="modifier">Modifier to add.</param>
        public void AddModifier(IFinChaseModifier modifier)
        {
            if (modifier != null && !runtimeModifiers.Contains(modifier))
            {
                runtimeModifiers.Add(modifier);
            }
        }

        /// <summary>Removes a runtime modifier added with <see cref="AddModifier"/>.</summary>
        /// <param name="modifier">Modifier to remove.</param>
        public void RemoveModifier(IFinChaseModifier modifier)
        {
            runtimeModifiers.Remove(modifier);
        }

        private void OnStrikeWindowOpened(FishableArea area)
        {
            if (ArcadeFishingGlobalSettings.CurrentFishingMode != FishingMode.FinChase || area == null)
            {
                return;
            }

            StartChase(area);
        }

        private void OnStrikeWindowClosed()
        {
            StopChase();
        }

        private void StartChase(FishableArea area)
        {
            if (IsChasing)
            {
                return;
            }

            currentArea = area;
            settings = ResolveSettings(area.CurrentFish);
            currentArea.BiteWindowSpeedMultiplier = PausedStrikeTimerMultiplier;
            IsChasing = true;

            fishBasePosition = fishTarget = Mathf.Clamp01(jumpDistance.x + UnityEngine.Random.value * (1f - jumpDistance.x));
            fishVelocity = 0f;
            retargetTimer = 0f;
            jitterSeed = UnityEngine.Random.value * JitterSeedRange;
            zoneVelocity = 0f;
            graceTimer = startGracePeriod;

            ZonePosition = 0f;
            FishPosition = fishBasePosition;
            Progress = startProgress;
            bobberPathProgress = startProgress;

            hasBobberProgressPath = UsesBobberProgress && TryBeginBobberProgress();

            ChaseStarted?.Invoke();
        }

        /// <summary>Stops the current chase without hooking or losing the fish.</summary>
        public void StopChase()
        {
            if (!IsChasing)
            {
                return;
            }

            IsChasing = false;
            hasBobberProgressPath = false;
            if (currentArea != null)
            {
                currentArea.BiteWindowSpeedMultiplier = NormalStrikeTimerMultiplier;
            }

            ChaseEnded?.Invoke();
        }

        /// <summary>Builds the chase settings from the fish values, then applies the Inspector and runtime modifiers in order.</summary>
        private FinChaseSettings ResolveSettings(FishData fish)
        {
            FinChaseSettings resolved = fish != null
                ? new FinChaseSettings(fish.finChaseErratic, fish.finChaseCatchZoneSize)
                : new FinChaseSettings(FishData.DefaultFinChaseErratic, FishData.DefaultFinChaseCatchZoneSize);

            foreach (FinChaseModifier modifier in modifiers)
            {
                if (modifier != null)
                {
                    modifier.Modify(fish, ref resolved);
                }
            }

            foreach (IFinChaseModifier modifier in runtimeModifiers)
            {
                modifier.Modify(fish, ref resolved);
            }

            resolved.Erratic = Mathf.Clamp01(resolved.Erratic);
            resolved.CatchZoneSize = Mathf.Clamp(resolved.CatchZoneSize, MinCatchZoneSize, MaxCatchZoneSize);
            return resolved;
        }

        private void Update()
        {
            if (!IsChasing)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            UpdateFish(deltaTime);
            UpdateZone(deltaTime);
            UpdateProgress(deltaTime);
        }

        private void UpdateFish(float deltaTime)
        {
            float erratic = settings.Erratic;

            retargetTimer -= deltaTime;
            if (retargetTimer <= 0f)
            {
                float interval = Mathf.Lerp(retargetInterval.y, retargetInterval.x, erratic);
                retargetTimer = interval * (1f + UnityEngine.Random.Range(-RetargetIntervalVariation, RetargetIntervalVariation));

                float jump = Mathf.Lerp(jumpDistance.x, jumpDistance.y, erratic) * UnityEngine.Random.Range(MinJumpFraction, 1f);
                float direction = UnityEngine.Random.value < JumpUpChance ? 1f : -1f;
                float target = fishBasePosition + jump * direction;
                if (target < 0f || target > 1f)
                {
                    target = fishBasePosition - jump * direction;
                }

                fishTarget = Mathf.Clamp01(target);
            }

            float smoothTime = Mathf.Lerp(moveSmoothTime.y, moveSmoothTime.x, erratic);
            fishBasePosition = Mathf.SmoothDamp(fishBasePosition, fishTarget, ref fishVelocity, smoothTime, Mathf.Infinity, deltaTime);

            float jitter = (Mathf.PerlinNoise(Time.time * jitterFrequency, jitterSeed) - PerlinCenter) * jitterAmplitude * erratic;
            FishPosition = Mathf.Clamp01(fishBasePosition + jitter);
        }

        private void UpdateZone(float deltaTime)
        {
            float top = 1f - settings.CatchZoneSize;
            float position = ZonePosition;

            zoneVelocity += (reeler.IsReelHeld ? liftAcceleration : -gravity) * deltaTime;
            zoneVelocity = Mathf.Clamp(zoneVelocity, -maxZoneSpeed, maxZoneSpeed);
            position += zoneVelocity * deltaTime;

            if (position <= 0f)
            {
                position = 0f;
                zoneVelocity = -zoneVelocity * bottomBounce;
                if (zoneVelocity < MinBounceSpeed)
                {
                    zoneVelocity = 0f;
                }
            }
            else if (position >= top)
            {
                position = top;
                if (zoneVelocity > 0f)
                {
                    zoneVelocity = 0f;
                }
            }

            ZonePosition = position;
        }

        private void UpdateProgress(float deltaTime)
        {
            // During the start grace period the progress can only go up.
            bool inGracePeriod = graceTimer > 0f;
            if (inGracePeriod)
            {
                graceTimer -= deltaTime;
            }

            float drain = inGracePeriod ? 0f : drainRate;
            float value = Progress + (IsFishInsideZone ? fillRate : -drain) * deltaTime;
            Progress = Mathf.Clamp01(value);

            if (hasBobberProgressPath)
            {
                ApplyBobberProgress(deltaTime);
            }

            if (value >= 1f)
            {
                WinChase();
            }
            else if (value <= 0f)
            {
                LoseChase();
            }
        }

        /// <summary>
        /// Stores the bobber position as progress 0 and the point at the reeler's required distance from the shore as progress 1.
        /// </summary>
        private bool TryBeginBobberProgress()
        {
            FishingBobber bobber = session.Bobber;
            if (bobber == null || caster == null || !caster.HasRetrievalPoint)
            {
                return false;
            }

            Vector3 retrievalPoint = caster.RetrievalPoint;
            bobberProgressStart = bobber.transform.position;

            Vector3 fromRetrieval = bobberProgressStart - retrievalPoint;
            fromRetrieval.y = 0f;
            float startDistance = fromRetrieval.magnitude;
            float endDistance = Mathf.Min(reeler.RequiredDistance, startDistance);
            Vector3 direction = startDistance > 0f ? fromRetrieval / startDistance : Vector3.zero;
            bobberProgressEnd = retrievalPoint + direction * endDistance;
            return true;
        }

        private void ApplyBobberProgress(float deltaTime)
        {
            FishingBobber bobber = session.Bobber;
            if (bobber == null)
            {
                return;
            }

            // The bobber follows the highest progress reached, so it waits in place while the meter drains.
            bobberPathProgress = Mathf.Max(bobberPathProgress, Progress);
            Vector3 target = Vector3.Lerp(bobberProgressStart, bobberProgressEnd, bobberPathProgress);
            bobber.MoveHorizontallyTowards(target, reeler.ReelSpeed * deltaTime);
        }

        private void WinChase()
        {
            StopChase();
            ChaseWon?.Invoke();
            session.NotifyReelingComplete();
        }

        private void LoseChase()
        {
            FishableArea area = currentArea;
            StopChase();
            ChaseLost?.Invoke();
            if (area != null)
            {
                area.ExpireBiteWindow();
            }
        }
    }
}
