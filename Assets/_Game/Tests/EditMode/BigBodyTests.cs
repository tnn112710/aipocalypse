using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Events;
using NUnit.Framework;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    // The rules big enemies and bosses lean on: breakable parts, ground shake falloff, arena leashes.
    public sealed class BigBodyTests
    {
        [Test]
        public void BreakablePart_BreaksOnceItsCountRunsOut_AndRestoresEachLife()
        {
            var go = new GameObject("Horn", typeof(BoxCollider), typeof(Hitbox));
            var part = go.AddComponent<BreakablePart>();
            var visual = new GameObject("Mesh");
            part.Configure(100f, visual, new PartBreak { Stagger = 2f });
            int broken = 0;
            part.Broken += _ => broken++;
            Assert.IsFalse(part.Take(60f));
            Assert.IsTrue(part.Take(60f), "the second hit breaks it");
            Assert.IsFalse(part.Take(60f), "a broken part doesn't break again");
            Assert.That(broken, Is.EqualTo(1));
            Assert.IsTrue(part.IsBroken);
            Assert.IsFalse(visual.activeSelf, "its mesh hides");
            part.Restore();
            Assert.IsFalse(part.IsBroken);
            Assert.IsTrue(visual.activeSelf);
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(visual);
        }

        [Test]
        public void GroundShook_FadesToNothingAtItsRadius()
        {
            var step = new GroundShook(Vector3.zero, 0.4f, 20f);
            Assert.That(step.At(0f), Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(step.At(10f), Is.EqualTo(0.2f).Within(0.001f));
            Assert.That(step.At(25f), Is.Zero);
        }

        [Test]
        public void Leash_NeedsATerritory_AndClampsSearchesIntoIt()
        {
            var arena = new Bounds(Vector3.zero, new Vector3(20f, 10f, 20f));
            Assert.IsTrue(new SpawnOrders(null, territory: arena, leashed: true).Leashed);
            Assert.IsFalse(new SpawnOrders(null, leashed: true).Leashed, "no arena, no leash");
            Vector3 clamped = new SpawnOrders(null, territory: arena, leashed: true).ClampToTerritory(new Vector3(30f, 2f, -4f));
            Assert.That(clamped, Is.EqualTo(new Vector3(10f, 2f, -4f)));
        }
    }
}
