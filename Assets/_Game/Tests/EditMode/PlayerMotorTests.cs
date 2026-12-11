using System.Collections.Generic;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.PlayerSystem.Defaults;
using NUnit.Framework;
using UnityEngine;

namespace MB13.Aipocalypse.Tests
{
    // A real CharacterController moved through edit-mode physics: drops and landings as fall damage sees them.
    public class PlayerMotorTests
    {
        const float Frame = 1f / 60f;
        // Away from whatever scene is open, so its colliders can't get in the way.
        static readonly Vector3 Far = new(1000f, 1000f, 1000f);

        readonly List<Object> _created = new();
        readonly List<LandingInfo> _landings = new();
        PlayerMotor _motor;
        CharacterController _controller;

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);
            _created.Clear();
            _landings.Clear();
        }

        GameObject Box(Vector3 position, Vector3 scale, Quaternion rotation)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetPositionAndRotation(Far + position, rotation);
            box.transform.localScale = scale;
            _created.Add(box);
            return box;
        }

        void CreatePlayer(Vector3 feet)
        {
            var body = new GameObject("Player");
            _created.Add(body);
            body.transform.position = Far + feet;
            _controller = body.AddComponent<CharacterController>();
            _controller.height = 1.8f;
            _controller.radius = 0.35f;
            _controller.center = new Vector3(0f, 0.9f, 0f);
            var tuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            _created.Add(tuning);
            _motor = new PlayerMotor(_controller, tuning, new BaseStats(), new Stamina(100f, 1f, 0.3f));
            _motor.Landed += _landings.Add;
            body.AddComponent<ControllerHitRelay>().Motor = _motor;
            Physics.SyncTransforms();
        }

        void RunUntilStableGround(int maxFrames)
        {
            for (int i = 0; i < maxFrames; i++)
            {
                _motor.Tick(default, Frame);
                if (i > 5 && _motor.IsGrounded && !_motor.IsOnSteepSlope && _landings.Count > 0)
                    return;
            }
        }

        [Test]
        public void Fall_LandsOnce_WithTheDropHeight()
        {
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f), Quaternion.identity);
            CreatePlayer(new Vector3(0f, 6f, 0f));

            RunUntilStableGround(300);

            Assert.AreEqual(1, _landings.Count);
            Assert.AreEqual(6f, _landings[0].DropHeight, 0.2f);
        }

        [Test]
        public void SlidingDownASteepSlope_CountsAsAFall_ToTheFlatGroundBelow()
        {
            const float angle = 60f;
            Box(new Vector3(0f, -0.5f, -10f), new Vector3(30f, 1f, 40f), Quaternion.identity);
            // A ramp rising towards +z from the ground at z = 0, steeper than the controller's slope limit.
            Quaternion tilt = Quaternion.Euler(-angle, 0f, 0f);
            Vector3 along = tilt * Vector3.forward;
            Vector3 normal = tilt * Vector3.up;
            Box(along * 10f - normal * 0.25f, new Vector3(6f, 0.5f, 20f), tilt);
            Vector3 surface = along * 14f;
            CreatePlayer(surface + normal * 0.3f);
            Assert.Greater(angle, _controller.slopeLimit);

            RunUntilStableGround(600);

            Assert.IsTrue(_motor.IsGrounded && !_motor.IsOnSteepSlope, "reached the flat ground");
            Assert.AreEqual(1, _landings.Count, "touching the slope isn't a landing; reaching flat ground is");
            Assert.Greater(_landings[0].DropHeight, surface.y - 1f, "the whole slide counts for fall damage");
        }

        // Ground under the origin and a player standing on it, settled.
        void StandOnGround()
        {
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            CreatePlayer(new Vector3(0f, 0.1f, 0f));
            RunUntilStableGround(120);
            Assert.IsTrue(_motor.IsGrounded, "settled on the ground");
        }

        void Run(PlayerIntent intent, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                _motor.Tick(intent, Frame);
                intent.Crouch = false;
                intent.Jump = false;
            }
        }

        static PlayerIntent Forward(bool sprint = false) => new() { Move = Vector2.up, Sprint = sprint };

        [Test]
        public void Crouch_ShrinksTheCapsuleFromTheTop_AndKeepsTheFeet()
        {
            StandOnGround();
            float feet = _controller.transform.position.y;

            Run(new PlayerIntent { Crouch = true }, 30);

            Assert.IsTrue(_motor.IsCrouching);
            Assert.Less(_controller.height, 1.8f);
            Assert.AreEqual(_controller.height * 0.5f, _controller.center.y, 0.001f, "capsule bottom stays at the feet");
            Assert.AreEqual(feet, _controller.transform.position.y, 0.05f);
            Assert.AreEqual(1.8f - _controller.height, _motor.CrouchEyeDrop, 0.001f, "eye fully down after the transition");

            Run(new PlayerIntent { Crouch = true }, 30);

            Assert.IsFalse(_motor.IsCrouching);
            Assert.AreEqual(1.8f, _controller.height, 0.001f);
            Assert.AreEqual(0f, _motor.CrouchEyeDrop, 0.001f);
        }

        [Test]
        public void Crouched_MovesAtCrouchSpeed_AndDoesNotSprint()
        {
            StandOnGround();
            Run(new PlayerIntent { Crouch = true }, 1);

            Run(Forward(), 120);

            Assert.IsTrue(_motor.IsCrouching);
            Assert.IsFalse(_motor.IsSprinting);
            Assert.AreEqual(_motor.CrouchSpeed, _motor.HorizontalVelocity.magnitude, 0.1f);
            Assert.Less(_motor.CrouchSpeed, _motor.WalkSpeed);
        }

        [Test]
        public void CrouchingWhileSprinting_StaysDown_UntilSprintIsPressedAgain()
        {
            StandOnGround();
            Run(Forward(sprint: true), 30);
            Assert.IsTrue(_motor.IsSprinting);

            PlayerIntent crouch = Forward(sprint: true);
            crouch.Crouch = true;
            Run(crouch, 30);
            Assert.IsTrue(_motor.IsCrouching, "the held sprint key doesn't stand it back up");
            Assert.IsFalse(_motor.IsSprinting);

            Run(Forward(), 2);
            Run(Forward(sprint: true), 30);

            Assert.IsFalse(_motor.IsCrouching, "a fresh sprint press stands up");
            Assert.IsTrue(_motor.IsSprinting);
        }

        [Test]
        public void Jump_WhileCrouched_OnlyStandsUp_AndTheNextPressJumps()
        {
            StandOnGround();
            Run(new PlayerIntent { Crouch = true }, 10);
            int jumps = 0;
            _motor.Jumped += () => jumps++;

            Run(new PlayerIntent { Jump = true }, 10);

            Assert.IsFalse(_motor.IsCrouching);
            Assert.AreEqual(0, jumps, "the press isn't kept in the jump buffer either");

            Run(new PlayerIntent { Jump = true }, 1);

            Assert.AreEqual(1, jumps);
        }

        [Test]
        public void UnderALowCeiling_CrouchStaysDown_AndJumpAndSprintDoNothing()
        {
            StandOnGround();
            Run(new PlayerIntent { Crouch = true }, 10);
            // A slab whose underside is 1.4 m up: room for the crouched capsule, not the standing one.
            Box(new Vector3(0f, 1.65f, 0f), new Vector3(6f, 0.5f, 6f), Quaternion.identity);
            Physics.SyncTransforms();
            int jumps = 0;
            _motor.Jumped += () => jumps++;

            Run(new PlayerIntent { Crouch = true }, 5);
            Run(new PlayerIntent { Jump = true }, 5);
            Run(Forward(sprint: true), 5);

            Assert.IsTrue(_motor.IsCrouching);
            Assert.AreEqual(0, jumps, "a blocked jump isn't kept for later either");
            Assert.IsFalse(_motor.IsSprinting);
            Assert.IsFalse(_motor.TryStand());
        }

        [Test]
        public void Overloaded_CrawlsAndNeitherSprintsNorJumps()
        {
            StandOnGround();
            _motor.Overloaded = true;
            _motor.LoadSpeedMultiplier = 0.15f;
            int jumps = 0;
            _motor.Jumped += () => jumps++;

            Run(new PlayerIntent { Jump = true }, 5);
            Run(Forward(sprint: true), 120);

            Assert.AreEqual(0, jumps);
            Assert.IsFalse(_motor.IsSprinting);
            Assert.AreEqual(_motor.WalkSpeed * 0.15f, _motor.HorizontalVelocity.magnitude, 0.05f, "below the slowdown floor: the crawl wins");
        }

        [Test]
        public void Overloaded_StackedSlowdownsNeverGoUnderTheCrawl()
        {
            StandOnGround();
            _motor.Overloaded = true;
            _motor.LoadSpeedMultiplier = 0.15f;
            _motor.SpeedMultiplier = 0.5f;

            Run(new PlayerIntent { Move = Vector2.down }, 120);

            Assert.AreEqual(_motor.WalkSpeed * 0.15f, _motor.HorizontalVelocity.magnitude, 0.05f, "backward and aiming: still the plain crawl");
        }

        [Test]
        public void Overloaded_InWaterOrMud_CrawlsSlowerStill()
        {
            StandOnGround();
            _motor.Overloaded = true;
            _motor.LoadSpeedMultiplier = 0.15f;
            _motor.GroundMultiplier = 0.5f;

            Run(Forward(), 120);

            Assert.AreEqual(_motor.WalkSpeed * 0.15f * 0.5f, _motor.HorizontalVelocity.magnitude, 0.05f, "the footing slows the crawl too");
        }

        [Test]
        public void Overloaded_EachFreshSprintOrJumpPressIsRefused()
        {
            StandOnGround();
            _motor.Overloaded = true;
            _motor.LoadSpeedMultiplier = 0.15f;
            int refused = 0;
            _motor.LoadRefused += () => refused++;

            Run(Forward(sprint: true), 30);
            Assert.AreEqual(1, refused, "holding sprint is one press");
            Run(Forward(), 2);
            Run(Forward(sprint: true), 5);
            Assert.AreEqual(2, refused, "a fresh press");
            Run(new PlayerIntent { Jump = true }, 1);
            Run(default, 20);
            Assert.AreEqual(3, refused, "a jump press, once");
        }

        [Test]
        public void NotOverloaded_SprintAndJumpAreNotRefused()
        {
            StandOnGround();
            int refused = 0;
            _motor.LoadRefused += () => refused++;

            Run(Forward(sprint: true), 10);
            Run(new PlayerIntent { Jump = true }, 1);
            Run(default, 60);

            Assert.AreEqual(0, refused);
        }

        [TestCase(0.9f, 3f, 0.15f, 0.45f, 0.45f)] // overloaded walk with every slowdown: the crawl
        [TestCase(3f, 3f, 0.15f, 0.45f, 0.45f)] // overloaded walk, nothing else: the crawl
        [TestCase(0.9f, 1.5f, 0.15f, 0.45f, 0.225f)] // overloaded crouch: slower than the crawl, kept
        [TestCase(0.9f, 3f, 0.6f, 0.45f, 0.54f)] // heavy: the other slowdowns still count
        [TestCase(0.9f, 3f, 1f, 0.45f, 0.9f)] // light: untouched
        public void LoadedSpeed_FloorsAtTheCrawlOrTheLoadedGait(float slowed, float gait, float load, float crawl, float expected)
        {
            Assert.AreEqual(expected, PlayerMotor.LoadedSpeed(slowed, gait, load, crawl), 1e-4f);
        }

        [Test]
        public void HeavyLoad_SlowsTheWalk()
        {
            StandOnGround();
            _motor.LoadSpeedMultiplier = 0.8f;

            Run(Forward(), 120);

            Assert.AreEqual(_motor.WalkSpeed * 0.8f, _motor.HorizontalVelocity.magnitude, 0.05f);
        }

        [Test]
        public void Crouch_InTheAir_IsIgnored()
        {
            CreatePlayer(new Vector3(0f, 20f, 0f));

            Run(new PlayerIntent { Crouch = true }, 1);

            Assert.IsFalse(_motor.IsCrouching);
        }

        [Test]
        public void Teleport_StandsUp()
        {
            StandOnGround();
            Run(new PlayerIntent { Crouch = true }, 30);

            _motor.Teleport(Far + new Vector3(5f, 0.1f, 5f), Quaternion.identity);

            Assert.IsFalse(_motor.IsCrouching);
            Assert.AreEqual(1.8f, _controller.height, 0.001f);
            Assert.AreEqual(0f, _motor.CrouchEyeDrop, 0.001f);
        }
    
        [Test]
        public void Knock_ThrowsTheBodyBack_AndAHardOneKnocksItDown()
        {
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            CreatePlayer(new Vector3(0f, 0.05f, 0f));
            RunUntilStableGround(300);

            Assert.IsFalse(_motor.Knock(Vector3.forward * 40f), "an arrow's push (0.5 m/s) is ignored");
            Vector3 start = _controller.transform.position;
            Assert.IsFalse(_motor.Knock(Vector3.forward * 160f), "2 m/s throws, but doesn't knock down");
            Assert.IsFalse(_motor.KnockedDown);
            for (int i = 0; i < 30; i++)
                _motor.Tick(default, Frame);
            Assert.That(_controller.transform.position.z - start.z, Is.GreaterThan(0.2f), "thrown along the push");

            start = _controller.transform.position;
            Assert.IsTrue(_motor.Knock(Vector3.back * 480f), "6 m/s (a tackle) knocks down");
            Assert.IsTrue(_motor.KnockedDown);
            var forward = new PlayerIntent { Move = Vector2.up };
            for (int i = 0; i < 30; i++)
                _motor.Tick(forward, Frame);
            Assert.That(_controller.transform.position.z, Is.LessThan(start.z - 0.5f), "down, it can't walk against the throw");
            for (int i = 0; i < 60; i++)
                _motor.Tick(default, Frame);
            Assert.IsFalse(_motor.KnockedDown, "up again after KnockdownTime");
        }

        [Test]
        public void Dodge_StepsTheWayItMoves_OrBack_ForItsStamina_ThenWaits()
        {
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            CreatePlayer(new Vector3(0f, 0.05f, 0f));
            RunUntilStableGround(300);
            var tuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            _created.Add(tuning);
            Vector3 start = _controller.transform.position;
            _motor.Tick(new PlayerIntent { Dodge = true, Move = Vector2.right }, Frame);
            Assert.IsTrue(_motor.Dodging);
            for (int i = 0; i < 30; i++)
                _motor.Tick(default, Frame);
            float moved = _controller.transform.position.x - start.x;
            Assert.That(moved, Is.EqualTo(tuning.DodgeDistance).Within(0.4f), "a dodge to the right covers its distance");
            Assert.IsFalse(_motor.Dodging);

            start = _controller.transform.position;
            _motor.Tick(new PlayerIntent { Dodge = true }, Frame);
            Assert.IsFalse(_motor.Dodging, "within its cooldown nothing happens");
            for (int i = 0; i < 30; i++)
                _motor.Tick(default, Frame);
            _motor.Tick(new PlayerIntent { Dodge = true }, Frame);
            for (int i = 0; i < 30; i++)
                _motor.Tick(default, Frame);
            Assert.That(_controller.transform.position.z - start.z, Is.LessThan(-tuning.DodgeDistance * 0.7f), "no direction held: back");
        }
}
}
