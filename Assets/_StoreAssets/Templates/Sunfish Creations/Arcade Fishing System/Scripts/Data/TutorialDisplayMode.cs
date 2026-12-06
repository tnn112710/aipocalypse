namespace SunfishCreations.Fishing
{
    /// <summary>How often the tutorial of the current fishing mode is shown.</summary>
    public enum TutorialDisplayMode
    {
        /// <summary>Every time the player starts fishing or picks up a rod.</summary>
        Always = 0,

        /// <summary>Once per gameplay session. Shown again after the game is restarted.</summary>
        EverySession = 1,

        /// <summary>Once ever. Saved in PlayerPrefs, so it stays hidden after the game is restarted.</summary>
        PlayerPrefs = 2,

        /// <summary>The tutorial is never shown.</summary>
        Never = 3
    }
}
