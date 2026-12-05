// Play mode, one-off: stands candidate creature models in the forest to judge them under the game's own light.
// Nothing is saved: the models live under a DontSave root and go when Play ends.
//   EcoStage.Stage(listFile, x, z, yaw): list lines "prefab path|scale|hover|clip token"; puts the player at (x, z) looking along yaw.
//   EcoStage.Hour(hour, settleSeconds): freezes the clock at that hour and waits for the look to settle.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.WorldTimeSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using VContainer;
using Object = UnityEngine.Object;

public static class EcoStage
{
    public static string Stage(string listPath, float x, float z, float yaw)
    {
        GameObject old = GameObject.Find("EcoStage");
        if (old != null)
            Object.Destroy(old);
        var root = new GameObject("EcoStage") { hideFlags = HideFlags.DontSave };
        Terrain terrain = Terrain.activeTerrain;
        Vector3 viewer = new Vector3(x, terrain.SampleHeight(new Vector3(x, 0f, z)), z);
        string[] lines = File.ReadAllLines(listPath).Where(l => l.Trim().Length > 0 && !l.StartsWith("#")).ToArray();
        var sb = new StringBuilder();
        for (int i = 0; i < lines.Length; i++)
        {
            string[] p = lines[i].Split('|');
            float scale = p.Length > 1 && p[1].Trim().Length > 0 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 1f;
            float hover = p.Length > 2 && p[2].Trim().Length > 0 ? float.Parse(p[2], CultureInfo.InvariantCulture) : 0f;
            float distance = p.Length > 3 && p[3].Trim().Length > 0 ? float.Parse(p[3], CultureInfo.InvariantCulture) : 9f;
            string token = p.Length > 4 ? p[4].Trim() : "";
            string clipPath = p.Length > 5 ? p[5].Trim() : "";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p[0].Trim());
            if (prefab == null)
            {
                sb.Append("missing " + p[0] + "; ");
                continue;
            }
            float t = lines.Length == 1 ? 0.5f : i / (float)(lines.Length - 1);
            float angle = Mathf.Lerp(-36f, 36f, t);
            Vector3 dir = Quaternion.Euler(0f, yaw + angle, 0f) * Vector3.forward;
            Vector3 pos = viewer + dir * distance;
            pos.y = terrain.SampleHeight(pos) + hover;

            // Inactive holder: vendor and game scripts never wake before they are stripped.
            var holder = new GameObject(prefab.name);
            holder.transform.SetParent(root.transform, false);
            holder.SetActive(false);
            GameObject instance = Object.Instantiate(prefab, holder.transform);
            foreach (MonoBehaviour mb in instance.GetComponentsInChildren<MonoBehaviour>(true))
                Object.DestroyImmediate(mb);
            foreach (Collider c in instance.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
            foreach (Rigidbody rb in instance.GetComponentsInChildren<Rigidbody>(true))
                Object.DestroyImmediate(rb);
            foreach (ParticleSystem ps in instance.GetComponentsInChildren<ParticleSystem>(true))
                ps.gameObject.SetActive(false);
            foreach (Transform tr in instance.GetComponentsInChildren<Transform>(true))
                tr.gameObject.layer = 0;
            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null || mat.shader == null || mat.shader.name != "Standard")
                        continue;
                    var lit = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    if (mat.HasProperty("_MainTex")) lit.SetTexture("_BaseMap", mat.GetTexture("_MainTex"));
                    if (mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") != null) { lit.SetTexture("_BumpMap", mat.GetTexture("_BumpMap")); lit.EnableKeyword("_NORMALMAP"); }
                    lit.SetFloat("_Smoothness", 0.35f);
                    mats[m] = lit;
                }
                r.sharedMaterials = mats;
            }
            holder.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-new Vector3(dir.x, 0f, dir.z)));
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = prefab.transform.localScale * scale;
            holder.SetActive(true);

            var animator = instance.GetComponentInChildren<Animator>();
            AnimationClip idle = FindIdle(p[0].Trim(), token, clipPath);
            if (animator != null && idle != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                AnimationPlayableUtilities.PlayClip(animator, idle, out PlayableGraph graph);
            }
            sb.Append($"{prefab.name}@{pos.x:F0},{pos.y:F1},{pos.z:F0} idle={(idle ? idle.name : "-")}; ");
        }

        var player = Object.FindObjectsByType<MB13.Aipocalypse.Core.PlayerSystem.Player>().First();
        var cc = player.GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        player.transform.SetPositionAndRotation(viewer + Vector3.up * 0.1f, Quaternion.Euler(0f, yaw, 0f));
        if (cc) cc.enabled = true;
        const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        object look = player.GetType().GetField("_look", Private)?.GetValue(player);
        look?.GetType().GetField("_pitch", Private)?.SetValue(look, 2f);
        return $"viewer {viewer} | {sb}";
    }

    public static async Task<string> Hour(float hour, float settle)
    {
        var clock = Object.FindAnyObjectByType<GameLifetimeScope>().Container.Resolve<WorldClock>();
        clock.Freeze("EcoStage");
        clock.SetTime(WorldTime.At(clock.Now.Day, hour));
        await Task.Delay((int)(settle * 1000f));
        return $"clock {clock.Now} sun {RenderSettings.sun.intensity:F2}";
    }

    static AnimationClip FindIdle(string prefabPath, string token, string clipPath)
    {
        if (clipPath.Length > 0)
            return AssetDatabase.LoadAllAssetsAtPath(clipPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        string folder = Path.GetDirectoryName(prefabPath).Replace('\\', '/');
        for (int up = 0; up < 4 && folder.Count(c => c == '/') >= 3; up++)
        {
            List<AnimationClip> clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .SelectMany(a => AssetDatabase.LoadAllAssetsAtPath(a).OfType<AnimationClip>())
                .Where(c => !c.name.StartsWith("__preview__"))
                .Where(c => token.Length == 0 || AssetDatabase.GetAssetPath(c).IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0 || c.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            if (clips.Count > 0)
                return clips.Where(c => c.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0)
                    .OrderBy(c => c.name.IndexOf("battle", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0).ThenBy(c => c.name.Length).FirstOrDefault();
            folder = Path.GetDirectoryName(folder).Replace('\\', '/');
        }
        return null;
    }
}
