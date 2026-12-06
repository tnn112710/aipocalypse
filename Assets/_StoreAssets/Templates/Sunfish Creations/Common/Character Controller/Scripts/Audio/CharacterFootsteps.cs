using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Plays a footstep sound every time a foot of the humanoid character touches the ground, plus a landing step after a
    /// jump or fall. Steps are detected from the foot bones, so it works with any locomotion clip without animation events.
    /// The resting foot height is learned automatically while the character stands on the ground, so it fits any model.
    /// Put it on a child of the character, next to the <see cref="AudioSource"/> that should play the steps.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class CharacterFootsteps : MonoBehaviour
    {
        private const float DefaultVolume = 0.6f;

        // Foot contact thresholds above the learned rest height, in meters for a character of default human scale.
        private const float ContactHeight = 0.03f;
        private const float RearmHeight = 0.07f;
        // A falling foot that stops going down below this height also counts as a contact. Locomotion clips often
        // plant the foot a few centimeters higher than the idle pose does. Must stay below the rearm height.
        private const float BottomOutHeight = 0.06f;
        // How fast the learned rest height may drift up, in meters per second, so it recovers from a lower-than-usual pose.
        private const float RestHeightRecoverySpeed = 0.02f;
        private const float MinStepInterval = 0.2f;
        // Shortest gap between any two steps, so both feet settling together after a short move play one sound.
        private const float MinAnyStepInterval = 0.12f;
        private const float MinMovingSpeed = 0.3f;
        // After a short move the idle blend puts the feet down once the body has already stopped; those contacts still count.
        private const float MovementGraceTime = 0.4f;

        private const float WalkVolumeScale = 0.55f;
        private const float SprintVolumeScale = 1f;
        private const float LandingVolumeScale = 1f;
        private const float MinAirTimeForLanding = 0.2f;
        // Foot contacts right after a landing belong to the landing itself.
        private const float StepSuppressionAfterLanding = 0.15f;
        private const float PitchVariation = 0.08f;

        [Tooltip("Footstep sounds. One is picked at random for each step, never the same one twice in a row.")]
        [SerializeField] private AudioClip[] footstepClips;

        [Tooltip("Loudness of the footsteps. Walking plays a little quieter than sprinting.")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = DefaultVolume;

        [Tooltip("Play a step when the character lands after a jump or a fall.")]
        [SerializeField] private bool playLandingSound = true;

        private AudioSource audioSource;
        private ThirdPersonMotor motor;
        private Animator characterAnimator;
        private Transform characterRoot;
        private FootTracker leftFoot;
        private FootTracker rightFoot;
        private int lastClipIndex = -1;
        private bool wasGrounded;
        private float airTime;
        private float stepsSuppressedUntil;
        private float lastMovingTime = float.NegativeInfinity;
        private float lastAnyStepTime = float.NegativeInfinity;

        private sealed class FootTracker
        {
            public Transform Bone;
            public bool HasRestHeight;
            public float RestHeight;
            public bool IsPlanted;
            public float PreviousHeightAboveRest;
            public float LastStepTime = float.NegativeInfinity;

            public void Reset()
            {
                HasRestHeight = false;
                PreviousHeightAboveRest = 0f;
                IsPlanted = true;
                LastStepTime = float.NegativeInfinity;
            }
        }

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            motor = GetComponentInParent<ThirdPersonMotor>();
            if (motor == null) motor = transform.root.GetComponentInChildren<ThirdPersonMotor>(true);
            characterRoot = motor != null ? motor.transform : transform.root;
            // The model can sit beside the motor instead of under it, so the Animator is searched from the top of the character.
            characterAnimator = transform.root.GetComponentInChildren<Animator>(true);

            leftFoot = new FootTracker();
            rightFoot = new FootTracker();
            if (characterAnimator != null && characterAnimator.isHuman)
            {
                leftFoot.Bone = characterAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot.Bone = characterAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            else
            {
                Debug.LogWarning($"{nameof(CharacterFootsteps)}: no humanoid Animator found under the character, " +
                                 $"so steps are only played through {nameof(PlayFootstep)}.", this);
            }
        }

        private void OnEnable()
        {
            leftFoot?.Reset();
            rightFoot?.Reset();
            lastClipIndex = -1;
            wasGrounded = IsGrounded();
            airTime = 0f;
            stepsSuppressedUntil = 0f;
            lastMovingTime = float.NegativeInfinity;
            lastAnyStepTime = float.NegativeInfinity;
        }

        private void LateUpdate()
        {
            bool isGrounded = IsGrounded();
            UpdateLanding(isGrounded);
            wasGrounded = isGrounded;
            if (!isGrounded) return;

            float heightScale = GetHeightScale();
            if (motor == null || motor.CurrentSpeed > MinMovingSpeed) lastMovingTime = Time.time;
            bool movedRecently = Time.time - lastMovingTime <= MovementGraceTime;
            UpdateFoot(leftFoot, heightScale, movedRecently);
            UpdateFoot(rightFoot, heightScale, movedRecently);
        }

        /// <summary>
        /// Plays one footstep sound right away. Use it to trigger steps from your own code or from an animation event.
        /// </summary>
        /// <param name="volumeScale">Multiplier on top of the configured volume, usually between 0 and 1.</param>
        public void PlayFootstep(float volumeScale)
        {
            if (footstepClips == null || footstepClips.Length == 0 || audioSource == null) return;

            int clipIndex = RandomClipPicker.PickNonRepeating(footstepClips.Length, lastClipIndex);
            AudioClip clip = footstepClips[clipIndex];
            if (clip == null) return;

            lastClipIndex = clipIndex;
            audioSource.pitch = 1f + Random.Range(-PitchVariation, PitchVariation);
            audioSource.PlayOneShot(clip, volume * volumeScale);
        }

        private void UpdateLanding(bool isGrounded)
        {
            if (!isGrounded)
            {
                airTime += Time.deltaTime;
                return;
            }

            if (!wasGrounded && airTime >= MinAirTimeForLanding)
            {
                if (playLandingSound) PlayFootstep(LandingVolumeScale);
                stepsSuppressedUntil = Time.time + StepSuppressionAfterLanding;
                leftFoot.IsPlanted = true;
                rightFoot.IsPlanted = true;
            }

            airTime = 0f;
        }

        private void UpdateFoot(FootTracker foot, float heightScale, bool movedRecently)
        {
            if (foot.Bone == null) return;

            float height = foot.Bone.position.y - characterRoot.position.y;
            if (!foot.HasRestHeight || height < foot.RestHeight)
            {
                foot.RestHeight = height;
                foot.HasRestHeight = true;
            }
            else
            {
                foot.RestHeight = Mathf.Min(height, foot.RestHeight + RestHeightRecoverySpeed * heightScale * Time.deltaTime);
            }

            float heightAboveRest = height - foot.RestHeight;
            float previousHeightAboveRest = foot.PreviousHeightAboveRest;
            foot.PreviousHeightAboveRest = heightAboveRest;
            if (foot.IsPlanted)
            {
                if (heightAboveRest > RearmHeight * heightScale) foot.IsPlanted = false;
                return;
            }

            bool touchedGround = heightAboveRest <= ContactHeight * heightScale;
            bool stoppedFallingNearGround = heightAboveRest <= BottomOutHeight * heightScale
                                            && heightAboveRest >= previousHeightAboveRest;
            if (!touchedGround && !stoppedFallingNearGround) return;

            foot.IsPlanted = true;
            bool canStep = movedRecently
                           && Time.time >= stepsSuppressedUntil
                           && Time.time - foot.LastStepTime >= MinStepInterval
                           && Time.time - lastAnyStepTime >= MinAnyStepInterval;
            if (!canStep) return;

            foot.LastStepTime = Time.time;
            lastAnyStepTime = Time.time;
            PlayFootstep(GetSpeedVolumeScale());
        }

        private float GetSpeedVolumeScale()
        {
            if (motor == null || motor.SprintSpeed <= 0f) return SprintVolumeScale;
            return Mathf.Lerp(WalkVolumeScale, SprintVolumeScale, motor.CurrentSpeed / motor.SprintSpeed);
        }

        private float GetHeightScale()
        {
            if (characterAnimator == null) return 1f;
            return characterAnimator.humanScale * characterAnimator.transform.lossyScale.y;
        }

        private bool IsGrounded()
        {
            return motor == null || motor.IsGrounded;
        }
    }
}
