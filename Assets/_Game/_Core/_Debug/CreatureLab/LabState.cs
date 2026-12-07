using MB13.Aipocalypse.Core.EnemySystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.Debugging
{
    public enum LabVariant
    {
        Normal,
        Elite,
        // Spawns as Elite until Champions exist (roadmap Phase 12).
        Champion,
    }

    // What the Creature Lab spawns next: how many, which variant, and how many may be alive at once.
    public sealed class LabState
    {
        public const int MaxCount = 20;
        int _count = 1;

        public int Count
        {
            get => _count;
            set => _count = Mathf.Clamp(value, 1, MaxCount);
        }

        public LabVariant Variant { get; set; }
        // The last fight's card (lab.again).
        public EnemySpawnCard Last { get; set; }
        public int AliveCap { get; } = 20;

        // How many of Count fit beside `alive` enemies under the cap.
        public int Allowed(int alive) => Mathf.Clamp(AliveCap - alive, 0, Count);
    }
}
