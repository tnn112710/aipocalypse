// One-off: measures what each clip of a model does (length, how far the body travels, how far the limbs reach, when the
// reach peaks), so designed moves can be checked against the clips without watching them.
//   EcoMotion.Run(listFile, outFile): list lines "id|prefab|clip token"
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class EcoMotion
{
    public static string Run(string listPath, string outPath)
    {
        var sb = new StringBuilder();
        foreach (string raw in File.ReadAllLines(listPath))
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#"))
                continue;
            string[] p = raw.Split('|');
            string id = p[0].Trim(), path = p[1].Trim(), token = p.Length > 2 ? p[2].Trim() : "";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            var clips = new List<AnimationClip>();
            for (int up = 0; up < 4 && clips.Count == 0 && folder.Count(c => c == '/') >= 3; up++)
            {
                clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                    .SelectMany(a => AssetDatabase.LoadAllAssetsAtPath(a).OfType<AnimationClip>()).Where(c => !c.name.StartsWith("__preview__"))
                    .Where(c => token.Length == 0 || AssetDatabase.GetAssetPath(c).IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                if (clips.Count == 0)
                    folder = Path.GetDirectoryName(folder).Replace('\\', '/');
            }
            var preview = new PreviewRenderUtility();
            try
            {
                GameObject instance = preview.InstantiatePrefabInScene(prefab);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var animator = instance.GetComponentInChildren<Animator>();
                if (animator == null) { sb.AppendLine(id + " | no animator"); continue; }
                Transform[] bones = animator.GetComponentsInChildren<Transform>().Where(t => t != animator.transform).ToArray();
                Transform space = animator.transform;
                float size = 1f;
                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>())
                    size = Mathf.Max(size, r.bounds.size.magnitude * 0.5f);
                sb.AppendLine($"## {id} bones {bones.Length} size {size.ToString("F1", CultureInfo.InvariantCulture)}");
                foreach (AnimationClip clip in clips.GroupBy(c => c.name).Select(g => g.First()).OrderBy(c => c.name))
                {
                    const int Steps = 24;
                    Vector3[] rest = null;
                    Vector3 avg0 = Vector3.zero;
                    float travel = 0f, up = 0f, down = 0f, limb = 0f, reach = 0f, reachTime = 0f, reach0 = 0f;
                    for (int s = 0; s <= Steps; s++)
                    {
                        float t = clip.length * s / Steps;
                        clip.SampleAnimation(animator.gameObject, t);
                        var pos = new Vector3[bones.Length];
                        Vector3 avg = Vector3.zero;
                        for (int b = 0; b < bones.Length; b++)
                        {
                            pos[b] = space.parent != null ? space.parent.InverseTransformPoint(bones[b].position) : bones[b].position;
                            avg += pos[b];
                        }
                        avg /= bones.Length;
                        float forward = float.MinValue;
                        for (int b = 0; b < bones.Length; b++)
                            forward = Mathf.Max(forward, pos[b].z - avg.z);
                        if (s == 0) { rest = pos; avg0 = avg; reach0 = forward; continue; }
                        Vector3 d = avg - avg0;
                        travel = Mathf.Max(travel, new Vector2(d.x, d.z).magnitude);
                        up = Mathf.Max(up, d.y); down = Mathf.Min(down, d.y);
                        for (int b = 0; b < bones.Length; b++)
                            limb = Mathf.Max(limb, ((pos[b] - avg) - (rest[b] - avg0)).magnitude);
                        if (forward - reach0 > reach) { reach = forward - reach0; reachTime = t; }
                    }
                    string F(float v) => v.ToString("F2", CultureInfo.InvariantCulture);
                    sb.AppendLine($"{clip.name} | len {F(clip.length)} | loop {(clip.isLooping ? 1 : 0)} | travel {F(travel)} | up {F(up)} down {F(down)} | limb {F(limb)} | reach +{F(reach)} at {F(reachTime)} | events {clip.events.Length}");
                }
            }
            finally
            {
                preview.Cleanup();
            }
        }
        File.WriteAllText(outPath, sb.ToString());
        return "ok";
    }
}
