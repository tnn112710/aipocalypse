using System;
using System.IO;
using System.Linq;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.Debugging;
using Pathfinding;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Builds Scenes/Prototypes/Proto_Enemies.unity, the Creature Lab: a 160 x 120 m grid floor with the WeaponsTest armoury
// (moved over from WeaponsTest.unity, which is opened additively and closed unsaved), the Player and HUD, a row of
// showcase pedestals, and an arena with walls, pillars, a low wall, a ledge with a ramp and three rock blocks.
// The scene scope carries the Navigation, Enemy and Spawn installers (+ the CreatureLab installer once it exists).
// Built in an additive scene and closed again, so the open scene is never touched (when Proto_Enemies itself is open and
// saved, the main menu is opened meanwhile and Proto_Enemies again after). Safe to re-run.
// Run: unity command script run --file AgentScripts/Enemies/ProtoEnemiesSetup.cs --entry ProtoEnemiesSetup.Build
public static class ProtoEnemiesSetup
{
    const string ScenePath = "Assets/_Game/Scenes/Prototypes/Proto_Enemies.unity";
    const string AssetsDir = "Assets/_Game/Scenes/Prototypes/Proto_Enemies";
    const string WeaponsTestPath = "Assets/_Game/Scenes/Prototypes/WeaponsTest.unity";
    const string WeaponsTestAssets = "Assets/_Game/Scenes/Prototypes/WeaponsTest";
    const string PlayerPath = "Assets/_Game/_Core/PlayerSystem/Prefabs/Player.prefab";
    const string HudPath = "Assets/_Game/_Core/UI/Prefabs/HUD.prefab";
    const string NavigationPath = "Assets/_Game/_Core/EnemySystem/Prefabs/Navigation.prefab";
    const string EnemySettingsPath = "Assets/_Game/Data/Enemies/EnemySystemSettings.asset";
    const string SpawnSettingsPath = "Assets/_Game/Data/Spawning/SpawnSystemSettings.asset";
    const string FontPath = "Assets/_Game/Data/UI/Fonts/SairaBold.asset";
    const string Enemies = "Assets/_Game/Content/Enemies/";

    // The pedestals, left to right: label, model prefab, scale (the fighting size), spawn card (null = display only), the
    // controller whose clips it plays (null = the model's own controller, else every clip in the FBX files of the model's
    // folder). The creatures' models and cards are BuildCreatures' (AgentScripts/Characters/Creatures/).
    static readonly (string label, string model, float scale, string card, string clips)[] Pedestals =
    {
        ("Goblin", Enemies + "Goblin/Model/Goblin_01_Model.prefab", 1f, Enemies + "Goblin/Goblin_Card.asset", Enemies + "Goblin/Goblin.controller"),
        ("Spear goblin", Enemies + "Goblin/Model/Goblin_02_Model.prefab", 1f, Enemies + "GoblinSpear/GoblinSpear_Card.asset", Enemies + "GoblinSpear/GoblinSpear.controller"),
        Creature("Boar", "Boar", 1f),
        Creature("Deer (Malbers stand-in)", "Deer", 1f),
        Creature("Toadstool", "Toadstool", 1f),
        Creature("Mushroom", "Mushroom", 1f),
        Creature("Cordyceps Ant", "CordycepsAnt", 1f),
        Creature("Spider minion", "SpiderMinion", 1f),
        Creature("Giant Mushroom (day boss)", "GiantMushroom", 1.5f),
        Creature("Brood Mother (night boss)", "BroodMother", 2.5f),
    };

    static (string, string, float, string, string) Creature(string label, string name, float scale) =>
        (label, $"{Enemies}{name}/Model/{name}_Model.prefab", scale, $"{Enemies}{name}/{name}_Card.asset", $"{Enemies}{name}/{name}.controller");

