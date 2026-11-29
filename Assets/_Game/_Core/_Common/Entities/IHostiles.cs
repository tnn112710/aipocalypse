using UnityEngine;

namespace MB13.Aipocalypse.Core.Entities
{
    // The hostiles in play as others may show them (the minimap's enemy dots). EnemySystem's EnemyRegistry implements it; an
    // optional scene service: callers TryResolve it.
    public interface IHostiles
    {
        int Count { get; }
        // The `index`-th hostile's position; false while it's dead.
        bool TryGetPosition(int index, out Vector3 position);
    }
}
