using MB13.Aipocalypse.Core.PlayerSystem;
using Unity.Profiling;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Ticks the registered enemies' Manual trees time-sliced on scaled time: each is visited about every ThinkInterval seconds,
    // round-robin, at most MaxThinksPerFrame visits a frame; enemies past FarThinkDistance from the player think only every
    // FarThinkInterval of their visits. An enemy removed mid-tick makes the swapped-in one wait a turn. Each visit also sets
    // its detail level (130; EnemyBrain.Detail): far ones look for the player less often and skip cosmetic work.
    public sealed class EnemyManager : ITickable
    {
        static readonly ProfilerMarker Think = new("Aipocalypse.EnemyManager.Think");
        readonly EnemyRegistry _enemies;
        readonly EnemySystemSettings _settings;
        readonly PlayerRegistry _players;
        float _owed;
        float _clock;
        int _cursor;
        bool _frozen;

        public EnemyManager(EnemyRegistry enemies, EnemySystemSettings settings, PlayerRegistry players)
        {
            _enemies = enemies;
            _settings = settings;
            _players = players;
        }

        public void Tick() => Advance(Time.deltaTime);

        // Testing (enemy.freeze, the Creature Lab): while frozen no tree thinks, and freezing stops every enemy where it stands
        // and drops what it was doing (EnemyBrain.Freeze). Enemies that arrive while frozen don't think either.
        public bool Frozen
        {
            get => _frozen;
            set
            {
                if (_frozen == value)
                    return;
                _frozen = value;
                // Both ways: a swing begun just before the freeze must not land after it either. Unfreezing staggers when
                // each thinks again, or every enemy in reach swings on the same frame.
                for (int i = 0; i < _enemies.Count; i++)
                    _enemies[i].Freeze(value ? 0f : ResumeDelay(i, _enemies.Count));
            }
        }

        // Seconds over which unfrozen enemies start thinking again, one after another.
        public const float UnfreezeSpread = 0.6f;

        public static float ResumeDelay(int index, int count) => count <= 1 ? 0f : UnfreezeSpread * index / count;

        public void Advance(float deltaTime)
        {
            int count = _enemies.Count;
            if (count == 0 || _frozen)
            {
                _owed = 0f;
                return;
            }
            _clock += deltaTime;
            for (int i = 0; i < count; i++)
            {
                EnemyBrain brain = _enemies[i];
                EnemyMover mover = brain.Mover;
                // A far body's turned model isn't seen: it isn't turned.
                if (mover != null && brain.Detail < 2 && mover.KeepsFacing)
                    mover.TickFacing(deltaTime);
            }
            // Owed visits carry over (fractions at low counts, the rest when capped) but never more than one round.
            _owed = Mathf.Min(_owed + count * deltaTime / Mathf.Max(0.001f, _settings.ThinkInterval), count);
            int visits = Mathf.Min((int)_owed, Mathf.Max(1, _settings.MaxThinksPerFrame));
            _owed -= visits;
            IPlayer player = _players.Current;
            float far = player != null ? _settings.FarThinkDistance : 0f;
            Vector3 eye = player != null ? player.Transform.position : default;
            using (Think.Auto())
            {
                // Bounded by the live count too: a tree that removes others mustn't get the survivors ticked twice.
                for (int i = 0; i < visits && i < _enemies.Count; i++)
                {
                    if (_cursor >= _enemies.Count)
                        _cursor = 0;
                    EnemyBrain enemy = _enemies[_cursor++];
                    float next = enemy.NextThinkAt;
                    float sqrDistance = (enemy.transform.position - eye).sqrMagnitude;
                    enemy.Detail = player != null ? DetailAt(sqrDistance, _settings) : 0;
                    if (!ThinksNow(sqrDistance, far, _clock, ref next, _settings.FarThinkInterval))
                        continue;
                    enemy.NextThinkAt = next;
                    enemy.Think();
                }
            }
        }

        // Its detail level `sqrDistance` from the player: 0 full, 1 mid (past MidDetailDistance), 2 far (past FarDetailDistance).
        public static int DetailAt(float sqrDistance, EnemySystemSettings settings)
        {
            if (settings == null || !settings.DetailLevels)
                return 0;
            float mid = settings.MidDetailDistance, far = settings.FarDetailDistance;
            return sqrDistance > far * far ? 2 : sqrDistance > mid * mid ? 1 : 0;
        }

        // Whether an enemy `sqrDistance` from the player thinks on this visit: always when it's within `far` metres (0 = no
        // limit), else only once `clock` reaches `next`, which then moves `interval` on.
        public static bool ThinksNow(float sqrDistance, float far, float clock, ref float next, float interval)
        {
            if (far <= 0f || sqrDistance <= far * far)
                return true;
            if (clock < next)
                return false;
            next = clock + interval;
            return true;
        }
    }
}
