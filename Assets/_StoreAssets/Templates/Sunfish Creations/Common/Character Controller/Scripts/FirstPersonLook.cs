using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Drives the first-person camera anchor. Reads look input from <see cref="ThirdPersonInputReader"/>, keeps the
    /// yaw and pitch, and places the anchor at the character's eyes. The first-person Cinemachine camera is a child of this anchor.
    /// </summary>
    public class FirstPersonLook : MonoBehaviour
    {
        private const float DefaultMouseSensitivity = 0.1f;
        private const float DefaultStickSensitivity = 180f;
        private const float DefaultMinPitch = -85f;
        private const float DefaultMaxPitch = 65f;
        private const float DefaultEyeHeightAboveHead = 0.0f;
        private const float DefaultEyeForwardOffset = 0.1f;
        private const float FullTurnDegrees = 360f;

        [Tooltip("Reader that provides the look input. Found on the character when empty.")]
        [SerializeField] private ThirdPersonInputReader inputReader;

        [Tooltip("Animator of the character model, used to find the head bone. Found on the character when empty.")]
        [SerializeField] private Animator characterAnimator;

        [Tooltip("Degrees turned per pixel of mouse movement.")]
        [SerializeField] private float mouseSensitivity = DefaultMouseSensitivity;

        [Tooltip("Degrees per second turned at full right-stick deflection.")]
        [SerializeField] private float stickSensitivity = DefaultStickSensitivity;

        [Tooltip("Lowest pitch in degrees (negative looks up).")]
        [SerializeField] private float minPitch = DefaultMinPitch;

        [Tooltip("Highest pitch in degrees (positive looks down).")]
        [SerializeField] private float maxPitch = DefaultMaxPitch;

        [Header("Eye Position")]
        [Tooltip("Vertical offset in meters from the head bone to the eyes.")]
        [SerializeField] private float eyeHeightAboveHead = DefaultEyeHeightAboveHead;

        [Tooltip("Offset in meters from the head bone toward the view direction on the ground plane. Keeps the camera out of the neck and face.")]
        [SerializeField] private float eyeForwardOffset = DefaultEyeForwardOffset;

        private Transform headBone;
        private float yaw;
        private float pitch;
        private bool hasYawLimit;
        private float yawLimitCenter;
        private float maxYawOffset;

        /// <summary>Current horizontal view angle in degrees (world space).</summary>
        public float Yaw => yaw;

        /// <summary>Current vertical view angle in degrees. Positive looks down.</summary>
        public float Pitch => pitch;

        /// <summary>Sets the view angles, for example to match the previous camera or to aim at a target.</summary>
        /// <param name="newYaw">Horizontal angle in degrees (world space).</param>
        /// <param name="newPitch">Vertical angle in degrees. Positive looks down. Clamped to the pitch limits.</param>
        public void SetLook(float newYaw, float newPitch)
        {
            yaw = ClampYaw(newYaw);
            pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
            ApplyPose();
        }

        /// <summary>
        /// Keeps the view within the given angle of a horizontal heading, for example so the head cannot turn backwards
        /// while the body is held in place. The current view is pulled inside the limit right away.
        /// </summary>
        /// <param name="centerYaw">Heading in degrees (world space) the limit is measured from, usually the body's.</param>
        /// <param name="maxOffset">Degrees the view can turn to either side of the heading.</param>
        public void SetYawLimit(float centerYaw, float maxOffset)
        {
            hasYawLimit = true;
            yawLimitCenter = centerYaw;
            maxYawOffset = Mathf.Max(0f, maxOffset);
            yaw = ClampYaw(yaw);
        }

        /// <summary>Lets the view turn all the way around again.</summary>
        public void ClearYawLimit()
        {
            hasYawLimit = false;
        }

        /// <summary>Sets the view angles from a world-space direction.</summary>
        /// <param name="worldForward">Direction the view should face.</param>
        public void SetLookDirection(Vector3 worldForward)
        {
            if (worldForward.sqrMagnitude < Mathf.Epsilon)
            {
                return;
            }

            Vector3 euler = Quaternion.LookRotation(worldForward, Vector3.up).eulerAngles;
            SetLook(euler.y, Mathf.DeltaAngle(0f, euler.x));
        }

        /// <summary>Turns the view toward a world-space direction while keeping the current pitch.</summary>
        /// <param name="worldDirection">Direction to face. Only its horizontal part is used.</param>
        public void FaceDirection(Vector3 worldDirection)
        {
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude < Mathf.Epsilon)
            {
                return;
            }

            SetLook(Quaternion.LookRotation(worldDirection, Vector3.up).eulerAngles.y, pitch);
        }

        private void Awake()
        {
            // Fast play mode entry can keep this from a previous run.
            hasYawLimit = false;
            if (inputReader == null)
            {
                inputReader = GetComponentInParent<ThirdPersonInputReader>();
            }

            if (inputReader == null)
            {
                inputReader = transform.root.GetComponentInChildren<ThirdPersonInputReader>(true);
            }

            if (characterAnimator == null)
            {
                characterAnimator = transform.root.GetComponentInChildren<Animator>(true);
            }

            if (characterAnimator != null && characterAnimator.isHuman)
            {
                headBone = characterAnimator.GetBoneTransform(HumanBodyBones.Head);
            }

            if (inputReader == null || headBone == null)
            {
                Debug.LogError($"{nameof(FirstPersonLook)} on {name} requires a {nameof(ThirdPersonInputReader)} and a humanoid Animator with a head bone on the character.", this);
                enabled = false;
                return;
            }

            SetLookDirection(transform.root.forward);
        }

        private void Update()
        {
            Vector2 look = inputReader.Look;
            if (look.sqrMagnitude <= 0f)
            {
                return;
            }

            // Pointer values are already per-frame deltas; stick values are a rate and need time scaling.
            float scale = inputReader.IsLookFromPointer ? mouseSensitivity : stickSensitivity * Time.unscaledDeltaTime;

            yaw = ClampYaw(yaw + look.x * scale);
            pitch = Mathf.Clamp(pitch - look.y * scale, minPitch, maxPitch);
        }

        private float ClampYaw(float newYaw)
        {
            if (hasYawLimit)
            {
                float offset = Mathf.Clamp(Mathf.DeltaAngle(yawLimitCenter, newYaw), -maxYawOffset, maxYawOffset);
                newYaw = yawLimitCenter + offset;
            }

            return Mathf.Repeat(newYaw, FullTurnDegrees);
        }

        private void LateUpdate()
        {
            ApplyPose();
        }

        private void ApplyPose()
        {
            if (headBone == null)
            {
                return;
            }

            Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 eyePosition = headBone.position
                                  + Vector3.up * eyeHeightAboveHead
                                  + yawRotation * Vector3.forward * eyeForwardOffset;

            // World-space pose: the anchor is a child of the body, which turns separately toward the view.
            transform.SetPositionAndRotation(eyePosition, Quaternion.Euler(pitch, yaw, 0f));
        }
    }
}
