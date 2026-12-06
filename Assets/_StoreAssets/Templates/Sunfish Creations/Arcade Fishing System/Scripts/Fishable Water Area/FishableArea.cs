using System;
using System.Collections;
using System.Collections.Generic;
using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// A water spot that can be fished. Emits nibble, bite and escape events for the fish at the bobber.
    /// With the <see cref="FishBiteSource.FishableWater"/> bite source it picks a fish from its pool by rarity weight;
    /// with <see cref="FishBiteSource.SwimmingFish"/> it opens the bobber as a lure and waits for a <see cref="SwimmingFish"/> to swim to it.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class FishableArea : MonoBehaviour
    {
        private const string LogPrefix = "[FishableArea]";
        private const float DefaultCommonWeight = 70f;
        private const float DefaultUncommonWeight = 25f;
        private const float DefaultRareWeight = 5f;
        private static readonly Vector2 DefaultInitialDelayRange = new Vector2(1f, 3f);

        // Areas whose bobber is on the water waiting for a swimming fish (Swimming Fish bite source only).
        private static readonly List<FishableArea> OpenLures = new List<FishableArea>();

        [Header("Fish Pool")]
        [ShowForBiteSource(FishBiteSource.FishableWater)]
        [Tooltip("Fish that can be caught here.")]
        [SerializeField] private List<FishData> fishPool = new List<FishData>();

        [ShowForBiteSource(FishBiteSource.FishableWater)]
        [Tooltip("Selection weight of common fish.")]
        [Min(0f)]
        [SerializeField] private float commonWeight = DefaultCommonWeight;

        [ShowForBiteSource(FishBiteSource.FishableWater)]
        [Tooltip("Selection weight of uncommon fish.")]
        [Min(0f)]
        [SerializeField] private float uncommonWeight = DefaultUncommonWeight;

        [ShowForBiteSource(FishBiteSource.FishableWater)]
        [Tooltip("Selection weight of rare fish.")]
        [Min(0f)]
        [SerializeField] private float rareWeight = DefaultRareWeight;

        [Header("Timing")]
        [ShowForBiteSource(FishBiteSource.FishableWater)]
        [Tooltip("Seconds from the bobber landing until the first nibble.")]
        [MinMaxRange]
        [SerializeField] private Vector2 initialDelayRange = DefaultInitialDelayRange;

        private Coroutine fishingRoutine;
        private FishingBobber lureBobber;

        /// <summary>Raised for every nibble of the current fish.</summary>
        public event Action<FishData> FishNibbled;

        /// <summary>Raised when the fish bites and the strike window opens.</summary>
        public event Action<FishData> FishBit;

        /// <summary>Raised when the fish got away because the strike window ran out.</summary>
        public event Action FishEscaped;

        /// <summary>True while the player can hook the fish.</summary>
        public bool IsBiteWindowOpen { get; private set; }

        /// <summary>Seconds left in the strike window.</summary>
        public float BiteWindowRemaining { get; private set; }

        /// <summary>Total length in seconds of the current strike window. Zero while no window is open.</summary>
        public float BiteWindowTotal { get; private set; }

        /// <summary>Factor applied to how fast the strike window counts down. 1 is normal speed. Reset to 1 whenever the window closes.</summary>
        public float BiteWindowSpeedMultiplier { get; set; } = 1f;

        /// <summary>True while the fishing cycle is running.</summary>
        public bool IsFishing { get; private set; }

        /// <summary>Fish currently nibbling, or null.</summary>
        public FishData CurrentFish { get; private set; }

        /// <summary>Swimming fish that claimed the bobber and is swimming to it or nibbling it, or null.</summary>
        public SwimmingFish ClaimedFish { get; private set; }

        /// <summary>Bobber used as the lure while fishing, or null.</summary>
        public FishingBobber LureBobber => lureBobber;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            // Play Mode can start without a domain reload, so reset here: the static list would otherwise survive between Play sessions.
            OpenLures.Clear();
        }

        /// <summary>Called when the fishing caster targets this area.</summary>
        /// <param name="point">World point on the water that was targeted.</param>
        public void OnWaterDetected(Vector3 point)
        {
            FishingLog.Verbose($"{LogPrefix} '{name}' was targeted at {point}.", this);
        }

        /// <summary>
        /// Starts fishing with the bobber that landed in this area. With the Timer bite source a fish is picked and nibbles
        /// after a delay; with Swimming Fish the bobber waits for a swimming fish to swim to it.
        /// </summary>
        /// <param name="bobber">Bobber on the water. Swimming fish swim to it.</param>
        public void StartFishing(FishingBobber bobber)
        {
            if (IsFishing)
            {
                return;
            }

            if (ArcadeFishingGlobalSettings.CurrentBiteSource == FishBiteSource.SwimmingFish)
            {
                if (bobber == null)
                {
                    Debug.LogWarning($"{LogPrefix} '{name}' needs a bobber to fish with swimming fish.", this);
                    return;
                }

                lureBobber = bobber;
                IsFishing = true;
                OpenLure();
                return;
            }

            if (fishPool == null || fishPool.Count == 0)
            {
                Debug.LogWarning($"{LogPrefix} '{name}' has an empty fish pool. Nothing to fish.", this);
                return;
            }

            lureBobber = bobber;
            IsFishing = true;
            fishingRoutine = StartCoroutine(FishingCycle());
        }

        /// <summary>Stops fishing, clears the current fish and sends any swimming fish at the bobber back to wandering.</summary>
        public void StopFishing()
        {
            if (fishingRoutine != null)
            {
                StopCoroutine(fishingRoutine);
                fishingRoutine = null;
            }

            OpenLures.Remove(this);
            ReleaseClaimedFish();
            lureBobber = null;
            IsFishing = false;
            CloseBiteWindow();
            CurrentFish = null;
        }

        /// <summary>
        /// Finds the closest open lure whose bobber is within the given horizontal distance.
        /// </summary>
        /// <param name="position">World position of the fish looking for a lure.</param>
        /// <param name="radius">Largest horizontal distance to the bobber, in meters.</param>
        /// <param name="area">Area owning the lure, or null.</param>
        /// <returns>True if a lure was found.</returns>
        public static bool TryFindOpenLure(Vector3 position, float radius, out FishableArea area)
        {
            area = null;
            float closestSqrDistance = radius * radius;

            foreach (FishableArea candidate in OpenLures)
            {
                if (candidate == null || candidate.lureBobber == null)
                {
                    continue;
                }

                Vector3 offset = candidate.lureBobber.transform.position - position;
                offset.y = 0f;
                float sqrDistance = offset.sqrMagnitude;
                if (sqrDistance <= closestSqrDistance)
                {
                    closestSqrDistance = sqrDistance;
                    area = candidate;
                }
            }

            return area != null;
        }

        /// <summary>Reserves the bobber for one swimming fish. Other fish ignore it until it is released.</summary>
        /// <param name="fish">Swimming fish that wants to swim to the bobber.</param>
        /// <returns>True if the fish got the lure.</returns>
        public bool TryClaimLure(SwimmingFish fish)
        {
            if (fish == null || ClaimedFish != null || !OpenLures.Contains(this))
            {
                return false;
            }

            OpenLures.Remove(this);
            ClaimedFish = fish;
            return true;
        }

        /// <summary>Called by the swimming fish that claimed the lure once it reached the bobber. Starts nibbling.</summary>
        /// <param name="fish">The swimming fish at the bobber.</param>
        public void BeginSwimmingFishBite(SwimmingFish fish)
        {
            if (fish == null || fish != ClaimedFish || fishingRoutine != null)
            {
                return;
            }

            CurrentFish = fish.Data;
            fishingRoutine = StartCoroutine(SwimmingFishBiteCycle());
        }

        /// <summary>
        /// Called by a swimming fish that gives up the lure on its own (it was disabled or destroyed).
        /// Ends its nibbling and opens the lure for other fish.
        /// </summary>
        /// <param name="fish">The swimming fish leaving.</param>
        public void AbandonLure(SwimmingFish fish)
        {
            if (fish == null || fish != ClaimedFish)
            {
                return;
            }

            if (fishingRoutine != null)
            {
                StopCoroutine(fishingRoutine);
                fishingRoutine = null;
            }

            bool wasBiteWindowOpen = IsBiteWindowOpen;
            ClaimedFish = null;
            CurrentFish = null;
            CloseBiteWindow();
            if (wasBiteWindowOpen)
            {
                FishEscaped?.Invoke();
            }

            if (IsFishing)
            {
                OpenLure();
            }
        }

        private void OnDisable()
        {
            StopFishing();
        }

        private void OpenLure()
        {
            if (!OpenLures.Contains(this))
            {
                OpenLures.Add(this);
            }
        }

        private void ReleaseClaimedFish()
        {
            if (ClaimedFish == null)
            {
                return;
            }

            SwimmingFish fish = ClaimedFish;
            ClaimedFish = null;
            fish.ReleaseLure();
        }

        // One fish per cast: it is picked, nibbles after the initial delay and bites. A missed bite ends the session.
        private IEnumerator FishingCycle()
        {
            CurrentFish = PickFish();
            if (CurrentFish == null)
            {
                IsFishing = false;
                fishingRoutine = null;
                yield break;
            }

            FishingLog.Verbose($"{LogPrefix} '{name}' picked {CurrentFish.fishName} ({CurrentFish.rarity}).", this);
            yield return new WaitForSeconds(RollRange(initialDelayRange));
            yield return NibbleAndBiteRoutine();

            // Only reached when nothing stopped fishing on the escape (normally the session does).
            StopFishing();
        }

        // The fish swam to the bobber, so there is no initial delay. A missed bite ends the session.
        private IEnumerator SwimmingFishBiteCycle()
        {
            yield return NibbleAndBiteRoutine();

            // Only reached when nothing stopped fishing on the escape (normally the session does).
            StopFishing();
        }

        // Nibbles, then bites and waits for the strike window. Ends with FishEscaped unless the fish was hooked,
        // which stops the coroutine.
        private IEnumerator NibbleAndBiteRoutine()
        {
            int nibbleCount = CurrentFish.RollNibbleCount();
            for (int i = 1; i <= nibbleCount; i++)
            {
                FishingLog.Verbose($"{LogPrefix} Nibble {i}/{nibbleCount} from {CurrentFish.fishName}.", this);
                FishNibbled?.Invoke(CurrentFish);
                yield return new WaitForSeconds(CurrentFish.RollNibbleInterval());
            }

            IsBiteWindowOpen = true;
            float strikeWindowSeconds = CurrentFish.GetStrikeWindowSeconds(ArcadeFishingGlobalSettings.CurrentFishingMode);
            BiteWindowRemaining = strikeWindowSeconds;
            BiteWindowTotal = strikeWindowSeconds;
            FishingLog.Verbose($"{LogPrefix} {CurrentFish.fishName} bit. Window open for {BiteWindowRemaining:F1}s.", this);
            FishBit?.Invoke(CurrentFish);

            while (BiteWindowRemaining > 0f)
            {
                yield return null;
                BiteWindowRemaining -= Time.deltaTime * BiteWindowSpeedMultiplier;
            }

            CloseBiteWindow();
            FishingLog.Verbose($"{LogPrefix} {CurrentFish.fishName} escaped.", this);
            FishEscaped?.Invoke();
        }

        private void CloseBiteWindow()
        {
            IsBiteWindowOpen = false;
            BiteWindowRemaining = 0f;
            BiteWindowTotal = 0f;
            BiteWindowSpeedMultiplier = 1f;
        }

        /// <summary>
        /// Hooks the fish if the bite window is open. Closes the window and stops the cycle.
        /// </summary>
        /// <param name="fish">The hooked fish, or null if the window was closed.</param>
        /// <returns>True if a fish was hooked.</returns>
        public bool TryHookFish(out FishData fish)
        {
            return TryHookFish(out fish, out _);
        }

        /// <summary>
        /// Hooks the fish if the bite window is open. Closes the window and stops the cycle.
        /// A hooked swimming fish is handed over instead of being sent back to wandering.
        /// </summary>
        /// <param name="fish">The hooked fish, or null if the window was closed.</param>
        /// <param name="hookedFish">The swimming fish that was hooked, or null with the Timer bite source.</param>
        /// <returns>True if a fish was hooked.</returns>
        public bool TryHookFish(out FishData fish, out SwimmingFish hookedFish)
        {
            hookedFish = null;
            if (!IsBiteWindowOpen || CurrentFish == null)
            {
                fish = null;
                return false;
            }

            fish = CurrentFish;
            hookedFish = ClaimedFish;
            // Cleared first so stopping does not send the hooked fish back to wandering.
            ClaimedFish = null;
            StopFishing();
            return true;
        }

        /// <summary>
        /// Ends the open strike window right away, so the fish escapes on the next frame as if the time ran out.
        /// Does nothing when no window is open.
        /// </summary>
        public void ExpireBiteWindow()
        {
            if (IsBiteWindowOpen)
            {
                BiteWindowRemaining = 0f;
            }
        }

        private FishData PickFish()
        {
            float totalWeight = 0f;
            foreach (FishData fish in fishPool)
            {
                if (fish != null)
                {
                    totalWeight += GetRarityWeight(fish.rarity);
                }
            }

            if (totalWeight <= 0f)
            {
                Debug.LogWarning($"{LogPrefix} '{name}' has no fish with a positive rarity weight.", this);
                return null;
            }

            float roll = UnityEngine.Random.value * totalWeight;
            foreach (FishData fish in fishPool)
            {
                if (fish == null)
                {
                    continue;
                }

                roll -= GetRarityWeight(fish.rarity);
                if (roll <= 0f)
                {
                    return fish;
                }
            }

            return fishPool.Find(fish => fish != null);
        }

        private float GetRarityWeight(FishRarity rarity)
        {
            switch (rarity)
            {
                case FishRarity.Uncommon: return uncommonWeight;
                case FishRarity.Rare: return rareWeight;
                default: return commonWeight;
            }
        }

        private static float RollRange(Vector2 range)
        {
            return UnityEngine.Random.Range(range.x, range.y);
        }
    }
}
