// One-off, edit mode: a top-down picture of part of the open map, for placing points of interest. Nothing is saved.
//   EcoMap.Top(png, centreX, centreZ, metres, pixels)
using System.IO;
using UnityEngine;

public static class EcoMap
{
    public static string Top(string png, float cx, float cz, float metres, int pixels)
    {
        var go = new GameObject("EcoMapCam") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        bool fog = RenderSettings.fog;
        var rt = new RenderTexture(pixels, pixels, 24, RenderTextureFormat.ARGB32);
        try
        {
            cam.orthographic = true;
            cam.orthographicSize = metres * 0.5f;
            cam.transform.SetPositionAndRotation(new Vector3(cx, 400f, cz), Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 600f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            RenderSettings.fog = false;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(pixels, pixels, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, pixels, pixels), 0, 0);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(png)));
            File.WriteAllBytes(png, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Terrain t = Terrain.activeTerrain;
            return $"ok {png} h(centre)={t.SampleHeight(new Vector3(cx, 0f, cz)):F1}";
        }
        finally
        {
            RenderSettings.fog = fog;
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(go);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
