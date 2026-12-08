using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Fishing rod. Pressing use casts the rod through the <see cref="FishingCaster"/> and logs the water result.
    /// The character controller's item system calls <see cref="NotifyEquipped"/>, the use methods and
    /// <see cref="NotifyDropped"/>, so the rod does not depend on a specific controller.
    /// </summary>
    public class FishingRod : MonoBehaviour
    {
        private const float DefaultCastCooldown = 1f;
        private const string LogPrefix = "[FishingRod]";

        [Tooltip("Minimum seconds between two casts.")]
        [Min(0f)]
        [SerializeField] private float castCooldown = DefaultCastCooldown;

        [Tooltip("Transform where the fishing line starts. Falls back to the rod transform if empty.")]
        [SerializeField] private Transform rodTip;

        [Tooltip("Rod bend component. Resolved from this object or its children if empty.")]
        [SerializeField] private FishingRodBend rodBend;

        private FishingCharacterBridge characterBridge;
        private FishingCaster caster;
        private FishingSession session;
        private float nextCastTime;

        /// <summary>Transform where the fishing line starts. Falls back to the rod transform if no tip is assigned.</summary>
        public Transform RodTip => rodTip != null ? rodTip : transform;

        /// <summary>Rod bend component. Resolved when the rod is equipped.</summary>
        public FishingRodBend RodBend => rodBend;

        /// <summary>True while the rod is held by a character.</summary>
        public bool IsEquipped { get; private set; }

        /// <summary>
        /// Called when a character takes the rod in its hand. Finds the caster, session and bridge of that character.
        /// Calling it again while equipped does nothing.
        /// </summary>
        public void NotifyEquipped()
        {
            if (IsEquipped)
            {
                return;
            }

            IsEquipped = true;
            if (rodBend == null)
            {
                rodBend = GetComponentInChildren<FishingRodBend>(true);
            }

            characterBridge = FishingCharacterBridge.Find(transform);
            if (characterBridge == null)
            {
                Debug.LogWarning($"{LogPrefix} No {nameof(FishingCharacterBridge)} found on the character.", this);
            }
            else
            {
                characterBridge.SetAnimationBool(FishingAnimationParameters.HoldingRodHash, true);
            }

            caster = transform.root.GetComponentInChildren<FishingCaster>(true);
            if (caster == null)
            {
                Debug.LogWarning($"{LogPrefix} No {nameof(FishingCaster)} found on the character.", this);
            }

            session = FishingComponentLookup.Find<FishingSession>(caster);
            if (session == null)
            {
                Debug.LogWarning($"{LogPrefix} No {nameof(FishingSession)} found on the character.", this);
            }

            FishingLog.Verbose($"{LogPrefix} equipped", this);
        }

        /// <summary>Called when the use button is pressed with the rod in hand: casts, or forwards the press to the running session.</summary>
        public void BeginUse()
        {
            // The rod plays its own animations on the Fishing layer, never the character's generic use animation.
            if (characterBridge != null)
            {
                characterBridge.ResetAnimationTrigger(FishingAnimationParameters.UseItemTriggerHash);
            }

            if (session != null && session.IsActive)
            {
                session.HandleMainActionPressed();
                return;
            }

            if (caster == null || Time.time < nextCastTime)
            {
                return;
            }

            nextCastTime = Time.time + castCooldown;

            if (session != null && ArcadeFishingGlobalSettings.CurrentCastMode == FishingCastMode.Aimed)
            {
                BeginAim();
                return;
            }

            if (characterBridge != null)
            {
                characterBridge.SetAnimationTrigger(FishingAnimationParameters.CastTriggerHash);
            }

            if (!caster.TryCastToWater(out Vector3 waterPoint, out GameObject waterObject))
            {
                ReportCastMissed();
                return;
            }

            if (caster.TryGetFishableArea(waterObject, out FishableArea area))
            {
                area.OnWaterDetected(waterPoint);
                if (session != null && !session.TryStartSession(area, waterPoint, RodTip, rodBend))
                {
                    ReportCastMissed();
                }
            }
            else
            {
                FishingLog.Verbose($"{LogPrefix} '{waterObject.name}' has no {nameof(FishableArea)}.", this);
                ReportCastMissed();
            }
        }

        /// <summary>Called when the use button is released: releases an aimed cast.</summary>
        public void EndUse()
        {
            if (session == null || !session.IsAiming)
            {
                return;
            }

            session.ReleaseAim();
        }

        /// <summary>Called when a started use is interrupted instead of released: cancels aiming.</summary>
        public void CancelUse()
        {
            if (session != null)
            {
                session.CancelAim();
            }
        }

        /// <summary>Called after the character dropped the rod. Ends a running session.</summary>
        public void NotifyDropped()
        {
            if (session != null && session.IsActive)
            {
                session.RequestExit();
            }

            if (characterBridge != null)
            {
                characterBridge.SetAnimationBool(FishingAnimationParameters.HoldingRodHash, false);
            }

            IsEquipped = false;
            session = null;
            caster = null;
            characterBridge = null;
        }

        // Aimed cast mode: the cast animation waits for the release.
        private void BeginAim()
        {
            session.TryBeginAim(RodTip, rodBend, false);
        }

        /// <summary>Tells the animator the throw missed the water, so it exits after the throw animation.</summary>
        private void ReportCastMissed()
        {
            // The cast animation enables the hand IK partway through, but no session will ever run to turn it off again.
            // The next session start allows it again.
            FishingRodIK rodIK = transform.root.GetComponentInChildren<FishingRodIK>(true);
            if (rodIK != null)
            {
                rodIK.SetAnimatorRequestsBlocked(true);
            }

            if (characterBridge != null)
            {
                characterBridge.SetAnimationStatus(FishingAnimationStatus.CastMissed);
            }
        }
    }
}
