using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    public class StaggerMeterTests
    {
        StaggerProfile _profile;

        [SetUp]
        public void SetUp()
        {
            _profile = ScriptableObject.CreateInstance<StaggerProfile>();
            _profile.Recovery = 4f;
            _profile.CriticalMultiplier = 2f;
            _profile.FlinchAt = 1f;
            _profile.StaggerAt = 6f;
            _profile.StaggerTime = 0.8f;
            _profile.StaggerCooldown = 2f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_profile);

        [Test]
        public void Add_LightHitTwitches_StrongerFlinches()
        {
            var meter = new StaggerMeter(_profile);
            Assert.That(meter.Add(0.5f, false, 0f), Is.EqualTo(HitReaction.Twitch));
            Assert.That(meter.Add(0.6f, false, 0f), Is.EqualTo(HitReaction.Flinch), "0.5 + 0.6 passes FlinchAt");
        }

        [Test]
        public void Add_SustainedFireBuildsUpToAStagger_ThenTheMeterEmpties()
        {
            var meter = new StaggerMeter(_profile);
            HitReaction reaction = HitReaction.Twitch;
            int shots = 0;
            // An AK: 1.5 per bullet, 10 a second.
            for (; shots < 20 && reaction != HitReaction.Stagger; shots++)
                reaction = meter.Add(1.5f, false, shots * 0.1f);
            Assert.That(reaction, Is.EqualTo(HitReaction.Stagger));
            Assert.That(shots, Is.InRange(5, 6));
            Assert.That(meter.Value(shots * 0.1f), Is.Zero);
        }

        [Test]
        public void Value_DrainsAtTheRecoveryRate()
        {
            var meter = new StaggerMeter(_profile);
            meter.Add(5f, false, 1f);
            Assert.That(meter.Value(1.5f), Is.EqualTo(3f).Within(1e-4f));
            Assert.That(meter.Value(10f), Is.Zero);
            Assert.That(meter.Add(0.9f, false, 10f), Is.EqualTo(HitReaction.Twitch), "single taps fade away");
        }

        [Test]
        public void Add_CantStaggerAgainUntilTheCooldownIsOver_ButStillFlinches()
        {
            var meter = new StaggerMeter(_profile);
            Assert.That(meter.Add(10f, false, 0f), Is.EqualTo(HitReaction.Stagger));
            Assert.That(meter.Add(10f, false, 1f), Is.EqualTo(HitReaction.Flinch), "inside StaggerTime + StaggerCooldown");
            Assert.That(meter.Add(10f, false, 2.9f), Is.EqualTo(HitReaction.Stagger), "after 0.8 + 2 s");
        }

        [Test]
        public void Add_CriticalHitsCountByTheMultiplier()
        {
            var meter = new StaggerMeter(_profile);
            Assert.That(meter.Add(3f, true, 0f), Is.EqualTo(HitReaction.Stagger), "3 × 2 reaches StaggerAt");
        }

        [Test]
        public void Add_ImmuneTiersNeverTrigger()
        {
            _profile.Flinches = false;
            _profile.Staggers = false;
            var meter = new StaggerMeter(_profile);
            Assert.That(meter.Add(1000f, true, 0f), Is.EqualTo(HitReaction.Twitch));
        }

        [Test]
        public void WeightClasses_StaggerNoEarlierThanTheyFlinch()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:StaggerProfile", new[] { "Assets/_Game" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var profile = AssetDatabase.LoadAssetAtPath<StaggerProfile>(path);
                Assert.That(profile.StaggerAt, Is.GreaterThanOrEqualTo(profile.FlinchAt), path);
                Assert.That(profile.FlinchSlow, Is.InRange(0f, 1f), path);
            }
        }
    
        [Test]
        public void Add_LegHitPastStumbleAt_Stumbles_ThenWaitsItsCooldown()
        {
            _profile.StumbleAt = 2f;
            _profile.StumbleTime = 0.4f;
            _profile.StumbleCooldown = 1.5f;
            _profile.LimbMultiplier = 1.5f;
            var meter = new StaggerMeter(_profile);
            Assert.That(meter.Add(1f, HitZone.Limb, false, 0f), Is.EqualTo(HitReaction.Flinch), "1.5 is under StumbleAt");
            Assert.That(meter.Add(1f, HitZone.Limb, false, 0f), Is.EqualTo(HitReaction.Stumble), "3 passes it");
            Assert.That(meter.Add(1f, HitZone.Limb, false, 0.5f), Is.EqualTo(HitReaction.Flinch), "still in its cooldown");
            Assert.That(meter.Add(1f, HitZone.Body, false, 0f), Is.Not.EqualTo(HitReaction.Stumble), "only limbs stumble");
        }

        [Test]
        public void Add_ArmourHitsBuildLessThanBodyHits()
        {
            _profile.ArmorMultiplier = 0.5f;
            var armoured = new StaggerMeter(_profile);
            var bare = new StaggerMeter(_profile);
            armoured.Add(2f, HitZone.Armor, false, 0f);
            bare.Add(2f, HitZone.Body, false, 0f);
            Assert.That(armoured.Value(0f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(bare.Value(0f), Is.EqualTo(2f).Within(1e-4f));
        }

        [Test]
        public void ShotgunProfiles_StaggerLightKindsWithOneCloseBlast_ButNotHeavyOnes()
        {
            var light = AssetDatabase.LoadAssetAtPath<StaggerProfile>("Assets/_Game/Data/Enemies/Stagger/Light.asset");
            var heavy = AssetDatabase.LoadAssetAtPath<StaggerProfile>("Assets/_Game/Data/Enemies/Stagger/Heavy.asset");
            // A pump shotgun's nine pellets at 1.4 each, all landing.
            const float blast = 9 * 1.4f;
            Assert.That(new StaggerMeter(light).Add(blast, HitZone.Body, false, 0f), Is.EqualTo(HitReaction.Stagger));
            Assert.That(new StaggerMeter(heavy).Add(blast, HitZone.Body, false, 0f), Is.Not.EqualTo(HitReaction.Stagger));
            Assert.That(new StaggerMeter(heavy).Add(1f, HitZone.Body, false, 0f), Is.EqualTo(HitReaction.Flinch), "every AK round slows even a Knight");
        }
    }
}
