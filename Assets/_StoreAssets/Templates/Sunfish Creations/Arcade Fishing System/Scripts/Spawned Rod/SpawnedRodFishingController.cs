using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Player-side component for the Spawned Rod fishing mode. Lives on a child of the character (e.g. Fishing Components), never on the root. Tracks the active <see cref="FishingTriggerArea"/>
    /// and shows the fish prompt. The start mode comes from <see cref="ArcadeFishingGlobalSettings"/>; with EquippedRod only the tutorial on rod pickup is used.
    /// </summary>
    public class SpawnedRodFishingController : MonoBehaviour
    {
        private const string LogPrefix = "[SpawnedRodFishingController]";
        private const string DefaultPromptLabel = "Fish";
        private const float DefaultPromptReshowDelay = 0.2f;
        private const float MovingSpeedThreshold = 0.1f;
        private const float StickInputThreshold = 0.3f;

        [ShowForStartMode(FishingStartMode.SpawnedRod)]
        [Tooltip("Rod prefab spawned in the hand when fishing starts. It needs a FishingRod component with its tip assigned.")]
        [SerializeField] private FishingRod rodPrefab;

        [Tooltip("Bridge to the character controller: input, movement, facing and holding the rod. Resolved from the character root if empty.")]
        [SerializeField] private FishingCharacterBridge characterBridge;

        [Tooltip("Fishing session of this character. Resolved from this GameObject, then the character root, if empty.")]
        [SerializeField] private FishingSession session;

        [ShowForStartMode(FishingStartMode.SpawnedRod)]
        [Tooltip("Caster used to find the water point. Resolved from this GameObject, then the character root, if empty.")]
        [SerializeField] private FishingCaster caster;

        [ShowForStartMode(FishingStartMode.SpawnedRod)]
        [Tooltip("Fish action (Fishing/Fish in the Arcade Fishing Input Actions asset). Default bindings: F and gamepad right trigger (R2).")]
        [SerializeField] private InputActionReference fishAction;

        [ShowForStartMode(FishingStartMode.SpawnedRod)]
        [Tooltip("Prompt shown near the player's feet while inside a trigger area. If empty, the scene prompt with the Fishing role is used.")]
        [SerializeField] private PromptUI promptUI;

        [ShowForStartMode(FishingStartMode.SpawnedRod)]
        [Tooltip("Text displayed on the prompt label.")]
        [SerializeField] private string promptLabel = DefaultPromptLabel;

        [ShowForStartMode(FishingStartMode.SpawnedRod)]
        [Tooltip("Offset in canvas units (X right, Y up) from the player's screen position where the prompt is anchored.")]
        [SerializeField] private Vector2 promptOffset;

        [ShowForStartMode(FishingStartMode.SpawnedRod)]
        [Tooltip("Seconds the prompt stays hidden after a fishing session ends. Entering the trigger area shows it right away.")]
        [Min(0f)]
        [SerializeField] private float promptReshowDelay = DefaultPromptReshowDelay;

        [Tooltip("Tutorial of the fishing mode. It appears when a rod is picked up from the scene or, if none was, when the fish key is pressed inside a fishing area in SpawnedRod mode. How often it appears is set by Display Tutorial in the Arcade Fishing Global Settings. If empty, the tutorial found in the scene is used.")]
        [SerializeField] private FishingTutorialUI tutorialUI;

        private Transform characterRoot;
        private FishingTriggerArea activeArea;
        private bool promptShown;
        private FishingRod spawnedRod;
        private bool wasSessionActive;
        private float promptBlockedUntil;
        private bool isMoveCancelArmed;

        /// <summary>Rod prefab spawned in the hand when fishing starts.</summary>
        public FishingRod RodPrefab => rodPrefab;

        /// <summary>
        /// True hides the key prompt while fishing can still start, for example while on-screen mobile controls offer a
        /// button instead. Set by the controller integration.
        /// </summary>
        public bool SuppressKeyPrompt { get; set; }

        /// <summary>Fish action, or null when unassigned. Used to show its button icon.</summary>
        public InputAction FishAction => fishAction != null ? fishAction.action : null;

        private void Reset()
        {
#if UNITY_EDITOR
            fishAction = FishingInputDefaults.FindDefaultReference(FishingInputDefaults.FishActionPath);
#endif
        }

        private void Awake()
        {
            characterRoot = transform.root;

            if (characterBridge == null)
            {
                characterBridge = FishingCharacterBridge.Find(transform);
                if (characterBridge == null)
                {
                    Debug.LogWarning($"{LogPrefix} No {nameof(FishingCharacterBridge)} found on the character.", this);
                }
            }

            if (session == null)
            {
                session = FishingComponentLookup.Find<FishingSession>(this);
            }

            if (caster == null)
            {
                caster = FishingComponentLookup.Find<FishingCaster>(this);
            }

            // A player added to a scene after its UI keeps working without linking it by hand.
            if (promptUI == null)
            {
                promptUI = PromptUI.FindInScene(PromptRole.Fishing);
            }

            if (tutorialUI == null)
            {
                tutorialUI = FindFirstObjectByType<FishingTutorialUI>(FindObjectsInactive.Include);
            }

            if (ArcadeFishingGlobalSettings.CurrentStartMode == FishingStartMode.SpawnedRod && rodPrefab == null)
            {
                Debug.LogWarning($"{LogPrefix} Spawned Rod mode needs a rod prefab.", this);
            }
        }

        private void OnEnable()
        {
            // The action is shared through the asset, so it is enabled here but never disabled by this component.
            if (FishingInputDefaults.TryEnable(fishAction, nameof(fishAction), this))
            {
                fishAction.action.performed += OnFishPerformed;
            }

            if (characterBridge != null)
            {
                characterBridge.UsePressed += OnUsePressed;
                characterBridge.UseReleased += OnUseReleased;
                characterBridge.ItemEquipped += OnItemEquipped;
            }
        }

        private void OnDisable()
        {
            if (tutorialUI != null)
            {
                tutorialUI.Dismissed -= TryBeginSpawnedFishing;
            }

            if (fishAction != null && fishAction.action != null)
            {
                fishAction.action.performed -= OnFishPerformed;
            }

            if (characterBridge != null)
            {
                characterBridge.UsePressed -= OnUsePressed;
                characterBridge.UseReleased -= OnUseReleased;
                characterBridge.ItemEquipped -= OnItemEquipped;
            }

            activeArea = null;
            HidePrompt();
            DespawnRod();
        }

        private void OnDestroy()
        {
            DespawnRod();
        }

        private void Update()
        {
            CancelAimOnMoveInput();

            if (spawnedRod != null && (session == null || !session.IsActive))
            {
                DespawnRod();
            }

            bool sessionActive = session != null && session.IsActive;
            if (wasSessionActive && !sessionActive)
            {
                promptBlockedUntil = Time.time + promptReshowDelay;
            }

            wasSessionActive = sessionActive;

            bool shouldShow = CanShowPrompt();
            if (shouldShow && promptUI != null)
            {
                promptUI.SetOffset(promptOffset);
            }

            if (shouldShow == promptShown)
            {
                return;
            }

            if (shouldShow)
            {
                ShowPrompt();
            }
            else
            {
                HidePrompt();
            }
        }

        /// <summary>Called by a <see cref="FishingTriggerArea"/> when the player enters it.</summary>
        /// <param name="area">The area that was entered.</param>
        public void NotifyEnteredArea(FishingTriggerArea area)
        {
            activeArea = area;
            FishingLog.Verbose($"{LogPrefix} Entered area '{area.name}'. Mode: {ArcadeFishingGlobalSettings.CurrentStartMode}, session active: {session != null && session.IsActive}, item equipped: {characterBridge != null && characterBridge.HasEquippedItem}, prompt assigned: {promptUI != null}.", this);
        }

        /// <summary>Called by a <see cref="FishingTriggerArea"/> when the player leaves it.</summary>
        /// <param name="area">The area that was exited.</param>
        public void NotifyExitedArea(FishingTriggerArea area)
        {
            if (activeArea == area)
            {
                activeArea = null;
            }
        }

        /// <summary>
        /// True while the player is in a trigger area and can start fishing: Spawned Rod mode, no session or tutorial
        /// running and no item in hand. Applies whatever input asks to start.
        /// </summary>
        public bool CanStartFishing()
        {
            if (ArcadeFishingGlobalSettings.CurrentStartMode != FishingStartMode.SpawnedRod || activeArea == null)
            {
                return false;
            }

            if ((session != null && session.IsActive) || (tutorialUI != null && tutorialUI.IsOpen))
            {
                return false;
            }

            if (Time.time < promptBlockedUntil)
            {
                return false;
            }

            return characterBridge != null && !characterBridge.HasEquippedItem;
        }

        // Mobile controls offer a button instead of the key prompt, and standing still is not required for a button.
        private bool CanShowPrompt()
        {
            if (SuppressKeyPrompt || !CanStartFishing())
            {
                return false;
            }

            return characterBridge.CurrentSpeed <= MovingSpeedThreshold;
        }

        private void OnFishPerformed(InputAction.CallbackContext context)
        {
            // Aimed cast mode: the fish key backs out of aiming, and the rod is despawned once the session has ended.
            // A device with its own Cancel Cast button skips this: on a gamepad the fish button is also the cast button.
            if (IsAimingWithSpawnedRod())
            {
                if (!session.HasCancelCastButton(context.control.device))
                {
                    session.CancelAim();
                }

                return;
            }

            if (!promptShown)
            {
                return;
            }

            BeginFishingFlow();
        }

        /// <summary>
        /// Starts fishing as if the fish key was pressed: shows the tutorial first when it is due, otherwise starts right away.
        /// Check <see cref="CanStartFishing"/> first.
        /// </summary>
        public void BeginFishingFlow()
        {
            if (tutorialUI == null && ArcadeFishingGlobalSettings.CurrentTutorialDisplayMode != TutorialDisplayMode.Never)
            {
                Debug.LogWarning($"{LogPrefix} Display Tutorial is not Never in the global settings but no tutorial UI is assigned.", this);
            }

            if (ShouldShowTutorial())
            {
                // Fishing starts once the player dismisses the tutorial.
                HidePrompt();
                tutorialUI.Dismissed += TryBeginSpawnedFishing;
                tutorialUI.Show(ArcadeFishingGlobalSettings.CurrentFishingMode, characterBridge);
                return;
            }

            TryBeginSpawnedFishing();
        }

        private void OnItemEquipped(GameObject item)
        {
            FishingLog.Verbose($"{LogPrefix} Item equipped: {item.name}. Start mode: {ArcadeFishingGlobalSettings.CurrentStartMode}, display tutorial: {ArcadeFishingGlobalSettings.CurrentTutorialDisplayMode}, tutorial assigned: {tutorialUI != null}, tutorial open: {tutorialUI != null && tutorialUI.IsOpen}, fishing mode: {ArcadeFishingGlobalSettings.CurrentFishingMode}.", this);

            // Applies to both start modes: a rod picked up from the scene shows the tutorial right away.
            if (item.GetComponent<FishingRod>() != null && ShouldShowTutorial())
            {
                tutorialUI.Show(ArcadeFishingGlobalSettings.CurrentFishingMode, characterBridge);
            }
        }

        private bool ShouldShowTutorial()
        {
            return tutorialUI != null && session != null && !tutorialUI.IsOpen
                && tutorialUI.IsDue(ArcadeFishingGlobalSettings.CurrentFishingMode);
        }

        // The spawned rod is not in the character's inventory, so the controller never forwards the use press to it.
        private void OnUsePressed()
        {
            if (spawnedRod == null || session == null || !session.IsActive)
            {
                return;
            }

            if (session.Phase == FishingSession.SessionPhase.AimReady)
            {
                session.BeginCharge();
                return;
            }

            if (session.BlocksRodUse)
            {
                return;
            }

            spawnedRod.BeginUse();
        }

        private void OnUseReleased()
        {
            if (spawnedRod != null && session != null && session.Phase == FishingSession.SessionPhase.Aiming)
            {
                session.ReleaseAim();
            }
        }

        private bool IsAimingWithSpawnedRod()
        {
            return spawnedRod != null && session != null && session.IsAiming;
        }

        // Moving backs out of aiming. It only counts once the stick or keys were let go after aiming began, so a key still
        // held from walking up to the water does not cancel right away.
        private void CancelAimOnMoveInput()
        {
            if (!IsAimingWithSpawnedRod() || characterBridge == null)
            {
                isMoveCancelArmed = false;
                return;
            }

            bool hasMoveInput = characterBridge.MoveInput.magnitude > StickInputThreshold;
            if (!hasMoveInput)
            {
                isMoveCancelArmed = true;
            }
            else if (isMoveCancelArmed)
            {
                isMoveCancelArmed = false;
                session.CancelAim();
            }
        }

        private void TryBeginSpawnedFishing()
        {
            if (tutorialUI != null)
            {
                tutorialUI.Dismissed -= TryBeginSpawnedFishing;
            }

            if (activeArea == null || session == null || characterBridge == null || spawnedRod != null || session.IsActive)
            {
                return;
            }

            if (rodPrefab == null)
            {
                Debug.LogWarning($"{LogPrefix} No rod prefab assigned.", this);
                return;
            }

            if (ArcadeFishingGlobalSettings.CurrentCastMode == FishingCastMode.Aimed)
            {
                BeginSpawnedAim();
                return;
            }

            FishableArea fishableArea = activeArea.FishableArea;
            if (fishableArea == null)
            {
                Debug.LogWarning($"{LogPrefix} Area '{activeArea.name}' has no {nameof(FishableArea)} assigned.", this);
                return;
            }

            // Keep the current facing when the character already looks at this area's water.
            if (!activeArea.TryGetWaterPointAhead(caster, out Vector3 waterPoint))
            {
                // Face first: the caster searches for water in front of the character.
                if (activeArea.TryGetFacePoint(characterRoot.position, out Vector3 facePoint))
                {
                    SnapToFace(facePoint);
                }

                if (!activeArea.TryGetWaterPoint(caster, out waterPoint))
                {
                    FishingLog.Verbose($"{LogPrefix} No water found in front of the character.", this);
                    return;
                }
            }

            FishingRod rod = SpawnRodInHand();
            if (rod == null)
            {
                return;
            }

            characterBridge.SetAnimationTrigger(FishingAnimationParameters.CastTriggerHash);

            fishableArea.OnWaterDetected(waterPoint);
            if (!session.TryStartSession(fishableArea, waterPoint, rod.RodTip, rod.RodBend))
            {
                characterBridge.ResetAnimationTrigger(FishingAnimationParameters.CastTriggerHash);
                DestroyRod(rod);
                return;
            }

            spawnedRod = rod;
            HidePrompt();
        }

        // Aimed cast mode: the rod comes out and the character stays in place, turning with the camera, until Use is held.
        // The aim itself checks for fishable water, so no water point is searched here.
        private void BeginSpawnedAim()
        {
            FishingRod rod = SpawnRodInHand();
            if (rod == null)
            {
                return;
            }

            if (!session.TryBeginAim(rod.RodTip, rod.RodBend, true))
            {
                DestroyRod(rod);
                return;
            }

            spawnedRod = rod;
            isMoveCancelArmed = false;
            HidePrompt();
        }

        private FishingRod SpawnRodInHand()
        {
            FishingRod rod = Instantiate(rodPrefab);
            if (!characterBridge.TryHoldSpawnedRod(rod))
            {
                Destroy(rod.gameObject);
                return null;
            }

            rod.NotifyEquipped();
            return rod;
        }

        private void SnapToFace(Vector3 targetPoint)
        {
            Vector3 flatDirection = targetPoint - characterRoot.position;
            flatDirection.y = 0f;
            characterBridge.FaceDirection(flatDirection);
        }

        private void DespawnRod()
        {
            if (spawnedRod == null)
            {
                return;
            }

            FishingRod rod = spawnedRod;
            spawnedRod = null;
            // The rod is destroyed without its drop notification, so the hold pose is released here.
            if (characterBridge != null)
            {
                characterBridge.SetAnimationBool(FishingAnimationParameters.HoldingRodHash, false);
            }

            DestroyRod(rod);
        }

        // Unparents and destroys without the controller's drop, which would request a session exit again.
        private static void DestroyRod(FishingRod rod)
        {
            rod.transform.SetParent(null, false);
            Destroy(rod.gameObject);
        }

        private void ShowPrompt()
        {
            if (promptUI == null)
            {
                Debug.LogWarning($"{LogPrefix} No prompt UI assigned.", this);
                return;
            }

            promptShown = true;
            promptUI.Show(characterRoot, promptOffset, promptLabel);
        }

        private void HidePrompt()
        {
            if (!promptShown)
            {
                return;
            }

            promptShown = false;
            if (promptUI != null)
            {
                promptUI.Hide();
            }
        }

    }
}
