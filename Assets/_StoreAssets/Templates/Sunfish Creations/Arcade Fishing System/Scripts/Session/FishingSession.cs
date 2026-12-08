using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Coordinates one fishing session: bobber on the water, line to the rod tip and retracting.
    /// The caught fish is handed over to a <see cref="FishCatchPresenter"/>. The character is put into and taken out of
    /// its fishing state through a <see cref="FishingCharacterBridge"/>, so the session works with any controller.
    /// </summary>
    public class FishingSession : MonoBehaviour, IFishingBobberTriggerReceiver
    {
        private const string LogPrefix = "[FishingSession]";
        private const float DefaultRetractTimeout = 2f;
        private const float DefaultCastReleaseTimeout = 1.5f;
        private const int CastArcGizmoSegments = 20;
        private const float CastArcGizmoMarkerRadius = 0.1f;

        /// <summary>Phases of a fishing session.</summary>
        public enum SessionPhase
        {
            Idle,
            AimReady,
            Aiming,
            Casting,
            Waiting,
            Biting,
            Pulling,
            Presenting,
            Retracting
        }

        [Tooltip("Bobber prefab spawned once and reused for every cast.")]
        [SerializeField] private FishingBobber bobberPrefab;

        [Tooltip("Line renderer wrapper drawn between the rod tip and the bobber.")]
        [SerializeField] private FishingLine fishingLine;

        [Tooltip("Caster used to detect water. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingCaster caster;

        [Tooltip("Pulls the hooked fish to the hand and presents it. Resolved from this GameObject if empty.")]
        [SerializeField] private FishCatchPresenter catchPresenter;

        [Tooltip("Bridge to the character controller that enters and leaves the fishing state. Resolved from the character root if empty.")]
        [SerializeField] private FishingCharacterBridge characterBridge;

        [Tooltip("Button that backs out of aiming, or reels the bobber back in while waiting for a bite (Circle / B on a gamepad). Optional.")]
        [SerializeField] private InputActionReference cancelCastAction;

        [Header("Cast")]
        [Tooltip("Draws the cast arc (yellow) in the Scene view while a session is active.")]
        [SerializeField] private bool drawCastArcGizmo = true;

        [Tooltip("Safety limit in seconds. The bobber launches anyway if the 'BobberRelease' animation event never fires.")]
        [Min(0f)]
        [SerializeField] private float castReleaseTimeout = DefaultCastReleaseTimeout;

        [Header("Retract")]
        [Tooltip("Safety limit in seconds. The bobber retracts anyway if the 'BobberRetract' animation event never fires.")]
        [Min(0f)]
        [SerializeField] private float retractTimeout = DefaultRetractTimeout;

        private FishingBobber bobber;
        private bool bobberReleaseTriggered;
        private bool bobberRetractTriggered;
        private Transform characterRoot;
        private FishingRodIK currentRodIK;
        private Transform currentRodTip;
        private FishableArea currentArea;
        private Coroutine castRoutine;
        private Coroutine retractRoutine;
        private Vector3 castWaterPoint;
        private Vector3? castArcStart;
        private FishingRodBend currentRodBend;
        private FishingCastAim castAim;
        private bool isAimFacingApplied;
        private bool returnsToAimReadyOnInvalidRelease;

        /// <summary>True while the character is in its fishing state.</summary>
        public bool IsActive { get; private set; }

        /// <summary>Cancel Cast action, or null when unassigned. Used to show its button icon.</summary>
        public InputAction CancelCastAction => cancelCastAction != null ? cancelCastAction.action : null;

        /// <summary>True while the player aims a cast: waiting for the Use hold or charging.</summary>
        public bool IsAiming => Phase == SessionPhase.AimReady || Phase == SessionPhase.Aiming;

        /// <summary>True while the player can reel: a reel-driven mode (Reeling, Tug of War or Fin Chase) and a fish is biting.</summary>
        public bool CanReel => ArcadeFishingGlobalSettings.UsesReelInput && Phase == SessionPhase.Biting;

        /// <summary>
        /// True while the rod's Reeling IK configure mode holds the reel pose. Reeling then never completes, so the
        /// reel input keeps working for IK adjustment even when the bobber is already at the shore.
        /// </summary>
        public bool IsReelPoseHeld => currentRodIK != null && currentRodIK.IsReelPoseHeld;

        /// <summary>Bobber currently used by the session. Null before the first cast.</summary>
        public FishingBobber Bobber => bobber;

        /// <summary>Bobber prefab spawned once and reused for every cast.</summary>
        public FishingBobber BobberPrefab => bobberPrefab;

        /// <summary>Rod bend component of the rod in use. Null when no rod is held.</summary>
        public FishingRodBend RodBend => currentRodBend;

        /// <summary>Presenter that handles the caught fish.</summary>
        public FishCatchPresenter CatchPresenter => catchPresenter;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!drawCastArcGizmo || bobberPrefab == null || currentRodTip == null)
            {
                return;
            }

            // Before the cast starts the water point is still the previous cast's (or the world origin on the first one).
            if (Phase == SessionPhase.Idle || Phase == SessionPhase.AimReady || Phase == SessionPhase.Aiming)
            {
                return;
            }

            Vector3 start = castArcStart ?? currentRodTip.position;
            Gizmos.color = Color.yellow;
            Vector3 previous = start;
            for (int i = 1; i <= CastArcGizmoSegments; i++)
            {
                Vector3 point = FishingBobber.EvaluateCastArc(start, castWaterPoint, i / (float)CastArcGizmoSegments, bobberPrefab.CastArcHeight);
                Gizmos.DrawLine(previous, point);
                previous = point;
            }

            Gizmos.DrawWireSphere(castWaterPoint, CastArcGizmoMarkerRadius);
        }
#endif

        /// <summary>Current phase of the session.</summary>
        public SessionPhase Phase
        {
            get => phase;
            private set
            {
                SessionPhase previousPhase = phase;
                phase = value;
                if (previousPhase == SessionPhase.Biting && value != SessionPhase.Biting)
                {
                    StrikeWindowClosed?.Invoke();
                }
            }
        }

        private SessionPhase phase = SessionPhase.Idle;

        /// <summary>Raised when a fish bites and the strike window opens. Passes the area that owns the window.</summary>
        public event Action<FishableArea> StrikeWindowOpened;

        /// <summary>Raised on every exit from the Biting phase: hook, escape, retract, cancel or exit.</summary>
        public event Action StrikeWindowClosed;

        /// <summary>
        /// True while a use press must not reach the rod, for example during the cast or the retract.
        /// Aiming (the charge) stays open so the Use release reaches the rod.
        /// </summary>
        public bool BlocksRodUse => Phase == SessionPhase.AimReady || Phase == SessionPhase.Casting || Phase == SessionPhase.Retracting
            || Phase == SessionPhase.Pulling || (Phase == SessionPhase.Presenting && !WaitsForContinueInput);

        private bool WaitsForContinueInput => catchPresenter != null && catchPresenter.WaitsForContinueInput;

        /// <summary>Raised when the caught fish is shown in the hand. Forwarded from the <see cref="FishCatchPresenter"/>.</summary>
        public event Action<CaughtFish> FishPresented;

        /// <summary>Raised when the presentation of the caught fish is over (the player continued or the time ran out), or the session exits while presenting. Forwarded from the <see cref="FishCatchPresenter"/>.</summary>
        public event Action FishPresentationEnded;

        private void Reset()
        {
#if UNITY_EDITOR
            cancelCastAction = FishingInputDefaults.FindDefaultReference(FishingInputDefaults.CancelCastActionPath);
#endif
        }

        private void OnEnable()
        {
            if (catchPresenter != null)
            {
                catchPresenter.FishPresented += OnFishPresented;
                catchPresenter.FishPresentationEnded += OnFishPresentationEnded;
            }

            // Optional, and shared through the asset: enabled here but never disabled by this component.
            if (cancelCastAction != null && cancelCastAction.action != null)
            {
                cancelCastAction.action.Enable();
                cancelCastAction.action.performed += OnCancelCastPerformed;
            }
        }

        private void OnDisable()
        {
            if (catchPresenter != null)
            {
                catchPresenter.FishPresented -= OnFishPresented;
                catchPresenter.FishPresentationEnded -= OnFishPresentationEnded;
            }

            if (cancelCastAction != null && cancelCastAction.action != null)
            {
                cancelCastAction.action.performed -= OnCancelCastPerformed;
            }

            // Also runs before OnDestroy, so the area never keeps callbacks to a disabled or destroyed session.
            ReleaseArea();
        }

        private void Awake()
        {
            characterRoot = transform.root;
            // Fast play mode entry can keep this from a previous run.
            IsActive = false;
            if (characterBridge == null)
            {
                characterBridge = FishingCharacterBridge.Find(transform);
            }

            if (caster == null)
            {
                caster = FishingComponentLookup.Find<FishingCaster>(this);
            }

            if (catchPresenter == null)
            {
                catchPresenter = FishingComponentLookup.Find<FishCatchPresenter>(this);
            }

            castAim = FishingComponentLookup.Find<FishingCastAim>(this);
        }

        private void Start()
        {
            // Created at scene start, so instancing the bobber and setting up its effects never stalls the first cast.
            EnsureBobber();
        }

        // Creates the hidden bobber instance once. Cast() activates it.
        private void EnsureBobber()
        {
            if (bobber != null || bobberPrefab == null)
            {
                return;
            }

            bobber = Instantiate(bobberPrefab);
            bobber.name = bobberPrefab.name;
            bobber.gameObject.SetActive(false);
        }

        /// <summary>Finds the rod hand IK: on the character (the held rod is parented to it) or else on the rod itself.</summary>
        private FishingRodIK FindRodIK(FishingRodBend rodBend)
        {
            FishingRodIK rodIK = characterRoot.GetComponentInChildren<FishingRodIK>(true);
            if (rodIK == null && rodBend != null)
            {
                rodIK = rodBend.transform.root.GetComponentInChildren<FishingRodIK>(true);
            }

            return rodIK;
        }

        /// <summary>
        /// Forces the rod hand IK off and blocks it until the next session starts. Fishing animator states can still be
        /// playing after the session ends (for example an aimed cast released away from water) and would turn it on again.
        /// </summary>
        private void DeactivateRodIK()
        {
            if (currentRodIK != null)
            {
                currentRodIK.SetAnimatorRequestsBlocked(true);
            }
        }

        private void OnDestroy()
        {
            DeactivateRodIK();
            if (characterBridge != null)
            {
                characterBridge.SetBodyLocked(false);
            }

            if (bobber != null)
            {
                Destroy(bobber.gameObject);
            }
        }

        /// <summary>Enters the session, places the bobber on the water and shows the line.</summary>
        /// <param name="area">Fishable area that was hit.</param>
        /// <param name="waterPoint">World point on the water surface.</param>
        /// <param name="rodTip">Rod tip the line starts from.</param>
        /// <param name="rodBend">Optional rod bend component driven during the session.</param>
        /// <returns>True if the session started.</returns>
        public bool TryStartSession(FishableArea area, Vector3 waterPoint, Transform rodTip, FishingRodBend rodBend = null)
        {
            if (!HasRequiredReferences() || !TryBeginFishing())
            {
                return false;
            }

            SetRod(rodTip, rodBend);
            BeginCast(area, waterPoint);
            return true;
        }

        /// <summary>
        /// Aimed cast mode: enters the session in place and lets the player aim. The character cannot walk, and its body
        /// turns with the camera. Releasing a charge with <see cref="ReleaseAim"/> casts to the previewed point.
        /// </summary>
        /// <param name="rodTip">Rod tip the line and the preview arc start from.</param>
        /// <param name="rodBend">Optional rod bend component driven during the session.</param>
        /// <param name="waitForHold">True to wait in <see cref="SessionPhase.AimReady"/> until <see cref="BeginCharge"/> (Spawned Rod: the rod is out before Use is held), false to start charging right away (Equipped Rod: Use is already held).</param>
        /// <returns>True if aiming started.</returns>
        public bool TryBeginAim(Transform rodTip, FishingRodBend rodBend, bool waitForHold)
        {
            if (!HasRequiredReferences())
            {
                return false;
            }

            if (castAim == null)
            {
                Debug.LogWarning($"{LogPrefix} Aimed cast mode needs a {nameof(FishingCastAim)} component next to the session.", this);
                return false;
            }

            if (!TryBeginFishing())
            {
                return false;
            }

            SetRod(rodTip, rodBend);
            returnsToAimReadyOnInvalidRelease = waitForHold;
            ApplyAimFacing();
            if (waitForHold)
            {
                Phase = SessionPhase.AimReady;
            }
            else
            {
                StartCharging();
            }

            return true;
        }

        /// <summary>Starts charging the cast when the session waits for the Use hold. Ignored in any other phase.</summary>
        public void BeginCharge()
        {
            if (Phase == SessionPhase.AimReady)
            {
                StartCharging();
            }
        }

        /// <summary>
        /// Casts to the previewed point when the charge is released on fishable water. Otherwise nothing is cast: the session
        /// goes back to waiting for the hold when it was started with one, or ends.
        /// </summary>
        public void ReleaseAim()
        {
            if (Phase != SessionPhase.Aiming)
            {
                return;
            }

            bool hasValidTarget = castAim.HasValidTarget;
            FishingCastAimResult target = castAim.CurrentTarget;
            castAim.StopAiming();

            if (!hasValidTarget)
            {
                FishingLog.Verbose($"{LogPrefix} The aimed cast was released away from fishable water.", this);
                if (returnsToAimReadyOnInvalidRelease)
                {
                    Phase = SessionPhase.AimReady;
                    characterBridge.SetLocomotionAnimation();
                }
                else
                {
                    RequestExit();
                }

                return;
            }

            if (caster != null)
            {
                caster.CommitAimedCast(target.LandingPoint);
            }

            target.Area.OnWaterDetected(target.LandingPoint);
            characterBridge.SetAnimationTrigger(FishingAnimationParameters.CastTriggerHash);
            BeginCast(target.Area, target.LandingPoint);
        }

        /// <summary>Stops aiming without casting and ends the session. Ignored once the cast has started.</summary>
        public void CancelAim()
        {
            if (IsAiming)
            {
                RequestExit();
            }
        }

        /// <summary>
        /// True when the Cancel Cast action has a binding on <paramref name="device"/>, so that device has its own button
        /// for backing out of a cast and other buttons don't need to double as one.
        /// </summary>
        /// <param name="device">Device the player is using, for example the one that sent a button press.</param>
        public bool HasCancelCastButton(InputDevice device)
        {
            if (device == null || cancelCastAction == null || cancelCastAction.action == null)
            {
                return false;
            }

            foreach (InputControl control in cancelCastAction.action.controls)
            {
                if (control.device == device)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnCancelCastPerformed(InputAction.CallbackContext context)
        {
            if (!IsActive)
            {
                return;
            }

            if (IsAiming)
            {
                CancelAim();
                return;
            }

            TryRetractBobber();
        }

        private void Update()
        {
            if (IsActive && Phase == SessionPhase.Aiming)
            {
                castAim.Tick(currentRodTip, bobberPrefab.CastArcHeight);
                characterBridge.SetAnimationFloat(FishingAnimationParameters.CastChargeHash, castAim.WindUp01);
            }
        }

        private bool HasRequiredReferences()
        {
            if (characterBridge == null || bobberPrefab == null || fishingLine == null || catchPresenter == null)
            {
                Debug.LogWarning($"{LogPrefix} Missing character bridge, bobber prefab, fishing line or catch presenter reference.", this);
                return false;
            }

            return true;
        }

        // Starting again while already fishing (for example a cast after aiming) keeps the running session.
        private bool TryBeginFishing()
        {
            if (IsActive)
            {
                return true;
            }

            if (!characterBridge.TryBeginFishing(this))
            {
                return false;
            }

            IsActive = true;
            // The body is locked once the cast starts (BeginCast): while aiming it must stay dynamic to turn with the camera.
            characterBridge.EquippedItemDropped += OnEquippedItemDropped;
            return true;
        }

        /// <summary>Asks the character bridge to end the session. Does nothing if the session is not active.</summary>
        public void RequestExit()
        {
            if (IsActive)
            {
                characterBridge.EndFishing(this);
            }
        }

        private void SetRod(Transform rodTip, FishingRodBend rodBend)
        {
            currentRodTip = rodTip;
            currentRodBend = rodBend;
            currentRodIK = FindRodIK(rodBend);

            // A previous session exit or missed cast blocked the hand IK; the fishing animator states turn it on again.
            if (currentRodIK != null)
            {
                currentRodIK.SetAnimatorRequestsBlocked(false);
            }
        }

        private void StartCharging()
        {
            Phase = SessionPhase.Aiming;
            castAim.BeginCharge();
            characterBridge.SetAnimationFloat(FishingAnimationParameters.CastChargeHash, 0f);
            characterBridge.SetFishingAnimation(FishingAnimationStatus.Charging);
        }

        // From here the character stays in place: the body is locked and no longer turns with the camera.
        private void BeginCast(FishableArea area, Vector3 waterPoint)
        {
            RestoreFacingMode();
            characterBridge.SetBodyLocked(true);
            currentArea = area;
            castArcStart = null;
            castWaterPoint = waterPoint;
            EnsureBobber();
            Phase = SessionPhase.Casting;
            characterBridge.SetFishingAnimation(FishingAnimationStatus.Active);
            castRoutine = StartCoroutine(CastRoutine(waterPoint, currentRodTip));
        }

        // The fishing state keeps the character in place, while the bridge turns the body toward the camera.
        private void ApplyAimFacing()
        {
            if (isAimFacingApplied)
            {
                return;
            }

            characterBridge.SetAimFacing(true);
            isAimFacingApplied = true;
        }

        // Gives the facing back to the character controller.
        private void RestoreFacingMode()
        {
            if (!isAimFacingApplied)
            {
                return;
            }

            characterBridge.SetAimFacing(false);
            isAimFacingApplied = false;
        }

        private IEnumerator CastRoutine(Vector3 waterPoint, Transform rodTip)
        {
            bobberReleaseTriggered = false;
            float waited = 0f;
            while (!bobberReleaseTriggered && waited < castReleaseTimeout)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (!bobberReleaseTriggered)
            {
                Debug.LogWarning($"{LogPrefix} No Bobber Trigger Behaviour (Release) fired; casting after {castReleaseTimeout}s.", this);
            }

            fishingLine.SetEndpoints(rodTip, bobber.LineEnd);
            fishingLine.SetVisible(true);
            castArcStart = rodTip.position;
            bobber.Cast(rodTip, waterPoint, characterRoot, () => OnBobberLanded(waterPoint));
            castRoutine = null;
        }

        private void OnBobberLanded(Vector3 waterPoint)
        {
            if (Phase != SessionPhase.Casting || currentArea == null)
            {
                return;
            }

            Phase = SessionPhase.Waiting;
            currentArea.FishNibbled += OnFishNibbled;
            currentArea.FishBit += OnFishBit;
            currentArea.FishEscaped += OnFishEscaped;
            currentArea.StartFishing(bobber);

            FishingLog.Verbose($"{LogPrefix} Bobber landed at {waterPoint}.", this);
        }

        /// <summary>Handles the main action button while the session is active.</summary>
        public void HandleMainActionPressed()
        {
            // The use press already fired the generic use trigger, which would play the base layer's use animation.
            characterBridge.ResetAnimationTrigger(FishingAnimationParameters.UseItemTriggerHash);

            if (Phase == SessionPhase.Presenting)
            {
                catchPresenter.RequestContinue();
                return;
            }

            if (bobber == null)
            {
                return;
            }

            if (Phase == SessionPhase.Biting)
            {
                // In Reeling mode the use press does not hook the fish; reeling completion does.
                if (ArcadeFishingGlobalSettings.CurrentFishingMode == FishingMode.Simple)
                {
                    HookFish();
                }

                return;
            }

            TryRetractBobber();
        }

        // Reels the bobber back in while it waits on the water for a bite. Returns false in any other phase.
        private bool TryRetractBobber()
        {
            if (bobber == null || Phase != SessionPhase.Waiting)
            {
                return false;
            }

            Phase = SessionPhase.Retracting;
            ReleaseArea();
            retractRoutine = StartCoroutine(RetractRoutine());
            return true;
        }

        /// <summary>Called by the reeler when the bobber reached the required distance. Hooks the fish if reeling is still possible.</summary>
        public void NotifyReelingComplete()
        {
            if (!CanReel || bobber == null)
            {
                return;
            }

            // Reeling IK configure mode keeps the character reeling for IK adjustment, so the fish is not hooked.
            if (IsReelPoseHeld)
            {
                return;
            }

            HookFish();
        }

        private void HookFish()
        {
            if (currentArea == null || !currentArea.TryHookFish(out FishData fish, out SwimmingFish hookedFish))
            {
                return;
            }

            FishingLog.Verbose($"{LogPrefix} Hooked: {fish.fishName}", this);
            ReleaseArea();
            bobber.ResetToIdle();
            // A hooked swimming fish is already in the water and becomes the catch; otherwise the fish prefab is spawned.
            bool hasCatch = hookedFish != null
                ? catchPresenter.TryTakeCatch(hookedFish, castWaterPoint.y)
                : catchPresenter.TrySpawnCatch(fish, bobber.transform.position, castWaterPoint.y);
            if (!hasCatch)
            {
                Debug.LogError($"{LogPrefix} The catch could not be spawned. Ending the session.", this);
                RetractAndExit();
                return;
            }

            // Pulling is set first: the presenter can call back right away when there is no pull start delay.
            Phase = SessionPhase.Pulling;
            if (!catchPresenter.TryBeginPresentation(OnPullStarted, OnCatchPresented, RequestExit))
            {
                RetractAndExit();
                return;
            }

            if (currentRodBend != null)
            {
                currentRodBend.PlayPullBackBend();
            }
        }

        private void RetractAndExit()
        {
            Phase = SessionPhase.Retracting;
            BeginBobberRetract(RequestExit);
        }

        private void OnPullStarted()
        {
            BeginBobberRetract(OnBobberRetractedDuringPull);
        }

        private void OnCatchPresented()
        {
            Phase = SessionPhase.Presenting;
        }

        private void OnFishPresented(CaughtFish fish)
        {
            FishPresented?.Invoke(fish);
        }

        private void OnFishPresentationEnded()
        {
            FishPresentationEnded?.Invoke();
        }

        /// <inheritdoc />
        public void OnBobberTriggered(FishingBobberTriggerType triggerType)
        {
            if (triggerType == FishingBobberTriggerType.Release)
            {
                bobberReleaseTriggered = true;
            }
            else
            {
                bobberRetractTriggered = true;
            }
        }

        private IEnumerator RetractRoutine(int animationStatus = FishingAnimationStatus.Retracting)
        {
            bobberRetractTriggered = false;
            characterBridge.SetAnimationStatus(animationStatus);

            float waited = 0f;
            while (!bobberRetractTriggered && waited < retractTimeout)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (!bobberRetractTriggered)
            {
                Debug.LogWarning($"{LogPrefix} No Bobber Trigger Behaviour (Retract) fired; retracting after {retractTimeout}s.", this);
            }

            retractRoutine = null;
            BeginBobberRetract(RequestExit);
        }

        /// <summary>Starts the bobber flying back to the rod tip and begins fading the line at the same time.</summary>
        private void BeginBobberRetract(Action onFinished)
        {
            if (fishingLine != null)
            {
                fishingLine.FadeOut();
            }

            bobber.Retract(currentRodTip, onFinished);
        }

        private void OnBobberRetractedDuringPull()
        {
            if (fishingLine != null)
            {
                fishingLine.FadeOut();
            }
        }

        /// <summary>
        /// Called by the <see cref="FishingCharacterBridge"/> when the character leaves its fishing state, whether the
        /// session asked for it or the controller ended it. Cleans up the bobber, line, rod and animation.
        /// </summary>
        public void NotifyFishingEnded()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            if (catchPresenter != null)
            {
                catchPresenter.Cancel();
            }

            if (castRoutine != null)
            {
                StopCoroutine(castRoutine);
                castRoutine = null;
            }

            if (retractRoutine != null)
            {
                StopCoroutine(retractRoutine);
                retractRoutine = null;
            }

            ReleaseArea();
            if (castAim != null)
            {
                castAim.StopAiming();
            }

            // A charge left on the animator would make the next plain cast start from the wind-up pose.
            if (characterBridge != null)
            {
                characterBridge.SetAnimationFloat(FishingAnimationParameters.CastChargeHash, 0f);
            }

            RestoreFacingMode();
            characterBridge.SetLocomotionAnimation();
            characterBridge.EquippedItemDropped -= OnEquippedItemDropped;

            if (bobber != null)
            {
                bobber.Hide();
            }

            if (fishingLine != null)
            {
                fishingLine.FadeOut();
            }

            DeactivateRodIK();
            currentRodIK = null;
            currentRodTip = null;
            if (currentRodBend != null)
            {
                currentRodBend.ResetToNeutral();
                currentRodBend = null;
            }
            Phase = SessionPhase.Idle;
            characterBridge.SetBodyLocked(false);
        }

        private void OnFishNibbled(FishData fish)
        {
            if (bobber != null && Phase == SessionPhase.Waiting)
            {
                bobber.PlayNibble();
            }
        }

        private void OnFishBit(FishData fish)
        {
            if (bobber == null || Phase != SessionPhase.Waiting)
            {
                return;
            }

            Phase = SessionPhase.Biting;
            StrikeWindowOpened?.Invoke(currentArea);
            if (ArcadeFishingGlobalSettings.UsesReelInput)
            {
                characterBridge.SetAnimationStatus(FishingAnimationStatus.Reeling);
            }

            bobber.PlayBite();
            if (currentRodBend != null)
            {
                currentRodBend.PlayHardBiteBend();
            }
            FishingLog.Verbose($"{LogPrefix} Fish bit! Press the main action now.", this);
        }

        private void OnFishEscaped()
        {
            if (bobber == null || (Phase != SessionPhase.Biting && Phase != SessionPhase.Waiting))
            {
                return;
            }

            // Reeling IK configure mode keeps the character in the reel pose for IK adjustment.
            if (IsReelPoseHeld)
            {
                FishingLog.Verbose($"{LogPrefix} Fish escape ignored while Reeling IK configure mode is on.", this);
                return;
            }

            // The strike window ran out: leave the fishing state by retracting the bobber and exiting.
            FishingLog.Verbose($"{LogPrefix} The fish got away. Leaving the fishing state.", this);
            Phase = SessionPhase.Retracting;
            ReleaseArea();
            retractRoutine = StartCoroutine(RetractRoutine());
        }

        private void ReleaseArea()
        {
            if (currentArea == null)
            {
                return;
            }

            currentArea.FishNibbled -= OnFishNibbled;
            currentArea.FishBit -= OnFishBit;
            currentArea.FishEscaped -= OnFishEscaped;
            currentArea.StopFishing();
            currentArea = null;
        }

        private void OnEquippedItemDropped()
        {
            RequestExit();
        }
    }
}
