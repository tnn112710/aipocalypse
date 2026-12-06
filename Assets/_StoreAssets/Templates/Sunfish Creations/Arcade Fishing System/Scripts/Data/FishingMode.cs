namespace SunfishCreations.Fishing
{
    /// <summary>How a character hooks a biting fish.</summary>
    public enum FishingMode
    {
        /// <summary>Pressing Use during the bite hooks the fish.</summary>
        Simple = 0,

        /// <summary>The player holds the Reel input to drag the bobber toward the shore; the fish is hooked when it is close enough.</summary>
        Reeling = 1,

        /// <summary>Like Reeling, but the fish alternates between Tired (reel freely) and Struggle (it runs away; steer against it to slow it down).</summary>
        TugOfWar = 2,

        /// <summary>A fish moves up and down a bar; the player holds Reel to keep a catch zone over it until the catch meter is full.</summary>
        FinChase = 3
    }
}
