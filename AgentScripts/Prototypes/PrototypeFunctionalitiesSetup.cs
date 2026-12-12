using System;
using System.IO;
using System.Linq;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.CampfireSystem;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.DefenseSystem;
using MB13.Aipocalypse.Core.EnvironmentSystem;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.WorldTimeSystem;
using Pathfinding;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Builds Scenes/Prototypes/Prototype_Functionalities.unity, where guns, enemies and later other interactions are tested
// together: a grid floor, the Player (facing +Z) and HUD with the dev gun readout and aim trace, the armoury (tables of
// guns and parts, ammo, a backpack, ammo and loot crates), and ahead of it the Creature Lab: showcase pedestals grouped by
// region on floor plates (a nameplate in front of each), and right behind them the 40 x 40 m fight area (walls on three
// sides, the open side towards the pedestals marked by a red line on the floor, cover inside: pillars, a divider, a low
// wall, a ledge with a ramp, rocks). Behind the player the firing range runs down -Z: target dummies at 10-100 m and a
// backstop (user, 2026-12-08: the range behind, so shots go away from the lab).
// The scene scope carries the Navigation, Enemy, Spawn and CreatureLab installers.
// Built in an additive scene and closed again, so the open scene is never touched (when this scene itself is open and
// saved, the main menu is opened meanwhile and this scene again after). Safe to re-run.
// Run: unity command script run --file AgentScripts/Prototypes/PrototypeFunctionalitiesSetup.cs --entry PrototypeFunctionalitiesSetup.Build
public static class PrototypeFunctionalitiesSetup
{
    const string ScenePath = "Assets/_Game/Scenes/Prototypes/Prototype_Functionalities.unity";
    const string AssetsDir = "Assets/_Game/Scenes/Prototypes/Prototype_Functionalities";
    const string PlayerPath = "Assets/_Game/_Core/PlayerSystem/Prefabs/Player.prefab";
    const string HudPath = "Assets/_Game/_Core/UI/Prefabs/HUD.prefab";
    const string NavigationPath = "Assets/_Game/_Core/EnemySystem/Prefabs/Navigation.prefab";
    const string EnemySettingsPath = "Assets/_Game/Data/Enemies/EnemySystemSettings.asset";
    const string SpawnSettingsPath = "Assets/_Game/Data/Spawning/SpawnSystemSettings.asset";
    const string FontPath = "Assets/_Game/Data/UI/Fonts/SairaBold.asset";
    const string Enemies = "Assets/_Game/Content/Enemies/";
    const string TablePath = "Assets/_StoreAssets/Env/Animpic/POLY-SurvivalWorkshop/Models/Interiors/SM_Table.fbx";
    const string AmmoCratePath = "Assets/_Game/Content/Props/AmmoCrate/AmmoCrate.prefab";
    const string BackpackPath = "Assets/_Game/Content/Items/Backpack/Backpack.prefab";
    const string LootCratePath = "Assets/_Game/Content/Props/LootCrate/LootCrate.prefab";
    const string Weapons = "Assets/_Game/Content/Weapons/";
    const string Parts = "Assets/_Game/Content/Weapons/_Shared/Attachments/";
    const string Items = "Assets/_Game/Content/Items/";
    const string Structures = "Assets/_Game/Content/Structures/";
    const string ClockPath = "Assets/_Game/Data/WorldTime/ClockSettings.asset";
    const string TimeOfDayDir = "Assets/_Game/Data/Environment/TimeOfDay";
    const string NightHighlightPath = "Assets/_Game/Data/Environment/NightHighlight.asset";

    // The armoury's three tables of guns: the five built first, then the block-outs (GunBlockoutSetup).
    static readonly string[][] GunTables =
    {
        new[] { "AK47", "MP5", "Pistol", "PumpShotgun", "DoubleBarrel" },
        new[] { "AK74M", "M4", "SCAR", "RPD" },
        new[] { "Glock17", "DesertEagle" },
    };
    static readonly string[] PartNames =
    {
        "RedDot", "Holo", "Scope2x", "Scope4x", "PistolRedDot", "Compensator", "Suppressor", "PistolSuppressor",
        "Choke", "VerticalGrip", "AngledGrip", "Laser", "Flashlight", "PistolLight", "RifleMag", "PistolMag",
    };
    // The range's dummies, in metres from its origin.
    static readonly int[] Distances = { 10, 25, 50, 75, 100 };

    // The pedestals by family (creatures that look alike stand together; user, 2026-12-11), groups left to right: label, model
    // prefab, scale (the fighting size: the entity prefab's), spawn card (null = display only), the controller whose idle it
    // plays (null = the model's own controller, else the FBX files of the model's folder), and the plate's notes (role, size,
    // group; then what it does). Front row nearest the armoury, back row behind it. The Kobolds are BuildKobolds', the
    // Mushrooms BuildMushrooms' (AgentScripts/Characters/).
    static readonly (string region, (string, string, float, string, string, string)[] front, (string, string, float, string, string, string)[] back)[] Groups =
    {
        // The framework's placeholder kinds (primitives, no animation; AgentScripts/Enemies/Placeholders.cs), leftmost (user, 2026-12-12).
        ("PLACEHOLDERS", new[]
        {
            Placeholder("Packling", "Fodder · packs of 3-5", "Packs with a leader and flankers; the leader's death routs the rest. Ranked I-III."),
            Placeholder("Charger", "Bruiser · solo", "Marks the ground, then charges in a straight line; a miss leaves it stumbling and open."),
            Placeholder("Ambusher", "Ambusher · solo", "Lies buried and ignores you until 4 m, then pounces."),
            Placeholder("Spitter", "Ranged · behind others", "Climbs to a perch or marked spot and spits from range."),
        }, new[]
        {
            Placeholder("Summoner", "Caster · leads", "Keeps 10-20 m away: summons two adds, war-cries to buff allies, throws bolts."),
            Placeholder("Bat", "Flyer · swarm of 3", "Flies over the ground and the tree crowns and swoops to bite; a broken wing crashes it."),
            Placeholder("Drake", "Hybrid flyer · solo", "Fights on the ground; enraged it takes off, swoops and dive-slams down, then tires."),
            Placeholder("Giant", "Boss · solo", "Arm, chest and leg parts: the chest is armoured until it tires; breaking an arm stops its overhead; adds at phase 2."),
        }),
        ("KOBOLDS", new[]
        {
            Kind("Kobold Knight", "KoboldKnight", "Tank · squad lead",
                "Walks in behind its shield and waits its turn: jab, stepping slash, shield-bash charge, overhead smash. Break the shield and it swings faster; its death routs the others."),
            Kind("Kobold Warrior", "KoboldWarrior", "Melee lancer · pairs",
                "Circles at 4.5-6.5 m and dodges when aimed at; lunges 3 m from range, thrusts and sweeps up close and presses an exchange."),
            Kind("Kobold Thief", "KoboldThief", "Skirmisher · pairs",
                "Circles fast at 6-10 m, throws daggers from 7-16 m, darts in to slash, then turns and runs. Dodges your aim; flees when badly hurt."),
        }, new (string, string, float, string, string, string)[0]),
        ("MUSHROOMS", new[]
        {
            Kind("Mushroom Minion Fighter", "MushroomMinionFighter", "Melee rusher · pairs",
                "Circles close, darts in for a hook, a cross or a lunging punch and presses a short exchange; dodges when aimed at.",
                "hook, half the time into a cross|hook, cross, finishing hook|+ charging tackle from 5-6 m: knocks you down"),
            Kind("Mushroom Minion Archer", "MushroomMinionArcher", "Ranged pinner · behind fighters",
                "Keeps 12-18 m away and shoots arrows, arcing over cover; backs off and dodges when rushed, ducks into cover when shot.",
                "aims where you stand|leads you: keep changing direction|+ three-arrow volley, long draw"),
            Kind("Mushroom Guardian Fighter", "MushroomGuardianFighter", "Heavy melee · leads",
                "Walks straight in: hook, backhand, uppercut, two-handed smash, a lunging uppercut. Cap armoured: aim at the face. Its death routs the minions.",
                "ground pound|pound leaves a spore cloud|pounds twice, the second wider"),
        }, new (string, string, float, string, string, string)[0]),
    };

    // A placeholder kind: its entity prefab stands as the model (no Animator, nothing plays; Pedestal strips it).
    static (string, string, float, string, string, string) Placeholder(string label, string role, string does)
    {
        string folder = $"{Enemies}_Placeholders/Placeholder_{label}/Placeholder_{label}";
        return (label, folder + ".prefab", AssetDatabase.LoadAssetAtPath<GameObject>(folder + ".prefab")?.transform.localScale.y ?? 1f,
            folder + "_Card.asset", null, role + "\n" + does);
    }

    // `ranks`: a ranked kind's move per rank, "I|II|III" (its plate's lines; user, 2026-12-12).
    static (string, string, float, string, string, string) Kind(string label, string name, string role, string does, string ranks = null) =>
        (label, $"{Enemies}{name}/Model/{name}_Model.prefab", AssetDatabase.LoadAssetAtPath<GameObject>($"{Enemies}{name}/{name}.prefab")?.transform.localScale.y ?? 1f,
            $"{Enemies}{name}/{name}_Card.asset", $"{Enemies}{name}/{name}.controller", role + "\n" + does + (ranks != null ? "\n" + ranks : ""));

    // Ground: 100 x 230 m, from the range's backstop to the fight area's back wall. The navigation grid (0.5 m nodes) covers
    // only the lab part, armoury to back wall: enemies never go near the range.
    const float GroundWidth = 100f, GroundDepth = 230f, NodeSize = 0.5f;
    static readonly Vector3 GroundCentre = new(0f, 0f, -60f);
    static readonly Vector2 GridSize = new(100f, 120f);
    static readonly Vector3 GridCentre = new(0f, 0f, -5f);
    static readonly Vector3 ArmouryOrigin = new(0f, 0f, -40f);
    static readonly Vector3 PlayerSpawn = new(0f, 0.05f, -45f);
    // The range's origin, 3 m behind the spawn; it faces -Z (dummies at origin - distance, the firing line 3 m in).
    static readonly Vector3 RangeOrigin = new(0f, 0f, -48f);
    // Shots fired inside this box count on the range board: the firing line and the first half of the lane.
    static readonly Bounds RangeZone = new(new Vector3(0f, 3f, -60f), new Vector3(40f, 10f, 30f));
    // The interactions corner, right of the armoury: a fence with a gate, a campfire, pickups, a loot crate.
    static readonly Vector3 CornerCentre = new(36f, 0f, -40f);
    // The region groups' front edge (towards the armoury); they reach +Z towards the fight area.
    const float GroupsFront = -30f;
    // Pedestals are at least this wide, wider for a bigger creature; walkway between two, between rows, round a group,
    // between groups.
    // Kept small so many kinds fit (user, 2026-12-11).
    const float PedestalSize = 1.6f, PedestalGap = 1.4f, RowGap = 3f, GroupPad = 1.2f, GroupGap = 4f;
    const float PlateScale = 0.6f;
    // The fight area: 50 x 50 m (user, 2026-12-11; was 40), its open side (-Z) AreaGap behind the deepest group (user, 2026-12-11:
    // closer to the pedestals).
    public static readonly Vector2 AreaSize = new(50f, 50f);
    // The open middle (user, 2026-12-11: cover and walls to the sides): a red ring of this diameter, a future boss fight's floor.
    const float RingDiameter = 30f;
    // 7 m: room for the lab buttons between the pedestals and the open side (user, 2026-12-12: pushed 5 m further).
    const float AreaGap = 7f;
    static Vector3? _areaCentre;
    static Vector3 AreaCentre => _areaCentre ??= new Vector3(0f, 0f,
        GroupsFront + Groups.Max(g => 2f * GroupPad + RowDepth(g.front) + (RowDepth(g.back) > 0f ? RowGap + RowDepth(g.back) : 0f)) + AreaGap + AreaSize.y * 0.5f);
    // The ledge (3 m up, its ramp on the -Z side) and how far its drop links land out from its edge.
    static readonly Vector3 LedgeOffset = new(18f, 0f, 17f);
    const float LedgeSize = 5f, LedgeHeight = 3f, DropOut = 1.6f;

