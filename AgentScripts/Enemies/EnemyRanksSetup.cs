using MB13.Aipocalypse.Core.EnemySystem;
using UnityEditor;
using UnityEngine;

// Seeds the rank tables (user, 2026-12-12: ranks I-III by colour, bigger and tougher; EnemyRankSettings) in Data/Enemies:
//   EnemyRanks        — most kinds: health x1 / 1.6 / 2.5, damage x1 / 1.2 / 1.4, size x1 / 1.12 / 1.25.
//   EnemyRanks_Heavy  — big kinds, already tough (the Mushroom Guardian): health x1 / 1.3 / 1.7, damage x1 / 1.15 / 1.3.
//   EnemyRanks_Ranged — shooters that keep away and dodge (the Mushroom Archer): health x1 / 1.4 / 1.9 (user, 2026-12-12:
//                       two rank III Archers at 2.5x health out-shot a strafing rifle bot).
// Ranks II and III walk a little faster so their longer strides still match the ground (the legs see speed / size:
// EnemyGaitTests), take less stagger from each hit (III shrugs off light rifle hits) and roll more loot. Weights 70 / 25 / 5.
// Only creates missing assets (then they're tuned in the Inspector); `--args '[true]'` writes the seeds again.
// unity command script run --file AgentScripts/Enemies/EnemyRanksSetup.cs --entry EnemyRanksSetup.Seed
public static class EnemyRanksSetup
{
    const string Data = "Assets/_Game/Data/Enemies/";
    const string TopEyes = "Assets/_Game/Content/Enemies/_Shared/EyeGlow/EyeGlow_Elite.mat";

    public static string Seed(bool reseed = false) =>
        Write("EnemyRanks", reseed, new[] { 1f, 1.6f, 2.5f }, new[] { 1f, 1.2f, 1.4f }) + "\n" +
        Write("EnemyRanks_Heavy", reseed, new[] { 1f, 1.3f, 1.7f }, new[] { 1f, 1.15f, 1.3f }) + "\n" +
        Write("EnemyRanks_Ranged", reseed, new[] { 1f, 1.4f, 1.9f }, new[] { 1f, 1.2f, 1.4f });

    static string Write(string name, bool reseed, float[] health, float[] damage)
    {
        string path = Data + name + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<EnemyRankSettings>(path);
        if (asset != null && !reseed)
            return path + ": kept";
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<EnemyRankSettings>();
            AssetDatabase.CreateAsset(asset, path);
        }
        float[] weight = { 70f, 25f, 5f };
        float[] scale = { 1f, 1.12f, 1.25f };
        float[] speed = { 1f, 1.05f, 1.1f };
        float[] stagger = { 1f, 0.77f, 0.5f };
        int[] loot = { 0, 1, 2 };
        var so = new SerializedObject(asset);
        SerializedProperty ranks = so.FindProperty("_ranks");
        ranks.arraySize = EnemyRankSettings.Count;
        for (int i = 0; i < EnemyRankSettings.Count; i++)
        {
            SerializedProperty row = ranks.GetArrayElementAtIndex(i);
            row.FindPropertyRelative("Weight").floatValue = weight[i];
            row.FindPropertyRelative("HealthMultiplier").floatValue = health[i];
            row.FindPropertyRelative("DamageMultiplier").floatValue = damage[i];
            row.FindPropertyRelative("SpeedMultiplier").floatValue = speed[i];
            row.FindPropertyRelative("Scale").floatValue = scale[i];
            row.FindPropertyRelative("StaggerTaken").floatValue = stagger[i];
            row.FindPropertyRelative("ExtraLootRolls").intValue = loot[i];
            // Ranks II and III keep their attacks going through stumbles and flinches (user, 2026-12-12).
            row.FindPropertyRelative("HoldsWindUp").boolValue = i >= 1;
            row.FindPropertyRelative("EyeMaterial").objectReferenceValue = i == 2 ? AssetDatabase.LoadAssetAtPath<Material>(TopEyes) : null;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(asset);
        return path + ": seeded";
    }
}
