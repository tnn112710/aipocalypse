namespace MB13.Aipocalypse.Core
{
    public enum SpamResult { Heard, Ignored, Annoyed }

    // Presses that come too often (a whistle spammed at the dog or a robot): `count` within `window` seconds annoy the listener
    // for `annoyedTime`, and it ignores presses until then. Plain C#, times passed in.
    public sealed class SpamGuard
    {
        readonly Streak _presses = new(8);

        public float AnnoyedUntil { get; private set; } = float.NegativeInfinity;

        public bool Annoyed(float now) => now < AnnoyedUntil;

        public SpamResult Press(float now, int count, float window, float annoyedTime)
        {
            if (Annoyed(now))
                return SpamResult.Ignored;
            if (_presses.Add(now, window) < count)
                return SpamResult.Heard;
            _presses.Clear();
            AnnoyedUntil = now + annoyedTime;
            return SpamResult.Annoyed;
        }

        // No longer annoyed; earlier presses still count.
        public void Forgive() => AnnoyedUntil = float.NegativeInfinity;

        // No longer annoyed, and earlier presses forgotten.
        public void Reset()
        {
            Forgive();
            _presses.Clear();
        }
    }
}
