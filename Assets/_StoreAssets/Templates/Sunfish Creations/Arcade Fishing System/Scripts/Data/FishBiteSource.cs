namespace SunfishCreations.Fishing
{
    /// <summary>What makes a fish nibble and bite the bobber.</summary>
    public enum FishBiteSource
    {
        /// <summary>A wandering <see cref="T:SunfishCreations.Fishing.SwimmingFish"/> has to notice the bobber and swim to it before it nibbles.</summary>
        SwimmingFish = 0,

        /// <summary>The <see cref="FishableArea"/> the bobber landed in picks a fish from its pool, which nibbles after a delay.</summary>
        FishableWater = 1
    }
}
