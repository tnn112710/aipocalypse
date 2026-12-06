namespace SunfishCreations.Controller
{
    /// <summary>Which hands an <see cref="ItemGripPoint"/> is used for.</summary>
    public enum GripHands
    {
        /// <summary>Used by either hand, unless the item has a grip specific to that hand.</summary>
        Both,

        /// <summary>Used only when the item is held in the right hand.</summary>
        Right,

        /// <summary>Used only when the item is held in the left hand.</summary>
        Left
    }
}
