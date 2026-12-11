using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.UI;
using MB13.Aipocalypse.Core.WeaponSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    // The fight-feel rules as plain functions: search state, attack cooldowns, gunshot power (hit stop, point blank), tumbles,
    // bodies found, close shots, suppressors, the HUD's bar and heartbeat timing.
    public sealed class FightRulesTests
    {
        readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);
            _created.Clear();
        }

        T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        [Test]
        public void Search_AFreshOneStares_ARunningOneOnlyMovesTheSpot()
        {
            var search = new EnemySearch();
            search.Begin(new Vector3(1f, 0f, 0f), urgent: false, now: 10f, time: 8f, stare: 1f);
            Assert.IsTrue(search.IsActive(17f));
            Assert.IsFalse(search.IsActive(18.5f), "ends after its time");
            Assert.AreEqual(11f, search.StareUntil, 1e-4f);
            search.Begin(new Vector3(5f, 0f, 0f), urgent: true, now: 12f, time: 8f, stare: 3f);
            Assert.AreEqual(11f, search.StareUntil, 1e-4f, "a new noise during a search doesn't stare again");
            Assert.AreEqual(new Vector3(5f, 0f, 0f), search.LastKnown);
            Assert.AreEqual(2, search.Version);
            search.Begin(Vector3.zero, urgent: false, now: 13f, time: 8f, stare: 1f);
            Assert.IsTrue(search.Urgent, "a search stays urgent once it was");
            search.Found();
            Assert.IsFalse(search.IsActive(13f));
            Assert.AreEqual(0f, search.StareUntil);
        }

        [Test]
        public void Search_GivingUpComesBackOnce_TheRecheckPlansNoOther()
        {
            var search = new EnemySearch();
            search.Begin(new Vector3(3f, 0f, 3f), false, 0f, 5f, 0f);
            search.GiveUp(5f, comeBack: true, delay: 10f);
            Assert.IsFalse(search.TakeRecheck(14f, true, out _), "not due yet");
            Assert.IsTrue(search.TakeRecheck(15f, true, out Vector3 spot));
            Assert.AreEqual(new Vector3(3f, 0f, 3f), spot);
            Assert.IsTrue(search.Rechecking);
            search.Begin(spot, false, 15f, 5f, 0f);
            search.GiveUp(20f, comeBack: true, delay: 10f);
            Assert.IsFalse(search.TakeRecheck(40f, true, out _), "the recheck itself plans no other");
            search.GiveUp(40f, comeBack: true, delay: 1f);
            Assert.IsFalse(search.TakeRecheck(41f, canSearch: false, out _), "busy: the recheck is dropped");
            Assert.IsFalse(search.TakeRecheck(50f, true, out _));
        }

        [Test]
        public void Cooldowns_LostAttacksNeverReady_APhaseKeepsOnlyItsOwn()
        {
            var melee = Asset<MeleeSettings>();
            melee.Attacks = new List<EnemyAttack> { new() { Name = "Swipe" }, new() { Name = "Charge" }, new() { Name = "Slam" } };
            var cooldowns = new AttackCooldowns();
            cooldowns.Reset(3);
            Assert.IsTrue(cooldowns.IsReady(0, 0f));
            cooldowns.Use(0, 5f);
            Assert.IsFalse(cooldowns.IsReady(0, 4f));
            Assert.IsTrue(cooldowns.IsReady(0, 5f));
            cooldowns.Lose(new[] { "Charge" }, melee);
            Assert.IsFalse(cooldowns.IsReady(1, 1000f), "a lost attack never comes back this life");
            cooldowns.Gate(melee, new List<string> { "Swipe", "Charge" }, now: 2f);
            Assert.IsTrue(cooldowns.IsReady(0, 2f), "an allowed attack is ready by the phase's start");
            Assert.IsFalse(cooldowns.IsReady(1, 1000f), "the phase can't give back a lost attack");
            Assert.IsFalse(cooldowns.IsReady(2, 1000f), "outside the phase's list");
            cooldowns.Reset(3);
            Assert.IsTrue(cooldowns.IsReady(1, 0f), "a new life has them all");
        }

        [Test]
        public void ShotFrame_PelletsAddUpInOneFrame_AndPointBlankOnlyOnce()
        {
            var settings = Asset<EnemyReactionSettings>();
            var shooter = new GameObject("Shooter");
            _created.Add(shooter);
            var frame = new ShotFrame();
            var pellet = new DamageInfo(5f, DamageType.Gunshot, Vector3.zero, default, shooter, stagger: 0.36f);
            for (int i = 0; i < 8; i++)
                frame.Add(pellet, 1);
            Assert.AreEqual(2.88f, frame.Power, 1e-3f);
            Assert.IsTrue(frame.TryPointBlank(pellet, new Vector3(2f, 0f, 0f), settings), "a full blast from 2 m");
            Assert.IsFalse(frame.TryPointBlank(pellet, new Vector3(2f, 0f, 0f), settings), "once a frame");
            frame.Add(pellet, 2);
            Assert.AreEqual(0.36f, frame.Power, 1e-3f, "a new frame starts over");
            Assert.IsFalse(ShotFrame.IsPointBlank(2.88f, 16f, settings), "4 m is past PointBlankRange");
            settings.PointBlank = false;
            Assert.IsFalse(ShotFrame.IsPointBlank(2.88f, 1f, settings), "switched off");
        }

        [Test]
        public void HitStop_GrowsWithThePower_UpToItsMax()
        {
            var settings = Asset<EnemyReactionSettings>();
            Assert.AreEqual(0f, ShotFrame.HitStop(1f, settings), "a light round adds nothing");
            Assert.Greater(ShotFrame.HitStop(2.4f, settings), ShotFrame.HitStop(1.5f, settings), "a Desert Eagle freezes longer than a rifle");
            Assert.AreEqual(settings.HitStopPowerMax, ShotFrame.HitStop(50f, settings), 1e-4f);
            settings.WeaponHitStop = false;
            Assert.AreEqual(0f, ShotFrame.HitStop(50f, settings));
        }

        [Test]
        public void Tumble_OnlyHeavyKills_AndHeavierKindsNeedMore()
        {
            var settings = Asset<EnemyReactionSettings>();
            Assert.AreEqual(0f, DeathTumble.Lift(DeathTumble.KillPower(1.5f, 0.5f), settings), "a rifle round on a medium kind");
            Assert.Greater(DeathTumble.Lift(DeathTumble.KillPower(2.88f, 0.5f), settings), 0f, "a shotgun blast on a medium kind");
            Assert.AreEqual(0f, DeathTumble.Lift(DeathTumble.KillPower(2.88f, 0.15f), settings), "the same blast on a heavy kind");
            Assert.AreEqual(0f, DeathTumble.KillPower(10f, 0f), "a boss never");
            Assert.AreEqual(settings.TumbleMaxLift, DeathTumble.Lift(100f, settings), 1e-4f);
            settings.Tumble = false;
            Assert.AreEqual(0f, DeathTumble.Lift(5f, settings));
        }

        [Test]
        public void Bodies_AreSeenInRangeAndInTheViewCone()
        {
            Assert.IsTrue(CorpseWatch.Sees(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 15f), 20f, 130f, 2.5f));
            Assert.IsFalse(CorpseWatch.Sees(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 25f), 20f, 130f, 2.5f), "too far");
            Assert.IsFalse(CorpseWatch.Sees(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -10f), 20f, 130f, 2.5f), "behind it");
            Assert.IsTrue(CorpseWatch.Sees(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -2f), 20f, 130f, 2.5f), "felt right behind");
        }

        [Test]
        public void CloseShots_AreTheNearShareOfTheReach_SuppressorsShrinkIt()
        {
            var shot = new ShotFired(Vector3.zero, null, 1f, Vector3.back, 100f);
            Assert.IsTrue(EnemyHearing.IsClose(new Vector3(0f, 0f, 11f), shot, 30f, 0.4f), "11 m from a shot fired the other way");
            Assert.IsFalse(EnemyHearing.IsClose(new Vector3(0f, 0f, 13f), shot, 30f, 0.4f));
            Assert.IsTrue(EnemyHearing.Hears(new Vector3(0f, 0f, 25f), shot, 30f), "heard whichever way it was fired");
            var suppressed = new ShotFired(Vector3.zero, null, 0.35f, Vector3.back, 100f);
            Assert.IsFalse(EnemyHearing.Hears(new Vector3(0f, 0f, 12f), suppressed, 30f), "a suppressed rifle carries 10.5 m");
            Assert.IsFalse(EnemyHearing.IsClose(new Vector3(0f, 0f, 5f), suppressed, 30f, 0.4f));
        }

        [Test]
        public void Suppressors_CutTheirShotsReachBy50To75Percent()
        {
            int found = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AttachmentDefinition", new[] { "Assets/_Game/Content" }))
            {
                var part = AssetDatabase.LoadAssetAtPath<AttachmentDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (part == null || part.Slot != GunSlot.Muzzle || !part.HidesFlash)
                    continue;
                found++;
                Assert.That(part.Loudness, Is.InRange(0.25f, 0.5f), part.name);
            }
            Assert.Greater(found, 0, "no suppressor found");
        }

        [Test]
        public void VoiceBudget_CapsLinesPerSecond_CuesAlwaysPlay()
        {
            var budget = new EnemyVoiceBudget(3f);
            Assert.IsTrue(budget.TryTake(10f) && budget.TryTake(10f) && budget.TryTake(10f), "a second's worth at once");
            Assert.IsFalse(budget.TryTake(10f), "then it's spent");
            Assert.IsTrue(budget.TryTake(10f, cue: true), "a wind-up growl or death cry still plays");
            Assert.IsFalse(budget.TryTake(10.3f), "it owes the cue first");
            Assert.IsTrue(budget.TryTake(11f), "refilled at 3 a second");
            Assert.IsTrue(new EnemyVoiceBudget(0f).TryTake(0f), "0 = no cap");
        }

        [Test]
        public void AwarenessIcon_OnScreenStays_OffScreenPinsToTheEdge()
        {
            var size = new Vector2(1920f, 1080f);
            Assert.AreEqual(new Vector2(500f, 400f), EnemyAwarenessHud.Pin(new Vector3(500f, 400f, 10f), size, 70f));
            Vector2 right = EnemyAwarenessHud.Pin(new Vector3(5000f, 540f, 10f), size, 70f);
            Assert.AreEqual(1850f, right.x, 0.01f, "off the right: pinned inside the right edge");
            Assert.AreEqual(540f, right.y, 0.01f);
            Vector2 behind = EnemyAwarenessHud.Pin(new Vector3(1460f, 540f, -10f), size, 70f);
            Assert.Less(behind.x, 960f, "behind and to the right on the flipped image: pinned on the left");
            Assert.AreEqual(70f, behind.x, 0.01f);
        }

        [Test]
        public void SuppressorTiers_GetQuieter()
        {
            float Loudness(string name) => AssetDatabase.LoadAssetAtPath<AttachmentDefinition>(
                $"Assets/_Game/Content/Weapons/_Shared/Attachments/{name}/{name}.asset").Loudness;
            Assert.That(Loudness("Suppressor2"), Is.LessThan(Loudness("Suppressor")));
            Assert.That(Loudness("Suppressor3"), Is.LessThan(Loudness("Suppressor2")));
        }

        [Test]
        public void HealthBars_ShowAfterAHitThenFade_AndShrinkWithDistance()
        {
            Assert.AreEqual(1f, EnemyHealthBarsHud.Alpha(2f, 6f, 1f));
            Assert.AreEqual(0.5f, EnemyHealthBarsHud.Alpha(5.5f, 6f, 1f), 1e-4f);
            Assert.AreEqual(0f, EnemyHealthBarsHud.Alpha(6.5f, 6f, 1f));
            Assert.AreEqual(1f, EnemyHealthBarsHud.Scale(4f, 6f, 0.3f));
            Assert.AreEqual(0.5f, EnemyHealthBarsHud.Scale(12f, 6f, 0.3f), 1e-4f);
            Assert.AreEqual(0.3f, EnemyHealthBarsHud.Scale(100f, 6f, 0.3f), 1e-4f);
        }

        [Test]
        public void Heartbeat_LastsAfterTheLastHit_ThenFadesOut()
        {
            var style = Asset<LowHealthStyle>();
            style.BeatFor = 6f;
            style.BeatFade = 2f;
            Assert.AreEqual(1f, style.Danger(1f));
            Assert.AreEqual(0.5f, style.Danger(5f), 1e-4f);
            Assert.AreEqual(0f, style.Danger(7f));
        }
    }
}