    public static string Build()
    {
        Buttons.Clear();
        // The scene can't be saved over while it's open: build from the main menu, then open it again.
        Scene open = SceneManager.GetSceneByPath(ScenePath);
        bool reopen = open.IsValid() && open.isLoaded;
        if (reopen && open.isDirty)
            return "Prototype_Functionalities has unsaved changes: save or discard them first";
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
        _areaCentre = null;
        Material ground = GroundMaterial();
        Material block = Colour("Block", new Color(0.55f, 0.57f, 0.6f), 0f, 0.15f);
        Material post = Colour("Post", new Color(0.3f, 0.3f, 0.32f), 0f, 0.15f);
        Material target = Colour("Target", new Color(0.85f, 0.42f, 0.18f), 0f, 0.15f);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        Scene active = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            Light sun = Lighting();

            var environment = new GameObject("Environment").transform;
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Ground";
            floor.transform.SetParent(environment, false);
            floor.transform.localScale = new Vector3(GroundWidth / 10f, 1f, GroundDepth / 10f);
            floor.transform.position = GroundCentre;
            floor.GetComponent<MeshRenderer>().sharedMaterial = ground;
            floor.isStatic = true;
            DayNight(environment, sun, out EnvironmentDirector director, out NightHighlight highlight);

            // Both are laid out round the world origin, then moved (and the range turned) into place.
            var armoury = new GameObject("Armoury").transform;
            GameObject lootCrate = Armoury(armoury);
            var armourStand = new GameObject("ArmourStand").transform;
            armourStand.SetParent(armoury, false);
            armourStand.localPosition = new Vector3(7f, 0f, 0f);
            armoury.position = ArmouryOrigin;

            var range = new GameObject("Range").transform;
            GameObject scoreboard = Range(range, font, block, post, target);
            range.SetPositionAndRotation(RangeOrigin, Quaternion.Euler(0f, 180f, 0f));
            Zone(scoreboard);

            var corner = new GameObject("Interactions").transform;
            GameObject cornerCrate = Corner(corner, font, post);
            corner.position = CornerCentre;

            GameObject player = Instance(PlayerPath, null, PlayerSpawn, Quaternion.identity);
            player.name = "Player";
            var playerSpawn = new GameObject("PlayerSpawn").transform;
            playerSpawn.SetPositionAndRotation(PlayerSpawn, Quaternion.identity);
            GameObject hud = Instance(HudPath, null, Vector3.zero, Quaternion.identity);
            hud.name = "HUD";
            Behaviour gunStats = Readout(hud.transform, font);
            Behaviour aimPath = Trace(hud.transform, font);
            DevTools(hud.transform, gunStats, aimPath);

            var showcases = new System.Collections.Generic.List<CreatureShowcase>();
            Showcase(new GameObject("Showcase").transform, font, post, showcases);

            Arena(new GameObject("FightArea").transform, block, post);
            // The floor buttons by the fight area's open side (user, 2026-12-12), and the move previews by the stands.
            var buttonsRoot = new GameObject("LabButtons").transform;
            // Outside the fight area, in the gap before its open side (user, 2026-12-12).
            Vector3 entry = AreaCentre + new Vector3(0f, 0f, -AreaSize.y * 0.5f - AreaGap * 0.5f);
            Buttons.Add(Button(buttonsRoot, "AutoplayButton", entry + new Vector3(6f, 0f, 0f), 1.6f, new Color(0.2f, 0.75f, 1f), "AUTOPLAY",
                "E: the bot plays you. Move, fire or E to take over", font, LabButtonAction.Autoplay, "the bot"));
            Buttons.Add(Button(buttonsRoot, "ResetButton", entry + new Vector3(10f, 0f, 0f), 1.6f, new Color(1f, 0.55f, 0.15f), "RESET ARENA",
                "E: enemies, bodies, loot and spore clouds gone", font, LabButtonAction.ResetArena, "the arena"));
            Buttons.Add(Button(buttonsRoot, "DayNightButton", entry + new Vector3(14f, 0f, 0f), 1.6f, new Color(0.55f, 0.4f, 1f), "DAY / NIGHT",
                "E: noon or 22:00", font, LabButtonAction.DayNight, ""));
            var area = new GameObject("FightAreaCentre").transform;
            area.SetPositionAndRotation(AreaCentre, Quaternion.identity);

            GameObject navigation = Instance(NavigationPath, null, Vector3.zero, Quaternion.identity);
            navigation.name = "Navigation";
            SizeGrid(navigation.GetComponent<AstarPath>());

            SceneScope(navigation.GetComponent<AstarPath>(), area, playerSpawn, new[] { lootCrate, cornerCrate, scoreboard }, showcases, director, highlight,
                Buttons);
            director.CollectSceneReactors();

            EditorSceneManager.SaveScene(scene, ScenePath);
            return $"saved {ScenePath}: {GunTables.Sum(t => t.Length)} guns, {PartNames.Length} parts, {Distances.Length + 4} range dummies (2 moving), "
                + $"{showcases.Count} pedestals in {Groups.Length} groups, fight area {AreaSize.x}x{AreaSize.y} m, grid {GridSize.x / NodeSize}x{GridSize.y / NodeSize}";
        }
        finally
        {
            if (active.IsValid())
                SceneManager.SetActiveScene(active);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    // The armoury round the origin: three tables of guns (x < 0), two of parts, ammo boxes for the calibres the ammo crate
    // lacks, a backpack and the ammo crate at the left end, a loot crate at the right. Returns the loot crate.
    static GameObject Armoury(Transform armoury)
    {
        float top = 0f;
        for (int t = 0; t < GunTables.Length; t++)
        {
            float x = -3.2f * (t + 1);
            top = Table(armoury, t == 0 ? "GunsTable" : "GunsTable" + (t + 1), new Vector3(x, 0f, 0f));
            string[] guns = GunTables[t];
            for (int i = 0; i < guns.Length; i++)
                ShowWorldSide(Instance($"{Weapons}{guns[i]}/{guns[i]}.prefab", armoury,
                    new Vector3(x + (i - (guns.Length - 1) * 0.5f) * 0.34f, top + 0.03f, 0f), Quaternion.identity));
        }
        // The new calibres aren't in the starting rounds or the ammo crate: full boxes on the floor in front of their guns.
        AmmoBox(armoury, "HeavyAmmoBox", 60, new Vector3(-6.6f, 0.02f, -0.8f));
        AmmoBox(armoury, "HeavyAmmoBox", 60, new Vector3(-6.1f, 0.02f, -0.8f));
        AmmoBox(armoury, "MagnumAmmoBox", 42, new Vector3(-9.6f, 0.02f, -0.8f));
        float edge = -3.2f * GunTables.Length - 1.4f;
        ShowWorldSide(Instance(BackpackPath, armoury, new Vector3(edge, top, 0.35f), Quaternion.Euler(0f, 30f, 0f)));
        Instance(AmmoCratePath, armoury, new Vector3(edge - 0.7f, 0f, 0.4f), Quaternion.Euler(0f, 90f, 0f));
        // A loot crate rolls a part from its table (CrateLoot) when first opened; the scene scope injects it.
        GameObject crate = Instance(LootCratePath, armoury, new Vector3(5.6f, 0f, 0.4f), Quaternion.Euler(0f, -90f, 0f));

        for (int t = 0; t < 2; t++)
        {
            float x = t == 0 ? 0f : 3.2f;
            top = Table(armoury, "PartsTable" + (t + 1), new Vector3(x, 0f, 0f));
            for (int i = 0; i < 8; i++)
            {
                int index = t * 8 + i;
                var position = new Vector3(x - 0.7f + (i % 4) * 0.46f, top, i < 4 ? -0.18f : 0.2f);
                ShowWorldSide(Instance($"{Parts}{PartNames[index]}/{PartNames[index]}.prefab", armoury, position, Quaternion.Euler(0f, -90f, 0f)));
            }
        }
        return crate;
    }

    // The range round the origin, down +Z (turned to face -Z after): a dummy and a distance board at each distance, two more
    // dummies beside the 10 m one, the backstop at 115 m and the firing line at 3 m. Every dummy has a head (Hitbox × 2, as
    // enemies' heads). On the left a lane of moving dummies (user, 2026-12-08): one walking at 25 m, one running at 50 m.
    // Right of the lane, past the firing line, the range board (RangeScoreboard). Returns the board.
    static GameObject Range(Transform range, TMP_FontAsset font, Material block, Material post, Material target)
    {
        Material head = Colour("TargetHead", new Color(0.95f, 0.78f, 0.22f), 0f, 0.15f);
        foreach (int distance in Distances)
        {
            Dummy(range, $"Dummy_{distance}m", new Vector3(0f, 0f, distance), target, head, post);
            Board(range, distance, font, post);
        }
        Dummy(range, "Dummy_10m_Left", new Vector3(-2.5f, 0f, 10f), target, head, post);
        Dummy(range, "Dummy_10m_Right", new Vector3(2.5f, 0f, 10f), target, head, post);
        MovingDummy(range, "Moving_25m_Walk", new Vector3(MovingLaneX, 0f, 25f), 1.5f, font, target, head, post);
        MovingDummy(range, "Moving_50m_Run", new Vector3(MovingLaneX, 0f, 50f), 4.5f, font, target, head, post);
        Box(range, "Backstop", new Vector3(0f, 4f, 115f), new Vector3(40f, 8f, 1f), block);
        Box(range, "FiringLine", new Vector3(0f, 0.01f, 3f), new Vector3(12f, 0.02f, 0.08f), post);
        return Scoreboard(range, font);
    }

    // The moving lane's middle (range-local X: left of the main lane, seen from the firing line) and how far they go each way.
    const float MovingLaneX = -9f, MovingHalfWidth = 3f;

    // A dummy on a mover that walks it back and forth across the lane (MovingTarget), its speed on a sign above its path.
    static void MovingDummy(Transform range, string name, Vector3 position, float speed, TMP_FontAsset font, Material body, Material head, Material post)
    {
        var mover = new GameObject(name).transform;
        mover.SetParent(range, false);
        mover.position = position;
        var moving = mover.gameObject.AddComponent<MovingTarget>();
        var so = new SerializedObject(moving);
        so.FindProperty("_speed").floatValue = speed;
        so.FindProperty("_halfWidth").floatValue = MovingHalfWidth;
        so.ApplyModifiedPropertiesWithoutUndo();
        Dummy(mover, "Dummy", position, body, head, post);
        float size = 0.5f + position.z * 0.012f;
        TextMeshPro sign = Label(range, name + "_Sign", $"{(speed < 3f ? "walk" : "run")} {speed:0.#} m/s", font, size * 8f,
            position + new Vector3(0f, 3.2f + size, 0f), Quaternion.identity, new Vector2(size * 8f, size * 1.6f));
        sign.color = Color.white;
        Box(range, name + "_Track", position + new Vector3(0f, 0.01f, 0f), new Vector3(2f * MovingHalfWidth + 0.8f, 0.02f, 0.8f), post);
    }

    // The range board: a dark panel right of the lane, just past the firing line, facing it (the left side would block the
    // moving lane); RangeScoreboard writes on it.
    static GameObject Scoreboard(Transform range, TMP_FontAsset font)
    {
        var root = new GameObject("RangeBoard").transform;
        root.SetParent(range, false);
        root.localPosition = new Vector3(4.4f, 0f, 7f);
        Box(root, "Panel", root.position + new Vector3(0f, 1.9f, 0.04f), new Vector3(3.6f, 2f, 0.06f), PlateMaterial());
        Box(root, "Leg", root.position + new Vector3(0f, 0.45f, 0.08f), new Vector3(0.1f, 0.9f, 0.1f), PlateMaterial());
        TextMeshPro text = Label(root, "Text", "", font, 2.4f, root.position + new Vector3(0f, 1.9f, 0f), Quaternion.identity, new Vector2(3.3f, 1.8f));
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = Color.white;
        var board = root.gameObject.AddComponent<RangeScoreboard>();
        var so = new SerializedObject(board);
        so.FindProperty("_text").objectReferenceValue = text;
        so.ApplyModifiedPropertiesWithoutUndo();
        return root.gameObject;
    }

    // Set after the range is turned into place: the zone is in world space.
    static void Zone(GameObject scoreboard)
    {
        var so = new SerializedObject(scoreboard.GetComponent<RangeScoreboard>());
        so.FindProperty("_zone").boundsValue = RangeZone;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AmmoBox(Transform parent, string name, int count, Vector3 position)
    {
        GameObject box = Instance($"{Weapons}_Shared/Ammo/{name}.prefab", parent, position, Quaternion.identity);
        var so = new SerializedObject(box.GetComponent<WorldItem>());
        so.FindProperty("_count").intValue = count;
        so.ApplyModifiedPropertiesWithoutUndo();
        ShowWorldSide(box);
    }

    // In the editor the pickup shows as play will: only its World child (WorldItem does the same on Awake).
    static void ShowWorldSide(GameObject item)
    {
        GameObject world = item.TryGetComponent(out WorldItem worldItem) ? worldItem.WorldModel : null;
        if (world == null)
            return;
        foreach (Transform child in item.transform)
            child.gameObject.SetActive(child.gameObject == world);
    }

    // A table; returns the height of its top.
    static float Table(Transform parent, string name, Vector3 position)
    {
        GameObject table = Instance(TablePath, parent, position, Quaternion.identity);
        table.name = name;
        table.isStatic = true;
        Bounds bounds = table.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
        if (table.GetComponentInChildren<Collider>() == null)
            table.AddComponent<BoxCollider>();
        return bounds.max.y;
    }

    static void Dummy(Transform parent, string name, Vector3 position, Material body, Material head, Material post)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        shape.name = "Body";
        shape.transform.SetParent(root.transform, false);
        shape.transform.localPosition = new Vector3(0f, 1f, 0f);
        shape.transform.localScale = new Vector3(0.6f, 0.8f, 0.6f);
        shape.GetComponent<MeshRenderer>().sharedMaterial = body;
        Object.DestroyImmediate(shape.GetComponent<Collider>());
        var collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 1f, 0f);
        collider.height = 1.6f;
        collider.radius = 0.3f;
        // The head: hits on it deal twice the damage and count as head hits, as on enemies (Hitbox's default).
        GameObject top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        top.name = "Head";
        top.transform.SetParent(root.transform, false);
        top.transform.localPosition = new Vector3(0f, 2.02f, 0f);
        top.transform.localScale = Vector3.one * 0.36f;
        top.GetComponent<MeshRenderer>().sharedMaterial = head;
        top.AddComponent<Hitbox>();
        var dummy = root.AddComponent<TargetDummy>();
        var so = new SerializedObject(dummy);
        so.FindProperty("_body").objectReferenceValue = root.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        Box(parent, name + "_Base", position + new Vector3(0f, 0.05f, 0f), new Vector3(0.7f, 0.1f, 0.7f), post);
    }

