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
            CommandResult result = CreatureLab.Report("kobold", allowed: 0, spawned: 0, cancelled: false, cap: 20);
            Assert.That(result.Succeeded, Is.False);
            StringAssert.Contains("20", result.Message);
        }

        [Test]
        public void CreatureLab_Spawn_FailsWithAReason_WhenTheGateHasNoGround()
        {
            CommandResult result = CreatureLab.Report("kobold", allowed: 3, spawned: 0, cancelled: true, cap: 20);
            Assert.That(result.Succeeded, Is.False);
            StringAssert.Contains("walkable", result.Message);
        }

        [Test]
        public void CreatureLab_Spawn_ReportsHowManyCame()
        {
            CommandResult result = CreatureLab.Report("kobold", allowed: 3, spawned: 3, cancelled: false, cap: 20);
            Assert.That(result.Succeeded, Is.True);
            StringAssert.Contains("3 kobold", result.Message);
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

        // A drop off a ledge takes about a free fall's time (plus the hop), never instant, never floaty.
        [Test]
        public void Drop_TakesAboutAFreeFall()
        {
            Assert.That(EnemyMover.DropTime(3f), Is.EqualTo(Mathf.Sqrt(2f * 3f / 9.81f) + 0.2f).Within(0.01f));
            Assert.That(EnemyMover.DropTime(0f), Is.GreaterThanOrEqualTo(0.35f), "a step down still hops");
            Assert.That(EnemyMover.DropTime(30f), Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void Drop_ArcsFromStartToEnd_AboveTheStraightLine()
        {
            Vector3 start = new(0f, 3f, 0f), end = new(2f, 0f, 0f);
            Assert.That(EnemyMover.DropPoint(start, end, 0f), Is.EqualTo(start));
            Assert.That(EnemyMover.DropPoint(start, end, 1f), Is.EqualTo(end));
            Assert.That(EnemyMover.DropPoint(start, end, 0.2f).y, Is.GreaterThan(Vector3.Lerp(start, end, 0.2f).y), "it hops off, not slides");
        }

        // Pedestals (IFarInteractable) are used from twice the normal reach; anything else keeps its reach.
        [Test]
        public void FarInteractables_ReachTwiceAsFar_OthersDont()
        {
            Assert.That(MB13.Aipocalypse.Core.PlayerSystem.PlayerInteractor.InReach(4f, 2.5f, 2f, far: true), Is.True);
            Assert.That(MB13.Aipocalypse.Core.PlayerSystem.PlayerInteractor.InReach(4f, 2.5f, 2f, far: false), Is.False);
            Assert.That(MB13.Aipocalypse.Core.PlayerSystem.PlayerInteractor.InReach(5.5f, 2.5f, 2f, far: true), Is.False);
            Assert.That(MB13.Aipocalypse.Core.PlayerSystem.PlayerInteractor.InReach(2f, 2.5f, 2f, far: false), Is.True);
        }

        [Test]
        public void SpawnPoint_IsInTheFarHalf_AwayFromThePlayer()
        {
            var rolls = new System.Collections.Generic.Queue<float>(new[] { 0.5f, 0f, 0.9f, 0.9f });
            Vector3 player = new(0f, 0f, 5f);
            Vector3 point = CreatureLab.SpawnPoint(new Vector3(0f, 0f, 50f), new Vector2(100f, 100f), player, 25f, 5f, () => rolls.Count > 0 ? rolls.Dequeue() : 0.5f);
            Assert.That(point.z, Is.InRange(50f, 95f), "the half away from the open side");
            Assert.That(Vector3.Distance(point, player), Is.GreaterThanOrEqualTo(25f));
            Assert.That(point.x, Is.InRange(-45f, 45f));
        }

        [Test]
        public void SpawnPoint_TakesTheFarthestTry_WhenThePlayerStandsInTheFarHalf()
        {
            Vector3 player = new(0f, 0f, 75f);
            Vector3 point = CreatureLab.SpawnPoint(new Vector3(0f, 0f, 50f), new Vector2(100f, 100f), player, 200f, 5f, () => 0.5f);
            Assert.That(point.z, Is.InRange(50f, 95f));
        }

        static readonly System.Comparison<(int, float)> Approx = (a, b) =>
            a.Item1 == b.Item1 && System.Math.Abs(a.Item2 - b.Item2) < 1e-4f ? 0 : 1;
    }
}
