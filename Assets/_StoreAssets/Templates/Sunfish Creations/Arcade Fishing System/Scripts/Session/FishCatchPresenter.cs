using SunfishCreations.Common;
using System;
using System.Collections;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Presents a hooked fish: spawns it under the bobber, pulls it to the hand on a swinging joint, holds it until the
    /// player continues and despawns it when the store animation says so. Driven by <see cref="FishingSession"/>.
    /// </summary>
    public class FishCatchPresenter : MonoBehaviour, IFishingFishDespawnReceiver
    {
        private const string LogPrefix = "[FishCatchPresenter]";
        private const float CatchSpawnDepth = 0.05f;
        private const float DefaultSubmergeMargin = 0.1f;
        private const float DefaultPullDuration = 0.8f;
        private const float DefaultPullArcHeight = 1.5f;
        private const float DefaultPresentationSeconds = 3f;
        private const float DefaultFishDespawnTimeout = 3f;
        private const float DefaultJointAttachBlendDuration = 0.25f;
        private const bool DefaultFishCollidesWithCharacter = true;

        [Header("Pull")]
        [Tooltip("Seconds between the catch animation starting and the fish, bobber and line starting to leave the water. Use it to let the animation catch up.")]
        [Min(0f)]
        [SerializeField] private float pullStartDelay;

        [Tooltip("How far below the water surface the top of the fish is placed when it spawns, in meters.")]
        [Min(0f)]
        [SerializeField] private float fishSubmergeMargin = DefaultSubmergeMargin;

        [Tooltip("Seconds the fish takes to fly from the water to the hand.")]
        [Min(0.05f)]
        [SerializeField] private float pullDuration = DefaultPullDuration;

        [Tooltip("Height of the arc the fish flies along, in meters.")]
        [Min(0f)]
        [SerializeField] private float pullArcHeight = DefaultPullArcHeight;

        [Tooltip("Animator trigger fired when the fish is pulled in. Leave empty for none; missing parameters are ignored.")]
        [SerializeField] private string catchAnimatorTrigger = "";

        [Header("Presentation")]
        [Tooltip("Seconds the fish is held in the hand.")]
        [Min(0f)]
        [SerializeField] private float presentationSeconds = DefaultPresentationSeconds;

        [Tooltip("When on, the fish stays in the hand swinging on its joint until the player presses the main action button. When off, it is held for Presentation Seconds.")]
        [SerializeField] private bool waitForContinueInput = true;

        [Tooltip("Seconds the joint takes to ease into its position at the hand when the fish arrives.")]
        [Min(0f)]
        [SerializeField] private float jointAttachBlendDuration = DefaultJointAttachBlendDuration;

        [Tooltip("When on, the fish bumps against the character's body while it is pulled in and held. Turn it off if the fish spins or jitters in the hand, which can happen with wide or round characters whose colliders overlap the Fish Holder.")]
        [SerializeField] private bool fishCollidesWithCharacter = DefaultFishCollidesWithCharacter;

        [Tooltip("Safety limit in seconds. The fish despawns anyway if the store animation's Fish Despawn Behaviour never fires.")]
        [Min(0f)]
        [SerializeField] private float fishDespawnTimeout = DefaultFishDespawnTimeout;

        private Transform characterRoot;
        private FishingCharacterBridge characterBridge;
        private CaughtFish currentCatch;
        private FishCatchJoint currentJoint;
        private Coroutine presentRoutine;
        private float fallbackSurfaceHeight;
        private bool continueRequested;
        private bool fishDespawnTriggered;

        /// <summary>Raised when the caught fish is shown in the hand.</summary>
        public event Action<CaughtFish> FishPresented;

        /// <summary>Raised when the presentation is over (the player continued or the time ran out), or it was cancelled.</summary>
        public event Action FishPresentationEnded;

        /// <summary>Raised once when the pulled fish leaves the water. Passes the point on the water surface where it broke out.</summary>
        public event Action<Vector3> FishLeftWater;

        /// <summary>True when the fish is held until the player continues instead of for a fixed time.</summary>
        public bool WaitsForContinueInput => waitForContinueInput;

        private void Awake()
        {
            characterRoot = transform.root;
            characterBridge = FishingCharacterBridge.Find(characterRoot);
        }

        private void OnDisable()
        {
            // Disabling stops the coroutine, so drop the catch with it.
            presentRoutine = null;
            DestroyCurrentCatch();
        }

        /// <summary>Spawns the fish just under the bobber, below the water surface, and starts its surface struggle.</summary>
        /// <param name="fish">Data of the hooked fish.</param>
        /// <param name="bobberPosition">World position of the bobber.</param>
        /// <param name="surfaceHeight">Water height used when no Sunfish Water Surface can be sampled.</param>
        /// <returns>True if the fish was spawned.</returns>
        public bool TrySpawnCatch(FishData fish, Vector3 bobberPosition, float surfaceHeight)
        {
            if (fish.fishPrefab == null)
            {
                Debug.LogError($"{LogPrefix} '{fish.fishName}' has no fish prefab.", this);
                return false;
            }

            DestroyCurrentCatch();
            fallbackSurfaceHeight = surfaceHeight;
            Vector3 spawnPosition = bobberPosition + Vector3.down * CatchSpawnDepth;
            Vector3 towardPlayer = characterRoot.position - spawnPosition;
            towardPlayer.y = 0f;
            Quaternion spawnRotation = towardPlayer.sqrMagnitude > 0f ? Quaternion.LookRotation(towardPlayer) : Quaternion.identity;

            GameObject fishObject = Instantiate(fish.fishPrefab, spawnPosition, spawnRotation);
            // A swimming fish prefab used as a regular catch must not start wandering.
            SwimmingFish swimmingFish = fishObject.GetComponent<SwimmingFish>();
            if (swimmingFish != null)
            {
                swimmingFish.PrepareForCatch();
            }

            InitializeCatch(fishObject, fish);
            SubmergeCatch(fishObject);
            currentCatch.PlaySurfaceStruggle();
            FishingLog.Verbose($"{LogPrefix} Fish spawned: {fish.fishName} ({currentCatch.WeightKg:F2} kg).", this);
            return true;
        }

        /// <summary>
        /// Takes a hooked swimming fish that is already in the water as the catch and starts its surface struggle.
        /// It keeps its shadow look until it breaks the water surface.
        /// </summary>
        /// <param name="swimmingFish">The hooked swimming fish.</param>
        /// <param name="surfaceHeight">Water height used when no Sunfish Water Surface can be sampled.</param>
        /// <returns>True if the fish was taken.</returns>
        public bool TryTakeCatch(SwimmingFish swimmingFish, float surfaceHeight)
        {
            if (swimmingFish == null || swimmingFish.Data == null)
            {
                Debug.LogError($"{LogPrefix} The hooked swimming fish has no Fish Data.", this);
                return false;
            }

            DestroyCurrentCatch();
            fallbackSurfaceHeight = surfaceHeight;
            swimmingFish.PrepareForCatch();
            InitializeCatch(swimmingFish.gameObject, swimmingFish.Data);
            currentCatch.PlaySurfaceStruggle();
            FishingLog.Verbose($"{LogPrefix} Fish swimmingFish hooked: {swimmingFish.Data.fishName} ({currentCatch.WeightKg:F2} kg).", this);
            return true;
        }

        private void InitializeCatch(GameObject fishObject, FishData fish)
        {
            currentCatch = fishObject.GetComponent<CaughtFish>();
            if (currentCatch == null)
            {
                currentCatch = fishObject.AddComponent<CaughtFish>();
            }

            currentCatch.Initialize(fish, fish.RollWeight());
        }

        /// <summary>Pulls the spawned fish to the hand, presents it and despawns it.</summary>
        /// <param name="onPullStarted">Called when the fish starts leaving the water, after the pull start delay.</param>
        /// <param name="onPresented">Called when the fish arrived in the hand.</param>
        /// <param name="onFinished">Called once the fish has been despawned.</param>
        /// <returns>False, with the fish destroyed, when there is no spawned fish or no fish holder.</returns>
        public bool TryBeginPresentation(Action onPullStarted, Action onPresented, Action onFinished)
        {
            FishHolder holder = FishHolder.FindOrCreate(characterRoot);
            if (holder == null || currentCatch == null)
            {
                Debug.LogWarning($"{LogPrefix} No fish holder or fish available. Releasing the fish.", this);
                DestroyCurrentCatch();
                return false;
            }

            presentRoutine = StartCoroutine(PullAndPresentRoutine(holder, currentCatch, onPullStarted, onPresented, onFinished));
            return true;
        }

        /// <summary>Ends the presentation of the held fish. Ignored when the fish is not held yet.</summary>
        public void RequestContinue()
        {
            continueRequested = true;
        }

        /// <summary>Stops any presentation in progress, destroys the fish and raises <see cref="FishPresentationEnded"/>.</summary>
        public void Cancel()
        {
            FishPresentationEnded?.Invoke();
            if (presentRoutine != null)
            {
                StopCoroutine(presentRoutine);
                presentRoutine = null;
            }

            DestroyCurrentCatch();
        }

        /// <inheritdoc />
        public void OnFishDespawnTriggered()
        {
            fishDespawnTriggered = true;
        }

        private IEnumerator PullAndPresentRoutine(FishHolder holder, CaughtFish fish, Action onPullStarted, Action onPresented, Action onFinished)
        {
            // The animation starts right away; the fish, bobber and line wait so the animation can catch up.
            if (characterBridge != null)
            {
                characterBridge.SetAnimationStatus(FishingAnimationStatus.Catching);
                if (!string.IsNullOrEmpty(catchAnimatorTrigger))
                {
                    characterBridge.SetAnimationTrigger(Animator.StringToHash(catchAnimatorTrigger));
                }
            }

            if (pullStartDelay > 0f)
            {
                yield return new WaitForSeconds(pullStartDelay);
            }

            fish.StopSurfaceStruggle();
            fish.AdoptCharacterTag(characterRoot);
            if (!fishCollidesWithCharacter)
            {
                fish.IgnoreCollisionsWith(characterRoot);
            }
            onPullStarted?.Invoke();

            Transform fishTransform = fish.transform;
            Vector3 startScale = fishTransform.lossyScale;
            Vector3 heldScale = fish.Data.HeldScale;
            Transform attachPoint = holder.AttachPoint;

            // The fish hangs from a joint that travels to the hand, so it swings naturally on the way.
            currentJoint = FishCatchJoint.Create(fish);
            Vector3 jointStart = currentJoint.transform.position;
            float elapsed = 0f;
            bool fishLeftWater = false;
            SwimmingFish swimmingFish = fish.GetComponent<SwimmingFish>();
            fish.Flop.BeginPull();

            while (elapsed < pullDuration)
            {
                if (!fishLeftWater && IsAboveWater(fishTransform.position, out Vector3 surfacePoint))
                {
                    fishLeftWater = true;
                    if (swimmingFish != null)
                    {
                        swimmingFish.RevealRealMaterial();
                    }

                    FishLeftWater?.Invoke(surfacePoint);
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / pullDuration);
                Vector3 position = Vector3.Lerp(jointStart, attachPoint.position, t);
                position.y += Mathf.Sin(t * Mathf.PI) * pullArcHeight;
                currentJoint.MoveTo(position);
                fish.Flop.SetPullProgress(t);
                fishTransform.localScale = Vector3.Lerp(startScale, heldScale, t);
                yield return null;
            }

            currentJoint.AttachToHolder(attachPoint, jointAttachBlendDuration);
            fish.Flop.BeginHeld();
            FishingLog.Verbose($"{LogPrefix} Presenting {fish.Data.fishName} ({fish.WeightKg:F2} kg).", this);
            onPresented?.Invoke();
            FishPresented?.Invoke(fish);

            // The fish keeps swinging on the joint until the player continues.
            continueRequested = false;
            if (waitForContinueInput)
            {
                while (!continueRequested)
                {
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(presentationSeconds);
            }

            FishPresentationEnded?.Invoke();

            // Continuing starts the store animation right away. The fish despawns when that animation says so.
            // It keeps hanging from its joint (still simulated) until then, now freely so it doesn't turn with the hand.
            fishDespawnTriggered = false;
            fish.SetCollidersEnabled(false);
            if (currentJoint != null)
            {
                currentJoint.LetHangFreely();
            }

            fish.Flop.BeginStored();
            if (characterBridge != null)
            {
                characterBridge.SetAnimationStatus(FishingAnimationStatus.StoringFish);
            }

            float waited = 0f;
            while (!fishDespawnTriggered && waited < fishDespawnTimeout)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (!fishDespawnTriggered)
            {
                Debug.LogWarning($"{LogPrefix} No Fish Despawn Behaviour fired; despawning the fish after {fishDespawnTimeout}s.", this);
            }

            DestroyCurrentCatch();
            presentRoutine = null;
            onFinished?.Invoke();
        }

        /// <summary>Moves the freshly spawned fish down so its highest point sits below the water surface.</summary>
        private void SubmergeCatch(GameObject fishObject)
        {
            Renderer[] renderers = fishObject.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float targetTop = fallbackSurfaceHeight - fishSubmergeMargin;
            float offset = targetTop - bounds.max.y;
            if (offset < 0f)
            {
                fishObject.transform.position += Vector3.up * offset;
            }
        }

        /// <summary>True once a world point is above the water surface under it.</summary>
        /// <param name="worldPosition">World point to test.</param>
        /// <param name="surfacePoint">Point on the water surface right under or above it.</param>
        private bool IsAboveWater(Vector3 worldPosition, out Vector3 surfacePoint)
        {
            float surfaceHeight = SunfishWaterSurface.TrySampleAt(worldPosition, out WaterSurfaceSample sample)
                ? sample.Height
                : fallbackSurfaceHeight;
            surfacePoint = new Vector3(worldPosition.x, surfaceHeight, worldPosition.z);
            return worldPosition.y > surfaceHeight;
        }

        private void DestroyCurrentCatch()
        {
            if (currentJoint != null)
            {
                currentJoint.Release();
                currentJoint = null;
            }

            if (currentCatch != null)
            {
                Destroy(currentCatch.gameObject);
                currentCatch = null;
            }
        }
    }
}
