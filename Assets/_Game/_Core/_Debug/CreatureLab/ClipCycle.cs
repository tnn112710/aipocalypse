using UnityEngine;

namespace MB13.Aipocalypse.Core.Debugging
{
    // A showcase's playlist: every clip once, in order, holding its last frame for `pause` seconds, then round again.
    public sealed class ClipCycle
    {
        readonly float[] _lengths;
        readonly float _pause;
        readonly float _total;

        public ClipCycle(float[] lengths, float pause)
        {
            _lengths = lengths;
            _pause = Mathf.Max(0f, pause);
            foreach (float length in lengths)
                _total += Mathf.Max(0.01f, length) + _pause;
        }

        // Which clip plays `elapsed` seconds in, and how far into it.
        public (int index, float time) At(float elapsed)
        {
            if (_lengths.Length == 0)
                return (0, 0f);
            float t = Mathf.Repeat(elapsed, _total);
            for (int i = 0; i < _lengths.Length; i++)
            {
                float length = Mathf.Max(0.01f, _lengths[i]);
                if (t < length + _pause)
                    return (i, Mathf.Min(t, length));
                t -= length + _pause;
            }
            int last = _lengths.Length - 1;
            return (last, _lengths[last]);
        }
    }
}
