// Builds the Mushroom Forest creatures as fightable enemies, from the WanderCapsule enemy contract like BuildGoblin: a
// model prefab per creature (the vendor model with its scripts and controller taken off, Built-in materials swapped for URP
// copies), its definition (stats), melee tuning, sound set, entity prefab (hit colliders, critical head, Melee subtree) and
// spawn card, listed in both settings assets. Basic melee only: chase and swing with its own clips. Each creature's own
// moves (charges, spores, webs, leaps, phases) come with its phase of docs/superpowers/plans/2026-12-07-mushroom-forest-enemies.md.
// Order:
//   1. unity command script run --file AgentScripts/Characters/Creatures/BuildCreatures.cs --entry BuildCreatures.Clips
//   2. CharacterKit.BuildLocomotionController for each AgentScripts/Characters/Creatures/<Name>.animspec.txt
//   3. unity command script run --file AgentScripts/Characters/Creatures/BuildCreatures.cs --entry BuildCreatures.All
// Re-running updates definitions, settings and cards, and upgrades existing prefabs in place (LoadPrefabContents keeps file
// IDs); model prefabs are only created when missing (their file IDs hold the entity's head hitbox override).
// Numbers: the "first guesses" of the movesets page (docs/research/enemy-ecosystem/movesets/data.py), Normal difficulty.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.SpawnSystem;
using Pathfinding;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BuildCreatures
{
    const string Enemies = "Assets/_Game/Content/Enemies";
    const string Template = Enemies + "/WanderCapsule/WanderCapsule.prefab";
    const string MeleeTree = Enemies + "/_Shared/Melee.asset";
    const string Data = "Assets/_Game/Data/Enemies";
    const string Lil = "Assets/_StoreAssets/Characters/Lil Pupinduy/Character/";
    const string DeskSpider = "Assets/_StoreAssets/Characters/DeskDragons/Spider_1/";
    const string Audio = "Assets/_Game/Data/Audio/";
    // User, 2026-12-07: five times the sheets' health (lab fights ended too fast to watch the behaviour).
    const float HealthScale = 5f;

    public sealed class Creature
    {
        public string Name, Vendor;
        public float Scale = 1f;
        // Where the model sits under the root (scale-1 units): the root is the creature's turning point and nav position.
        public Vector3 ModelOffset;
        // Root collider (scale-1, root space): direction 1 = Y (upright), 2 = Z (four legs and more).
        public int BodyAxis = 1;
        public Vector3 BodyCentre;
        public float BodyRadius, BodyLength; // BodyLength: end to end
        // The critical sphere: on this bone, its centre this far from the bone (scale-1, world axes in the bind pose).
        public string HeadBone;
        public Vector3 HeadOffset;
        public float HeadRadius;
        public float Health, Speed, Damage;
        public string Reaction = "Medium";
        public bool Elite = true;
        public float AppearTime = 0.5f;
        public int Fidgets, Deaths = 1, Attacks = 1;
        public Vector2Int Group = new(1, 1);
        // World metres (the agent's ground radius at its full size).
        public float AgentRadius = 0.5f, TurnSpeed = 600f;
        public bool PigVoice;
        public float StrideLength = 1.2f;
        // Melee (world metres and seconds). Inside Engage it sprints (Chase); creatures notice from farther than goblins (5 m).
        public float Range, Reach, Arc = 90f, Duration, HitTime, Cooldown, Engage = 16f, Approach, Chase, Hold;
    }

    // Movement multipliers turn the base (walk) speed into the approach and chase speeds the controllers' run thresholds
    // are set for (the animspec files).
    public static readonly Creature[] Kinds =
    {
        new()
        {
            // 1.4 times the pack's size, and Heavy: steady fire barely pushes it (user, 2026-12-08).
            Name = "Boar", Vendor = Lil + "Wild Boar Character/Prefabs/Wild Boar 1.prefab", Scale = 1.4f,
            BodyAxis = 2, BodyCentre = new(0f, 0.72f, -0.2f), BodyRadius = 0.38f, BodyLength = 1.3f,
            HeadBone = "head", HeadOffset = new(0f, 0f, 0.1f), HeadRadius = 0.26f,
            Health = 120f, Speed = 1f, Damage = 16f, Reaction = "Heavy", Fidgets = 2, Attacks = 2, AgentRadius = 0.7f, TurnSpeed = 360f,
            AppearTime = 0.8f, PigVoice = true, StrideLength = 1.4f,
            Range = 2f, Reach = 2.7f, Arc = 110f, Duration = 0.9f, HitTime = 0.4f, Cooldown = 0.8f, Approach = 2.5f, Chase = 4.5f, Hold = 3.2f,
        },
        new()
        {
            // The stand-in's root is at its hips: moved back so the root sits under its middle.
            Name = "Deer", Vendor = "Assets/_StoreAssets/Characters/Malbers Animations/Animals Packs/01 Forest Pack/Deer/Models/Poly Art/Deer.prefab",
            ModelOffset = new(0f, 0f, -0.69f),
            BodyAxis = 2, BodyCentre = new(0f, 1.05f, -0.2f), BodyRadius = 0.4f, BodyLength = 1.6f,
            HeadBone = "Head", HeadOffset = new(0f, 0f, 0.1f), HeadRadius = 0.22f,
            Health = 40f, Speed = 1.4f, Damage = 15f, Reaction = "Light", Fidgets = 2, Deaths = 2, Attacks = 1, TurnSpeed = 420f,
            AppearTime = 0.3f, StrideLength = 1.5f,
            Range = 1.8f, Reach = 2.6f, Duration = 1.27f, HitTime = 0.45f, Cooldown = 1f, Approach = 2f, Chase = 3.6f, Hold = 3.5f,
        },
        new()
        {
            Name = "Toadstool", Vendor = Lil + "Toadstool/Prefabs/Toadstool 1.prefab",
            BodyCentre = new(0f, 0.55f, 0f), BodyRadius = 0.4f, BodyLength = 1.1f,
            HeadBone = "head", HeadOffset = new(0f, 0.45f, 0f), HeadRadius = 0.6f,
            Health = 90f, Speed = 0.6f, Damage = 18f, Attacks = 2, AgentRadius = 0.6f, TurnSpeed = 360f,
            AppearTime = 0.3f, StrideLength = 0.8f,
            Range = 1.6f, Reach = 2.4f, Arc = 120f, Duration = 2f, HitTime = 1f, Cooldown = 0.6f, Approach = 3.3f, Chase = 5f, Hold = 3.5f,
        },
        new()
        {
            Name = "Mushroom", Vendor = Lil + "Mashroom Character/Prefabs/Mushroom_1.prefab",
            BodyCentre = new(0f, 0.4f, 0f), BodyRadius = 0.35f, BodyLength = 0.8f,
            HeadBone = "head", HeadOffset = new(0f, 0.45f, 0f), HeadRadius = 0.55f,
            Health = 50f, Speed = 0.6f, Damage = 8f, Reaction = "Light", Attacks = 2,
            AppearTime = 0.9f, StrideLength = 0.6f,
            Range = 1.3f, Reach = 2f, Arc = 100f, Duration = 2f, HitTime = 0.92f, Cooldown = 0.5f, Approach = 2.5f, Chase = 4f, Hold = 3f,
        },
        new()
        {
            Name = "CordycepsAnt", Vendor = Lil + "Cordyceps Ant/Prefabs/Ant_Cordyceps_1.prefab",
            BodyAxis = 2, BodyCentre = new(0f, 0.45f, -0.3f), BodyRadius = 0.25f, BodyLength = 0.9f,
            HeadBone = "head", HeadOffset = new(0f, 0.02f, 0.12f), HeadRadius = 0.18f,
            Health = 30f, Speed = 0.7f, Damage = 6f, Reaction = "Light", Fidgets = 1, Group = new(4, 6), AgentRadius = 0.45f,
            AppearTime = 0.3f, StrideLength = 0.5f,
            Range = 1.3f, Reach = 1.8f, Duration = 1.67f, HitTime = 1.3f, Cooldown = 0.6f, Approach = 2f, Chase = 3.1f, Hold = 3f,
        },
        new()
        {
            Name = "SpiderMinion", Vendor = Lil + "Enemy Creature/Prefabs/Spider_minion_V1.prefab",
            BodyAxis = 2, BodyCentre = new(0f, 0.5f, -0.25f), BodyRadius = 0.35f, BodyLength = 1f,
            HeadBone = "Head_M", HeadOffset = new(0f, 0f, 0.15f), HeadRadius = 0.18f,
            Health = 35f, Speed = 0.9f, Damage = 8f, Reaction = "Light", Fidgets = 1, Group = new(2, 3), AgentRadius = 0.6f,
            AppearTime = 0.8f, StrideLength = 0.5f,
            Range = 1.4f, Reach = 2f, Arc = 100f, Duration = 0.8f, HitTime = 0.35f, Cooldown = 0.7f, Approach = 1.8f, Chase = 2.9f, Hold = 3f,
        },
        new()
        {
            Name = "GiantMushroom", Vendor = Lil + "Giant Mushroom/Prefabs/Giant_Mushroom 1.prefab", Scale = 1.5f,
            BodyCentre = new(0f, 1f, 0f), BodyRadius = 0.7f, BodyLength = 2f,
            HeadBone = "head", HeadOffset = new(0f, 0.5f, 0f), HeadRadius = 1f,
            Health = 900f, Speed = 1.5f, Damage = 25f, Reaction = "Boss", Elite = false, Deaths = 2, Attacks = 3,
            AgentRadius = 1.5f, TurnSpeed = 120f, AppearTime = 0.3f, StrideLength = 2f,
            Range = 3.2f, Reach = 4.2f, Arc = 120f, Duration = 2f, HitTime = 1.13f, Cooldown = 1f, Engage = 15f, Approach = 1f, Chase = 1.6f, Hold = 5f,
        },
        new()
        {
            Name = "BroodMother", Vendor = DeskSpider + "Prefabs/Spider_1.prefab", Scale = 2.5f,
            BodyAxis = 2, BodyCentre = new(0f, 0.5f, -0.3f), BodyRadius = 0.38f, BodyLength = 1f,
            HeadBone = "Head_M", HeadOffset = new(0f, 0.05f, 0.05f), HeadRadius = 0.15f,
            Health = 800f, Speed = 1.6f, Damage = 15f, Reaction = "Boss", Elite = false,
            AgentRadius = 1.6f, TurnSpeed = 240f, AppearTime = 2f, StrideLength = 2f,
            Range = 2.8f, Reach = 3.6f, Arc = 110f, Duration = 1.96f, HitTime = 0.85f, Cooldown = 0.8f, Engage = 15f, Approach = 2f, Chase = 3.1f, Hold = 5f,
        },
    };

    // Step 1: clip copies the controllers need. Every Desk Dragons clip loops, a death must not.
    public static string Clips()
    {
        string folder = $"{Enemies}/BroodMother/Animations";
        Directory.CreateDirectory(folder);
        string path = $"{folder}/BroodMother_Death.anim";
        AnimationClip source = AssetDatabase.LoadAllAssetsAtPath(DeskSpider + "Meshes/Spider.fbx").OfType<AnimationClip>().First(c => c.name == "Death");
        var copy = Object.Instantiate(source);
        copy.name = "BroodMother_Death";
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(copy);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(copy, settings);
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing == null)
            AssetDatabase.CreateAsset(copy, path);
        else
        {
            EditorUtility.CopySerialized(copy, existing);
            AssetDatabase.SaveAssetIfDirty(existing);
        }
        return $"{path} ({new FileInfo(path).Length / 1024} KB)";
    }

    // Step 3.
    public static string All()
    {
        if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(MeleeTree) == null)
            return "no Melee subtree";
        var results = new List<string>();
        Scene active = SceneManager.GetActiveScene();
        Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(temp);
        try
        {
            foreach (Creature creature in Kinds)
                results.Add(Build(creature));
        }
        finally
        {
            if (active.IsValid())
                SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(temp, true);
        }
        results.Add(ListCards());
        return string.Join("\n", results);
    }

    static string Build(Creature c)
    {
        string folder = $"{Enemies}/{c.Name}";
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{folder}/{c.Name}.controller");
        if (controller == null)
            return $"{c.Name}: no controller (build AgentScripts/Characters/Creatures/{c.Name}.animspec.txt first)";
        GameObject model = ModelPrefab(c, folder);
        EnemyDefinition definition = Definition(c, folder);
        string path = $"{folder}/{c.Name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            CreateEntity(c, path, model);
        string upgraded = Upgrade(c, path, definition, controller);
        Card(c, folder, path);
        return upgraded;
    }

    // <Name>_Model.prefab: the vendor model, unpacked, with no scripts or controller, URP materials, culled off screen.
    static GameObject ModelPrefab(Creature c, string folder)
    {
        string path = $"{folder}/Model/{c.Name}_Model.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;
        Directory.CreateDirectory($"{folder}/Model");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(c.Vendor) ?? throw new Exception("missing " + c.Vendor));
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.name = $"{c.Name}_Model";
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        instance.transform.localScale = Vector3.one;
        foreach (MonoBehaviour script in instance.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
            Object.DestroyImmediate(script);
        var animator = instance.GetComponent<Animator>() ?? throw new Exception(c.Name + ": the Animator isn't on the model's root");
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullCompletely;
        foreach (SkinnedMeshRenderer skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            skin.updateWhenOffscreen = false;
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => Urp(m, folder)).ToArray();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
        Object.DestroyImmediate(instance);
        return saved;
    }

    static EnemyDefinition Definition(Creature c, string folder)
    {
        var melee = LoadOrCreate<MeleeSettings>($"{folder}/{c.Name}_Melee.asset");
        melee.AttackRange = c.Range;
        melee.HitReach = c.Reach;
        melee.HitArc = c.Arc;
        melee.AttackDuration = c.Duration;
        melee.HitTime = c.HitTime;
        melee.AttackCooldown = c.Cooldown;
        melee.EngageRadius = c.Engage;
        melee.ApproachSpeedMultiplier = c.Approach;
        melee.ChaseSpeedMultiplier = c.Chase;
        melee.HoldDistance = c.Hold;
        EditorUtility.SetDirty(melee);

        var sounds = LoadOrCreate<EnemySoundSet>($"{folder}/{c.Name}_Sounds.asset");
        var so = new SerializedObject(sounds);
        Sound(so, "Swing", "Enemies/Enemy_Swing");
        Sound(so, "Impact", "Enemies/Enemy_Impact");
        Sound(so, "Footstep", "Enemies/Enemy_Step_Grass");
        // Creature voices aren't picked yet (new BroAudio entries wait for the user); the boar borrows the farm pig's.
        Sound(so, "Attack", c.PigVoice ? "Animals/Pig_Startled" : null);
        Sound(so, "Hurt", c.PigVoice ? "Animals/Pig_Hurried" : null);
        Sound(so, "Death", c.PigVoice ? "Animals/Pig_Startled" : null);
        Sound(so, "Shout", c.PigVoice ? "Animals/Pig_Hurried" : null);
        so.FindProperty("StrideLength").floatValue = c.StrideLength;
        so.ApplyModifiedPropertiesWithoutUndo();

        var definition = LoadOrCreate<EnemyDefinition>($"{folder}/{c.Name}.asset");
        definition.SetBaseStat(EnemyStat.MaxHealth, c.Health * HealthScale);
        definition.SetBaseStat(EnemyStat.MoveSpeed, c.Speed);
        definition.SetBaseStat(EnemyStat.AttackDamage, c.Damage);
        definition.SetTargetWeight(TargetKind.Player, 1f);
        definition.AppearTime = c.AppearTime;
        definition.AppearJitter = 0.3f;
        definition.StopDistance = 0.3f;
        definition.GrassBendRadius = c.AgentRadius;
        definition.Elite = c.Elite ? AssetDatabase.LoadAssetAtPath<EliteSettings>($"{Data}/EliteSettings.asset") : null;
        definition.Reaction = Reaction(c.Reaction);
        definition.Wander = AssetDatabase.LoadAssetAtPath<WanderSettings>($"{Data}/WanderSettings.asset");
        definition.Melee = melee;
        definition.Animation = AssetDatabase.LoadAssetAtPath<EnemyAnimationSettings>($"{Data}/EnemyAnimationSettings.asset");
        definition.Sounds = sounds;
        EditorUtility.SetDirty(definition);
        foreach (ScriptableObject asset in new ScriptableObject[] { melee, sounds, definition })
            AssetDatabase.SaveAssetIfDirty(asset);
        return definition;
    }

    // The shared reaction settings with this weight class: Medium is the goblins' own asset, the others are copies of it.
    static EnemyReactionSettings Reaction(string weight)
    {
        string shared = $"{Data}/EnemyReactionSettings.asset";
        if (weight == "Medium")
            return AssetDatabase.LoadAssetAtPath<EnemyReactionSettings>(shared);
        string path = $"{Data}/EnemyReaction_{weight}.asset";
        if (AssetDatabase.LoadAssetAtPath<EnemyReactionSettings>(path) == null)
            AssetDatabase.CopyAsset(shared, path);
        var reaction = AssetDatabase.LoadAssetAtPath<EnemyReactionSettings>(path);
        reaction.Stagger = AssetDatabase.LoadAssetAtPath<StaggerProfile>($"{Data}/Stagger/{weight}.asset") ?? throw new Exception("no stagger profile " + weight);
        EditorUtility.SetDirty(reaction);
        AssetDatabase.SaveAssetIfDirty(reaction);
        return reaction;
    }

    static void Sound(SerializedObject set, string field, string entity)
    {
        SerializedProperty id = set.FindProperty(field) ?? throw new Exception("no sound field " + field);
        id.FindPropertyRelative("_entity").objectReferenceValue = entity == null ? null
            : AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{Audio}{entity}.asset") ?? throw new Exception("no sound " + entity);
    }

    // The capsule's working enemy (FollowerEntity, mover, tree, brain, collider, Enemy layer) with the model instead.
    static void CreateEntity(Creature c, string path, GameObject modelPrefab)
    {
        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Template));
        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        root.name = c.Name;
        Transform capsule = root.transform.Find("Capsule");
        if (capsule != null)
            Object.DestroyImmediate(capsule.gameObject);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
        model.name = "Model";
        SetLayer(model, root.layer);
        root.AddComponent<EnemyAnimator>();
        root.AddComponent<EnemyBody>();
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    // Seconds a hit stands it still when the Hit layer plays on the whole body (no mask), else 0: until its clip starts
    // blending out (CharacterKit's exit at 0.85), at most MaxHitHold (EnemyAnimator fades a longer clip out then).
    const float MaxHitHold = 0.5f;

    static float HitHold(RuntimeAnimatorController runtime)
    {
        if (runtime is not UnityEditor.Animations.AnimatorController controller)
            return 0f;
        UnityEditor.Animations.AnimatorControllerLayer hit = controller.layers.FirstOrDefault(l => l.name == "Hit");
        if (hit == null || hit.avatarMask != null)
            return 0f;
        float longest = hit.stateMachine.states.Select(s => s.state.motion as AnimationClip).Where(c => c != null).Select(c => c.length).DefaultIfEmpty(0f).Max();
        return Mathf.Min(Mathf.Round(longest * 0.85f * 100f) / 100f, MaxHitHold);
    }

    // Everything the builder owns on the entity, applied in place.
    static string Upgrade(Creature c, string path, EnemyDefinition definition, RuntimeAnimatorController controller)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.transform.localScale = Vector3.one * c.Scale;
            Transform model = root.transform.Find("Model");
            model.SetLocalPositionAndRotation(c.ModelOffset, Quaternion.identity);
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var enemyAnimator = new SerializedObject(root.GetComponent<EnemyAnimator>());
            enemyAnimator.FindProperty("_animator").objectReferenceValue = animator;
            enemyAnimator.FindProperty("_fidgets").intValue = c.Fidgets;
            enemyAnimator.FindProperty("_deaths").intValue = c.Deaths;
            enemyAnimator.FindProperty("_attacks").intValue = c.Attacks;
            enemyAnimator.FindProperty("_celebrations").intValue = 0;
            enemyAnimator.FindProperty("_sideDeaths").arraySize = 0;
            enemyAnimator.FindProperty("_hitHold").floatValue = HitHold(controller);
            enemyAnimator.ApplyModifiedPropertiesWithoutUndo();
            var body = new SerializedObject(root.GetComponent<EnemyBody>());
            body.FindProperty("_visual").objectReferenceValue = model;
            body.ApplyModifiedPropertiesWithoutUndo();
            var brain = new SerializedObject(root.GetComponent<EnemyBrain>());
            brain.FindProperty("_definition").objectReferenceValue = definition;
            brain.ApplyModifiedPropertiesWithoutUndo();
            var tree = new SerializedObject(root.GetComponent<Opsive.BehaviorDesigner.Runtime.BehaviorTree>());
            tree.FindProperty("m_Subtree").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MeleeTree);
            tree.FindProperty("m_GraphName").stringValue = "Melee";
            tree.ApplyModifiedPropertiesWithoutUndo();
            var follower = new SerializedObject(root.GetComponent<FollowerEntity>());
            // A* scales the shape (and speed: EnemyMover.AgentSpeed) by the body scale.
            follower.FindProperty("shape.radius").floatValue = c.AgentRadius / c.Scale;
            follower.FindProperty("movement.follower.rotationSpeed").floatValue = c.TurnSpeed;
            follower.FindProperty("movement.follower.maxRotationSpeed").floatValue = Mathf.Max(c.TurnSpeed, 180f);
            follower.FindProperty("movement.follower.maxOnSpotRotationSpeed").floatValue = Mathf.Max(c.TurnSpeed, 180f);
            follower.FindProperty("movement.debugFlags").intValue = 0;
            follower.ApplyModifiedPropertiesWithoutUndo();

            var capsule = root.GetComponent<CapsuleCollider>();
            capsule.direction = c.BodyAxis;
            capsule.center = c.BodyCentre;
            capsule.radius = c.BodyRadius;
            capsule.height = Mathf.Max(c.BodyLength, 2f * c.BodyRadius);
            Head(c, root, model);

            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            return saved ? $"{path}: {c.Health * HealthScale} hp, {c.Damage} dmg, chase {c.Speed * c.Chase:0.0} m/s" : "failed to save " + path;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // The critical sphere on the head bone (it follows the pose), placed from the bind pose.
    static void Head(Creature c, GameObject root, Transform model)
    {
        Transform head = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == c.HeadBone)
            ?? throw new Exception($"{c.Name}: no bone {c.HeadBone}");
        if (!head.TryGetComponent(out SphereCollider sphere))
            sphere = head.gameObject.AddComponent<SphereCollider>();
        sphere.center = head.InverseTransformPoint(head.position + root.transform.TransformVector(c.HeadOffset));
        sphere.radius = c.HeadRadius * c.Scale / Mathf.Max(0.0001f, head.lossyScale.x);
        if (!head.TryGetComponent(out Hitbox _))
            head.gameObject.AddComponent<Hitbox>();
        head.gameObject.layer = root.layer;
    }

    static void Card(Creature c, string folder, string prefabPath)
    {
        var card = LoadOrCreate<EnemySpawnCard>($"{folder}/{c.Name}_Card.asset");
        var so = new SerializedObject(card);
        SerializedProperty variants = so.FindProperty("_variants");
        variants.arraySize = 1;
        variants.GetArrayElementAtIndex(0).FindPropertyRelative("key").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<Spawnable>();
        variants.GetArrayElementAtIndex(0).FindPropertyRelative("value").floatValue = 1f;
        so.FindProperty("GroupSize").vector2IntValue = c.Group;
        so.FindProperty("Placement.FallBackToAnchor").boolValue = true;
        so.FindProperty("Placement.MaxSlope").floatValue = 90f;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(card);
    }

    static string ListCards()
    {
        var enemySettings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>($"{Data}/EnemySystemSettings.asset");
        var spawnSettings = AssetDatabase.LoadAssetAtPath<SpawnSystemSettings>("Assets/_Game/Data/Spawning/SpawnSystemSettings.asset");
        int added = 0;
        foreach (Creature c in Kinds)
        {
            var card = AssetDatabase.LoadAssetAtPath<EnemySpawnCard>($"{Enemies}/{c.Name}/{c.Name}_Card.asset");
            if (card == null)
                continue;
            if (!enemySettings.Cards.Contains(card))
            {
                enemySettings.Cards.Add(card);
                added++;
            }
            if (!spawnSettings.Cards.Contains(card))
                spawnSettings.Cards.Add(card);
        }
        EditorUtility.SetDirty(enemySettings);
        EditorUtility.SetDirty(spawnSettings);
        AssetDatabase.SaveAssetIfDirty(enemySettings);
        AssetDatabase.SaveAssetIfDirty(spawnSettings);
        return $"cards listed ({added} new)";
    }

    // A vendor material on a Built-in shader (magenta in URP) → a first-party URP copy in the creature's folder.
    static Material Urp(Material source, string folder)
    {
        if (source == null || source.shader == null)
            return source;
        string shader = source.shader.name;
        bool particle = shader.StartsWith("Particles/") || shader.StartsWith("Legacy Shaders/Particles");
        bool lit = !particle && (shader == "Standard" || shader.StartsWith("Legacy Shaders/"));
        if (!lit && !particle)
            return source;
        Directory.CreateDirectory($"{folder}/Materials");
        string path = $"{folder}/Materials/{source.name}_URP.mat";
        Material copy = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (copy == null)
        {
            copy = new Material(Shader.Find(particle ? "Universal Render Pipeline/Particles/Unlit" : "Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(copy, path);
        }
        copy.SetTexture("_BaseMap", source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null);
        copy.SetColor("_BaseColor", source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
        if (lit && source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap") != null)
        {
            copy.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
            copy.EnableKeyword("_NORMALMAP");
        }
        if (lit && source.IsKeywordEnabled("_EMISSION"))
        {
            copy.SetTexture("_EmissionMap", source.GetTexture("_EmissionMap"));
            copy.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
            copy.EnableKeyword("_EMISSION");
            copy.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(copy);
        AssetDatabase.SaveAssetIfDirty(copy);
        return copy;
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayer(child.gameObject, layer);
    }

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null)
            return asset;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }
}
