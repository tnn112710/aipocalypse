using System;
using System.Collections.Generic;
using System.Linq;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MB13.Aipocalypse.Tests
{
    // The enemy framework's rules (2026-12-12, ENEMY_FRAMEWORK.md) and the checks every kind passes, whatever it is (120): the
    // listed cards' prefabs, attacks and settings.
    public sealed class EnemyFrameworkTests
    {
        const string SettingsPath = "Assets/_Game/Data/Enemies/EnemySystemSettings.asset";

        static EnemyAttack Attack(string name, AttackKind kind = AttackKind.Strike) => new()
        {
            Name = name,
            Kind = kind,
            Range = new Vector2(0f, 3f),
            Weight = 1f,
            Ranks = Vector2Int.zero,
        };

        [Test]
        public void Tags_AllowNeedAllRequiredAndNoneBlocking()
        {
            CreatureTag tags = CreatureTag.Enraged | CreatureTag.Alerted;
            Assert.IsTrue(CreatureTags.Allows(tags, CreatureTag.None, CreatureTag.None));
            Assert.IsTrue(CreatureTags.Allows(tags, CreatureTag.Enraged, CreatureTag.ArmBroken));
            Assert.IsFalse(CreatureTags.Allows(tags, CreatureTag.Enraged | CreatureTag.Tired, CreatureTag.None), "needs both");
            Assert.IsFalse(CreatureTags.Allows(tags | CreatureTag.ArmBroken, CreatureTag.None, CreatureTag.ArmBroken), "blocked");
        }

        [Test]
        public void Tags_FitIn32Bits_ForUnitySerialization()
        {
            Assert.AreEqual(typeof(uint), Enum.GetUnderlyingType(typeof(CreatureTag)), "Unity serializes no 64-bit enums");
        }

        [Test]
        public void AttackChoice_SkipsAttacksItsTagsOrFlightDoNotAllow()
        {
            EnemyAttack air = Attack("Swoop");
            air.Mode = AttackMode.Air;
            EnemyAttack rage = Attack("Rage smash");
            rage.Requires = CreatureTag.Enraged;
            EnemyAttack arm = Attack("Overhead");
            arm.BlockedBy = CreatureTag.ArmBroken;
            var attacks = new List<EnemyAttack> { air, rage, arm };
            var weights = new List<float>();
            var ground = new AttackContext(CreatureTag.ArmBroken, false, 0f, 1f, 0, 0f, 10f);
            Assert.AreEqual(-1, AttackChoice.Pick(attacks, Array.Empty<float>(), 0f, 1f, false, 0.5f, weights, 0, ground), "none allowed");
            var flyingEnraged = new AttackContext(CreatureTag.Enraged | CreatureTag.Airborne, true, 0f, 1f, 0, 0f, 10f);
            AttackChoice.Pick(attacks, Array.Empty<float>(), 0f, 1f, false, 0.5f, weights, 0, flyingEnraged);
            Assert.That(weights[0], Is.GreaterThan(0f), "an air attack in the air");
            Assert.That(weights[1], Is.GreaterThan(0f), "a rage move while enraged");
            Assert.That(weights[2], Is.GreaterThan(0f), "the arm is whole");
        }

        [Test]
        public void AttackScore_EmptyIsNeutral_CurvesMultiplyTheWeight()
        {
            var score = new AttackScore();
            var context = new AttackContext(CreatureTag.None, false, 170f, 0.5f, 2, 3f, 5f);
            Assert.IsFalse(score.IsSet);
            Assert.AreEqual(1f, score.Evaluate(context, 4f), 1e-4f);
            score.ByAngle = new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(180f, 4f));
            Assert.That(score.Evaluate(context, 4f), Is.GreaterThan(3f), "behind it: the tail swipe");
            EnemyAttack tail = Attack("Tail");
            tail.Score = score;
            var weights = new List<float>();
            AttackChoice.Pick(new List<EnemyAttack> { tail, Attack("Bite") }, Array.Empty<float>(), 0f, 1f, false, 0.5f, weights, 0, context);
            Assert.That(weights[0], Is.GreaterThan(weights[1] * 3f));
        }

        [Test]
        public void Reactions_BuiltInKeepTodaysBehaviour_CachedPerTrigger()
        {
            EnemyReactions reactions = EnemyReactions.BuiltIn;
            Assert.IsTrue(reactions.For(ReactionTrigger.ShotAt).Any(r => r.Response == ReactionResponse.SearchUrgent));
            Assert.IsTrue(reactions.For(ReactionTrigger.ShotAt).Any(r => r.Response == ReactionResponse.CallNeighbours));
            Assert.IsTrue(reactions.For(ReactionTrigger.BodyFound).Any(r => r.Response == ReactionResponse.Alarm));
            Assert.IsTrue(reactions.For(ReactionTrigger.LeaderDied).All(r => r.BlockedBy == CreatureTag.Leader), "a leader doesn't rout");
            Assert.AreSame(reactions.For(ReactionTrigger.Noise), reactions.For(ReactionTrigger.Noise), "no allocation per call");
            Assert.IsEmpty(reactions.For(ReactionTrigger.Enraged));
        }

        [Test]
        public void Factions_HostileBothWays_NoneNeverFights()
        {
            var table = ScriptableObject.CreateInstance<FactionTable>();
            table.Hostile.Add(new FactionTable.Pair { A = EnemyFaction.Beasts, B = EnemyFaction.Dragons });
            Assert.IsTrue(table.AreHostile(EnemyFaction.Dragons, EnemyFaction.Beasts));
            Assert.IsFalse(table.AreHostile(EnemyFaction.Beasts, EnemyFaction.Beasts));
            Assert.IsFalse(table.AreHostile(EnemyFaction.None, EnemyFaction.Dragons));
            Object.DestroyImmediate(table);
        }

        [Test]
        public void Ecology_SleepHoursWrapPastMidnight()
        {
            var ecology = ScriptableObject.CreateInstance<EcologySettings>();
            ecology.SleepHours = new Vector2(22f, 5f);
            Assert.IsTrue(ecology.AsleepAt(23f));
            Assert.IsTrue(ecology.AsleepAt(2f));
            Assert.IsFalse(ecology.AsleepAt(12f));
            ecology.SleepHours = Vector2.zero;
            Assert.IsFalse(ecology.AsleepAt(2f), "from = to: never");
            Object.DestroyImmediate(ecology);
        }

        [Test]
        public void DetailLevels_ByDistance_OffKeepsFull()
        {
            var settings = ScriptableObject.CreateInstance<EnemySystemSettings>();
            settings.MidDetailDistance = 30f;
            settings.FarDetailDistance = 60f;
            Assert.AreEqual(0, EnemyManager.DetailAt(20f * 20f, settings));
            Assert.AreEqual(1, EnemyManager.DetailAt(40f * 40f, settings));
            Assert.AreEqual(2, EnemyManager.DetailAt(80f * 80f, settings));
            Assert.AreEqual(1f, settings.SenseScale(0));
            Assert.That(settings.SenseScale(2), Is.GreaterThan(settings.SenseScale(1)));
            settings.DetailLevels = false;
            Assert.AreEqual(0, EnemyManager.DetailAt(80f * 80f, settings));
            Assert.AreEqual(1f, settings.SenseScale(2));
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void Hitbox_WeakSpotOpensOnlyWithItsTags()
        {
            var go = new GameObject("Weak spot", typeof(BoxCollider));
            var hitbox = go.AddComponent<Hitbox>();
            hitbox.Configure(HitZone.WeakSpot, 3f, true, CreatureTag.Tired, 0.3f);
            Assert.IsFalse(hitbox.IsOpen, "no owner: closed");
            Assert.AreEqual(0.3f, hitbox.DamageMultiplier, 1e-4f);
            Assert.IsFalse(hitbox.Critical);
            Assert.AreEqual(HitZone.Armor, hitbox.Zone, "closed reads as armour");
            Object.DestroyImmediate(go);
        }

        // Every MonoBehaviour and ScriptableObject of the game's assemblies lives in a file of its own name: Unity maps scripts
        // by file, and a mismatch saves missing scripts (2026-12-12: a scene backup corrupted, the editor crashed).
        [Test]
        public void EveryUnityObjectClass_HasItsOwnScriptFile()
        {
            var byClass = new HashSet<Type>();
            foreach (string guid in AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/_Game" }))
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                Type type = script != null ? script.GetClass() : null;
                if (type != null)
                    byClass.Add(type);
            }
            var missing = new List<string>();
            foreach (Type type in typeof(EnemyBrain).Assembly.GetTypes())
                if (typeof(Object).IsAssignableFrom(type) && (typeof(MonoBehaviour).IsAssignableFrom(type) || typeof(ScriptableObject).IsAssignableFrom(type))
                    && !type.IsAbstract && !type.IsGenericType && !type.IsNested && !byClass.Contains(type))
                    missing.Add(type.FullName);
            CollectionAssert.IsEmpty(missing, "classes in a file of another name");
        }

        static IEnumerable<EnemyBrain> ListedKinds()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>(SettingsPath);
            foreach (EnemySpawnCard card in settings.Cards.Where(c => c != null))
                if (card.PickVariant(0f) is { } variant && variant.TryGetComponent(out EnemyBrain brain))
                    yield return brain;
        }

        // 120: every listed kind, built or placeholder, passes the same checks.
        [Test]
        public void EveryKind_PrefabAndAttacksAreSound()
        {
            var problems = new List<string>();
            foreach (EnemyBrain brain in ListedKinds())
            {
                EnemyDefinition definition = brain.Definition;
                string name = brain.name;
                if (definition == null)
                {
                    problems.Add(name + ": no definition");
                    continue;
                }
                if (brain.GetComponentsInChildren<Transform>(true).Any(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0))
                    problems.Add(name + ": a missing script");
                if (definition.Flight != null && !brain.TryGetComponent(out AirLegs _))
                    problems.Add(name + ": flies without AirLegs");
                foreach (ScriptableObject part in new ScriptableObject[] { definition.Rage, definition.Flight, definition.Ecology, definition.Spots, definition.Reactions })
                    if (part is not null && part == null)
                        problems.Add(name + ": a settings asset lost its script");
                if (definition.Melee == null)
                    continue;
                foreach (EnemyAttack attack in definition.Melee.Attacks)
                {
                    string where = $"{name}/{attack.Name}";
                    if (attack.Range.x > attack.Range.y)
                        problems.Add(where + ": range min above max");
                    if (attack.Kind != AttackKind.Maneuver && attack.HitTime > attack.Duration + 0.001f)
                        problems.Add(where + ": hits after its clip ends");
                    if (attack.Mode == AttackMode.Air && definition.Flight == null)
                        problems.Add(where + ": an air attack on a kind that doesn't fly");
                    if (attack.AirMove != AirMove.None && definition.Flight == null)
                        problems.Add(where + ": an air move on a kind that doesn't fly");
                    if (attack.Kind == AttackKind.Throw && (attack.Throw == null || attack.Throw.Projectile == null))
                        problems.Add(where + ": a throw without a projectile");
                    if (attack.Effects != null && attack.Effects.Any(e => e == null))
                        problems.Add(where + ": an empty effect");
                    if (attack.Effects != null && attack.Effects.OfType<SummonEffect>().Any(e => e.Card == null))
                        problems.Add(where + ": a summon without a card");
                }
            }
            CollectionAssert.IsEmpty(problems);
        }

        [Test]
        public void Settings_FrameworkDefaultsAreWired()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>(SettingsPath);
            Assert.IsNotNull(settings.DefaultReactions, "Data/Enemies/Reactions_Default");
            Assert.IsNotNull(settings.DefaultSpots, "Data/Enemies/Spots_Default");
            Assert.IsNotNull(settings.Factions, "Data/Enemies/Factions");
            Assert.IsNotNull(settings.GroundMarker, "the ground marker effect");
        }
    }
}
