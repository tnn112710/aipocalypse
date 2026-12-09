using MB13.Aipocalypse.Core.Combat;
using NUnit.Framework;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public class ArmorPlateTests
    {
        GameObject _go;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        ArmorPlate Plate(float health, GameObject visual)
        {
            _go = new GameObject("Plate", typeof(BoxCollider));
            _go.AddComponent<Hitbox>().Configure(HitZone.Armor, 0.2f, false);
            var plate = _go.AddComponent<ArmorPlate>();
            plate.Configure(health, visual);
            plate.Restore();
            return plate;
        }

        [Test]
        public void Absorb_TakesHitsUntilItBreaks_ThenHidesAndStopsCatchingHits()
        {
            var visual = new GameObject("Shield");
            ArmorPlate plate = Plate(100f, visual);
            visual.transform.SetParent(_go.transform);
            int broken = 0;
            plate.Broken += _ => broken++;
            Assert.That(plate.Absorb(60f), Is.False);
            Assert.That(plate.Intact, Is.True);
            Assert.That(plate.Absorb(60f), Is.True, "the second hit breaks it");
            Assert.That(broken, Is.EqualTo(1));
            Assert.That(plate.Intact, Is.False);
            Assert.That(visual.activeSelf, Is.False);
            Assert.That(_go.GetComponent<Collider>().enabled, Is.False);
            Assert.That(plate.Absorb(60f), Is.False, "a broken plate takes nothing more");
            plate.Restore();
            Assert.That(plate.Intact && visual.activeSelf && _go.GetComponent<Collider>().enabled, Is.True, "a new life brings it back");
        }

        [Test]
        public void OnHitbox_ScalesDamage_KeepsTheZone_AndTheStaggerPower()
        {
            var info = new DamageInfo(20f, DamageType.Gunshot, Vector3.zero, Vector3.forward * 1.5f, stagger: 1.4f);
            DamageInfo leg = info.OnHitbox(0.75f, false, HitZone.Limb);
            Assert.That(leg.Amount, Is.EqualTo(15f).Within(1e-4f));
            Assert.That(leg.Zone, Is.EqualTo(HitZone.Limb));
            Assert.That(leg.StaggerPower, Is.EqualTo(1.4f).Within(1e-4f));
            Assert.That(new DamageInfo(1f, DamageType.Melee, Vector3.zero, Vector3.forward * 6f).StaggerPower, Is.EqualTo(6f).Within(1e-4f),
                "no power of its own: the push decides");
        }
    }
}
