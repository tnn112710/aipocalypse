using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public sealed class PerceptionTests
    {
        [Test]
        public void InView_InsideTheCone_OrFeltUpClose()
        {
            Assert.IsTrue(Perception.InView(Vector3.forward, new Vector3(5f, 0f, 10f), 130f, 2.5f), "ahead, a little to the side");
            Assert.IsFalse(Perception.InView(Vector3.forward, new Vector3(0f, 0f, -10f), 130f, 2.5f), "behind it");
            Assert.IsTrue(Perception.InView(Vector3.forward, new Vector3(0f, 0f, -2f), 130f, 2.5f), "right behind it: felt");
            Assert.IsTrue(Perception.InView(Vector3.forward, new Vector3(0f, 5f, 10f), 130f, 2.5f), "height doesn't matter");
        }

        [Test]
        public void SpotRate_FasterUpClose()
        {
            Vector2 spotTime = new(0.25f, 1.6f);
            Assert.That(Perception.SpotRate(0f, 20f, spotTime), Is.EqualTo(4f).Within(0.01f));
            Assert.That(Perception.SpotRate(20f, 20f, spotTime), Is.EqualTo(1f / 1.6f).Within(0.01f));
            Assert.That(Perception.SpotRate(40f, 20f, spotTime), Is.EqualTo(1f / 1.6f).Within(0.01f), "capped at SpotRange");
        }

        [Test]
        public void Guess_IsOffByAShareOfTheDistance_Capped()
        {
            Vector3 source = new(0f, 0f, 20f);
            for (int i = 0; i < 20; i++)
            {
                var roll = new Vector2(i / 20f, 1f);
                Assert.That(Vector3.Distance(Perception.Guess(Vector3.zero, source, 0.25f, 10f, roll), source), Is.EqualTo(5f).Within(0.01f));
                Assert.That(Vector3.Distance(Perception.Guess(Vector3.zero, source * 10f, 0.25f, 10f, roll), source * 10f), Is.EqualTo(10f).Within(0.01f));
            }
            Assert.That(Perception.Guess(Vector3.zero, source, 0.25f, 10f, Vector2.zero), Is.EqualTo(source), "a zero roll is spot on");
        }

        [Test]
        public void StepNoise_SprintCarriesFarthest_SneakingIsSilent()
        {
            var settings = ScriptableObject.CreateInstance<EnemySystemSettings>();
            Assert.That(EnemyHearing.StepNoise(true, false, settings), Is.GreaterThan(EnemyHearing.StepNoise(false, false, settings)));
            Assert.That(EnemyHearing.StepNoise(true, true, settings), Is.Zero, "crouched");
            Object.DestroyImmediate(settings);
        }
    }
}
