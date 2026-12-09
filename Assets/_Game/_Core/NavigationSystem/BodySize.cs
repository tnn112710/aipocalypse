using Pathfinding;

namespace MB13.Aipocalypse.Core.NavigationSystem
{
    // How wide a walker is, for the ground it fits through: Normal walks the scene's own graphs (people, Kobolds, the dog);
    // Large (an ogre, a golem) and Huge (a giant, a boss) walk graphs of their own, eroded for their width (BodySizeGraphs).
    public enum BodySize
    {
        Normal,
        Large,
        Huge,
    }

    // Finds a body size's graph by name. The scene's own graphs are every graph not named for a size.
    public static class BodyGraphs
    {
        const string Prefix = "Body ";

        public static string Name(BodySize size) => Prefix + size;

        // Walkable nodes on the graphs a body of `size` walks (the scene's own for Normal: never a big body's graph).
        public static NearestNodeConstraint Walkable(AstarPath astar, BodySize size = BodySize.Normal)
        {
            NearestNodeConstraint constraint = NearestNodeConstraint.Walkable;
            constraint.graphMask = Mask(astar, size);
            return constraint;
        }

        public static bool IsSizeGraph(NavGraph graph) => graph != null && graph.name != null && graph.name.StartsWith(Prefix);

        // The graphs a body of `size` walks: its own size graph when the scene has one, else the scene's own graphs (never
        // another size's).
        public static GraphMask Mask(AstarPath astar, BodySize size)
        {
            NavGraph[] graphs = astar != null && astar.data != null ? astar.data.graphs : null;
            if (graphs == null)
                return GraphMask.everything;
            GraphMask own = new(0), normal = new(0);
            bool hasOwn = false, hasNormal = false;
            for (int i = 0; i < graphs.Length; i++)
            {
                NavGraph graph = graphs[i];
                if (graph == null)
                    continue;
                if (size != BodySize.Normal && graph.name == Name(size))
                {
                    own |= GraphMask.FromGraph(graph);
                    hasOwn = true;
                }
                else if (!IsSizeGraph(graph))
                {
                    normal |= GraphMask.FromGraph(graph);
                    hasNormal = true;
                }
            }
            return hasOwn ? own : hasNormal ? normal : GraphMask.everything;
        }
    }
}
