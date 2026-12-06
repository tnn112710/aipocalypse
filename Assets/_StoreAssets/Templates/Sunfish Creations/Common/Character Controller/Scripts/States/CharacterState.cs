using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Base class for a lightweight character state (for example Idle, Swimming or Climbing). Only one state is active at a time,
    /// owned by <see cref="CharacterStateMachine"/>. A state declares which player actions it blocks while active.
    /// </summary>
    public abstract class CharacterState : MonoBehaviour
    {
        /// <summary>True while this state is the active state of the state machine.</summary>
        public bool IsActive { get; private set; }

        /// <summary>The state machine currently running this state, or null.</summary>
        protected CharacterStateMachine Machine { get; private set; }

        /// <summary>When true, the motor is movement-locked while the state is active.</summary>
        public virtual bool BlocksMovement => false;

        /// <summary>When true, jumping is blocked while the state is active.</summary>
        public virtual bool BlocksJump => false;

        /// <summary>When true, picking up items is blocked while the state is active.</summary>
        public virtual bool BlocksInteract => false;

        /// <summary>When true, dropping the equipped item is blocked while the state is active.</summary>
        public virtual bool BlocksItemDrop => false;

        /// <summary>When true, using the equipped item through the default input flow is blocked while active.</summary>
        public virtual bool BlocksItemUse => false;

        /// <summary>Returns whether this state allows being entered right now.</summary>
        /// <param name="machine">The machine requesting the entry.</param>
        public virtual bool CanEnter(CharacterStateMachine machine)
        {
            return true;
        }

        /// <summary>Called by the state machine when the state becomes active.</summary>
        public virtual void OnEnter()
        {
        }

        /// <summary>Called by the state machine every frame while the state is active.</summary>
        public virtual void OnTick()
        {
        }

        /// <summary>Called by the state machine when the state stops being active.</summary>
        public virtual void OnExit()
        {
        }

        /// <summary>Asks the owning machine to end this state. Does nothing if the state is not active.</summary>
        public void RequestExit()
        {
            if (IsActive && Machine != null)
            {
                Machine.ExitCurrentState();
            }
        }

        internal void Activate(CharacterStateMachine owner)
        {
            Machine = owner;
            IsActive = true;
        }

        internal void Deactivate()
        {
            IsActive = false;
            Machine = null;
        }

        internal bool Blocks(CharacterStateAction action)
        {
            switch (action)
            {
                case CharacterStateAction.Move: return BlocksMovement;
                case CharacterStateAction.Jump: return BlocksJump;
                case CharacterStateAction.Interact: return BlocksInteract;
                case CharacterStateAction.Drop: return BlocksItemDrop;
                case CharacterStateAction.UseItem: return BlocksItemUse;
                default: return false;
            }
        }
    }
}
