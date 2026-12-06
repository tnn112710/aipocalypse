namespace SunfishCreations.Fishing
{
    /// <summary>How a character chooses where the bobber lands.</summary>
    public enum FishingCastMode
    {
        /// <summary>Holding Use charges the cast while a preview shows the landing point along the camera direction; releasing casts there.</summary>
        Aimed = 0,

        /// <summary>Pressing Use casts right away to a water spot picked in front of the character.</summary>
        Fixed = 1
    }
}
