namespace SunfishCreations.Controller
{
    /// <summary>
    /// Player actions that an active <see cref="CharacterState"/> can block.
    /// </summary>
    public enum CharacterStateAction
    {
        /// <summary>Planar locomotion.</summary>
        Move,

        /// <summary>Jumping.</summary>
        Jump,

        /// <summary>Picking up items.</summary>
        Interact,

        /// <summary>Dropping the equipped item.</summary>
        Drop,

        /// <summary>Using the equipped item.</summary>
        UseItem
    }
}
