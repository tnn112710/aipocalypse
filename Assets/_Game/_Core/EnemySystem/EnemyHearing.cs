using System;
using MB13.Aipocalypse.Core.Events;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Gunshots reach the enemies (one subscriber for all of them): an enemy within its HearingRange (× the shot's loudness)
    // hears it, and one the shot's line passes close to (ShotAtRadius: a bullet flying past, an impact beside it) knows it
    // is shot at, however far away. Either way it is provoked (EnemyBrain.Provoke) and hunts the shooter.
    public sealed class EnemyHearing : IInitializable, IDisposable
    {
        // Height on the body the shot's line is measured to (about the chest).
        const float BodyHeight = 1.1f;

        readonly EnemyRegistry _enemies;
        readonly ISubscriber<ShotFired> _shots;
        IDisposable _subscription;

        public EnemyHearing(EnemyRegistry enemies, ISubscriber<ShotFired> shots)
        {
            _enemies = enemies;
            _shots = shots;
        }

        public void Initialize() => _subscription = _shots.Subscribe(OnShot);

        public void Dispose() => _subscription?.Dispose();

        void OnShot(ShotFired shot)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyBrain enemy = _enemies[i];
                EnemyDefinition definition = enemy.Definition;
                if (enemy.IsDead || definition == null)
                    continue;
                if (Reacts(enemy.transform.position + Vector3.up * BodyHeight, shot, definition.HearingRange, definition.ShotAtRadius))
                    enemy.Provoke(shot.Source);
            }
        }

        // Whether a body at `at` hears the shot (within `hearing` × loudness) or is shot at (its line passes within `shotAt`).
        public static bool Reacts(Vector3 at, in ShotFired shot, float hearing, float shotAt)
        {
            float reach = hearing * shot.Loudness;
            if ((at - shot.Position).sqrMagnitude <= reach * reach)
                return true;
            if (shotAt <= 0f || shot.Range <= 0f || shot.Direction.sqrMagnitude < 0.0001f)
                return false;
            Vector3 direction = shot.Direction.normalized;
            float along = Mathf.Clamp(Vector3.Dot(at - shot.Position, direction), 0f, shot.Range);
            return (at - (shot.Position + direction * along)).sqrMagnitude <= shotAt * shotAt;
        }
    }
}
