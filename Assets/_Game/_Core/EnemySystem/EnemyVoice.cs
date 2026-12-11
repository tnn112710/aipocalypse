using Ami.BroAudio;
using MB13.Aipocalypse.Core.AudioSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // One enemy's sounds from its kind's EnemySoundSet (none = silent), rate-limited so a volley or a crowd doesn't stack
    // cries. Footsteps are counted here and played by EnemySoundManager.
    public sealed class EnemyVoice
    {
        // A jump farther than this between two steps is a teleport or a respawn, not walking.
        const float MaxStep = 3f;

        readonly AudioService _audio;
        readonly Transform _body;
        readonly EnemyVoiceBudget _budget;
        EnemySoundSet _sounds;
        float _nextHurt;
        float _nextShout;
        float _nextSuspicious;
        float _walked;
        Vector3 _lastPosition;

        // `budget` null: no shared cap (tests).
        public EnemyVoice(AudioService audio, Transform body, EnemyVoiceBudget budget = null)
        {
            _audio = audio;
            _body = body;
            _budget = budget;
        }

        public EnemySoundSet Sounds => _sounds;

        // On every activation.
        public void Reset(EnemySoundSet sounds)
        {
            _sounds = sounds;
            _nextHurt = 0f;
            _nextShout = 0f;
            _nextSuspicious = 0f;
            _walked = 0f;
            _lastPosition = _body.position;
        }

        // The swing's whoosh, and its attack cry by chance unless it already growled a warning (`warned`).
        public void Swing(bool warned = false)
        {
            if (_sounds == null)
                return;
            _audio.PlayAt(_sounds.Swing, _body.position);
            if (!warned && Random.value < _sounds.AttackVoiceChance)
                Speak(_sounds.Attack);
        }

        // The warning growl as it winds up a blow: always, so the player can hear one coming from behind.
        public void Warn()
        {
            if (_sounds != null)
                Speak(_sounds.Attack, cue: true);
        }

        // Any other sound of its kind (a ranged wind-up, a launch), at the body.
        public void Play(Ami.BroAudio.SoundID sound) => _audio.PlayAt(sound, _body.position);

        public void Impact(Vector3 point)
        {
            if (_sounds != null)
                _audio.PlayAt(_sounds.Impact, point);
        }

        public void Hurt()
        {
            if (_sounds == null || Time.time < _nextHurt)
                return;
            _nextHurt = Time.time + _sounds.HurtCooldown;
            Speak(_sounds.Hurt);
        }

        public void Death()
        {
            if (_sounds != null)
                Speak(_sounds.Death, cue: true);
        }

        // A fresh search starting: a questioning call, now and then.
        public void Suspicious()
        {
            if (_sounds == null || Time.time < _nextSuspicious)
                return;
            _nextSuspicious = Time.time + _sounds.SuspiciousCooldown;
            Speak(_sounds.Suspicious);
        }

        // Found a body: the call to the others (it stands in for the questioning call).
        public void Alarm()
        {
            if (_sounds == null)
                return;
            _nextSuspicious = Time.time + _sounds.SuspiciousCooldown;
            Speak(_sounds.Alarm);
        }

        public void Shout()
        {
            if (_sounds == null || Time.time < _nextShout)
                return;
            _nextShout = Time.time + _sounds.ShoutCooldown;
            Speak(_sounds.Shout);
        }

        // Counts the distance walked since the last call while `audible`; true when a stride is complete.
        public bool Walk(bool audible)
        {
            Vector3 position = _body.position;
            float moved = Mathf.Sqrt(FlatMath.SqrDistance(position, _lastPosition));
            _lastPosition = position;
            if (_sounds == null || !audible || moved > MaxStep)
            {
                _walked = 0f;
                return false;
            }
            _walked += moved;
            if (_walked < _sounds.StrideLength)
                return false;
            _walked %= _sounds.StrideLength;
            return true;
        }

        // A voice line through the shared budget (EnemyVoiceBudget).
        void Speak(SoundID sound, bool cue = false)
        {
            if (!sound.IsValid() || (_budget != null && !_budget.TryTake(Time.time, cue)))
                return;
            _audio.PlayAt(sound, _body.position);
        }

        public void Step() => _audio.PlayAt(_sounds.Footstep, _body.position);
    }
}
