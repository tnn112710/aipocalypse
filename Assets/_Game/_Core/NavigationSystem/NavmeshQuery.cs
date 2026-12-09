using MB13.Aipocalypse.Core.SpawnSystem;
using Pathfinding;
using UnityEngine;

namespace MB13.Aipocalypse.Core.NavigationSystem
{
    // Navmesh questions on the scene's graph (the injected AstarPath, never AstarPath.active; its own graphs, not the big-body
    // ones: BodyGraphs); SpawnService asks them through INavmeshQuery to keep walkers on walkable, connected ground.
    public sealed class NavmeshQuery : INavmeshQuery
    {
        readonly AstarPath _astar;

        public NavmeshQuery(AstarPath astar) => _astar = astar;

        NearestNodeConstraint Ground => BodyGraphs.Walkable(_astar);

        // The closest walkable point within `maxDistance` (horizontally) of `point`.
        public bool TrySnap(Vector3 point, float maxDistance, out Vector3 snapped)
        {
            snapped = default;
            NNInfo nearest = _astar.GetNearest(point, Ground);
            if (nearest.node == null || FlatMath.SqrDistance(nearest.position, point) > maxDistance * maxDistance)
                return false;
            snapped = nearest.position;
            return true;
        }

        // Whether a walker could get from `from` to `to` (same connected area of the graph).
        public bool IsReachable(Vector3 from, Vector3 to)
        {
            NearestNodeConstraint ground = Ground;
            NNInfo a = _astar.GetNearest(from, ground);
            NNInfo b = _astar.GetNearest(to, ground);
            return a.node != null && b.node != null && PathUtilities.IsPathPossible(a.node, b.node);
        }
    }
}
