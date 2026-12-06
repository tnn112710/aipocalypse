using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Aimed cast mode: charges the cast while the Use input is held and solves where it would land along the camera's
    /// horizontal look direction. The charge pushes the landing point from the minimum to the maximum distance and then
    /// holds it there. Drives a <see cref="FishingCastPreview"/>. Lives next to the <see cref="FishingSession"/>, which
    /// decides when aiming starts and ends.
    /// </summary>
    [ShowForCastMode(FishingCastMode.Aimed)]
    public class FishingCastAim : MonoBehaviour
    {
        private const string LogPrefix = "[FishingCastAim]";
        private const float DefaultMinCastDistance = 3f;
        private const float DefaultMaxCastDistance = 14f;
        private const float DefaultChargeDuration = 1.2f;
        private const float MinWindUpCompleteAt = 0.3f;

        [Tooltip("Caster that solves the landing point. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingCaster caster;

        [Tooltip("Camera whose horizontal look direction is the aim direction. Falls back to the main camera if empty.")]
        [SerializeField] private Transform aimCamera;

        [Tooltip("Preview spawned once and reused for every aim. Optional: without it the cast still works, just without feedback.")]
        [SerializeField] private FishingCastPreview previewPrefab;

        [Header("Charge")]
        [Tooltip("Horizontal distance from the character to the landing point when the charge starts, in meters.")]
        [Min(0f)]
        [SerializeField] private float minCastDistance = DefaultMinCastDistance;

        [Tooltip("Horizontal distance from the character to the landing point at full charge, in meters.")]
        [Min(0f)]
        [SerializeField] private float maxCastDistance = DefaultMaxCastDistance;

        [Tooltip("Seconds of holding needed to reach full charge. The distance then stays at the maximum.")]
        [Min(0.01f)]
        [SerializeField] private float chargeDuration = DefaultChargeDuration;

        [Tooltip("Maps the charge time (0 to 1) to the distance (0 = minimum, 1 = maximum). Bend it upward early (ease-out) to make short holds travel further.")]
        [SerializeField] private AnimationCurve chargeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Tooltip("Charge at which the character's wind-up animation is complete. Lower it to reach the full wind-up pose before the maximum distance and hold it for the rest of the charge.")]
        [Range(MinWindUpCompleteAt, 1f)]
        [SerializeField] private float windUpCompleteAt = 1f;

        private FishingCastPreview preview;
        private FishingCastAimResult currentTarget;
        private float chargeTime;
        private bool isCharging;
        private bool hasTarget;

        /// <summary>True between <see cref="BeginCharge"/> and <see cref="StopAiming"/>.</summary>
        public bool IsCharging => isCharging;

        /// <summary>Charge progress from 0 (just pressed) to 1 (full distance).</summary>
        public float Charge01 => Mathf.Clamp01(chargeTime / chargeDuration);

        /// <summary>Charge shaped by the charge curve, from 0 (minimum distance) to 1 (maximum distance).</summary>
        public float ShapedCharge01 => Mathf.Clamp01(chargeCurve.Evaluate(Charge01));

        /// <summary>
        /// Progress of the character's wind-up animation, from 0 to 1. Advances at a steady rate over the first part of the
        /// charge, up to the Wind-Up Complete At setting, then holds. The clip carries its own easing, so the charge curve
        /// is not applied here: stacking both makes the middle of a short wind-up snap.
        /// </summary>
        public float WindUp01 => Mathf.Clamp01(Charge01 / windUpCompleteAt);

        /// <summary>True when the last solved landing point is on fishable water.</summary>
        public bool HasValidTarget => hasTarget && currentTarget.IsValid;

        /// <summary>Last solved landing of the cast.</summary>
        public FishingCastAimResult CurrentTarget => currentTarget;

        private void Awake()
        {
            if (caster == null)
            {
                caster = FishingComponentLookup.Find<FishingCaster>(this);
            }

            if (caster == null)
            {
                Debug.LogWarning($"{LogPrefix} No {nameof(FishingCaster)} found on the character.", this);
            }
        }

        private void OnDestroy()
        {
            if (preview != null)
            {
                Destroy(preview.gameObject);
            }
        }

        /// <summary>Starts charging from the minimum distance.</summary>
        public void BeginCharge()
        {
            chargeTime = 0f;
            hasTarget = false;
            isCharging = true;
            if (preview == null && previewPrefab != null)
            {
                preview = Instantiate(previewPrefab);
                preview.name = previewPrefab.name;
            }
        }

        /// <summary>Advances the charge, solves the landing point and updates the preview. Call every frame while charging.</summary>
        /// <param name="rodTip">Rod tip the cast arc starts from.</param>
        /// <param name="arcHeight">Height of the bobber's flight arc, in meters.</param>
        public void Tick(Transform rodTip, float arcHeight)
        {
            if (!isCharging || caster == null || rodTip == null)
            {
                return;
            }

            chargeTime = Mathf.Min(chargeTime + Time.deltaTime, chargeDuration);
            float distance = Mathf.Lerp(minCastDistance, maxCastDistance, chargeCurve.Evaluate(Charge01));
            Vector3 aimDirection = GetAimDirection();
            caster.TrySolveAimedCast(rodTip.position, aimDirection, distance, arcHeight, out currentTarget);
            hasTarget = true;

            if (preview != null)
            {
                preview.Show(rodTip.position, currentTarget, arcHeight, aimDirection);
            }
        }

        /// <summary>Stops charging and hides the preview.</summary>
        public void StopAiming()
        {
            isCharging = false;
            hasTarget = false;
            chargeTime = 0f;
            if (preview != null)
            {
                preview.Hide();
            }
        }

        private Vector3 GetAimDirection()
        {
            if (aimCamera == null && Camera.main != null)
            {
                aimCamera = Camera.main.transform;
            }

            Vector3 direction = aimCamera != null ? Vector3.ProjectOnPlane(aimCamera.forward, Vector3.up) : Vector3.zero;
            return direction.sqrMagnitude > Mathf.Epsilon ? direction.normalized : Vector3.ProjectOnPlane(transform.root.forward, Vector3.up).normalized;
        }
    }
}
