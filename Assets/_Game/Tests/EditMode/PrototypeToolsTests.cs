using MB13.Aipocalypse.Core.Debugging;
using NUnit.Framework;

namespace MB13.Aipocalypse.Tests
{
    // The test scene's tools: the range board's numbers, the moving targets' path, the pause menu tools' options.
    public sealed class PrototypeToolsTests
    {
        [Test]
        public void RangeStats_SteadyFire_DpsIsDamagePerShotInterval()
        {
            var stats = new RangeStats();
            for (int i = 0; i < 10; i++)
            {
                stats.RecordShot(i * 0.1f);
                stats.RecordHit(i * 0.1f + 0.02f, 20f, false);
            }
            Assert.That(stats.Dps, Is.EqualTo(200f).Within(0.01f));
            Assert.That(stats.BestDps, Is.EqualTo(200f).Within(0.01f));
        }

        [Test]
        public void RangeStats_ShotgunPellets_CountTheFirstVolleyAsTheStart()
        {
            var stats = new RangeStats();
            stats.RecordShot(0f);
            for (int i = 0; i < 8; i++)
                stats.RecordHit(0.01f, 10f, false);
            stats.RecordShot(1f);
            for (int i = 0; i < 8; i++)
                stats.RecordHit(1.01f, 10f, false);
            Assert.That(stats.Dps, Is.EqualTo(80f).Within(0.01f));
            Assert.That(stats.HitsPerShot, Is.EqualTo(8f));
        }

        [Test]
        public void RangeStats_APauseLongerThanTheGap_StartsANewString()
        {
            var stats = new RangeStats();
            stats.RecordHit(0f, 20f, false);
            stats.RecordHit(0.1f, 20f, false);
            stats.RecordHit(5f, 20f, false);
            Assert.That(stats.Dps, Is.EqualTo(0f), "one hit is no rate yet");
            Assert.That(stats.BestDps, Is.EqualTo(200f).Within(0.01f));
        }

        [Test]
        public void RangeStats_CountsShotsHitsHeadsAndDamage_UntilReset()
        {
            var stats = new RangeStats();
            for (int i = 0; i < 4; i++)
                stats.RecordShot(i);
            stats.RecordHit(0f, 20f, false);
            stats.RecordHit(1f, 40f, true);
            stats.RecordHit(2f, 20f, false);
            Assert.That(stats.Shots, Is.EqualTo(4));
            Assert.That(stats.Hits, Is.EqualTo(3));
            Assert.That(stats.HeadHits, Is.EqualTo(1));
            Assert.That(stats.Damage, Is.EqualTo(80f));
            Assert.That(stats.HitsPerShot, Is.EqualTo(0.75f));
            stats.Reset();
            Assert.That(stats.Shots + stats.Hits + stats.HeadHits, Is.Zero);
            Assert.That(stats.Damage + stats.BestDps + stats.Dps, Is.Zero);
        }

        [Test]
        public void MovingTarget_Offset_GoesOutAndBackBetweenTheEnds()
        {
            Assert.That(MovingTarget.Offset(0f, 2f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(MovingTarget.Offset(1f, 2f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(MovingTarget.Offset(2f, 2f), Is.EqualTo(2f).Within(1e-4f));
            Assert.That(MovingTarget.Offset(3f, 2f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(MovingTarget.Offset(6f, 2f), Is.EqualTo(-2f).Within(1e-4f));
            Assert.That(MovingTarget.Offset(8f, 2f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(MovingTarget.Offset(9f, 2f), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void DevTools_Match_FindsTheOptionACommandAnswers()
        {
            string[] options = { "off", "on" };
            Assert.That(DevToolsPanel.Match("on", options), Is.EqualTo(1));
            Assert.That(DevToolsPanel.Match(" OFF ", options), Is.EqualTo(0));
            Assert.That(DevToolsPanel.Match("Elite", new[] { "normal", "elite", "champion" }), Is.EqualTo(1));
            Assert.That(DevToolsPanel.Match("7", new[] { "1", "3" }), Is.EqualTo(-1));
            Assert.That(DevToolsPanel.Match(null, options), Is.EqualTo(-1));
        }

        [Test]
        public void DevTools_Statements_SplitOnSemicolons()
        {
            Assert.That(DevToolsPanel.Statements("clock.set 23; clock.freeze on"), Is.EqualTo(new[] { "clock.set 23", "clock.freeze on" }));
            Assert.That(DevToolsPanel.Statements("lab.kit"), Is.EqualTo(new[] { "lab.kit" }));
        }
    }
}
