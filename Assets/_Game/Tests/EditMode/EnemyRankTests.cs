using System.Linq;
using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    // Ranks I-III (user, 2026-12-12): a higher rank is never weaker, the weights pick each rank, and every ranked kind wears
    // its rank's colour (green I, blue II, red III: red is always the top rank, never rank I).
    public sealed class EnemyRankTests
    {
        static EnemyRankSettings[] Tables() => AssetDatabase.FindAssets("t:EnemyRankSettings", new[] { "Assets/_Game/Data" })
            .Select(g => AssetDatabase.LoadAssetAtPath<EnemyRankSettings>(AssetDatabase.GUIDToAssetPath(g))).Where(t => t != null).ToArray();

        static GameObject[] RankedPrefabs() => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Content/Enemies" })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p != null && p.TryGetComponent(out EnemyBrain brain) && brain.Definition != null && brain.Definition.Ranks != null).ToArray();

        [Test]
        public void RankTables_HigherRanksAreNeverWeaker_AndEachCanBePicked()
        {
            EnemyRankSettings[] tables = Tables();
            Assert.That(tables, Is.Not.Empty, "no EnemyRankSettings in Data");
            foreach (EnemyRankSettings table in tables)
            {
                for (int rank = 2; rank <= EnemyRankSettings.Count; rank++)
                {
                    EnemyRankSettings.Rank lower = table.Get(rank - 1), higher = table.Get(rank);
                    string at = $"{table.name} rank {EnemyRankSettings.Numeral(rank)}";
                    Assert.That(higher.HealthMultiplier, Is.GreaterThanOrEqualTo(lower.HealthMultiplier), at + ": health");
                    Assert.That(higher.DamageMultiplier, Is.GreaterThanOrEqualTo(lower.DamageMultiplier), at + ": damage");
                    Assert.That(higher.Scale, Is.GreaterThan(lower.Scale), at + ": a higher rank must look bigger");
                    Assert.That(higher.StaggerTaken, Is.LessThanOrEqualTo(lower.StaggerTaken), at + ": stagger");
                    Assert.That(higher.ExtraLootRolls, Is.GreaterThanOrEqualTo(lower.ExtraLootRolls), at + ": loot");
                    Assert.That(!lower.HoldsWindUp || higher.HoldsWindUp, Is.True, at + ": a higher rank holds its wind-up if a lower one does");
                }
                // Ranks II and III keep swinging through flinches (user, 2026-12-12), rank I doesn't.
                Assert.That(table.Get(1).HoldsWindUp, Is.False, table.name + ": rank I");
                Assert.That(table.Get(2).HoldsWindUp && table.Get(3).HoldsWindUp, Is.True, table.name + ": ranks II and III");
                var picked = Enumerable.Range(0, 1000).Select(i => table.Pick(i / 1000f)).Distinct().OrderBy(r => r).ToArray();
                Assert.That(picked, Is.EqualTo(new[] { 1, 2, 3 }), table.name + ": every rank needs a weight");
            }
        }

        [Test]
        public void RankedKinds_WearGreenBlueRed_RedOnlyAtTheTop()
        {
            GameObject[] prefabs = RankedPrefabs();
            Assert.That(prefabs, Is.Not.Empty, "no ranked enemy prefab");
            foreach (GameObject prefab in prefabs)
            {
                var look = prefab.GetComponent<RankLook>();
                Assert.IsNotNull(look, prefab.name + ": ranked but no RankLook (AgentScripts/Enemies/RankLooks.cs)");
                Assert.That(look.Count, Is.GreaterThan(0), prefab.name + ": RankLook swaps nothing");
                Assert.IsNull(prefab.GetComponent<EliteLook>(), prefab.name + ": ranked kinds aren't elite");
                Material[][] ranks = Enumerable.Range(1, EnemyRankSettings.Count)
                    .Select(rank => prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => look.For(r.name, rank) ?? new Material[0]).ToArray()).ToArray();
                Assert.That(ranks.SelectMany(m => m).All(m => m != null), Is.True, prefab.name + ": a rank material is missing");
                Assert.That(ranks[0].Any(m => m.name.EndsWith("_Gn")) && ranks[0].All(m => !m.name.EndsWith("_Rd")), Is.True, prefab.name + ": rank I is green");
                Assert.That(ranks[1].Any(m => m.name.EndsWith("_Bl")), Is.True, prefab.name + ": rank II is blue");
                Assert.That(ranks[2].Any(m => m.name.EndsWith("_Rd")), Is.True, prefab.name + ": rank III is red");
                // The top rank's aura (item 91): on the prefab, off until RankLook turns it on, never casting shadows.
                Assert.IsNotNull(look.TopRankAura, prefab.name + ": no rank III aura (RankLooks.Auras)");
                Assert.IsFalse(look.TopRankAura.activeSelf, prefab.name + ": the aura is off until the rank is known");
                Assert.IsTrue(look.TopRankAura.transform.IsChildOf(prefab.transform));
            }
        }
    }
}
