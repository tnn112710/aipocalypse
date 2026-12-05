// One-off helper for the enemy ecosystem report: portraits and facts of installed creature models.
//   unity command script run --file <this> --entry EcoShots.Run --args '["<list.txt>","<outDir>"]'
// list.txt lines: id|prefab asset path|yaw|clip token (optional)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class EcoShots
{
    const int Size = 512;

    public static string Run(string listPath, string outDir)
    {
        Directory.CreateDirectory(outDir);
        var sb = new StringBuilder("[\n");
        int ok = 0, bad = 0;
        foreach (string raw in File.ReadAllLines(listPath))
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#"))
                continue;
            string[] p = raw.Split('|');
            string id = p[0].Trim(), path = p[1].Trim();
            float yaw = p.Length > 2 && p[2].Trim().Length > 0 ? float.Parse(p[2], CultureInfo.InvariantCulture) : 25f;
            string token = p.Length > 3 ? p[3].Trim() : "";
            try
            {
                sb.Append(One(id, path, yaw, token, outDir, p.Length > 4 ? p[4].Trim() : "")).Append(",\n");
                ok++;
            }
            catch (Exception ex)
            {
                sb.Append($"{{\"id\":\"{id}\",\"error\":\"{Esc(ex.Message)}\"}},\n");
                bad++;
            }
        }
        sb.Append("null]\n");
        File.WriteAllText(Path.Combine(outDir, "info.json"), sb.ToString());
        return $"ok {ok} bad {bad}";
    }

    static string One(string id, string path, float yaw, string token, string outDir, string clipPath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            throw new Exception("no prefab " + path);

        // Clips: walk up from the prefab folder until a folder holds clips.
        string folder = Path.GetDirectoryName(path).Replace('\\', '/');
        var clips = new List<AnimationClip>();
        for (int up = 0; up < 4 && clips.Count == 0 && folder.Count(c => c == '/') >= 3; up++)
        {
            clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .SelectMany(a => AssetDatabase.LoadAllAssetsAtPath(a).OfType<AnimationClip>())
                .Where(c => !c.name.StartsWith("__preview__"))
                .Where(c => token.Length == 0 || AssetDatabase.GetAssetPath(c).IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0 || c.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            if (clips.Count == 0)
                folder = Path.GetDirectoryName(folder).Replace('\\', '/');
        }
        AnimationClip idle = clips.Where(c => c.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0)
            .OrderBy(c => c.name.IndexOf("battle", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0).ThenBy(c => c.name.Length).FirstOrDefault();

        if (clipPath.Length > 0)
            idle = AssetDatabase.LoadAllAssetsAtPath(clipPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__")) ?? idle;

        var preview = new PreviewRenderUtility();
        var temp = new List<Material>();
        try
        {
            GameObject instance = preview.InstantiatePrefabInScene(prefab);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 0;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f + yaw, 0f));
            var animator = instance.GetComponentInChildren<Animator>();
            if (animator != null && !animator.hasTransformHierarchy)
                AnimatorUtility.DeoptimizeTransformHierarchy(animator.gameObject);
            // Built-in Standard materials draw magenta in URP: show them through a throwaway URP Lit copy.
            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || m.shader == null || (m.shader.name != "Standard" && m.shader.name != "Standard (Specular setup)"))
                        continue;
                    var lit = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    if (m.HasProperty("_MainTex")) lit.SetTexture("_BaseMap", m.GetTexture("_MainTex"));
                    if (m.HasProperty("_Color")) lit.SetColor("_BaseColor", m.GetColor("_Color"));
                    if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null) { lit.SetTexture("_BumpMap", m.GetTexture("_BumpMap")); lit.EnableKeyword("_NORMALMAP"); }
                    lit.SetFloat("_Smoothness", 0.35f);
                    temp.Add(lit);
                    mats[i] = lit;
                    changed = true;
                }
                if (changed)
                    r.sharedMaterials = mats;
            }
            bool human = animator != null && animator.avatar != null && animator.avatar.isHuman;
            bool posed = false;
            if (idle != null && animator != null)
            {
                try
                {
                    idle.SampleAnimation(animator.gameObject, Mathf.Min(0.2f, idle.length * 0.5f));
                    posed = true;
                }
                catch (Exception) { }
                // A clip with root curves resets the root: face the camera again.
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f + yaw, 0f));
            }
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)).ToArray();
            // Only the first LOD of each LODGroup.
            foreach (LODGroup group in instance.GetComponentsInChildren<LODGroup>())
            {
                LOD[] lods = group.GetLODs();
                for (int i = 1; i < lods.Length; i++)
                    foreach (Renderer r in lods[i].renderers)
                        if (r != null && !lods[0].renderers.Contains(r))
                            r.enabled = false;
            }
            renderers = renderers.Where(r => r.enabled).ToArray();
            if (renderers.Length == 0)
                throw new Exception("no renderers");
            foreach (SkinnedMeshRenderer smr in renderers.OfType<SkinnedMeshRenderer>())
                smr.updateWhenOffscreen = true;
            Bounds bounds = renderers[0].bounds;
            long tris = 0, verts = 0;
            var shaders = new HashSet<string>();
            foreach (Renderer r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                Mesh mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh != null)
                {
                    verts += mesh.vertexCount;
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        tris += mesh.GetIndexCount(i) / 3;
                }
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.shader != null)
                        shaders.Add(m.shader.name);
            }

            Camera camera = preview.camera;
            camera.fieldOfView = 26f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.20f, 0.24f, 0.26f);
            float radius = Mathf.Max(bounds.extents.magnitude * 0.62f, 0.15f);
            float distance = radius / Mathf.Sin(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            camera.transform.position = bounds.center + new Vector3(0f, radius * 0.30f, -distance);
            camera.transform.LookAt(bounds.center);

            Light sun = preview.lights[0];
            sun.intensity = 1.35f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.transform.rotation = Quaternion.Euler(40f, 35f, 0f);
            preview.lights[1].intensity = 0.45f;
            preview.lights[1].transform.rotation = Quaternion.Euler(10f, -140f, 0f);
            preview.ambientColor = new Color(0.42f, 0.46f, 0.52f);

            preview.BeginStaticPreview(new Rect(0, 0, Size, Size));
            preview.Render(true);
            Texture2D image = preview.EndStaticPreview();
            File.WriteAllBytes(Path.Combine(outDir, id + ".png"), image.EncodeToPNG());
            Object.DestroyImmediate(image);

            string clipNames = string.Join(";", clips.Select(c => c.name).Distinct().OrderBy(n => n).Take(70));
            return "{" +
                   $"\"id\":\"{id}\",\"path\":\"{Esc(path)}\",\"h\":{F(bounds.size.y)},\"w\":{F(bounds.size.x)},\"l\":{F(bounds.size.z)}," +
                   $"\"tris\":{tris},\"verts\":{verts},\"human\":{(human ? "true" : "false")},\"hasAnimator\":{(animator != null ? "true" : "false")},\"posed\":{(posed ? "true" : "false")}," +
                   $"\"idle\":\"{Esc(idle != null ? idle.name : "")}\",\"clipCount\":{clips.Select(c => c.name).Distinct().Count()},\"clipFolder\":\"{Esc(folder)}\"," +
                   $"\"shaders\":\"{Esc(string.Join(";", shaders))}\",\"clips\":\"{Esc(clipNames)}\"" + "}";
        }
        finally
        {
            preview.Cleanup();
            foreach (Material m in temp)
                Object.DestroyImmediate(m);
        }
    }

    static string F(float v) => v.ToString("F2", CultureInfo.InvariantCulture);
    static string Esc(string s) => (s ?? "").Replace("\\", "/").Replace("\"", "'").Replace("\n", " ").Replace("\r", "");
}
