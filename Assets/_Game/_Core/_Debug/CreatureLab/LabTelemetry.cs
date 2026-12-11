using System;
using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.PlayerSystem;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // What one Creature Lab fight measured: from the first shot or hit while enemies are in play until none is left alive or the
    // player dies. Tuning reads these (time to kill, time to die, hit rate) before and after a change; LabAutoplay prints them.
    public struct FightReport
    {
        public float Duration;
        public int Kills;
        public int Shots;
        public int Hits;
        public int Crits;
        public int Staggers;
        public int LimbHits;
        public int ArmorHits;
        public float DamageDealt;
        public int HitsTaken;
        public float DamageTaken;
        public float FirstHitTakenAt;
        public bool PlayerDied;

        public float HitRate => Shots > 0 ? (float)Hits / Shots : 0f;

        public override string ToString() =>
            $"{Duration:0.0} s, {Kills} killed, {Hits}/{Shots} hits ({HitRate * 100f:0}%), {Crits} crits, {LimbHits} limb, {ArmorHits} armour, {Staggers} staggers, " +
            $"{DamageDealt:0} dealt; took {HitsTaken} hits, {DamageTaken:0} damage{(PlayerDied ? ", DIED" : "")}";
    }

    // Records Creature Lab fights from DamageDealt and ShotFired (one subscriber, no per-enemy hooks) and prints each to the
    // screen log when it ends. Shotgun pellets count as one shot and several hits.
    public sealed class LabTelemetry : IStartable, ITickable, IDisposable
    {
        const int Kept = 20;

        readonly ISubscriber<DamageDealt> _dealt;
        readonly ISubscriber<ShotFired> _shots;
        readonly EnemyRegistry _enemies;
        readonly PlayerRegistry _players;
        readonly ScreenLog _log;
        readonly List<FightReport> _reports = new();
        IDisposable _subscriptions;
        FightReport _current;
        float _start;
        bool _running;

        public LabTelemetry(ISubscriber<DamageDealt> dealt, ISubscriber<ShotFired> shots, EnemyRegistry enemies, PlayerRegistry players, ScreenLog log)
        {
            _dealt = dealt;
            _shots = shots;
            _enemies = enemies;
            _players = players;
            _log = log;
        }

        public bool Running => _running;
        // Finished fights, oldest first (the last Kept).
        public IReadOnlyList<FightReport> Reports => _reports;
        // Fights ended so far (Reports keeps only the last few: its count stops growing once full).
        public int Ended { get; private set; }
        public FightReport Current => _current;

        void IStartable.Start()
        {
            var bag = DisposableBag.CreateBuilder();
            _dealt.Subscribe(OnDealt).AddTo(bag);
            _shots.Subscribe(OnShot).AddTo(bag);
            _subscriptions = bag.Build();
        }

        public void Dispose() => _subscriptions?.Dispose();

        void ITickable.Tick()
        {
            if (!_running)
                return;
            if (_players.Current is { IsDead: true })
            {
                _current.PlayerDied = true;
                End();
            }
            else if (_enemies.Count == 0)
                End();
        }

        // Drops a fight in progress without reporting it (the lab was reset).
        public void Abandon() => _running = false;

        void OnShot(ShotFired shot)
        {
            if (!IsPlayer(shot.Source))
                return;
            Begin();
            if (_running)
                _current.Shots++;
        }

        void OnDealt(DamageDealt hit)
        {
            IPlayer player = _players.Current;
            if (player == null)
                return;
            if (ReferenceEquals(hit.Target, player))
            {
                Begin();
                if (!_running)
                    return;
                if (_current.HitsTaken == 0)
                    _current.FirstHitTakenAt = Time.time - _start;
                _current.HitsTaken++;
                _current.DamageTaken += hit.Result.Applied;
                return;
            }
            if (hit.Info.Source != player.Transform.gameObject || hit.Target is not EnemyBody)
                return;
            Begin();
            _current.Hits++;
            _current.DamageDealt += hit.Result.Applied;
            if (hit.Info.Critical)
                _current.Crits++;
            if (hit.Result.Staggered)
                _current.Staggers++;
            if (hit.Info.Zone == HitZone.Limb)
                _current.LimbHits++;
            else if (hit.Info.Zone == HitZone.Armor)
                _current.ArmorHits++;
            if (hit.Result.Killed)
                _current.Kills++;
        }

        bool IsPlayer(GameObject source) => source != null && _players.Current is { } player && source == player.Transform.gameObject;

        // A fight starts with the first shot or hit while enemies are in play.
        void Begin()
        {
            if (_running || _enemies.Count == 0)
                return;
            _running = true;
            _start = Time.time;
            _current = new FightReport { FirstHitTakenAt = -1f };
        }

        void End()
        {
            _running = false;
            _current.Duration = Time.time - _start;
            if (_reports.Count == Kept)
                _reports.RemoveAt(0);
            _reports.Add(_current);
            Ended++;
            _log.Print("Fight: " + _current, _current.PlayerDied ? Color.red : Color.white);
        }
    }
}
