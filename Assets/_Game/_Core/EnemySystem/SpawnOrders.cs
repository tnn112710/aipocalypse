using MB13.Aipocalypse.Core.Entities;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What a spawner tells the enemies it brings (SpawnRequest.WithTag): what they go for before they notice the player
    // (raiders: the Farm; none = they roam where they are), whether they're elite whatever their kind's chance says (or never,
    // the Creature Lab's plain picks), and whether they arrive already knowing where the player is (the lab's arena spawns).
    public readonly struct SpawnOrders
    {
        public readonly TargetKind? Objective;
        public readonly bool Elite;
        public readonly bool Alerted;
        public readonly bool NeverElite;

        public SpawnOrders(TargetKind? objective, bool elite = false, bool alerted = false, bool neverElite = false)
        {
            Objective = objective;
            Elite = elite;
            Alerted = alerted;
            NeverElite = neverElite && !elite;
        }

        public static SpawnOrders Raid => new(TargetKind.Farm);
    }
}
