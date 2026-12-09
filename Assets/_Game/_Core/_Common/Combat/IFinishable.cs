namespace MB13.Aipocalypse.Core.Combat
{
    // Something a player's finisher can take: an enemy staggered by enough fire (it glows while it can be finished).
    public interface IFinishable
    {
        bool CanBeFinished { get; }
    }
}
