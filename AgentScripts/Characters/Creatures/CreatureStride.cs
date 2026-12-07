using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class CreatureStride
{
    const string L = "Assets/_StoreAssets/Characters/Lil Pupinduy/Character/";
    const string M = "Assets/_StoreAssets/Characters/Malbers Animations/Animals Packs/01 Forest Pack/Deer/";
    const int Samples = 120;
    static readonly (string prefab, string[] clips)[] Set =
    {
        (L+"Wild Boar Character/Prefabs/Wild Boar 1.prefab", new[]{L+"Wild Boar Character/Animations/Anim_Walk.fbx", L+"Wild Boar Character/Animations/Anim_Run.fbx"}),
        (M+"Models/Poly Art/Deer.prefab", new[]{M+"Anims/DWalk.anim", M+"Anims/DTrot.anim", M+"Anims/DRun.anim"}),
        (L+"Toadstool/Prefabs/Toadstool 1.prefab", new[]{L+"Toadstool/Animations/Anim_Walk.fbx", L+"Toadstool/Animations/Anim_Run.fbx"}),
        (L+"Mashroom Character/Prefabs/Mushroom_1.prefab", new[]{L+"Mashroom Character/Animations/Anim_Mushroom_Walk.fbx", L+"Mashroom Character/Animations/Anim_Mushroom_Run.fbx"}),
        (L+"Cordyceps Ant/Prefabs/Ant_Cordyceps_1.prefab", new[]{L+"Cordyceps Ant/Animations/Ant  Cordyceps/Anim_Walk.fbx", L+"Cordyceps Ant/Animations/Ant  Cordyceps/Anim_Run.fbx"}),
        (L+"Enemy Creature/Prefabs/Spider_minion_V1.prefab", new[]{L+"Enemy Creature/AnimationClips/Spider/Anim_Walk.fbx"}),
        (L+"Giant Mushroom/Prefabs/Giant_Mushroom 1.prefab", new[]{L+"Giant Mushroom/Animations/Anim_Walk.fbx", L+"Giant Mushroom/Animations/Anim_Run.fbx"}),
        ("Assets/_StoreAssets/Characters/DeskDragons/Spider_1/Prefabs/Spider_1.prefab", new[]{"Assets/_StoreAssets/Characters/DeskDragons/Spider_1/Meshes/Spider.fbx#Walk", "Assets/_StoreAssets/Characters/DeskDragons/Spider_1/Meshes/Spider.fbx#Run"}),
    };
    public static string Run()
    {
        var sb = new StringBuilder();
        foreach (var (prefab, clips) in Set)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
            try
            {
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                model.transform.localScale = Vector3.one;
                var an = model.GetComponentInChildren<Animator>();
                if (an != null && !an.hasTransformHierarchy) AnimatorUtility.DeoptimizeTransformHierarchy(an.gameObject);
                sb.Append(System.IO.Path.GetFileNameWithoutExtension(prefab) + ":");
                foreach (string c in clips)
                {
                    var parts = c.Split('#');
                    var all = AssetDatabase.LoadAllAssetsAtPath(parts[0]).OfType<AnimationClip>().Where(x => !x.name.StartsWith("__preview"));
                    var clip = parts.Length > 1 ? all.First(x => x.name == parts[1]) : all.First();
                    sb.Append($" [{clip.name} {clip.length:0.00}s {Measure(model, clip)}]");
                }
                sb.AppendLine();
            }
            finally { Object.DestroyImmediate(model); }
        }
        return sb.ToString();
    }
    static string Measure(GameObject model, AnimationClip clip)
    {
        Transform root = model.transform;
        Transform[] bones = model.GetComponentsInChildren<Transform>().Where(t => t != root && t.childCount <= 1 && t.GetComponent<Renderer>() == null).ToArray();
        var heights = new float[bones.Length, Samples];
        var forward = new float[bones.Length, Samples];
        float dt = clip.length / Samples;
        for (int s = 0; s < Samples; s++)
        {
            clip.SampleAnimation(model, s * dt);
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            for (int b = 0; b < bones.Length; b++)
            {
                Vector3 local = root.InverseTransformPoint(bones[b].position);
                heights[b, s] = local.y; forward[b, s] = local.z;
            }
        }
        var lows = Enumerable.Range(0, bones.Length).Select(b => Enumerable.Range(0, Samples).Min(s => heights[b, s])).ToArray();
        var highs = Enumerable.Range(0, bones.Length).Select(b => Enumerable.Range(0, Samples).Max(s => heights[b, s])).ToArray();
        var moving = Enumerable.Range(0, bones.Length).Where(b => highs[b] - lows[b] > 0.03f).ToList();
        if (moving.Count == 0) return "nothing moves";
        float floor = moving.Min(b => lows[b]);
        var legs = moving.Where(b => lows[b] < floor + 0.12f).ToList();
        var contact = new List<float>();
        for (int s = 0; s < Samples; s++)
        {
            int next = (s + 1) % Samples;
            int lowest = legs.OrderBy(b => heights[b, s]).First();
            if (heights[lowest, s] > floor + 0.05f) continue;
            float v = (forward[lowest, s] - forward[lowest, next]) / dt;
            if (Mathf.Abs(v) < 20f) contact.Add(v);
        }
        contact.Sort();
        // root drift: first vs last frame of the hips-ish (first child chain) bone
        return contact.Count > 0 ? $"foot {contact[contact.Count / 2]:0.00} m/s ({contact.Count}f, legs {legs.Count})" : "foot none";
    }
}