    // Ground and navigation grid: 160 x 120 m centred on the origin, 0.5 m nodes.
    const float GroundWidth = 160f, GroundDepth = 120f, NodeSize = 0.5f;
    static readonly Vector3 ArmouryOrigin = new(0f, 0f, -40f);
    static readonly Vector3 PlayerSpawn = new(0f, 0.05f, -45f);
    const float ShowcaseZ = -25f;
    public const int ShowcaseSlots = 10;
    // Pedestals are at least this wide, wider for a bigger creature; this much walkway between two.
    const float PedestalSize = 2.4f, PedestalGap = 2.6f;
    static readonly Vector3 ArenaCentre = new(0f, 0f, 20f);
    static readonly Vector3 GatePosition = new(0f, 0f, 40f);
    // Where a fight puts the player: 17 m from the gate with a clear view of it (past the divider wall, beside the rock and
    // the pillar in front of the gate).
    static readonly Vector3 FightSpot = new(6f, 0.05f, 24f);

    public static string Build()
    {
        // The scene can't be saved over while it's open: build from the main menu, then open it again.
        Scene open = SceneManager.GetSceneByPath(ScenePath);
        bool reopen = open.IsValid() && open.isLoaded;
        if (reopen && open.isDirty)
            return "Proto_Enemies has unsaved changes: save or discard them first";
        if (reopen)
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/MainMenu.unity", OpenSceneMode.Single);
        try
        {
            return BuildScene();
        }
        finally
        {
            if (reopen)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }

    static string BuildScene()
    {
        Directory.CreateDirectory(AssetsDir);
        Material ground = GroundMaterial();
        Material block = AssetDatabase.LoadAssetAtPath<Material>($"{WeaponsTestAssets}/Block.mat") ?? throw new Exception("no Block.mat: run WeaponsTestSetup.Build");
        Material post = AssetDatabase.LoadAssetAtPath<Material>($"{WeaponsTestAssets}/Post.mat") ?? throw new Exception("no Post.mat");

        Scene active = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        Scene weapons = default;
        try
        {
            SceneManager.SetActiveScene(scene);
            Lighting();

            var environment = new GameObject("Environment").transform;
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Ground";
            floor.transform.SetParent(environment, false);
            floor.transform.localScale = new Vector3(GroundWidth / 10f, 1f, GroundDepth / 10f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = ground;
            floor.isStatic = true;

            // The armoury: WeaponsTest's tables of guns and parts, ammo, backpack, ammo and loot crates.
            weapons = EditorSceneManager.OpenScene(WeaponsTestPath, OpenSceneMode.Additive);
            GameObject armoury = weapons.GetRootGameObjects().FirstOrDefault(root => root.name == "Armoury")
                ?? throw new Exception("WeaponsTest.unity has no Armoury");
            SceneManager.MoveGameObjectToScene(armoury, scene);
            armoury.transform.position = ArmouryOrigin;
            var armourStand = new GameObject("ArmourStand").transform;
            armourStand.SetParent(armoury.transform, false);
            armourStand.localPosition = new Vector3(7f, 0f, 0f);
            GameObject lootCrate = armoury.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith("LootCrate")).gameObject;
            EditorSceneManager.CloseScene(weapons, true);
            weapons = default;

            GameObject player = Instance(PlayerPath, null, PlayerSpawn, Quaternion.identity);
            player.name = "Player";
            var playerSpawn = new GameObject("PlayerSpawn").transform;
            playerSpawn.SetPositionAndRotation(PlayerSpawn, Quaternion.identity);
            Instance(HudPath, null, Vector3.zero, Quaternion.identity).name = "HUD";

            var showcase = new GameObject("Showcase").transform;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var showcases = new System.Collections.Generic.List<CreatureShowcase>();
            float[] sizes = Enumerable.Range(0, ShowcaseSlots).Select(i => i < Pedestals.Length ? Footprint(Pedestals[i]) : PedestalSize).ToArray();
            float row = sizes.Sum() + PedestalGap * (ShowcaseSlots - 1);
            float x = -row * 0.5f;
            for (int i = 0; i < ShowcaseSlots; i++)
            {
                var slot = new GameObject($"Slot_{i}").transform;
                slot.SetParent(showcase, false);
                slot.position = new Vector3(x + sizes[i] * 0.5f, 0f, ShowcaseZ);
                x += sizes[i] + PedestalGap;
                slot.rotation = Quaternion.Euler(0f, 180f, 0f);
                Box(slot, "Pedestal", slot.position + new Vector3(0f, 0.25f, 0f), new Vector3(sizes[i], 0.5f, sizes[i]), post);
                if (i < Pedestals.Length)
                    showcases.Add(Pedestal(slot, Pedestals[i], font, sizes[i]));
            }

            var arena = new GameObject("Arena").transform;
            Arena(arena, block, post);
            var gate = new GameObject("ArenaGate").transform;
            gate.SetPositionAndRotation(GatePosition, Quaternion.Euler(0f, 180f, 0f));
            var fightSpot = new GameObject("FightSpot").transform;
            Vector3 toGate = GatePosition - FightSpot;
            fightSpot.SetPositionAndRotation(FightSpot, Quaternion.Euler(0f, Mathf.Atan2(toGate.x, toGate.z) * Mathf.Rad2Deg, 0f));

            GameObject navigation = Instance(NavigationPath, null, Vector3.zero, Quaternion.identity);
            navigation.name = "Navigation";
            SizeGrid(navigation.GetComponent<AstarPath>());

            SceneScope(navigation.GetComponent<AstarPath>(), gate, playerSpawn, fightSpot, lootCrate, showcases);

            EditorSceneManager.SaveScene(scene, ScenePath);
            return $"saved {ScenePath}: armoury, {ShowcaseSlots} showcase slots, arena, gate, grid {GroundWidth / NodeSize}x{GroundDepth / NodeSize}";
        }
        finally
        {
            if (weapons.IsValid())
                EditorSceneManager.CloseScene(weapons, true);
            if (active.IsValid())
                SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    // Arena centred on ArenaCentre, 60 x 50 m: walls with gaps, pillars, a low wall, a ledge with a ramp and three rocks.
    static void Arena(Transform arena, Material block, Material post)
    {
        Vector3 c = ArenaCentre;
        // Walls, 1 m thick and 3 m high: the back wall behind the gate, two side walls with a gap each, a divider.
        Box(arena, "Wall_Back", c + new Vector3(0f, 1.5f, 26f), new Vector3(60f, 3f, 1f), block);
        Box(arena, "Wall_Left", c + new Vector3(-30f, 1.5f, 8f), new Vector3(1f, 3f, 30f), block);
        Box(arena, "Wall_Right", c + new Vector3(30f, 1.5f, 8f), new Vector3(1f, 3f, 30f), block);
        Box(arena, "Wall_Divider", c + new Vector3(-8f, 1.5f, 6f), new Vector3(14f, 3f, 1f), block);
        for (int i = 0; i < 6; i++)
        {
            float x = -20f + (i % 3) * 20f;
            float z = i < 3 ? -12f : 16f;
            Box(arena, $"Pillar_{i}", c + new Vector3(x, 2f, z), new Vector3(1.5f, 4f, 1.5f), block);
        }
        Box(arena, "LowWall", c + new Vector3(8f, 0.5f, -8f), new Vector3(8f, 1f, 0.6f), post);
        // A ledge 3 m up with an 8 m ramp onto it (about 20 degrees).
        Box(arena, "Ledge", c + new Vector3(20f, 1.5f, 4f), new Vector3(6f, 3f, 6f), block);
        GameObject ramp = Box(arena, "Ramp", c + new Vector3(20f, 1.5f, -3f), new Vector3(4f, 0.4f, 8.6f), post);
        ramp.transform.rotation = Quaternion.Euler(-20.4f, 0f, 0f);
        // Rocks: what a charge crashes into.
        Box(arena, "Rock_1", c + new Vector3(-15f, 1f, -2f), new Vector3(2f, 2f, 2f), block);
        Box(arena, "Rock_2", c + new Vector3(0f, 1f, 12f), new Vector3(2f, 2f, 2f), block);
        Box(arena, "Rock_3", c + new Vector3(14f, 1f, -14f), new Vector3(2f, 2f, 2f), block);
    }

    // A pedestal: the model on top (its vendor scripts and controller taken off this instance), a sign, the showcase.
    // How wide a creature's pedestal is: its footprint at its fighting size, with a margin.
    static float Footprint((string label, string model, float scale, string card, string clips) entry)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.model) ?? throw new Exception("missing " + entry.model);
        Bounds bounds = default;
        bool first = true;
        foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>())
        {
            if (renderer is ParticleSystemRenderer)
                continue;
            Bounds b = renderer is SkinnedMeshRenderer skin ? new Bounds(skin.transform.TransformPoint(skin.localBounds.center), skin.transform.TransformVector(skin.localBounds.size)) : renderer.bounds;
            if (first)
                bounds = b;
            else
                bounds.Encapsulate(b);
            first = false;
        }
        float size = Mathf.Max(Mathf.Abs(bounds.size.x), Mathf.Abs(bounds.size.z)) * entry.scale + 0.4f;
        return Mathf.Max(PedestalSize, size);
    }

