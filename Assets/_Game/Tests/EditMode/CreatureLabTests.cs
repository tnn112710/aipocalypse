using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public sealed class CreatureLabTests
    {
        [Test]
        public void LabState_Count_IsClampedTo1Through20()
        {
            var state = new LabState { Count = 0 };
            Assert.That(state.Count, Is.EqualTo(1));
            state.Count = 50;
            Assert.That(state.Count, Is.EqualTo(20));
        }

        [Test]
        public void LabState_Allowed_RespectsTheAliveCap()
        {
            var state = new LabState { Count = 5 };
            Assert.That(state.Allowed(18), Is.EqualTo(2));
            Assert.That(state.Allowed(20), Is.Zero);
            Assert.That(state.Allowed(0), Is.EqualTo(5));
        }

        [Test]
        public void CreatureLab_Spawn_FailsWithAReason_WhenTheCapIsReached()
        {
            CommandResult result = CreatureLab.Report("goblin", allowed: 0, spawned: 0, cancelled: false, cap: 20);
            Assert.That(result.Succeeded, Is.False);
            StringAssert.Contains("20", result.Message);
        }

        [Test]
        public void CreatureLab_Spawn_FailsWithAReason_WhenTheGateHasNoGround()
        {
            CommandResult result = CreatureLab.Report("goblin", allowed: 3, spawned: 0, cancelled: true, cap: 20);
            Assert.That(result.Succeeded, Is.False);
            StringAssert.Contains("walkable", result.Message);
        }

        [Test]
        public void CreatureLab_Spawn_ReportsHowManyCame()
        {
            CommandResult result = CreatureLab.Report("goblin", allowed: 3, spawned: 3, cancelled: false, cap: 20);
            Assert.That(result.Succeeded, Is.True);
            StringAssert.Contains("3 goblin", result.Message);
        }

        [Test]
        public void CreatureLab_Cap_CountsSpawnsStillOnTheirWay()
        {
            Assert.That(CreatureLab.AliveForCap(registered: 6, labAlive: 20), Is.EqualTo(20), "queued members count");
            Assert.That(CreatureLab.AliveForCap(registered: 9, labAlive: 3), Is.EqualTo(9), "enemies from elsewhere count too");
        }

        [Test]
        public void ClipCycle_PlaysEachClipInOrder()
        {
            var cycle = new ClipCycle(new[] { 1f, 2f }, 0.5f);
            Assert.That(cycle.At(0.2f), Is.EqualTo((0, 0.2f)).Using(Approx));
            Assert.That(cycle.At(1.7f), Is.EqualTo((1, 0.2f)).Using(Approx));
        }

        [Test]
        public void ClipCycle_WrapsAfterTheLast()
        {
            var cycle = new ClipCycle(new[] { 1f, 2f }, 0.5f);
            Assert.That(cycle.At(4.2f), Is.EqualTo((0, 0.2f)).Using(Approx));
        }

        [Test]
        public void ClipCycle_HoldsTheLastFrameDuringThePause()
        {
            var cycle = new ClipCycle(new[] { 1f, 2f }, 0.5f);
            Assert.That(cycle.At(1.3f), Is.EqualTo((0, 1f)).Using(Approx));
        }

        [Test]
        public void Unfreeze_ResumesEnemiesOneAfterAnother()
        {
            float[] delays = { EnemyManager.ResumeDelay(0, 4), EnemyManager.ResumeDelay(1, 4), EnemyManager.ResumeDelay(2, 4), EnemyManager.ResumeDelay(3, 4) };
            Assert.That(delays, Is.Unique, "two enemies resuming together swing together");
            Assert.That(delays, Is.All.InRange(0f, EnemyManager.UnfreezeSpread));
        }

        // A* multiplies an agent's speed by its transform scale: a 2.5x boss (or a 1.15x elite) must still move at its stat.
        [Test]
        public void ScaledBody_StillMovesAtItsSpeedStat()
        {
            Assert.That(EnemyMover.AgentSpeed(5f, 2.5f) * 2.5f, Is.EqualTo(5f).Within(1e-4f));
            Assert.That(EnemyMover.AgentSpeed(3f, 1f), Is.EqualTo(3f));
        }

        [Test]
        public void Fight_Won_SaysHowLongItTookAndHealthLeft()
        {
            string summary = CreatureLab.Summary("Boar", won: true, seconds: 23.4f, health: 55f, maxHealth: 100f);
            StringAssert.Contains("Boar down in 23 s", summary);
            StringAssert.Contains("55/100", summary);
            StringAssert.Contains("lab.again", summary);
        }

        [Test]
        public void Fight_Lost_SaysWhoWonAndHowToGoAgain()
        {
            string summary = CreatureLab.Summary("Boar", won: false, seconds: 9.6f, health: 0f, maxHealth: 100f);
            StringAssert.Contains("Boar won", summary);
            StringAssert.Contains("lab.again", summary);
        }

        [Test]
        public void FightSpot_FacesTheGate()
        {
            Assert.That(CreatureLab.YawTowards(Vector3.zero, new Vector3(0f, 0f, 10f)), Is.EqualTo(0f).Within(0.01f));
            Assert.That(CreatureLab.YawTowards(Vector3.zero, new Vector3(10f, 5f, 0f)), Is.EqualTo(90f).Within(0.01f));
        }

        static readonly System.Comparison<(int, float)> Approx = (a, b) =>
            a.Item1 == b.Item1 && System.Math.Abs(a.Item2 - b.Item2) < 1e-4f ? 0 : 1;
    }
}
