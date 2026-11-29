using System;
using System.Text.RegularExpressions;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Input;
using Cysharp.Threading.Tasks;
using MessagePipe;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace MB13.Aipocalypse.Tests
{
    public class PlayerRespawnFlowTests
    {
        IObjectResolver _resolver;
        PlayerRespawnFlow _flow;
        InputService _input;
        FakePlayer _player;
        UniTaskCompletionSource _fade;
        IDisposable _fadeHandler;

        [SetUp]
        public void SetUp()
        {
            var builder = new ContainerBuilder();
            builder.RegisterMessagePipe();
            builder.RegisterInstance(new ControlSettings());
            builder.Register<InputService>(Lifetime.Singleton);
            builder.Register<PlayerRegistry>(Lifetime.Singleton);
            builder.Register<PlayerRespawnFlow>(Lifetime.Singleton);
            _resolver = builder.Build();
            _input = _resolver.Resolve<InputService>();
            _flow = _resolver.Resolve<PlayerRespawnFlow>();
            _flow.Start();

            _player = new FakePlayer { IsDead = true };
            _resolver.Resolve<PlayerRegistry>().Register(_player);
            // A death screen fade that ignores the cancellation token.
            _fade = new UniTaskCompletionSource();
            _fadeHandler = _resolver.Resolve<IAsyncSubscriber<PlayerRespawnFading>>().Subscribe((_, _) => _fade.Task);
        }

        [TearDown]
        public void TearDown()
        {
            _fadeHandler.Dispose();
            _resolver.Dispose();
        }

        void DeathSequenceEnds() => _resolver.Resolve<IPublisher<PlayerDeathSequenceEnded>>().Publish(new PlayerDeathSequenceEnded(Vector3.zero));

        [Test]
        public void AfterTheFade_TakesTheUiAndMovesTheBodyToSpawn()
        {
            DeathSequenceEnds();
            Assert.AreEqual(RespawnStage.Fading, _flow.Stage);

            _fade.TrySetResult();

            Assert.AreEqual(RespawnStage.Ready, _flow.Stage);
            Assert.AreEqual(1, _player.MovedToSpawn);
            Assert.IsTrue(_input.IsUIRequested);
        }

        [Test]
        public void ThrowingRespawnSubscriber_IsLogged_AndTheFlowStillReachesReady()
        {
            using IDisposable throwing = _resolver.Resolve<IAsyncSubscriber<PlayerRespawning>>()
                .Subscribe((_, _) => throw new InvalidOperationException("respawn handler broke"));
            LogAssert.Expect(LogType.Exception, new Regex("respawn handler broke"));
            DeathSequenceEnds();

            _fade.TrySetResult();

            Assert.AreEqual(RespawnStage.Ready, _flow.Stage);
            Assert.IsTrue(_input.IsUIRequested);
        }

        [Test]
        public void ReviveDuringTheFade_EndsTheFlow_EvenIfTheFadeFinishesLater()
        {
            DeathSequenceEnds();

            _resolver.Resolve<IPublisher<PlayerRevived>>().Publish(new PlayerRevived(Vector3.zero));
            _fade.TrySetResult();

            Assert.AreEqual(RespawnStage.None, _flow.Stage);
            Assert.AreEqual(0, _player.MovedToSpawn, "a living player isn't teleported");
            Assert.IsFalse(_input.IsUIRequested, "gameplay input isn't left locked");
        }
    }
}
