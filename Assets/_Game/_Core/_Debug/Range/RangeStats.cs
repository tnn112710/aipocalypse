using UnityEngine;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The firing range board's numbers: shots, hits (every pellet), head hits, damage, and the damage per second of the current
    // string of fire. A string ends after Gap seconds without a shot or hit. Its DPS leaves out the damage that landed at its
    // first hit's moment: n volleys over n - 1 intervals, so steady fire reads damage per shot interval, reloads and misses
    // included.
    public sealed class RangeStats
    {
        public const float Gap = 3f;

        float _lastActivity = float.NegativeInfinity;
        float _firstHit = float.NaN;
        float _lastHit;
        float _firstDamage;
        float _stringDamage;

        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int HeadHits { get; private set; }
        public float Damage { get; private set; }
        public float Dps { get; private set; }
        public float BestDps { get; private set; }
        public float HitsPerShot => Shots > 0 ? (float)Hits / Shots : 0f;

        public void RecordShot(float time)
        {
            Continue(time);
            Shots++;
        }

        public void RecordHit(float time, float damage, bool head)
        {
            Continue(time);
            Hits++;
            if (head)
                HeadHits++;
            Damage += damage;
            _stringDamage += damage;
            if (float.IsNaN(_firstHit))
                _firstHit = time;
            if (Mathf.Approximately(time, _firstHit))
                _firstDamage += damage;
            _lastHit = time;
            Dps = _lastHit > _firstHit ? (_stringDamage - _firstDamage) / (_lastHit - _firstHit) : 0f;
            BestDps = Mathf.Max(BestDps, Dps);
        }

        public void Reset()
        {
            Shots = Hits = HeadHits = 0;
            Damage = Dps = BestDps = 0f;
            _lastActivity = float.NegativeInfinity;
            NewString();
        }

        void Continue(float time)
        {
            if (time - _lastActivity > Gap)
            {
                NewString();
                Dps = 0f;
            }
            _lastActivity = time;
        }

        void NewString()
        {
            _firstHit = float.NaN;
            _firstDamage = _stringDamage = 0f;
        }
    }
}
