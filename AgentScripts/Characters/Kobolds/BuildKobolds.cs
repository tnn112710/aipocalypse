// Builds the three Kobolds (NHance Kobold Pack) as fightable enemies on the current enemy system, from the WanderCapsule
// enemy contract: a model prefab per kind (the vendor model, its weapons swapped into the pack's own hand sockets), its
// definition (stats), melee tuning, sound set, entity prefab (hit colliders, critical head, Melee subtree) and spawn card,
// listed in both settings assets. Basic melee only (chase and swing with its own clips); each kind's own behaviour comes
// with the enemy rework.
// Order:
//   1. CharacterKit.BuildLocomotionController for each AgentScripts/Characters/Kobolds/<Name>.animspec.txt
//   2. unity command script run --file AgentScripts/Characters/Kobolds/BuildKobolds.cs --entry BuildKobolds.All
// The stats are tuned in the kind's ScriptableObjects (user, 2026-12-09), not here: <Name>.asset (health, walk speed,
// damage, appear time, reaction, loot), <Name>_Melee.asset (reach, swing timing, approach and chase speeds) and
// <Name>_Sounds.asset. The table below only seeds them when they are created; `--args '[true]'` writes it over them again.
// Keep the speeds inside the controller's gait bands (the animspec header; EnemyGaitTests checks).
// Re-running upgrades existing prefabs in place (LoadPrefabContents keeps file IDs); model prefabs are only created when
// missing (their file IDs hold the entity's head hitbox).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.LocalizationSystem;
using MB13.Aipocalypse.Editor.Localization;
using MB13.Aipocalypse.Core.SpawnSystem;
using Pathfinding;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BuildKobolds
{
    const string Enemies = "Assets/_Game/Content/Enemies";
    const string Template = Enemies + "/WanderCapsule/WanderCapsule.prefab";
    const string MeleeTree = Enemies + "/_Shared/Melee.asset";
    const string Data = "Assets/_Game/Data/Enemies";
    const string Pack = "Assets/_StoreAssets/Characters/NHance/Creatures/KoboldPack/";
    const string Audio = "Assets/_Game/Data/Audio/";
    const string Loot = "Assets/_Game/Data/Loot/EnemyLoot.asset";
    const string EyeMaterial = Enemies + "/_Shared/EyeGlow/EyeGlow_Kobold.mat";
    // The goblins' amber (HDR: it blooms at night).
    static readonly Color EyeColour = new(4f, 2.1f, 0.3f, 1f);

    public sealed class Kobold
    {
        public string Name, Vendor;
        // Weapons in the pack's hand sockets: (FBX, material, socket). The vendor prefabs differ per colour in what they
        // hold, so every socket is emptied first.
        public (string fbx, string material, string socket)[] Weapons = Array.Empty<(string, string, string)>();
        // Root collider (root space): an upright capsule from the feet that stops below the head sphere.
        public float BodyHeight = 1.45f, BodyRadius = 0.35f;
        // The critical sphere on the head bone, its centre this far from the bone (world axes in the bind pose).
        public Vector3 HeadOffset = new(0f, 0.05f, 0.06f);
        public float HeadRadius = 0.2f;
        // Night eyes (EnemyEyes): from the head bone to the point between the eyes, and the distance between them, both
        // measured from the eyelid bones (the dots sit a little in front of the eyes).
        public Vector3 EyeOffset;
        public float EyeSpacing;
        public float Health, Speed, Damage;
        public string Reaction = "Medium";
        public int Fidgets = 1, Deaths = 1, Attacks = 2;
        public float AgentRadius = 0.5f, TurnSpeed = 360f, StrideLength = 1.2f;
        // Degrees a second turning on the spot (A*'s on-spot rotation): slow enough for its legs to step round
        // (EnemyAnimationSettings.TurnStepSpeed plays the walk meanwhile).
        public float TurnInPlace = 180f;
        // Stands still while its roar plays (most of the clip: Emote_Roar is 2 s on the big two, 2.5 s on the Thief).
        public float AppearTime = 1.8f;
        // Melee (metres and seconds): the hit time is the weapon's fastest frame in the swing clips (measured on the sockets).
        public float Range, Reach, Arc = 90f, Duration, HitTime, Cooldown, Engage = 8f, Approach, Chase, Hold = 3.5f;
    }

    static readonly string[] Sockets = { "weapon_r_socket", "weapon_l_socket", "weapon_shield_socket" };

    static string Weapon(string name) => $"{Pack}Meshes/Weapons/{name}_Kobold.fbx";
    static string WeaponMaterial(string name, string colour) => $"{Pack}Materials/Weapons/M_{name}_Kobold_{colour}.mat";

    // First guesses for testing (user, 2026-12-09: wire the three into the current system, the rework comes after), the
    // seeds of the stat assets. The goblins they replace had 100 hp, 15 damage, 1.4 m/s walk and a 3.9 m/s chase.
    public static readonly Kobold[] Kinds =
    {
        new()
        {
            // The tank: sword and shield, slow and hard to push around.
            Name = "KoboldKnight", Vendor = Pack + "Prefabs/KoboldKnight/Kobold_Knight_Bk.prefab",
            Weapons = new[]
            {
                (Weapon("Sword_1H"), WeaponMaterial("Sword_1H", "Bk"), "weapon_r_socket"),
                (Weapon("Shield"), WeaponMaterial("Shield", "Bk"), "weapon_shield_socket"),
            },
            EyeOffset = new(0f, 0.07f, 0.13f), EyeSpacing = 0.24f,
            Health = 250f, Speed = 0.75f, Damage = 20f, Reaction = "Heavy", StrideLength = 1.3f, TurnSpeed = 300f,
            TurnInPlace = 150f,
            // Runs at you as soon as it knows you're there (user, 2026-12-09: no slow walking approach), 4 m/s.
            Range = 1.6f, Reach = 2.3f, Arc = 100f, Duration = 1f, HitTime = 0.28f, Cooldown = 1f, Approach = 5.33f, Chase = 5.33f,
        },
        new()
        {
            // The reach: a long spear that hits from farther than anything else, narrow and slow to recover.
            Name = "KoboldWarrior", Vendor = Pack + "Prefabs/KoboldWarrior/Kobold_Warrior_Rd.prefab",
            Weapons = new[] { (Weapon("Spear_2HL"), WeaponMaterial("Spear_2HL", "Rd"), "weapon_r_socket") },
            EyeOffset = new(0f, 0.045f, 0.175f), EyeSpacing = 0.19f,
            Health = 160f, Speed = 0.75f, Damage = 25f, StrideLength = 1.4f,
            // Runs at you as soon as it knows you're there, 4.5 m/s.
            Range = 2.4f, Reach = 3f, Arc = 60f, Duration = 1.33f, HitTime = 0.38f, Cooldown = 1.2f, Approach = 6f, Chase = 6f, Hold = 4.5f,
        },
        new()
        {
            // The rusher: a blade in each hand, fast, fragile and quick to swing again.
            Name = "KoboldThief", Vendor = Pack + "Prefabs/KoboldThief/Kobold_Thief_Gn.prefab",
            Weapons = new[]
            {
                (Weapon("Sword_1H"), WeaponMaterial("Sword_1H", "Gn"), "weapon_r_socket"),
                (Weapon("Sword_1H"), WeaponMaterial("Sword_1H", "Gn"), "weapon_l_socket"),
            },
            EyeOffset = new(0f, 0.08f, 0.16f), EyeSpacing = 0.29f,
            Health = 70f, Speed = 0.6f, Damage = 8f, Reaction = "Light", StrideLength = 1f, BodyRadius = 0.3f, TurnSpeed = 540f,
            AppearTime = 2.2f, TurnInPlace = 270f,
            // Runs at you as soon as it knows you're there, a 5 m/s scurry.
            Range = 1.4f, Reach = 2f, Arc = 120f, Duration = 1.23f, HitTime = 0.32f, Cooldown = 0.3f, Approach = 8.33f, Chase = 8.33f, Hold = 3f,
        },
    };

    // `reseed`: write the table's stats over the kinds' stat assets (otherwise only new assets get them).
    public static string All(bool reseed = false)
    {
        if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(MeleeTree) == null)
            return "no Melee subtree";
        var results = new List<string>();
        Scene active = SceneManager.GetActiveScene();
        Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(temp);
        try
        {
            foreach (Kobold kobold in Kinds)
                results.Add(Build(kobold, reseed));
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

    static string Build(Kobold k, bool reseed)
    {
        string folder = $"{Enemies}/{k.Name}";
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{folder}/{k.Name}.controller");
        if (controller == null)
            return $"{k.Name}: no controller (build AgentScripts/Characters/Kobolds/{k.Name}.animspec.txt first)";
        GameObject model = ModelPrefab(k, folder);
        EnemyDefinition definition = Definition(k, folder, reseed);
        string path = $"{folder}/{k.Name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            CreateEntity(k, path, model);
        string upgraded = Upgrade(k, path, definition, controller);
        Card(k, folder, path);
        return upgraded;
    }

    // <Name>_Model.prefab: the vendor model, unpacked, with no controller, culled off screen, holding its weapons.
    static GameObject ModelPrefab(Kobold k, string folder)
    {
        string path = $"{folder}/Model/{k.Name}_Model.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;
        Directory.CreateDirectory($"{folder}/Model");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(k.Vendor) ?? throw new Exception("missing " + k.Vendor));
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.name = $"{k.Name}_Model";
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        instance.transform.localScale = Vector3.one;
        foreach (MonoBehaviour script in instance.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
            Object.DestroyImmediate(script);
        var animator = instance.GetComponent<Animator>() ?? throw new Exception(k.Name + ": the Animator isn't on the model's root");
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullCompletely;
        foreach (SkinnedMeshRenderer skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            skin.updateWhenOffscreen = false;

        Transform[] bones = instance.GetComponentsInChildren<Transform>(true);
        foreach (Transform socket in bones.Where(t => Sockets.Contains(t.name)).ToArray())
            for (int i = socket.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(socket.GetChild(i).gameObject);
        bones = instance.GetComponentsInChildren<Transform>(true);
        foreach (var (fbx, material, socketName) in k.Weapons)
        {
            Transform socket = bones.FirstOrDefault(t => t != null && t.name == socketName) ?? throw new Exception($"{k.Name}: no socket {socketName}");
            var weapon = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx) ?? throw new Exception("missing " + fbx), socket);
            PrefabUtility.UnpackPrefabInstance(weapon, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            weapon.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            weapon.transform.localScale = Vector3.one;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(material) ?? throw new Exception("missing " + material);
            foreach (Renderer renderer in weapon.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = Enumerable.Repeat(mat, renderer.sharedMaterials.Length).ToArray();
            // Hits must reach the body, not stop on the weapon.
            foreach (Collider collider in weapon.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
        }
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path);
        Object.DestroyImmediate(instance);
        return saved;
    }

    // The kind's stat assets: created and seeded from the table, then left to the Inspector unless `reseed`.
    static EnemyDefinition Definition(Kobold k, string folder, bool reseed)
    {
        string definitionPath = $"{folder}/{k.Name}.asset";
        bool seed = reseed || AssetDatabase.LoadAssetAtPath<EnemyDefinition>(definitionPath) == null;
        if (!seed)
            return AssetDatabase.LoadAssetAtPath<EnemyDefinition>(definitionPath);

        var melee = LoadOrCreate<MeleeSettings>($"{folder}/{k.Name}_Melee.asset");
        melee.AttackRange = k.Range;
        melee.HitReach = k.Reach;
        melee.HitArc = k.Arc;
        melee.AttackDuration = k.Duration;
        melee.HitTime = k.HitTime;
        melee.AttackCooldown = k.Cooldown;
        melee.EngageRadius = k.Engage;
        melee.ApproachSpeedMultiplier = k.Approach;
        melee.ChaseSpeedMultiplier = k.Chase;
        melee.HoldDistance = k.Hold;
        EditorUtility.SetDirty(melee);

        var sounds = LoadOrCreate<EnemySoundSet>($"{folder}/{k.Name}_Sounds.asset");
        var so = new SerializedObject(sounds);
        Sound(so, "Swing", "Enemies/Enemy_Swing");
        Sound(so, "Impact", "Enemies/Enemy_Impact");
        Sound(so, "Footstep", "Enemies/Enemy_Step_Grass");
        // Placeholder voices: the goblins' (Kobold voices wait for the user: new BroAudio entries).
        Sound(so, "Attack", "Enemies/Goblin_Attack");
        Sound(so, "Hurt", "Enemies/Goblin_Hurt");
        Sound(so, "Death", "Enemies/Goblin_Death");
        Sound(so, "Shout", "Enemies/Goblin_Shout");
        so.FindProperty("StrideLength").floatValue = k.StrideLength;
        so.ApplyModifiedPropertiesWithoutUndo();

        var definition = LoadOrCreate<EnemyDefinition>(definitionPath);
        definition.SetBaseStat(EnemyStat.MaxHealth, k.Health);
        definition.SetBaseStat(EnemyStat.MoveSpeed, k.Speed);
        definition.SetBaseStat(EnemyStat.AttackDamage, k.Damage);
        definition.SetTargetWeight(TargetKind.Player, 1f);
        definition.AppearTime = k.AppearTime;
        definition.AppearJitter = 0.3f;
        definition.StopDistance = 0.3f;
        definition.GrassBendRadius = k.AgentRadius;
        definition.Elite = AssetDatabase.LoadAssetAtPath<EliteSettings>($"{Data}/EliteSettings.asset");
        definition.Reaction = Reaction(k.Reaction);
        definition.Wander = AssetDatabase.LoadAssetAtPath<WanderSettings>($"{Data}/WanderSettings.asset");
        definition.Melee = melee;
        definition.Animation = AssetDatabase.LoadAssetAtPath<EnemyAnimationSettings>($"{Data}/EnemyAnimationSettings.asset");
        definition.Sounds = sounds;
        definition.Loot = AssetDatabase.LoadAssetAtPath<LootTable>(Loot);
        EditorUtility.SetDirty(definition);
        foreach (ScriptableObject asset in new ScriptableObject[] { melee, sounds, definition })
            AssetDatabase.SaveAssetIfDirty(asset);
        return definition;
    }

    // The shared reaction settings with this weight class: Medium is the shared asset, the others are copies of it.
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
    static void CreateEntity(Kobold k, string path, GameObject modelPrefab)
    {
        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Template));
        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        root.name = k.Name;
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

    // Everything the builder owns on the entity, applied in place.
    static string Upgrade(Kobold k, string path, EnemyDefinition definition, RuntimeAnimatorController controller)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform model = root.transform.Find("Model");
            model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            var enemyAnimator = new SerializedObject(root.GetComponent<EnemyAnimator>());
            enemyAnimator.FindProperty("_animator").objectReferenceValue = animator;
            enemyAnimator.FindProperty("_fidgets").intValue = k.Fidgets;
            enemyAnimator.FindProperty("_deaths").intValue = k.Deaths;
            enemyAnimator.FindProperty("_attacks").intValue = k.Attacks;
            enemyAnimator.FindProperty("_celebrations").intValue = 1;
            enemyAnimator.FindProperty("_sideDeaths").arraySize = 0;
            enemyAnimator.FindProperty("_hitHold").floatValue = 0f;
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
            follower.FindProperty("shape.radius").floatValue = k.AgentRadius;
            follower.FindProperty("movement.follower.rotationSpeed").floatValue = k.TurnSpeed;
            follower.FindProperty("movement.follower.maxRotationSpeed").floatValue = Mathf.Max(k.TurnSpeed, 180f);
            follower.FindProperty("movement.follower.maxOnSpotRotationSpeed").floatValue = k.TurnInPlace;
            follower.FindProperty("movement.debugFlags").intValue = 0;
            follower.ApplyModifiedPropertiesWithoutUndo();

            var capsule = root.GetComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.center = new Vector3(0f, k.BodyHeight * 0.5f, 0f);
            capsule.radius = k.BodyRadius;
            capsule.height = k.BodyHeight;
            Head(k, root, model);
            LootBody(root);
            string eyes = Eyes(k, root);

            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            float chase = definition.BaseStat(EnemyStat.MoveSpeed) * definition.Melee.ChaseSpeedMultiplier;
            return saved ? $"{path}: {definition.BaseStat(EnemyStat.MaxHealth)} hp, {definition.BaseStat(EnemyStat.AttackDamage)} dmg, chase {chase:0.0} m/s; {eyes}" : "failed to save " + path;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // The critical sphere on the head bone (it follows the pose), placed from the bind pose.
    static void Head(Kobold k, GameObject root, Transform model)
    {
        Transform head = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "head")
            ?? throw new Exception($"{k.Name}: no head bone");
        if (!head.TryGetComponent(out SphereCollider sphere))
            sphere = head.gameObject.AddComponent<SphereCollider>();
        sphere.center = head.InverseTransformPoint(head.position + root.transform.TransformVector(k.HeadOffset));
        sphere.radius = k.HeadRadius / Mathf.Max(0.0001f, head.lossyScale.x);
        if (!head.TryGetComponent(out Hitbox _))
            head.gameObject.AddComponent<Hitbox>();
        head.gameObject.layer = root.layer;
    }

    // Glowing eyes at night (DAYNIGHT.md → Enemies at night): the kind's style on the shared Kobold eye material, dots placed
    // from the head bone.
    static string Eyes(Kobold k, GameObject root)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(EyeMaterial);
        if (material == null)
        {
            material = new Material(Shader.Find("Aipocalypse/Enemies/EnemyEyeGlow") ?? throw new Exception("no EnemyEyeGlow shader"));
            AssetDatabase.CreateAsset(material, EyeMaterial);
        }
        material.SetColor("_Color", EyeColour);
        material.SetFloat("_MinAngle", 0.005f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);

        var style = LoadOrCreate<EyeGlowStyle>($"{Data}/EyeGlow/{k.Name}Eyes.asset");
        style.Material = material;
        style.Offset = k.EyeOffset;
        style.Spacing = k.EyeSpacing;
        EditorUtility.SetDirty(style);
        AssetDatabase.SaveAssetIfDirty(style);

        if (!root.TryGetComponent(out EnemyEyes eyes))
            eyes = root.AddComponent<EnemyEyes>();
        var so = new SerializedObject(eyes);
        so.FindProperty("_style").objectReferenceValue = style;
        so.ApplyModifiedPropertiesWithoutUndo();
        return eyes.Place();
    }

    // The body is searched for its definition's loot (EnemyLoot) like InventorySetup.LootBody did for the goblins: a trigger
    // round it, enabled once it's dead, named "Kobold" in the Creatures table.
    static void LootBody(GameObject root)
    {
        Transform search = root.transform.Find("LootSearch");
        if (search == null)
        {
            search = new GameObject("LootSearch") { layer = 0 }.transform;
            search.SetParent(root.transform, false);
        }
        if (!search.TryGetComponent(out BoxCollider box))
            box = search.gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 0.35f, 0f);
        box.size = new Vector3(1.6f, 0.7f, 1.6f);
        box.enabled = false;
        if (!root.TryGetComponent(out LootContainer loot))
            loot = root.AddComponent<LootContainer>();
        var so = new SerializedObject(loot);
        LocalizationKit.Set(so.FindProperty("_label"), Loc.CreaturesTable, "enemy.kobold");
        so.FindProperty("_capacity").intValue = 6;
        so.FindProperty("_contents").ClearArray();
        so.FindProperty("_hideWhenEmpty").boolValue = true;
        so.FindProperty("_searchCollider").objectReferenceValue = box;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Card(Kobold k, string folder, string prefabPath)
    {
        var card = LoadOrCreate<EnemySpawnCard>($"{folder}/{k.Name}_Card.asset");
        var so = new SerializedObject(card);
        SerializedProperty variants = so.FindProperty("_variants");
        variants.arraySize = 1;
        variants.GetArrayElementAtIndex(0).FindPropertyRelative("key").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<Spawnable>();
        variants.GetArrayElementAtIndex(0).FindPropertyRelative("value").floatValue = 1f;
        so.FindProperty("GroupSize").vector2IntValue = new Vector2Int(1, 1);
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
        foreach (Kobold k in Kinds)
        {
            var card = AssetDatabase.LoadAssetAtPath<EnemySpawnCard>($"{Enemies}/{k.Name}/{k.Name}_Card.asset");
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
