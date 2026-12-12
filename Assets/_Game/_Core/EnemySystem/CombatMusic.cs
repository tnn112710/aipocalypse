using MB13.Aipocalypse.Core.AudioSystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using Ami.BroAudio;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Music for a fight (user, 2026-12-11): a loop that fades in when an enemy hunts the player, louder the more of them
    // (EnemySystemSettings.CombatMusic*), and fades out a few seconds after the last one is dead or gone. A central tick, a
    // few times a second.
    public sealed class CombatMusic : ITickable, System.IDisposable
    {
        const float Interval = 0.25f;

        readonly EnemyRegistry _enemies;
        readonly PlayerRegistry _players;
        readonly AudioService _audio;
        readonly EnemySystemSettings _settings;
        IAudioPlayer _music;
        float _nextCheck;
        float _calmSince = float.NegativeInfinity;
        float _volume = -1f;

        public CombatMusic(EnemyRegistry enemies, PlayerRegistry players, AudioService audio, EnemySystemSettings settings)
        {
            _enemies = enemies;
            _players = players;
            _audio = audio;
            _settings = settings;
        }

        // How loud for `hunting` enemies: 0 for none, CombatMusicLow for one, 1 from CombatMusicFullAt.
        public static float Volume(int hunting, float low, int fullAt) =>
            hunting <= 0 ? 0f : fullAt <= 1 ? 1f : Mathf.Lerp(low, 1f, (hunting - 1f) / (fullAt - 1f));

        void ITickable.Tick()
        {
            if (_settings == null || Time.time < _nextCheck)
                return;
            if (!_settings.CombatMusicOn || !_settings.CombatMusic.IsValid())
            {
                if (_music != null)
                    Stop(_settings.CombatMusicFadeOut);
                return;
            }
            _nextCheck = Time.time + Interval;
            IPlayer player = _players?.Current;
            int hunting = player != null && !player.IsDead ? Hunting(player.Transform.position) : 0;
            float target = Volume(hunting, _settings.CombatMusicLow, _settings.CombatMusicFullAt);
            if (target > 0f)
            {
                _calmSince = float.NegativeInfinity;
                if (_music == null || !_music.IsActive)
                {
                    _music = _audio.Start(_settings.CombatMusic, 0f, 0f);
                    _volume = 0f;
                }
                if (!Mathf.Approximately(target, _volume))
                {
                    _audio.SetVolume(_music, target, _settings.CombatMusicFadeIn);
                    _volume = target;
                }
                return;
            }
            if (_music == null)
                return;
            if (float.IsNegativeInfinity(_calmSince))
                _calmSince = Time.time;
            if (Time.time - _calmSince >= _settings.CombatMusicCalmDelay)
                Stop(_settings.CombatMusicFadeOut);
        }

        int Hunting(Vector3 at)
        {
            float range = _settings.CombatMusicRange * _settings.CombatMusicRange;
            int count = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyBrain enemy = _enemies[i];
                Vector3 offset = enemy.transform.position - at;
                if (enemy.Senses.Alerted && !enemy.IsDead && offset.sqrMagnitude <= range)
                    count++;
            }
            return count;
        }

        void Stop(float fadeOut)
        {
            _audio.Stop(_music, fadeOut);
            _music = null;
            _volume = -1f;
        }

        public void Dispose()
        {
            if (_music != null)
                Stop(0f);
        }
    }
}
