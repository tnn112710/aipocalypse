using System.Collections.Generic;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnvironmentSystem
{
    // How thick the terrain's detail vegetation (grass, ferns, flowers) grows at a point, 0..1: what a crouched player hides in.
    // Reads the detail density a tile at a time and keeps it, so a sample after the first visit costs a lookup.
    public sealed class GrassCover
    {
        const int Tile = 32;

        readonly List<Terrain> _terrains = new();
        readonly Dictionary<(TerrainData Data, int Tile), ushort[]> _tiles = new();

        // `fullDensity` = summed detail density (all layers, one detail cell) that counts as full cover.
        public float At(Vector3 position, float fullDensity)
        {
            Terrain terrain = TerrainAt(position);
            if (terrain == null || fullDensity <= 0f)
                return 0f;
            TerrainData data = terrain.terrainData;
            int width = data.detailWidth, height = data.detailHeight;
            if (width <= 0 || height <= 0)
                return 0f;
            Vector3 local = position - terrain.GetPosition();
            int x = Mathf.Clamp((int)(local.x / data.size.x * width), 0, width - 1);
            int y = Mathf.Clamp((int)(local.z / data.size.z * height), 0, height - 1);
            int tileX = x / Tile, tileY = y / Tile;
            int key = tileY * ((width + Tile - 1) / Tile) + tileX;
            if (!_tiles.TryGetValue((data, key), out ushort[] tile))
            {
                tile = Read(data, tileX * Tile, tileY * Tile, Mathf.Min(Tile, width - tileX * Tile), Mathf.Min(Tile, height - tileY * Tile));
                _tiles[(data, key)] = tile;
            }
            return Mathf.Clamp01(tile[(y - tileY * Tile) * Tile + (x - tileX * Tile)] / fullDensity);
        }

        // Forgets what it read (the terrain's details were changed).
        public void Clear() => _tiles.Clear();

        // Summed over the layers: in coverage mode each layer holds 0..255 (WorldMap: 34 layers, a meadow sums to ~300-600).
        static ushort[] Read(TerrainData data, int x0, int y0, int w, int h)
        {
            var tile = new ushort[Tile * Tile];
            int layers = data.detailPrototypes.Length;
            for (int layer = 0; layer < layers; layer++)
            {
                int[,] density = data.GetDetailLayer(x0, y0, w, h, layer);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        tile[y * Tile + x] = (ushort)Mathf.Min(ushort.MaxValue, tile[y * Tile + x] + density[y, x]);
            }
            return tile;
        }

        Terrain TerrainAt(Vector3 position)
        {
            Terrain.GetActiveTerrains(_terrains);
            foreach (Terrain terrain in _terrains)
            {
                if (terrain == null || terrain.terrainData == null)
                    continue;
                Vector3 local = position - terrain.GetPosition();
                Vector3 size = terrain.terrainData.size;
                if (local.x >= 0f && local.z >= 0f && local.x <= size.x && local.z <= size.z)
                    return terrain;
            }
            return null;
        }
    }
}
