using System;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Tug of War mode. While a fish bites, it alternates between Tired (the player reels freely) and Struggle
    /// (the fish runs away along a pull direction; steering against it slows the run).
    /// </summary>
    [ShowForFishingMode(FishingMode.TugOfWar)]
    public class FishingTugOfWar : MonoBehaviour
    {
        private const string LogPrefix = "[FishingTugOfWar]";
        private const float ForwardAngleDegrees = 90f;
        private const float MinDirectionChangeDegrees = 5f;
        private const float OppositionDeadZone = 0.4f;
        private const float MaxResistance = 0.8f;
        private const float ResistanceSlowFactor = 0.9f;
        private const float ReelingFleeSpeedFactor = 0.05f;
        private const float InputDeadZoneSqr = 0.0001f;
        private const float ReelingWindowSpeedMultiplier = 4f;

        /// <summary>Stages of the fish fight.</summary>
        public enum Phase
        {
            Idle,
            Tired,
            Struggle
        }

        [Tooltip("Fishing session of this character. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingSession session;

        [Tooltip("Caster that provides the retrieval point. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingCaster caster;

        [Tooltip("Reeler whose Reel input is read. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingReeler reeler;

        [Tooltip("Bridge that provides the Move input of the character. Resolved from the character root if empty.")]
        [SerializeField] private FishingCharacterBridge characterBridge;

        [Tooltip("Camera that defines what 'forward' means for the move input. Camera.main is used if empty.")]
        [SerializeField] private Transform cameraTransform;

        private FishData currentFish;
        private FishableArea currentArea;
        private SwimmingFish fightingFish;
        private float phaseTimer;
        private float elapsed;
        private Vector3 pullDirection;
        private bool hasPullDirection;

        /// <summary>Current stage of the fight.</summary>
        public Phase CurrentPhase { get; private set; } = Phase.Idle;

        /// <summary>True while the fish is running away (Struggle stage).</summary>
        public bool IsFleeing => CurrentPhase == Phase.Struggle;

        /// <summary>Current resistance (0 to 0.8) produced by steering against the pull.</summary>
        public float Resistance { get; private set; }

        /// <summary>World-space horizontal direction the fish pulls in. Zero outside Struggle.</summary>
        public Vector3 PullDirection => IsFleeing ? pullDirection : Vector3.zero;

        /// <summary>Raised when the stage changes.</summary>
        public event Action<Phase> PhaseChanged;

        /// <summary>Raised every frame the fish flees.</summary>
        public event Action FleeUpdated;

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

            if (reeler == null)
            {
                reeler = FishingComponentLookup.Find<FishingReeler>(this);
            }

            if (characterBridge == null)
            {
                characterBridge = FishingCharacterBridge.Find(transform);
            }

            if (session == null || caster == null)
            {
                Debug.LogWarning($"{LogPrefix} Missing FishingSession or FishingCaster. Disabling.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            session.StrikeWindowOpened += OnStrikeWindowOpened;
            session.StrikeWindowClosed += OnStrikeWindowClosed;
        }

        private void OnDisable()
        {
            session.StrikeWindowOpened -= OnStrikeWindowOpened;
            session.StrikeWindowClosed -= OnStrikeWindowClosed;
            ResetState();
        }

        private void Update()
        {
            if (CurrentPhase == Phase.Idle)
            {
                return;
            }

            phaseTimer -= Time.deltaTime;
            if (CurrentPhase == Phase.Tired)
            {
                if (phaseTimer <= 0f)
                {
                    BeginStruggle();
                }

                return;
            }

            UpdateStruggle();
            if (CurrentPhase == Phase.Struggle && phaseTimer <= 0f)
            {
                BeginTired();
            }
        }

        private void OnStrikeWindowOpened(FishableArea area)
        {
            if (ArcadeFishingGlobalSettings.CurrentFishingMode != FishingMode.TugOfWar || area == null || area.CurrentFish == null)
            {
                return;
            }

            currentFish = area.CurrentFish;
            currentArea = area;
            hasPullDirection = false;

            // A swimming fish on the hook turns and swims fast for the whole fight.
            fightingFish = area.ClaimedFish;
            if (fightingFish != null)
            {
                fightingFish.BeginFight();
            }

            BeginTired();
        }

        private void OnStrikeWindowClosed()
        {
            ResetState();
        }

        private void BeginTired()
        {
            phaseTimer = currentFish.RollTiredDuration();
            Resistance = 0f;
            if (CurrentPhase == Phase.Struggle && session.Bobber != null)
            {
                session.Bobber.StopFleeWake();
            }

            if (CurrentPhase == Phase.Struggle && session.RodBend != null)
            {
                session.RodBend.ReturnToNeutral();
            }

            if (currentArea != null)
            {
                currentArea.BiteWindowSpeedMultiplier = 1f;
            }

            if (fightingFish != null)
            {
                fightingFish.EndStruggle();
            }

            SetPhase(Phase.Tired);
        }

        private void BeginStruggle()
        {
            phaseTimer = currentFish.RollStruggleDuration();
            elapsed = 0f;
            ChoosePullDirection();
            SetPhase(Phase.Struggle);
            if (session.RodBend != null)
            {
                session.RodBend.PlayHardBiteBend();
            }
            if (session.Bobber != null)
            {
                session.Bobber.PlayFleeWake(pullDirection);
            }

            // A swimming fish on the hook faces the pull direction while it struggles.
            if (fightingFish != null)
            {
                fightingFish.BeginStruggle(pullDirection);
            }
        }

        private void EndFishFight()
        {
            if (fightingFish != null)
            {
                fightingFish.EndFight();
            }

            fightingFish = null;
        }

        private void ChoosePullDirection()
        {
            float angleFromForward = currentFish.RollFleeAngle() - ForwardAngleDegrees;
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 candidate = Quaternion.AngleAxis(angleFromForward, Vector3.up) * forward;

            // Small direction changes are ignored so the fish does not jitter between nearly identical headings.
            if (hasPullDirection && Vector3.Angle(pullDirection, candidate) <= MinDirectionChangeDegrees)
            {
                return;
            }

            pullDirection = candidate;
            hasPullDirection = true;
        }

        private void UpdateStruggle()
        {
            FishingBobber bobber = session.Bobber;
            if (bobber == null || !caster.HasRetrievalPoint)
            {
                return;
            }

            Resistance = ComputeResistance();
            elapsed += Time.deltaTime * (1f - Resistance * ResistanceSlowFactor);

            float stepDistance = currentFish.fleeSpeed * Time.deltaTime * (1f - Resistance * ResistanceSlowFactor);
            bool reelHeld = reeler != null && reeler.IsReelHeld;
            if (currentArea != null)
            {
                currentArea.BiteWindowSpeedMultiplier = reelHeld ? ReelingWindowSpeedMultiplier : 1f;
            }
            Vector3 position = bobber.transform.position;
            if (reelHeld)
            {
                bobber.MoveHorizontallyTowards(caster.RetrievalPoint, stepDistance * ReelingFleeSpeedFactor);
            }
            else
            {
                bobber.MoveHorizontallyTowards(position + pullDirection, stepDistance);
            }

            FleeUpdated?.Invoke();
        }

        private float ComputeResistance()
        {
            Vector2 move = characterBridge != null ? characterBridge.MoveInput : Vector2.zero;
            if (move.sqrMagnitude < InputDeadZoneSqr)
            {
                return 0f;
            }

            Transform reference = cameraTransform;
            if (reference == null && Camera.main != null)
            {
                reference = Camera.main.transform;
            }

            Vector3 right = reference != null ? reference.right : Vector3.right;
            Vector3 forward = reference != null ? reference.forward : Vector3.forward;
            right = Vector3.ProjectOnPlane(right, Vector3.up).normalized;
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            Vector3 inputDirection = (right * move.x + forward * move.y).normalized;

            float opposition = Mathf.Clamp01(Vector3.Dot(inputDirection, -pullDirection));
            if (opposition < OppositionDeadZone)
            {
                return 0f;
            }

            return Mathf.Min(opposition, MaxResistance);
        }

        private void ResetState()
        {
            if (CurrentPhase == Phase.Struggle && session != null && session.Bobber != null)
            {
                session.Bobber.StopFleeWake(true);
            }

            EndFishFight();
            currentFish = null;
            hasPullDirection = false;
            Resistance = 0f;
            elapsed = 0f;
            SetPhase(Phase.Idle);
        }

        private void SetPhase(Phase newPhase)
        {
            if (CurrentPhase == newPhase)
            {
                return;
            }

            CurrentPhase = newPhase;
            PhaseChanged?.Invoke(newPhase);
        }
    }
}
