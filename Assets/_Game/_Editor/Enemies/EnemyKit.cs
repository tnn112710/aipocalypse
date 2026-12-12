using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.NavigationSystem;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.LocalizationSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using MB13.Aipocalypse.Editor.Localization;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MB13.Aipocalypse.Editor.Enemies
{
    // The shared enemy builder (115): the steps every kind's builder takes (entity from the capsule template, wiring the brain,
    // tree and agent, the loot body, the spawn card and its listing, assets made once), and placeholder kinds from an
    // EnemyRecipe (primitives, no animation) to try behaviours before their models exist. Model builders (BuildKobolds,
    // BuildMushrooms) keep only what is about their model. Saves only the assets it wrote.
    public static class EnemyKit
    {
        public const string Enemies = "Assets/_Game/Content/Enemies";
        public const string Template = Enemies + "/WanderCapsule/WanderCapsule.prefab";
        public const string Shared = Enemies + "/_Shared";
        public const string Placeholders = Enemies + "/_Placeholders";
        public const string Data = "Assets/_Game/Data/Enemies";
        public const string Audio = "Assets/_Game/Data/Audio/";
        public const string Loot = "Assets/_Game/Data/Loot/EnemyLoot.asset";
        const string EyeMaterial = Shared + "/EyeGlow/EyeGlow_Kobold.mat";
        const string SporeWisps = Shared + "/Effects/SporeWisps.prefab";

        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static void Save(params Object[] assets)
        {
            foreach (Object asset in assets)
                if (asset != null)
                {
                    EditorUtility.SetDirty(asset);
                    AssetDatabase.SaveAssetIfDirty(asset);
                }
        }

        public static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayer(child.gameObject, layer);
        }

        // A sound set's SoundID field pointed at a BroAudio entity (Data/Audio/<entity>.asset).
        public static void Sound(SerializedObject set, string field, string entity)
        {
            SerializedProperty id = set.FindProperty(field) ?? throw new Exception("no sound field " + field);
            id.FindPropertyRelative("_entity").objectReferenceValue = entity == null ? null
                : AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{Audio}{entity}.asset") ?? throw new Exception("no sound " + entity);
        }

        // The capsule template's working enemy (FollowerEntity, mover, tree, brain, collider, Enemy layer, spawnable), unpacked,
        // its capsule mesh gone, with an EnemyBody: a scene object the caller dresses and saves.
        public static GameObject NewEntity(string name)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Template));
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = name;
            Transform capsule = root.transform.Find("Capsule");
            if (capsule != null)
                Object.DestroyImmediate(capsule.gameObject);
            root.AddComponent<EnemyBody>();
            return root;
        }

        // The brain's kind, the tree it runs and the A* agent's shape (in the unscaled body's metres: A* scales by the root).
        public static void Wire(GameObject root, EnemyDefinition definition, string treePath, string graphName, float agentRadius, float agentHeight,
            float bodyScale, float turnSpeed, float turnInPlace)
        {
            var brain = new SerializedObject(root.GetComponent<EnemyBrain>());
            brain.FindProperty("_definition").objectReferenceValue = definition;
            brain.ApplyModifiedPropertiesWithoutUndo();
            var tree = new SerializedObject(root.GetComponent<Opsive.BehaviorDesigner.Runtime.BehaviorTree>());
            tree.FindProperty("m_Subtree").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>(treePath) ?? throw new Exception("no tree " + treePath);
            tree.FindProperty("m_GraphName").stringValue = graphName;
            tree.ApplyModifiedPropertiesWithoutUndo();
            var follower = new SerializedObject(root.GetComponent("FollowerEntity") ?? throw new Exception(root.name + ": no FollowerEntity"));
            follower.FindProperty("shape.radius").floatValue = agentRadius / bodyScale;
            follower.FindProperty("shape.height").floatValue = agentHeight / bodyScale;
            follower.FindProperty("movement.follower.rotationSpeed").floatValue = turnSpeed;
            follower.FindProperty("movement.follower.maxRotationSpeed").floatValue = Mathf.Max(turnSpeed, 180f);
            follower.FindProperty("movement.follower.maxOnSpotRotationSpeed").floatValue = turnInPlace;
            follower.FindProperty("movement.debugFlags").intValue = 0;
            follower.ApplyModifiedPropertiesWithoutUndo();
        }

        // The body is searched for its definition's loot, labelled `labelKey` in the Creatures table.
        public static void LootBody(GameObject root, string labelKey)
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
            float scale = root.transform.localScale.y;
            box.center = new Vector3(0f, 0.35f / scale, 0f);
            box.size = new Vector3(1.6f, 0.7f, 1.6f) / scale;
            box.enabled = false;
            if (!root.TryGetComponent(out LootContainer loot))
                loot = root.AddComponent<LootContainer>();
            var so = new SerializedObject(loot);
            LocalizationKit.Set(so.FindProperty("_label"), Loc.CreaturesTable, labelKey);
            so.FindProperty("_capacity").intValue = 6;
            so.FindProperty("_contents").ClearArray();
            so.FindProperty("_hideWhenEmpty").boolValue = true;
            so.FindProperty("_searchCollider").objectReferenceValue = box;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // <folder>/<name>_Card.asset: one variant (the prefab), its group size, placed on the navmesh near the anchor.
        public static EnemySpawnCard Card(string name, string folder, string prefabPath, Vector2Int group)
        {
            var card = LoadOrCreate<EnemySpawnCard>($"{folder}/{name}_Card.asset");
            var so = new SerializedObject(card);
            SerializedProperty variants = so.FindProperty("_variants");
            variants.arraySize = 1;
            variants.GetArrayElementAtIndex(0).FindPropertyRelative("key").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<Spawnable>();
            variants.GetArrayElementAtIndex(0).FindPropertyRelative("value").floatValue = 1f;
            so.FindProperty("GroupSize").vector2IntValue = group;
            so.FindProperty("Placement.FallBackToAnchor").boolValue = true;
            so.FindProperty("Placement.MaxSlope").floatValue = 90f;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(card);
            return card;
        }

        // Lists `cards` in EnemySystemSettings.Cards (enemy.spawn, the lab) and SpawnSystemSettings.Cards.
        public static string ListCards(IEnumerable<EnemySpawnCard> cards)
        {
            var enemySettings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>($"{Data}/EnemySystemSettings.asset");
            var spawnSettings = AssetDatabase.LoadAssetAtPath<SpawnSystemSettings>("Assets/_Game/Data/Spawning/SpawnSystemSettings.asset");
            int added = 0;
            foreach (EnemySpawnCard card in cards)
            {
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
            Save(enemySettings, spawnSettings);
            return $"cards listed ({added} new)";
        }

        // ---- Placeholder kinds (EnemyRecipe) ----

        // Builds (or upgrades in place) a placeholder kind: Content/Enemies/_Placeholders/<Name>/ with its definition and
        // settings (seeded when missing or `reseed`), the prefab (primitives, hit parts, eyes, legs) and its card.
        public static string Placeholder(EnemyRecipe recipe, bool reseed = false)
        {
            string folder = $"{Placeholders}/{recipe.Name}";
            Directory.CreateDirectory(folder);
            EnemyDefinition definition = Definition(recipe, folder, reseed);
            string path = $"{folder}/{recipe.Name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                GameObject root = NewEntity(recipe.Name);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
            }
            string built = Dress(recipe, path, definition, folder);
            EnemySpawnCard card = Card(recipe.Name, folder, path, recipe.Group);
            ListCards(new[] { card });
            return built;
        }

        static EnemyDefinition Definition(EnemyRecipe recipe, string folder, bool reseed)
        {
            string definitionPath = $"{folder}/{recipe.Name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(definitionPath);
            if (existing != null && !reseed)
                return existing;
            var definition = LoadOrCreate<EnemyDefinition>(definitionPath);
            definition.SetBaseStat(EnemyStat.MaxHealth, recipe.Health);
            definition.SetBaseStat(EnemyStat.MoveSpeed, recipe.Speed);
            definition.SetBaseStat(EnemyStat.AttackDamage, recipe.Damage);
            definition.SetTargetWeight(TargetKind.Player, 1f);
            definition.SizeRange = recipe.SizeRange;
            definition.Size = recipe.Size;
            definition.Threat = recipe.Threat;
            definition.KillTime = recipe.KillTime;
            definition.MaxBlowDamage = recipe.MaxBlow;
            definition.LootRolls = recipe.LootRolls;
            definition.AppearTime = 0.6f;
            definition.AppearJitter = 0.3f;
            definition.StopDistance = 0.3f;
            definition.GrassBendRadius = recipe.AgentRadius;
            definition.SpotRange = 30f;
            definition.NightSpotRange = 15f;
            definition.Elite = null;
            definition.Ranks = string.IsNullOrEmpty(recipe.Ranks) ? null
                : AssetDatabase.LoadAssetAtPath<EnemyRankSettings>($"{Data}/{recipe.Ranks}.asset") ?? throw new Exception("no rank table " + recipe.Ranks);
            definition.Reaction = AssetDatabase.LoadAssetAtPath<EnemyReactionSettings>($"{Data}/{recipe.Reaction}.asset") ?? throw new Exception("no reaction " + recipe.Reaction);
            definition.Wander = AssetDatabase.LoadAssetAtPath<WanderSettings>($"{Data}/WanderSettings.asset");
            definition.Animation = null;
            definition.Sounds = AssetDatabase.LoadAssetAtPath<EnemySoundSet>($"{Enemies}/{recipe.SoundsFrom}/{recipe.SoundsFrom}_Sounds.asset");
            definition.Loot = AssetDatabase.LoadAssetAtPath<LootTable>(Loot);

            if (recipe.Attacks != null || recipe.Melee != null)
            {
                var melee = LoadOrCreate<MeleeSettings>($"{folder}/{recipe.Name}_Melee.asset");
                melee.Attacks = recipe.Attacks != null ? recipe.Attacks() : new List<EnemyAttack>();
                EnemyAttack first = melee.Attacks.Find(a => a.Kind == AttackKind.Strike);
                if (first != null)
                {
                    melee.AttackRange = Mathf.Max(first.Range.y, 0.5f);
                    // The plain swing (fences) reaches as far as it starts from.
                    melee.HitReach = Mathf.Max(first.Reach, melee.AttackRange);
                    melee.HitArc = first.Arc;
                    melee.AttackDuration = first.Duration;
                    melee.HitTime = first.HitTime;
                    melee.WindUp = first.WindUp;
                    melee.WindUpClip = first.WindUpClip;
                }
                recipe.Melee?.Invoke(melee);
                // Waiting its turn outside swing range, and within its engage radius.
                melee.HoldDistance = Mathf.Max(melee.HoldDistance, melee.AttackRange + 0.5f);
                melee.EngageRadius = Mathf.Max(melee.EngageRadius, melee.HoldDistance);
                Save(melee);
                definition.Melee = melee;
            }
            definition.Ranged = Made(recipe.Ranged, $"{folder}/{recipe.Name}_Ranged.asset");
            definition.Rage = Made(recipe.Rage, $"{folder}/{recipe.Name}_Rage.asset");
            definition.Flight = Made(recipe.Flight, $"{folder}/{recipe.Name}_Flight.asset");
            definition.Ecology = Made(recipe.Ecology, $"{folder}/{recipe.Name}_Ecology.asset");
            definition.Spots = Made(recipe.Spots, $"{folder}/{recipe.Name}_Spots.asset");
            definition.Reactions = Made(recipe.Reactions, $"{folder}/{recipe.Name}_Reactions.asset");
            definition.Boss = Made(recipe.Boss, $"{folder}/{recipe.Name}_Boss.asset");
            recipe.Definition?.Invoke(definition);
            Save(definition);
            return definition;
        }

        // The asset at `path` configured by `configure`; null (and no asset) without one.
        static T Made<T>(Action<T> configure, string path) where T : ScriptableObject
        {
            if (configure == null)
                return null;
            var asset = LoadOrCreate<T>(path);
            configure(asset);
            Save(asset);
            return asset;
        }

        // The prefab's body and parts, rebuilt in place (file IDs of the root components stay).
        static string Dress(EnemyRecipe recipe, string path, EnemyDefinition definition, string folder)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.transform.localScale = Vector3.one;
                Transform old = root.transform.Find("Model");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
                foreach (Hitbox stale in root.GetComponentsInChildren<Hitbox>(true))
                    if (stale != null && stale.gameObject != root)
                        Object.DestroyImmediate(stale.gameObject);
                var model = new GameObject("Model").transform;
                model.SetParent(root.transform, false);
                Material body = BodyMaterial($"{folder}/{recipe.Name}_Body.mat", recipe.Colour);
                Transform head = Body(recipe, model, body);
                string parts = Parts(recipe, model, folder);
                SetLayer(model.gameObject, root.layer);
                RankColours(recipe, root, model, folder, definition, body);

                float h = recipe.Height, w = recipe.Width;
                var capsule = root.GetComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = recipe.Shape == PlaceholderShape.Beast ? w * 0.7f : w * 0.5f;
                capsule.height = Mathf.Max(h, capsule.radius * 2f);
                capsule.center = new Vector3(0f, h * 0.5f, recipe.Shape == PlaceholderShape.Beast ? w * 0.3f : 0f);

                var bodyComponent = new SerializedObject(root.GetComponent<EnemyBody>());
                bodyComponent.FindProperty("_visual").objectReferenceValue = model;
                bodyComponent.ApplyModifiedPropertiesWithoutUndo();
                if (root.TryGetComponent(out EnemyAnimator animator))
                    Object.DestroyImmediate(animator);
                bool flies = recipe.Flight != null;
                if (flies && !root.TryGetComponent(out AirLegs _))
                    root.AddComponent<AirLegs>();
                if (!flies && root.TryGetComponent(out AirLegs air))
                    Object.DestroyImmediate(air);

                string tree = recipe.Tree switch
                {
                    "Wander" => $"{Shared}/Wander.asset",
                    "Ranged" => $"{Shared}/Ranged.asset",
                    "Ambush" => $"{Shared}/Ambush.asset",
                    _ => $"{Shared}/Melee.asset",
                };
                Wire(root, definition, tree, recipe.Tree, recipe.AgentRadius, Mathf.Max(1f, h), 1f, recipe.TurnSpeed, recipe.TurnInPlace);
                LootBody(root, "enemy.placeholder");
                string eyes = Eyes(recipe, root, head);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                return saved ? $"{path}: {recipe.Shape} {h:0.#} m, {recipe.Health} hp, {recipe.Damage} dmg, tree {recipe.Tree}" +
                    $"{(flies ? ", flies" : "")}, {definition.Melee?.Attacks.Count ?? 0} attacks; {parts}; {eyes}" : "failed to save " + path;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The primitives of its shape under Model (no colliders: the root capsule and the parts take the hits); returns the head.
        static Transform Body(EnemyRecipe recipe, Transform model, Material material)
        {
            float h = recipe.Height, w = recipe.Width;
            Transform head;
            switch (recipe.Shape)
            {
                case PlaceholderShape.Beast:
                    Prim(PrimitiveType.Cube, "Torso", model, new Vector3(0f, h * 0.55f, w * 0.3f), new Vector3(w, h * 0.45f, w * 2.2f), material);
                    for (int i = 0; i < 4; i++)
                        Prim(PrimitiveType.Cube, "Leg", model, new Vector3((i % 2 == 0 ? -1f : 1f) * w * 0.35f, h * 0.17f, (i < 2 ? -0.6f : 1.1f) * w),
                            new Vector3(w * 0.22f, h * 0.34f, w * 0.22f), material);
                    head = Prim(PrimitiveType.Sphere, "Head", model, new Vector3(0f, h * 0.78f, w * 1.55f), Vector3.one * w * 0.7f, material);
                    break;
                case PlaceholderShape.Blob:
                    Prim(PrimitiveType.Sphere, "Torso", model, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, w), material);
                    head = Prim(PrimitiveType.Sphere, "Head", model, new Vector3(0f, h * 0.8f, w * 0.3f), Vector3.one * w * 0.3f, material);
                    break;
                case PlaceholderShape.Winged:
                    Prim(PrimitiveType.Sphere, "Torso", model, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h * 0.8f, w * 1.3f), material);
                    head = Prim(PrimitiveType.Sphere, "Head", model, new Vector3(0f, h * 0.65f, w * 0.7f), Vector3.one * w * 0.5f, material);
                    break;
                case PlaceholderShape.Giant:
                    Prim(PrimitiveType.Capsule, "Torso", model, new Vector3(0f, h * 0.45f, 0f), new Vector3(w, h * 0.45f, w * 0.8f), material);
                    head = Prim(PrimitiveType.Sphere, "Head", model, new Vector3(0f, h * 0.92f, 0f), Vector3.one * w * 0.45f, material);
                    break;
                default:
                    Prim(PrimitiveType.Capsule, "Torso", model, new Vector3(0f, h * 0.45f, 0f), new Vector3(w, h * 0.45f, w), material);
                    head = Prim(PrimitiveType.Sphere, "Head", model, new Vector3(0f, h * 0.9f, 0f), Vector3.one * w * 0.6f, material);
                    break;
            }
            // A nose marks its front from afar.
            Prim(PrimitiveType.Cube, "Front", head, new Vector3(0f, 0f, 0.5f), new Vector3(0.25f, 0.25f, 0.5f), material);
            return head;
        }

        static Transform Prim(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        // Its weak spots and breakable parts: a box collider with a Hitbox (and a BreakablePart that hides its block when broken).
        // Under the model, so they sink with the body. The part's object holds the collider and its rules; its block is a child
        // that hides when it breaks.
        static string Parts(EnemyRecipe recipe, Transform model, string folder)
        {
            if (recipe.Parts.Count == 0)
                return "no parts";
            var report = new StringBuilder();
            foreach (PartRecipe part in recipe.Parts)
            {
                var go = new GameObject("Part_" + part.Name);
                go.transform.SetParent(model, false);
                go.transform.localPosition = part.Centre;
                var box = go.AddComponent<BoxCollider>();
                box.size = part.Size;
                Transform block = Prim(PrimitiveType.Cube, "Block", go.transform, Vector3.zero, part.Size,
                    BodyMaterial($"{folder}/{recipe.Name}_{part.Name}.mat", part.Colour));
                var hitbox = go.AddComponent<Hitbox>();
                hitbox.Configure(part.Zone, part.Multiplier, part.Critical, part.OpenWhile, part.ClosedMultiplier);
                if (part.Health > 0f)
                {
                    var breakable = go.AddComponent<BreakablePart>();
                    breakable.Configure(part.Health, block.gameObject, part.Break, colliderOff: true);
                }
                report.Append(part.Name).Append(part.Health > 0f ? $" (breaks at {part.Health})" : "").Append(part.OpenWhile != CreatureTag.None ? $" (opens: {part.OpenWhile})" : "").Append(", ");
            }
            return report.ToString().TrimEnd(',', ' ');
        }

        // URP Lit in its colour, made once per kind and part.
        static Material BodyMaterial(string path, Color colour)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", 0.25f);
            Save(material);
            return material;
        }

        // A ranked kind's body in green, blue, red (ranks I, II, III: RankLook), tinted from its own colour; parts keep theirs.
        static void RankColours(EnemyRecipe recipe, GameObject root, Transform model, string folder, EnemyDefinition definition, Material bodyMaterial)
        {
            if (root.TryGetComponent(out RankLook old))
                Object.DestroyImmediate(old);
            if (definition.Ranks == null)
                return;
            Color[] tints = { new(0.35f, 0.8f, 0.3f), new(0.3f, 0.5f, 0.95f), new(0.9f, 0.25f, 0.2f) };
            string[] suffix = { "_Gn", "_Bl", "_Rd" };
            var materials = new Material[3];
            for (int i = 0; i < 3; i++)
                materials[i] = BodyMaterial($"{folder}/{recipe.Name}_Body{suffix[i]}.mat", Color.Lerp(recipe.Colour, tints[i], 0.6f));
            var look = root.AddComponent<RankLook>();
            var so = new SerializedObject(look);
            SerializedProperty swaps = so.FindProperty("_swaps");
            Renderer[] body = model.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterial == bodyMaterial).ToArray();
            swaps.arraySize = body.Length;
            for (int i = 0; i < body.Length; i++)
            {
                SerializedProperty swap = swaps.GetArrayElementAtIndex(i);
                swap.FindPropertyRelative("Renderer").objectReferenceValue = body[i];
                SerializedProperty ranks = swap.FindPropertyRelative("Ranks");
                ranks.arraySize = 3;
                for (int r = 0; r < 3; r++)
                {
                    SerializedProperty list = ranks.GetArrayElementAtIndex(r).FindPropertyRelative("List");
                    list.arraySize = 1;
                    list.GetArrayElementAtIndex(0).objectReferenceValue = materials[r];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            RankAura(root, look, 0f, recipe.Height, new Color(1f, 0.32f, 0.22f, 0.75f), new Color(1f, 0.62f, 0.3f, 0.6f));
        }

        // A RankAura child (rebuilt if there): looping world-space motes over the body from `bottom` to `top` (root metres) in
        // the rank III colours, off until RankLook turns it on at the top rank.
        public static GameObject RankAura(GameObject root, RankLook look, float bottom, float top, Color from, Color to)
        {
            var wisps = AssetDatabase.LoadAssetAtPath<GameObject>(SporeWisps) ?? throw new Exception("missing " + SporeWisps);
            ParticleSystemRenderer source = wisps.GetComponentInChildren<ParticleSystemRenderer>(true);
            Material material = source != null ? source.sharedMaterial : throw new Exception("no wisp material");
            Transform old = root.transform.Find("RankAura");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            float height = top - bottom;
            var go = new GameObject("RankAura");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, (top + bottom) * 0.5f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f * height, 0.1f * height);
            main.startColor = new ParticleSystem.MinMaxGradient(from, to);
            main.gravityModifier = -0.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 40;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 9f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = height * 0.3f;
            shape.radiusThickness = 0.3f;
            shape.scale = new Vector3(1f, 1f, Mathf.Max(1f, height / (2f * shape.radius)));
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.SetActive(false);
            var so = new SerializedObject(look);
            so.FindProperty("_topRankAura").objectReferenceValue = go;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        // Glowing eyes on its head (they flare during an attack's warning: EnemySystemSettings.WarningEyes).
        static string Eyes(EnemyRecipe recipe, GameObject root, Transform head)
        {
            var style = LoadOrCreate<EyeGlowStyle>($"{Data}/EyeGlow/PlaceholderEyes.asset");
            style.Material = AssetDatabase.LoadAssetAtPath<Material>(EyeMaterial) ?? throw new Exception("no " + EyeMaterial);
            style.Offset = new Vector3(0f, 0.1f, 0.5f);
            style.Spacing = 0.35f;
            Save(style);
            if (!root.TryGetComponent(out EnemyEyes eyes))
                eyes = root.AddComponent<EnemyEyes>();
            var so = new SerializedObject(eyes);
            so.FindProperty("_style").objectReferenceValue = style;
            so.FindProperty("_head").objectReferenceValue = head;
            so.ApplyModifiedPropertiesWithoutUndo();
            return eyes.Place();
        }
    }
}
