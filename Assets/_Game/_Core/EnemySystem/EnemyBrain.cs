using MB13.Aipocalypse.Core.AudioSystem;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.EnvironmentSystem;
using MB13.Aipocalypse.Core.RandomSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using Opsive.BehaviorDesigner.Runtime;
using UnityEngine;
using VContainer;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An enemy's bridge to the enemy system: while enabled, its Manual tree runs and it's in the EnemyRegistry (ticked by
    // EnemyManager); each activation gets fresh EnemyStats from its EnemyDefinition. Spawned through SpawnService, which wakes
    // it from its pool (Spawnable) and returns it there when it disables. The brain keeps its life, its think gate and its
    // target; its perception (Senses), fight state (Combat) and modifiers (Mods: rank, phases, parts, tags, rage) are parts.
    [RequireComponent(typeof(BehaviorTree), typeof(EnemyMover), typeof(Spawnable))]
    public sealed class EnemyBrain : MonoBehaviour, ISpawnable, ITagged
    {
        const string EliteStream = "elites";
        const string RankStream = "ranks";
        // Each life's stand-off distance and speed: replayable from the game's seed (timing jitter stays on UnityEngine.Random).
        const string RollStream = "enemies";

        [SerializeField, Tooltip("This enemy's kind: Content/Enemies/<Name>/<Name>.asset")] EnemyDefinition _definition;

        EnemyRegistry _registry;
        AstarPath _navigation;
        TargetRegistry _targetRegistry;
        TargetSelector _targets;
        AttackSlots _slots;
        AttackDirector _director;
        SpawnService _spawns;
        DamageService _damage;
        RandomService _random;
        RandomStream _rolls;
        ProjectileSystem _projectiles;
        HazardField _hazards;
        EnemyPacks _packs;
        EnemyEcology _ecology;
        CanopyMap _canopy;
        FlightSystem _flights;
        SpotQuery _spotQuery;
        EliteLook _eliteLook;
        RankLook _rankLook;
        GrassBendField _grassBending;
        EnemyEyes _eyes;
        EnemySystemSettings _system;
        EnemyBodyManager _bodies;
        Effects.EffectPool _effects;
        ITargetable _target;
        float _nextRetarget;
        ITargetable _retaliate;
        float _retaliateUntil;
        float _retaliateReach;
        int _barrierVersion;
        SpawnOrders _orders;
        Vector3 _restScale = Vector3.one;
        // This life's size: the prefab's scale times its kind's SizeRange roll (elites scale on top of it).
        Vector3 _lifeScale = Vector3.one;
        IEnemyLegs _legs;
        AirLegs _air;
        EnemySenses _senses;
        EnemyCombat _combat;
        EnemyModifiers _mods;
        // Sources of the flinch's and the hold's modifiers.
        static readonly object FlinchSource = new();
        static readonly object HoldSource = new();

        // Time.time its appear ends (0: not appearing); requested by the spawner, begun on activation.
        float _appearEnd;
        // Time.time a flinch or a stagger ends (0: none).
        float _flinchEnd;
        float _holdEnd;
        float _staggerEnd;
        float _resumeAt;
        float _lastThinkAt;
        bool _appearRequested;
        readonly ActivationGate _gate = new();

        public EnemyDefinition Definition => _definition;
        // This life's stats (base values + modifiers); null before the first activation.
        public EnemyStats Stats { get; private set; }
        // Null for enemies that can't be hurt.
        public EnemyBody Body { get; private set; }
        public bool IsDead => Body != null && Body.IsDead;
        public BehaviorTree Tree { get; private set; }
        // Its ground legs (A*); Legs is whichever it moves with now (its AirLegs while flying).
        public EnemyMover Mover { get; private set; }
        public IEnemyLegs Legs => _legs ?? Mover;
        // Its flight (FlightSettings, AirLegs); null for kinds that don't fly.
        public EnemyFlight Flight { get; private set; }
        // Null for enemies without an animated model.
        public EnemyAnimator Animation { get; private set; }
        // Null until injected.
        public EnemyVoice Voice { get; private set; }
        public EnemySenses Senses => _senses ??= new EnemySenses(this);
        public EnemyCombat Combat => _combat ??= new EnemyCombat(this);
        public EnemyModifiers Mods => _mods ??= new EnemyModifiers(this);
        // The group it spawned with (121); null when alone or packs are off.
        public EnemyPack Pack { get; private set; }
        public PackRole Role => Pack != null ? Pack.RoleOf(this) : PackRole.None;
        // Where the current walk goes; set by the task that chooses it.
        public Vector3 Destination { get; set; }
        // What this enemy is hunting (chosen by the Melee subtree's ChooseTarget); null while it isn't. Changing it frees the
        // attack slot held on the previous one.
        public ITargetable Target
        {
            get => _target;
            set
            {
                if (ReferenceEquals(_target, value))
                    return;
                _slots?.Release(this);
                Combat.DropPending();
                _target = value;
                if (value == null)
                    Combat.Engaged = false;
                else
                    LastTarget = value;
            }
        }
        // The last target it hunted this life (kept after the hunt ends).
        public ITargetable LastTarget { get; private set; }
        // Hunting nothing because what it last hunted died (the Melee subtree celebrates).
        public bool TargetDefeated => _target == null && LastTarget != null && LastTarget.IsDead;
        // EnemyManager's clock time of its next think while it's far from the player.
        internal float NextThinkAt { get; set; }
        // Slot in the registry's list; -1 while not registered.
        internal int RegistryIndex { get; set; } = -1;
        // Its AI detail level (130; EnemyManager sets it by distance): 0 full, 1 mid, 2 far.
        public int Detail { get; internal set; }
        // Its spawn root: pool, life and whether it counts as alive.
        public Spawnable Spawnable { get; private set; }

        // Its CreatureTags: those it was given (Mods) and its live state.
        public CreatureTag Tags
        {
            get
            {
                CreatureTag tags = Mods.Stored;
                if (Staggered)
                    tags |= CreatureTag.Staggered;
                if (_combat != null)
                {
                    if (_combat.Committed)
                        tags |= CreatureTag.Committed;
                    if (Time.time < _combat.RetreatUntil && _combat.RetreatDistance > 0f)
                        tags |= CreatureTag.Fleeing;
                }
                if (_senses != null)
                {
                    if (_senses.Alerted)
                        tags |= CreatureTag.Alerted;
                    if (_senses.Searching)
                        tags |= CreatureTag.Searching;
                }
                if (Flight != null)
                    tags |= Flight.Tags;
                else if (Legs.Airborne)
                    tags |= CreatureTag.Airborne;
                return tags;
            }
        }

        // `attack` may be made now: its tags allow it (Requires / BlockedBy) and its flight mode matches.
        public bool Allows(EnemyAttack attack)
        {
            if (attack == null)
                return false;
            CreatureTag tags = Tags;
            if (!CreatureTags.Allows(tags, attack.Requires, attack.BlockedBy))
                return false;
            bool flying = (tags & CreatureTag.Airborne) != 0 && Flight != null;
            return attack.Mode switch
            {
                AttackMode.Ground => !flying,
                AttackMode.Air => flying,
                _ => true,
            };
        }

        // Services and parts its Senses, Combat and Mods use.
        internal TargetRegistry Targets => _targetRegistry;
        internal EnemyRegistry Registry => _registry;
        internal AttackDirector Director => _director;
        internal AttackSlots Slots => _slots;
        internal DamageService Damage => _damage;
        internal ProjectileSystem Projectiles => _projectiles;
        internal HazardField Hazards => _hazards;
        internal SpawnService Spawns => _spawns;
        internal EnemyBodyManager Bodies => _bodies;
        internal EnemySystemSettings System => _system;
        internal Effects.EffectPool Effects => _effects;
        // Finds spots to shoot, flank or hide from (SpotQuery) with its kind's weights; null without the service or weights.
        public SpotQuery SpotQuery => _spotQuery;
        public SpotWeights SpotWeights => _definition.Spots != null ? _definition.Spots : _system != null ? _system.DefaultSpots : null;
        internal SpawnOrders Orders => _orders;
        internal Vector3 LifeScale => _lifeScale;
        internal EliteLook EliteLook => _eliteLook != null ? _eliteLook : null;
        internal RankLook RankLook => _rankLook != null ? _rankLook : null;
        internal EnemyEyes Eyes => _eyes != null ? _eyes : null;
        // Where it looks from: its eyes rise with its size (a giant sees over walls).
        public Vector3 EyePosition => transform.position + Vector3.up * (EnemySight.EyeHeight * Mathf.Max(1f, transform.lossyScale.y));
        // Its look range and look interval at its detail level (EnemySystemSettings → Detail levels).
        internal float SpotRangeScale => Mods.Has(CreatureTag.Sleeping) && _definition.Ecology != null ? _definition.Ecology.SleepSpotShare : 1f;
        internal float SenseIntervalScale => _system != null ? _system.SenseScale(Detail) : 1f;
        // A tree crown hides the player from it (looking down from the air into a forest; CanopyMap).
        internal bool CanopyHides(Vector3 eye, Vector3 point) => _canopy != null && _canopy.Hides(eye, point);

        [Inject]
        void Construct(EnemyRegistry registry, AstarPath navigation, TargetRegistry targetRegistry, TargetSelector targets, AttackSlots slots,
            DamageService damage, RandomService random, AudioService audio, EffectPool effects, IObjectResolver resolver)
        {
            resolver.TryResolve(out _director);
            resolver.TryResolve(out _spawns);
            resolver.TryResolve(out _system);
            _registry = registry;
            _navigation = navigation;
            _targetRegistry = targetRegistry;
            _targets = targets;
            _slots = slots;
            _damage = damage;
            _random = random;
            _rolls = random?.Stream(RollStream);
            resolver.TryResolve(out EnemyVoiceBudget budget);
            Voice = new EnemyVoice(audio, transform, budget);
            resolver.TryResolve(out _grassBending);
            resolver.TryResolve(out _projectiles);
            resolver.TryResolve(out _hazards);
            resolver.TryResolve(out _bodies);
            resolver.TryResolve(out _packs);
            resolver.TryResolve(out _ecology);
            resolver.TryResolve(out _canopy);
            resolver.TryResolve(out _flights);
            resolver.TryResolve(out _spotQuery);
            _effects = effects;
            PrewarmEffects(effects);
            if (_gate.OnConstructed(isActiveAndEnabled))
                Activate();
        }

        // First activation waits for Start, so the FollowerEntity and tree have woken up.
        void Start()
        {
            CacheParts();
            bool injected = _gate.OnStarted();
            if (_definition == null)
                Debug.LogError($"{name}: no EnemyDefinition assigned.", this);
            else if (injected)
                Activate();
            else
                Debug.LogError($"{name}: not injected; save the scene so its EnemyInstaller lists it, or spawn it through the SpawnService.", this);
        }

        void OnEnable()
        {
            if (_gate.OnEnabled() && _definition != null)
                Activate();
        }

        void OnDisable() => StopActing(died: false);

        // Killed (EnemyBody): stops thinking and walking; the body stays until it disables itself, and enabling revives it.
        static readonly Unity.Profiling.ProfilerMarker DieMarker = new("Aipocalypse.EnemyBrain.Die");
        static readonly Unity.Profiling.ProfilerMarker StopMarker = new("Aipocalypse.EnemyBrain.StopTree");
        static readonly Unity.Profiling.ProfilerMarker HazardMarker = new("Aipocalypse.EnemyBrain.DeathHazard");

        public void Die()
        {
            using var _ = DieMarker.Auto();
            if (_definition.DeathHazard != null)
                using (HazardMarker.Auto())
                    Combat.LeaveHazard(_definition.DeathHazard, transform.position);
            if (Pack == null)
                Rout();
            StopActing(died: true);
            Legs.StopAvoiding();
            Flight?.Died();
            if (Spawnable != null)
                Spawnable.Retire();
        }

        // A lone leader fell (MeleeSettings.Leads, not in a pack): the others near it that hunt the player get LeaderDied.
        void Rout()
        {
            MeleeSettings melee = _definition.Melee;
            if (melee == null || !melee.Leads || _registry == null)
                return;
            float radius = _definition.AlertRadius * 1.5f;
            for (int i = 0; i < _registry.Count; i++)
            {
                EnemyBrain other = _registry[i];
                if (other == this || other.IsDead || other.Definition.Melee == null || other.Definition.Melee.Leads
                    || FlatMath.SqrDistance(transform.position, other.transform.position) > radius * radius)
                    continue;
                other.React(ReactionTrigger.LeaderDied, transform.position);
            }
        }

        // Spawned: the agent drops any old path at its new spot (a fresh instance starts there anyway), takes its spawner's
        // orders, joins its group's pack, then it appears.
        void ISpawnable.OnSpawned(in SpawnInfo info)
        {
            if (RegistryIndex >= 0)
                Legs.Teleport(transform.position);
            _orders = info.Handle?.Tag is SpawnOrders orders ? orders : default;
            // A fresh instance has no mover yet: Activate hands it the territory.
            if (Mover != null)
                Legs.Territory = _orders.Territory;
            if (Stats != null && _definition.Ranks != null)
            {
                // A pooled instance picked its rank when enabled, before these orders came.
                if (_orders.Rank > 0 && _orders.Rank != Mods.Rank)
                    Mods.MakeRank(_orders.Rank);
            }
            else
            {
                if (Stats != null && _orders.Elite && !Mods.IsElite && _definition.Elite != null)
                    Mods.MakeElite(_definition.Elite);
                // A pooled instance rolled its chance when enabled, before these orders came.
                if (_orders.NeverElite && Mods.IsElite)
                    Mods.ClearElite();
            }
            if (_packs != null)
                Pack = _packs.Join(EnemyPacks.KeyOf(info), this);
            Appear();
            // A fresh instance (no mover yet) is told in Activate; its first activation can't play the spotted beat.
            if (_orders.Alerted && Mover != null)
                Senses.Notice(false);
        }

        void ISpawnable.OnDespawned() { }

        // Just spawned: plays its appear clip and stands still for AppearTime (+ jitter) before its tree first thinks. Called on
        // each spawn; a fresh instance begins it on its first activation.
        public void Appear()
        {
            _appearRequested = true;
            if (RegistryIndex >= 0)
                BeginAppear();
        }

        public bool Appearing => _appearEnd > 0f;
        public bool Staggered => _staggerEnd > 0f;
        // Counts staggers and freezes: a task that walks or swings compares it with the count it started with and starts over
        // when it changed (the walk was halted; a swing in progress must not land).
        public int Interruptions { get; private set; }

        // A flinching hit (EnemyBody, StaggerProfile): MoveSpeed × `slow` for `seconds`, restarted by each such hit.
        public void Flinch(float slow, float seconds)
        {
            if (_flinchEnd <= 0f)
                Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, FlinchSource, multiply: slow));
            _flinchEnd = Mathf.Max(_flinchEnd, Time.time + seconds);
        }

        // A full-body hit clip plays (EnemyAnimator.Hit): it doesn't walk for `seconds`, so its still legs don't glide.
        public void Hold(float seconds)
        {
            if (_holdEnd <= 0f)
                Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, HoldSource, multiply: 0f));
            _holdEnd = Mathf.Max(_holdEnd, Time.time + seconds);
        }

        // A staggering hit: stops walking, its swing is cancelled, and the tree doesn't think for `seconds`.
        public void Stagger(float seconds)
        {
            _staggerEnd = Mathf.Max(Time.time + seconds, 0.0001f);
            Interruptions++;
            Legs.Halt();
            Body?.StopLunge();
            if (Animation != null)
            {
                Animation.CancelAttack();
                Animation.Stagger();
            }
        }

        // Frozen for testing (EnemyManager.Frozen): stops walking and drops its swing, like a stagger without an end; the
        // manager keeps it from thinking until unfrozen, and its tasks start over (Interruptions). It thinks again
        // `resumeIn` seconds after this call.
        public void Freeze(float resumeIn = 0f)
        {
            _resumeAt = Time.time + resumeIn;
            Interruptions++;
            Legs.Halt();
            if (Animation != null)
                Animation.CancelAttack();
        }

        // Winding up a blow (MeleeAttack): its eyes flare with the shared warning material, or go back to their own look.
        public void Warn(bool on)
        {
            if (_eyes != null)
                _eyes.SetWarning(on && _system != null ? _system.WarningEyes : null);
        }

        // Something happened (126): runs its kind's reaction rules for `trigger` at `point` (EnemyReactions), in order.
        public void React(ReactionTrigger trigger, Vector3 point)
        {
            EnemyReactions reactions = _definition.Reactions != null ? _definition.Reactions
                : _system != null && _system.DefaultReactions != null ? _system.DefaultReactions : EnemyReactions.BuiltIn;
            ReactionRule[] rules = reactions.For(trigger);
            if (rules.Length == 0)
                return;
            CreatureTag tags = Tags;
            for (int i = 0; i < rules.Length; i++)
            {
                ReactionRule rule = rules[i];
                if (!CreatureTags.Allows(tags, rule.Requires, rule.BlockedBy) || (rule.Chance < 1f && NextRoll() > rule.Chance))
                    continue;
                Respond(rule, point);
            }
        }

        void Respond(ReactionRule rule, Vector3 point)
        {
            switch (rule.Response)
            {
                case ReactionResponse.Search:
                    Senses.Investigate(point, urgent: false);
                    break;
                case ReactionResponse.SearchUrgent:
                    Senses.Investigate(point, urgent: true);
                    break;
                case ReactionResponse.CallNeighbours:
                    CallNeighbours(point);
                    break;
                case ReactionResponse.Alarm:
                    Voice?.Alarm();
                    break;
                case ReactionResponse.Flee:
                    MeleeSettings melee = _definition.Melee;
                    if (melee != null && _target != null)
                        Combat.Flee(rule.Seconds > 0f ? rule.Seconds : melee.RoutTime, melee.FleeDistance);
                    break;
                case ReactionResponse.Roar:
                    Stagger(rule.Seconds > 0f ? rule.Seconds : 1.2f);
                    if (Animation != null)
                        Animation.Appear();
                    Voice?.Shout();
                    break;
                case ReactionResponse.AddTag:
                    Mods.AddTag(rule.Tag, rule.Seconds);
                    break;
                case ReactionResponse.Notice:
                    Senses.Notice(false);
                    break;
            }
        }

        // One hop: the unaware ones of its pack (any distance), else within AlertRadius, come to search `point` in a hurry
        // (they don't pass it on).
        void CallNeighbours(Vector3 point)
        {
            if (Pack != null)
            {
                for (int i = 0; i < Pack.Members.Count; i++)
                {
                    EnemyBrain other = Pack.Members[i];
                    if (other != this && !other.IsDead && !other.Senses.Alerted)
                        other.Senses.Investigate(point, urgent: true);
                }
                return;
            }
            if (_registry == null)
                return;
            float radius = _definition.AlertRadius;
            for (int i = 0; i < _registry.Count; i++)
            {
                EnemyBrain other = _registry[i];
                if (other != this && !other.IsDead && !other.Senses.Alerted
                    && FlatMath.SqrDistance(transform.position, other.transform.position) <= radius * radius)
                    other.Senses.Investigate(point, urgent: true);
            }
        }

        // One think (EnemyManager): ends a flinch that ran out; nothing while appearing or staggered, else a look for the
        // player, its modifiers, flight and routine, and a tick of the tree.
        internal void Think()
        {
            float now = Time.time;
            float deltaTime = _lastThinkAt > 0f ? Mathf.Min(now - _lastThinkAt, 1f) : 0f;
            _lastThinkAt = now;
            if (_flinchEnd > 0f && now >= _flinchEnd)
            {
                _flinchEnd = 0f;
                Stats.RemoveModifiers(FlinchSource);
            }
            if (_holdEnd > 0f && now >= _holdEnd)
            {
                _holdEnd = 0f;
                Stats.RemoveModifiers(HoldSource);
            }
            Mods.Tick(now, deltaTime);
            if (now < _resumeAt)
                return;
            if (_staggerEnd > 0f)
            {
                if (now < _staggerEnd)
                    return;
                _staggerEnd = 0f;
            }
            if (_appearEnd > 0f)
            {
                if (Time.time < _appearEnd)
                    return;
                _appearEnd = 0f;
                if (Animation != null)
                    Animation.EndAppear();
            }
            if (!Senses.Tick(now))
                return;
            if (Flight != null && !Flight.Tick(now, deltaTime))
                return;
            if (_ecology != null && !_ecology.Tick(this, now, deltaTime))
                return;
            Tree.Tick();
        }

        // Switches the legs it moves with (EnemyFlight: taking off, landing).
        internal void UseLegs(IEnemyLegs legs) => _legs = legs;

        // Chooses its target again at its next think (it noticed or lost the player).
        internal void RetargetNow() => _nextRetarget = 0f;

        // Lost the player: drops them as a target and chooses again at once (its objective, or nothing).
        internal void DropPlayer()
        {
            _nextRetarget = 0f;
            if (_target != null && _target.Kind == TargetKind.Player)
                Target = null;
        }

        // Provoked (the dog bit it, or bit a neighbour): it may go for `target` until `until`, but only while it's within `reach`
        // (melee reach plus a little; a thrower's range): it never chases. Checked on every think in ChooseTarget.
        public void Retaliate(ITargetable target, float until, float reach)
        {
            _retaliate = target;
            _retaliateUntil = until;
            _retaliateReach = reach;
            _nextRetarget = 0f;
        }

        public bool Retaliating => _retaliate != null;

        public static bool KeepsRetaliating(Vector3 self, Vector3 target, float reach, float now, float until, bool targetable) =>
            targetable && now < until && FlatMath.SqrDistance(self, target) <= reach * reach;

        // Picks what to hunt (TargetSelector) every RetargetInterval, or at once when the current one can't be targeted any more,
        // a barrier started or stopped blocking (a gap opened: TargetSelector decides who goes through and who keeps breaking),
        // or it noticed or lost the player. Unaware, it goes for its orders' objective; arrived there, it roams there. A hostile
        // kind near it (EnemyEcology: factions) is a target too.
        public ITargetable ChooseTarget()
        {
            MeleeSettings melee = _definition.Melee;
            if (melee == null)
                return Target = null;
            // Withdrawn (a raid's dawn): it stops fighting and wanders until SpawnService takes it out of sight.
            if (Spawnable != null && Spawnable.State == SpawnState.Leaving)
            {
                _retaliate = null;
                return Target = null;
            }
            if (_retaliate != null)
            {
                if (KeepsRetaliating(transform.position, _retaliate.Transform.position, _retaliateReach, Time.time, _retaliateUntil, _retaliate.IsTargetable))
                    return Target = _retaliate;
                _retaliate = null;
                _nextRetarget = 0f;
            }
            if (_target != null && _target.IsTargetable && Time.time < _nextRetarget && _barrierVersion == _targets.BarrierVersion)
                return _target;
            _nextRetarget = Time.time + melee.RetargetInterval;
            _barrierVersion = _targets.BarrierVersion;
            var rules = new BreachRules(melee.BreachCandidates, melee.FinishBreachBlows * Stats.Get(EnemyStat.AttackDamage), melee.GapDetour,
                melee.BreakerShare, melee.MinBreakers, melee.GapSpacing, melee.GapNear, 2f * Legs.Radius);
            ITargetable objective = _orders.Objective == TargetKind.Farm ? _targetRegistry.Farm : null;
            ITargetable choice = _targets.Choose(this, transform.position, _definition.Targets, _target, rules, Senses.Alerted, objective);
            if (choice == null && _ecology != null)
                choice = _ecology.HostileNear(this);
            if (choice != null && ReferenceEquals(choice, objective)
                && FlatMath.SqrDistance(transform.position, choice.Transform.position) <= melee.ObjectiveRadius * melee.ObjectiveRadius)
            {
                if (_target != null)
                    Legs.Rehome();
                choice = null;
            }
            return Target = choice;
        }

        // 0..1 from the game's "enemies" stream: its gameplay rolls (which attack, when to dodge).
        public float NextRoll() => _rolls != null ? _rolls.Value : Random.value;

        void CacheParts()
        {
            if (Mover != null)
                return;
            Mover = GetComponent<EnemyMover>();
            Tree = GetComponent<BehaviorTree>();
            // A missing component is Unity's fake null: made a real null so `Animation?.` checks hold.
            Animation = GetComponent<EnemyAnimator>();
            if (Animation == null)
                Animation = null;
            Body = GetComponent<EnemyBody>();
            Spawnable = GetComponent<Spawnable>();
            _eyes = GetComponent<EnemyEyes>();
            _eliteLook = GetComponent<EliteLook>();
            _rankLook = GetComponent<RankLook>();
            _air = GetComponent<AirLegs>();
            _restScale = transform.localScale;
            if (Animation != null && Animation.Animator != null && Animation.Animator.transform != transform)
                Mover.SetModel(Animation.Animator.transform);
        }

        // Its kind's hit, critical and kill effects, made when the enemy is (prewarming makes them before a fight).
        void PrewarmEffects(EffectPool effects)
        {
            EnemyReactionSettings reaction = _definition != null ? _definition.Reaction : null;
            if (reaction == null)
                return;
            effects.Prewarm(reaction.HitEffect, reaction.EffectPrewarm);
            effects.Prewarm(reaction.CriticalEffect, reaction.EffectPrewarm);
            effects.Prewarm(reaction.KillEffect, reaction.EffectPrewarm);
        }

        void StopActing(bool died)
        {
            // A body falling from the air keeps its flight ticking until it lands (Flight.Died).
            if (!died)
                Flight?.Stopped();
            _appearRequested = false;
            _orders = default;
            Target = null;
            _slots?.Release(this);
            _targets?.Forget(this);
            Combat.DropPending();
            if (Pack != null)
            {
                _packs.Leave(Pack, this, died);
                Pack = null;
            }
            _registry?.Remove(this);
            if (_grassBending != null)
                _grassBending.Remove(transform);
            if (Tree != null)
                using (StopMarker.Auto())
                    Tree.StopBehavior(false);
            if (Mover != null)
                Legs.Halt();
        }

        void Activate()
        {
            if (RegistryIndex >= 0)
                return;
            CacheParts();
            _legs = null;
            Combat.Reset();
            _nextRetarget = 0f;
            LastTarget = null;
            _appearEnd = 0f;
            _flinchEnd = 0f;
            _holdEnd = 0f;
            _staggerEnd = 0f;
            _lastThinkAt = 0f;
            Senses.Reset(Time.time);
            Vector2 size = _definition.SizeRange;
            _lifeScale = _restScale * (size.x > 0f && size.y > 0f ? Mathf.Lerp(size.x, size.y, NextRoll()) : 1f);
            transform.localScale = _lifeScale;
            if (_eliteLook != null)
                _eliteLook.Apply(false);
            if (_eyes != null)
            {
                _eyes.SetMaterial(null);
                _eyes.SetWarning(null);
            }
            Stats = new EnemyStats(_definition);
            Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, this,
                multiply: CrowdSpread.SpeedFactor(_definition.SpeedVariance, NextRoll())));
            Mods.Reset();
            // A ranked kind is never elite: its rank is its tier (a fresh instance's orders came before Start; pooled ones get
            // theirs after, in OnSpawned, which re-ranks it).
            if (_definition.Ranks != null)
                Mods.MakeRank(_orders.Rank > 0 ? _orders.Rank : _definition.Ranks.Pick(_random != null ? _random.Stream(RankStream).Value : Random.value));
            else
            {
                if (_definition.Elite != null && !_orders.NeverElite && _random != null && _random.Stream(EliteStream).Chance(_definition.Elite.Chance))
                    Mods.MakeElite(_definition.Elite);
                // A fresh instance takes its orders before Start activates it (pooled ones get them after, in OnSpawned).
                if (_orders.Elite && !Mods.IsElite && _definition.Elite != null)
                    Mods.MakeElite(_definition.Elite);
            }
            if (_orders.Alerted)
                Senses.StartAlerted(Time.time);
            Stats.Changed += ApplyStat;
            Mover.Initialize(_navigation, _definition, Stats);
            Mover.Territory = _orders.Territory;
            if (_definition.Flight != null && _air != null)
            {
                Flight ??= new EnemyFlight(this, _air);
                _air.Territory = _orders.Territory;
                Flight.Begin(_definition.Flight, _flights);
            }
            else
                Flight = null;
            if (Body != null)
                Body.Revive(Stats, _definition.Reaction);
            if (Animation != null)
                Animation.Initialize(_definition.Animation);
            Voice.Reset(_definition.Sounds);
            _ecology?.Begin(this);
            Tree.StartBehavior();
            // Woken off-stage while its pool prewarms: set up (the cost paid now) but not in play, so nothing ticks it.
            if (Spawnable != null && Spawnable.State == SpawnState.Warming)
                return;
            _registry.Add(this);
            if (_grassBending != null)
                _grassBending.Add(transform, _definition.GrassBendRadius);
            if (_appearRequested)
                BeginAppear();
        }

        void BeginAppear()
        {
            _appearRequested = false;
            _appearEnd = Mathf.Max(Time.time + _definition.AppearTime + Random.Range(0f, _definition.AppearJitter), 0.0001f);
            if (Animation != null)
                Animation.Appear();
        }

        void ApplyStat(EnemyStat stat)
        {
            switch (stat)
            {
                case EnemyStat.MoveSpeed:
                    float speed = Stats.Get(stat);
                    Mover.SetSpeed(speed);
                    if (_air != null)
                        _air.SetSpeed(speed);
                    break;
                case EnemyStat.MaxHealth:
                    if (Body != null)
                        Body.SetMaxHealth(Stats.Get(stat));
                    break;
            }
        }
    }
}
