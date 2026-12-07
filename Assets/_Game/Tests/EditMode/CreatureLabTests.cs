using MB13.Aipocalypse.Core.Debugging;
using NUnit.Framework;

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

        static readonly System.Comparison<(int, float)> Approx = (a, b) =>
            a.Item1 == b.Item1 && System.Math.Abs(a.Item2 - b.Item2) < 1e-4f ? 0 : 1;
    }
}
