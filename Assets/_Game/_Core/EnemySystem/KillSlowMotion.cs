using System;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.TimeSystem;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // The fight's last kill lands in slow motion for a moment: when the player kills an enemy and none is left in play, time
    // runs at EnemySystemSettings.LastKillTimeScale for LastKillSlowTime real seconds (TimeService, released on its own tick).
    public sealed class KillSlowMotion : IStartable, ITickable, IDisposable
    {
        readonly ISubscriber<DamageDealt> _dealt;
        readonly EnemyRegistry _enemies;
        readonly TargetRegistry _targets;
        readonly TimeService _time;
        readonly EnemySystemSettings _settings;
        IDisposable _subscription;
        float _releaseAt = -1f;

        public KillSlowMotion(ISubscriber<DamageDealt> dealt, EnemyRegistry enemies, TargetRegistry targets, TimeService time, EnemySystemSettings settings)
        {
            _dealt = dealt;
            _enemies = enemies;
            _targets = targets;
            _time = time;
            _settings = settings;
        }

        void IStartable.Start() => _subscription = _dealt.Subscribe(OnDealt, e => e.Result.Killed && e.Target is EnemyBody);

        void OnDealt(DamageDealt hit)
        {
            // A dead enemy has already left the registry when its kill is published.
            if (_enemies.Count > 0 || _settings.LastKillTimeScale >= 1f || _settings.LastKillSlowTime <= 0f)
                return;
            GameObject player = _targets.Player != null ? _targets.Player.Transform.gameObject : null;
            if (player == null || hit.Info.Source != player)
                return;
            _time.Request(this, _settings.LastKillTimeScale);
            _releaseAt = Time.unscaledTime + _settings.LastKillSlowTime;
        }

        public void Tick()
        {
            if (_releaseAt >= 0f && Time.unscaledTime >= _releaseAt)
                Release();
        }

        void Release()
        {
            _releaseAt = -1f;
            _time.Release(this);
        }

        public void Dispose()
        {
            _subscription?.Dispose();
            if (_releaseAt >= 0f)
                Release();
        }
    }
}

