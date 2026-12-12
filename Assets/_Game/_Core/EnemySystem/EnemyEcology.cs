using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.WorldTimeSystem;
using UnityEngine;
using VContainer;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Runs the kinds' ecology (EcologySettings) from each think, before the tree: sleeping, the leash (calm down, heal and walk
    // home), and hostile factions as targets. One service for all; nothing per enemy but its brain's state.
    public sealed class EnemyEcology
    {
        readonly EnemySystemSettings _settings;
        readonly EnemyRegistry _registry;
        readonly WorldClock _clock;
        // Per brain: Time.time it went past its leash (0: inside), and whether it is calming down.
        readonly Dictionary<EnemyBrain, State> _states = new();

        struct State
        {
            public float OutsideSince;
            public bool Calming;
        }

        [Inject]
        public EnemyEcology(EnemySystemSettings settings, EnemyRegistry registry, IObjectResolver resolver)
        {
            _settings = settings;
            _registry = registry;
            resolver.TryResolve(out _clock);
        }

        bool Enabled => _settings == null || _settings.Ecology;

        public void Begin(EnemyBrain brain) => _states[brain] = default;

        public bool IsCalming(EnemyBrain brain) => _states.TryGetValue(brain, out State state) && state.Calming;

        // One think, before its tree: false while it sleeps or calms down (the tree waits; this moves it).
        public bool Tick(EnemyBrain brain, float now, float deltaTime)
        {
            EcologySettings ecology = brain.Definition.Ecology;
            if (!Enabled || ecology == null)
                return true;
            _states.TryGetValue(brain, out State state);
            bool keep = TickLeash(brain, ecology, ref state, now, deltaTime) && TickSleep(brain, ecology);
            _states[brain] = state;
            return keep;
        }

        bool TickSleep(EnemyBrain brain, EcologySettings ecology)
        {
            bool asleep = _clock != null && ecology.AsleepAt(_clock.Now.Hour) && !brain.Senses.Alerted && !brain.Senses.Searching
                && !brain.Senses.Provoked;
            if (!asleep)
            {
                if (brain.Mods.Has(CreatureTag.Sleeping))
                    brain.Mods.RemoveTag(CreatureTag.Sleeping);
                return true;
            }
            if (!brain.Mods.Has(CreatureTag.Sleeping))
            {
                brain.Mods.AddTag(CreatureTag.Sleeping);
                brain.Legs.Halt();
            }
            return false;
        }

        // Out past its leash for LeashGrace while hunting: it calms down (forgets the player), heals and walks home; the tree
        // takes over again once it's home, or the moment it's hit (provoked).
        bool TickLeash(EnemyBrain brain, EcologySettings ecology, ref State state, float now, float deltaTime)
        {
            if (ecology.Leash <= 0f)
                return true;
            Vector3 home = brain.Legs.Home;
            float sqrFromHome = FlatMath.SqrDistance(brain.transform.position, home);
            if (state.Calming)
            {
                if (brain.Senses.LastHitAt > state.OutsideSince)
                {
                    state = default;
                    brain.Mods.RemoveTag(CreatureTag.Calming);
                    return true;
                }
                if (brain.Body != null && brain.Body.Health != null)
                    brain.Body.Health.Heal(brain.Body.Health.Max * ecology.CalmHealPerSecond * deltaTime);
                if (sqrFromHome <= 4f || brain.Legs.Settled)
                {
                    state = default;
                    brain.Mods.RemoveTag(CreatureTag.Calming);
                    brain.Legs.Halt();
                    return true;
                }
                return false;
            }
            bool hunting = brain.Senses.Alerted || brain.Senses.Searching;
            if (!hunting || sqrFromHome <= ecology.Leash * ecology.Leash)
            {
                state.OutsideSince = 0f;
                return true;
            }
            if (state.OutsideSince <= 0f)
                state.OutsideSince = now;
            if (now - state.OutsideSince < ecology.LeashGrace)
                return true;
            state.Calming = true;
            state.OutsideSince = now;
            brain.Senses.CalmDown();
            brain.Combat.DropPending();
            brain.Mods.AddTag(CreatureTag.Calming);
            brain.Legs.MoveTo(home, 60f);
            return false;
        }

        // The nearest living creature of a faction hostile to `brain`'s within HostileRange, or null.
        public ITargetable HostileNear(EnemyBrain brain)
        {
            EcologySettings ecology = brain.Definition.Ecology;
            FactionTable table = _settings != null ? _settings.Factions : null;
            if (!Enabled || ecology == null || table == null || ecology.Faction == EnemyFaction.None)
                return null;
            float best = _settings.HostileRange * _settings.HostileRange;
            ITargetable choice = null;
            Vector3 self = brain.transform.position;
            for (int i = 0; i < _registry.Count; i++)
            {
                EnemyBrain other = _registry[i];
                EcologySettings theirs = other.Definition.Ecology;
                if (other == brain || other.IsDead || other.Body == null || theirs == null || !table.AreHostile(ecology.Faction, theirs.Faction))
                    continue;
                float sqr = FlatMath.SqrDistance(self, other.transform.position);
                if (sqr < best)
                {
                    best = sqr;
                    choice = other.Body;
                }
            }
            return choice;
        }

        public void Forget(EnemyBrain brain) => _states.Remove(brain);
    }
}
