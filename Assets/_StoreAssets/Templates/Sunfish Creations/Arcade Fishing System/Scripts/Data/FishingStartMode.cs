namespace SunfishCreations.Fishing
{
    /// <summary>How a fishing session is started by the player.</summary>
    public enum FishingStartMode
    {
        /// <summary>Classic flow: the player equips a fishing rod item and uses it.</summary>
        EquippedRod,

        /// <summary>The player presses the fish prompt inside a trigger area and a rod is spawned in hand.</summary>
        SpawnedRod
    }
}
