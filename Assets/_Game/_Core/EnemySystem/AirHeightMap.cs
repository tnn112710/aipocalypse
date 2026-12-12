using System.Collections.Generic;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // The height of whatever is under a point, trees and rocks included, on a coarse grid (150; like Horizon Zero Dawn's
    // air navigation): flyers keep their cruise height above it instead of pathing in 3D. Each cell is measured once, the
    // first time a flyer needs it (one sphere cast down), then read from the cache.
    public sealed class AirHeightMap
    {
        const float CellSize = 4f;
        const float CastFrom = 400f;
        const int MaxCells = 40000;
        readonly Dictionary<long, float> _cells = new();

        public int CachedCells => _cells.Count;

        // Top of the ground and anything solid within a cell of `point` (world y); `fallback` when nothing is under it.
        public float HeightAt(Vector3 point, LayerMask obstacles, float fallback)
        {
            int x = Mathf.FloorToInt(point.x / CellSize), z = Mathf.FloorToInt(point.z / CellSize);
            long key = ((long)x << 32) ^ (uint)z;
            if (_cells.TryGetValue(key, out float height))
                return height;
            if (_cells.Count >= MaxCells)
                _cells.Clear();
            var origin = new Vector3((x + 0.5f) * CellSize, CastFrom, (z + 0.5f) * CellSize);
            height = Physics.SphereCast(origin, CellSize * 0.5f, Vector3.down, out RaycastHit hit, CastFrom * 2f, obstacles, QueryTriggerInteraction.Ignore)
                ? hit.point.y : fallback;
            _cells[key] = height;
            return height;
        }

        // Forget the cache (the level changed: a tree fell, a building went up).
        public void Clear() => _cells.Clear();
    }
}
