using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.Entities;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // The ground hazards left in the scene (GroundHazard: spore clouds): each bites the player inside it every TickInterval
    // after its Delay, until its Duration ends. One central tick on scaled time (pause freezes them); no per-hazard objects
    // but the pooled cloud effect.
    public sealed class HazardField : ITickable
    {
        struct Live
        {
            public GroundHazard Hazard;
            public Vector3 Position;
            public float End, NextBite;
            public GameObject Source;
            public PooledEffect Visual;
            public int VisualSpawn;
        }

        readonly List<Live> _live = new();
        readonly TargetRegistry _targets;
        readonly DamageService _damage;
        readonly EffectPool _effects;

        public HazardField(TargetRegistry targets, DamageService damage, EffectPool effects)
        {
            _targets = targets;
            _damage = damage;
            _effects = effects;
        }

        public int Count => _live.Count;

        public void Spawn(GroundHazard hazard, Vector3 position, GameObject source)
        {
            if (hazard == null)
                return;
            float now = Time.time;
            PooledEffect visual = hazard.Visual != null && _effects != null ? _effects.Spawn(hazard.Visual, position, Quaternion.identity, null, hazard.Duration) : null;
            _live.Add(new Live
            {
                Hazard = hazard, Position = position, End = now + hazard.Duration, NextBite = now + hazard.Delay, Source = source,
                Visual = visual, VisualSpawn = visual != null ? visual.SpawnId : 0,
            });
        }

        // Every cloud gone now, its visual too (the Creature Lab's arena reset).
        public void Clear()
        {
            foreach (Live live in _live)
                // Still this cloud's (a returned effect may be out again for something else).
                if (live.Visual != null && live.Visual.IsSpawned && live.Visual.SpawnId == live.VisualSpawn)
                    _effects?.Return(live.Visual);
            _live.Clear();
        }

        void ITickable.Tick() => Advance(Time.time);

        public void Advance(float now)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Live live = _live[i];
                if (now >= live.End)
                {
                    _live[i] = _live[^1];
                    _live.RemoveAt(_live.Count - 1);
                    continue;
                }
                if (now < live.NextBite)
                    continue;
                live.NextBite = now + live.Hazard.TickInterval;
                _live[i] = live;
                ITargetable player = _targets?.Player;
                if (player == null || player.IsDead || !Inside(live.Hazard, live.Position, player.Transform.position))
                    continue;
                float bite = live.Hazard.DamagePerSecond * live.Hazard.TickInterval;
                _damage?.Deal(player, new DamageInfo(bite, DamageType.Generic, player.Transform.position + Vector3.up, default, live.Source));
            }
        }

        public static bool Inside(GroundHazard hazard, Vector3 centre, Vector3 point)
        {
            Vector3 offset = point - centre;
            return Mathf.Abs(offset.y) <= hazard.Height && offset.x * offset.x + offset.z * offset.z <= hazard.Radius * hazard.Radius;
        }
    }
}
