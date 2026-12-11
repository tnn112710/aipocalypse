using System;
using System.Collections.Generic;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // When each of a kind's attacks (MeleeSettings.Attacks, by index) is ready again, on the caller's clock, and the ones it
    // can't make: lost with a broken part (BreakablePart), or left out of a boss's current phase. Those are never ready.
    public sealed class AttackCooldowns
    {
        float[] _ready = Array.Empty<float>();
        readonly HashSet<string> _lost = new();

        // Time each attack is off its cooldown (AttackChoice).
        public IReadOnlyList<float> ReadyTimes => _ready;

        // A new life with `count` attacks, all ready, none lost.
        public void Reset(int count)
        {
            if (_ready.Length != count)
                _ready = new float[count];
            else
                Array.Clear(_ready, 0, count);
            _lost.Clear();
        }

        public bool IsReady(int index, float now) => index >= _ready.Length || now >= _ready[index];

        public void Use(int index, float readyAt)
        {
            if (index < _ready.Length)
                _ready[index] = readyAt;
        }

        public bool IsLost(string attack) => attack != null && _lost.Contains(attack);

        // Loses the attacks named for the rest of its life.
        public void Lose(IReadOnlyList<string> names, MeleeSettings melee)
        {
            if (names == null)
                return;
            foreach (string name in names)
                _lost.Add(name);
            if (melee == null)
                return;
            for (int i = 0; i < melee.Attacks.Count && i < _ready.Length; i++)
                if (_lost.Contains(melee.Attacks[i].Name))
                    _ready[i] = float.PositiveInfinity;
        }

        // A boss phase began: only the attacks it names (all when it names none) and none it lost; the allowed ones are ready
        // by `now` at the latest.
        public void Gate(MeleeSettings melee, IReadOnlyList<string> phaseAttacks, float now)
        {
            if (melee == null)
                return;
            for (int i = 0; i < melee.Attacks.Count && i < _ready.Length; i++)
            {
                string name = melee.Attacks[i].Name;
                bool allowed = (phaseAttacks == null || phaseAttacks.Count == 0 || Contains(phaseAttacks, name)) && !_lost.Contains(name);
                _ready[i] = allowed ? Math.Min(_ready[i], now) : float.PositiveInfinity;
            }
        }

        static bool Contains(IReadOnlyList<string> list, string name)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == name)
                    return true;
            return false;
        }
    }
}