    static CreatureShowcase Pedestal(Transform slot, (string label, string model, float scale, string card, string clips) entry, TMP_FontAsset font, float size)
    {
        GameObject model = Instance(entry.model, slot, slot.position + new Vector3(0f, 0.5f, 0f), slot.rotation);
        model.name = "Model";
        model.transform.localScale = Vector3.one * entry.scale;
        // Centred on the pedestal (the deer's pivot is at its hips).
        Renderer[] shown = model.GetComponentsInChildren<Renderer>().Where(r => r is not ParticleSystemRenderer).ToArray();
        if (shown.Length > 0)
        {
            Bounds bounds = shown[0].bounds;
            foreach (Renderer renderer in shown)
                bounds.Encapsulate(renderer.bounds);
            Vector3 off = bounds.center - slot.position;
            model.transform.position -= new Vector3(off.x, 0f, off.z);
        }
        foreach (MonoBehaviour script in model.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
            Object.DestroyImmediate(script);
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterials = renderer.sharedMaterials.Select(Urp).ToArray();
        Animator animator = model.GetComponentInChildren<Animator>() ?? throw new Exception("no Animator on " + entry.model);
        AnimationClip[] clips = Clips(entry, animator);
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var sign = new GameObject("Sign").AddComponent<TextMeshPro>();
        sign.transform.SetParent(slot, false);
        sign.transform.position = slot.position + new Vector3(0f, 0.9f, -size * 0.5f - 0.15f);
        sign.transform.rotation = Quaternion.identity;
        sign.font = font;
        sign.fontSize = 3f;
        sign.alignment = TextAlignmentOptions.Center;
        sign.rectTransform.sizeDelta = new Vector2(4.6f, 1.2f);
        sign.text = entry.label;

        var showcase = slot.gameObject.AddComponent<CreatureShowcase>();
        var so = new SerializedObject(showcase);
        so.FindProperty("_model").objectReferenceValue = animator;
        SerializedProperty list = so.FindProperty("_clips");
        list.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        so.FindProperty("_card").objectReferenceValue = entry.card != null ? AssetDatabase.LoadAssetAtPath<ScriptableObject>(entry.card) : null;
        so.FindProperty("_label").stringValue = entry.label;
        so.FindProperty("_sign").objectReferenceValue = sign;
        so.ApplyModifiedPropertiesWithoutUndo();
        return showcase;
    }

    // A vendor material on a Built-in shader (magenta in URP) → a first-party URP copy in the scene folder; others unchanged.
    static Material Urp(Material source)
    {
        if (source == null || source.shader == null)
            return source;
        string shader = source.shader.name;
        bool lit = shader == "Standard" || shader.StartsWith("Legacy Shaders/");
        bool particle = shader.StartsWith("Particles/") || shader.StartsWith("Legacy Shaders/Particles");
        if (!lit && !particle)
            return source;
        Directory.CreateDirectory($"{AssetsDir}/Materials");
        string path = $"{AssetsDir}/Materials/{source.name}_URP.mat";
        Material copy = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (copy == null)
        {
            copy = new Material(Shader.Find(particle ? "Universal Render Pipeline/Particles/Unlit" : "Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(copy, path);
        }
        Texture main = source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
        Color color = source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
        copy.SetTexture("_BaseMap", main);
        copy.SetColor("_BaseColor", color);
        if (!particle && source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap") != null)
        {
            copy.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
            copy.EnableKeyword("_NORMALMAP");
        }
        if (!particle && source.IsKeywordEnabled("_EMISSION"))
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

    // The clips a pedestal plays, by name, without masks, previews or the root-motion and zero-root copies.
    static AnimationClip[] Clips((string label, string model, float scale, string card, string clips) entry, Animator animator)
    {
        System.Collections.Generic.IEnumerable<AnimationClip> clips;
        if (entry.clips != null)
            clips = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(entry.clips).animationClips;
        else if (animator.runtimeAnimatorController != null)
            clips = animator.runtimeAnimatorController.animationClips;
        else
        {
            string folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(entry.model)).Replace('\\', '/');
            clips = AssetDatabase.FindAssets("t:Model", new[] { folder })
                .SelectMany(guid => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<AnimationClip>());
        }
        return clips.Where(c => c != null && !c.name.StartsWith("__preview__") && !c.name.Contains("Mask") && !c.name.Contains("RootMotion")
                && !AssetDatabase.GetAssetPath(c).Contains("/Zero/"))
            .GroupBy(c => c.name).Select(g => g.First()).OrderBy(c => c.name).Take(24).ToArray();
    }

    // The Navigation prefab's grid is a 48 m test patch; here it covers the whole floor.
    static void SizeGrid(AstarPath astar)
    {
        astar.data.DeserializeGraphs();
        GridGraph grid = astar.data.gridGraph ?? throw new Exception("Navigation prefab has no grid graph");
        grid.center = new Vector3(0f, 0f, 0f);
        grid.SetDimensions(Mathf.RoundToInt(GroundWidth / NodeSize), Mathf.RoundToInt(GroundDepth / NodeSize), NodeSize);
        astar.data.SetData(astar.data.SerializeGraphs());
        EditorUtility.SetDirty(astar);
        PrefabUtility.RecordPrefabInstancePropertyModifications(astar);
    }

    // A prototype scope (not strict) with the installers the lab needs; it also injects the loot crate.
    static void SceneScope(AstarPath astar, Transform gate, Transform playerSpawn, Transform fightSpot, GameObject lootCrate, System.Collections.Generic.List<CreatureShowcase> showcases)
    {
        var root = new GameObject("SceneScope");
        var scope = root.AddComponent<GameLifetimeScope>();
        var so = new SerializedObject(scope);
        SerializedProperty list = so.FindProperty("autoInjectGameObjects");
        list.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = lootCrate;
        so.ApplyModifiedPropertiesWithoutUndo();

        Installer(root, "NavigationInstaller", "_navigation", astar);
        Installer(root, "EnemyInstaller", "_settings", AssetDatabase.LoadAssetAtPath<ScriptableObject>(EnemySettingsPath));
        Installer(root, "SpawnInstaller", "_settings", AssetDatabase.LoadAssetAtPath<ScriptableObject>(SpawnSettingsPath));
        // Added from Task 3 on (its type doesn't exist before).
        if (FindType("CreatureLabInstaller") != null)
            Lab(root, gate, playerSpawn, fightSpot, showcases);
    }

    // What lab.kit hands out: (item asset, count).
    static readonly (string path, int count)[] Kit =
    {
        // First: without a worn backpack only 10 slots carry the rest.
        ("Assets/_Game/Content/Items/Backpack/Backpack.asset", 1),
        ("Assets/_Game/Content/Weapons/AK47/AK47.asset", 1),
        ("Assets/_Game/Content/Weapons/PumpShotgun/PumpShotgun.asset", 1),
        ("Assets/_Game/Content/Weapons/Pistol/Pistol.asset", 1),
        ("Assets/_Game/Content/Weapons/FireAxe/FireAxe.asset", 1),
        ("Assets/_Game/Content/Weapons/_Shared/Ammo/RifleAmmo.asset", 240),
        ("Assets/_Game/Content/Weapons/_Shared/Ammo/PistolAmmo.asset", 120),
        ("Assets/_Game/Content/Weapons/_Shared/Ammo/ShotgunShells.asset", 40),
        ("Assets/_Game/Content/Weapons/_Shared/Ammo/HeavyAmmo.asset", 120),
        ("Assets/_Game/Content/Items/MedicBox/MedicBox.asset", 3),
        ("Assets/_Game/Content/Items/Armour/PaddedVest.asset", 1),
        ("Assets/_Game/Content/Items/Armour/PlateVest.asset", 1),
        ("Assets/_Game/Content/Items/Armour/Helmet.asset", 1),
    };

    static void Lab(GameObject root, Transform gate, Transform playerSpawn, Transform fightSpot, System.Collections.Generic.List<CreatureShowcase> showcases)
    {
        Component lab = root.AddComponent(FindType("CreatureLabInstaller"));
        var so = new SerializedObject(lab);
        so.FindProperty("_arenaGate").objectReferenceValue = gate;
        so.FindProperty("_playerSpawn").objectReferenceValue = playerSpawn;
        so.FindProperty("_fightSpot").objectReferenceValue = fightSpot;
        SerializedProperty kit = so.FindProperty("_kit");
        kit.arraySize = Kit.Length;
        for (int i = 0; i < Kit.Length; i++)
        {
            SerializedProperty entry = kit.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("Item").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Kit[i].path)
                ?? throw new Exception("missing kit item " + Kit[i].path);
            entry.FindPropertyRelative("Count").intValue = Kit[i].count;
        }
        so.FindProperty("_overlayFont").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        SerializedProperty list = so.FindProperty("_showcases");
        list.arraySize = showcases.Count;
        for (int i = 0; i < showcases.Count; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = showcases[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Installer(GameObject root, string typeName, string field, Object value)
    {
        Type type = FindType(typeName) ?? throw new Exception("no type " + typeName);
        Component installer = root.AddComponent(type);
        var so = new SerializedObject(installer);
        SerializedProperty property = so.FindProperty(field) ?? throw new Exception($"{typeName} has no {field}");
        property.objectReferenceValue = value != null ? value : throw new Exception($"{typeName}.{field}: value missing");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Type FindType(string name) =>
        TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t => t.Name == name && t.Namespace != null && t.Namespace.StartsWith("MB13.Aipocalypse"));

    static void Lighting()
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.4f;
        sun.color = new Color(1f, 0.96f, 0.9f);
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.78f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.52f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.31f, 0.3f);
        RenderSettings.fog = false;
    }

    static GameObject Instance(string path, Transform parent, Vector3 position, Quaternion rotation)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new Exception("missing " + path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
        if (parent != null)
            instance.transform.SetParent(parent, false);
        instance.transform.SetPositionAndRotation(position, rotation);
        return instance;
    }

    static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.position = position;
        box.transform.localScale = size;
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
        box.isStatic = true;
        return box;
    }

    // WeaponsTest's 1 m grid texture, tiled over this floor.
    static Material GroundMaterial()
    {
        string path = $"{AssetsDir}/Grid_Ground.mat";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{WeaponsTestAssets}/Grid.png") ?? throw new Exception("no WeaponsTest Grid.png");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0.15f);
        material.SetTexture("_BaseMap", texture);
        material.SetTextureScale("_BaseMap", new Vector2(GroundWidth, GroundDepth));
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }
}
