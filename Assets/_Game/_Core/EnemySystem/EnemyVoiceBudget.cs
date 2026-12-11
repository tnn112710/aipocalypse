namespace MB13.Aipocalypse.Core.EnemySystem
{
    // One allowance for every enemy's voice lines (cries, shouts, calls), refilled at MaxVoicesPerSecond and holding at most a
    // second's worth: a big fight speaks in turns instead of running out of BroAudio's tracks. Fight cues (the wind-up growl,
    // the death cry) always play but still use it up.
    public sealed class EnemyVoiceBudget
    {
        readonly float _perSecond;
        float _allowance;
        float _last = float.NegativeInfinity;

        // `perSecond` ≤ 0: no cap.
        public EnemyVoiceBudget(float perSecond)
        {
            _perSecond = perSecond;
            _allowance = perSecond;
        }

        // Whether a voice line may play at `now`; `cue` lines always may.
        public bool TryTake(float now, bool cue = false)
        {
            if (_perSecond <= 0f)
                return true;
            if (now > _last)
                _allowance = float.IsNegativeInfinity(_last) ? _perSecond : System.Math.Min(_perSecond, _allowance + (now - _last) * _perSecond);
            _last = System.Math.Max(_last, now);
            if (_allowance < 1f && !cue)
                return false;
            _allowance -= 1f;
            return true;
        }
    }
}
