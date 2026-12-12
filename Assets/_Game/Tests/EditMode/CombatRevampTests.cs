using System.Collections.Generic;
using System.Linq;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    // The combat revamp's rules (2026-12-09): the attack director's tokens and pacing, picking an attack, the kinds' data
    // (attack lists, encounters, boss phases).
    public class CombatRevampTests
    {
        EnemySystemSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<EnemySystemSettings>();
            _settings.MeleeTokens = 2;
            _settings.RangedTokens = 1;
            _settings.ChargeTokens = 1;
            _settings.MinAttackGap = 0.3f;
            _settings.BurstAttacks = 3;
            _settings.BurstWindow = 5f;
            _settings.Breather = 2f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_settings);

        sealed class Target : ITargetable
        {
            public TargetKind Kind => TargetKind.Player;
            public Transform Transform => null;
            public bool IsTargetable => true;
            public bool IsDead => false;
            public DamageResult TakeDamage(in DamageInfo info) => default;
        }

        [Test]
        public void Director_GivesEachTokenKindUpToItsCount_AndSpacesStarts()
        {
            _settings.MeleeAttackGap = 0f;
            var director = new AttackDirector(_settings);
            var target = new Target();
            object a = new(), b = new(), c = new();
            Assert.That(director.TryTake(a, target, AttackToken.Melee, 1, 0f), Is.True);
            Assert.That(director.TryTake(b, target, AttackToken.Melee, 1, 0.1f), Is.False, "within MinAttackGap of the last start");
            Assert.That(director.TryTake(b, target, AttackToken.Melee, 1, 0.4f), Is.True);
            Assert.That(director.TryTake(c, target, AttackToken.Melee, 1, 0.8f), Is.False, "both melee tokens are out");
            director.Release(a);
            Assert.That(director.TryTake(c, target, AttackToken.Melee, 1, 0.8f), Is.True, "a released token is free again");
            Assert.That(director.Out(target, AttackToken.Melee), Is.EqualTo(2));
        }

        [Test]
        public void Director_MeleeAttacksStartABeatApart_RangedShotsDont()
        {
            _settings.MeleeAttackGap = 0.8f;
            _settings.MeleeGapJitter = 0.3f;
            var director = new AttackDirector(_settings);
            var target = new Target();
            Assert.That(director.TryTake(new object(), target, AttackToken.Melee, 1, 0f), Is.True);
            Assert.That(director.TryTake(new object(), target, AttackToken.Melee, 1, 0.5f), Is.False, "a second blow waits its beat");
            Assert.That(director.TryTake(new object(), target, AttackToken.Ranged, 1, 0.5f), Is.True, "a shot needs only MinAttackGap");
            Assert.That(director.TryTake(new object(), target, AttackToken.Melee, 1, 0.8f * 1.3f + 0.01f), Is.True, "after the beat (and its jitter)");
        }

        [Test]
        public void Director_AHigherRankRefusedItsTurn_GoesBeforeLowerRanks()
        {
            _settings.MeleeAttackGap = 0f;
            _settings.MeleeTokens = 1;
            _settings.RanksGoFirst = true;
            _settings.RankClaimTime = 0.8f;
            var director = new AttackDirector(_settings);
            var target = new Target();
            object minion = new(), leader = new(), other = new();
            Assert.That(director.TryTake(minion, target, AttackToken.Melee, 1, 0f, 1), Is.True);
            Assert.That(director.TryTake(leader, target, AttackToken.Melee, 1, 0.5f, 3), Is.False, "the token is out");
            director.Release(minion);
            Assert.That(director.TryTake(other, target, AttackToken.Melee, 1, 0.6f, 1), Is.False, "the rank III claimed the next turn");
            Assert.That(director.TryTake(leader, target, AttackToken.Melee, 1, 0.7f, 3), Is.True, "and gets it");
            director.Release(leader);
            Assert.That(director.TryTake(other, target, AttackToken.Melee, 1, 2f, 1), Is.True, "its claim is spent");
            _settings.RanksGoFirst = false;
        }

        [Test]
        public void Director_AHeavyCostsTwo()
        {
            var director = new AttackDirector(_settings);
            var target = new Target();
            Assert.That(director.TryTake(new object(), target, AttackToken.Melee, 2, 0f), Is.True);
            Assert.That(director.TryTake(new object(), target, AttackToken.Melee, 1, 1f), Is.False, "the heavy took both");
        }

        [Test]
        public void Director_ABurstOfAttacksGivesTheTargetABreather()
        {
            _settings.MeleeAttackGap = 0f;
            var director = new AttackDirector(_settings);
            var target = new Target();
            for (int i = 0; i < 3; i++)
            {
                var holder = new object();
                Assert.That(director.TryTake(holder, target, AttackToken.Melee, 1, i * 0.5f), Is.True);
                director.Release(holder);
            }
            Assert.That(director.TryTake(new object(), target, AttackToken.Melee, 1, 1.5f), Is.False, "breather after 3 attacks");
            Assert.That(director.TryTake(new object(), target, AttackToken.Melee, 1, 3.1f), Is.True, "the breather is over");
        }

        static EnemyAttack Attack(string name, float min, float max, AttackKind kind = AttackKind.Strike, float weight = 1f) =>
            new() { Name = name, Range = new Vector2(min, max), Kind = kind, Weight = weight };

        [Test]
        public void Choice_SkipsCooldowns_AndManeuversUnlessAskedForThem()
        {
            var attacks = new List<EnemyAttack> { Attack("jab", 0f, 2f), Attack("dodge", 0f, 30f, AttackKind.Maneuver), Attack("lunge", 3f, 6f) };
            var weights = new List<float>();
            float[] ready = { 99f, 0f, 0f };
            Assert.That(AttackChoice.Pick(attacks, ready, 1f, 1f, false, 0.5f, weights), Is.EqualTo(2), "the jab is cooling down: only the lunge is left");
            Assert.That(AttackChoice.Pick(attacks, ready, 1f, 1f, true, 0.5f, weights), Is.EqualTo(1), "a maneuver pick gets the dodge");
            ready[2] = 99f;
            Assert.That(AttackChoice.Pick(attacks, ready, 1f, 1f, false, 0.5f, weights), Is.EqualTo(-1), "nothing ready");
        }

        [Test]
        public void Choice_KeepsEachAttackToItsRanks_UnrankedCountsAsRankI()
        {
            var attacks = new List<EnemyAttack> { Attack("jab", 0f, 2f), Attack("tackle", 0f, 2f) };
            attacks[1].Ranks = new Vector2Int(3, 3);
            var weights = new List<float>();
            AttackChoice.Pick(attacks, System.Array.Empty<float>(), 0f, 1f, false, 0f, weights, rank: 0);
            Assert.That(weights[1], Is.Zero, "an unranked kind is rank I: no rank III move");
            AttackChoice.Pick(attacks, System.Array.Empty<float>(), 0f, 1f, false, 0f, weights, rank: 2);
            Assert.That(weights[1], Is.Zero);
            AttackChoice.Pick(attacks, System.Array.Empty<float>(), 0f, 1f, false, 0f, weights, rank: 3);
            Assert.That(weights[1], Is.GreaterThan(0f));
            attacks[1].Ranks = Vector2Int.zero;
            Assert.That(attacks[1].UsedAt(1) && attacks[1].UsedAt(3), Is.True, "(0, 0) = every rank");
            attacks[1].FollowUpChance = new Vector3(0.1f, 0.5f, 1f);
            Assert.That(attacks[1].FollowUpChanceAt(0), Is.EqualTo(0.1f));
            Assert.That(attacks[1].FollowUpChanceAt(3), Is.EqualTo(1f));
        }

        [Test]
        public void BlowDamage_IsAttackTimesScale_CappedByTheKind()
        {
            Assert.That(EnemyCombat.BlowDamage(45.5f, 1.8f, 0f), Is.EqualTo(81.9f).Within(1e-3f), "no cap");
            Assert.That(EnemyCombat.BlowDamage(45.5f, 1.8f, 60f), Is.EqualTo(60f), "a rank III Guardian's double smash stops at its cap");
            Assert.That(EnemyCombat.BlowDamage(35f, 1f, 60f), Is.EqualTo(35f), "under the cap: unchanged");
        }

        [Test]
        public void Choice_FavoursWhatItCanStartFromWhereItStands()
        {
            var attacks = new List<EnemyAttack> { Attack("jab", 0f, 2f), Attack("lunge", 3f, 6f) };
            var weights = new List<float>();
            AttackChoice.Pick(attacks, System.Array.Empty<float>(), 0f, 4f, false, 0f, weights);
            Assert.That(weights[1], Is.EqualTo(weights[0] * AttackChoice.InRangeBoost).Within(1e-4f));
        }

        [Test]
        public void Attack_TimeToHitCountsTheWarningAndTheClipAfterIt()
        {
            var attack = new EnemyAttack { WindUp = 0.6f, WindUpClip = 0.15f, HitTime = 0.3f, Duration = 1f, Recovery = 0.4f };
            Assert.That(attack.TimeToHit, Is.EqualTo(0.75f).Within(1e-4f));
            Assert.That(attack.TotalTime, Is.EqualTo(1.85f).Within(1e-4f));
        }

        static IEnumerable<EnemyDefinition> Definitions() =>
            AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Game/Content/Enemies" })
                .Select(g => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g)));

        [Test]
        public void KindsAttackLists_PointAtClipsTheirControllerHas_AndWarnBeforeEveryBlow()
        {
            int checkedKinds = 0;
            foreach (EnemyDefinition definition in Definitions())
            {
                if (definition.Melee == null || definition.Melee.Attacks.Count == 0)
                    continue;
                checkedKinds++;
                string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(definition));
                var prefab = AssetDatabase.FindAssets("t:Prefab", new[] { folder }).Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                    .FirstOrDefault(p => p.TryGetComponent(out EnemyBrain brain) && brain.Definition == definition);
                Assert.That(prefab, Is.Not.Null, $"{definition.name}: no prefab uses it");
                // Unanimated kinds (placeholders) have no clips to point at.
                var animator = prefab.GetComponent<EnemyAnimator>();
                int clips = animator != null ? animator.AttackClips : int.MaxValue;
                foreach (EnemyAttack attack in definition.Melee.Attacks)
                {
                    Assert.That(attack.Clip, Is.LessThan(clips), $"{definition.name}/{attack.Name}: clip {attack.Clip} of {clips}");
                    Assert.That(attack.Range.x, Is.LessThanOrEqualTo(attack.Range.y), $"{definition.name}/{attack.Name}: range");
                    if (attack.Kind != AttackKind.Maneuver)
                        Assert.That(attack.WindUp, Is.GreaterThanOrEqualTo(0.3f), $"{definition.name}/{attack.Name}: a blow needs a readable warning");
                    if (attack.Kind == AttackKind.Throw)
                        Assert.That(attack.Throw != null && attack.Throw.Projectile != null, Is.True, $"{definition.name}/{attack.Name}: throws nothing");
                    // A charge must reach from the far end of its range: its lunge plus its reach (the Fighter's tackle from 9 m
                    // stopped 3 m short and stumbled every time).
                    if (attack.Token == AttackToken.Charge && attack.Kind == AttackKind.Strike)
                        Assert.That(attack.Range.y, Is.LessThanOrEqualTo(attack.Lunge + attack.Reach + 0.1f),
                            $"{definition.name}/{attack.Name}: from {attack.Range.y} m its {attack.Lunge} m lunge and {attack.Reach} m reach fall short");
                }
            }
            Assert.That(checkedKinds, Is.GreaterThan(0));
        }

        [Test]
        public void Encounters_StayWithinTheirBudgets()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>("Assets/_Game/Data/Enemies/EnemySystemSettings.asset");
            foreach (EncounterRecipe recipe in settings.Encounters)
            {
                Assert.That(recipe, Is.Not.Null);
                Assert.That(recipe.Entries.All(e => e.Card != null), Is.True, $"{recipe.name}: an entry without a card");
                Assert.That(recipe.WithinBudget, Is.True, $"{recipe.name}: threat {recipe.Threat} over its budget {recipe.Budget}");
            }
        }

        [Test]
        public void BossPhases_StartInOrderOfFallingHealth()
        {
            foreach (EnemyDefinition definition in Definitions().Where(d => d.Boss != null))
            {
                List<BossSettings.Phase> phases = definition.Boss.Phases;
                Assert.That(phases, Is.Not.Empty, definition.name);
                Assert.That(phases[0].StartsBelow, Is.EqualTo(1f), $"{definition.name}: the first phase starts at full health");
                for (int i = 1; i < phases.Count; i++)
                    Assert.That(phases[i].StartsBelow, Is.LessThan(phases[i - 1].StartsBelow), $"{definition.name}: phase {i}");
                foreach (BossSettings.Phase phase in phases)
                foreach (string name in phase.Attacks)
                    Assert.That(definition.Melee.Attacks.Any(a => a.Name == name), Is.True, $"{definition.name}/{phase.Name}: no attack '{name}'");
            }
        }
    }
}
