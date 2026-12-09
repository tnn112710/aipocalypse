using System.Text;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.NavigationSystem;
using UnityEditor;
using UnityEngine;

// Tries the big-body foundations on the lab's Kobold Warchief (a 1.35 × Knight variant) until a real big creature exists:
// Large body size (its own graph), slow turns, steps that shake the camera, and a breakable sword arm that takes the
// Overhead smash away and makes it reel.
// Run: unity command script run --file AgentScripts/Enemies/BigBodyTrial.cs --entry BigBodyTrial.Apply
public static class BigBodyTrial
{
    const string Folder = "Assets/_Game/Content/Enemies/KoboldWarchief/";

    public static string Apply()
    {
        var report = new StringBuilder();
        var kind = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Folder + "KoboldWarchief.asset");
        kind.Size = BodySize.Large;
        kind.TurnSpeed = 140f;
        kind.StepShake = 0.12f;
        kind.StepShakeRadius = 12f;
        EditorUtility.SetDirty(kind);
        AssetDatabase.SaveAssetIfDirty(kind);
        report.Append("Warchief: Large, turns 140 deg/s, step shake 0.12 within 12 m; ");

        string path = Folder + "KoboldWarchief.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        Animator animator = root.GetComponentInChildren<Animator>(true);
        Transform arm = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightLowerArm) : null;
        if (arm == null)
        {
            PrefabUtility.UnloadPrefabContents(root);
            return report.Append("no right forearm bone").ToString();
        }
        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        Transform found = arm.Find("SwordArm");
        GameObject holder = found != null ? found.gameObject : new GameObject("SwordArm");
        holder.transform.SetParent(arm, false);
        holder.layer = root.layer;
        Vector3 end = hand != null ? arm.InverseTransformPoint(hand.position) : Vector3.up * 0.25f;
        if (!holder.TryGetComponent(out CapsuleCollider capsule))
            capsule = holder.AddComponent<CapsuleCollider>();
        capsule.center = end * 0.5f;
        capsule.radius = 0.09f;
        capsule.height = end.magnitude + 0.18f;
        capsule.direction = Mathf.Abs(end.x) > Mathf.Abs(end.y) ? (Mathf.Abs(end.x) > Mathf.Abs(end.z) ? 0 : 2) : (Mathf.Abs(end.y) > Mathf.Abs(end.z) ? 1 : 2);
        if (!holder.TryGetComponent(out Hitbox box))
            box = holder.AddComponent<Hitbox>();
        box.Configure(HitZone.Limb, 1f, false);
        if (!holder.TryGetComponent(out BreakablePart part))
            part = holder.AddComponent<BreakablePart>();
        part.Configure(220f, null, new PartBreak { Stagger = 2.5f, SpeedMultiplier = 1f, DisablesAttacks = new[] { "Overhead smash" } });
        string bone = arm.name;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        report.Append($"sword arm part on {bone} (220 HP, reels 2.5 s, loses Overhead smash)");
        return report.ToString();
    }
}
