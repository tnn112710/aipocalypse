using System.Collections;
using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// A fish that lives in the water as a shadow. With the <see cref="FishBiteSource.SwimmingFish"/> bite source it notices
    /// a nearby bobber, swims to it and nibbles it. When hooked, the same object becomes the caught fish and shows its real
    /// material once it breaks the water surface. Physics and colliders stay off while it is in the water.
    /// </summary>
    [RequireComponent(typeof(FishWanderAI))]
    [ShowForBiteSource(FishBiteSource.SwimmingFish)]
    public class SwimmingFish : MonoBehaviour
    {
        private const string LogPrefix = "[SwimmingFish]";
        private const float DefaultDetectionRadius = 6f;
        private const float DefaultDetectionInterval = 0.5f;
        private const float DefaultBobberDepth = 0.4f;
        private const float DefaultMouthDistance = 0.35f;
        private const float DefaultNibbleLungeDistance = 0.12f;
        private const float DefaultNibbleLungeDuration = 0.25f;
        private const float DefaultIgnoreLureCooldown = 6f;
        private static readonly Vector2 DefaultAttractDelayRange = new Vector2(1f, 3f);
        private const float DefaultFightTurnSpeed = 900f;
        private const float DefaultFightSwimSpeed = 3f;
        private static readonly int FadePropertyId = Shader.PropertyToID("_Fade");

        [Header("Fish")]
        [Tooltip("Data of this fish: nibbles, bite, weight and how it is held once caught.")]
        [SerializeField] private FishData fishData;

        [Header("Bobber Detection")]
        [Tooltip("Largest horizontal distance at which the fish notices a bobber on the water, in meters.")]
        [Min(0f)]
        [SerializeField] private float detectionRadius = DefaultDetectionRadius;

        [Tooltip("Seconds between checks for a nearby bobber.")]
        [Min(0.05f)]
        [SerializeField] private float detectionInterval = DefaultDetectionInterval;

        [Tooltip("Seconds between noticing a bobber and starting to swim to it. The fish gives up waiting if the bobber is taken by another fish or leaves its detection radius.")]
        [MinMaxRange]
        [SerializeField] private Vector2 attractDelayRange = DefaultAttractDelayRange;

        [Tooltip("How far below the bobber the fish's mouth goes, in meters.")]
        [Min(0f)]
        [SerializeField] private float bobberDepth = DefaultBobberDepth;

        [Tooltip("Distance from the fish's pivot to its mouth, in meters. The fish stops this far from the point under the bobber.")]
        [Min(0f)]
        [SerializeField] private float mouthDistance = DefaultMouthDistance;

        [Tooltip("Seconds the fish ignores bobbers after it got away or the bobber left the water, so the same fish does not come straight back on the next cast.")]
        [Min(0f)]
        [SerializeField] private float ignoreLureCooldown = DefaultIgnoreLureCooldown;

        [Header("Nibble")]
        [Tooltip("How far the fish darts forward on each nibble, in meters. Only the model moves.")]
        [Min(0f)]
        [SerializeField] private float nibbleLungeDistance = DefaultNibbleLungeDistance;

        [Tooltip("Seconds one nibble dart takes, forward and back.")]
        [Min(0.01f)]
        [SerializeField] private float nibbleLungeDuration = DefaultNibbleLungeDuration;

        [Tooltip("Child that holds the model and is moved by the nibble dart. Uses the first Animator's object when empty.")]
        [SerializeField] private Transform modelRoot;

        [Header("Fight")]
        [ShowForFishingMode(FishingMode.TugOfWar)]
        [Tooltip("Turn speed around the Y axis in degrees per second during the whole Tug of War fight. High values make the fish snap toward each new pull direction. The fish stays level (X and Z rotation locked) and keeps its depth during the fight.")]
        [Min(0f)]
        [SerializeField] private float fightTurnSpeed = DefaultFightTurnSpeed;

        [ShowForFishingMode(FishingMode.TugOfWar)]
        [Tooltip("Swim speed in meters per second during the whole Tug of War fight. Should be at least the fish's Flee Speed so it keeps up with the bobber.")]
        [Min(0f)]
        [SerializeField] private float fightSwimSpeed = DefaultFightSwimSpeed;

        [Header("Materials")]
        [Tooltip("Material shown while the fish is in the water.")]
        [SerializeField] private Material shadowMaterial;

        [Tooltip("Material shown once the hooked fish breaks the water surface.")]
        [SerializeField] private Material revealedMaterial;

        [Tooltip("Renderers that switch material. Uses every renderer in the children when empty.")]
        [SerializeField] private Renderer[] fishRenderers;

        private FishWanderAI wanderAI;
        private FishableArea claimedArea;
        private FishableArea noticedArea;
        private float attractTimer;
        private Collider[] fishColliders;
        private Rigidbody[] fishBodies;
        private Vector3 modelRestLocalPosition;
        private Coroutine lungeRoutine;
        private Coroutine fadeRoutine;
        private MaterialPropertyBlock fadePropertyBlock;
        private float detectionTimer;
        private float ignoreLuresUntil;
        private float highestBobberHeight;

        /// <summary>Data of this fish.</summary>
        public FishData Data => fishData;

        /// <summary>True while the fish has claimed a bobber and is swimming to it or nibbling it.</summary>
        public bool HasClaimedLure => claimedArea != null;

        /// <summary>
        /// Sets the data of this fish. Used by the <see cref="FishSpawner"/> so the spawned fish always uses the Fish Data
        /// it was picked from, even when the prefab is shared or has none.
        /// </summary>
        /// <param name="data">Data of the fish.</param>
        public void SetData(FishData data)
        {
            fishData = data;
        }

        private void Awake()
        {
            wanderAI = GetComponent<FishWanderAI>();
            fishColliders = GetComponentsInChildren<Collider>(true);
            fishBodies = GetComponentsInChildren<Rigidbody>(true);

            if (fishRenderers == null || fishRenderers.Length == 0)
            {
                fishRenderers = GetComponentsInChildren<Renderer>(true);
            }

            if (modelRoot == null)
            {
                Animator animator = GetComponentInChildren<Animator>(true);
                modelRoot = animator != null && animator.transform != transform ? animator.transform : null;
            }

            if (modelRoot != null)
            {
                modelRestLocalPosition = modelRoot.localPosition;
            }

        }

        private void Start()
        {
            // Checked here, not in Awake, so a spawner can assign the data right after instantiating the fish.
            if (fishData == null)
            {
                Debug.LogWarning($"{LogPrefix} '{name}' has no Fish Data. It will not bite.", this);
            }
        }

        private void OnEnable()
        {
            // State is rebuilt on every enable so it works with Reload Domain and Reload Scene off.
            claimedArea = null;
            noticedArea = null;
            detectionTimer = 0f;
            ignoreLuresUntil = 0f;
            SetInWaterState();
        }

        private void OnDisable()
        {
            StopLunge();
            StopFade();
            if (claimedArea != null)
            {
                FishableArea area = claimedArea;
                UnsubscribeFromArea();
                area.AbandonLure(this);
            }
        }

        private void Update()
        {
            if (claimedArea != null || fishData == null || Time.time < ignoreLuresUntil)
            {
                return;
            }

            if (noticedArea != null)
            {
                UpdateNoticedLure();
                return;
            }

            detectionTimer -= Time.deltaTime;
            if (detectionTimer > 0f)
            {
                return;
            }

            detectionTimer = detectionInterval;
            if (FishableArea.TryFindOpenLure(transform.position, detectionRadius, out FishableArea area))
            {
                noticedArea = area;
                attractTimer = Random.Range(attractDelayRange.x, attractDelayRange.y);
            }
        }

        // Waits the attract delay, then swims to the noticed bobber if it is still free and in range.
        private void UpdateNoticedLure()
        {
            attractTimer -= Time.deltaTime;
            if (attractTimer > 0f)
            {
                return;
            }

            FishableArea area = noticedArea;
            noticedArea = null;
            bool isStillAvailable = FishableArea.TryFindOpenLure(transform.position, detectionRadius, out FishableArea closestArea)
                && closestArea == area;
            if (isStillAvailable && area.TryClaimLure(this))
            {
                ClaimLure(area);
            }
        }

        /// <summary>
        /// Called by the <see cref="FishableArea"/> when the fish got away or the bobber left the water.
        /// The fish swims back to wandering and ignores bobbers for a while.
        /// </summary>
        public void ReleaseLure()
        {
            if (claimedArea == null)
            {
                return;
            }

            UnsubscribeFromArea();
            StopLunge();
            ignoreLuresUntil = Time.time + ignoreLureCooldown;
            if (wanderAI.isActiveAndEnabled)
            {
                wanderAI.ResumeWandering();
            }
        }

        /// <summary>Makes the fish turn and swim fast for the whole Tug of War fight, so it snaps to sudden direction changes.</summary>
        public void BeginFight()
        {
            if (wanderAI.isActiveAndEnabled)
            {
                wanderAI.SetMovementOverride(fightTurnSpeed, fightSwimSpeed);
            }
        }

        /// <summary>Gives the fish its normal facing, turn and swim speeds back once the fight is over.</summary>
        public void EndFight()
        {
            wanderAI.ClearMovementOverride();
            wanderAI.ClearFacingOverride();
        }

        /// <summary>Makes the fish face the direction it pulls the bobber in, even while the player reels it backwards.</summary>
        /// <param name="pullDirection">World direction the fish pulls the bobber in.</param>
        public void BeginStruggle(Vector3 pullDirection)
        {
            if (wanderAI.isActiveAndEnabled)
            {
                wanderAI.SetFacingOverride(pullDirection);
            }
        }

        /// <summary>Lets the fish face the bobber again once it stops pulling away. The fight speeds stay on.</summary>
        public void EndStruggle()
        {
            wanderAI.ClearFacingOverride();
        }

        /// <summary>
        /// Turns this fish into a catch: stops its AI and detection. Physics and colliders stay off until
        /// <see cref="RevealRealMaterial"/>, while the fish is still under water.
        /// </summary>
        public void PrepareForCatch()
        {
            noticedArea = null;
            UnsubscribeFromArea();
            StopLunge();
            StopFade();
            wanderAI.enabled = false;
            enabled = false;
        }

        /// <summary>Shows the real material and turns the colliders on. Called when the hooked fish breaks the water surface.</summary>
        public void RevealRealMaterial()
        {
            ApplyMaterial(revealedMaterial);
            SetCollidersEnabled(true);
        }

        /// <summary>
        /// Starts the fish fully invisible and fades its shadow in over the given time. Used for fish that spawn
        /// while the player may be watching. Needs a shadow material that supports fading (Sunfish/Fish Shadow).
        /// </summary>
        /// <param name="duration">Seconds the fade takes. Zero or less shows the fish at once.</param>
        public void FadeIn(float duration)
        {
            StopFade();
            if (duration <= 0f)
            {
                return;
            }

            fadeRoutine = StartCoroutine(FadeInRoutine(duration));
        }

        private IEnumerator FadeInRoutine(float duration)
        {
            float elapsed = 0f;
            SetFade(0f);
            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.deltaTime;
                // Smoothstep so the fish eases into view instead of popping at the start or end.
                SetFade(Mathf.SmoothStep(0f, 1f, elapsed / duration));
            }

            fadeRoutine = null;
            ClearFade();
        }

        // Ends any running fade and shows the fish fully.
        private void StopFade()
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
                ClearFade();
            }
        }

        private void SetFade(float fade)
        {
            fadePropertyBlock ??= new MaterialPropertyBlock();
            fadePropertyBlock.SetFloat(FadePropertyId, fade);
            foreach (Renderer fishRenderer in fishRenderers)
            {
                if (fishRenderer != null)
                {
                    fishRenderer.SetPropertyBlock(fadePropertyBlock);
                }
            }
        }

        // Removes the per-fish override so the renderer goes back to the shared material and the SRP Batcher.
        private void ClearFade()
        {
            foreach (Renderer fishRenderer in fishRenderers)
            {
                if (fishRenderer != null)
                {
                    fishRenderer.SetPropertyBlock(null);
                }
            }
        }

        private void ClaimLure(FishableArea area)
        {
            claimedArea = area;
            claimedArea.FishNibbled += OnFishNibbled;
            highestBobberHeight = float.NegativeInfinity;
            wanderAI.BeginFollow(GetLureTarget, mouthDistance, OnReachedLure);
            FishingLog.Verbose($"{LogPrefix} '{name}' noticed the bobber of '{area.name}'.", this);
        }

        private Vector3 GetLureTarget()
        {
            FishingBobber bobber = claimedArea != null ? claimedArea.LureBobber : null;
            if (bobber == null)
            {
                return transform.position;
            }

            // Aims under the highest point the bobber has floated at, so the fish does not pitch up and down with the buoyancy.
            Vector3 bobberPosition = bobber.transform.position;
            highestBobberHeight = Mathf.Max(highestBobberHeight, bobberPosition.y);
            bobberPosition.y = highestBobberHeight;
            return bobberPosition + Vector3.down * bobberDepth;
        }

        private void OnReachedLure()
        {
            if (claimedArea != null)
            {
                claimedArea.BeginSwimmingFishBite(this);
            }
        }

        private void OnFishNibbled(FishData fish)
        {
            if (modelRoot == null || nibbleLungeDistance <= 0f)
            {
                return;
            }

            StopLunge();
            lungeRoutine = StartCoroutine(LungeRoutine());
        }

        // Darts the model forward and back. The root keeps its position so the AI is not disturbed.
        private IEnumerator LungeRoutine()
        {
            float elapsed = 0f;
            while (elapsed < nibbleLungeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / nibbleLungeDuration);
                float offset = Mathf.Sin(progress * Mathf.PI) * nibbleLungeDistance;
                modelRoot.localPosition = modelRestLocalPosition + modelRoot.parent.InverseTransformDirection(transform.forward) * offset;
                yield return null;
            }

            modelRoot.localPosition = modelRestLocalPosition;
            lungeRoutine = null;
        }

        private void StopLunge()
        {
            if (lungeRoutine != null)
            {
                StopCoroutine(lungeRoutine);
                lungeRoutine = null;
            }

            if (modelRoot != null)
            {
                modelRoot.localPosition = modelRestLocalPosition;
            }
        }

        private void UnsubscribeFromArea()
        {
            if (claimedArea != null)
            {
                claimedArea.FishNibbled -= OnFishNibbled;
                claimedArea = null;
            }
        }

        private void SetInWaterState()
        {
            ApplyMaterial(shadowMaterial);
            SetCollidersEnabled(false);
            foreach (Rigidbody body in fishBodies)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
        }

        private void SetCollidersEnabled(bool isEnabled)
        {
            foreach (Collider fishCollider in fishColliders)
            {
                fishCollider.enabled = isEnabled;
            }
        }

        private void ApplyMaterial(Material material)
        {
            if (material == null)
            {
                return;
            }

            foreach (Renderer fishRenderer in fishRenderers)
            {
                Material[] materials = fishRenderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = material;
                }

                fishRenderer.sharedMaterials = materials;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
