using MB13.Aipocalypse.Core.EnvironmentSystem;
using NUnit.Framework;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public sealed class GrassCoverTests
    {
        [Test]
        public void At_ReadsTheDetailDensityUnderThePoint()
        {
            var texture = new Texture2D(2, 2);
            var data = new TerrainData { heightmapResolution = 33, size = new Vector3(100f, 10f, 100f) };
            data.SetDetailResolution(64, 16);
            data.detailPrototypes = new[] { new DetailPrototype { prototypeTexture = texture, renderMode = DetailRenderMode.GrassBillboard } };
            var dense = new int[8, 8];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    dense[y, x] = 3;
            data.SetDetailLayer(0, 0, 0, dense);
            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.transform.position = new Vector3(1000f, 0f, 1000f);
            try
            {
                var cover = new GrassCover();
                Assert.AreEqual(0.5f, cover.At(new Vector3(1005f, 0f, 1005f), 6f), 1e-4f, "3 of a full 6");
                Assert.AreEqual(0f, cover.At(new Vector3(1080f, 0f, 1080f), 6f), "bare ground");
                Assert.AreEqual(0f, cover.At(new Vector3(-90000f, 0f, -90000f), 6f), "off the terrain");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(data);
                Object.DestroyImmediate(texture);
            }
        }
    }
}
