using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// A humanoid locomotion clip's real ground speed and its own foot slide, measured from the feet with the clip's root motion
// applied: use the travel speed as the clip's `move` threshold in an animspec (CharacterKit.ClipInfo's averageSpeed
// under-reported the Kobolds' runs by ~20%). Slide: how fast the planted toe moves in the clip itself (0 = perfect).
//   unity command script run --file AgentScripts/Characters/ClipStride.cs --entry ClipStride.Measure
//     --args '["<model prefab>", "<fbx>", "Walk_Forward,Run_Forward"]'
public static class ClipStride
{
    public static string Measure(string prefabPath, string fbx, string clipsCsv)
    {
        var sb = new StringBuilder();
        var preview = new PreviewRenderUtility();
        try
        {
            GameObject go = preview.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var animator = go.GetComponent<Animator>();
            Transform lt = animator.GetBoneTransform(HumanBodyBones.LeftToes) ?? animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform rt = animator.GetBoneTransform(HumanBodyBones.RightToes) ?? animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var all = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().ToArray();
            foreach (string name in clipsCsv.Split(','))
            {
                AnimationClip clip = all.First(c => c.name == name);
                int n = 240;
                float dt = clip.length / n;
                var L = new Vector3[n + 1]; var R = new Vector3[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    go.transform.position = Vector3.zero;
                    clip.SampleAnimation(go, i * dt);
                    L[i] = lt.position; R[i] = rt.position;
                }
                float travel = (L[n].z - L[0].z) / clip.length;
                var slide = new List<float>();
                float floor = Mathf.Min(L.Min(p => p.y), R.Min(p => p.y));
                for (int i = 1; i <= n; i++)
                {
                    float low = Mathf.Min(L[i].y, R[i].y) - floor;
                    if (low > 0.06f) continue;
                    bool ld = L[i].y - floor < low + 0.03f && L[i - 1].y - floor < 0.06f;
                    bool rd = R[i].y - floor < low + 0.03f && R[i - 1].y - floor < 0.06f;
                    float s = float.MaxValue;
                    if (ld) s = Mathf.Min(s, new Vector2(L[i].x - L[i - 1].x, L[i].z - L[i - 1].z).magnitude / dt);
                    if (rd) s = Mathf.Min(s, new Vector2(R[i].x - R[i - 1].x, R[i].z - R[i - 1].z).magnitude / dt);
                    if (s < float.MaxValue) slide.Add(s);
                }
                slide.Sort();
                sb.AppendLine($"{name}: body travel {travel:0.00} m/s, planted-toe slide median {(slide.Count > 0 ? slide[slide.Count / 2] : -1):0.00} p90 {(slide.Count > 0 ? slide[(int)(slide.Count * 0.9f)] : -1):0.00} ({slide.Count}/{n} frames down)");
            }
        }
        finally { preview.Cleanup(); }
        return sb.ToString();
    }
}
