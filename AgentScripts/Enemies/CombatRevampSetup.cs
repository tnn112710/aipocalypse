using System;
using System.Linq;
using System.Text;
using Ami.BroAudio.Data;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.UI;
using UnityEditor;
using UnityEngine;

// Assets of the combat revamp (user's picks, 2026-12-09), safe to re-run:
//   Player    — Data/Player/PlayerCombatTuning.asset on PlayerTuning (the shove on a tap of the melee key, the finisher on a
//               glowing staggered enemy, kill payouts), with the melee swing / flesh-hit sounds.
//   HUD       — HitFeedbackHud's armour sound: the metal impact, played instead of the hit sound on a shield.
//   Encounters— Data/Enemies/Encounters: Patrol, Lancers, Warband (EncounterRecipe), listed in EnemySystemSettings for
//               lab.encounter.
//   Warchief  — a lab-only test boss for the boss kit (F10): a Kobold Knight variant at 1.35 scale, 1500 HP, its shield 400,
//               three phases (Shield wall; Call the pack at 66%: two Thieves; Berserk at 33%: a Warrior), card in
//               EnemySystemSettings (lab.spawn koboldwarchief). Not a campaign boss: those come with the roster proposal.
//   Boss bar  — HUD.prefab: BossBarHud along the top (name, health, pale while it roars and can't be hurt).
// The kinds' own kits (attacks, style, morale, threat) are KoboldCombatKits.
// unity command script run --file AgentScripts/Enemies/CombatRevampSetup.cs --entry CombatRevampSetup.All
public static class CombatRevampSetup
{
    const string Audio = "Assets/_Game/Data/Audio/";
    const string Enemies = "Assets/_Game/Content/Enemies/";
    const string Encounters = "Assets/_Game/Data/Enemies/Encounters/";
    const string HudPath = "Assets/_Game/_Core/UI/Prefabs/HUD.prefab";

    public static string All() => Player() + "\n" + Hud() + "\n" + EncounterRecipes() + "\n" + Warchief() + "\n" + BossBar();

    public static string Player()
    {
        const string path = "Assets/_Game/Data/Player/PlayerCombatTuning.asset";
        var tuning = AssetDatabase.LoadAssetAtPath<PlayerCombatTuning>(path);
        if (tuning == null)
        {
            tuning = ScriptableObject.CreateInstance<PlayerCombatTuning>();
            AssetDatabase.CreateAsset(tuning, path);
        }
        var so = new SerializedObject(tuning);
        so.FindProperty("SwingSound._entity").objectReferenceValue = Entity("Melee/MeleeSwing");
        so.FindProperty("HitSound._entity").objectReferenceValue = Entity("Melee/MeleeHitFlesh");
        so.FindProperty("Layers").intValue = LayerMask.GetMask("Enemy");
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(tuning);

        var player = AssetDatabase.LoadAssetAtPath<PlayerTuning>("Assets/_Game/Data/Player/PlayerTuning.asset") ?? throw new Exception("no PlayerTuning");
        var playerSo = new SerializedObject(player);
        playerSo.FindProperty("_combat").objectReferenceValue = tuning;
        playerSo.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(player);
        return "player combat tuning: " + path;
    }

