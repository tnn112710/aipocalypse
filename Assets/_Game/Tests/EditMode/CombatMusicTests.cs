using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;

namespace MB13.Aipocalypse.Tests
{
    public sealed class CombatMusicTests
    {
        [Test]
        public void Volume_GrowsWithTheEnemiesHunting_UpToFull()
        {
            Assert.That(CombatMusic.Volume(0, 0.45f, 4), Is.EqualTo(0f), "silent with none");
            Assert.That(CombatMusic.Volume(1, 0.45f, 4), Is.EqualTo(0.45f).Within(1e-4f), "low with one");
            Assert.That(CombatMusic.Volume(4, 0.45f, 4), Is.EqualTo(1f).Within(1e-4f), "full at four");
            Assert.That(CombatMusic.Volume(9, 0.45f, 4), Is.EqualTo(1f).Within(1e-4f), "no louder past full");
            Assert.That(CombatMusic.Volume(2, 0.45f, 4), Is.GreaterThan(0.45f).And.LessThan(1f));
        }
    }
}
