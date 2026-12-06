using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Reeling mode input and movement. While a fish bites and the Reel input is held, drags the bobber toward the retrieval point.
    /// </summary>
    [ShowForFishingMode(FishingMode.Reeling, FishingMode.TugOfWar, FishingMode.FinChase)]
    public class FishingReeler : MonoBehaviour
    {
        private const string LogPrefix = "[FishingReeler]";
        private const float DefaultReelSpeed = 1.5f;
        private const float DefaultRequiredDistance = 5f;

        [Tooltip("Fishing session of this character. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingSession session;

        [Tooltip("Caster that provides the retrieval point. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingCaster caster;

        [ShowForFishingMode(FishingMode.TugOfWar)]
        [Tooltip("Optional Tug of War component. While it reports the fish as fleeing, the bobber is not dragged. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingTugOfWar tugOfWar;

        [Tooltip("Reel action (Fishing/Reel in the Arcade Fishing Input Actions asset). Hold to reel. Default bindings: R and the gamepad west button (X).")]
        [SerializeField] private InputActionReference reelAction;

        [ShowForFishingMode(FishingMode.Reeling, FishingMode.TugOfWar)]
        [Tooltip("Speed the bobber is dragged toward the shore, in meters per second.")]
        [Min(0f)]
        [SerializeField] private float reelSpeed = DefaultReelSpeed;

        [ShowForFishingMode(FishingMode.Reeling, FishingMode.TugOfWar)]
        [Tooltip("Horizontal distance from the retrieval point, in meters, at which reeling completes and the fish is hooked.")]
        [Min(0f)]
        [SerializeField] private float requiredDistance = DefaultRequiredDistance;

        private bool warnedNoRetrievalPoint;

        /// <summary>Reel action, or null when unassigned. Used to show its button icon.</summary>
        public InputAction ReelAction => reelAction != null ? reelAction.action : null;

        /// <summary>True while the Reel input is held, even if the bobber is not being dragged (for example while a fish flees).</summary>
        public bool IsReelHeld => reelAction != null && reelAction.action != null && reelAction.action.IsPressed();

        /// <summary>True while the bobber is being reeled in.</summary>
        public bool IsReeling { get; private set; }

        /// <summary>True from the big bite until the fish is hooked or escapes (Reeling mode only).</summary>
        public bool IsInReelStance { get; private set; }

        /// <summary>Current reel speed in meters per second.</summary>
        public float ReelSpeed => reelSpeed;

        /// <summary>Horizontal distance from the retrieval point, in meters, at which reeling completes.</summary>
        public float RequiredDistance => requiredDistance;

        /// <summary>Raised when the player starts reeling.</summary>
        public event Action ReelingStarted;

        /// <summary>Raised when reeling stops for any reason.</summary>
        public event Action ReelingStopped;

        /// <summary>Raised when the reel stance begins.</summary>
        public event Action ReelStanceEntered;

        /// <summary>Raised when the reel stance ends.</summary>
        public event Action ReelStanceExited;

        private void Reset()
        {
#if UNITY_EDITOR
            reelAction = FishingInputDefaults.FindDefaultReference(FishingInputDefaults.ReelActionPath);
#endif
        }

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

            if (tugOfWar == null)
            {
                tugOfWar = FishingComponentLookup.Find<FishingTugOfWar>(this);
            }

            if (session == null || caster == null)
            {
                Debug.LogWarning($"{LogPrefix} Missing FishingSession or FishingCaster. Disabling.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            // The action is shared through the asset, so it is enabled here but never disabled by this component.
            FishingInputDefaults.TryEnable(reelAction, nameof(reelAction), this);
        }

        private void OnDisable()
        {
            StopReeling();
            SetStance(false);
        }

        private void Update()
        {
            bool canReel = session.CanReel;
            SetStance(canReel);

            if (!canReel)
            {
                StopReeling();
                warnedNoRetrievalPoint = false;
                return;
            }

            if (!caster.HasRetrievalPoint)
            {
                if (!warnedNoRetrievalPoint)
                {
                    warnedNoRetrievalPoint = true;
                    Debug.LogWarning($"{LogPrefix} No retrieval point available. Reeling skipped.", this);
                }

                StopReeling();
                return;
            }

            FishingBobber bobber = session.Bobber;
            if (bobber == null || !IsReelHeld)
            {
                StopReeling();
                return;
            }

            StartReeling();

            // In Fin Chase the Reel input lifts the catch zone; FishingFinChase moves the bobber and decides the catch.
            if (ArcadeFishingGlobalSettings.CurrentFishingMode == FishingMode.FinChase)
            {
                return;
            }

            Vector3 retrievalPoint = caster.RetrievalPoint;
            bool reachedRequiredDistance = bobber.GetHorizontalDistanceTo(retrievalPoint) <= requiredDistance;

            // Reeling IK configure mode keeps the reel spinning for IK adjustment. The bobber stays where it stopped
            // instead of being dragged onto the shore, and reeling never completes.
            if (session.IsReelPoseHeld && reachedRequiredDistance)
            {
                return;
            }

            // In Tug of War the bobber is not dragged while the fish is fleeing.
            if (tugOfWar == null || !tugOfWar.IsFleeing)
            {
                bobber.MoveHorizontallyTowards(retrievalPoint, reelSpeed * Time.deltaTime);
            }

            if (!session.IsReelPoseHeld && bobber.GetHorizontalDistanceTo(retrievalPoint) <= requiredDistance)
            {
                StopReeling();
                session.NotifyReelingComplete();
            }
        }

        private void StartReeling()
        {
            if (IsReeling)
            {
                return;
            }

            IsReeling = true;
            ReelingStarted?.Invoke();
        }

        private void StopReeling()
        {
            if (!IsReeling)
            {
                return;
            }

            IsReeling = false;
            ReelingStopped?.Invoke();
        }

        private void SetStance(bool inStance)
        {
            if (IsInReelStance == inStance)
            {
                return;
            }

            IsInReelStance = inStance;
            if (inStance)
            {
                ApplyHandPoses(true);
                ReelStanceEntered?.Invoke();
            }
            else
            {
                ApplyHandPoses(false);
                ReelStanceExited?.Invoke();
            }
        }

        private void ApplyHandPoses(bool reelPose)
        {
            FishingRodIK rodIK = transform.root.GetComponentInChildren<FishingRodIK>(true);
            if (rodIK == null)
            {
                return;
            }

            if (reelPose)
            {
                rodIK.SetLeftHandPose(FishingLeftHandPose.ReelPose);
                rodIK.SetRightHandPose(FishingRightHandPose.Handle);
            }
            else
            {
                // Blend back instead of snapping, so the hands follow the rod while it returns to the right hand.
                rodIK.SetLeftHandPose(FishingLeftHandPose.Default);
                rodIK.SetRightHandPose(FishingRightHandPose.Default);
            }
        }
    }
}
