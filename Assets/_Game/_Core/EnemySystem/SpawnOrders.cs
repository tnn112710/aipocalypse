using MB13.Aipocalypse.Core.Entities;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What a spawner tells the enemies it brings (SpawnRequest.WithTag): what they go for before they notice the player
    // (raiders: the Farm; none = they roam where they are), whether they're elite whatever their kind's chance says, and
    // whether they arrive already knowing where the player is (the Creature Lab's arena spawns).
    public readonly struct SpawnOrders
    {
        public readonly TargetKind? Objective;
        public readonly bool Elite;
        public readonly bool Alerted;

        public SpawnOrders(TargetKind? objective, bool elite = false, bool alerted = false)
        {
            Objective = objective;
            Elite = elite;
            Alerted = alerted;
        }

        public static SpawnOrders Raid => new(TargetKind.Farm);
    }
}
