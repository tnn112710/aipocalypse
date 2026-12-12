using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.SpawnSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A member's job in its pack (121): the leader goes first and its death breaks the others' morale; flankers come in from
    // the sides; support (ranged kinds) keeps its distance; the rest press in.
    public enum PackRole
    {
        None,
        Leader,
        Flanker,
        Support,
        Fodder,
    }

    // A group that spawned together (one spawn request of a group card): its members know what one of them knows (the
    // player's spot), have a leader (highest rank, else a kind that Leads, else the first) and roles. Like Horizon's herd
    // agent, it has no body; EnemyPacks keeps them.
    public sealed class EnemyPack
    {
        readonly List<EnemyBrain> _members = new();

        public IReadOnlyList<EnemyBrain> Members => _members;
        public EnemyBrain Leader { get; private set; }
        // Where a member last saw the player, and when (-infinity: never).
        public Vector3 LastKnown { get; private set; }
        public float SpottedAt { get; private set; } = float.NegativeInfinity;
        internal object Key { get; set; }

        internal void Clear()
        {
            _members.Clear();
            Leader = null;
            SpottedAt = float.NegativeInfinity;
            Key = null;
        }

        internal void Join(EnemyBrain brain)
        {
            if (!_members.Contains(brain))
                _members.Add(brain);
            AssignRoles();
        }

        // Leaves (despawned or died); a dead leader breaks the others' morale (ReactionTrigger.LeaderDied), any death
        // nearby tells them (AllyKilled).
        internal void Leave(EnemyBrain brain, bool died, float allyRadius)
        {
            if (!_members.Remove(brain))
                return;
            bool wasLeader = brain == Leader;
            if (died)
                for (int i = 0; i < _members.Count; i++)
                {
                    EnemyBrain other = _members[i];
                    if (other.IsDead)
                        continue;
                    if (wasLeader)
                        other.React(ReactionTrigger.LeaderDied, brain.transform.position);
                    else if (FlatMath.SqrDistance(other.transform.position, brain.transform.position) <= allyRadius * allyRadius)
                        other.React(ReactionTrigger.AllyKilled, brain.transform.position);
                }
            AssignRoles();
        }

        // A member spotted the player at `point`: the rest know roughly where (their PackSpotted reaction; they still spot
        // the player themselves).
        public void Spotted(EnemyBrain by, Vector3 point)
        {
            bool fresh = Time.time - SpottedAt > 2f;
            LastKnown = point;
            SpottedAt = Time.time;
            if (!fresh)
                return;
            for (int i = 0; i < _members.Count; i++)
            {
                EnemyBrain other = _members[i];
                if (other != by && !other.IsDead && !other.Senses.Alerted)
                    other.React(ReactionTrigger.PackSpotted, point);
            }
        }

        public PackRole RoleOf(EnemyBrain brain)
        {
            if (brain == Leader)
                return PackRole.Leader;
            if (brain.Definition.Ranged != null && (brain.Definition.Melee == null || brain.Definition.Melee.Attacks.Count == 0))
                return PackRole.Support;
            int index = _members.IndexOf(brain);
            return index % 2 == 1 ? PackRole.Flanker : PackRole.Fodder;
        }

        // Which side a flanker comes in from: -1 or 1 (alternating), 0 for the rest.
        public float FlankSide(EnemyBrain brain)
        {
            if (RoleOf(brain) != PackRole.Flanker)
                return 0f;
            int index = _members.IndexOf(brain);
            return (index / 2) % 2 == 0 ? 1f : -1f;
        }

        void AssignRoles()
        {
            EnemyBrain best = null;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < _members.Count; i++)
            {
                EnemyBrain brain = _members[i];
                if (brain.IsDead)
                    continue;
                float score = brain.Mods.Rank * 10f + (brain.Mods.IsElite ? 5f : 0f)
                    + (brain.Definition.Melee != null && brain.Definition.Melee.Leads ? 20f : 0f) - i * 0.01f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = brain;
                }
            }
            if (Leader != null && Leader != best)
                Leader.Mods.RemoveTag(CreatureTag.Leader);
            Leader = best;
            if (Leader != null)
                Leader.Mods.AddTag(CreatureTag.Leader);
        }
    }

    // Keeps the packs (one per group spawn request): an enemy joins on spawn (EnemyBrain.OnSpawned) and leaves on despawn or
    // death. Pooled: no allocation per spawn once warm. EnemySystemSettings.Packs switches it off.
    public sealed class EnemyPacks
    {
        readonly Dictionary<object, EnemyPack> _byKey = new();
        readonly Stack<EnemyPack> _free = new();
        readonly EnemySystemSettings _settings;

        public EnemyPacks(EnemySystemSettings settings) => _settings = settings;

        public bool Enabled => _settings == null || _settings.Packs;
        public int Count => _byKey.Count;

        // The pack of the group `key` spawned (a SpawnHandle), made on its first member.
        public EnemyPack Join(object key, EnemyBrain brain)
        {
            if (!Enabled || key == null)
                return null;
            if (!_byKey.TryGetValue(key, out EnemyPack pack))
            {
                pack = _free.Count > 0 ? _free.Pop() : new EnemyPack();
                pack.Key = key;
                _byKey.Add(key, pack);
            }
            pack.Join(brain);
            return pack;
        }

        public void Leave(EnemyPack pack, EnemyBrain brain, bool died)
        {
            if (pack == null)
                return;
            pack.Leave(brain, died, _settings != null ? _settings.AllyKilledRadius : 15f);
            if (pack.Members.Count > 0)
                return;
            _byKey.Remove(pack.Key);
            pack.Clear();
            _free.Push(pack);
        }

        // The pack key for a spawn: its request's handle when the group has more than one member.
        public static object KeyOf(in SpawnInfo info) => info.GroupSize > 1 ? info.Handle : null;
    }
}
