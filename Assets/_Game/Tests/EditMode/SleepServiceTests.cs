using System;
using System.Collections.Generic;
using MB13.Aipocalypse.Core.AudioSystem;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.SleepSystem;
using MB13.Aipocalypse.Core.WorldTimeSystem;
using MB13.Aipocalypse.Input;
using MessagePipe;
using NUnit.Framework;
using UnityEngine;
using VContainer;
using Object = UnityEngine.Object;

namespace MB13.Aipocalypse.Tests
{
    public sealed class SleepServiceTests
    {
        IObjectResolver _resolver;
        SleepService _sleep;
        InputService _input;
        Bed _bed;
        ClockSettings _clockSettings;
        SleepSettings _settings;
        IDisposable _subscription;
        readonly List<SleepStageChanged> _stages = new();

        [SetUp]
        public void SetUp()
        {
            _clockSettings = ScriptableObject.CreateInstance<ClockSettings>();
            _clockSettings.StartHour = 7f;
            _settings = ScriptableObject.CreateInstance<SleepSettings>();
            // No sequences and instant fades: every Tick moves one stage on.
            _settings.FadeOut = 0f;
            _settings.SkipSeconds = 0f;
            _settings.FadeIn = 0f;

            var builder = new ContainerBuilder();
            builder.RegisterMessagePipe();
            builder.RegisterInstance(new ControlSettings());
            builder.Register<InputService>(Lifetime.Singleton);
            builder.Register<AudioService>(Lifetime.Singleton);
            builder.RegisterInstance(_clockSettings);
            builder.Register<WorldClock>(Lifetime.Singleton);
            builder.RegisterInstance(_settings);
            builder.Register<SleepService>(Lifetime.Singleton);
            _resolver = builder.Build();
            _input = _resolver.Resolve<InputService>();
            _sleep = _resolver.Resolve<SleepService>();
            _stages.Clear();
            _subscription = _resolver.Resolve<ISubscriber<SleepStageChanged>>().Subscribe(_stages.Add);
            _bed = new GameObject("Bed").AddComponent<Bed>();
        }

        [TearDown]
        public void TearDown()
        {
            _subscription.Dispose();
            _resolver.Dispose();
            Object.DestroyImmediate(_bed.gameObject);
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_clockSettings);
        }

        [Test]
        public void DyingWhileChoosing_ClosesTheClockAndGivesTheInputBack()
        {
            var player = new FakePlayer();
            Assert.IsTrue(_sleep.Begin(_bed, player));
            Assert.IsTrue(_input.IsUIRequested, "the wake-up clock takes the input");

            player.IsDead = true;
            _sleep.Tick();

            Assert.AreEqual(SleepStage.None, _sleep.Stage);
            Assert.IsFalse(_input.IsUIRequested, "a death mustn't leave gameplay input locked");
        }

        [Test]
        public void Dispose_MidSleep_OnlyGivesTheInputBack()
        {
            var player = new FakePlayer();
            _sleep.Begin(_bed, player);
            _sleep.Confirm();
            player.InSequence = true;

            _sleep.Dispose();

            Assert.IsFalse(_input.IsUIRequested);
            Assert.AreEqual(0, player.Teleports, "a scene unload never touches the (maybe destroyed) player");
        }

        [Test]
        public void AFullSleep_AnnouncesAsleepThenWakingOnce()
        {
            var player = new FakePlayer();
            _sleep.Begin(_bed, player);
            _sleep.Confirm();
            for (int i = 0; i < 6 && _sleep.Stage != SleepStage.None; i++)
                _sleep.Tick();

            Assert.AreEqual(SleepStage.None, _sleep.Stage);
            Assert.That(_stages.FindAll(s => s.Asleep).Count, Is.EqualTo(1), "one Asleep stage");
            Assert.That(_stages.FindAll(s => s.Waking).Count, Is.EqualTo(1), "Waking announced once");
            Assert.That(_stages.FindIndex(s => s.Asleep), Is.LessThan(_stages.FindIndex(s => s.Waking)));
        }
    }
}