    // The distance on a post beside the lane, sized to stay readable from the firing line.
    static void Board(Transform parent, int distance, TMP_FontAsset font, Material post)
    {
        float size = 0.5f + distance * 0.012f;
        Box(parent, $"Post_{distance}m", new Vector3(1.6f, size + 0.6f, distance), new Vector3(0.08f, (size + 0.6f) * 2f, 0.08f), post);
        var label = new GameObject($"Label_{distance}m").AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.position = new Vector3(1.6f, size * 2f + 1.2f, distance - 0.05f);
        label.font = font;
        label.fontSize = size * 10f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.rectTransform.sizeDelta = new Vector2(size * 4f, size * 1.6f);
        label.text = distance + " m";
    }

    // The dev gun readout (GunReadout) top left, under the HUD so its scope injects it, drawn below the inventory screen.
    // Hidden at start (DevToolsPanel shows it).
    static Behaviour Readout(Transform hud, TMP_FontAsset font)
    {
        var root = new GameObject("GunReadout", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(hud, false);
        Transform inventory = hud.Find("Inventory");
        root.SetSiblingIndex(inventory != null ? inventory.GetSiblingIndex() : hud.childCount - 1);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(24f, -24f);
        root.sizeDelta = new Vector2(520f, 640f);
        var background = root.gameObject.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.55f);
        background.raycastTarget = false;

        var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(root, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(14f, 12f);
        text.rectTransform.offsetMax = new Vector2(-14f, -12f);
        text.font = font;
        text.fontSize = 17f;
        text.color = new Color(0.92f, 0.93f, 0.95f);
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        var readout = root.gameObject.AddComponent<GunReadout>();
        var so = new SerializedObject(readout);
        so.FindProperty("_text").objectReferenceValue = text;
        so.ApplyModifiedPropertiesWithoutUndo();
        return Hidden(readout);
    }

    // Off at start but active, so it still wakes and unsubscribes: its own canvas and the view off (DevToolsPanel.Show).
    static Behaviour Hidden(Behaviour view)
    {
        view.gameObject.AddComponent<Canvas>().enabled = false;
        view.enabled = false;
        return view;
    }

    // The aim trace (AimTrace) on the right edge: the crosshair's last 2 s, magnified, to tune the hip wobble by eye.
    // Hidden at start (DevToolsPanel shows it).
    static Behaviour Trace(Transform hud, TMP_FontAsset font)
    {
        var root = new GameObject("AimTrace", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(hud, false);
        Transform readout = hud.Find("GunReadout");
        root.SetSiblingIndex(readout != null ? readout.GetSiblingIndex() + 1 : hud.childCount - 1);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 0.5f);
        root.anchoredPosition = new Vector2(-24f, -20f);
        root.sizeDelta = new Vector2(400f, 400f);
        var background = root.gameObject.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.55f);
        background.raycastTarget = false;
        root.gameObject.AddComponent<RectMask2D>();

        var graphic = new GameObject("Path", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<AimTraceGraphic>();
        graphic.rectTransform.SetParent(root, false);
        graphic.rectTransform.anchorMin = graphic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        graphic.rectTransform.sizeDelta = Vector2.zero;
        graphic.color = new Color(0.45f, 0.9f, 1f);
        graphic.raycastTarget = false;

        var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(root, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(10f, 8f);
        label.rectTransform.offsetMax = new Vector2(-10f, -8f);
        label.font = font;
        label.fontSize = 14f;
        label.color = new Color(0.92f, 0.93f, 0.95f, 0.8f);
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;
        label.text = "Aim path, last 2 s, x3. Even dot spacing = even speed. Ring: wobble envelope";

        var trace = root.gameObject.AddComponent<AimTrace>();
        var so = new SerializedObject(trace);
        so.FindProperty("_graphic").objectReferenceValue = graphic;
        so.ApplyModifiedPropertiesWithoutUndo();
        return Hidden(trace);
    }

    // The pause menu's dev tools (DevToolsPanel), user 2026-12-08. Dev text, not localized, like the console. A tool: label,
    // the console statement that names its current option (null = the panel remembers), whether its first option runs at
    // start, its options (name, statements split by ';'). One option = a one-shot button.
    static (string label, string state, bool atStart, (string name, string statement)[] options)[] Tools => new (string, string, bool, (string, string)[])[]
    {
        Toggle("Gun stats", "dev.gunstats", true),
        Toggle("Aim path", "dev.aimpath", true),
        Toggle("God mode", "cheat.god", true),
        Toggle("Infinite ammo", "cheat.infammo", true),
        Toggle("Enemies ignore me", "cheat.notarget", true),
        Toggle("Autopilot", "cheat.autopilot", true),
        Toggle("Freeze needs", "cheat.needsfreeze", true),
        Toggle("Freeze enemies", "enemy.freeze", false),
        Toggle("Enemy labels", "lab.debug", false),
        ("FPS counter", null, false, new[] { ("off", "afps.hide"), ("on", "afps.show") }),
        ("Game speed", null, false, new[] { ("1", "time.scale 1"), ("0.5", "time.scale 0.5"), ("0.25", "time.scale 0.25") }),
        ("Time of day", null, true, new[]
        {
            ("Day", "clock.set 12; clock.freeze on"), ("Dusk", "clock.set 17; clock.freeze on"),
            ("Night", "clock.set 1; clock.freeze on"), ("running", "clock.freeze off"),
        }),
        ("Spawn count", "lab.count", false, new[] { ("1", "lab.count 1"), ("3", "lab.count 3"), ("5", "lab.count 5"), ("10", "lab.count 10") }),
        ("Spawn variant", "lab.variant", false, new[] { ("normal", "lab.variant normal"), ("elite", "lab.variant elite"), ("champion", "lab.variant champion") }),
        Once("Go: start (L)", "lab.home"),
        Once("Go: firing line", "cheat.tp 0,0.05,-51 180"),
        Once("Go: fight area", Teleport(AreaCentre + new Vector3(0f, 0.05f, 3f - AreaSize.y * 0.5f))),
        Once("Go: ledge top", Teleport(AreaCentre + LedgeOffset + new Vector3(0f, LedgeHeight + 0.05f, 0f))),
        Once("Go: meadow pond", Teleport(AreaCentre + MeadowCorner + new Vector3(PondCentre.x + 5f, 0.6f, PondCentre.y + 4f))),
        Once("Go: walk-up boulder", Teleport(AreaCentre + BoulderOffset * 0.8f + new Vector3(0f, 0.05f, 0f))),
        Once("Go: interactions", "cheat.tp 36,0.05,-49 0"),
        Once("Give test kit", "lab.kit"),
        Once("Add ammo", "cheat.ammo"),
        Once("Refill meters", "cheat.meter all"),
        Once("Kill all enemies", "cheat.killall"),
        Once("Clear fight area (K)", "lab.clear"),
        Once("Reset lab", "lab.reset"),
        Once("Reset range board", "range.reset"),
    };

    static string Teleport(Vector3 at) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, "cheat.tp {0:0.##},{1:0.##},{2:0.##} 0", at.x, at.y, at.z);

    // An off / on tool on a command taking on / off; readable = its no-argument form answers on / off.
    static (string, string, bool, (string, string)[]) Toggle(string label, string command, bool readable) =>
        (label, readable ? command : null, false, new[] { ("off", command + " off"), ("on", command + " on") });

    static (string, string, bool, (string, string)[]) Once(string label, string statement) =>
        (label, null, false, new[] { ("", statement) });

    // A page on the right of this scene's pause menu (under its Page, so it hides with the save slots): a title, two columns
    // of buttons copied from Resume (without its localized label), the last answer under them. DevToolsPanel sits on the
    // menu itself, which stays active.
    static void DevTools(Transform hud, Behaviour gunStats, Behaviour aimPath)
    {
        Transform menu = hud.Find("PauseMenu") ?? throw new Exception("HUD has no PauseMenu");
        Transform page = menu.Find("Page") ?? throw new Exception("PauseMenu has no Page");
        GameObject template = page.Find("Buttons/Resume")?.gameObject ?? throw new Exception("PauseMenu has no Resume button");
        TMP_FontAsset menuFont = page.Find("Title").GetComponent<TMP_Text>().font;

        var root = new GameObject("DevTools", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(page, false);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 1f);
        root.anchoredPosition = new Vector2(-60f, -90f);
        root.sizeDelta = new Vector2(740f + 2f * Pad, 905f);
        // Dark backing, so the labels read over the lit scene (the menu's own Shade only covers the left).
        var backing = root.gameObject.AddComponent<Image>();
        backing.color = new Color(0.05f, 0.06f, 0.08f, 0.88f);
        backing.raycastTarget = false;

        var title = new GameObject("Title", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        Pin(title.rectTransform, root, 0f, new Vector2(740f, 60f));
        title.font = menuFont;
        title.fontSize = 40f;
        title.alignment = TextAlignmentOptions.Left;
        title.raycastTarget = false;
        title.text = "Dev tools";

        const int columns = 2;
        var cell = new Vector2(362f, 48f);
        var spacing = new Vector2(16f, 8f);
        var grid = new GameObject("Buttons", typeof(RectTransform)).AddComponent<GridLayoutGroup>();
        int rows = (Tools.Length + columns - 1) / columns;
        Pin((RectTransform)grid.transform, root, 76f, new Vector2(740f, rows * (cell.y + spacing.y)));
        grid.cellSize = cell;
        grid.spacing = spacing;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;

        var buttons = new Button[Tools.Length];
        for (int i = 0; i < Tools.Length; i++)
        {
            GameObject copy = Object.Instantiate(template, grid.transform, false);
            copy.name = Tools[i].label;
            if (copy.TryGetComponent(out LayoutElement element))
                Object.DestroyImmediate(element);
            var label = copy.GetComponentInChildren<TMP_Text>(true);
            foreach (MonoBehaviour behaviour in label.GetComponents<MonoBehaviour>())
                if (behaviour.GetType().Name == "LocalizeStringEvent")
                    Object.DestroyImmediate(behaviour);
            label.enableAutoSizing = true;
            label.fontSizeMin = 16f;
            label.fontSizeMax = 26f;
            label.text = Tools[i].label;
            buttons[i] = copy.GetComponent<Button>();
            buttons[i].navigation = new Navigation { mode = Navigation.Mode.Automatic };
        }

        var status = new GameObject("Status", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        Pin(status.rectTransform, root, 76f + rows * (cell.y + spacing.y) + 6f, new Vector2(740f, 70f));
        status.font = menuFont;
        status.fontSize = 22f;
        status.color = new Color(0.92f, 0.93f, 0.95f, 0.85f);
        status.alignment = TextAlignmentOptions.TopLeft;
        status.raycastTarget = false;

        var panel = menu.gameObject.AddComponent<DevToolsPanel>();
        var so = new SerializedObject(panel);
        so.FindProperty("_page").objectReferenceValue = root.gameObject;
        so.FindProperty("_gunStats").objectReferenceValue = gunStats;
        so.FindProperty("_aimPath").objectReferenceValue = aimPath;
        so.FindProperty("_status").objectReferenceValue = status;
        SerializedProperty list = so.FindProperty("_tools");
        list.arraySize = Tools.Length;
        for (int i = 0; i < Tools.Length; i++)
        {
            SerializedProperty tool = list.GetArrayElementAtIndex(i);
            tool.FindPropertyRelative("Label").stringValue = Tools[i].label;
            tool.FindPropertyRelative("Button").objectReferenceValue = buttons[i];
            tool.FindPropertyRelative("State").stringValue = Tools[i].state ?? "";
            tool.FindPropertyRelative("ApplyAtStart").boolValue = Tools[i].atStart;
            SerializedProperty options = tool.FindPropertyRelative("Options");
            options.arraySize = Tools[i].options.Length;
            for (int o = 0; o < Tools[i].options.Length; o++)
            {
                options.GetArrayElementAtIndex(o).FindPropertyRelative("Name").stringValue = Tools[i].options[o].name;
                options.GetArrayElementAtIndex(o).FindPropertyRelative("Statement").stringValue = Tools[i].options[o].statement;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // The dev tools page's inner margin.
    const float Pad = 24f;

    // A child of `parent` pinned to its top left inside the margin, `top` px below it.
    static void Pin(RectTransform rect, RectTransform parent, float top, Vector2 size)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(Pad, -top - Pad * 0.5f);
        rect.sizeDelta = size;
    }

    // The region groups, left to right, centred on x = 0: a floor plate per group with its name at the front, the front row's
    // pedestals, then the back row's.
    static void Showcase(Transform root, TMP_FontAsset font, Material post, System.Collections.Generic.List<CreatureShowcase> showcases)
    {
        var plate = GroupMaterial();
        float[] widths = Groups.Select(g => Mathf.Max(RowWidth(g.front), RowWidth(g.back)) + 2f * GroupPad).ToArray();
        float x = -(widths.Sum() + GroupGap * (Groups.Length - 1)) * 0.5f;
        for (int g = 0; g < Groups.Length; g++)
        {
            var group = Groups[g];
            var node = new GameObject(group.region).transform;
            node.SetParent(root, false);
            float centreX = x + widths[g] * 0.5f;
            x += widths[g] + GroupGap;
            float frontDepth = RowDepth(group.front), backDepth = RowDepth(group.back);
            float depth = 2f * GroupPad + frontDepth + (backDepth > 0f ? RowGap + backDepth : 0f);
            Box(node, "Plate", new Vector3(centreX, 0.02f, GroupsFront + depth * 0.5f), new Vector3(widths[g], 0.04f, depth), plate);
            Label(node, "Title", group.region, font, 4f, new Vector3(centreX, 0.06f, GroupsFront + 0.9f), Quaternion.Euler(90f, 0f, 0f), new Vector2(widths[g], 2f));
            float frontZ = GroupsFront + GroupPad + frontDepth * 0.5f + 1f;
            Row(node, group.front, centreX, frontZ, font, post, showcases);
            if (backDepth > 0f)
                Row(node, group.back, centreX, frontZ + frontDepth * 0.5f + RowGap + backDepth * 0.5f, font, post, showcases);
        }
    }

    static float RowWidth((string, string, float, string, string, string)[] row) =>
        row.Length == 0 ? 0f : row.Sum(Width) + PedestalGap * (row.Length - 1);

    static float RowDepth((string, string, float, string, string, string)[] row) => row.Length == 0 ? 0f : row.Max(Depth);

    // A ranked kind takes three small stands side by side (I, II, III) behind one shared plate; others one pedestal.
    static float Width((string label, string model, float scale, string card, string clips, string notes) entry) =>
        Ranked(entry) is { } ranked ? ranked.stands.Sum() + RankGap * (ranked.stands.Length - 1) : Footprint(entry);

    static float Depth((string label, string model, float scale, string card, string clips, string notes) entry) =>
        Ranked(entry) is { } ranked ? ranked.stands.Max() : Footprint(entry);

    static void Row(Transform group, (string, string, float, string, string, string)[] row, float centreX, float z, TMP_FontAsset font, Material post,
        System.Collections.Generic.List<CreatureShowcase> showcases)
    {
        float x = centreX - RowWidth(row) * 0.5f;
        foreach (var entry in row)
        {
            float width = Width(entry);
            var slot = new GameObject(entry.Item1).transform;
            slot.SetParent(group, false);
            slot.SetPositionAndRotation(new Vector3(x + width * 0.5f, 0f, z), Quaternion.Euler(0f, 180f, 0f));
            x += width + PedestalGap;
            if (Ranked(entry) is { } ranked)
            {
                RankStands(slot, entry, ranked, font, post, showcases);
                continue;
            }
            float size = Footprint(entry);
            Box(slot, "Pedestal", slot.position + new Vector3(0f, 0.25f, 0f), new Vector3(size, 0.5f, size), post);
            CreatureShowcase single = Pedestal(slot, entry, font, size);
            showcases.Add(single);
            Caption(slot, single, font, "");
            MovesButton(slot, entry, size * 0.5f + 0.75f, -size * 0.5f - 0.5f, font, new[] { single });
        }
    }

    const float RankGap = 0.35f, RankStandMin = 1f, RankStandHeight = 0.4f;
    // Numerals over the rank stands, in the ranks' colours (EnemyHealthBarsHud's pips).
    static readonly Color[] RankColours = { new(0.45f, 0.85f, 0.4f), new(0.4f, 0.65f, 1f), new(1f, 0.32f, 0.25f) };

    // A ranked kind's showcase data: its definition, rank colours, each rank's model scale (its mid size roll x the rank's) and
    // stand width; null for unranked kinds.
    static readonly System.Collections.Generic.Dictionary<string, (MB13.Aipocalypse.Core.EnemySystem.EnemyDefinition definition,
        MB13.Aipocalypse.Core.EnemySystem.RankLook look, float[] scales, float[] stands)?> RankedCache = new();

    static (MB13.Aipocalypse.Core.EnemySystem.EnemyDefinition definition, MB13.Aipocalypse.Core.EnemySystem.RankLook look, float[] scales, float[] stands)? Ranked(
        (string label, string model, float scale, string card, string clips, string notes) entry)
    {
        if (RankedCache.TryGetValue(entry.model, out var known))
            return known;
        var card = entry.card != null ? AssetDatabase.LoadAssetAtPath<MB13.Aipocalypse.Core.EnemySystem.EnemySpawnCard>(entry.card) : null;
        GameObject prefab = card != null && card.PickVariant(0f) is { } variant ? variant.gameObject : null;
        var brain = prefab != null ? prefab.GetComponent<MB13.Aipocalypse.Core.EnemySystem.EnemyBrain>() : null;
        var definition = brain != null ? brain.Definition : null;
        (MB13.Aipocalypse.Core.EnemySystem.EnemyDefinition, MB13.Aipocalypse.Core.EnemySystem.RankLook, float[], float[])? result = null;
        if (definition != null && definition.Ranks != null)
        {
            Vector2 size = definition.SizeRange.x > 0f && definition.SizeRange.y > 0f ? definition.SizeRange : Vector2.one;
            float footprint = Footprint(entry);
            var scales = new float[MB13.Aipocalypse.Core.EnemySystem.EnemyRankSettings.Count];
            var stands = new float[scales.Length];
            for (int i = 0; i < scales.Length; i++)
            {
                float grow = (size.x + size.y) * 0.5f * definition.Ranks.Get(i + 1).Scale;
                scales[i] = entry.scale * grow;
                // The pedestal's footprint without its margin, grown, with a smaller margin.
                stands[i] = Mathf.Max(RankStandMin, (footprint - 0.3f) * grow + 0.2f);
            }
            result = (definition, prefab.GetComponent<MB13.Aipocalypse.Core.EnemySystem.RankLook>(), scales, stands);
        }
        RankedCache[entry.model] = result;
        return result;
    }

    // Three small stands, rank I on the left as seen from the plate, each with its rank's creature (its colour and size), a
    // numeral over it and E to fight that rank; one wide plate in front for all three: name, role, then a line per rank
    // (stats and its move; user, 2026-12-12).
    static void RankStands(Transform slot, (string label, string model, float scale, string card, string clips, string notes) entry,
        (MB13.Aipocalypse.Core.EnemySystem.EnemyDefinition definition, MB13.Aipocalypse.Core.EnemySystem.RankLook look, float[] scales, float[] stands) ranked,
        TMP_FontAsset font, Material post, System.Collections.Generic.List<CreatureShowcase> showcases)
    {
        float width = Width(entry), depth = Depth(entry);
        var rankShowcases = new System.Collections.Generic.List<CreatureShowcase>();
        // Rank I at world -X: the left as seen from the plate (from -Z, looking +Z).
        float x = -width * 0.5f;
        for (int i = 0; i < ranked.stands.Length; i++)
        {
            float size = ranked.stands[i];
            int rank = i + 1;
            var stand = new GameObject("Rank " + MB13.Aipocalypse.Core.EnemySystem.EnemyRankSettings.Numeral(rank)).transform;
            stand.SetParent(slot, false);
            stand.SetPositionAndRotation(slot.position + new Vector3(x + size * 0.5f, 0f, 0f), slot.rotation);
            x += size + RankGap;
            Box(stand, "Pedestal", stand.position + new Vector3(0f, RankStandHeight * 0.5f, 0f), new Vector3(size, RankStandHeight, size), post);
            CreatureShowcase showcase = Pedestal(stand, entry, font, size, rank, ranked.scales[i], ranked.look);
            showcases.Add(showcase);
            float top = stand.GetComponentsInChildren<Renderer>().Where(r => r.name != "Pedestal" && r is not ParticleSystemRenderer)
                .Select(r => r.bounds.max.y).DefaultIfEmpty(1.5f).Max();
            TextMeshPro numeral = Label(stand, "Numeral", MB13.Aipocalypse.Core.EnemySystem.EnemyRankSettings.Numeral(rank), font, 3f,
                new Vector3(stand.position.x, top + 0.35f, stand.position.z), Quaternion.identity, new Vector2(1.5f, 0.8f));
            numeral.color = RankColours[i];
            numeral.rectTransform.sizeDelta = new Vector2(2.2f, 1.2f);
            numeral.alignment = TextAlignmentOptions.Bottom;
            var captionSo = new SerializedObject(showcase);
            captionSo.FindProperty("_caption").objectReferenceValue = numeral;
            captionSo.ApplyModifiedPropertiesWithoutUndo();
            rankShowcases.Add(showcase);
        }
        MovesButton(slot, entry, Mathf.Clamp(width, 2.8f, 4.4f) * 0.5f + 0.75f, -depth * 0.5f - 0.7f, font, rankShowcases.ToArray());
        float plateWidth = Mathf.Clamp(width, 2.8f, 4.4f);
        const float plateHeight = 1.15f;
        Quaternion lean = Quaternion.Euler(40f, 0f, 0f);
        Vector3 platePosition = slot.position + new Vector3(0f, 0.45f, -depth * 0.5f - 0.7f);
        GameObject board = Box(slot, "Nameplate", platePosition, new Vector3(plateWidth, plateHeight, 0.06f), PlateMaterial());
        board.transform.rotation = lean;
        TextMeshPro sign = Label(slot, "Sign", entry.label, font, 1.2f, platePosition + lean * new Vector3(0f, 0f, -0.04f), lean,
            new Vector2(plateWidth - 0.14f, plateHeight - 0.08f));
        sign.enableAutoSizing = true;
        sign.fontSizeMin = 0.3f;
        sign.fontSizeMax = 2.4f;
        sign.alignment = TextAlignmentOptions.Top;
        // The name smaller than on a single pedestal's plate so the rank lines get the room (auto-size fits the whole text).
        sign.text = $"<size=75%>{entry.label}</size>\n<size=58%>{RankDetails(entry, ranked.definition)}</size>";
    }

    // The shared plate's lines: role, then per rank its health, damage, the reference rifle's body-hit kill time and its move.
    static string RankDetails((string label, string model, float scale, string card, string clips, string notes) entry,
        MB13.Aipocalypse.Core.EnemySystem.EnemyDefinition definition)
    {
        string[] parts = (entry.notes ?? "").Split('\n');
        string[] moves = parts.Length > 2 ? parts[2].Split('|') : new string[0];
        var settings = AssetDatabase.LoadAssetAtPath<MB13.Aipocalypse.Core.EnemySystem.EnemySystemSettings>("Assets/_Game/Data/Enemies/EnemySystemSettings.asset");
        var gun = settings != null ? settings.ReferenceGun : null;
        float health = definition.BaseStat(MB13.Aipocalypse.Core.EnemySystem.EnemyStat.MaxHealth);
        float damage = definition.BaseStat(MB13.Aipocalypse.Core.EnemySystem.EnemyStat.AttackDamage);
        var lines = new System.Text.StringBuilder($"<b>{parts[0]}</b>");
        for (int rank = 1; rank <= MB13.Aipocalypse.Core.EnemySystem.EnemyRankSettings.Count; rank++)
        {
            var row = definition.Ranks.Get(rank);
            float hp = health * row.HealthMultiplier;
            string kill = gun != null && gun.Fire.Damage > 0f ? $" · {gun.name} {(Mathf.Ceil(hp / gun.Fire.Damage) - 1f) * gun.Fire.SecondsPerShot:0.0} s" : "";
            string colour = ColorUtility.ToHtmlStringRGB(RankColours[rank - 1]);
            string move = rank - 1 < moves.Length ? $" · {moves[rank - 1]}" : "";
            lines.Append($"\n<color=#{colour}><b>{MB13.Aipocalypse.Core.EnemySystem.EnemyRankSettings.Numeral(rank)}</b></color>  {hp:0} HP · {damage * row.DamageMultiplier:0}/hit{kill}<alpha=#CC>{move}<alpha=#FF>");
        }
        if (parts.Length > 1)
            lines.Append($"\n<size=75%><alpha=#AA>{parts[1]}</size>");
        return lines.ToString();
    }

    // The fight area round AreaCentre: 3 m walls on three sides, the open side's red floor line, cover inside.
    static void Arena(Transform arena, Material block, Material post)
    {
        Vector3 c = AreaCentre;
        float halfX = AreaSize.x * 0.5f, halfZ = AreaSize.y * 0.5f;
        Box(arena, "Wall_Back", c + new Vector3(0f, 1.5f, halfZ + 0.5f), new Vector3(AreaSize.x + 2f, 3f, 1f), block);
        Box(arena, "Wall_Left", c + new Vector3(-halfX - 0.5f, 1.5f, 0f), new Vector3(1f, 3f, AreaSize.y), block);
        Box(arena, "Wall_Right", c + new Vector3(halfX + 0.5f, 1.5f, 0f), new Vector3(1f, 3f, AreaSize.y), block);
        GameObject line = Box(arena, "Boundary", c + new Vector3(0f, 0.015f, -halfZ), new Vector3(AreaSize.x, 0.03f, 0.5f), BoundaryMaterial());
        Object.DestroyImmediate(line.GetComponent<Collider>());
        // Cover keeps to the sides and corners, outside the ring: the middle stays open. Nature, not blocks (user, 2026-12-12).
        Nature(arena, c);
        Ring(arena, c, RingDiameter * 0.5f);
        // A ledge 3 m up with an 8 m ramp onto it (about 20 degrees), and one-way drops off its other three sides.
        Vector3 ledge = c + LedgeOffset;
        Box(arena, "Ledge", ledge + Vector3.up * (LedgeHeight * 0.5f), new Vector3(LedgeSize, LedgeHeight, LedgeSize), block);
        // Its top end sinks 0.3 m into the ledge so the walkable surface reaches the top (at -7 it stopped 0.5 m short).
        GameObject ramp = Box(arena, "Ramp", ledge + new Vector3(0f, 1.5f, -6.2f), new Vector3(4f, 0.4f, 8.6f), post);
        ramp.transform.rotation = Quaternion.Euler(-20.4f, 0f, 0f);
        DropLinks(arena, ledge);
    }

    const string BKMeadows = "Assets/_StoreAssets/Env/BK/PureNature_Meadows/Prefabs/";
    const string BKBoulder = "Assets/_StoreAssets/Env/BK/PureNature_Redwood/Prefabs/Rocks/Boulder_0.prefab";
    const string BKLotus = "Assets/_StoreAssets/Env/BK/PureNature_AsianValley/Prefabs/Plants/Lotus_";
    const string DetailPrefabs = "Assets/_Game/Environment/Vegetation/DetailS/";
    const string TerrainLayers = "Assets/_Game/Environment/TerrainLayers/";
    const string PondMaterial = "Assets/_Game/Environment/Water/Water_Pond.mat";
    // The meadow berm (arena-local corner, x then z), its pond's centre in it, the pond's level, the berm's height.
    static readonly Vector3 MeadowCorner = new(-25f, 0.02f, -24f);
    static readonly Vector2 MeadowSize = new(12f, 13f), PondCentre = new(6.5f, 6.5f);
    const float PondLevel = 0.38f, BermHeight = 0.55f;
    static readonly Vector3 BoulderOffset = new(-17f, 0f, 14f);
    // The pond's water renderer (SpawnInstaller's water bodies: wading there slows the player).
    static Renderer PondWater;

    // Trees, stones and bushes from the BK Meadows pack (Should) where the blocks stood, the Redwood boulder as a slope players
    // and enemies walk up, and the meadow berm with its pond (Meadow).
    static void Nature(Transform arena, Vector3 c)
    {
        var random = new System.Random(12);
        var nature = new GameObject("Nature").transform;
        nature.SetParent(arena, false);
        nature.gameObject.AddComponent<MB13.Aipocalypse.Core.EnvironmentSystem.BKFoliageGlobals>();
        (string prefab, Vector2 at, float scale)[] trees =
        {
            ("Trees/Oak1", new(21.5f, -13f), 1f), ("Trees/Elm1", new(21f, 1f), 1f), ("Trees/Birch2", new(-21.5f, 0f), 1f),
            ("Trees/Birch3", new(-19.5f, 4.5f), 0.9f), ("Trees/Cypres2", new(-8f, 22f), 1f), ("Trees/Cypres2", new(8f, 22f), 1.1f),
            ("Trees/Birch1", new(-22f, -8f), 1f), ("Trees/Oak1", new(22f, 22f), 0.8f),
        };
        foreach (var tree in trees)
            Crown(Place(nature, BKMeadows + tree.prefab + ".prefab", c + new Vector3(tree.at.x, 0f, tree.at.y), tree.scale, random));
        (string prefab, Vector2 at)[] bushes =
        {
            ("Trees/Bush1", new(19.5f, -15f)), ("Trees/Bush2", new(23f, -10f)), ("Trees/Bush3", new(19f, 3f)), ("Trees/Bush1", new(-23f, 2.5f)),
            ("Trees/Bush2", new(-6f, 23.5f)), ("Trees/Bush3", new(10f, 23.5f)),
        };
        foreach (var bush in bushes)
            Place(nature, BKMeadows + bush.prefab + ".prefab", c + new Vector3(bush.at.x, 0f, bush.at.y), 1f, random);
        // Stone clusters: low cover by the entrance (the old low wall's place), at the back, by the boulder.
        Stones(nature, c + new Vector3(17f, 0f, -21f), new[] { "Stone3", "Stone2", "Stone3", "Stone1" }, 2.2f, random);
        Stones(nature, c + new Vector3(0f, 0f, 22.5f), new[] { "Stone4", "Stone2", "Stone1", "Stone1" }, 2f, random);
        Stones(nature, c + new Vector3(-21.5f, 0f, 20f), new[] { "Stone2", "Stone1", "Stone1" }, 1.6f, random);
        Stones(nature, c + new Vector3(22f, 0f, -3f), new[] { "Stone1", "Stone2" }, 1.4f, random);
        Boulder(nature, c);
        Meadow(nature, c, random);
        Spots(nature, c);
    }

    // A tree's crown for flyers (TreeCrown, 156): from its renderers' bounds, leaves from 35% of its height up.
    static void Crown(GameObject tree)
    {
        Physics.SyncTransforms();
        Bounds bounds = default;
        bool any = false;
        foreach (Renderer r in tree.GetComponentsInChildren<Renderer>())
        {
            if (!any)
                bounds = r.bounds;
            else
                bounds.Encapsulate(r.bounds);
            any = true;
        }
        if (!any)
            return;
        float scale = Mathf.Max(0.01f, tree.transform.lossyScale.y);
        float height = bounds.max.y - tree.transform.position.y;
        var crown = tree.AddComponent<MB13.Aipocalypse.Core.EnemySystem.TreeCrown>();
        crown.Configure(Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.8f / scale, height * 0.35f / scale, height / scale);
    }

    // Marked spots enemies may use (EnemySpot, 123): a perch on the walk-up boulder's top (archers, spitters), a landing ground
    // in the open middle (flyers), an ambush spot by the bushes at the back.
    static void Spots(Transform parent, Vector3 c)
    {
        var spots = new GameObject("EnemySpots").transform;
        spots.SetParent(parent, false);
        Physics.SyncTransforms();
        Vector3 perch = c + BoulderOffset;
        if (Physics.Raycast(perch + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f))
            perch = hit.point;
        Spot(spots, "Perch_Boulder", perch, MB13.Aipocalypse.Core.EnemySystem.EnemySpotKind.Perch, 1.5f);
        Spot(spots, "Landing_Middle", c + new Vector3(0f, 0f, 6f), MB13.Aipocalypse.Core.EnemySystem.EnemySpotKind.Landing, 4f);
        Spot(spots, "Ambush_Back", c + new Vector3(7f, 0f, 21.5f), MB13.Aipocalypse.Core.EnemySystem.EnemySpotKind.Ambush, 1.5f);
    }

    static void Spot(Transform parent, string name, Vector3 at, MB13.Aipocalypse.Core.EnemySystem.EnemySpotKind kind, float radius)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = at;
        go.AddComponent<MB13.Aipocalypse.Core.EnemySystem.EnemySpot>().Configure(kind, radius);
    }

    // A BK prefab on the floor at `position`, turned at random.
    static GameObject Place(Transform parent, string path, Vector3 position, float scale, System.Random random)
    {
        GameObject instance = Instance(path, parent, position, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
        instance.transform.localScale = Vector3.one * scale;
        GameObjectUtility.SetStaticEditorFlags(instance, StaticEditorFlags.BatchingStatic);
        return instance;
    }

    // A cluster of Meadows stones round `centre` (their pivots sit mid-stone: half sunk, as on the world map).
    static void Stones(Transform parent, Vector3 centre, string[] kinds, float spread, System.Random random)
    {
        for (int i = 0; i < kinds.Length; i++)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float distance = i == 0 ? 0f : spread * (0.5f + 0.5f * (float)random.NextDouble());
            Vector3 at = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            Place(parent, BKMeadows + "Rocks/" + kinds[i] + ".prefab", at, i == 0 ? 1.2f : 0.8f + 0.3f * (float)random.NextDouble(), random);
        }
    }

    // The Redwood boulder, stretched to 2.3 wide x 1.6 high: its top climbs ~30° from one end to the other (under the player's
    // 45° slope limit and the enemy grid's), so players and enemies walk up it (about 2.6 m to the top). Its low end is found
    // (the direction whose rim is lowest), turned towards the arena's middle and sunk until it starts with a small step.
    static void Boulder(Transform parent, Vector3 c)
    {
        Vector3 at = c + BoulderOffset;
        GameObject boulder = Instance(BKBoulder, parent, at, Quaternion.identity);
        boulder.name = "WalkUpBoulder";
        boulder.transform.localScale = new Vector3(2.3f, 1.6f, 2.3f);
        Physics.SyncTransforms();
        Collider[] colliders = boulder.GetComponentsInChildren<Collider>();
        float Top(Vector3 point)
        {
            float top = float.NegativeInfinity;
            foreach (Collider collider in colliders)
                if (collider.Raycast(new Ray(new Vector3(point.x, point.y + 30f, point.z), Vector3.down), out RaycastHit hit, 60f))
                    top = Mathf.Max(top, hit.point.y);
            return top;
        }
        // The rim's height where each direction leaves the rock (the last hit marching out from its pivot).
        (float height, float reach) Rim(Vector3 direction)
        {
            float height = float.NegativeInfinity, reach = 0f;
            for (float d = 0f; d < 15f; d += 0.25f)
            {
                float top = Top(boulder.transform.position + direction * d);
                if (top == float.NegativeInfinity)
                    break;
                height = top;
                reach = d;
            }
            return (height, reach);
        }
        Vector3 low = Vector3.forward;
        float lowest = float.MaxValue;
        for (int i = 0; i < 16; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
            (float height, _) = Rim(direction);
            if (height > float.NegativeInfinity && height < lowest)
            {
                lowest = height;
                low = direction;
            }
        }
        Vector3 toward = c - at;
        toward.y = 0f;
        toward.Normalize();
        boulder.transform.rotation = Quaternion.FromToRotation(low, toward);
        Physics.SyncTransforms();
        // Its toe is steep (~42° for 1.5 m): sunk so the point 1.5 m in from the lip is a small step, the toe under the floor.
        (_, float reach) = Rim(toward);
        float inner = Top(boulder.transform.position + toward * (reach - 1.5f));
        boulder.transform.position += Vector3.up * (0.15f - inner);
        Physics.SyncTransforms();
        GameObjectUtility.SetStaticEditorFlags(boulder, StaticEditorFlags.BatchingStatic);
    }

    // A raised meadow in the front-left corner (outside the boss ring): a grassy berm 0.55 m high round a pond, wet mud on its
    // banks (the Mud surface: slower walking, mud steps), tall grass at its back you can crouch in (terrain details, which
    // GrassCover reads), reeds, stones and lily pads. The floor is a flat plane, so the pond sits in the berm, not below it.
    static void Meadow(Transform parent, Vector3 c, System.Random random)
    {
        const int heights = 65, alphas = 64, details = 128;
        // The asset first: the splat textures are only kept as its sub-assets when they are made on a saved TerrainData.
        string dataPath = $"{AssetsDir}/LabMeadow.asset";
        AssetDatabase.DeleteAsset(dataPath);
        var data = new TerrainData { heightmapResolution = heights };
        AssetDatabase.CreateAsset(data, dataPath);
        data.size = new Vector3(MeadowSize.x, 1f, MeadowSize.y);
        data.alphamapResolution = alphas;
        data.SetDetailResolution(details, 16);
        data.SetDetailScatterMode(DetailScatterMode.CoverageMode);
        float Height(float x, float z)
        {
            float edge = Mathf.Min(Mathf.Min(x, MeadowSize.x - x), Mathf.Min(z, MeadowSize.y - z));
            float r = Vector2.Distance(new Vector2(x, z), PondCentre);
            return Mathf.Min(BermHeight * Mathf.SmoothStep(0f, 1f, edge / 3f), BermHeight * Mathf.SmoothStep(0f, 1f, (r - 1.8f) / 1.6f));
        }
        var h = new float[heights, heights];
        for (int j = 0; j < heights; j++)
            for (int i = 0; i < heights; i++)
                h[j, i] = Height(i / (heights - 1f) * MeadowSize.x, j / (heights - 1f) * MeadowSize.y);
        data.SetHeights(0, 0, h);
        data.terrainLayers = new[]
        {
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(TerrainLayers + "Terrain_GrassMeadow.terrainlayer") ?? throw new Exception("no grass layer"),
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(TerrainLayers + "Terrain_WetMud.terrainlayer") ?? throw new Exception("no mud layer"),
        };
        var splat = new float[alphas, alphas, 2];
        for (int j = 0; j < alphas; j++)
            for (int i = 0; i < alphas; i++)
            {
                float r = Vector2.Distance(new Vector2((i + 0.5f) / alphas * MeadowSize.x, (j + 0.5f) / alphas * MeadowSize.y), PondCentre);
                float mud = 1f - Mathf.SmoothStep(0f, 1f, (r - 4f) / 0.8f);
                splat[j, i, 0] = 1f - mud;
                splat[j, i, 1] = mud;
            }
        data.SetAlphamaps(0, 0, splat);
        data.detailPrototypes = new[]
        {
            new DetailPrototype
            {
                prototype = AssetDatabase.LoadAssetAtPath<GameObject>(BKMeadows + "Plants/Grass3.prefab") ?? throw new Exception("no tall grass"),
                usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
                minWidth = 0.5f, maxWidth = 0.8f, minHeight = 1f, maxHeight = 1.4f, density = 3f,
            },
            new DetailPrototype
            {
                prototype = AssetDatabase.LoadAssetAtPath<GameObject>(DetailPrefabs + "BK_GrassMeadows3_Detail.prefab") ?? throw new Exception("no meadow grass"),
                usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
                minWidth = 0.8f, maxWidth = 1.1f, minHeight = 0.9f, maxHeight = 1.2f, density = 2f,
            },
        };
        // Tall grass at the berm's back half, clear of the banks: both layers full (GrassCover's full cover is ~500 summed).
        var tall = new int[details, details];
        var meadow = new int[details, details];
        for (int j = 0; j < details; j++)
            for (int i = 0; i < details; i++)
            {
                float x = (i + 0.5f) / details * MeadowSize.x, z = (j + 0.5f) / details * MeadowSize.y;
                float r = Vector2.Distance(new Vector2(x, z), PondCentre);
                bool back = z > PondCentre.y + 1f || x < PondCentre.x - 3f;
                bool grass = r > 5f && back && Height(x, z) > 0.2f;
                tall[j, i] = grass ? 255 : 0;
                meadow[j, i] = grass ? 255 : r > 4.8f ? 60 : 0;
            }
        data.SetDetailLayer(0, 0, 0, tall);
        data.SetDetailLayer(0, 0, 1, meadow);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssetIfDirty(data);

        Vector3 corner = c + MeadowCorner;
        GameObject terrainObject = Terrain.CreateTerrainGameObject(data);
        terrainObject.name = "Meadow";
        terrainObject.transform.SetParent(parent, false);
        terrainObject.transform.position = corner;
        var terrain = terrainObject.GetComponent<Terrain>();
        terrain.detailObjectDistance = 80f;
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 2f;

        // The pond: a flat Stylized Water sheet at the level (its edge tucked under the banks), on the Water layer.
        var mesh = PondMesh(3.2f, 0.4f);
        string meshPath = $"{AssetsDir}/LabPond.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);
        Vector3 pond = corner + new Vector3(PondCentre.x, PondLevel, PondCentre.y);
        var water = StylizedWater3.WaterObject.New(AssetDatabase.LoadAssetAtPath<Material>(PondMaterial) ?? throw new Exception("no " + PondMaterial), mesh);
        water.name = "Pond";
        water.transform.SetParent(parent, false);
        water.transform.position = pond;
        foreach (Renderer renderer in water.GetComponentsInChildren<Renderer>())
            renderer.sortingOrder = -10;
        PondWater = water.GetComponent<Renderer>();

        // Reeds round the banks, lily pads on the water, a few stones on the rim.
        for (int i = 0; i < 9; i++)
        {
            float angle = i / 9f * Mathf.PI * 2f + (float)random.NextDouble() * 0.4f;
            float r = 2.9f + (float)random.NextDouble() * 0.6f;
            Vector3 at = pond + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
            at.y = corner.y + terrain.SampleHeight(at) - 0.05f;
            Place(parent, BKMeadows + "Plants/Reeds.prefab", at, 1.1f + 0.4f * (float)random.NextDouble(), random);
        }
        foreach ((int kind, Vector2 offset) in new[] { (2, new Vector2(-1f, 0.6f)), (3, new Vector2(0.9f, -0.8f)), (1, new Vector2(0.4f, 1.3f)) })
            Place(parent, BKLotus + kind + ".prefab", pond + new Vector3(offset.x, 0f, offset.y), 1.6f, random);
        for (int i = 0; i < 4; i++)
        {
            float angle = (i + 0.5f) / 4f * Mathf.PI * 2f;
            Vector3 at = pond + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 3.6f;
            at.y = corner.y + terrain.SampleHeight(at);
            Place(parent, BKMeadows + "Rocks/Stone1.prefab", at, 0.6f + 0.3f * (float)random.NextDouble(), random);
        }
    }

    // A flat square-grid sheet round the origin, `cell` metres apart, keeping each quad with a corner within `radius`; vertex
    // colour G = -1 (the water material's vertex-colour transparency: fully shown), uv = local XZ.
    static Mesh PondMesh(float radius, float cell)
    {
        int n = Mathf.CeilToInt(radius / cell) + 1;
        var verts = new System.Collections.Generic.List<Vector3>();
        var index = new System.Collections.Generic.Dictionary<int, int>();
        var tris = new System.Collections.Generic.List<int>();
        int V(int i, int j)
        {
            int key = (j + n) * (2 * n + 1) + i + n;
            if (!index.TryGetValue(key, out int v))
            {
                v = verts.Count;
                index[key] = v;
                verts.Add(new Vector3(i * cell, 0f, j * cell));
            }
            return v;
        }
        bool Inside(int i, int j) => new Vector2(i * cell, j * cell).magnitude <= radius;
        for (int i = -n; i < n; i++)
            for (int j = -n; j < n; j++)
            {
                if (!(Inside(i, j) || Inside(i + 1, j) || Inside(i, j + 1) || Inside(i + 1, j + 1)))
                    continue;
                int a = V(i, j), b = V(i + 1, j), d = V(i, j + 1), e = V(i + 1, j + 1);
                tris.AddRange(new[] { a, d, e, a, e, b });
            }
        var mesh = new Mesh { name = "LabPond" };
        mesh.SetVertices(verts);
        mesh.SetColors(Enumerable.Repeat(new Color(0f, -1f, 0f, 1f), verts.Count).ToList());
        mesh.SetTriangles(tris, 0);
        mesh.SetNormals(Enumerable.Repeat(Vector3.up, verts.Count).ToList());
        mesh.SetUVs(0, verts.Select(v => new Vector2(v.x, v.z)).ToList());
        mesh.RecalculateBounds();
        return mesh;
    }

    // A thin red ring on the floor (no colliders), in segments.
    static void Ring(Transform arena, Vector3 centre, float radius)
    {
        var ring = new GameObject("BossRing").transform;
        ring.SetParent(arena, false);
        const int segments = 72;
        float length = 2f * Mathf.PI * radius / segments + 0.05f;
        Material material = BoundaryMaterial();
        for (int i = 0; i < segments; i++)
        {
            float angle = 360f * i / segments;
            Vector3 at = centre + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius + Vector3.up * 0.015f;
            GameObject piece = Box(ring, $"Ring_{i}", at, new Vector3(length, 0.03f, 0.3f), material);
            piece.transform.rotation = Quaternion.Euler(0f, angle, 0f);
            Object.DestroyImmediate(piece.GetComponent<Collider>());
        }
    }

    // One-way off-mesh links (NodeLink2) from the ledge's top, 0.6 m in from an edge, to the ground DropOut out from it: two
    // per side, on the three sides without the ramp. Enemies hop down them (EnemyMover's drop) instead of going round.
    static void DropLinks(Transform arena, Vector3 ledge)
    {
        var root = new GameObject("DropLinks").transform;
        root.SetParent(arena, false);
        Vector3[] outward = { Vector3.forward, Vector3.left, Vector3.right };
        float half = LedgeSize * 0.5f;
        foreach (Vector3 out_ in outward)
        {
            Vector3 along = Vector3.Cross(Vector3.up, out_);
            foreach (float side in new[] { -1.2f, 1.2f })
            {
                Vector3 top = ledge + out_ * (half - 0.6f) + along * side + Vector3.up * LedgeHeight;
                var link = new GameObject($"Drop_{out_.x:+0;-0;0}{out_.z:+0;-0;0}_{side:+0.0;-0.0}");
                link.transform.SetParent(root, false);
                link.transform.position = top;
                var end = new GameObject("End").transform;
                end.SetParent(link.transform, false);
                end.position = ledge + out_ * (half + DropOut) + along * side;
                var node = link.AddComponent<NodeLink2>();
                node.end = end;
                node.oneWay = true;
            }
        }
    }

    // The lab's floor buttons, collected for CreatureLabInstaller._buttons.
    static readonly System.Collections.Generic.List<LabButton> Buttons = new();

    // A lab button (user, 2026-12-12): a glowing disc on the floor, its name and what it does written on the floor in front of it
    // (toward -Z, where the player comes from); E from the disc or close by does `action` (LabButton).
    static LabButton Button(Transform parent, string name, Vector3 position, float diameter, Color colour, string title, string hint,
        TMP_FontAsset font, LabButtonAction action, string label, CreatureShowcase[] stands = null)
    {
        var pad = new GameObject(name).transform;
        pad.SetParent(parent, false);
        pad.position = position;
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Disc";
        disc.transform.SetParent(pad, false);
        disc.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        disc.transform.localScale = new Vector3(diameter, 0.03f, diameter);
        disc.GetComponent<MeshRenderer>().sharedMaterial = Colour("Button_" + action, colour, 1.5f);
        Object.DestroyImmediate(disc.GetComponent<Collider>());
        var trigger = pad.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1f, 0f);
        trigger.size = new Vector3(diameter + 0.4f, 2f, diameter + 0.4f);
        float text = Mathf.Clamp(diameter * 1.9f, 1.4f, 3f);
        Label(pad, "Sign", $"{title}\n<size=55%>{hint}</size>", font, text, position + new Vector3(0f, 0.07f, -diameter * 0.5f - text * 0.27f),
            Quaternion.Euler(90f, 0f, 0f), new Vector2(diameter * 3.2f, text * 0.5f));
        var button = pad.gameObject.AddComponent<LabButton>();
        button.Configure(action, label, stands);
        return button;
    }

    static TextMeshPro Label(Transform parent, string name, string text, TMP_FontAsset font, float size, Vector3 position, Quaternion rotation, Vector2 box)
    {
        var label = new GameObject(name).AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.SetPositionAndRotation(position, rotation);
        label.font = font;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = box;
        label.text = text;
        return label;
    }

    // How wide a creature's pedestal is: its footprint at its fighting size in its idle (not the bind pose's spread arms), with a
    // margin.
    static readonly System.Collections.Generic.Dictionary<string, float> Footprints = new();

    static float Footprint((string label, string model, float scale, string card, string clips, string notes) entry)
    {
        if (Footprints.TryGetValue(entry.model, out float known))
            return known;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.model) ?? throw new Exception("missing " + entry.model);
        var preview = new PreviewRenderUtility();
        float radius = 0f;
        try
        {
            GameObject go = preview.InstantiatePrefabInScene(prefab);
            Animator animator = go.GetComponentInChildren<Animator>();
            AnimationClip idle = animator != null ? Clips(entry, animator).FirstOrDefault() : null;
            if (idle != null)
                idle.SampleAnimation(animator.gameObject, 0f);
            Vector3 centre = go.transform.position;
            foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer)
                    continue;
                Vector3[] points;
                if (renderer is SkinnedMeshRenderer skin)
                {
                    var mesh = new Mesh();
                    skin.BakeMesh(mesh, true);
                    points = mesh.vertices.Select(v => skin.transform.TransformPoint(v)).ToArray();
                    Object.DestroyImmediate(mesh);
                }
                else
                {
                    Bounds b = renderer.bounds;
                    points = new[] { b.min, b.max };
                }
                foreach (Vector3 point in points)
                    radius = Mathf.Max(radius, Mathf.Abs(point.x - centre.x), Mathf.Abs(point.z - centre.z));
            }
        }
        finally
        {
            preview.Cleanup();
        }
        float size = Mathf.Max(PedestalSize, 2f * radius * entry.scale + 0.3f);
        Footprints[entry.model] = size;
        return size;
    }

