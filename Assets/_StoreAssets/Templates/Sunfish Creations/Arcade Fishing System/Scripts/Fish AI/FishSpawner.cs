using System;
using System.Collections.Generic;
using SunfishCreations.Common;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Keeps the water populated with <see cref="SwimmingFish"/>. Spawns an initial population on start, then on every
    /// tick may spawn more fish, picked by rarity, into its child <see cref="FishWanderArea"/>s while staying under the
    /// total and per-area limits. Caught fish are destroyed by the catch flow, which frees their slot.
    /// </summary>
    [ShowForBiteSource(FishBiteSource.SwimmingFish)]
    public class FishSpawner : MonoBehaviour
    {
        /// <summary>One wander area of the spawner and the most fish it holds at once.</summary>
        [Serializable]
        public class SpawnArea
        {
            /// <summary>Fish limit given to an area when it is first added.</summary>
            public const int DefaultMaxFish = 4;

            [Tooltip("Wander area fish spawn and swim in. Filled automatically from the children.")]
            [SerializeField] private FishWanderArea area;

            [Tooltip("Most fish this area holds at once. Ticks never spawn past it.")]
            [Min(0)]
            [SerializeField] private int maxFish = DefaultMaxFish;

            /// <summary>Creates an entry for an area.</summary>
            /// <param name="area">Wander area.</param>
            /// <param name="maxFish">Most fish the area holds at once.</param>
            public SpawnArea(FishWanderArea area, int maxFish)
            {
                this.area = area;
                this.maxFish = maxFish;
            }

            /// <summary>Wander area fish spawn and swim in.</summary>
            public FishWanderArea Area => area;

            /// <summary>Most fish this area holds at once.</summary>
            public int MaxFish
            {
                get => maxFish;
                set => maxFish = Mathf.Max(0, value);
            }
        }

        private const string LogPrefix = "[FishSpawner]";
        private const string SpawnedFishContainerName = "Spawned Fish";
        private const float DefaultCommonWeight = 60f;
        private const float DefaultUncommonWeight = 30f;
        private const float DefaultRareWeight = 10f;
        private const int DefaultMaxTotalFish = 8;
        private const int DefaultInitialFishCount = 6;
        private const float DefaultSpawnChance = 0.5f;
        private const float DefaultSpawnFadeDuration = 2f;
        private const float FullCircleDegrees = 360f;
        private const string WaterLayerName = "Water";
        private const float LakeBedSpawnHeight = 0.1f;
        private const float LakeBedRayExtraLength = 50f;
        private const int MaxLakeBedAttempts = 5;
        private const int MaxLakeBedHits = 16;
        private static readonly RaycastHit[] LakeBedHits = new RaycastHit[MaxLakeBedHits];
        private static readonly Vector2Int DefaultSpawnsPerTick = new Vector2Int(1, 2);
        private static readonly Vector2 DefaultSpawnIntervalRange = new Vector2(5f, 15f);
        private static readonly Color AreaLinkGizmoColor = new Color(0.2f, 0.7f, 1f, 1f);

        [Header("Fish")]
        [Tooltip("Fish that can spawn, picked by their rarity. Each one spawns its Fish Prefab, which needs a Swimming Fish component.")]
        [SerializeField] private FishData[] fishTypes = new FishData[0];

        [Header("Rarity Weights")]
        [Tooltip("Selection weight of common fish. Higher values make them spawn more often.")]
        [Min(0f)]
        [SerializeField] private float commonWeight = DefaultCommonWeight;

        [Tooltip("Selection weight of uncommon fish. Higher values make them spawn more often.")]
        [Min(0f)]
        [SerializeField] private float uncommonWeight = DefaultUncommonWeight;

        [Tooltip("Selection weight of rare fish. Higher values make them spawn more often.")]
        [Min(0f)]
        [SerializeField] private float rareWeight = DefaultRareWeight;

        [Tooltip("Areas fish spawn and wander in, each with its own fish limit. Filled automatically from the Fish Wander Area children of this object.")]
        [HideInInspector]
        [SerializeField] private List<SpawnArea> spawnAreas = new List<SpawnArea>();

        [Header("Limits")]
        [Tooltip("Most fish this spawner keeps in the water at once. Ticks never spawn past it.")]
        [Min(0)]
        [SerializeField] private int maxTotalFish = DefaultMaxTotalFish;

        [Header("Initial Population")]
        [Tooltip("Fish spawned when the scene starts, spread evenly over the areas. Ignores the limits, so it can be higher than them; ticks only refill once the count drops below the limits.")]
        [Min(0)]
        [SerializeField] private int initialFishCount = DefaultInitialFishCount;

        [Header("Spawning")]
        [Tooltip("Minimum and maximum seconds between spawn ticks.")]
        [MinMaxRange]
        [SerializeField] private Vector2 spawnIntervalRange = DefaultSpawnIntervalRange;

        [Tooltip("Chance (0 to 1) that a tick spawns anything at all.")]
        [Range(0f, 1f)]
        [SerializeField] private float spawnChance = DefaultSpawnChance;

        [Tooltip("Minimum and maximum fish spawned by a successful tick, still capped by the limits.")]
        [MinMaxRange]
        [SerializeField] private Vector2Int spawnsPerTick = DefaultSpawnsPerTick;

        [Tooltip("Spawns fish just above the lake bed (the first non-water collider below their wander area) instead of at a random depth, so they rise into view rather than appearing mid-water. The initial population always starts at a random depth.")]
        [SerializeField] private bool spawnOnLakeBed = true;

        [Tooltip("Seconds a newly spawned fish takes to fade in from invisible. 0 shows it at once. The initial population is visible from the start.")]
        [Min(0f)]
        [SerializeField] private float spawnFadeDuration = DefaultSpawnFadeDuration;

        private readonly List<FishWanderArea> candidateAreas = new List<FishWanderArea>();
        private Dictionary<FishWanderArea, List<SwimmingFish>> fishByArea;
        private Transform spawnedFishContainer;
        private float tickTimer;
        private bool hasWarnedAboutInvalidFish;

        /// <summary>Areas fish spawn and wander in, each with its own fish limit. Filled from the Fish Wander Area children.</summary>
        public IReadOnlyList<SpawnArea> SpawnAreas => spawnAreas;

        /// <summary>Number of fish spawned by this spawner that are still alive.</summary>
        public int TotalFishCount
        {
            get
            {
                if (fishByArea == null)
                {
                    return 0;
                }

                // Counts every tracked area, so fish keep counting even if their area was removed at runtime.
                int total = 0;
                foreach (List<SwimmingFish> fishList in fishByArea.Values)
                {
                    fishList.RemoveAll(fish => fish == null);
                    total += fishList.Count;
                }

                return total;
            }
        }

        /// <summary>Returns how many fish spawned by this spawner live in the given area.</summary>
        /// <param name="area">Wander area to count.</param>
        public int GetFishCount(FishWanderArea area)
        {
            if (area == null || fishByArea == null || !fishByArea.TryGetValue(area, out List<SwimmingFish> fishList))
            {
                return 0;
            }

            // Caught fish are destroyed by the catch flow; drop them so their slot frees up.
            fishList.RemoveAll(fish => fish == null);
            return fishList.Count;
        }

        /// <summary>
        /// Spawns one fish, picked by rarity, into a random area that is below its own fish limit,
        /// as long as the total limit is not reached.
        /// </summary>
        /// <param name="spawnedFish">The spawned fish, or null.</param>
        /// <returns>True if a fish was spawned.</returns>
        public bool TrySpawnFish(out SwimmingFish spawnedFish)
        {
            spawnedFish = null;
            if (TotalFishCount >= maxTotalFish || !TryPickAreaWithRoom(out FishWanderArea area))
            {
                return false;
            }

            return TrySpawnFishInArea(area, isInitialPopulation: false, out spawnedFish);
        }

        private void Awake()
        {
            // Built here, not in field initializers, so every Play session starts clean with Reload Scene off.
            fishByArea = new Dictionary<FishWanderArea, List<SwimmingFish>>();
            hasWarnedAboutInvalidFish = false;
        }

        private void OnEnable()
        {
            tickTimer = RollSpawnInterval();
        }

        private void Start()
        {
            SpawnInitialPopulation();
        }

        private void Update()
        {
            tickTimer -= Time.deltaTime;
            if (tickTimer > 0f)
            {
                return;
            }

            tickTimer = RollSpawnInterval();
            if (Random.value >= spawnChance)
            {
                return;
            }

            int spawnCount = Random.Range(spawnsPerTick.x, spawnsPerTick.y + 1);
            for (int i = 0; i < spawnCount; i++)
            {
                if (!TrySpawnFish(out _))
                {
                    break;
                }
            }
        }

        // Spreads the initial fish round-robin over the usable areas, ignoring the limits.
        private void SpawnInitialPopulation()
        {
            candidateAreas.Clear();
            foreach (SpawnArea spawnArea in spawnAreas)
            {
                if (spawnArea != null && FishWanderArea.IsUsable(spawnArea.Area))
                {
                    candidateAreas.Add(spawnArea.Area);
                }
            }

            if (candidateAreas.Count == 0)
            {
                if (initialFishCount > 0)
                {
                    Debug.LogWarning($"{LogPrefix} '{name}' has no active Fish Wander Area children. No fish will spawn.", this);
                }

                return;
            }

            int startIndex = Random.Range(0, candidateAreas.Count);
            for (int i = 0; i < initialFishCount; i++)
            {
                FishWanderArea area = candidateAreas[(startIndex + i) % candidateAreas.Count];
                if (!TrySpawnFishInArea(area, isInitialPopulation: true, out _))
                {
                    break;
                }
            }
        }

        private bool TryPickAreaWithRoom(out FishWanderArea area)
        {
            candidateAreas.Clear();
            foreach (SpawnArea spawnArea in spawnAreas)
            {
                if (spawnArea != null && FishWanderArea.IsUsable(spawnArea.Area) && GetFishCount(spawnArea.Area) < spawnArea.MaxFish)
                {
                    candidateAreas.Add(spawnArea.Area);
                }
            }

            area = candidateAreas.Count > 0 ? candidateAreas[Random.Range(0, candidateAreas.Count)] : null;
            return area != null;
        }

        // The initial population is already in the water when the scene opens: random depth and no fade-in.
        private bool TrySpawnFishInArea(FishWanderArea area, bool isInitialPopulation, out SwimmingFish spawnedFish)
        {
            spawnedFish = null;
            FishData fishData = PickFishByRarity();
            if (fishData == null)
            {
                return false;
            }

            SwimmingFish prefab = fishData.fishPrefab.GetComponent<SwimmingFish>();
            Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, FullCircleDegrees), 0f);
            Vector3 spawnPoint = isInitialPopulation ? area.GetRandomPoint() : PickSpawnPoint(area);
            spawnedFish = Instantiate(prefab, spawnPoint, rotation, GetSpawnedFishContainer());
            spawnedFish.SetData(fishData);
            if (!isInitialPopulation)
            {
                spawnedFish.FadeIn(spawnFadeDuration);
            }

            FishWanderAI wanderAI = spawnedFish.GetComponent<FishWanderAI>();
            if (wanderAI != null)
            {
                wanderAI.SetArea(area);
            }

            if (!fishByArea.TryGetValue(area, out List<SwimmingFish> fishList))
            {
                fishList = new List<SwimmingFish>();
                fishByArea[area] = fishList;
            }

            fishList.Add(spawnedFish);
            FishingLog.Verbose($"{LogPrefix} '{name}' spawned {fishData.fishName} ({fishData.rarity}) in '{area.name}'.", this);
            return true;
        }

        // Picks a random spot in the area; with Spawn On Lake Bed, drops it onto the lake bed below.
        // Falls back to the bottom of the area when no lake bed is found (for example, open water with no floor collider).
        private Vector3 PickSpawnPoint(FishWanderArea area)
        {
            if (!spawnOnLakeBed)
            {
                return area.GetRandomPoint();
            }

            for (int attempt = 0; attempt < MaxLakeBedAttempts; attempt++)
            {
                if (TryFindLakeBed(area, area.GetRandomPoint(), out Vector3 lakeBedPoint))
                {
                    return lakeBedPoint + Vector3.up * LakeBedSpawnHeight;
                }
            }

            return area.GetRandomPointNearBottom(LakeBedSpawnHeight);
        }

        // Casts down from the top of the area at the point's XZ and returns the closest solid, non-water, non-fish hit.
        private static bool TryFindLakeBed(FishWanderArea area, Vector3 point, out Vector3 lakeBedPoint)
        {
            lakeBedPoint = point;
            float areaTop = area.Center.y + area.Height * 0.5f;
            Vector3 rayOrigin = new Vector3(point.x, areaTop, point.z);
            float rayLength = area.Height + LakeBedRayExtraLength;
            int lakeBedMask = ~LayerMask.GetMask(WaterLayerName);

            int hitCount = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, LakeBedHits, rayLength, lakeBedMask, QueryTriggerInteraction.Ignore);
            float closestDistance = float.MaxValue;
            bool hasFound = false;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = LakeBedHits[i];
                if (hit.distance >= closestDistance || IsMovingBody(hit.collider))
                {
                    continue;
                }

                closestDistance = hit.distance;
                lakeBedPoint = hit.point;
                hasFound = true;
            }

            return hasFound;
        }

        // Fish and characters can be in the water, but they are not the lake bed.
        private static bool IsMovingBody(Collider hitCollider)
        {
            return hitCollider is CharacterController
                || hitCollider.attachedRigidbody != null
                || hitCollider.GetComponentInParent<SwimmingFish>() != null;
        }

        private FishData PickFishByRarity()
        {
            float totalWeight = 0f;
            foreach (FishData fishData in fishTypes)
            {
                if (IsFishUsable(fishData))
                {
                    totalWeight += GetRarityWeight(fishData.rarity);
                }
            }

            if (totalWeight <= 0f)
            {
                WarnAboutInvalidFish();
                return null;
            }

            float roll = Random.value * totalWeight;
            FishData lastUsable = null;
            foreach (FishData fishData in fishTypes)
            {
                if (!IsFishUsable(fishData))
                {
                    continue;
                }

                lastUsable = fishData;
                roll -= GetRarityWeight(fishData.rarity);
                if (roll <= 0f)
                {
                    return fishData;
                }
            }

            // Float rounding can leave a tiny remainder; fall back to the last usable fish.
            return lastUsable;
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

        private void WarnAboutInvalidFish()
        {
            if (hasWarnedAboutInvalidFish)
            {
                return;
            }

            hasWarnedAboutInvalidFish = true;
            Debug.LogWarning($"{LogPrefix} '{name}' has no Fish Data with a Swimming Fish prefab and a positive rarity weight. No fish will spawn.", this);
        }

        private Transform GetSpawnedFishContainer()
        {
            if (spawnedFishContainer == null)
            {
                spawnedFishContainer = new GameObject(SpawnedFishContainerName).transform;
                // A scaled spawner would stretch every fish, so the container then lives at the scene root instead.
                if (transform.lossyScale == Vector3.one)
                {
                    spawnedFishContainer.SetParent(transform, false);
                }
                else
                {
                    spawnedFishContainer.name = $"{name} - {SpawnedFishContainerName}";
                }
            }

            return spawnedFishContainer;
        }

        private float RollSpawnInterval()
        {
            return Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
        }

        // The fish needs a prefab with a Swimming Fish component to live in the water.
        private static bool IsFishUsable(FishData fishData)
        {
            return fishData != null && fishData.fishPrefab != null && fishData.fishPrefab.GetComponent<SwimmingFish>() != null;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor only. Rebuilds the area list from the Fish Wander Area children, keeping the fish limit of areas
        /// already in the list. Returns true when the list changed.
        /// </summary>
        public bool RefreshWanderAreas()
        {
            FishWanderArea[] childAreas = GetComponentsInChildren<FishWanderArea>(true);
            bool isSame = childAreas.Length == spawnAreas.Count;
            for (int i = 0; isSame && i < childAreas.Length; i++)
            {
                isSame = spawnAreas[i] != null && childAreas[i] == spawnAreas[i].Area;
            }

            if (isSame)
            {
                return false;
            }

            List<SpawnArea> refreshedAreas = new List<SpawnArea>(childAreas.Length);
            foreach (FishWanderArea childArea in childAreas)
            {
                SpawnArea existing = spawnAreas.Find(entry => entry != null && entry.Area == childArea);
                refreshedAreas.Add(existing ?? new SpawnArea(childArea, SpawnArea.DefaultMaxFish));
            }

            spawnAreas.Clear();
            spawnAreas.AddRange(refreshedAreas);
            return true;
        }

        private void Reset()
        {
            RefreshWanderAreas();
        }
#endif

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = AreaLinkGizmoColor;
            foreach (SpawnArea spawnArea in spawnAreas)
            {
                if (spawnArea != null && spawnArea.Area != null)
                {
                    Gizmos.DrawLine(transform.position, spawnArea.Area.Center);
                }
            }
        }
    }
}
