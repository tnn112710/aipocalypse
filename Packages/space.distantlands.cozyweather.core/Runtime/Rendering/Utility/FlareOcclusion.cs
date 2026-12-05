using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace DistantLands.Cozy
{
    public static class FlareOcclusion
    {
        public static Camera TargetCamera
        {
            get => s_TargetCamera;
            set
            {
                if (s_TargetCamera == value) return;
                s_TargetCamera = value;
                s_Entries.Clear();
            }
        }
        static Camera s_TargetCamera;
        const int PatchSize = 8;

        class Entry { public Vector2 uv; public float visibility = 1f; public bool inFlight; public int lastFrame; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => s_Entries.Clear();

        static readonly Dictionary<EntityId, Entry> s_Entries = new();
        static readonly List<EntityId> s_Stale = new();

        public static float GetFlareOcclusion(Vector3 screenPoint, EntityId key)
        {
            if (TargetCamera == null || !SystemInfo.supportsAsyncGPUReadback)
            {
                return 1f;
            }
            if (screenPoint.z <= 0f)
            {
                return 0f;
            }

            Entry e;
            if (!s_Entries.TryGetValue(key, out e))
            {
                e = new Entry();
                s_Entries.Add(key, e);
            }

            e.lastFrame = Time.frameCount;
            Rect pixelRect = TargetCamera.pixelRect;
            e.uv = new Vector2((screenPoint.x - pixelRect.x) / pixelRect.width,
                               (screenPoint.y - pixelRect.y) / pixelRect.height);
            return e.visibility;
        }

        internal static void IssueReadbacks(CommandBuffer cmd, Texture tex)
        {
            s_Stale.Clear();
            foreach (var kv in s_Entries)
                if (Time.frameCount - kv.Value.lastFrame > 5) s_Stale.Add(kv.Key);
            foreach (EntityId k in s_Stale) s_Entries.Remove(k);

            foreach (var e in s_Entries.Values)
            {
                if (e.inFlight) continue;
                int x = Mathf.Clamp((int)(e.uv.x * tex.width) - PatchSize / 2, 0, tex.width - PatchSize);
                int y = Mathf.Clamp((int)(e.uv.y * tex.height) - PatchSize / 2, 0, tex.height - PatchSize);

                e.inFlight = true;
                var entry = e;
                cmd.RequestAsyncReadback(tex, 0, x, PatchSize, y, PatchSize, 0, 1,
                    GraphicsFormat.R32G32B32A32_SFloat, req =>
                    {
                        entry.inFlight = false;
                        if (req.hasError) return;
                        var px = req.GetData<Vector4>();
                        float sum = 0f;
                        for (int i = 0; i < px.Length; i++) sum += px[i].w;
                        float raw = 1f - Mathf.Clamp01(sum / px.Length);
                        float t = 1f - Mathf.Exp(-30.0f * Time.deltaTime);
#if UNITY_EDITOR
                        if (!Application.isPlaying) t = 1f;
#endif
                        entry.visibility = Mathf.Lerp(entry.visibility, raw, t);
#if UNITY_EDITOR
                        if (!Application.isPlaying && EditorWindow.focusedWindow is SceneView sceneView &&
                            sceneView.camera == TargetCamera)
                        {
                            EditorApplication.QueuePlayerLoopUpdate();
                            sceneView.Repaint();
                        }
#endif
                    });
            }
        }
    }
}