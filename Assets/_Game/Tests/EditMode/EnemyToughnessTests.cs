using System.Linq;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.WeaponSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    // Every kind with a KillTime band: steady body hits from the reference rifle (perfect aim, no armour) kill it within the
    // band, and headshots in at most HeadKillShare of that time, so toughness tuning can't drift unnoticed.
    public sealed class EnemyToughnessTests
    {
        const string SettingsPath = "Assets/_Game/Data/Enemies/EnemySystemSettings.asset";

        [Test]
        public void EveryKind_DiesWithinItsKillTimeBand_AndHeadshotsPay()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>(SettingsPath);
            Assert.IsNotNull(settings, SettingsPath);
            GunDefinition gun = settings.ReferenceGun;
            Assert.IsNotNull(gun, "EnemySystemSettings.ReferenceGun");
            float damage = gun.Fire.Damage;
            float interval = gun.Fire.SecondsPerShot;
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Content/Enemies" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null && p.GetComponent<EnemyBrain>() != null).ToList();
            int checkedKinds = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Game/Content/Enemies" }))
            {
                var kind = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (kind == null || kind.KillTime.y <= 0f)
                    continue;
                checkedKinds++;
                float health = kind.BaseStat(EnemyStat.MaxHealth);
                float body = KillTime(health, damage, interval);
                Assert.That(body, Is.InRange(kind.KillTime.x, kind.KillTime.y), $"{kind.name}: {health} HP dies in {body:0.00} s of body hits");
                GameObject prefab = prefabs.FirstOrDefault(p => p.GetComponent<EnemyBrain>().Definition == kind);
                Assert.IsNotNull(prefab, $"{kind.name}: no prefab uses it");
                Hitbox head = prefab.GetComponentsInChildren<Hitbox>(true).Where(h => h.Zone == HitZone.Head).OrderByDescending(h => h.DamageMultiplier).FirstOrDefault();
                Assert.IsNotNull(head, $"{prefab.name}: no head hitbox");
                float headshots = KillTime(health, damage * head.DamageMultiplier, interval);
                Assert.That(headshots, Is.LessThanOrEqualTo(body * settings.HeadKillShare + 0.001f),
                    $"{kind.name}: headshots kill in {headshots:0.00} s, body hits in {body:0.00} s");
                if (kind.Ranks == null)
                    continue;
                // Each higher rank in its own band (user, 2026-12-12: a fight, not a sponge), and headshots still pay.
                Vector2[] bands = { kind.KillTimeII, kind.KillTimeIII };
                for (int rank = 2; rank <= EnemyRankSettings.Count; rank++)
                {
                    Vector2 band = bands[rank - 2];
                    Assert.That(band.y, Is.GreaterThan(0f), $"{kind.name}: ranked, but no KillTime band for rank {EnemyRankSettings.Numeral(rank)}");
                    float ranked = health * kind.Ranks.Get(rank).HealthMultiplier;
                    float rankBody = KillTime(ranked, damage, interval);
                    Assert.That(rankBody, Is.InRange(band.x, band.y), $"{kind.name} rank {EnemyRankSettings.Numeral(rank)}: {ranked:0} HP dies in {rankBody:0.00} s");
                    Assert.That(KillTime(ranked, damage * head.DamageMultiplier, interval), Is.LessThanOrEqualTo(rankBody * settings.HeadKillShare + 0.001f),
                        $"{kind.name} rank {EnemyRankSettings.Numeral(rank)}: headshots don't pay");
                }
            }
            Assert.That(checkedKinds, Is.GreaterThan(0), "no kind has a KillTime band");
        }

        // Seconds from the first hit to the killing one.
        static float KillTime(float health, float damage, float interval) => (Mathf.Ceil(health / damage) - 1f) * interval;
    }
}
