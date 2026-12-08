using System.Collections;
using System.Collections.Generic;
using SunfishCreations.Common;
using SunfishCreations.IK;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Supplies the hand IK goals for holding the fishing rod and drives the character's <see cref="IKSolver"/>.
    /// </summary>
    public class FishingRodIK : MonoBehaviour, IIKBridge
    {
        private const string LogPrefix = "[FishingRodIK] ";
        private const float DefaultTargetBlendDuration = 0.15f;
        private const float FishingLoopFreezeDelay = 3f;
        private const string LoopConfigureModeName = "Loop IK";

        [Header("Hand Targets")]
        [Tooltip("Transform the left hand is moved to.")]
        [SerializeField] private Transform leftHandTarget;

        [Tooltip("Transform the right hand is moved to.")]
        [SerializeField] private Transform rightHandTarget;

        [Tooltip("Euler rotation offset (degrees) applied on top of the left hand target rotation.")]
        [SerializeField] private Vector3 leftHandRotationOffset;

        [Tooltip("Euler rotation offset (degrees) applied on top of the right hand target rotation.")]
        [SerializeField] private Vector3 rightHandRotationOffset;

        [Header("Reeling Targets")]
        [Tooltip("Transform the left hand is moved to while reeling.")]
        [SerializeField] private Transform leftHandReelPoseTarget;

        [Tooltip("Transform the right hand is moved to while reeling. Should sit under the rotating reel handle joint.")]
        [SerializeField] private Transform rightHandHandleTarget;

        [Tooltip("Seconds to blend between the default and the reel or handle target. Zero means instant.")]
        [Min(0f)]
        [SerializeField] private float targetBlendDuration = DefaultTargetBlendDuration;

        [Header("Elbow Poles")]
        [Tooltip("Character-local offset from the left shoulder used as the elbow pole direction.")]
        [SerializeField] private Vector3 leftElbowPoleLocal;

        [Tooltip("Character-local offset from the right shoulder used as the elbow pole direction.")]
        [SerializeField] private Vector3 rightElbowPoleLocal;

        [Header("Blending")]
        [Tooltip("Seconds to blend the IK weights on activation and deactivation. Zero means instant.")]
        [SerializeField] private float ikLerpDuration;

        // Loop IK configure mode: freezes time shortly after the IK activates (fishing loop) so the targets can be
        // adjusted in the fishing pose. Toggled by the inspector button.
        [HideInInspector]
        [SerializeField] private bool loopConfigureMode;

        // Reeling IK configure mode: keeps the character in the reel pose even if the fish gets away. Toggled by the
        // inspector button. Never on at the same time as Loop IK configure mode.
        [HideInInspector]
        [SerializeField] private bool reelingConfigureMode;

        // Editor-only key for saving the targets across Play Mode. Each scene rod gets its own; prefab assets keep none.
        [HideInInspector]
        [SerializeField] private string saveGuid = "";

        // Rods currently holding the game frozen in Loop IK configure mode. Entries are removed on unfreeze and
        // OnDisable, and the set is cleared on subsystem registration so it stays clean without a domain reload.
        private static readonly HashSet<FishingRodIK> timeFrozenRods = new HashSet<FishingRodIK>();

        // Rods currently holding the reel pose in Reeling IK configure mode. Same lifetime rules as timeFrozenRods.
        private static readonly HashSet<FishingRodIK> reelPoseHeldRods = new HashSet<FishingRodIK>();

        /// <summary>True while any rod has the character frozen for an IK adjustment (Loop IK or Reeling IK).</summary>
        public static bool IsAnyRodInConfigureMode => timeFrozenRods.Count > 0 || reelPoseHeldRods.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            timeFrozenRods.Clear();
            reelPoseHeldRods.Clear();
        }

        private IKSolver solver;
        private Coroutine configureFreezeRoutine;
        private float frozenOriginalTimeScale = 1f;
        private bool reelPoseHeld;
        private float leftBlend;
        private float rightBlend;
        private float leftBlendGoal;
        private float rightBlendGoal;
        private bool warnedMissingReelPose;
        private bool warnedMissingHandle;

        /// <summary>True while this rod is driving the IK solver.</summary>
        public bool IsIKActive { get; private set; }

        /// <summary>
        /// True while the fishing Animator states can't turn the IK on, for example after a cast that did not reach any
        /// water. Direct calls to <see cref="SetIKActive"/> are never blocked.
        /// </summary>
        public bool AreAnimatorRequestsBlocked { get; private set; }

        /// <summary>Same as <see cref="AreAnimatorRequestsBlocked"/>. Kept for 1.0.0 code.</summary>
        [System.Obsolete("Use AreAnimatorRequestsBlocked instead. Will be removed in 1.0.3.")]
        public bool IsActivationBlocked => AreAnimatorRequestsBlocked;

        /// <summary>
        /// Blocks or allows the fishing Animator states turning the IK on. Kept for 1.0.0 code: the fishing session now
        /// handles this on its own, so calling it is no longer needed.
        /// </summary>
        /// <param name="isBlocked">True to ignore the Animator's activation requests, false to accept them.</param>
        [System.Obsolete("The fishing session now blocks and allows the Animator's IK requests on its own. Will be removed in 1.0.3.")]
        public void SetActivationBlocked(bool isBlocked)
        {
            SetAnimatorRequestsBlocked(isBlocked);
        }

        /// <summary>
        /// Blocks or allows the fishing Animator states turning the IK on. Those states keep requesting it while their
        /// animation plays, so a cast that never starts a fishing session blocks them, and the next successful cast
        /// allows them again. Blocking also turns the IK off if it is currently active.
        /// </summary>
        /// <param name="isBlocked">True to ignore the Animator's activation requests, false to accept them.</param>
        internal void SetAnimatorRequestsBlocked(bool isBlocked)
        {
            AreAnimatorRequestsBlocked = isBlocked;
            if (isBlocked)
            {
                SetIKActive(false);
            }
        }

        /// <summary>Applies a request from a fishing Animator state. Activation is ignored while Animator requests are blocked.</summary>
        /// <param name="isActive">True to turn the IK on, false to turn it off.</param>
        internal void RequestIKFromAnimator(bool isActive)
        {
            if (isActive && AreAnimatorRequestsBlocked)
            {
                return;
            }

            SetIKActive(isActive);
        }

        /// <summary>Activates or deactivates the hand IK. Always applies, whatever happened before (for example a missed cast).</summary>
        /// <param name="isActive">True to turn the IK on, false to turn it off.</param>
        public void SetIKActive(bool isActive)
        {
            if (isActive == IsIKActive)
            {
                return;
            }

            if (isActive)
            {
                ActivateIK();
            }
            else
            {
                DeactivateIK();
            }
        }

        private void ActivateIK()
        {
            if (leftHandTarget == null || rightHandTarget == null)
            {
                Debug.LogWarning(LogPrefix + "A hand target is not assigned.", this);
            }

            Animator animator = GetComponentInParent<Animator>();
            if (animator == null)
            {
                animator = transform.root.GetComponentInChildren<Animator>(true);
            }

            if (animator == null)
            {
                Debug.LogWarning(LogPrefix + "No Animator found for the rod owner.", this);
                return;
            }

            // The solver normally sits on the character root, above the Animator's model.
            solver = animator.GetComponentInParent<IKSolver>(true);
            if (solver == null)
            {
                solver = animator.GetComponentInChildren<IKSolver>(true);
            }

            if (solver == null)
            {
                Debug.LogWarning(LogPrefix + "No IKSolver found on the character.", this);
                return;
            }

            solver.Activate(this);
            IsIKActive = true;

            if (loopConfigureMode)
            {
                StopConfigureFreeze();
                configureFreezeRoutine = StartCoroutine(ConfigureFreezeRoutine());
            }
        }

        /// <summary>Key, unique to this scene rod, used by the editor to persist target transforms across Play Mode exit. Empty on prefab assets.</summary>
        public string SaveGuid => saveGuid;

        /// <summary>True when Loop IK configure mode is on (time freezes in the fishing loop pose).</summary>
        public bool IsLoopConfigureModeOn => loopConfigureMode;

        /// <summary>True when Reeling IK configure mode is on (the reel pose is held).</summary>
        public bool IsReelingConfigureModeOn => reelingConfigureMode;

        /// <summary>Shows or hides the marker meshes of the default hand targets.</summary>
        /// <param name="visible">True to show.</param>
        public void SetDefaultTargetMarkersVisible(bool visible)
        {
            SetRendererEnabled(leftHandTarget, visible);
            SetRendererEnabled(rightHandTarget, visible);
        }

        /// <summary>Shows or hides the marker meshes of the reeling hand targets.</summary>
        /// <param name="visible">True to show.</param>
        public void SetReelingTargetMarkersVisible(bool visible)
        {
            SetRendererEnabled(leftHandReelPoseTarget, visible);
            SetRendererEnabled(rightHandHandleTarget, visible);
        }

        /// <summary>Returns the target transforms in the order: right default, right handle, left default, left reel.</summary>
        public Transform[] GetTargetTransforms()
        {
            return new[] { rightHandTarget, rightHandHandleTarget, leftHandTarget, leftHandReelPoseTarget };
        }

        private static void SetRendererEnabled(Transform target, bool isEnabled)
        {
            if (target != null && target.TryGetComponent(out MeshRenderer meshRenderer))
            {
                meshRenderer.enabled = isEnabled;
            }
        }

        /// <summary>True while Loop IK configure mode has the character frozen in the fishing pose.</summary>
        public bool IsConfigureFrozen => configureFreezeRoutine != null;

        /// <summary>True while Reeling IK configure mode holds the reel pose. The session uses it to ignore fish escapes.</summary>
        public bool IsReelPoseHeld => reelPoseHeld;

        private void ReleaseReelPose()
        {
            if (!reelPoseHeld)
            {
                return;
            }

            reelPoseHeld = false;
            reelPoseHeldRods.Remove(this);
            FishingLog.Verbose(LogPrefix + "Reeling pose released.", this);
        }

        private IEnumerator ConfigureFreezeRoutine()
        {
            yield return new WaitForSeconds(FishingLoopFreezeDelay);

            frozenOriginalTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            timeFrozenRods.Add(this);
            FishingLog.Verbose($"{LogPrefix}Frozen on the fishing loop. Adjust the IK targets, then turn off {LoopConfigureModeName} to resume.", this);

            yield return new WaitUntil(() => !loopConfigureMode);

            Time.timeScale = frozenOriginalTimeScale;
            timeFrozenRods.Remove(this);
            configureFreezeRoutine = null;
            FishingLog.Verbose(LogPrefix + "Resumed from the fishing loop.", this);
        }

        private void OnValidate()
        {
            // The two configure modes are exclusive; Loop IK wins.
            if (loopConfigureMode && reelingConfigureMode)
            {
                reelingConfigureMode = false;
            }
        }

        private void StopConfigureFreeze()
        {
            if (configureFreezeRoutine == null)
            {
                return;
            }

            StopCoroutine(configureFreezeRoutine);
            configureFreezeRoutine = null;
            if (timeFrozenRods.Remove(this))
            {
                Time.timeScale = frozenOriginalTimeScale;
            }
        }

        private void DeactivateIK()
        {
            StopConfigureFreeze();
            reelPoseHeld = false;
            reelPoseHeldRods.Remove(this);
            ResetHandPoses();
            if (solver != null)
            {
                solver.Deactivate();
            }

            solver = null;
            IsIKActive = false;
        }

        private void OnDisable()
        {
            SetIKActive(false);
        }

        /// <summary>Switches the left hand between the default target and the reel pose target.</summary>
        /// <param name="pose">Pose to blend to.</param>
        public void SetLeftHandPose(FishingLeftHandPose pose)
        {
            if (pose == FishingLeftHandPose.ReelPose && leftHandReelPoseTarget == null)
            {
                WarnMissingTargetOnce(ref warnedMissingReelPose, "Left hand reel pose target is not assigned.");
                pose = FishingLeftHandPose.Default;
            }

            leftBlendGoal = pose == FishingLeftHandPose.ReelPose ? 1f : 0f;
            if (pose == FishingLeftHandPose.ReelPose && reelingConfigureMode)
            {
                reelPoseHeld = true;
                reelPoseHeldRods.Add(this);
            }

            ApplyInstantBlendIfNeeded();
        }

        /// <summary>Switches the right hand between the default target and the handle target.</summary>
        /// <param name="pose">Pose to blend to.</param>
        public void SetRightHandPose(FishingRightHandPose pose)
        {
            if (pose == FishingRightHandPose.Handle && rightHandHandleTarget == null)
            {
                WarnMissingTargetOnce(ref warnedMissingHandle, "Right hand handle target is not assigned.");
                pose = FishingRightHandPose.Default;
            }

            rightBlendGoal = pose == FishingRightHandPose.Handle ? 1f : 0f;
            ApplyInstantBlendIfNeeded();
        }

        private void ResetHandPoses()
        {
            leftBlendGoal = 0f;
            rightBlendGoal = 0f;
            leftBlend = 0f;
            rightBlend = 0f;
        }

        private void Update()
        {
            if (reelPoseHeld && !reelingConfigureMode)
            {
                ReleaseReelPose();
            }

            float step = targetBlendDuration > 0f ? Time.deltaTime / targetBlendDuration : 1f;
            leftBlend = Mathf.MoveTowards(leftBlend, leftBlendGoal, step);
            rightBlend = Mathf.MoveTowards(rightBlend, rightBlendGoal, step);
        }

        private void ApplyInstantBlendIfNeeded()
        {
            if (targetBlendDuration > 0f)
            {
                return;
            }

            leftBlend = leftBlendGoal;
            rightBlend = rightBlendGoal;
        }

        private void WarnMissingTargetOnce(ref bool alreadyWarned, string message)
        {
            if (alreadyWarned)
            {
                return;
            }

            alreadyWarned = true;
            Debug.LogWarning(LogPrefix + message, this);
        }

        private static Vector3 BlendPosition(Transform defaultTarget, Transform poseTarget, float blend)
        {
            Vector3 defaultPosition = defaultTarget != null ? defaultTarget.position : Vector3.zero;
            if (poseTarget == null || blend <= 0f)
            {
                return defaultPosition;
            }

            return Vector3.Lerp(defaultPosition, poseTarget.position, blend);
        }

        private static Quaternion BlendRotation(Transform defaultTarget, Transform poseTarget, float blend, Vector3 eulerOffset)
        {
            Quaternion defaultRotation = GetHandRotation(defaultTarget, eulerOffset);
            if (poseTarget == null || blend <= 0f)
            {
                return defaultRotation;
            }

            return Quaternion.Slerp(defaultRotation, GetHandRotation(poseTarget, eulerOffset), blend);
        }

        /// <inheritdoc />
        public Vector3 LeftHandPosition
        {
            get
            {
                RecordSolveFrames(LeftDefaultTargetIndex, leftHandTarget, LeftReelTargetIndex, leftHandReelPoseTarget);
                return BlendPosition(leftHandTarget, leftHandReelPoseTarget, leftBlend);
            }
        }

        /// <inheritdoc />
        public Quaternion LeftHandRotation => BlendRotation(leftHandTarget, leftHandReelPoseTarget, leftBlend, leftHandRotationOffset);

        /// <inheritdoc />
        public Vector3 RightHandPosition
        {
            get
            {
                RecordSolveFrames(RightDefaultTargetIndex, rightHandTarget, RightHandleTargetIndex, rightHandHandleTarget);
                return BlendPosition(rightHandTarget, rightHandHandleTarget, rightBlend);
            }
        }

        /// <inheritdoc />
        public Quaternion RightHandRotation => BlendRotation(rightHandTarget, rightHandHandleTarget, rightBlend, rightHandRotationOffset);

        /// <inheritdoc />
        public Vector3 LeftElbowPoleLocal => leftElbowPoleLocal;

        /// <inheritdoc />
        public Vector3 RightElbowPoleLocal => rightElbowPoleLocal;

        /// <inheritdoc />
        public float IKLerpDuration => ikLerpDuration;

        private static Quaternion GetHandRotation(Transform target, Vector3 eulerOffset)
        {
            return target != null ? target.rotation * Quaternion.Euler(eulerOffset) : Quaternion.identity;
        }

        // Records where each target's parent was at the moment the IK solver read the target. The rod can ride on the
        // hand a target drives (the left hand carries it while reeling), so after the solve the rod, and the target with
        // it, has moved: the Scene view then shows the target where the solver never read it. Editor tools use these
        // frames to let the target be edited where the solver reads it.
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void RecordSolveFrames(int defaultIndex, Transform defaultTarget, int poseIndex, Transform poseTarget)
        {
#if UNITY_EDITOR
            RecordSolveFrame(defaultIndex, defaultTarget);
            RecordSolveFrame(poseIndex, poseTarget);
#endif
        }

        // Indices in the GetTargetTransforms order.
        private const int RightDefaultTargetIndex = 0;
        private const int RightHandleTargetIndex = 1;
        private const int LeftDefaultTargetIndex = 2;
        private const int LeftReelTargetIndex = 3;