    public static string Hud()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            var hud = root.GetComponentInChildren<HitFeedbackHud>(true) ?? throw new Exception("no HitFeedbackHud");
            var so = new SerializedObject(hud);
            so.FindProperty("_armorSound._entity").objectReferenceValue = Entity("Surfaces/Impact_Metal");
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, HudPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return "HUD armour sound: Surfaces/Impact_Metal";
    }

    public static string EncounterRecipes()
    {
        var report = new StringBuilder();
        if (!AssetDatabase.IsValidFolder(Encounters.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/_Game/Data/Enemies", "Encounters");
        var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>("Assets/_Game/Data/Enemies/EnemySystemSettings.asset");
        EncounterRecipe[] recipes =
        {
            Recipe("Patrol", "A shield guard holds the front while two skirmishers circle and throw daggers: the guard pins you in place, " +
                "the thieves punish standing still. Break the guard or kill the thieves first.", 6f, ("KoboldKnight", 1), ("KoboldThief", 2)),
            Recipe("Lancers", "Two lancers keep their distance and lunge from 5 m while a skirmisher throws from range: backing away in a " +
                "straight line feeds the lunges.", 6f, ("KoboldWarrior", 2), ("KoboldThief", 1)),
            Recipe("Warband", "The full set: a guard leads (its death routs the rest), a lancer, two skirmishers.", 9f,
                ("KoboldKnight", 1), ("KoboldWarrior", 1), ("KoboldThief", 2)),
        };
        settings.Encounters = recipes.ToList();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
        foreach (EncounterRecipe recipe in recipes)
            report.AppendLine($"{recipe.name}: threat {recipe.Threat} of {recipe.Budget}");
        return report.ToString();
    }

    static EncounterRecipe Recipe(string name, string intent, float budget, params (string Kind, int Count)[] entries)
    {
        string path = Encounters + name + ".asset";
        var recipe = AssetDatabase.LoadAssetAtPath<EncounterRecipe>(path);
        if (recipe == null)
        {
            recipe = ScriptableObject.CreateInstance<EncounterRecipe>();
            AssetDatabase.CreateAsset(recipe, path);
        }
        recipe.Intent = intent;
        recipe.Budget = budget;
        recipe.Entries = entries.Select(e => new EncounterRecipe.Entry
        {
            Card = AssetDatabase.LoadAssetAtPath<EnemySpawnCard>($"{Enemies}{e.Kind}/{e.Kind}_Card.asset") ?? throw new Exception("no card " + e.Kind),
            Count = e.Count,
        }).ToList();
        EditorUtility.SetDirty(recipe);
        AssetDatabase.SaveAssetIfDirty(recipe);
        return recipe;
    }

    static AudioEntity Entity(string name) =>
        AssetDatabase.LoadAssetAtPath<AudioEntity>(Audio + name + ".asset") ?? throw new Exception("no sound entity " + name);

    public static string Warchief()
    {
        const string folder = Enemies + "KoboldWarchief/";
        if (!AssetDatabase.IsValidFolder(folder.TrimEnd('/')))
            AssetDatabase.CreateFolder(Enemies.TrimEnd('/'), "KoboldWarchief");
        T Copy<T>(string from, string to) where T : UnityEngine.Object
        {
            if (AssetDatabase.LoadAssetAtPath<T>(to) == null)
                AssetDatabase.CopyAsset(from, to);
            return AssetDatabase.LoadAssetAtPath<T>(to);
        }
        var definition = Copy<EnemyDefinition>(Enemies + "KoboldKnight/KoboldKnight.asset", folder + "KoboldWarchief.asset");
        var melee = Copy<MeleeSettings>(Enemies + "KoboldKnight/KoboldKnight_Melee.asset", folder + "KoboldWarchief_Melee.asset");
        var card = Copy<EnemySpawnCard>(Enemies + "KoboldKnight/KoboldKnight_Card.asset", folder + "KoboldWarchief_Card.asset");

        var boss = AssetDatabase.LoadAssetAtPath<BossSettings>(folder + "KoboldWarchief_Boss.asset");
        if (boss == null)
        {
            boss = ScriptableObject.CreateInstance<BossSettings>();
            AssetDatabase.CreateAsset(boss, folder + "KoboldWarchief_Boss.asset");
        }
        boss.Title = new UnityEngine.Localization.LocalizedString("Creatures", "enemy.boss.kobold_warchief");
        boss.Phases = new System.Collections.Generic.List<BossSettings.Phase>
        {
            new() { Name = "Shield wall", StartsBelow = 1f, Attacks = new() { "Jab", "Stepping slash", "Shield bash" }, AttackRate = 1f, RoarTime = 0f },
            new() { Name = "Call the pack", StartsBelow = 0.66f, AttackRate = 1.15f, RoarTime = 2f,
                Adds = AssetDatabase.LoadAssetAtPath<EnemySpawnCard>(Enemies + "KoboldThief/KoboldThief_Card.asset"), AddCount = 2 },
            new() { Name = "Berserk", StartsBelow = 0.33f, Attacks = new() { "Stepping slash", "Shield bash", "Overhead smash" }, AttackRate = 1.4f,
                RoarTime = 2f, Adds = AssetDatabase.LoadAssetAtPath<EnemySpawnCard>(Enemies + "KoboldWarrior/KoboldWarrior_Card.asset"), AddCount = 1 },
        };
        EditorUtility.SetDirty(boss);
        AssetDatabase.SaveAssetIfDirty(boss);

        melee.Leads = true;
        melee.RoutTime = 5f;
        melee.ApproachSpeedMultiplier = 4.6f;
        melee.ChaseSpeedMultiplier = 4.6f;
        EditorUtility.SetDirty(melee);
        AssetDatabase.SaveAssetIfDirty(melee);

        definition.SetBaseStat(EnemyStat.MaxHealth, 1500f);
        definition.SetBaseStat(EnemyStat.AttackDamage, 30f);
        // At 1.35 scale its legs see speed / 1.35: a 1 m/s walk and a 4.6 m/s run keep them inside the Knight's gait bands
        // (EnemyGaitTests).
        definition.SetBaseStat(EnemyStat.MoveSpeed, 1f);
        definition.Threat = 8f;
        definition.Melee = melee;
        definition.Boss = boss;
        definition.Elite = null;
        definition.Reaction = AssetDatabase.LoadAssetAtPath<EnemyReactionSettings>("Assets/_Game/Data/Enemies/EnemyReaction_Boss.asset") ?? definition.Reaction;
        EditorUtility.SetDirty(definition);
        AssetDatabase.SaveAssetIfDirty(definition);

        // The prefab: a variant of the Knight, bigger, with a tougher shield.
        string prefabPath = folder + "KoboldWarchief.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
        {
            var knight = AssetDatabase.LoadAssetAtPath<GameObject>(Enemies + "KoboldKnight/KoboldKnight.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(knight);
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
        }
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            root.name = "KoboldWarchief";
            root.transform.localScale = Vector3.one * 1.35f;
            var brainSo = new SerializedObject(root.GetComponent<EnemyBrain>());
            brainSo.FindProperty("_definition").objectReferenceValue = definition;
            brainSo.ApplyModifiedPropertiesWithoutUndo();
            foreach (var plate in root.GetComponentsInChildren<MB13.Aipocalypse.Core.Combat.ArmorPlate>(true))
            {
                var plateSo = new SerializedObject(plate);
                plateSo.FindProperty("_maxHealth").floatValue = 400f;
                plateSo.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        var spawnable = AssetDatabase.LoadAssetAtPath<MB13.Aipocalypse.Core.SpawnSystem.Spawnable>(prefabPath);
        card.ClearVariants();
        card.SetVariant(spawnable, 1f);
        card.GroupSize = new Vector2Int(1, 1);
        EditorUtility.SetDirty(card);
        AssetDatabase.SaveAssetIfDirty(card);

        var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>("Assets/_Game/Data/Enemies/EnemySystemSettings.asset");
        if (!settings.Cards.Contains(card))
            settings.Cards.Add(card);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
        // Every card is also listed for the spawn console (SpawnCardTests).
        string spawnPath = AssetDatabase.FindAssets("t:SpawnSystemSettings").Select(AssetDatabase.GUIDToAssetPath).First();
        var spawnSettings = AssetDatabase.LoadAssetAtPath<MB13.Aipocalypse.Core.SpawnSystem.SpawnSystemSettings>(spawnPath);
        if (!spawnSettings.Cards.Contains(card))
            spawnSettings.Cards.Add(card);
        EditorUtility.SetDirty(spawnSettings);
        AssetDatabase.SaveAssetIfDirty(spawnSettings);
        return $"warchief: {prefabPath} (1500 HP, shield 400, {boss.Phases.Count} phases)";
    }

    public static string BossBar()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            var banner = root.GetComponentInChildren<RaidBannerHud>(true) ?? throw new Exception("no RaidBannerHud to sit next to");
            Transform parent = banner.transform.parent;
            Transform existing = parent.Find("BossBar");
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var bar = new GameObject("BossBar", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)bar.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -115f);
            rect.sizeDelta = new Vector2(640f, 52f);

            var back = new GameObject("Back", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var backRect = (RectTransform)back.transform;
            backRect.SetParent(rect, false);
            backRect.anchorMin = new Vector2(0f, 0f);
            backRect.anchorMax = new Vector2(1f, 0f);
            backRect.pivot = new Vector2(0.5f, 0f);
            backRect.sizeDelta = new Vector2(0f, 14f);
            back.GetComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.6f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var fillRect = (RectTransform)fill.transform;
            fillRect.SetParent(backRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            var fillImage = fill.GetComponent<UnityEngine.UI.Image>();
            fillImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            fillImage.type = UnityEngine.UI.Image.Type.Filled;
            fillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;

            TMPro.TMP_Text style = new SerializedObject(banner).FindProperty("_title").objectReferenceValue as TMPro.TMP_Text;
            var title = new GameObject("Title", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            var titleRect = (RectTransform)title.transform;
            titleRect.SetParent(rect, false);
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(0f, 34f);
            var text = title.GetComponent<TMPro.TextMeshProUGUI>();
            if (style != null)
            {
                text.font = style.font;
                text.fontSharedMaterial = style.fontSharedMaterial;
            }
            text.fontSize = 26f;
            text.alignment = TMPro.TextAlignmentOptions.Bottom;
            text.raycastTarget = false;

            var hud = bar.AddComponent<BossBarHud>();
            var so = new SerializedObject(hud);
            so.FindProperty("_group").objectReferenceValue = bar.GetComponent<CanvasGroup>();
            so.FindProperty("_title").objectReferenceValue = text;
            so.FindProperty("_fill").objectReferenceValue = fillImage;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, HudPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return "boss bar: HUD.prefab/BossBar";
    }
}
