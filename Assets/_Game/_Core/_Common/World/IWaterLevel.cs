using UnityEngine;

namespace MB13.Aipocalypse.Core.World
{
    // The water level over a point (SpawnSystem's WaterBodies registers the scene's): spawning under or above water, wading,
    // swimming dogs. Optional: without one, Water placement fails, Air flies over the ground only and nobody wades.
    public interface IWaterLevel
    {
        bool TryGetLevel(Vector3 point, out float level);
    }
}