#if UNITY_EDITOR
        private const int TargetCount = 4;

        private readonly Matrix4x4[] solveParentToWorld = new Matrix4x4[TargetCount];
        private readonly Quaternion[] solveParentRotation = new Quaternion[TargetCount];
        private readonly bool[] hasSolveFrame = new bool[TargetCount];

        private void RecordSolveFrame(int index, Transform target)
        {
            Transform parent = target != null ? target.parent : null;
            hasSolveFrame[index] = target != null;
            solveParentToWorld[index] = parent != null ? parent.localToWorldMatrix : Matrix4x4.identity;
            solveParentRotation[index] = parent != null ? parent.rotation : Quaternion.identity;
        }

        private int GetTargetIndex(Transform target)
        {
            if (target == null)
            {
                return -1;
            }

            return System.Array.IndexOf(GetTargetTransforms(), target);
        }

        /// <summary>
        /// Editor only. Gets the world pose the IK solver reads for the target, which is where the hand is sent. It can
        /// differ from the target's current Transform when the rod rides on the hand the target drives.
        /// </summary>
        /// <param name="target">One of this rod's hand targets.</param>
        /// <param name="worldPosition">Position the solver reads.</param>
        /// <param name="worldRotation">Rotation the solver reads.</param>
        /// <returns>False when the IK is not running or the transform is not one of this rod's targets.</returns>
        public bool TryGetSolvePose(Transform target, out Vector3 worldPosition, out Quaternion worldRotation)
        {
            worldPosition = Vector3.zero;
            worldRotation = Quaternion.identity;
            int index = GetTargetIndex(target);
            if (!IsIKActive || index < 0 || !hasSolveFrame[index])
            {
                return false;
            }

            worldPosition = solveParentToWorld[index].MultiplyPoint3x4(target.localPosition);
            worldRotation = solveParentRotation[index] * target.localRotation;
            return true;
        }

        /// <summary>
        /// Editor only. Converts a world pose, given in the frame the IK solver reads, into the target's local pose, so
        /// that the hand ends up exactly at that world pose.
        /// </summary>
        /// <param name="target">One of this rod's hand targets.</param>
        /// <param name="worldPosition">Wanted world position of the hand target.</param>
        /// <param name="worldRotation">Wanted world rotation of the hand target.</param>
        /// <param name="localPosition">Local position to assign to the target.</param>
        /// <param name="localRotation">Local rotation to assign to the target.</param>
        /// <returns>False when the IK is not running or the transform is not one of this rod's targets.</returns>
        public bool TryGetLocalPoseFromSolvePose(Transform target, Vector3 worldPosition, Quaternion worldRotation, out Vector3 localPosition, out Quaternion localRotation)
        {
            localPosition = Vector3.zero;
            localRotation = Quaternion.identity;
            int index = GetTargetIndex(target);
            if (!IsIKActive || index < 0 || !hasSolveFrame[index])
            {
                return false;
            }

            localPosition = solveParentToWorld[index].inverse.MultiplyPoint3x4(worldPosition);
            localRotation = Quaternion.Inverse(solveParentRotation[index]) * worldRotation;
            return true;
        }
#endif
    }
}
