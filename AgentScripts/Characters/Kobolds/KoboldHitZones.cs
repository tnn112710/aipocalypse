using System;
using System.Linq;
using System.Text;
using MB13.Aipocalypse.Core.Combat;
using UnityEditor;
using UnityEngine;

// Hit zones on the three Kobold prefabs (edit mode; idempotent), placed from the bind pose so they ride the bones:
//   body:  the root capsule, now from the hips up (the legs have their own)
//   legs:  a capsule on each upper and lower leg bone, Hitbox Limb ×0.75 (a leg hit can make it stumble: StaggerProfile)
//   head:  the critical sphere BuildKobolds.Head made, tagged Head
//   shield (Knight): a box on the shield mesh, Hitbox Armor ×0.2 + ArmorPlate (150): it holds the front until it breaks
// unity command script run --file AgentScripts/Characters/Kobolds/KoboldHitZones.cs --entry KoboldHitZones.All
public static class KoboldHitZones
{
    const string Enemies = "Assets/_Game/Content/Enemies/";
    const float HeadMultiplier = 2.5f;
    const float LimbMultiplier = 0.75f;
    const float ShieldMultiplier = 0.2f;
    const float ShieldHealth = 150f;
    const float BodyBottom = 0.62f;

    static readonly (string Name, float LegRadius)[] Kinds = { ("KoboldKnight", 0.1f), ("KoboldWarrior", 0.1f), ("KoboldThief", 0.08f) };

    public static string All()
    {
        var report = new StringBuilder();
        foreach (var (name, legRadius) in Kinds)
            report.AppendLine(Build(name, legRadius));
        return report.ToString();
    }

    static string Build(string name, float legRadius)
    {
        string path = $"{Enemies}{name}/{name}.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var report = new StringBuilder(name + ":");
            Animator animator = root.GetComponentInChildren<Animator>(true) ?? throw new Exception("no Animator");
            Transform Bone(string human)
            {
                string boneName = animator.avatar.humanDescription.human.FirstOrDefault(h => h.humanName == human).boneName;
                return string.IsNullOrEmpty(boneName) ? null : animator.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == boneName);
            }

            if (root.TryGetComponent(out CapsuleCollider body))
            {
                float top = body.center.y + body.height * 0.5f;
                body.height = Mathf.Max(top - BodyBottom, body.radius * 2f);
                body.center = new Vector3(body.center.x, BodyBottom + body.height * 0.5f, body.center.z);
                report.Append($" body {BodyBottom:0.00}-{top:0.00} m;");
            }

            foreach (string side in new[] { "Left", "Right" })
            {
                Transform upper = Bone(side + "UpperLeg"), lower = Bone(side + "LowerLeg"), foot = Bone(side + "Foot");
                if (upper == null || lower == null || foot == null)
                    throw new Exception($"no {side} leg bones");
                Limb(upper, lower.position, legRadius, root.layer);
                Limb(lower, foot.position, legRadius * 0.85f, root.layer);
            }
            report.Append(" legs;");

            Transform head = Bone("Head");
            if (head != null && head.TryGetComponent(out Hitbox headBox))
            {
                headBox.Configure(HitZone.Head, HeadMultiplier, true);
                EditorUtility.SetDirty(headBox);
                report.Append(" head;");
            }

            Transform socket = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "weapon_shield_socket");
            Renderer shield = socket != null ? socket.GetComponentsInChildren<Renderer>(true).FirstOrDefault() : null;
            if (shield != null)
            {
                GameObject plate = shield.gameObject;
                Mesh mesh = plate.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                if (!plate.TryGetComponent(out BoxCollider box))
                    box = plate.AddComponent<BoxCollider>();
                if (mesh != null)
                {
                    box.center = mesh.bounds.center;
                    box.size = mesh.bounds.size;
                }
                if (!plate.TryGetComponent(out Hitbox plateBox))
                    plateBox = plate.AddComponent<Hitbox>();
                plateBox.Configure(HitZone.Armor, ShieldMultiplier, false);
                if (!plate.TryGetComponent(out ArmorPlate armor))
                    armor = plate.AddComponent<ArmorPlate>();
                armor.Configure(ShieldHealth, plate);
                plate.layer = root.layer;
                EditorUtility.SetDirty(plate);
                report.Append($" shield plate {ShieldHealth} on {plate.name};");
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            return report.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // A capsule along `bone` to `end` (the next joint), on the bone so it follows the pose.
    static void Limb(Transform bone, Vector3 end, float radius, int layer)
    {
        if (!bone.TryGetComponent(out CapsuleCollider capsule))
            capsule = bone.gameObject.AddComponent<CapsuleCollider>();
        Vector3 local = bone.InverseTransformPoint(end);
        Vector3 abs = new(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
        capsule.direction = abs.x >= abs.y && abs.x >= abs.z ? 0 : abs.y >= abs.z ? 1 : 2;
        float scale = Mathf.Max(0.0001f, bone.lossyScale.x);
        float r = radius / scale;
        capsule.radius = r;
        capsule.center = local * 0.5f;
        capsule.height = local.magnitude + 2f * r;
        if (!bone.TryGetComponent(out Hitbox hitbox))
            hitbox = bone.gameObject.AddComponent<Hitbox>();
        hitbox.Configure(HitZone.Limb, LimbMultiplier, false);
        bone.gameObject.layer = layer;
        EditorUtility.SetDirty(bone.gameObject);
    }
}
