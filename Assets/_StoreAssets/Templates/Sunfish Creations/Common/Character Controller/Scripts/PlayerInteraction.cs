using System;
using System.Collections;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Translates player input (interact, drop, main action) into item actions and animator triggers.
    /// The equipped item itself is owned by <see cref="ItemManager"/>.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        private const string PickupTriggerName = "Pickup";
        private const string UseItemTriggerName = "UseItem";
        private const float DefaultPickupDelay = 0.5f;
        private static readonly int PickupTriggerHash = Animator.StringToHash(PickupTriggerName);
        private static readonly int UseItemTriggerHash = Animator.StringToHash(UseItemTriggerName);

        [Tooltip("Reads the player's input.")]
        [SerializeField] private ThirdPersonInputReader inputReader;

        [Tooltip("Detector that reports items near the player.")]
        [SerializeField] private InteractionAreaDetector areaDetector;

        [Tooltip("Animator that owns the Pickup and UseItem trigger parameters. Optional: characters without an animated body pick up and use items without animations.")]
        [SerializeField] private Animator animator;

        [Tooltip("Manager that owns the equipped item.")]
        [SerializeField] private ItemManager itemManager;

        [Tooltip("Seconds to wait after pressing Interact before attaching the item.")]
        [SerializeField] private float pickupDelay = DefaultPickupDelay;

        private Coroutine pickupCoroutine;
        private ThirdPersonMotor motor;
        private bool isPickupPending;
        private bool isUsingItem;
        private Item useStartedItem;
        private CharacterStateMachine stateMachine;

        /// <summary>Raised after the equipped item's use started (main action pressed).</summary>
        public event Action<Item> ItemUseStarted;

        /// <summary>Raised after the equipped item's use was released by the player.</summary>
        public event Action<Item> ItemUseReleased;

        /// <summary>Raised after an in-progress item use was cancelled.</summary>
        public event Action<Item> ItemUseCancelled;

        /// <summary>True between a use start and its release or cancel.</summary>
        public bool IsUsingItem => isUsingItem;

        private bool IsBlockedByState(CharacterStateAction action)
        {
            return stateMachine != null && stateMachine.IsActionBlocked(action);
        }

        /// <summary>Currently equipped item, or null.</summary>
        public Item EquippedItem => itemManager != null ? itemManager.EquippedItem : null;

        private void Awake()
        {
            motor = transform.root.GetComponentInChildren<ThirdPersonMotor>(true);
            stateMachine = transform.root.GetComponentInChildren<CharacterStateMachine>(true);
            if (inputReader == null) Debug.LogWarning($"{nameof(PlayerInteraction)}: inputReader is not assigned.", this);
            if (areaDetector == null) Debug.LogWarning($"{nameof(PlayerInteraction)}: areaDetector is not assigned.", this);
            if (itemManager == null) Debug.LogWarning($"{nameof(PlayerInteraction)}: itemManager is not assigned.", this);
        }

        private void OnEnable()
        {
            if (stateMachine != null) stateMachine.StateEntered += HandleStateEntered;
            if (itemManager != null) itemManager.BeforeItemDropped += HandleBeforeItemDropped;
            if (itemManager != null) itemManager.DropValidator += CanDropItem;
            if (inputReader == null) return;
            inputReader.MainActionReleased += HandleMainActionReleased;
            inputReader.InteractPressed += HandleInteractPressed;
            inputReader.DropPressed += HandleDropPressed;
            inputReader.MainActionPressed += HandleMainActionPressed;
        }

        private void OnDisable()
        {
            CancelItemUse();
            if (stateMachine != null) stateMachine.StateEntered -= HandleStateEntered;
            if (itemManager != null) itemManager.BeforeItemDropped -= HandleBeforeItemDropped;
            if (itemManager != null) itemManager.DropValidator -= CanDropItem;

            if (inputReader != null)
            {
                inputReader.MainActionReleased -= HandleMainActionReleased;
                inputReader.InteractPressed -= HandleInteractPressed;
                inputReader.DropPressed -= HandleDropPressed;
                inputReader.MainActionPressed -= HandleMainActionPressed;
            }

            if (pickupCoroutine != null)
            {
                StopCoroutine(pickupCoroutine);
                pickupCoroutine = null;
            }

            isPickupPending = false;
        }

        private void HandleInteractPressed()
        {
            if (itemManager == null || isPickupPending || areaDetector == null
                || IsBlockedByState(CharacterStateAction.Interact))
            {
                return;
            }

            Item closestItem = areaDetector.GetClosestItem();
            if (closestItem == null)
            {
                return;
            }

            // Picking up while holding an item swaps: the held item is dropped first. The drop can be refused
            // (item in use, action lock, state), in which case the swap is cancelled.
            if (itemManager.HasEquippedItem)
            {
                if (IsBlockedByState(CharacterStateAction.Drop) || itemManager.DropEquippedItem() == null)
                {
                    return;
                }
            }

            if (animator != null)
            {
                animator.SetTrigger(PickupTriggerHash);
            }

            isPickupPending = true;
            pickupCoroutine = StartCoroutine(EquipAfterDelay(closestItem));
        }

        private IEnumerator EquipAfterDelay(Item item)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, pickupDelay));

            pickupCoroutine = null;
            isPickupPending = false;

            itemManager.Equip(item);
        }

        private void HandleMainActionPressed()
        {
            // Ignore presses without an item, during pickup, while another action state is locking movement,
            // or while airborne unless the item allows it.
            if (itemManager == null || !itemManager.HasEquippedItem || isPickupPending
                || IsBlockedByState(CharacterStateAction.UseItem))
            {
                return;
            }

            // A movement lock coming from the active state does not stop item use, because that state allows it
            // (states that block item use returned above).
            bool lockComesFromState = stateMachine != null && stateMachine.HasActiveState && stateMachine.CurrentState.BlocksMovement;
            if (motor != null && motor.IsMovementLocked && !lockComesFromState)
            {
                return;
            }

            Item equippedItem = itemManager.EquippedItem;
            bool isAirborne = motor != null && !motor.IsGrounded;
            if (isAirborne && !equippedItem.AllowUseWhileAirborne)
            {
                return;
            }

            // Characters without an animated body (for example a first person capsule) use items without an animation.
            if (animator != null)
            {
                animator.SetTrigger(UseItemTriggerHash);
            }

            isUsingItem = true;
            useStartedItem = equippedItem;
            equippedItem.OnUseStarted();
            ItemUseStarted?.Invoke(equippedItem);
        }

        private void HandleMainActionReleased()
        {
            if (!isUsingItem)
            {
                return;
            }

            Item item = useStartedItem;
            isUsingItem = false;
            useStartedItem = null;

            if (item != null)
            {
                item.OnUseReleased();
                ItemUseReleased?.Invoke(item);
            }
        }

        /// <summary>Cancels an in-progress item use, if any, and notifies the item.</summary>
        public void CancelItemUse()
        {
            if (!isUsingItem)
            {
                return;
            }

            Item item = useStartedItem;
            isUsingItem = false;
            useStartedItem = null;

            if (item != null)
            {
                item.OnUseCancelled();
                ItemUseCancelled?.Invoke(item);
            }
        }

        private void HandleStateEntered(CharacterState state)
        {
            // A state that blocks item use ends the current use. States that allow it (e.g. a state started by the
            // item itself) keep the use alive.
            if (state != null && state.BlocksItemUse)
            {
                CancelItemUse();
            }
        }

        // Drop validator: an item cannot be dropped while it is being used. That covers the held main action button and
        // the use animation, which locks movement through LockMovementStateBehaviour (also true during pickup).
        private bool CanDropItem(Item item)
        {
            bool isActionLocked = motor != null && motor.IsMovementLocked;
            return !isUsingItem && !isPickupPending && !isActionLocked;
        }

        private void HandleBeforeItemDropped(Item item)
        {
            if (item == useStartedItem)
            {
                CancelItemUse();
            }
        }

        private void HandleDropPressed()
        {
            if (IsBlockedByState(CharacterStateAction.Drop))
            {
                return;
            }

            if (itemManager != null)
            {
                itemManager.DropEquippedItem();
            }
        }
    }
}
