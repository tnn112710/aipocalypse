using System.Linq;
using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public class EnemyAnimationTests
    {
        static readonly string[] ContractParameters = { "Speed", "LookX", "LookY", "Lean", "Fidget", "FidgetIndex", "Hit", "HitIndex", "Dead", "DeathIndex", "Attack", "AttackIndex", "Combat", "Appear", "Celebrate", "CelebrateIndex", "Airborne", "AttackRate", "Stagger" };
        EnemyAnimationSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<EnemyAnimationSettings>();
            _settings.FidgetDelay = new Vector2(1f, 1f);
            _settings.FidgetChance = 1f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_settings);

        [Test]
        public void Walking_LooksAndLeansIntoTheTurn()
        {
            var motion = new LocomotionAnimation(_settings, 3, 1);
            motion.Advance(0.1f, 1.4f, 45f);
            Assert.That(motion.Moving, Is.True);
            Assert.That(motion.Look.x, Is.EqualTo(45f * _settings.LookIntoTurn).Within(1e-4f));
            Assert.That(motion.Look.y, Is.Zero);
            Assert.That(motion.Lean, Is.EqualTo(45f * _settings.LeanIntoTurn).Within(1e-4f));
        }

        [Test]
        public void Walking_ClampsLookAndLeanToTheFullPose()
        {
            var motion = new LocomotionAnimation(_settings, 0, 1);
            motion.Advance(0.1f, 3f, -1000f);
            Assert.That(motion.Look.x, Is.EqualTo(-1f));
            Assert.That(motion.Lean, Is.EqualTo(-1f));
        }

        [Test]
        public void TurningOnTheSpot_StepsTheLegsWithoutLeaning()
        {
            var motion = new LocomotionAnimation(_settings, 0, 1);
            motion.Advance(0.1f, 0f, -60f);
            Assert.That(motion.Speed, Is.EqualTo(60f * _settings.TurnStepSpeed).Within(1e-4f), "steps as fast as it turns");
            Assert.That(motion.Moving, Is.True);
            Assert.That(motion.Lean, Is.Zero, "no lean without moving");
            Assert.That(motion.Look.x, Is.EqualTo(-60f * _settings.LookIntoTurn).Within(1e-4f), "looks into the turn");

            motion.Advance(0.1f, 0f, 400f);
            Assert.That(motion.Speed, Is.EqualTo(_settings.MaxTurnStepSpeed), "a fast spin still walks");

            motion.Advance(0.1f, 2f, -60f);
            Assert.That(motion.Speed, Is.EqualTo(2f), "walking keeps its own speed");
            motion.Advance(0.1f, 0f, 10f);
            Assert.That(motion.Moving, Is.False, "a slow drift is standing");
        }

        [Test]
        public void Standing_GlancesWithinTheRangeAndStopsLeaning()
        {
            var motion = new LocomotionAnimation(_settings, 0, 7);
            motion.Advance(0.1f, 1.4f, 90f);
            for (int i = 0; i < 200; i++)
            {
                motion.Advance(0.1f, 0f, 0f);
                Assert.That(Mathf.Abs(motion.Look.x), Is.LessThanOrEqualTo(_settings.GlanceRange.x));
                Assert.That(Mathf.Abs(motion.Look.y), Is.LessThanOrEqualTo(_settings.GlanceRange.y));
                Assert.That(motion.Lean, Is.Zero);
            }
        }

        [Test]
        public void Standing_FidgetsOncePerStopAfterTheDelay()
        {
            var motion = new LocomotionAnimation(_settings, 3, 3);
            motion.Advance(0.5f, 1.4f, 0f);
            motion.Advance(0.5f, 0f, 0f);
            Assert.That(motion.TakeFidget(), Is.EqualTo(-1), "too early");
            motion.Advance(0.6f, 0f, 0f);
            int fidget = motion.TakeFidget();
            Assert.That(fidget, Is.InRange(0, 2));
            Assert.That(motion.TakeFidget(), Is.EqualTo(-1), "taken once");
            motion.Advance(5f, 0f, 0f);
            Assert.That(motion.TakeFidget(), Is.EqualTo(-1), "one roll per stop");

            motion.Advance(0.5f, 1.4f, 0f);
            motion.Advance(1.1f, 0f, 0f);
            motion.Advance(0.1f, 0f, 0f);
            Assert.That(motion.TakeFidget(), Is.InRange(0, 2), "next stop rolls again");
        }

        [Test]
        public void SettingOff_DropsADueFidget()
        {
            var motion = new LocomotionAnimation(_settings, 3, 3);
            motion.Advance(0.1f, 1.4f, 0f);
            motion.Advance(2f, 0f, 0f);
            motion.Advance(0.1f, 1.4f, 0f);
            Assert.That(motion.TakeFidget(), Is.EqualTo(-1));
        }

        [Test]
        public void NoFidgetStates_NeverFidgets()
        {
            var motion = new LocomotionAnimation(_settings, 0, 3);
            motion.Advance(0.1f, 1.4f, 0f);
            motion.Advance(10f, 0f, 0f);
            Assert.That(motion.TakeFidget(), Is.EqualTo(-1));
        }

        // Every enemy prefab with an EnemyAnimator: a humanoid Animator with a controller that has the parameter contract,
        // at least as many fidget-capable states as it asks for, no root motion, and definition animation settings.
        [Test]
        public void AnimatedEnemyPrefabs_AreWiredToTheParameterContract()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Content/Enemies" });
            int animated = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var enemyAnimator = prefab.GetComponent<EnemyAnimator>();
                if (enemyAnimator == null)
                    continue;
                animated++;
                Animator animator = enemyAnimator.Animator;
                Assert.That(animator, Is.Not.Null, $"{path}: no Animator assigned");
                Assert.That(animator.transform.IsChildOf(prefab.transform), Is.True, $"{path}: Animator outside the prefab");
                // Humanoid or Generic rigs; kinds without look or lean clips have no look or lean layers.
                Assert.That(animator.avatar != null && animator.avatar.isValid, Is.True, $"{path}: needs a valid avatar");
                Assert.That(animator.applyRootMotion, Is.False, $"{path}: movement belongs to the FollowerEntity");
                var controller = animator.runtimeAnimatorController as AnimatorController;
                Assert.That(controller, Is.Not.Null, $"{path}: no AnimatorController");
                string[] parameters = controller.parameters.Select(p => p.name).ToArray();
                Assert.That(parameters, Is.SupersetOf(ContractParameters), $"{path}: controller misses contract parameters");
                var baseStates = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
                int deathStates = baseStates.Count(n => n.StartsWith("Death_"));
                int attackStates = baseStates.Count(n => n.StartsWith("Attack_"));
                int celebrateStates = baseStates.Count(n => n.StartsWith("Celebrate_"));
                int fidgetStates = baseStates.Count(n => n != "Locomotion" && n != "Combat" && n != "Appear" && n != "Fall" && n != "Stagger") - deathStates - attackStates - celebrateStates;
                var serialized = new SerializedObject(enemyAnimator);
                Assert.That(fidgetStates, Is.GreaterThanOrEqualTo(serialized.FindProperty("_fidgets").intValue), $"{path}: more fidgets than states");
                Assert.That(deathStates, Is.GreaterThanOrEqualTo(serialized.FindProperty("_deaths").intValue), $"{path}: more deaths than states");
                Assert.That(attackStates, Is.GreaterThanOrEqualTo(serialized.FindProperty("_attacks").intValue), $"{path}: more attacks than states");
                Assert.That(celebrateStates, Is.GreaterThanOrEqualTo(serialized.FindProperty("_celebrations").intValue), $"{path}: more celebrations than states");
                SerializedProperty sideDeaths = serialized.FindProperty("_sideDeaths");
                string[] sides = { "front", "back", "left", "right" };
                for (int side = 0; side < sideDeaths.arraySize && side < sides.Length; side++)
                    Assert.That(baseStates.Count(n => n.StartsWith($"Death_{sides[side]}_")), Is.GreaterThanOrEqualTo(sideDeaths.GetArrayElementAtIndex(side).intValue),
                        $"{path}: more {sides[side]} deaths than states");
                var definition = prefab.GetComponent<EnemyBrain>().Definition;
                Assert.That(definition != null && definition.Animation != null, Is.True, $"{path}: definition has no Animation settings");
            }
            Assert.That(animated, Is.GreaterThan(0), "no animated enemy prefab found");
        }

        [Test]
        public void FullBodyHit_PlaysThenRestsTwiceAsLong_SoSteadyFireCantPinIt()
        {
            float next = 0f;
            Assert.That(EnemyAnimator.HitPlays(0f, ref next, 0.5f), Is.True);
            Assert.That(EnemyAnimator.HitPlays(0.4f, ref next, 0.5f), Is.False, "held: the clip isn't restarted");
            Assert.That(EnemyAnimator.HitPlays(1.4f, ref next, 0.5f), Is.False, "resting: it runs, no clip");
            Assert.That(EnemyAnimator.HitPlays(1.5f, ref next, 0.5f), Is.True);
        }

        // The legs show its own walking: a knockback push isn't a run.
        [Test]
        public void LegSpeed_PushedBackWhileStanding_IsZero() =>
            Assert.That(EnemyMover.LegSpeed(new Vector3(0f, 0f, -1.5f), Vector3.zero), Is.Zero);

        [Test]
        public void LegSpeed_PushedBackWhileCharging_IsTheGroundItGains() =>
            Assert.That(EnemyMover.LegSpeed(new Vector3(0f, 0f, 3f), new Vector3(0f, 0f, 4.5f)), Is.EqualTo(3f).Within(0.001f));

        [Test]
        public void LegSpeed_PushedFromBehind_IsNoMoreThanItWalks() =>
            Assert.That(EnemyMover.LegSpeed(new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, 2f)), Is.EqualTo(2f).Within(0.001f));

        [Test]
        public void LegSpeed_Walking_IsItsSpeedOverTheGround() =>
            Assert.That(EnemyMover.LegSpeed(new Vector3(1.2f, -0.5f, 1.6f), new Vector3(1.2f, 0f, 1.6f)), Is.EqualTo(2f).Within(0.001f));

        [Test]
        public void UpperBodyHit_PlaysOnEveryHit()
        {
            float next = 0f;
            Assert.That(EnemyAnimator.HitPlays(0f, ref next, 0f), Is.True);
            Assert.That(EnemyAnimator.HitPlays(0.01f, ref next, 0f), Is.True);
        }

        // A hit clip on the whole body (no mask: the legs play it too) must stand the enemy still while it plays, or it glides.
        [Test]
        public void EnemyPrefabs_WithFullBodyHits_StandStillForThem()
        {
            int fullBody = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Content/Enemies" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var enemyAnimator = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<EnemyAnimator>();
                if (enemyAnimator == null || enemyAnimator.Animator.runtimeAnimatorController is not AnimatorController controller)
                    continue;
                AnimatorControllerLayer hit = controller.layers.FirstOrDefault(l => l.name == "Hit");
                float hold = new SerializedObject(enemyAnimator).FindProperty("_hitHold").floatValue;
                if (hit == null || hit.avatarMask != null)
                {
                    Assert.That(hold, Is.Zero, $"{path}: upper-body hits play over the walk");
                    continue;
                }
                fullBody++;
                Assert.That(hold, Is.InRange(0.1f, 0.5f), $"{path}: full-body hit clips need a short hold");
            }
            if (fullBody == 0)
                Assert.Ignore("no enemy kind has full-body hits (the Kobolds' play on the upper body)");
        }
    }
}
