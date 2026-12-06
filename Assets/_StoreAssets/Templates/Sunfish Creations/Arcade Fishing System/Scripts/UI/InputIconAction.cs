namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Input action shown by an <see cref="InputActionIcon"/>. Each one is read from the component that really uses it,
    /// so the icon follows its bindings and any rebinding.
    /// </summary>
    public enum InputIconAction
    {
        /// <summary>The character's main action, used to aim and cast the rod.</summary>
        Cast,

        /// <summary>Fishing/Fish: starts fishing inside a fishing area with a spawned rod.</summary>
        Fish,

        /// <summary>Fishing/Reel: reels the fish in and lifts the Fin Chase bar.</summary>
        Reel,

        /// <summary>Fishing/Cancel Cast: backs out of aiming or reels the bobber back in.</summary>
        CancelCast,

        /// <summary>The character's interact action, used to pick items up.</summary>
        Interact
    }
}
