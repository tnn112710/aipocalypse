using System.Collections.Generic;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // The tree crowns of the scene on a grid (156): whether leaves hide a point from an eye above it, and how high the crowns
    // reach in a cell (flyers keep above them). Crowns come from TreeCrown components (EnemyInstaller collects them) and the
    // terrains' trees, read once.
    public sealed class CanopyMap
    {
        struct Crown
        {
            public Vector3 Centre;
            public float Radius, Bottom, Top;
        }

        const float CellSize = 8f;
        readonly EnemySystemSettings _settings;
        readonly List<Crown> _crowns = new();
        readonly Dictionary<long, List<int>> _grid = new();
        static readonly List<int> NoCrowns = new();
        bool _built;
        readonly List<TreeCrown> _sceneCrowns;

        public CanopyMap(EnemySystemSettings settings, List<TreeCrown> sceneCrowns)
        {
            _settings = settings;
            _sceneCrowns = sceneCrowns;
        }

        public int CrownCount
        {
            get
            {
                Build();
                return _crowns.Count;
            }
        }

        // Leaves between `eye` (above) and `point`: the eye is at least CanopyMinHeight above the point and the line from the
        // point up to it passes through a crown over the point.
        public bool Hides(Vector3 eye, Vector3 point)
        {
            if (_settings != null && (!_settings.Canopy || eye.y - point.y < _settings.CanopyMinHeight))
                return false;
            Build();
            List<int> cell = Cell(point);
            for (int i = 0; i < cell.Count; i++)
            {
                Crown crown = _crowns[cell[i]];
                if (point.y >= crown.Top || eye.y <= crown.Bottom)
                    continue;
                // Where the line crosses the middle of the crown.
                float mid = (Mathf.Max(crown.Bottom, point.y) + Mathf.Min(crown.Top, eye.y)) * 0.5f;
                float t = Mathf.InverseLerp(point.y, eye.y, mid);
                Vector3 at = Vector3.Lerp(point, eye, t);
                if (FlatMath.SqrDistance(at, crown.Centre) <= crown.Radius * crown.Radius)
                    return true;
            }
            return false;
        }

        // The highest crown top over `point`'s cell (world y), or `fallback`.
        public float TopAt(Vector3 point, float fallback)
        {
            Build();
            float top = fallback;
            List<int> cell = Cell(point);
            for (int i = 0; i < cell.Count; i++)
                top = Mathf.Max(top, _crowns[cell[i]].Top);
            return top;
        }

        List<int> Cell(Vector3 point) => _grid.TryGetValue(Key(point), out List<int> list) ? list : NoCrowns;

        static long Key(Vector3 point) => ((long)Mathf.FloorToInt(point.x / CellSize) << 32) ^ (uint)Mathf.FloorToInt(point.z / CellSize);

        void Build()
        {
            if (_built)
                return;
            _built = true;
            if (_sceneCrowns != null)
                foreach (TreeCrown crown in _sceneCrowns)
                    if (crown != null)
                        Add(new Crown { Centre = crown.transform.position, Radius = crown.Radius, Bottom = crown.Bottom, Top = crown.Top });
            foreach (Terrain terrain in Terrain.activeTerrains)
                AddTerrainTrees(terrain);
        }

        void AddTerrainTrees(Terrain terrain)
        {
            TerrainData data = terrain.terrainData;
            if (data == null)
                return;
            Vector3 size = data.size, origin = terrain.transform.position;
            TreePrototype[] prototypes = data.treePrototypes;
            var bounds = new Bounds[prototypes.Length];
            for (int i = 0; i < prototypes.Length; i++)
            {
                GameObject prefab = prototypes[i].prefab;
                Renderer renderer = prefab != null ? prefab.GetComponentInChildren<Renderer>() : null;
                bounds[i] = renderer != null ? renderer.bounds : new Bounds(Vector3.up * 4f, new Vector3(5f, 8f, 5f));
            }
            foreach (TreeInstance tree in data.treeInstances)
            {
                Bounds b = bounds[Mathf.Clamp(tree.prototypeIndex, 0, bounds.Length - 1)];
                Vector3 root = origin + Vector3.Scale(tree.position, size);
                float scale = tree.heightScale;
                Add(new Crown
                {
                    Centre = root,
                    Radius = Mathf.Max(b.extents.x, b.extents.z) * tree.widthScale,
                    Bottom = root.y + b.size.y * 0.35f * scale,
                    Top = root.y + b.max.y * scale,
                });
            }
        }

        void Add(Crown crown)
        {
            int index = _crowns.Count;
            _crowns.Add(crown);
            float r = crown.Radius;
            for (float x = crown.Centre.x - r; x <= crown.Centre.x + r + CellSize; x += CellSize)
                for (float z = crown.Centre.z - r; z <= crown.Centre.z + r + CellSize; z += CellSize)
                {
                    long key = Key(new Vector3(x, 0f, z));
                    if (!_grid.TryGetValue(key, out List<int> list))
                        _grid[key] = list = new List<int>(4);
                    if (!list.Contains(index))
                        list.Add(index);
                }
        }
    }
}
