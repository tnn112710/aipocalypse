namespace SunfishCreations.Fishing
{
    /// <summary>How a fish's body moves once it is caught: while it is pulled in, held and stored.</summary>
    public enum CaughtFishMotion
    {
        /// <summary>A regular fish: the body arcs while pulled in and flops in spasms in the hand.</summary>
        Flop,

        /// <summary>A long, eel-like body (such as a moray): it curls and writhes slowly, with sudden thrashes and jaw snaps.</summary>
        Writhe
    }
}
