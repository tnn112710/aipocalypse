using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Measures the Mushroom attack clips (NHance Nature Bundle) for their EnemyAttack timings: length, when each hand moves
// fastest (the blow, or the bow's release), when a hand is lowest (a ground slam lands), and how far the clip carries the
// hips (the lunge the body must make, since enemies don't use root motion).
// unity command script run --file AgentScripts/Characters/Mushrooms/MushroomClips.cs --entry MushroomClips.All
public static class MushroomClips
{
    const string Pack = "Assets/_StoreAssets/Characters/NHance/NatureBundle/";

    public static string All()
    {
        var report = new StringBuilder();
        Measure(report, "Meshes/MushroomMinion/MushroomMinion.fbx", "Prefabs/MushroomMinion/MushroomMinion_Fighter_Rd.prefab",
            "Combat_Unarmed_Attack", "Combat_Unarmed_Attack01", "Combat_Unarmed_Dodge", "Combat_Bow_Attack", "Combat_Bow_Dodge",
            "Combat_Unarmed_Hit", "Combat_Bow_Hit", "Combat_Stun", "Emote_Talk", "Jump_Start", "Death");
        Measure(report, "Meshes/MushroomGuardian/MushroomGuardian.fbx", "Prefabs/MushroomGuardian/MushroomGuardian_Or.prefab",
            "Combat_Unarmed_Attack", "Combat_Unarmed_Attack01", "Combat_Unarmed_Attack02", "Combat_Unarmed_Attack03",
            "Spell_Unarmed_Ground_Start", "Spell_Unarmed_Ground_End", "Spell_Unarmed_Up_Start", "Combat_Unarmed_Dodge", "Combat_Stun", "Death");
        return report.ToString();
    }

    static void Measure(StringBuilder report, string fbx, string prefabPath, params string[] clips)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(Pack + fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
        var preview = new PreviewRenderUtility();
        try
        {
            GameObject go = preview.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(Pack + prefabPath));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Animator animator = go.GetComponentInChildren<Animator>();
            Transform[] hands = { animator.GetBoneTransform(HumanBodyBones.RightHand), animator.GetBoneTransform(HumanBodyBones.LeftHand) };
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            foreach (string name in clips)
            {
                if (!all.TryGetValue(name, out AnimationClip clip))
                {
                    report.AppendLine($"{name}: missing");
                    continue;
                }
                const int steps = 60;
                var last = new Vector3[2];
                var fastest = new float[2];
                var at = new float[2];
                float lowest = float.MaxValue, lowAt = 0f, reach = 0f, reachAt = 0f;
                Vector3 firstHip = default;
                for (int i = 0; i <= steps; i++)
                {
                    float t = clip.length * i / steps;
                    clip.SampleAnimation(go, t);
                    if (i == 0)
                        firstHip = hips.position;
                    for (int h = 0; h < 2; h++)
                    {
                        Vector3 p = hands[h].position - go.transform.position;
                        if (i > 0 && (p - last[h]).magnitude > fastest[h])
                        {
                            fastest[h] = (p - last[h]).magnitude;
                            at[h] = t;
                        }
                        last[h] = p;
                        if (p.y < lowest)
                        {
                            lowest = p.y;
                            lowAt = t;
                        }
                        if (p.z > reach)
                        {
                            reach = p.z;
                            reachAt = t;
                        }
                    }
                }
                report.AppendLine($"{name}: {clip.length:0.00} s loop={clip.isLooping}; right hand fastest at {at[0]:0.00} s ({fastest[0] * steps / clip.length:0.0} m/s), " +
                    $"left at {at[1]:0.00} s ({fastest[1] * steps / clip.length:0.0} m/s); lowest hand {lowest:0.00} m at {lowAt:0.00} s; " +
                    $"furthest reach {reach:0.00} m at {reachAt:0.00} s; hips travel {(hips.position - firstHip).z:0.00} m");
            }
        }
        finally
        {
            preview.Cleanup();
        }
    }
}
