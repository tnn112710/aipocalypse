namespace SunfishCreations.Fishing
{
    /// <summary>
    /// What a <see cref="PromptUI"/> is used for. Player components left without a prompt use the scene prompt of their role.
    /// </summary>
    public enum PromptRole
    {
        /// <summary>The prompt shown inside a fishing area to start fishing.</summary>
        Fishing,

        /// <summary>The prompt shown while an item can be picked up.</summary>
        ItemCollect
    }
}
