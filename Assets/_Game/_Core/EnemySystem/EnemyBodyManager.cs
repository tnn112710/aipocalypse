using System;
using System.Collections.Generic;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.SpawnSystem;
using MB13.Aipocalypse.Core.WorldTimeSystem;
using MessagePipe;
using Unity.Profiling;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Advances the enemy bodies that are being knocked back or lying dead, on scaled time (pause freezes them). Bodies join
    // when hit and leave when they come to rest or disable themselves; idle enemies cost nothing here. Bodies holding loot
    // stay until emptied, at most MaxLootBodies of them (the oldest sinks first), and all sink at dawn. It also lists the bodies
    // lying dead, for the enemies that find them (CorpseWatch). On start it prewarms the pickups bodies burst into (LootPrewarm).
    public sealed class EnemyBodyManager : IStartable, ITickable, IDisposable
    {
        static readonly ProfilerMarker React = new("Aipocalypse.EnemyBodyManager.React");
        readonly List<EnemyBody> _active = new(64);
        readonly List<EnemyBody> _lootBodies = new(32);
        readonly List<EnemyBody> _corpses = new(32);
        // Pickups bodies burst into and nobody has collected yet (CorpseLoot keeps it up to date).
        public List<WorldItem> LyingLoot { get; } = new(64);
        int _nextCorpseId;
        readonly PrefabPool _pool;
        readonly EnemySystemSettings _settings;
        readonly IDisposable _dawn;

        public EnemyBodyManager(EnemySystemSettings settings, ISubscriber<DayPhaseChanged> phases, IObjectResolver resolver)
        {
            _settings = settings;
            // Optional: scenes without the spawn system have no pools to warm.
            resolver.TryResolve(out _pool);
            _dawn = phases.Subscribe(_ => ExpireLoot(), e => e.Current == DayPhase.Dawn);
        }

        public int Count => _active.Count;
        // Bodies lying with loot, oldest first.
        public IReadOnlyList<EnemyBody> LootBodies => _lootBodies;
        // Bodies lying dead (until they sink away or come back to life).
        public IReadOnlyList<EnemyBody> Corpses => _corpses;

        public void Track(EnemyBody body)
        {
            if (body.Tracked)
                return;
            body.Tracked = true;
            _active.Add(body);
        }

        public void Start()
        {
            if (_pool == null || _settings == null || _settings.LootPrewarm <= 0)
                return;
            var items = new List<ItemDefinition>();
            foreach (EnemySpawnCard card in _settings.Cards)
                if (card != null)
                    foreach (Spawnable variant in card.Variants.Keys)
                        if (variant != null && variant.TryGetComponent(out EnemyBrain brain) && brain.Definition != null && brain.Definition.Loot != null)
                            brain.Definition.Loot.AutoCollectItems(items);
            foreach (ItemDefinition item in items)
                if (item.Prefab != null && item.Prefab.TryGetComponent(out Spawnable pickup))
                    _pool.Prewarm(pickup, _settings.LootPrewarm);
        }

        public void Tick() => Advance(Time.deltaTime);

        public void Advance(float deltaTime)
        {
            using (React.Auto())
            {
                for (int i = _active.Count - 1; i >= 0; i--)
                {
                    EnemyBody body = _active[i];
                    if (body != null && body.Advance(deltaTime))
                        continue;
                    if (body != null)
                        body.Tracked = false;
                    if (body == null || body.IsDead)
                        _corpses.Remove(body);
                    int last = _active.Count - 1;
                    _active[i] = _active[last];
                    _active.RemoveAt(last);
                }
            }
        }

        // Every body lying with loot loses it and sinks (dawn, a cheat).
        public void ExpireLoot()
        {
            for (int i = _lootBodies.Count - 1; i >= 0; i--)
            {
                EnemyBody body = _lootBodies[i];
                _lootBodies.RemoveAt(i);
                if (body != null)
                    body.ExpireLoot();
            }
        }

        public void Dispose() => _dawn.Dispose();

        internal void AddLootBody(EnemyBody body)
        {
            if (_lootBodies.Contains(body))
                return;
            _lootBodies.Add(body);
            while (_lootBodies.Count > Mathf.Max(0, _settings.MaxLootBodies))
            {
                EnemyBody oldest = _lootBodies[0];
                _lootBodies.RemoveAt(0);
                if (oldest != null)
                    oldest.ExpireLoot();
            }
        }

        internal void RemoveLootBody(EnemyBody body) => _lootBodies.Remove(body);

        // A fresh body, with an id no earlier death of the same (pooled) body had.
        internal void AddCorpse(EnemyBody body)
        {
            body.CorpseId = ++_nextCorpseId;
            if (!_corpses.Contains(body))
                _corpses.Add(body);
        }

        internal void RemoveCorpse(EnemyBody body) => _corpses.Remove(body);
    }
}
