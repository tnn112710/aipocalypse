using System;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.PlayerSystem;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What enemies hear (one listener for all of them). A gunshot within an enemy's HearingRange (× the shot's loudness, which
    // a suppressor lowers) makes it search roughly where the shot came from, whichever way it was fired; within CloseShotShare
    // of that reach it runs there. A shot whose line passes close to it (ShotAtRadius: a bullet flying past, an impact beside
    // it) makes it run there too. The player's steps carry a share of HearingRange (sprinting far, walking
    // near, sneaking not at all). None of it gives the player away: the enemy still has to spot them (EnemyBrain).
    public sealed class EnemyHearing : IInitializable, ITickable, IDisposable
    {
        // Height on the body the shot's line is measured to (about the chest).
        const float BodyHeight = 1.1f;
        // Metres per second under which the player counts as standing still (no steps heard).
        const float StillSpeed = 0.5f;

        readonly EnemyRegistry _enemies;
        readonly ISubscriber<ShotFired> _shots;
        readonly PlayerRegistry _players;
        readonly EnemySystemSettings _settings;
        IDisposable _subscription;
        float _nextStep;
        Vector3 _lastPosition;
        IPlayer _lastPlayer;

        public EnemyHearing(EnemyRegistry enemies, ISubscriber<ShotFired> shots, PlayerRegistry players, EnemySystemSettings settings)
        {
            _enemies = enemies;
            _shots = shots;
            _players = players;
            _settings = settings;
        }

        public void Initialize() => _subscription = _shots.Subscribe(OnShot);

        public void Dispose() => _subscription?.Dispose();

        public void Tick()
        {
            float now = Time.time;
            if (now < _nextStep || _settings == null)
                return;
            float interval = _settings.StepNoiseInterval;
            _nextStep = now + interval;
            IPlayer player = _players.Current;
            if (player == null || player.IgnoredByEnemies)
            {
                _lastPlayer = null;
                return;
            }
            Vector3 position = player.Transform.position;
            bool moved = _lastPlayer == player && FlatMath.SqrDistance(position, _lastPosition) >= StillSpeed * interval * StillSpeed * interval;
            _lastPlayer = player;
            _lastPosition = position;
            if (!moved)
                return;
            float noise = StepNoise(player.IsSprinting, player.IsCrouching, _settings);
            if (noise <= 0f)
                return;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyBrain enemy = _enemies[i];
                EnemyDefinition definition = enemy.Definition;
                if (enemy.IsDead || definition == null || enemy.Senses.Alerted)
                    continue;
                float reach = definition.HearingRange * noise;
                if ((enemy.transform.position - position).sqrMagnitude <= reach * reach)
                    enemy.Senses.Hear(position, urgent: false);
            }
        }

        // Share of HearingRange the player's steps carry.
        public static float StepNoise(bool sprinting, bool crouching, EnemySystemSettings settings) =>
            crouching ? settings.CrouchNoise : sprinting ? settings.SprintNoise : settings.WalkNoise;

        void OnShot(ShotFired shot)
        {
            Vector3 from = shot.Source != null ? shot.Source.transform.position : shot.Position;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyBrain enemy = _enemies[i];
                EnemyDefinition definition = enemy.Definition;
                if (enemy.IsDead || definition == null)
                    continue;
                Vector3 at = enemy.transform.position + Vector3.up * BodyHeight;
                if (IsShotAt(at, shot, definition.ShotAtRadius))
                    enemy.Senses.Provoke(shot.Source);
                else if (Hears(at, shot, definition.HearingRange))
                    enemy.Senses.Hear(from, urgent: IsClose(at, shot, definition.HearingRange, _settings != null ? _settings.CloseShotShare : 0f));
            }
        }

        // Whether a body at `at` hears the shot (within `hearing` × loudness) or is shot at (its line passes within `shotAt`).
        public static bool Reacts(Vector3 at, in ShotFired shot, float hearing, float shotAt) => Hears(at, shot, hearing) || IsShotAt(at, shot, shotAt);

        public static bool Hears(Vector3 at, in ShotFired shot, float hearing)
        {
            float reach = hearing * shot.Loudness;
            return (at - shot.Position).sqrMagnitude <= reach * reach;
        }

        // Heard from close by: within `closeShare` of the shot's reach.
        public static bool IsClose(Vector3 at, in ShotFired shot, float hearing, float closeShare) => Hears(at, shot, hearing * closeShare);

        public static bool IsShotAt(Vector3 at, in ShotFired shot, float shotAt)
        {
            if (shotAt <= 0f || shot.Range <= 0f || shot.Direction.sqrMagnitude < 0.0001f)
                return false;
            Vector3 direction = shot.Direction.normalized;
            float along = Mathf.Clamp(Vector3.Dot(at - shot.Position, direction), 0f, shot.Range);
            return (at - (shot.Position + direction * along)).sqrMagnitude <= shotAt * shotAt;
        }
    }
}
