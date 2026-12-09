using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.PlayerSystem;
using MessagePipe;
using Unity.Profiling;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Footsteps of the registered enemies, once a frame on scaled time: each walking enemy within its kind's FootstepRange of
    // the player steps per stride, all together at most MaxFootstepsPerSecond (the walk starts at a rotating index, so the
    // cap is shared fairly). A heavy kind's steps also shake the ground (EnemyDefinition.StepShake: GroundShook).
    public sealed class EnemySoundManager : ITickable
    {
        static readonly ProfilerMarker Steps = new("Aipocalypse.EnemySoundManager.Steps");
        readonly EnemyRegistry _enemies;
        readonly EnemySystemSettings _settings;
        readonly PlayerRegistry _players;
        readonly IPublisher<GroundShook> _shook;
        float _allowance;
        int _start;

        public EnemySoundManager(EnemyRegistry enemies, EnemySystemSettings settings, PlayerRegistry players, IPublisher<GroundShook> shook)
        {
            _enemies = enemies;
            _settings = settings;
            _players = players;
            _shook = shook;
        }

        public void Tick() => Advance(Time.deltaTime);

        public void Advance(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;
            IPlayer player = _players.Current;
            Vector3 listener = player != null ? player.Transform.position : default;
            _allowance = Mathf.Min(_allowance + _settings.MaxFootstepsPerSecond * deltaTime, _settings.MaxFootstepsPerSecond);
            using (Steps.Auto())
            {
                int count = _enemies.Count;
                _start = count > 0 ? (_start + 1) % count : 0;
                for (int n = 0; n < count; n++)
                {
                    int i = (_start + n) % count;
                    EnemyVoice voice = _enemies[i].Voice;
                    EnemySoundSet sounds = voice?.Sounds;
                    if (sounds == null)
                        continue;
                    float range = sounds.FootstepRange;
                    bool audible = player != null && FlatMath.SqrDistance(_enemies[i].transform.position, listener) <= range * range;
                    if (!voice.Walk(audible))
                        continue;
                    // A heavy step shakes the ground whether or not its sound fits the budget.
                    EnemyDefinition kind = _enemies[i].Definition;
                    if (audible && kind != null && kind.StepShake > 0f)
                        _shook?.Publish(new GroundShook(_enemies[i].transform.position, kind.StepShake, kind.StepShakeRadius));
                    if (_allowance < 1f)
                        continue;
                    _allowance -= 1f;
                    voice.Step();
                }
            }
        }
    }
}
