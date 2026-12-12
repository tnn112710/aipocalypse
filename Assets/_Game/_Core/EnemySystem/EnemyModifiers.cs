using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.SpawnSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // What changes an enemy for a life or a while (EnemyBrain.Mods): its rank or elite tier, a boss's phases, broken armour
    // and parts, its CreatureTags (timed or for good) and the monster loop's rage (RageSettings). Plain C#, one per brain,
    // reset each life; ticked from the brain's think.
    public sealed class EnemyModifiers
    {
        // Sources of the stat modifiers it adds.
        static readonly object EliteSource = new();
        static readonly object RankSource = new();
        static readonly object RageSource = new();
        const int TagBits = 32;

        readonly EnemyBrain _brain;
        // Timed tags: the Time.time each bit runs out (0: not timed); a bit set in _tags without a time stays.
        readonly float[] _tagEnds = new float[TagBits];
        CreatureTag _tags;
        CreatureTag _timed;
        float _invulnerableUntil;
        float _rageEnd;
        float _tiredEnd;
        float _rageCooldownEnd;
        // Timed stat modifiers (BuffEffect): their source and the Time.time they end.
        readonly object[] _buffSources = new object[8];
        readonly float[] _buffEnds = new float[8];

        public EnemyModifiers(EnemyBrain brain) => _brain = brain;

        EnemyDefinition Definition => _brain.Definition;

        // This life is elite (EnemyDefinition.Elite: rolled, or ordered by its spawner).
        public bool IsElite { get; private set; }
        // This life's rank (EnemyDefinition.Ranks: 1-3, picked or ordered by its spawner); 0 = an unranked kind.
        public int Rank { get; private set; }
        // Share of each hit's stagger power it takes (its rank's StaggerTaken; 1 = unranked), more while tired.
        public float StaggerTaken => _staggerTaken * (Has(CreatureTag.Tired) && Definition.Rage != null ? Definition.Rage.TiredStaggerTaken : 1f);
        float _staggerTaken = 1f;
        // Loot rolls on top of its kind's (its rank's).
        public int ExtraLootRolls { get; private set; }
        // This life's rank keeps its attacks going through stumbles and flinches (EnemyRankSettings.Rank.HoldsWindUp).
        public bool HoldsWindUp { get; private set; }
        // Armour plates it lost this life (EnemyBody); a shield guard fights on without its guard.
        public int PlatesLost { get; private set; }
        public bool GuardBroken => PlatesLost > 0;
        // Parts broken this life (BreakablePart).
        public int PartsBroken { get; private set; }
        // A boss's phase (EnemyDefinition.Boss); null for other kinds.
        public BossSettings.Phase CurrentPhase { get; private set; }
        public int PhaseIndex { get; private set; } = -1;
        // Unhurt (a boss roaring into a new phase): EnemyBody takes no damage.
        public bool Invulnerable => Time.time < _invulnerableUntil;
        // The monster loop's meter (0..1; RageSettings); 0 for kinds without it.
        public float Rage { get; private set; }
        // Its attack rate: a broken guard, its boss phase and its rage or tiredness.
        public float FightRate
        {
            get
            {
                float rate = GuardBroken && Definition.Melee != null ? Definition.Melee.GuardBrokenMultiplier : 1f;
                if (CurrentPhase != null)
                    rate *= CurrentPhase.AttackRate;
                RageSettings rage = Definition.Rage;
                if (rage != null)
                {
                    if (Has(CreatureTag.Enraged))
                        rate *= rage.EnragedRate;
                    else if (Has(CreatureTag.Tired))
                        rate *= rage.TiredRate;
                }
                return rate;
            }
        }

        // Its stored tags (granted, timed); EnemyBrain.Tags adds the live state.
        public CreatureTag Stored => _tags;

        public bool Has(CreatureTag tag) => (_tags & tag) != 0;

        // Adds `tag` for `seconds` (0 or less: for good, until RemoveTag).
        public void AddTag(CreatureTag tag, float seconds = 0f)
        {
            if (tag == CreatureTag.None)
                return;
            _tags |= tag;
            if (seconds <= 0f)
            {
                _timed &= ~tag;
                return;
            }
            _timed |= tag;
            float end = Time.time + seconds;
            uint bits = (uint)tag;
            for (int i = 0; i < TagBits; i++)
                if ((bits & (1u << i)) != 0)
                    _tagEnds[i] = Mathf.Max(_tagEnds[i], end);
        }

        public void RemoveTag(CreatureTag tag)
        {
            _tags &= ~tag;
            _timed &= ~tag;
        }

        internal void Reset()
        {
            IsElite = false;
            Rank = 0;
            _staggerTaken = 1f;
            ExtraLootRolls = 0;
            HoldsWindUp = false;
            PlatesLost = 0;
            PartsBroken = 0;
            _invulnerableUntil = 0f;
            CurrentPhase = null;
            PhaseIndex = -1;
            _tags = CreatureTag.None;
            _timed = CreatureTag.None;
            System.Array.Clear(_tagEnds, 0, TagBits);
            System.Array.Clear(_buffSources, 0, _buffSources.Length);
            Rage = 0f;
            _rageEnd = 0f;
            _tiredEnd = 0f;
            _rageCooldownEnd = 0f;
            if (Definition.Boss != null && Definition.Boss.Phases.Count > 0)
                EnterPhase(0, false);
        }

        // Multiplies `stat` by `multiply` for `seconds` (a war cry); the same `source` again refreshes it instead of stacking.
        public void AddTimedModifier(EnemyStat stat, float multiply, float seconds, object source)
        {
            int slot = System.Array.IndexOf(_buffSources, source);
            if (slot < 0)
                slot = System.Array.IndexOf(_buffSources, null);
            if (slot < 0)
                return;
            _brain.Stats.RemoveModifiers(source);
            _brain.Stats.AddModifier(new EnemyStatModifier(stat, source, multiply: multiply));
            _buffSources[slot] = source;
            _buffEnds[slot] = Time.time + seconds;
        }

        // One think: timed tags and buffs run out, and the rage loop moves on.
        internal void Tick(float now, float deltaTime)
        {
            for (int i = 0; i < _buffSources.Length; i++)
                if (_buffSources[i] != null && now >= _buffEnds[i])
                {
                    _brain.Stats.RemoveModifiers(_buffSources[i]);
                    _buffSources[i] = null;
                }
            if (_timed != CreatureTag.None)
            {
                uint bits = (uint)_timed;
                for (int i = 0; i < TagBits; i++)
                {
                    uint bit = 1u << i;
                    if ((bits & bit) != 0 && now >= _tagEnds[i])
                    {
                        _tags &= ~(CreatureTag)bit;
                        _timed &= ~(CreatureTag)bit;
                        _tagEnds[i] = 0f;
                    }
                }
            }
            TickRage(now, deltaTime);
        }

        public void LosePlate(ArmorPlate plate)
        {
            PlatesLost++;
            AddTag(CreatureTag.GuardBroken);
        }

        // A part broke: it reels (PartBreak.Stagger), limps for the rest of its life (SpeedMultiplier), gets the part's tag
        // (attacks BlockedBy it stop) and can't make the attacks named in DisablesAttacks.
        public void BreakPart(BreakablePart part)
        {
            PartBreak effect = part.Effect;
            PartsBroken++;
            AddTag(effect.Grants);
            if ((effect.Grants & CreatureTag.WingBroken) != 0)
                _brain.Flight?.WingBroke();
            if (effect.SpeedMultiplier < 1f)
                _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, part, multiply: effect.SpeedMultiplier));
            if (effect.DisablesAttacks != null && effect.DisablesAttacks.Length > 0)
                _brain.Combat.LoseAttacks(effect.DisablesAttacks);
            else if (_brain.Combat.PendingAttack != null && !_brain.Allows(_brain.Combat.PendingAttack))
                _brain.Combat.DropPending();
            if (Definition.Rage != null)
                AddRage(Definition.Rage.GainPerPartBroken);
            if (effect.Stagger > 0f)
                _brain.Stagger(effect.Stagger);
            _brain.React(ReactionTrigger.PartBroken, _brain.transform.position);
        }

        // A boss's health fell (EnemyBody): enters every phase whose threshold it passed, the last one with its roar and adds.
        // Anything that rages also fills its meter from the damage.
        public void CheckPhase(float healthShare, float lostShare)
        {
            RageSettings rage = Definition.Rage;
            if (rage != null && lostShare > 0f)
                AddRage(lostShare * rage.GainPerHealthShare);
            BossSettings boss = Definition.Boss;
            if (boss == null)
                return;
            int next = PhaseIndex;
            while (next + 1 < boss.Phases.Count && healthShare < boss.Phases[next + 1].StartsBelow)
                next++;
            if (next != PhaseIndex)
                EnterPhase(next, true);
        }

        void EnterPhase(int index, bool announce)
        {
            BossSettings boss = Definition.Boss;
            PhaseIndex = index;
            CurrentPhase = boss.Phases[index];
            _brain.Combat.GateAttacks(CurrentPhase.Attacks);
            if (!announce)
                return;
            if (CurrentPhase.RoarTime > 0f)
                Roar(CurrentPhase.RoarTime, unhurt: true);
            if (CurrentPhase.Adds != null && CurrentPhase.AddCount > 0 && _brain.Spawns != null)
                _brain.Spawns.Spawn(SpawnRequest.At(CurrentPhase.Adds, _brain.transform.position, CurrentPhase.AddCount)
                    .WithTag(new SpawnOrders(null, false, neverElite: true, alerted: true, territory: _brain.Orders.Territory)));
        }

        // Stands and roars for `seconds` (a phase change, going into a rage), unhurt if asked.
        void Roar(float seconds, bool unhurt)
        {
            if (unhurt)
                _invulnerableUntil = Time.time + seconds;
            _brain.Stagger(seconds);
            if (_brain.Animation != null)
                _brain.Animation.Appear();
            _brain.Voice?.Shout();
        }

        void AddRage(float amount)
        {
            if (Time.time < _rageCooldownEnd || Has(CreatureTag.Enraged) || Has(CreatureTag.Tired))
                return;
            Rage = Mathf.Clamp01(Rage + amount);
        }

        void TickRage(float now, float deltaTime)
        {
            RageSettings rage = Definition.Rage;
            if (rage == null)
                return;
            if (_rageEnd > 0f)
            {
                if (now < _rageEnd)
                    return;
                _rageEnd = 0f;
                RemoveTag(CreatureTag.Enraged);
                _brain.Stats.RemoveModifiers(RageSource);
                _tiredEnd = now + rage.TiredTime;
                AddTag(CreatureTag.Tired);
                _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, RageSource, multiply: rage.TiredSpeed));
                return;
            }
            if (_tiredEnd > 0f)
            {
                if (now < _tiredEnd)
                    return;
                _tiredEnd = 0f;
                RemoveTag(CreatureTag.Tired);
                _brain.Stats.RemoveModifiers(RageSource);
                _rageCooldownEnd = now + rage.Cooldown;
                Rage = 0f;
                return;
            }
            if (_brain.Senses.Alerted)
                AddRage(rage.GainPerSecond * deltaTime);
            if (Rage < 1f)
                return;
            _rageEnd = now + rage.RoarTime + rage.EnragedTime;
            AddTag(CreatureTag.Enraged);
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.AttackDamage, RageSource, multiply: rage.EnragedDamage));
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, RageSource, multiply: rage.EnragedSpeed));
            if (rage.RoarTime > 0f)
                Roar(rage.RoarTime, rage.RoarUnhurt);
            _brain.React(ReactionTrigger.Enraged, _brain.transform.position);
        }

        // Scale first: the mover's speed is set per body scale when the MoveSpeed modifier lands.
        internal void MakeElite(EliteSettings elite)
        {
            IsElite = true;
            _brain.transform.localScale = _brain.LifeScale * elite.Scale;
            _brain.EliteLook?.Apply(true);
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MaxHealth, EliteSource, multiply: elite.HealthMultiplier));
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.AttackDamage, EliteSource, multiply: elite.DamageMultiplier));
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, EliteSource, multiply: elite.SpeedMultiplier));
            _brain.Eyes?.SetMaterial(elite.EyeMaterial);
        }

        // This life's rank: size on top of its size roll, stat modifiers (replacing an earlier rank's), colour, eyes, stagger, loot.
        internal void MakeRank(int rank)
        {
            EnemyRankSettings.Rank row = Definition.Ranks.Get(rank);
            Rank = Mathf.Clamp(rank, 1, EnemyRankSettings.Count);
            _brain.transform.localScale = _brain.LifeScale * row.Scale;
            _brain.Stats.RemoveModifiers(RankSource);
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MaxHealth, RankSource, multiply: row.HealthMultiplier));
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.AttackDamage, RankSource, multiply: row.DamageMultiplier));
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, RankSource, multiply: row.SpeedMultiplier));
            _staggerTaken = row.StaggerTaken;
            ExtraLootRolls = row.ExtraLootRolls;
            HoldsWindUp = row.HoldsWindUp;
            _brain.RankLook?.Apply(Rank);
            _brain.Eyes?.SetMaterial(row.EyeMaterial);
        }

        internal void ClearElite()
        {
            IsElite = false;
            _brain.transform.localScale = _brain.LifeScale;
            _brain.EliteLook?.Apply(false);
            _brain.Stats.RemoveModifiers(EliteSource);
            _brain.Eyes?.SetMaterial(null);
        }
    }
}
