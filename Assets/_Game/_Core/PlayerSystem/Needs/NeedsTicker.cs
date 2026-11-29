using System;
using System.Collections.Generic;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.WorldTimeSystem;
using MessagePipe;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.PlayerSystem.Needs
{
    // Scene service: advances the active player's needs by the game time that passes (the world clock's speed, a sleep skip
    // included; jumps don't count), telling sanity where the player is (darkness, the nearest safe light, comfort nearby).
    // Resets the hours awake when a sleep ends (SleepStageChanged); PlayerComforted adds sanity. Without a WorldClock nothing drains.
    public sealed class NeedsTicker : ITickable, IDisposable
    {
        readonly PlayerRegistry _players;
        readonly IReadOnlyList<SafeLight> _lights;
        readonly ComfortSources _comforts;
        readonly WorldClock _clock;
        readonly IDisposable _subscriptions;
        bool _asleep;

        public NeedsTicker(PlayerRegistry players, IReadOnlyList<SafeLight> lights, ComfortSources comforts, ISubscriber<PlayerComforted> comforted,
            ISubscriber<SleepStageChanged> sleep, IObjectResolver resolver)
        {
            _players = players;
            _lights = lights;
            _comforts = comforts;
            resolver.TryResolve(out _clock);
            _subscriptions = DisposableBag.Create(comforted.Subscribe(OnComforted), sleep.Subscribe(OnSleepStage));
        }

        public void Tick() => Advance(Time.deltaTime);

        public void Advance(float deltaTime)
        {
            IPlayer player = _players.Current;
            PlayerNeeds needs = player?.Part<PlayerNeeds>();
            if (needs == null || player.IsDead || _clock == null || deltaTime <= 0f)
                return;
            needs.Advance(_clock.HoursPerSecond * deltaTime, _asleep, Exposure(player));
        }

        void OnSleepStage(SleepStageChanged change)
        {
            _asleep = change.Asleep;
            if (change.Waking)
                _players.Current?.Part<PlayerNeeds>()?.OnWoke();
        }

        public SanityInput Exposure(IPlayer player)
        {
            Vector3 position = player.Transform.position;
            float outside = SafeLight.DistanceOutside(position, _lights);
            return new SanityInput(player.Darkness, outside, outside <= 0f, _comforts.Near(position));
        }

        void OnComforted(PlayerComforted comfort) => _players.Current?.Part<PlayerNeeds>()?.Comfort(comfort.Sanity);

        public void Dispose() => _subscriptions.Dispose();
    }
}
