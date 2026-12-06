using System;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Owns the single active <see cref="CharacterState"/> of the player. Applies the movement lock through
    /// <see cref="ThirdPersonMotor"/> when there is one, and answers whether a player action is currently blocked.
    /// Other character controllers can read <see cref="CurrentState"/> and apply the locks themselves.
    /// </summary>
    public class CharacterStateMachine : MonoBehaviour
    {
        [Tooltip("Motor that receives the movement lock. Found automatically under the player root if left empty. Optional: other controllers can apply the locks from the current state.")]
        [SerializeField] private ThirdPersonMotor motor;

        [Tooltip("Writes state changes to the console. Useful while testing.")]
        [SerializeField] private bool logTransitions;

        /// <summary>The active state, or null.</summary>
        public CharacterState CurrentState { get; private set; }

        /// <summary>True when a state is active.</summary>
        public bool HasActiveState => CurrentState != null;

        /// <summary>Raised after a state has been entered.</summary>
        public event Action<CharacterState> StateEntered;

        /// <summary>Raised after a state has been exited.</summary>
        public event Action<CharacterState> StateExited;

        private void Awake()
        {
            if (motor == null)
            {
                motor = transform.root.GetComponentInChildren<ThirdPersonMotor>(true);
            }
        }

        private void Update()
        {
            if (CurrentState != null)
            {
                CurrentState.OnTick();
            }
        }

        private void OnDisable()
        {
            ExitCurrentState();
        }

        /// <summary>
        /// Tries to make <paramref name="state"/> the active state. The current state, if any, is exited first.
        /// </summary>
        /// <param name="state">State to enter.</param>
        /// <returns>True if the state is now active.</returns>
        public bool TryEnterState(CharacterState state)
        {
            if (state == null)
            {
                Debug.LogWarning($"{nameof(CharacterStateMachine)}: cannot enter a null state.", this);
                return false;
            }

            if (state == CurrentState)
            {
                return true;
            }

            if (!state.CanEnter(this))
            {
                if (logTransitions) Debug.Log($"{nameof(CharacterStateMachine)}: {state.GetType().Name} refused entry.", this);
                return false;
            }

            ExitCurrentState();

            CurrentState = state;
            state.Activate(this);

            if (state.BlocksMovement && motor != null)
            {
                motor.AddMovementLock(state);
            }

            if (logTransitions) Debug.Log($"{nameof(CharacterStateMachine)}: entered {state.GetType().Name}.", this);

            state.OnEnter();
            StateEntered?.Invoke(state);
            return true;
        }

        /// <summary>Exits the active state, removing its movement lock. Does nothing if no state is active.</summary>
        public void ExitCurrentState()
        {
            CharacterState exiting = CurrentState;
            if (exiting == null)
            {
                return;
            }

            CurrentState = null;

            if (motor != null)
            {
                motor.RemoveMovementLock(exiting);
            }

            exiting.Deactivate();

            if (logTransitions) Debug.Log($"{nameof(CharacterStateMachine)}: exited {exiting.GetType().Name}.", this);

            exiting.OnExit();
            StateExited?.Invoke(exiting);
        }

        /// <summary>Returns true if the active state blocks <paramref name="action"/>.</summary>
        /// <param name="action">Action to check.</param>
        public bool IsActionBlocked(CharacterStateAction action)
        {
            return CurrentState != null && CurrentState.Blocks(action);
        }
    }
}
