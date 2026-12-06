namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Values of the animator's StateStatus parameter while the character is in the Fishing state.
    /// </summary>
    public static class FishingAnimationStatus
    {
        /// <summary>
        /// Name of the fishing state in the character's animation state ids asset.
        /// The asset must contain an entry with this name and the id the Animator Controller uses for fishing (2 by default).
        /// </summary>
        public const string FishingStateName = "Fishing";

        /// <summary>Default. The cast landed on water, so the animator continues into the fishing loop.</summary>
        public const int Active = 0;

        /// <summary>The cast did not hit fishable water, so the animator leaves after the throw animation.</summary>
        public const int CastMissed = 1;

        /// <summary>The line is being reeled in, so the animator plays the retract animation.</summary>
        public const int Retracting = 2;

        /// <summary>A fish is hooked and being pulled in, so the animator plays the intercept animation and then holds the fish.</summary>
        public const int Catching = 3;

        /// <summary>The player continued after the fish was presented, so the animator plays the store animation.</summary>
        public const int StoringFish = 4;

        /// <summary>Reeling mode only: a fish is biting and the player can reel, so the animator plays the Reeling Pose state.</summary>
        public const int Reeling = 5;

        /// <summary>Aimed cast mode only: the player holds Use to charge the cast, so the animator plays the Fishing_Cast_Charge state.</summary>
        public const int Charging = 6;
    }
}
