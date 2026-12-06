using System;
using System.Collections;
using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Bobber that floats on the water. Placed by the fishing session and retracted back to the rod tip.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public class FishingBobber : MonoBehaviour
    {
        // Runs after FishingBobberBuoyancy (2000) so the water effects are levelled against the final floating pose.
        private const int ExecutionOrder = 2002;
        private const float DefaultRetractDuration = 0.66f;
        private const float DefaultRetractDespawnProgress = 0.867f;
        private const float DefaultCastFlightDuration = 0.66f;
        private const float DefaultCastArcHeight = 2.92f;
        private const float DefaultTapRotationAngle = 15f;
        private const float DefaultTapDownDistance = 0.05f;
        private const float DefaultTapDuration = 0.4f;
        private const float TapDownPortion = 0.3f;
        private const float DefaultSubmersionDepth = 0.2f;
        private const float DefaultSubmersionDuration = 0.3f;
        private const float DefaultSurfaceDuration = 0.4f;
        private const float DefaultIdleBobAmplitude = 0.05f;
        private const float DefaultIdleBobSpeed = 2f;
        private const float DefaultBiteDipDepth = 0.3f;
        private const float DefaultBiteDipDuration = 0.3f;
        private const float DefaultBiteTiltAngle = 25f;
        private const float DefaultWakeSpreadAngle = 15f;
        private const float BiteJitterSpeedX = 8f;
        private const float BiteJitterSpeedY = 6f;
        private const float BiteTiltJitterSpeed = 7f;
        private const float BiteJitterAmplitudeX = 0.02f;
        private const float BiteJitterAmplitudeY = 0.01f;
        private const float BiteTiltJitterAngle = 2f;

        [Tooltip("Visual model that tilts and dips on nibbles and bites. Optional.")]
        [SerializeField] private Transform bobberModel;

        [Tooltip("Point where the fishing line ends. Falls back to the bobber root if empty.")]
        [SerializeField] private Transform bobberTip;

        [Tooltip("Container of the water effects (splash, wake). While floating it is kept upright and at water level, so the effects don't tilt and bob with the bobber. Optional.")]
        [SerializeField] private Transform waterEffectsRoot;

        [Tooltip("Seconds the bobber takes to fly back to the rod tip.")]
        [Min(0.01f)]
        [SerializeField] private float retractDuration = DefaultRetractDuration;

        [Tooltip("Progress (0 to 1) of the retract flight at which the bobber disappears. The old addon used 0.867.")]
        [Range(0f, 1f)]
        [SerializeField] private float retractDespawnProgress = DefaultRetractDespawnProgress;

        [Tooltip("Scale the bobber shrinks to by the end of the retract, relative to its normal scale. (0, 0, 0) shrinks it away, as in the old addon.")]
        [SerializeField] private Vector3 retractScaleMultiplier = Vector3.zero;

        [Tooltip("Easing of the shrink over the retract flight (0 = start, 1 = end).")]
        [SerializeField] private AnimationCurve retractScaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Cast Flight")]
        [Tooltip("Seconds the bobber flies from the rod tip to the water.")]
        [Min(0.05f)]
        [SerializeField] private float castFlightDuration = DefaultCastFlightDuration;

        [Tooltip("Height of the flight arc above the straight line, in meters.")]
        [Min(0f)]
        [SerializeField] private float castArcHeight = DefaultCastArcHeight;

        [Tooltip("Easing of the flight progress.")]
        [SerializeField] private AnimationCurve castFlightCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("Nibble Tap")]
        [Tooltip("Sideways tilt of the model on a nibble, in degrees. The side alternates on every nibble.")]
        [SerializeField] private float tapRotationAngle = DefaultTapRotationAngle;

        [Tooltip("Small downward movement of the model on a nibble, in meters.")]
        [Min(0f)]
        [SerializeField] private float tapDownDistance = DefaultTapDownDistance;

        [Tooltip("Total seconds of one nibble tap (30% tilting down, 70% returning).")]
        [Min(0.05f)]
        [SerializeField] private float tapDuration = DefaultTapDuration;

        [Tooltip("Curve that eases the tap movement.")]
        [SerializeField] private AnimationCurve tapCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Tooltip("Sound played on every nibble. Optional.")]
        [SerializeField] private AudioSource nibbleAudio;

        [Header("Water Entry")]
        [Tooltip("Sound played when the bobber lands on the water. Optional.")]
        [SerializeField] private AudioSource splashAudio;

        [Tooltip("Particles played when the bobber lands on the water. Optional.")]
        [SerializeField] private ParticleSystem splashParticles;

        [Tooltip("Looping bubbles under the bobber. They play while the bobber is in the water. Optional.")]
        [SerializeField] private ParticleSystem underwaterBubbles;

        [Tooltip("Bubbles played when a fish bites and stopped when the bite ends. Replaces the splash particles on a bite. Optional.")]
        [SerializeField] private ParticleSystem biteBubbles;

        [Tooltip("How deep the model sinks when it lands, in meters. Only used without a Fishing Bobber Buoyancy component.")]
        [Min(0f)]
        [SerializeField] private float submersionDepth = DefaultSubmersionDepth;

        [Tooltip("Seconds the model takes to sink. Only used without a Fishing Bobber Buoyancy component.")]
        [Min(0.01f)]
        [SerializeField] private float submersionDuration = DefaultSubmersionDuration;

        [Tooltip("Seconds the model takes to come back to the surface. Only used without a Fishing Bobber Buoyancy component.")]
        [Min(0.01f)]
        [SerializeField] private float surfaceDuration = DefaultSurfaceDuration;

        [Header("Bite")]
        [Tooltip("How deep the model is pulled when the fish bites, in meters.")]
        [Min(0f)]
        [SerializeField] private float biteDipDepth = DefaultBiteDipDepth;

        [Tooltip("Seconds the model takes to be pulled down.")]
        [Min(0.01f)]
        [SerializeField] private float biteDipDuration = DefaultBiteDipDuration;

        [Tooltip("Sideways tilt of the model when the fish bites, in degrees. The bobber then stays pulled under until the bite ends.")]
        [SerializeField] private float biteTiltAngle = DefaultBiteTiltAngle;

        [Tooltip("Left V-shaped wake particles played while the fish is on the hook. Optional.")]
        [SerializeField] private ParticleSystem leftWake;

        [Tooltip("Right V-shaped wake particles played while the fish is on the hook. Optional.")]
        [SerializeField] private ParticleSystem rightWake;

        [Tooltip("Angle in degrees each wake is rotated away from the bobber's direction.")]
        [Range(0f, 45f)]
        [SerializeField] private float wakeSpreadAngle = DefaultWakeSpreadAngle;

        [Tooltip("Sound played while the bite window is open. Stopped when the window ends. Optional.")]
        [SerializeField] private AudioSource biteAudio;

        [Header("Idle Bobbing")]
        [Tooltip("Height of the gentle up and down bobbing, in meters. Only used without a Fishing Bobber Buoyancy component.")]
        [Min(0f)]
        [SerializeField] private float idleBobAmplitude = DefaultIdleBobAmplitude;

        [Tooltip("Speed of the idle bobbing. Only used without a Fishing Bobber Buoyancy component.")]
        [Min(0f)]
        [SerializeField] private float idleBobSpeed = DefaultIdleBobSpeed;

        private Vector3 modelRestLocalPosition;
        private Quaternion modelRestLocalRotation = Quaternion.identity;
        private Coroutine modelRoutine;
        private float lastTapDirection = 1f;
        private bool isTravelling;
        private FishingBobberBuoyancy buoyancy;
        private Vector3 effectsRestLocalPosition;
        private Quaternion effectsRestLocalRotation = Quaternion.identity;
        private bool effectsLevelled;
        private float landingWaterHeight;

        private void Awake()
        {
            buoyancy = GetComponent<FishingBobberBuoyancy>();
            if (bobberModel != null)
            {
                modelRestLocalPosition = bobberModel.localPosition;
                modelRestLocalRotation = bobberModel.localRotation;
            }

            if (waterEffectsRoot != null)
            {
                effectsRestLocalPosition = waterEffectsRoot.localPosition;
                effectsRestLocalRotation = waterEffectsRoot.localRotation;
            }
        }

        private void LateUpdate()
        {
            if (waterEffectsRoot == null)
            {
                return;
            }

            if (buoyancy != null && buoyancy.IsFloating)
            {
                LevelWaterEffects();
            }
            else if (effectsLevelled)
            {
                ResetWaterEffectsPose();
            }
        }

        // The buoyancy tilts and bobs the root, and the effects simulate in local space: keep them flat on the water instead.
        private void LevelWaterEffects()
        {
            float waterHeight = SunfishWaterSurface.TrySampleAt(transform.position, out WaterSurfaceSample sample)
                ? sample.Height
                : landingWaterHeight;
            Quaternion yaw = buoyancy.YawRotation;
            Vector3 position = transform.position + yaw * effectsRestLocalPosition;
            position.y = waterHeight + effectsRestLocalPosition.y;
            waterEffectsRoot.SetPositionAndRotation(position, yaw * effectsRestLocalRotation);
            effectsLevelled = true;
        }

        private void ResetWaterEffectsPose()
        {
            waterEffectsRoot.SetLocalPositionAndRotation(effectsRestLocalPosition, effectsRestLocalRotation);
            effectsLevelled = false;
        }

        /// <summary>Transform the fishing line attaches to.</summary>
        public Transform LineEnd => bobberTip != null ? bobberTip : transform;

        /// <summary>Raised when the bobber lands on the water. Listeners such as <see cref="FishingBobberEffects"/> add the feedback.</summary>
        public event Action Landed;

        /// <summary>Raised on every nibble.</summary>
        public event Action Nibbled;

        /// <summary>Raised when a fish bites.</summary>
        public event Action Bit;

        /// <summary>Shows the bobber and places it on the water surface.</summary>
        /// <param name="surfacePoint">World point on the water surface.</param>
        /// <param name="faceTarget">Optional transform the bobber turns toward (horizontally), so nibble tilts look sideways to the player.</param>
        public void PlaceOnWater(Vector3 surfacePoint, Transform faceTarget = null)
        {
            PlaceOnWater(surfacePoint, faceTarget, 0f);
        }

        private void PlaceOnWater(Vector3 surfacePoint, Transform faceTarget, float entryVerticalSpeed)
        {
            StopAllCoroutines();
            StopFloating();
            isTravelling = false;
            ResetModelPose();
            gameObject.SetActive(true);
            transform.position = surfacePoint;
            landingWaterHeight = surfacePoint.y;

            if (faceTarget != null)
            {
                Vector3 toTarget = faceTarget.position - surfacePoint;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0f)
                {
                    transform.rotation = Quaternion.LookRotation(toTarget);
                }
            }

            PlaySplash();
            if (buoyancy != null)
            {
                // The float simulation handles the landing plunge and the bobbing, the model stays at rest for nibbles and bites.
                buoyancy.BeginFloating(surfacePoint.y, entryVerticalSpeed);
            }
            else if (bobberModel != null)
            {
                modelRoutine = StartCoroutine(WaterEntryRoutine());
            }
        }

        /// <summary>Launches the bobber from the rod tip along an arc and lands it on the water.</summary>
        /// <param name="rodTip">Transform the flight starts from (sampled at launch).</param>
        /// <param name="surfacePoint">World point on the water surface where the bobber lands.</param>
        /// <param name="faceTarget">Transform the bobber turns toward after landing.</param>
        /// <param name="onLanded">Called once the bobber touched the water.</param>
        public void Cast(Transform rodTip, Vector3 surfacePoint, Transform faceTarget, Action onLanded)
        {
            StopAllCoroutines();
            StopFloating();
            ResetModelPose();
            StopSplash();
            Vector3 start = rodTip != null ? rodTip.position : surfacePoint;
            transform.position = start;
            gameObject.SetActive(true);
            // The bubble systems play on awake, so they are stopped after activating: they only run while in the water.
            StopUnderwaterBubbles();
            isTravelling = true;
            StartCoroutine(CastRoutine(start, surfacePoint, faceTarget, onLanded));
        }

        /// <summary>Moves the bobber toward a world point on the horizontal plane only (keeps its height). Ignored while it is casting or retracting.</summary>
        /// <param name="worldTarget">World point to move toward. Its height is ignored.</param>
        /// <param name="maxDistanceDelta">Maximum horizontal distance to move, in meters.</param>
        public void MoveHorizontallyTowards(Vector3 worldTarget, float maxDistanceDelta)
        {
            if (isTravelling)
            {
                return;
            }

            Vector3 position = transform.position;
            Vector3 target = new Vector3(worldTarget.x, position.y, worldTarget.z);
            transform.position = Vector3.MoveTowards(position, target, maxDistanceDelta);
        }

        /// <summary>Horizontal (XZ) distance from the bobber to a world point, in meters.</summary>
        /// <param name="worldPoint">World point to measure to.</param>
        public float GetHorizontalDistanceTo(Vector3 worldPoint)
        {
            Vector3 delta = worldPoint - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }

        private IEnumerator CastRoutine(Vector3 start, Vector3 surfacePoint, Transform faceTarget, Action onLanded)
        {
            float elapsed = 0f;
            float verticalSpeed = 0f;
            while (elapsed < castFlightDuration)
            {
                elapsed += Time.deltaTime;
                float t = castFlightCurve.Evaluate(Mathf.Clamp01(elapsed / castFlightDuration));
                Vector3 position = EvaluateCastArc(start, surfacePoint, t, castArcHeight);
                if (Time.deltaTime > 0f)
                {
                    verticalSpeed = (position.y - transform.position.y) / Time.deltaTime;
                }

                transform.position = position;
                yield return null;
            }

            PlaceOnWater(surfacePoint, faceTarget, verticalSpeed);
            onLanded?.Invoke();
        }

        /// <summary>Height of the cast arc above the straight line, in meters.</summary>
        public float CastArcHeight => castArcHeight;

        /// <summary>Position along the cast arc: the straight line plus a parabolic height offset.</summary>
        /// <param name="start">Arc start (rod tip).</param>
        /// <param name="end">Arc end (water point).</param>
        /// <param name="t">Progress from 0 to 1.</param>
        /// <param name="arcHeight">Peak height above the straight line.</param>
        public static Vector3 EvaluateCastArc(Vector3 start, Vector3 end, float t, float arcHeight)
        {
            Vector3 position = Vector3.Lerp(start, end, t);
            position.y += 4f * t * (1f - t) * arcHeight;
            return position;
        }

        /// <summary>Moves the bobber to the rod tip, hides it, then invokes the callback.</summary>
        /// <param name="rodTip">Target transform (followed every frame).</param>
        /// <param name="onFinished">Called once the bobber arrived.</param>
        public void Retract(Transform rodTip, Action onFinished)
        {
            StopAllCoroutines();
            StopFloating();
            ResetModelPose();
            StopSplash();
            StopUnderwaterBubbles();
            isTravelling = true;
            StartCoroutine(RetractRoutine(rodTip, onFinished));
        }

        /// <summary>Hides the bobber and stops all running movement.</summary>
        public void Hide()
        {
            StopAllCoroutines();
            StopFloating();
            isTravelling = false;
            ResetModelPose();
            StopSplash();
            StopUnderwaterBubbles();
            gameObject.SetActive(false);
        }

        private void StopFloating()
        {
            if (buoyancy != null)
            {
                buoyancy.StopFloating();
            }
        }

        private void StopUnderwaterBubbles()
        {
            if (underwaterBubbles != null)
            {
                underwaterBubbles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void StopSplash()
        {
            StopBiteWake();
            if (biteBubbles != null)
            {
                biteBubbles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (biteAudio != null)
            {
                biteAudio.Stop();
            }

            if (splashParticles != null)
            {
                splashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        /// <summary>Tilts the bobber model to alternating sides with a small dip and plays the nibble sound.</summary>
        public void PlayNibble()
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (nibbleAudio != null)
            {
                nibbleAudio.Play();
            }

            Nibbled?.Invoke();

            if (bobberModel != null)
            {
                if (modelRoutine != null)
                {
                    StopCoroutine(modelRoutine);
                }

                ResetModelPose();
                modelRoutine = StartCoroutine(TapRoutine());
            }
        }

        /// <summary>Plays a strong dip with splash particles and sound to signal the fish bit.</summary>
        public void PlayBite()
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (biteBubbles != null)
            {
                biteBubbles.Clear(true);
                biteBubbles.Play(true);
            }
            else if (splashParticles != null)
            {
                splashParticles.Clear(true);
                splashParticles.Play(true);
            }

            if (biteAudio != null)
            {
                biteAudio.Play();
            }

            Bit?.Invoke();

            if (bobberModel != null)
            {
                if (modelRoutine != null)
                {
                    StopCoroutine(modelRoutine);
                }

                ResetModelPose();
                modelRoutine = StartCoroutine(BiteRoutine());
            }
        }

        /// <summary>Returns the bobber visuals to the rest pose and resumes idle bobbing.</summary>
        public void ResetToIdle()
        {
            if (!gameObject.activeInHierarchy || bobberModel == null)
            {
                return;
            }

            if (modelRoutine != null)
            {
                StopCoroutine(modelRoutine);
            }

            ResetModelPose();
            StopSplash();
            StartIdle();
        }

        private void StartIdle()
        {
            // With buoyancy the waves do the bobbing, so the model simply stays at rest.
            modelRoutine = buoyancy != null ? null : StartCoroutine(IdleBobRoutine());
        }

        private IEnumerator BiteRoutine()
        {
            float direction = UnityEngine.Random.value > 0.5f ? 1f : -1f;
            Vector3 sunkPosition = modelRestLocalPosition + Vector3.down * biteDipDepth;
            Quaternion sunkRotation = modelRestLocalRotation * Quaternion.Euler(0f, 0f, biteTiltAngle * direction);
            yield return AnimateTap(sunkPosition, sunkRotation, biteDipDuration);

            // The bobber stays pulled under, trembling, until the bite ends (hooked or the fish got away).
            while (true)
            {
                float time = Time.time;
                Vector3 jitter = new Vector3(
                    Mathf.Sin(time * BiteJitterSpeedX) * BiteJitterAmplitudeX,
                    Mathf.Sin(time * BiteJitterSpeedY) * BiteJitterAmplitudeY,
                    0f);
                float tiltJitter = Mathf.Sin(time * BiteTiltJitterSpeed) * BiteTiltJitterAngle;
                bobberModel.localPosition = sunkPosition + jitter;
                bobberModel.localRotation = sunkRotation * Quaternion.Euler(0f, 0f, tiltJitter);
                yield return null;
            }
        }

        /// <summary>Plays the V-shaped wake while a fish flees. The wake trails behind the fish.</summary>
        /// <param name="fleeDirection">World direction the fish runs in. Only the horizontal part is used.</param>
        public void PlayFleeWake(Vector3 fleeDirection)
        {
            if (leftWake == null || rightWake == null)
            {
                return;
            }

            Vector3 behind = -fleeDirection;
            behind.y = 0f;
            if (behind.sqrMagnitude > 0f)
            {
                Quaternion baseRotation = Quaternion.LookRotation(behind);
                leftWake.transform.rotation = baseRotation * Quaternion.Euler(0f, -wakeSpreadAngle, 0f);
                rightWake.transform.rotation = baseRotation * Quaternion.Euler(0f, wakeSpreadAngle, 0f);
            }

            leftWake.Play(true);
            rightWake.Play(true);
        }

        /// <summary>Stops the V-shaped wake.</summary>
        /// <param name="clear">When true, existing wake particles are removed immediately instead of fading out.</param>
        public void StopFleeWake(bool clear = false)
        {
            ParticleSystemStopBehavior behavior = clear
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting;
            if (leftWake != null)
            {
                leftWake.Stop(true, behavior);
            }

            if (rightWake != null)
            {
                rightWake.Stop(true, behavior);
            }
        }

        private void StopBiteWake()
        {
            StopFleeWake(true);
        }

        private IEnumerator TapRoutine()
        {
            lastTapDirection *= -1f;
            Vector3 tappedPosition = modelRestLocalPosition + Vector3.down * tapDownDistance;
            Quaternion tappedRotation = modelRestLocalRotation * Quaternion.Euler(0f, 0f, tapRotationAngle * lastTapDirection);

            yield return AnimateTap(tappedPosition, tappedRotation, tapDuration * TapDownPortion);
            yield return AnimateTap(modelRestLocalPosition, modelRestLocalRotation, tapDuration * (1f - TapDownPortion));
            StartIdle();
        }

        private void PlaySplash()
        {
            Landed?.Invoke();
            if (splashAudio != null)
            {
                splashAudio.Play();
            }

            if (splashParticles != null)
            {
                splashParticles.Clear(true);
                splashParticles.Play(true);
            }

            if (underwaterBubbles != null)
            {
                underwaterBubbles.Clear(true);
                underwaterBubbles.Play(true);
            }
        }

        private IEnumerator WaterEntryRoutine()
        {
            Vector3 sunkPosition = modelRestLocalPosition + Vector3.down * submersionDepth;
            yield return AnimateTap(sunkPosition, modelRestLocalRotation, submersionDuration);
            yield return AnimateTap(modelRestLocalPosition, modelRestLocalRotation, surfaceDuration);
            modelRoutine = StartCoroutine(IdleBobRoutine());
        }

        private IEnumerator IdleBobRoutine()
        {
            while (true)
            {
                bobberModel.localPosition = modelRestLocalPosition + Vector3.up * (Mathf.Sin(Time.time * idleBobSpeed) * idleBobAmplitude);
                yield return null;
            }
        }

        private IEnumerator AnimateTap(Vector3 targetPosition, Quaternion targetRotation, float duration)
        {
            Vector3 startPosition = bobberModel.localPosition;
            Quaternion startRotation = bobberModel.localRotation;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = tapCurve.Evaluate(Mathf.Clamp01(elapsed / duration));
                bobberModel.localPosition = Vector3.Lerp(startPosition, targetPosition, t);
                bobberModel.localRotation = Quaternion.Lerp(startRotation, targetRotation, t);
                yield return null;
            }

            bobberModel.localPosition = targetPosition;
            bobberModel.localRotation = targetRotation;
        }

        private void ResetModelPose()
        {
            modelRoutine = null;
            if (bobberModel != null)
            {
                bobberModel.localPosition = modelRestLocalPosition;
                bobberModel.localRotation = modelRestLocalRotation;
            }
        }

        private IEnumerator RetractRoutine(Transform rodTip, Action onFinished)
        {
            Vector3 startPosition = transform.position;
            Vector3 originalScale = transform.localScale;
            Vector3 targetScale = Vector3.Scale(originalScale, retractScaleMultiplier);
            float elapsed = 0f;

            while (elapsed < retractDuration && rodTip != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / retractDuration);
                if (t >= retractDespawnProgress)
                {
                    break;
                }

                transform.position = EvaluateCastArc(startPosition, rodTip.position, t, castArcHeight);
                transform.localScale = Vector3.Lerp(originalScale, targetScale, retractScaleCurve.Evaluate(t));
                yield return null;
            }

            isTravelling = false;
            gameObject.SetActive(false);
            transform.localScale = originalScale;
            onFinished?.Invoke();
        }
    }
}
