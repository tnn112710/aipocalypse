using MB13.Aipocalypse.Core.Entities;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What a spawner tells the enemies it brings (SpawnRequest.WithTag): what they go for before they notice the player
    // (raiders: the Farm; none = they roam where they are), whether they're elite whatever their kind's chance says (or never,
    // the Creature Lab's plain picks), whether they arrive already knowing where the player is, and their territory: the ground
    // (XZ) they wander in and hunt the player in, never chasing out of it (the lab's fight area); none = anywhere.
    public readonly struct SpawnOrders
    {
        public readonly TargetKind? Objective;
        public readonly bool Elite;
        public readonly bool Alerted;
        public readonly bool NeverElite;
        public readonly Bounds? Territory;

        public SpawnOrders(TargetKind? objective, bool elite = false, bool alerted = false, bool neverElite = false, Bounds? territory = null)
        {
            Objective = objective;
            Elite = elite;
            Alerted = alerted;
            NeverElite = neverElite && !elite;
            Territory = territory;
        }

        public bool InTerritory(Vector3 point) => Contains(Territory, point);

        // Whether `point` stands on the territory's ground (its height doesn't count); no territory holds everything.
        public static bool Contains(Bounds? territory, Vector3 point) =>
            territory is not { } t || (point.x >= t.min.x && point.x <= t.max.x && point.z >= t.min.z && point.z <= t.max.z);

        public static SpawnOrders Raid => new(TargetKind.Farm);
    }
}
