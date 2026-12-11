using System.Collections.Generic;
using MB13.Aipocalypse.Core.Entities;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Who may start an attack on a target now (F3): each attack draws a token of its kind (melee, ranged, charge), at most
    // EnemySystemSettings' count of each are out on one target, two attacks never start within MinGap of each other, and after
    // a burst of attacks the target gets a breather. The rest circle and wait (ChaseTarget), so a group takes turns. A higher
    // rank refused its turn claims the next one (RanksGoFirst): lower ranks wait RankClaimTime, so the rank III acts first.
    public sealed class AttackDirector
    {
        struct Held
        {
            public ITargetable Target;
            public AttackToken Token;
            public int Cost;
        }

        sealed class Pressure
        {
            public readonly int[] Out = new int[3];
            public float LastStart = float.NegativeInfinity;
            // When the next melee or charge attack may start on this target (MeleeAttackGap after the last one).
            public float NextMelee = float.NegativeInfinity;
            public int Started;
            public float QuietUntil;
            // The highest rank refused a turn lately, and until when its claim holds lower ranks back.
            public int ClaimRank;
            public float ClaimUntil;
            public readonly Queue<float> Recent = new();
        }

        readonly EnemySystemSettings _settings;
        readonly Dictionary<object, Held> _held = new();
        readonly Dictionary<ITargetable, Pressure> _pressure = new();

        public AttackDirector(EnemySystemSettings settings) => _settings = settings;

        public bool Holds(object holder) => _held.ContainsKey(holder);

        public int Out(ITargetable target, AttackToken token) => target != null && _pressure.TryGetValue(target, out Pressure p) ? p.Out[(int)token] : 0;

        // True when `holder` may start an attack of `token` kind on `target` now (it then holds the token until Release). `cost`:
        // a heavy counts as 2.
        public bool TryTake(object holder, ITargetable target, AttackToken token, int cost, float now, int rank = 1)
        {
            if (target == null)
                return false;
            if (_held.TryGetValue(holder, out Held held) && ReferenceEquals(held.Target, target) && held.Token == token)
                return true;
            Release(holder);
            if (!_pressure.TryGetValue(target, out Pressure pressure))
                _pressure[target] = pressure = new Pressure();
            if (_settings.RanksGoFirst && rank < pressure.ClaimRank && now < pressure.ClaimUntil)
                return false;
            bool melee = token != AttackToken.Ranged;
            if (now < pressure.QuietUntil || now - pressure.LastStart < _settings.MinAttackGap || (melee && now < pressure.NextMelee)
                || pressure.Out[(int)token] + Mathf.Max(1, cost) > Capacity(token))
            {
                Claim(pressure, rank, now);
                return false;
            }
            if (rank >= pressure.ClaimRank)
                pressure.ClaimRank = 0;
            pressure.Out[(int)token] += Mathf.Max(1, cost);
            pressure.LastStart = now;
            if (melee)
            {
                // A varied beat (golden-ratio steps through the jitter), so a group doesn't strike like a metronome.
                pressure.Started++;
                float jitter = pressure.Started * 0.618034f % 1f;
                pressure.NextMelee = _settings.AttackRhythm ? now + _settings.MeleeAttackGap * (1f + _settings.MeleeGapJitter * jitter) : now;
            }
            pressure.Recent.Enqueue(now);
            while (pressure.Recent.Count > 0 && now - pressure.Recent.Peek() > _settings.BurstWindow)
                pressure.Recent.Dequeue();
            if (_settings.BurstAttacks > 0 && pressure.Recent.Count >= _settings.BurstAttacks)
            {
                pressure.Recent.Clear();
                pressure.QuietUntil = now + _settings.Breather;
            }
            _held[holder] = new Held { Target = target, Token = token, Cost = Mathf.Max(1, cost) };
            return true;
        }

        // A refused turn: the highest rank waiting holds lower ranks back for RankClaimTime.
        void Claim(Pressure pressure, int rank, float now)
        {
            if (rank < pressure.ClaimRank && now < pressure.ClaimUntil)
                return;
            pressure.ClaimRank = rank;
            pressure.ClaimUntil = now + _settings.RankClaimTime;
        }

        public void Release(object holder)
        {
            if (!_held.Remove(holder, out Held held))
                return;
            if (_pressure.TryGetValue(held.Target, out Pressure pressure))
                pressure.Out[(int)held.Token] = Mathf.Max(0, pressure.Out[(int)held.Token] - held.Cost);
        }

        int Capacity(AttackToken token) => token switch
        {
            AttackToken.Ranged => _settings.RangedTokens,
            AttackToken.Charge => _settings.ChargeTokens,
            _ => _settings.MeleeTokens,
        };
    }
}