    // `rank` > 0: one of a ranked kind's three stands (RankStands): the model at `scale` in that rank's colours (`look`), no
    // plate of its own, E fights that rank.
    static CreatureShowcase Pedestal(Transform slot, (string label, string model, float scale, string card, string clips, string notes) entry, TMP_FontAsset font, float size,
        int rank = 0, float scale = 0f, MB13.Aipocalypse.Core.EnemySystem.RankLook look = null)
    {
        // Facing its plate (user, 2026-12-12).
        GameObject model = Instance(entry.model, slot, slot.position + new Vector3(0f, rank > 0 ? RankStandHeight : 0.5f, 0f), slot.rotation);
        model.name = "Model";
        // A placeholder's entity prefab: unpacked, its colliders gone (BodyCollider adds one), an empty Animator for the showcase.
        bool placeholder = model.GetComponentInChildren<Animator>() == null;
        if (placeholder)
        {
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.AddComponent<Animator>();
        }
        model.transform.localScale = Vector3.one * (scale > 0f ? scale : entry.scale);
        if (look != null)
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                if (look.For(renderer.name, rank) is { Length: > 0 } materials)
                    renderer.sharedMaterials = materials;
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
        // Repeated: a script another one requires goes on a later pass (EnemyBrain needs Spawnable).
        for (int pass = 0; pass < 4; pass++)
            foreach (MonoBehaviour script in model.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
                if (model.GetComponentsInChildren<MonoBehaviour>(true).All(other => other == script
                        || !other.GetType().GetCustomAttributes(typeof(RequireComponent), true).OfType<RequireComponent>()
                            .Any(r => r.m_Type0 == script.GetType() || r.m_Type1 == script.GetType() || r.m_Type2 == script.GetType())))
                    Object.DestroyImmediate(script);
        if (placeholder)
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterials = renderer.sharedMaterials.Select(Urp).ToArray();
        HideDrawnOnly(model, entry);
        // The top rank's aura, as in the fight (RankLook: its local place is the entity root's, which the model matches).
        if (look != null && look.TopRankAura != null && rank >= MB13.Aipocalypse.Core.EnemySystem.EnemyRankSettings.Count)
        {
            GameObject aura = Object.Instantiate(look.TopRankAura, model.transform, false);
            aura.name = "RankAura";
            aura.SetActive(true);
        }
        Animator animator = model.GetComponentInChildren<Animator>(true) ?? model.AddComponent<Animator>();
        AnimationClip[] clips = Clips(entry, animator);
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // The plate: a low dark board in front of the pedestal, leaning well back like a lectern so the creature stands clear
        // above it, the sign on its face: name, role, stats and what it does (user, 2026-12-11). Rank stands share their kind's.
        TextMeshPro sign = rank > 0 ? null : Plate(slot, entry, font, size);
        // E from any side: a trigger round the pedestal and its creature (the models have no colliders).
        Bounds reach = new(slot.position + Vector3.up * 1f, new Vector3(size, 2f, size));
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            if (renderer is not ParticleSystemRenderer)
                reach.Encapsulate(renderer.bounds);
        var trigger = slot.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = slot.InverseTransformPoint(reach.center);
        trigger.size = reach.size;

        var showcase = slot.gameObject.AddComponent<CreatureShowcase>();
        var so = new SerializedObject(showcase);
        so.FindProperty("_model").objectReferenceValue = animator;
        SerializedProperty list = so.FindProperty("_clips");
        list.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        so.FindProperty("_card").objectReferenceValue = entry.card != null ? AssetDatabase.LoadAssetAtPath<ScriptableObject>(entry.card) : null;
        so.FindProperty("_rank").intValue = rank;
        so.FindProperty("_label").stringValue = entry.label;
        so.FindProperty("_sign").objectReferenceValue = sign;
        so.FindProperty("_details").stringValue = rank > 0 ? "" : Details(entry.card, entry.notes);
        so.FindProperty("_pause").floatValue = 0f;
        // The kind's held pose (its controller's Grip layer), as in the game: the Archer's bow in its closed hand, string inward.
        var controller = entry.clips != null ? AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(entry.clips) : null;
        var grip = controller != null ? controller.layers.FirstOrDefault(l => l.name == "Grip") : null;
        so.FindProperty("_hold").objectReferenceValue = grip?.stateMachine.defaultState?.motion as AnimationClip;
        so.FindProperty("_holdMask").objectReferenceValue = grip?.avatarMask;
        PlaysAlong(so, entry, controller, rank);
        // Close enough to touch the stand, not where one stands to read the plate.
        so.FindProperty("_swingReach").floatValue = size * 0.5f + 1.1f;
        so.ApplyModifiedPropertiesWithoutUndo();
        BodyCollider(model);
        return showcase;
    }

    // The stand plays along (user, 2026-12-12): its kind's attacks at this rank (the move preview and the swing at a player too
    // close; maneuvers left out), its hit clips (its controller's Hit layer) and its kind's hit effect.
    static void PlaysAlong(SerializedObject so, (string label, string model, float scale, string card, string clips, string notes) entry,
        UnityEditor.Animations.AnimatorController controller, int rank)
    {
        var card = entry.card != null ? AssetDatabase.LoadAssetAtPath<MB13.Aipocalypse.Core.EnemySystem.EnemySpawnCard>(entry.card) : null;
        var brain = card != null && card.PickVariant(0f) is { } variant ? variant.GetComponent<MB13.Aipocalypse.Core.EnemySystem.EnemyBrain>() : null;
        MB13.Aipocalypse.Core.EnemySystem.EnemyDefinition definition = brain != null ? brain.Definition : null;
        if (definition == null || controller == null)
            return;
        var states = controller.layers[0].stateMachine.states.ToDictionary(s => s.state.name, s => s.state.motion as AnimationClip);
        var moves = new System.Collections.Generic.List<(AnimationClip clip, string name)>();
        if (definition.Melee != null)
            foreach (MB13.Aipocalypse.Core.EnemySystem.EnemyAttack attack in definition.Melee.Attacks)
                if (attack.Kind != MB13.Aipocalypse.Core.EnemySystem.AttackKind.Maneuver && attack.UsedAt(Mathf.Max(1, rank))
                    && states.TryGetValue("Attack_" + attack.Clip, out AnimationClip clip) && clip != null)
                    moves.Add((clip, attack.Name));
        SerializedProperty list = so.FindProperty("_moves");
        list.arraySize = moves.Count;
        for (int i = 0; i < moves.Count; i++)
        {
            list.GetArrayElementAtIndex(i).FindPropertyRelative("Clip").objectReferenceValue = moves[i].clip;
            list.GetArrayElementAtIndex(i).FindPropertyRelative("Name").stringValue = moves[i].name;
        }
        var hitLayer = controller.layers.FirstOrDefault(l => l.name == "Hit");
        AnimationClip[] hits = hitLayer != null
            ? hitLayer.stateMachine.states.Select(s => s.state.motion as AnimationClip).Where(c => c != null).Distinct().ToArray()
            : Array.Empty<AnimationClip>();
        SerializedProperty hitList = so.FindProperty("_hits");
        hitList.arraySize = hits.Length;
        for (int i = 0; i < hits.Length; i++)
            hitList.GetArrayElementAtIndex(i).objectReferenceValue = hits[i];
        so.FindProperty("_hitEffect").objectReferenceValue = definition.Reaction != null ? definition.Reaction.HitEffect : null;
    }

    // A solid capsule round the model (its renderers' bounds), so bullets land on it (CreatureShowcase.React) and nobody walks into it.
    static void BodyCollider(GameObject model)
    {
        Renderer[] shown = model.GetComponentsInChildren<Renderer>().Where(r => r is not ParticleSystemRenderer).ToArray();
        if (shown.Length == 0)
            return;
        Bounds bounds = shown[0].bounds;
        foreach (Renderer renderer in shown)
            bounds.Encapsulate(renderer.bounds);
        float scale = Mathf.Max(0.0001f, model.transform.lossyScale.y);
        var capsule = model.AddComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.center = model.transform.InverseTransformPoint(bounds.center);
        capsule.height = bounds.size.y / scale;
        capsule.radius = Mathf.Min(bounds.size.x, bounds.size.z) * 0.35f / scale;
    }

    // An empty label over a single pedestal: the move preview writes the move's name there.
    static void Caption(Transform slot, CreatureShowcase showcase, TMP_FontAsset font, string text)
    {
        float top = slot.GetComponentsInChildren<Renderer>().Where(r => r.name != "Pedestal" && r is not ParticleSystemRenderer && r is not MeshRenderer { name: "Nameplate" })
            .Select(r => r.bounds.max.y).DefaultIfEmpty(2f).Max();
        TextMeshPro caption = Label(slot, "Caption", text, font, 3f, new Vector3(slot.position.x, top + 0.35f, slot.position.z), Quaternion.identity,
            new Vector2(2.2f, 1.2f));
        caption.alignment = TextAlignmentOptions.Bottom;
        var so = new SerializedObject(showcase);
        so.FindProperty("_caption").objectReferenceValue = caption;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // The move preview's button (user, 2026-12-12: item 110) beside a kind's plate, `side` metres to its right and `front` in front.
    static void MovesButton(Transform slot, (string label, string model, float scale, string card, string clips, string notes) entry, float side,
        float front, TMP_FontAsset font, CreatureShowcase[] stands)
    {
        // The slot faces -Z (180°): its right as seen from the plate is world +X.
        Buttons.Add(Button(slot, "MovesButton", slot.position + new Vector3(side, 0f, front), 0.8f, new Color(0.35f, 0.9f, 0.45f), "MOVES",
            "E: its attacks, named", font, LabButtonAction.Moves, entry.label, stands));
    }

    // What the kind holds only while drawing (EnemyAnimator: the Archer's nocked arrow) stays hidden on the pedestal, as in the game.
    static void HideDrawnOnly(GameObject model, (string label, string model, float scale, string card, string clips, string notes) entry)
    {
        var card = entry.card != null ? AssetDatabase.LoadAssetAtPath<MB13.Aipocalypse.Core.EnemySystem.EnemySpawnCard>(entry.card) : null;
        var animator = card != null && card.PickVariant(0f) is { } variant ? variant.GetComponent<MB13.Aipocalypse.Core.EnemySystem.EnemyAnimator>() : null;
        if (animator == null)
            return;
        var so = new SerializedObject(animator);
        var held = so.FindProperty("_heldProjectile").objectReferenceValue as GameObject;
        if (held == null || !so.FindProperty("_drawHeldProjectile").boolValue)
            return;
        foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
            if (child.name == held.name)
                child.gameObject.SetActive(false);
    }

    static TextMeshPro Plate(Transform slot, (string label, string model, float scale, string card, string clips, string notes) entry, TMP_FontAsset font, float size)
    {
        float plateWidth = Mathf.Clamp(size, 1.8f, 2.6f);
        const float plateHeight = 0.75f;
        // Positive: the face tips up towards whoever stands in front (negative tips it at the floor).
        Quaternion lean = Quaternion.Euler(40f, 0f, 0f);
        Vector3 platePosition = slot.position + new Vector3(0f, 0.4f, -size * 0.5f - 0.6f);
        GameObject board = Box(slot, "Nameplate", platePosition, new Vector3(plateWidth, plateHeight, 0.06f), PlateMaterial());
        board.transform.rotation = lean;
        TextMeshPro sign = Label(slot, "Sign", entry.label, font, 1.2f, platePosition + lean * new Vector3(0f, 0f, -0.04f), lean,
            new Vector2(plateWidth - 0.12f, plateHeight - 0.08f));
        sign.enableAutoSizing = true;
        sign.fontSizeMin = 0.3f;
        sign.fontSizeMax = 1.2f;
        sign.alignment = TextAlignmentOptions.Top;
        return sign;
    }

    // The plate's lines under the name: role, size and group; health, damage per hit, chase speed and how long the reference
    // rifle takes on body hits (base values from the card's first variant; elites hit harder and last longer); what it does.
    static string Details(string cardPath, string notes)
    {
        string[] parts = (notes ?? "").Split('\n');
        string stats = Stats(cardPath);
        return $"<b>{parts[0]}</b>\n{stats}" + (parts.Length > 1 ? $"\n<size=44%><alpha=#CC>{parts[1]}</size>" : "");
    }

    static string Stats(string cardPath)
    {
        var card = cardPath != null ? AssetDatabase.LoadAssetAtPath<MB13.Aipocalypse.Core.EnemySystem.EnemySpawnCard>(cardPath) : null;
        var prefab = card != null ? card.PickVariant(0f) : null;
        var definition = prefab != null ? prefab.GetComponent<MB13.Aipocalypse.Core.EnemySystem.EnemyBrain>().Definition : null;
        if (definition == null)
            return "";
        float speed = definition.BaseStat(MB13.Aipocalypse.Core.EnemySystem.EnemyStat.MoveSpeed) * (definition.Melee != null ? definition.Melee.ChaseSpeedMultiplier : 1f);
        float health = definition.BaseStat(MB13.Aipocalypse.Core.EnemySystem.EnemyStat.MaxHealth);
        var settings = AssetDatabase.LoadAssetAtPath<MB13.Aipocalypse.Core.EnemySystem.EnemySystemSettings>("Assets/_Game/Data/Enemies/EnemySystemSettings.asset");
        var gun = settings != null ? settings.ReferenceGun : null;
        string kill = gun != null && gun.Fire.Damage > 0f
            ? $" · {gun.name}: {(Mathf.Ceil(health / gun.Fire.Damage) - 1f) * gun.Fire.SecondsPerShot:0.0} s"
            : "";
        return $"{health:0} HP · {definition.BaseStat(MB13.Aipocalypse.Core.EnemySystem.EnemyStat.AttackDamage):0} per hit · runs {speed:0.#} m/s{kill}";
    }

    static Material PlateMaterial() => Colour("Nameplate", new Color(0.08f, 0.1f, 0.13f), 0f);
    static Material GroupMaterial() => Colour("GroupPlate", new Color(0.36f, 0.52f, 0.6f), 0f);
    static Material BoundaryMaterial() => Colour("Boundary", new Color(0.9f, 0.12f, 0.1f), 1.2f);

    // A plain URP Lit colour in the scene folder (emission > 0 glows a little), updated in place.
    static Material Colour(string name, Color color, float emission, float smoothness = 0.2f)
    {
        string path = $"{AssetsDir}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
        }
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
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

    // The clip a pedestal plays: the kind's idle (without masks, previews or the root-motion and zero-root copies).
    static AnimationClip[] Clips((string label, string model, float scale, string card, string clips, string notes) entry, Animator animator)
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
        AnimationClip[] usable = clips.Where(c => c != null && !c.name.StartsWith("__preview__") && !c.name.Contains("Mask") && !c.name.Contains("RootMotion")
                && !AssetDatabase.GetAssetPath(c).Contains("/Zero/"))
            .GroupBy(c => c.name).Select(g => g.First()).OrderBy(c => c.name).ToArray();
        // Only its idle, looping (user, 2026-12-11: the showcase plays nothing else).
        AnimationClip idle = usable.FirstOrDefault(c => c.name.Equals("idle", StringComparison.OrdinalIgnoreCase))
            ?? usable.FirstOrDefault(c => c.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0) ?? usable.FirstOrDefault();
        return idle != null ? new[] { idle } : Array.Empty<AnimationClip>();
    }

    // The Navigation prefab's grid is a 48 m test patch; here it covers the lab, armoury to back wall.
    static void SizeGrid(AstarPath astar)
    {
        astar.data.DeserializeGraphs();
        GridGraph grid = astar.data.gridGraph ?? throw new Exception("Navigation prefab has no grid graph");
        grid.center = GridCentre;
        grid.SetDimensions(Mathf.RoundToInt(GridSize.x / NodeSize), Mathf.RoundToInt(GridSize.y / NodeSize), NodeSize);
        astar.data.SetData(astar.data.SerializeGraphs());
        EditorUtility.SetDirty(astar);
        PrefabUtility.RecordPrefabInstancePropertyModifications(astar);
    }

    // A prototype scope (not strict) with the installers the lab, the clock and the corner need; it also injects the loot
    // crates and the range board.
    static void SceneScope(AstarPath astar, Transform area, Transform playerSpawn, GameObject[] inject, System.Collections.Generic.List<CreatureShowcase> showcases,
        EnvironmentDirector director, NightHighlight highlight, System.Collections.Generic.List<LabButton> buttons)
    {
        var root = new GameObject("SceneScope");
        var scope = root.AddComponent<GameLifetimeScope>();
        var so = new SerializedObject(scope);
        SerializedProperty list = so.FindProperty("autoInjectGameObjects");
        list.arraySize = inject.Length;
        for (int i = 0; i < inject.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = inject[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        Installer(root, "NavigationInstaller", "_navigation", astar);
        Installer(root, "EnemyInstaller", "_settings", AssetDatabase.LoadAssetAtPath<ScriptableObject>(EnemySettingsPath));
        Installer(root, "SpawnInstaller", "_settings", AssetDatabase.LoadAssetAtPath<ScriptableObject>(SpawnSettingsPath));
        // The meadow's pond: wading there slows the player (IWaterLevel).
        if (PondWater != null)
        {
            var spawn = new SerializedObject(root.GetComponent(FindType("SpawnInstaller")));
            SerializedProperty bodies = spawn.FindProperty("_waterBodies");
            bodies.arraySize = 1;
            bodies.GetArrayElementAtIndex(0).objectReferenceValue = PondWater;
            spawn.ApplyModifiedPropertiesWithoutUndo();
        }
        Installer(root, "WorldTimeInstaller", "_settings", AssetDatabase.LoadAssetAtPath<ClockSettings>(ClockPath));
        Installer(root, "EnvironmentInstaller", "_director", director);
        var environment = new SerializedObject(root.GetComponent<EnvironmentInstaller>());
        environment.FindProperty("_nightHighlight").objectReferenceValue = highlight;
        environment.ApplyModifiedPropertiesWithoutUndo();
        root.AddComponent<CampfireInstaller>().CollectScene();
        root.AddComponent<DefenseInstaller>().CollectSceneBarriers();
        Lab(root, area, playerSpawn, showcases, buttons);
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

    static void Lab(GameObject root, Transform area, Transform playerSpawn, System.Collections.Generic.List<CreatureShowcase> showcases,
        System.Collections.Generic.List<LabButton> buttons)
    {
        Component lab = root.AddComponent(FindType("CreatureLabInstaller") ?? throw new Exception("no CreatureLabInstaller"));
        var so = new SerializedObject(lab);
        so.FindProperty("_area").objectReferenceValue = area;
        so.FindProperty("_areaSize").vector2Value = AreaSize;
        so.FindProperty("_playerSpawn").objectReferenceValue = playerSpawn;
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
        SerializedProperty buttonList = so.FindProperty("_buttons");
        buttonList.arraySize = buttons.Count;
        for (int i = 0; i < buttons.Count; i++)
            buttonList.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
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

    static Light Lighting()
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
        return sun;
    }

    // The day/night look without COZY (user, 2026-12-08: night testing here): the director lights the scene from the clock
    // through TimeOfDay.asset (sun and moon on the scene's Sun, ambient, our time-of-day sky, the grade volumes) and drives the
    // reactors: the enemies' night highlight below it, the player's vision light. The clock is the scope's WorldTimeInstaller;
    // the Dev tools' Time of day button sets and freezes it (Day at start).
    static void DayNight(Transform environment, Light sun, out EnvironmentDirector director, out NightHighlight highlight)
    {
        var tod = new GameObject("Time Of Day").transform;
        tod.SetParent(environment, false);
        director = tod.gameObject.AddComponent<EnvironmentDirector>();
        Volume from = Grade(tod, "Grade From", 10f);
        Volume to = Grade(tod, "Grade To", 11f);
        from.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(TimeOfDayDir + "/Grades/PP_Day.asset") ?? throw new Exception("no PP_Day grade");
        from.weight = 1f;
        to.enabled = false;
        var so = new SerializedObject(director);
        so.FindProperty("_profile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TimeOfDayProfile>(TimeOfDayDir + "/TimeOfDay.asset")
            ?? throw new Exception("no TimeOfDay profile");
        so.FindProperty("_light").objectReferenceValue = sun;
        so.FindProperty("_gradeFrom").objectReferenceValue = from;
        so.FindProperty("_gradeTo").objectReferenceValue = to;
        so.FindProperty("_preview").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(TimeOfDayDir + "/TimeOfDay_Sky.mat") ?? throw new Exception("no TimeOfDay_Sky");

        // As NightHighlightSetup.Scene: a directional light only the Enemy rendering layer receives, off by day.
        var settings = AssetDatabase.LoadAssetAtPath<NightHighlightSettings>(NightHighlightPath) ?? throw new Exception("no NightHighlight settings");
        var root = new GameObject("Night Highlight");
        root.transform.SetParent(tod, false);
        highlight = root.AddComponent<NightHighlight>();
        var lightObject = new GameObject("Enemy Light");
        lightObject.transform.SetParent(root.transform, false);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.None;
        light.intensity = 0f;
        light.enabled = false;
        lightObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = settings.Layer;
        var hso = new SerializedObject(highlight);
        hso.FindProperty("_settings").objectReferenceValue = settings;
        hso.FindProperty("_light").objectReferenceValue = light;
        hso.FindProperty("_source").enumValueIndex = (int)ReactorSource.Darkness;
        hso.FindProperty("_response").floatValue = 1.5f;
        hso.ApplyModifiedPropertiesWithoutUndo();
    }

    static Volume Grade(Transform parent, string name, float priority)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = priority;
        volume.weight = 0f;
        return volume;
    }

    // The interactions corner round the origin (moved to CornerCentre after), things already in the game (user, 2026-12-08):
    // a wood fence with a gate across the back (DefenseInstaller), a campfire with its wood pile and loose wood
    // (CampfireInstaller; it burns on the clock), a table of pickups, and a loot crate. Returns the crate (the scope injects it).
    static GameObject Corner(Transform corner, TMP_FontAsset font, Material post)
    {
        Box(corner, "Floor", new Vector3(0f, 0.01f, 0f), new Vector3(18f, 0.02f, 16f), GroupMaterial());
        Label(corner, "Title", "INTERACTIONS", font, 4f, new Vector3(0f, 0.04f, -7.2f), Quaternion.Euler(90f, 0f, 0f), new Vector2(18f, 2f));

        // The fence along the back edge, the gate in the middle; segments as long as the prefab is wide.
        var fencePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Structures + "WoodFence/WoodFence.prefab") ?? throw new Exception("no WoodFence");
        var gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Structures + "WoodGate/WoodGate.prefab") ?? throw new Exception("no WoodGate");
        float fence = Width(fencePrefab), gate = Width(gatePrefab);
        const int perSide = 2;
        float z = 6.5f;
        for (int i = 0; i < perSide; i++)
        {
            float offset = gate * 0.5f + fence * (i + 0.5f);
            Instance(fencePrefab, corner, new Vector3(-offset, 0f, z), Quaternion.identity).name = "Fence_L" + i;
            Instance(fencePrefab, corner, new Vector3(offset, 0f, z), Quaternion.identity).name = "Fence_R" + i;
        }
        Instance(gatePrefab, corner, new Vector3(0f, 0f, z), Quaternion.identity).name = "Gate";

        Instance(Structures + "Campfire/Campfire.prefab", corner, new Vector3(-4.5f, 0f, 0f), Quaternion.identity);
        Instance(Structures + "Campfire/WoodPile.prefab", corner, new Vector3(-7f, 0f, 1.5f), Quaternion.Euler(0f, 90f, 0f));
        for (int i = 0; i < 3; i++)
            ShowWorldSide(Instance(Items + "Wood/Wood.prefab", corner, new Vector3(-6.2f + i * 0.5f, 0.05f, -2f), Quaternion.Euler(0f, 20f * i, 0f)));

        float top = Table(corner, "PickupsTable", new Vector3(3.5f, 0f, 0f));
        string[] pickups = { "Bandage", "Adrenaline", "MedicBox", "StaminaShot", "Lantern", "Tokens" };
        for (int i = 0; i < pickups.Length; i++)
            ShowWorldSide(Instance($"{Items}{pickups[i]}/{pickups[i]}.prefab", corner,
                new Vector3(3.5f - 0.75f + (i % 3) * 0.75f, top, i < 3 ? -0.18f : 0.2f), Quaternion.Euler(0f, -90f, 0f)));

        return Instance(LootCratePath, corner, new Vector3(7f, 0f, 0.4f), Quaternion.Euler(0f, -90f, 0f));
    }

    // A prefab's width along its own X (its renderers), for laying segments end to end.
    static float Width(GameObject prefab)
    {
        Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return 2f;
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds.size.x;
    }

    static GameObject Instance(string path, Transform parent, Vector3 position, Quaternion rotation) =>
        Instance(AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new Exception("missing " + path), parent, position, rotation);

    static GameObject Instance(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation)
    {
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

    // A first-party 1 m grid (lighter line every 5 m), tiled over the floor.
    static Material GroundMaterial()
    {
        string path = $"{AssetsDir}/Grid_Ground.mat";
        Texture2D texture = GridTexture();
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

    // The grid's tile, written once.
    static Texture2D GridTexture()
    {
        string path = $"{AssetsDir}/Grid.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
            return existing;
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool line = x < 3 || y < 3;
            pixels[y * size + x] = line ? new Color32(78, 82, 88, 255) : new Color32(118, 122, 128, 255);
        }
        texture.SetPixels32(pixels);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
