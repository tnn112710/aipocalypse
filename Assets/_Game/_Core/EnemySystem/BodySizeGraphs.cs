using System.Collections.Generic;
using MB13.Aipocalypse.Core.NavigationSystem;
using Pathfinding;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Graphs for big bodies (EnemySystemSettings.BodyRadius): in a scene whose first graph is a grid (the prototypes), each size
    // the scene lacks gets a copy walkable for its width (a wider collision capsule), scanned once at startup. A recast map
    // (WorldMap, kilometres) bakes its own instead, named BodyGraphs.Name(size) (a scan there would take seconds); until it
    // does, big kinds walk its normal graph. Enemies of a size path only on its graph (EnemyMover).
    public sealed class BodySizeGraphs : IStartable
    {
        readonly AstarPath _astar;
        readonly EnemySystemSettings _settings;

        public BodySizeGraphs(AstarPath astar, EnemySystemSettings settings)
        {
            _astar = astar;
            _settings = settings;
        }

        public void Start()
        {
            if (_astar == null || _astar.data == null || _settings == null || _settings.BodyRadius.Count == 0)
                return;
            NavGraph source = null;
            foreach (NavGraph graph in _astar.data.graphs)
                if (graph != null && !BodyGraphs.IsSizeGraph(graph))
                {
                    source = graph;
                    break;
                }
            if (source is not GridGraph)
                return;
            var added = new List<NavGraph>();
            foreach (KeyValuePair<BodySize, float> size in _settings.BodyRadius)
            {
                if (size.Key == BodySize.Normal || size.Value <= 0f || Find(BodyGraphs.Name(size.Key)) != null)
                    continue;
                NavGraph copy = _astar.data.DuplicateGraph(source);
                copy.name = BodyGraphs.Name(size.Key);
                Widen((GridGraph)copy, size.Value);
                added.Add(copy);
            }
            if (added.Count > 0)
                _astar.Scan(added.ToArray());
        }

        NavGraph Find(string name)
        {
            foreach (NavGraph graph in _astar.data.graphs)
                if (graph != null && graph.name == name)
                    return graph;
            return null;
        }

        // Diameter is in node sizes; the capsule is lifted by its radius so its round bottom clears the ground.
        static void Widen(GridGraph grid, float radius)
        {
            grid.collision.diameter = Mathf.Max(grid.collision.diameter, 2f * radius / Mathf.Max(grid.nodeSize, 0.01f));
            grid.collision.collisionOffset = Mathf.Max(grid.collision.collisionOffset, radius + 0.1f);
            grid.collision.height = Mathf.Max(grid.collision.height, 2f * radius);
        }
    }
}
