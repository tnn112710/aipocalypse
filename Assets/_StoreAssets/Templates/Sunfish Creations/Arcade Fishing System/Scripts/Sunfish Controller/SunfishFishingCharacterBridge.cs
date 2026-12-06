using System;
using SunfishCreations.Controller;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// <see cref="FishingCharacterBridge"/> for the Sunfish character controller. Enters the fishing state through the
    /// <see cref="CharacterStateMachine"/>, drives the <see cref="ThirdPersonAnimationDriver"/>, reads the
    /// <see cref="ThirdPersonInputReader"/> and holds the rod with the <see cref="ItemManager"/>.
    /// Lives next to the <see cref="FishingSession"/> and the <see cref="SunfishFishingState"/>.
    /// </summary>
    public class SunfishFishingCharacterBridge : FishingCharacterBridge
    {
        private const string LogPrefix = "[SunfishFishingCharacterBridge]";
        private const int DefaultAnimationStatus = 0;
        private const float DefaultFirstPersonTurnLimit = 90f;
        private const float MaxFirstPersonTurnLimit = 180f;

        [Tooltip("Character state entered while fishing. Resolved from this GameObject if empty.")]
        [SerializeField] private SunfishFishingState fishingState;

        [Tooltip("State machine that runs the fishing state. Resolved from the character root if empty.")]
        [SerializeField] private CharacterStateMachine stateMachine;

        [Tooltip("Animation driver that receives the fishing state and status. Resolved from the character root if empty.")]
        [SerializeField] private ThirdPersonAnimationDriver animationDriver;

        [Tooltip("Input reader that provides the use press and the move input. Resolved from the character root if empty.")]
        [SerializeField] private ThirdPersonInputReader inputReader;

        [Tooltip("Motor that provides the speed and turns the body toward the camera while aiming. Resolved from the character root if empty.")]
        [SerializeField] private ThirdPersonMotor motor;

        [Tooltip("Item manager that holds the rod and reports equipped and dropped items. Resolved from the character root if empty.")]
        [SerializeField] private ItemManager itemManager;

        [Tooltip("Hand anchors that provide the left hand. Resolved from the character root if empty.")]
        [SerializeField] private CharacterHandAnchors handAnchors;

        [Header("First Person")]
        [Tooltip("Degrees the first person view can turn to either side of the body while the line is out, so the head never turns backwards. 180 lets it turn all the way around.")]
        [Range(0f, MaxFirstPersonTurnLimit)]
        [SerializeField] private float firstPersonTurnLimit = DefaultFirstPersonTurnLimit;

        private CameraModeController cameraModeController;
        private StrafeModeController strafeModeController;
        private FirstPersonLook firstPersonLook;

        /// <inheritdoc />
        public override event Action UsePressed;

        /// <inheritdoc />
        public override event Action UseReleased;

        /// <inheritdoc />
        public override event Action<GameObject> ItemEquipped;

        /// <inheritdoc />
        public override event Action EquippedItemDropped;

        /// <inheritdoc />
        public override Vector2 MoveInput => inputReader != null ? inputReader.Move : Vector2.zero;

        /// <inheritdoc/>
        public override InputAction UseAction => inputReader != null ? inputReader.MainAction : null;

        /// <inheritdoc/>
        public override InputAction InteractAction => inputReader != null ? inputReader.InteractAction : null;

        /// <inheritdoc />
        public override float CurrentSpeed => motor != null ? motor.CurrentSpeed : 0f;

        /// <inheritdoc />
        public override Transform LeftHand => handAnchors != null ? handAnchors.LeftHand : null;

        /// <inheritdoc />
        public override bool HasEquippedItem => itemManager != null && itemManager.HasEquippedItem;

        /// <summary>Unity callback. Subclasses must call the base implementation.</summary>
        protected virtual void Awake()
        {
            Transform characterRoot = CharacterRoot;
            if (fishingState == null)
            {
                fishingState = FishingComponentLookup.Find<SunfishFishingState>(this);
            }

            if (stateMachine == null)
            {
                stateMachine = characterRoot.GetComponentInChildren<CharacterStateMachine>(true);
            }

            if (animationDriver == null)
            {
                animationDriver = characterRoot.GetComponentInChildren<ThirdPersonAnimationDriver>(true);
            }

            if (inputReader == null)
            {
                inputReader = characterRoot.GetComponentInChildren<ThirdPersonInputReader>(true);
            }

            if (motor == null)
            {
                motor = characterRoot.GetComponentInChildren<ThirdPersonMotor>(true);
            }

            if (itemManager == null)
            {
                itemManager = characterRoot.GetComponentInChildren<ItemManager>(true);
            }

            if (handAnchors == null)
            {
                handAnchors = characterRoot.GetComponentInChildren<CharacterHandAnchors>(true);
            }

            firstPersonLook = characterRoot.GetComponentInChildren<FirstPersonLook>(true);
            strafeModeController = characterRoot.GetComponentInChildren<StrafeModeController>(true);
            cameraModeController = characterRoot.GetComponentInChildren<CameraModeController>(true);
            if (cameraModeController == null)
            {
                cameraModeController = FindFirstObjectByType<CameraModeController>();
            }
        }

        /// <summary>Unity callback. Subclasses must call the base implementation.</summary>
        protected virtual void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.MainActionPressed += OnMainActionPressed;
                inputReader.MainActionReleased += OnMainActionReleased;
            }

            if (itemManager != null)
            {
                itemManager.ItemEquipped += OnItemEquipped;
                itemManager.ItemDropped += OnItemDropped;
            }
        }

        /// <summary>Degrees the first person view can turn to either side of the body while the line is out.</summary>
        protected float FirstPersonTurnLimit => firstPersonTurnLimit;

        /// <inheritdoc />
        // The body stays in place from the cast on, so the first person view is kept within turning range of it.
        public override void SetBodyLocked(bool locked)
        {
            base.SetBodyLocked(locked);
            if (firstPersonLook == null)
            {
                return;
            }

            if (locked)
            {
                firstPersonLook.SetYawLimit(CharacterRoot.eulerAngles.y, firstPersonTurnLimit);
            }
            else
            {
                firstPersonLook.ClearYawLimit();
            }
        }

        /// <summary>Unity callback. Subclasses must call the base implementation.</summary>
        protected virtual void OnDisable()
        {
            if (firstPersonLook != null)
            {
                firstPersonLook.ClearYawLimit();
            }

            if (inputReader != null)
            {
                inputReader.MainActionPressed -= OnMainActionPressed;
                inputReader.MainActionReleased -= OnMainActionReleased;
            }

            if (itemManager != null)
            {
                itemManager.ItemEquipped -= OnItemEquipped;
                itemManager.ItemDropped -= OnItemDropped;
            }
        }

        /// <inheritdoc />
        public override bool TryBeginFishing(FishingSession session)
        {
            if (stateMachine == null || fishingState == null)
            {
                Debug.LogWarning($"{LogPrefix} Missing {nameof(CharacterStateMachine)} or {nameof(SunfishFishingState)}.", this);
                return false;
            }

            return stateMachine.TryEnterState(fishingState);
        }

        /// <inheritdoc />
        public override void EndFishing(FishingSession session)
        {
            if (fishingState != null && fishingState.IsActive)
            {
                // The state's OnExit notifies the session.
                fishingState.RequestExit();
                return;
            }

            session.NotifyFishingEnded();
        }

        /// <inheritdoc />
        public override void SetFishingAnimation(int status)
        {
            if (animationDriver != null)
            {
                animationDriver.SetAnimationState(FishingAnimationStatus.FishingStateName);
                animationDriver.SetAnimationStatus(status);
            }
        }

        /// <inheritdoc />
        public override void SetLocomotionAnimation()
        {
            if (animationDriver != null)
            {
                animationDriver.SetAnimationState(CharacterAnimationStateIdsBase.LocomotionName);
                animationDriver.SetAnimationStatus(DefaultAnimationStatus);
            }
        }

        /// <inheritdoc />
        public override void SetAnimationStatus(int status)
        {
            if (animationDriver != null)
            {
                animationDriver.SetAnimationStatus(status);
            }
        }

        /// <inheritdoc />
        public override void SetAnimationTrigger(int parameterHash)
        {
            if (animationDriver != null)
            {
                animationDriver.SetTrigger(parameterHash);
            }
        }

        /// <inheritdoc />
        public override void ResetAnimationTrigger(int parameterHash)
        {
            if (animationDriver != null)
            {
                animationDriver.ResetTrigger(parameterHash);
            }
        }

        /// <inheritdoc />
        public override void SetAnimationFloat(int parameterHash, float value)
        {
            if (animationDriver != null)
            {
                animationDriver.SetFloat(parameterHash, value);
            }
        }

        /// <inheritdoc />
        public override void SetAnimationBool(int parameterHash, bool value)
        {
            if (animationDriver != null)
            {
                animationDriver.SetBool(parameterHash, value);
            }
        }

        /// <inheritdoc />
        public override void SetGameplayInputBlocked(bool blocked)
        {
            if (blocked)
            {
                CursorLockController.RequestRelease();
                ThirdPersonInputReader.RequestBlock();
            }
            else
            {
                CursorLockController.CancelReleaseRequest();
                ThirdPersonInputReader.CancelBlock();
            }
        }

        /// <inheritdoc />
        // While aiming the state's movement lock keeps the character in place and the motor turns the body toward the camera.
        // Afterwards the character controller's strafe mode decides the facing again (first person auto strafes by default).
        public override void SetAimFacing(bool facesCamera)
        {
            if (strafeModeController != null)
            {
                if (facesCamera)
                {
                    strafeModeController.AddCameraFacingRequest(this);
                }
                else
                {
                    strafeModeController.RemoveCameraFacingRequest(this);
                }

                return;
            }

            if (motor == null)
            {
                return;
            }

            bool isFirstPerson = cameraModeController != null && cameraModeController.CurrentMode == CameraMode.FirstPerson;
            motor.SetFacingMode(facesCamera || isFirstPerson ? MovementFacingMode.TowardCamera : MovementFacingMode.TowardMovement);
        }

        /// <inheritdoc />
        public override void FaceDirection(Vector3 flatDirection)
        {
            base.FaceDirection(flatDirection);

            // In first person the view is separate from the body, so turn it to the same direction.
            if (firstPersonLook != null && flatDirection.sqrMagnitude >= Mathf.Epsilon)
            {
                firstPersonLook.FaceDirection(flatDirection);
            }
        }

        /// <inheritdoc />
        public override bool TryHoldSpawnedRod(FishingRod rod)
        {
            Transform holder = itemManager != null ? itemManager.ActiveHolder : null;
            if (holder == null)
            {
                Debug.LogWarning($"{LogPrefix} No item holder found.", this);
                return false;
            }

            Item rodItem = rod.GetComponent<Item>();
            if (rodItem == null)
            {
                Debug.LogWarning($"{LogPrefix} Rod '{rod.name}' needs a {nameof(SunfishFishingRodItem)} component.", rod);
                return false;
            }

            EquipHand hand = holder == itemManager.ItemHolderLeft ? EquipHand.Left : EquipHand.Right;
            rodItem.Equip(holder, hand);
            return rodItem.IsEquipped;
        }

        /// <inheritdoc />
        /// <inheritdoc />
        public override Transform GetItemHolder(FishingHand hand)
        {
            Transform holder = itemManager == null ? null
                : hand == FishingHand.Left ? itemManager.ItemHolderLeft : itemManager.ItemHolder;
            return holder != null ? holder : base.GetItemHolder(hand);
        }

        /// <inheritdoc />
        public override bool TryGetGripPose(FishingRod rod, FishingHand hand, Transform holder, out Vector3 localPosition, out Quaternion localRotation, out Vector3 worldScale)
        {
            Item rodItem = rod != null ? rod.GetComponent<Item>() : null;
            if (rodItem == null || holder == null || !rodItem.HasGripPoint)
            {
                return base.TryGetGripPose(rod, hand, holder, out localPosition, out localRotation, out worldScale);
            }

            EquipHand equipHand = hand == FishingHand.Left ? EquipHand.Left : EquipHand.Right;
            rodItem.GetEquippedLocalPose(holder, equipHand, out localPosition, out localRotation, out worldScale);
            return true;
        }

        private void OnMainActionPressed()
        {
            UsePressed?.Invoke();
        }

        private void OnMainActionReleased()
        {
            UseReleased?.Invoke();
        }

        private void OnItemEquipped(Item item)
        {
            ItemEquipped?.Invoke(item.gameObject);
        }

        private void OnItemDropped(Item item)
        {
            EquippedItemDropped?.Invoke();
        }
    }
}
