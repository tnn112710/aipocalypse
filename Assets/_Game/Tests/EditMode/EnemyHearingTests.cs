using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Events;
using NUnit.Framework;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public sealed class EnemyHearingTests
    {
        static ShotFired Shot(float loudness = 1f) => new(Vector3.zero, null, loudness, Vector3.forward, 100f);

        [Test]
        public void Hearing_ReachesItsRangeScaledByLoudness()
        {
            Assert.IsTrue(EnemyHearing.Reacts(new Vector3(29f, 0f, -5f), Shot(), 30f, 0f), "a normal shot within range");
            Assert.IsFalse(EnemyHearing.Reacts(new Vector3(31f, 0f, -5f), Shot(), 30f, 0f), "out of range, not shot at");
            Assert.IsFalse(EnemyHearing.Reacts(new Vector3(20f, 0f, -5f), Shot(0.5f), 30f, 0f), "a suppressed shot carries half as far");
            Assert.IsFalse(EnemyHearing.Reacts(new Vector3(1f, 0f, -1f), Shot(), 0f, 0f), "deaf");
        }

        [Test]
        public void ShotAt_AlongTheShotsLineOnly_HoweverFar()
        {
            Assert.IsTrue(EnemyHearing.Reacts(new Vector3(2f, 0f, 80f), Shot(), 30f, 3f), "a bullet flying 2 m past it, 80 m away");
            Assert.IsFalse(EnemyHearing.Reacts(new Vector3(5f, 0f, 80f), Shot(), 30f, 3f), "5 m off the line");
            Assert.IsFalse(EnemyHearing.Reacts(new Vector3(0f, 0f, 104f), Shot(), 30f, 3f), "past the shot's range");
            Assert.IsFalse(EnemyHearing.Reacts(new Vector3(0f, 0f, -40f), Shot(), 30f, 3f), "behind the shooter");
            var unknown = new ShotFired(Vector3.zero, null, 1f);
            Assert.IsFalse(EnemyHearing.Reacts(new Vector3(0f, 0f, 50f), unknown, 30f, 3f), "a shot with no direction is only heard");
        }

        [Test]
        public void HeardAndShotAt_AreToldApart()
        {
            Assert.IsTrue(EnemyHearing.Hears(new Vector3(10f, 0f, 0f), Shot(), 30f));
            Assert.IsFalse(EnemyHearing.IsShotAt(new Vector3(10f, 0f, 0f), Shot(), 3f), "heard, the line is 10 m off");
            Assert.IsTrue(EnemyHearing.IsShotAt(new Vector3(1f, 0f, 10f), Shot(), 3f), "the line passes 1 m off");
        }
    }
}
