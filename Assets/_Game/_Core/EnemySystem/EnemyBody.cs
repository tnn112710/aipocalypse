using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.RandomSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using Sirenix.OdinInspector;
using Unity.Profiling;
using UnityEngine;
using VContainer;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An enemy's physical side: takes hits, knockback and its stagger meter (flinch, stumble, stagger: EnemyBrain), its armour plates
    // (restored each life; a break staggers it), reacts and cries, and when killed lies, sinks and disables itself
    // (enabling revives it). No Update: EnemyBodyManager advances it while it moves or dies. A body that rolled loot (its
    // kind's LootTable, into its LootContainer) lies until it's emptied, then sinks a little later.
    [RequireComponent(typeof(EnemyBrain), typeof(EnemyMover))]
    public sealed class EnemyBody : MonoBehaviour, ITargetable, IShowsOwnHits, IFinishable
    {
        const string LootStream = "loot";
        // A broken plate staggers it this many times its profile's StaggerTime.
        const float PlateBreakStagger = 1.5f;

        [SerializeField, Tooltip("Sinks into the ground after death: the Model (or mesh) child")] Transform _visual;

        [ShowInInspector, ReadOnly, HideInEditorMode] Health _health;

        readonly List<Collider> _colliders = new();
        readonly List<ItemInstance> _lootRoll = new();
        EnemyBodyManager _manager;
        EffectPool _effects;
        SpawnService _spawns;
        EnemySystemSettings _system;
        RandomStream _lootRandom;
        EnemyBrain _brain;
        EnemyReactionSettings _settings;
        Knockback _knockback;
        StaggerMeter _stagger;
        EnemyEyes _eyes;
        LootContainer _loot;
        Vector3 _visualRest;
        DeathTumble _tumble;
        float _killPower;
        float _deadFor;
        SkinnedMeshRenderer[] _flashRenderers;
        BodyTint _tint;
        readonly ShotFrame _shots = new();
        ArmorPlate[] _plates = System.Array.Empty<ArmorPlate>();
        BreakablePart[] _parts = System.Array.Empty<BreakablePart>();
        HitFlinchManager _flinches;
        Vector3 _lungeVelocity;
        float _lungeEnd;
        TailSpringManager _tails;
        TailSpring _tail;
        HitFlinch _flinch;
        bool _flinchBuilt;

        // When it last lost health (Time.time): the HUD shows its bar for a while after.
        public float LastHurtAt { get; private set; } = float.NegativeInfinity;

        public bool IsDead { get; private set; }
        public Health Health => _health;
        public Transform Visual => _visual;

        // Lying in wait (the Ambush tree): its body sunk `depth` metres into the ground; 0 = back up.
        public void SetBuried(float depth)
        {
            if (_visual != null && !IsDead)
                _visual.localPosition = _visualRest + Vector3.down * (depth / Mathf.Max(0.01f, transform.lossyScale.y));
        }
        // A target for enemies of a hostile faction (EnemyEcology).
        public Transform Transform => transform;
        public TargetKind Kind => TargetKind.Creature;
        public bool IsTargetable => !IsDead && isActiveAndEnabled;

        // Metres from its feet to the top of its body at its current size (its skinned meshes' bounds, measured once at scale
        // 1): where things shown over it go (health bars).
        public float Height
        {
            get
            {
                if (_height <= 0f)
                    _height = MeasureHeight();
                return _height * transform.lossyScale.y;
            }
        }

        float _height;

        float MeasureHeight()
        {
            float top = 0f;
            if (_visual != null)
                foreach (SkinnedMeshRenderer skin in _visual.GetComponentsInChildren<SkinnedMeshRenderer>())
                    top = Mathf.Max(top, skin.bounds.max.y - transform.position.y);
            return Mathf.Max(top / Mathf.Max(transform.lossyScale.y, 0.01f), 0.5f);
        }
        // Dead and lying with loot to search.
        public bool HoldsLoot { get; private set; }
        public LootContainer Loot => _loot;
        // In EnemyBodyManager's active list.
        internal bool Tracked { get; set; }
        // This death's id (EnemyBodyManager.Corpses): the enemies that found the body remember it.
        public int CorpseId { get; internal set; }

        [Inject]
        void Construct(EnemyBodyManager manager, EnemySystemSettings settings, EffectPool effects, RandomService random, IObjectResolver resolver)
        {
            // Optional: without the scene's SpawnService a loot burst instantiates its pickups.
            resolver.TryResolve(out _spawns);
            resolver.TryResolve(out _flinches);
            resolver.TryResolve(out _tails);
            _manager = manager;
            _effects = effects;
            _system = settings;
            _lootRandom = random.Stream(LootStream);
            uint layer = settings.RenderingLayer.value;
            if (layer == 0)
                return;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                r.renderingLayerMask |= layer;
        }

        // On every activation (EnemyBrain): full health from the stats, colliders back on, the visual back in place.
        public void Revive(EnemyStats stats, EnemyReactionSettings settings)
        {
            if (_brain == null)
            {
                _brain = GetComponent<EnemyBrain>();
                _eyes = GetComponent<EnemyEyes>();
                foreach (Collider c in GetComponentsInChildren<Collider>(true))
                    if (!c.isTrigger)
                        _colliders.Add(c);
                if (_visual != null)
                    _visualRest = _visual.localPosition;
                _tumble = new DeathTumble(_visual, _visualRest);
                if (TryGetComponent(out _loot))
                    _loot.Emptied += OnLootEmptied;
                _flashRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
                _tint = new BodyTint(_flashRenderers);
                _plates = GetComponentsInChildren<ArmorPlate>(true);
                foreach (ArmorPlate plate in _plates)
                    plate.Broken += OnPlateBroken;
                _parts = GetComponentsInChildren<BreakablePart>(true);
                foreach (BreakablePart part in _parts)
                    part.Broken += OnPartBroken;
            }
            foreach (ArmorPlate plate in _plates)
                plate.Restore();
            foreach (BreakablePart part in _parts)
                part.Restore();
            _tint.Reset();
            _settings = settings;
            if (!_flinchBuilt && _brain.Animation != null)
            {
                _flinchBuilt = true;
                Renderer visible = _flashRenderers.Length > 0 ? _flashRenderers[0] : null;
                _flinch = HitFlinch.For(_brain.Animation.Animator, visible, settings != null ? settings.FlinchBones : null);
                _tail = TailSpring.For(_brain.Animation.Animator, visible, _brain.Definition != null ? _brain.Definition.Animation : null, this);
            }
            _flinch?.Reset();
            _tail?.Reset();
            _lungeEnd = 0f;
            _tails?.Track(_tail);
            _knockback = settings != null ? new Knockback(settings) : null;
            _stagger = settings != null && settings.Stagger != null ? new StaggerMeter(settings.Stagger) : null;
            _health = new Health(stats.Get(EnemyStat.MaxHealth));
            if (IsDead)
                _manager?.RemoveCorpse(this);
            IsDead = false;
            _deadFor = 0f;
            if (HoldsLoot)
                _manager?.RemoveLootBody(this);
            HoldsLoot = false;
            if (_loot != null)
            {
                _loot.Clear();
                _loot.SetSearchable(false);
            }
            foreach (Collider c in _colliders)
                c.enabled = true;
            _tumble.Stop();
            if (_visual != null)
                _visual.localPosition = _visualRest;
            if (_eyes != null)
                _eyes.SetLit(true);
        }

        public void SetMaxHealth(float max) => _health?.SetMax(max);

        // A flinch's slow, eased by its rank (EnemyBrain.StaggerTaken): steady rifle fire holds a rank I rusher back, a rank III
        // pushes through it (user, 2026-12-12 playtest: a rank III Fighter never reached a standing AK).
        float FlinchSlow(float slow) => Mathf.Lerp(slow, 1f, 1f - _brain.Mods.StaggerTaken);

        static readonly ProfilerMarker TakeDamageMarker = new("Aipocalypse.EnemyBody.TakeDamage");
        static readonly ProfilerMarker DieMarker = new("Aipocalypse.EnemyBody.Die");
        static readonly ProfilerMarker LootMarker = new("Aipocalypse.EnemyBody.Loot");
        static readonly ProfilerMarker CorpseMarker = new("Aipocalypse.EnemyBody.CorpseEffect");
        static readonly ProfilerMarker DeathClipMarker = new("Aipocalypse.EnemyBody.DeathClip");

        public DamageResult TakeDamage(in DamageInfo info)
        {
            using var _ = TakeDamageMarker.Auto();
            if (IsDead || _health == null)
                return default;
            // A boss roaring into its next phase shrugs everything off (its bar shows it can't be hurt).
            if (_brain.Mods.Invulnerable)
            {
                Flash();
                return default;
            }
            float applied = _health.Damage(info.Amount);
            if (applied > 0f)
                LastHurtAt = Time.time;
            bool killed = _health.IsDead;
            // The player's hit makes it notice the player (and alarm its neighbours), even the one that kills it.
            _brain.Senses.NoticeHitFrom(info.Source);

            // This frame's gunshot power, all pellets of a blast added up (hit stop and point blank read it).
            _shots.Add(info, Time.frameCount);
            Vector3 push = info.Force;
            StaggerProfile weight = _settings != null ? _settings.Stagger : null;
            bool pointBlank = !killed && weight != null && weight.StaggerTime > 0f && _brain.Definition.Boss == null
                && _shots.TryPointBlank(info, transform.position, _settings);
            if (pointBlank)
                push *= _settings.PointBlankPush;
            float pushScale = weight != null ? weight.PushScale : 1f;
            if (killed)
            {
                Vector2 random = _settings.KillPushRandom;
                pushScale = Mathf.Max(pushScale, _settings.KillPushFloor) * _settings.KillPushScale * Random.Range(Mathf.Min(random.x, random.y), Mathf.Max(random.x, random.y));
                _knockback?.Add(push * pushScale, Mathf.Max(_settings.MaxKnockbackSpeed, _settings.MaxKillKnockbackSpeed));
            }
            // Committed to a blow (a charge, or a rank that holds its wind-up), hits don't push it back off its swing (user,
            // 2026-12-12: rifle fire shoved every lunge and hook short of the player).
            else if (!_brain.Combat.PushesThrough)
                _knockback?.Add(push * pushScale);
            HitReaction reaction = _stagger != null ? _stagger.Add(info.StaggerPower * _brain.Mods.StaggerTaken, info.Zone, info.Critical, Time.time) : HitReaction.Twitch;
            if (pointBlank)
                reaction = HitReaction.Stagger;
            if (push.sqrMagnitude < 0.0001f)
                push = transform.position - info.Point;
            bool heavy = reaction == HitReaction.Stagger || (_knockback != null && _knockback.Speed >= _settings.HeavyHitSpeed);
            if (killed)
            {
                _killPower = DeathTumble.KillPower(info.Type == DamageType.Gunshot ? _shots.Power : info.StaggerPower, weight != null ? weight.PushScale : 1f);
                Die(push);
            }
            else
            {
                if (reaction == HitReaction.Stagger)
                {
                    _brain.Stagger(weight.StaggerTime);
                    // Staggered by fire or a blow, it can be finished; the shove's own stagger never opens one.
                    if (info.Type != DamageType.Shove)
                        Glow(weight.StaggerTime);
                }
                else if (reaction == HitReaction.Stumble && !_brain.Combat.PushesThrough)
                    _brain.Stagger(weight.StumbleTime);
                else if ((reaction == HitReaction.Stumble || reaction == HitReaction.Flinch) && !_brain.Combat.PushesThrough)
                    _brain.Flinch(FlinchSlow(weight.FlinchSlow), weight.FlinchTime);
                // A stagger plays its own full-body clip when the kind has one, instead of the hit on top.
                _brain.Combat.CheckMorale(_health.Normalized);
                _brain.Mods.CheckPhase(_health.Normalized, _health.Max > 0f ? applied / _health.Max : 0f);
                bool staggerClip = reaction == HitReaction.Stagger && _brain.Animation != null && _brain.Animation.HasStagger;
                // Pushing through, it doesn't play a full-body hit over its run or its swing.
                float hold = _brain.Animation != null && !staggerClip && !(_brain.Combat.PushesThrough && reaction != HitReaction.Stagger) ? _brain.Animation.Hit(push, heavy) : 0f;
                if (hold > 0f)
                    _brain.Hold(hold);
                _brain.Voice?.Hurt();
            }
            Flash();
            Recoil(info, push, killed);
            if ((_knockback != null && (_knockback.Active || IsDead)) || _tint.Flashing)
                _manager?.Track(this);
            ShowHit(info, killed);
            return new DamageResult(applied, killed, reaction == HitReaction.Stagger && !killed);
        }

        // Every hit rocks the struck part (HitFlinch); a critical, melee or killing hit also freezes its pose for an instant, and
        // a gunshot for longer the heavier the frame's hits.
        void Recoil(in DamageInfo info, Vector3 push, bool killed)
        {
            if (_settings == null)
                return;
            if (_flinch != null)
            {
                _flinch.Kick(info.Zone, info.Point, push, info.StaggerPower, _settings);
                _flinches?.Track(_flinch);
            }
            if (_brain.Animation == null)
                return;
            float stop = killed ? _settings.HitStopKill : info.Critical ? _settings.HitStopCritical
                : info.Type is DamageType.Melee or DamageType.Shove ? _settings.HitStopMelee : 0f;
            if (info.Type == DamageType.Gunshot)
                stop = Mathf.Max(stop, ShotFrame.HitStop(_shots.Power, _settings));
            if (stop > 0f)
            {
                _brain.Animation.HitStop(stop);
                _manager?.Track(this);
            }
        }

        // Moves it at `velocity` (horizontal) for `seconds` on top of its walking (EnemyBrain.Lunge).
        public void Lunge(Vector3 velocity, float seconds)
        {
            velocity.y = 0f;
            _lungeVelocity = velocity;
            _lungeEnd = Time.time + seconds;
            _manager?.Track(this);
        }

        public void StopLunge() => _lungeEnd = 0f;

        // A shield or plate gave way: it reels (a long stagger) and fights on without it (EnemyBrain.GuardBroken).
        void OnPlateBroken(ArmorPlate plate)
        {
            if (IsDead || _brain == null)
                return;
            _brain.Mods.LosePlate(plate);
            StaggerProfile weight = _settings != null ? _settings.Stagger : null;
            if (weight != null && weight.Staggers)
            {
                _brain.Stagger(weight.StaggerTime * PlateBreakStagger);
                Glow(weight.StaggerTime * PlateBreakStagger);
            }
            _brain.Voice?.Hurt();
        }

        // A part gave way (a horn, a leg): its brain applies the part's effect (reel, limp, lost attacks); it can be finished
        // while it reels.
        void OnPartBroken(BreakablePart part)
        {
            if (IsDead || _brain == null)
                return;
            _brain.Mods.BreakPart(part);
            if (part.Effect.Stagger > 0f)
                Glow(part.Effect.Stagger);
            ThrowOff(part);
            _brain.Voice?.Hurt();
        }

        // The broken part's prop flies off where it was: up, back from where the body faces, spinning; at this body's size. A
        // part that stays on (a cracked cap) bursts there instead (the kind's kill effect: spores, blood).
        void ThrowOff(BreakablePart part)
        {
            if (_effects == null)
                return;
            if (part.FlyOff == null)
            {
                if (_settings != null && _settings.KillEffect != null)
                    _effects.Spawn(_settings.KillEffect, part.BrokenAt, Quaternion.LookRotation(Vector3.up));
                return;
            }
            PooledEffect prop = _effects.Spawn(part.FlyOff, part.BrokenAt, transform.rotation);
            if (prop == null)
                return;
            prop.transform.localScale = part.FlyOff.transform.localScale * transform.lossyScale.y;
            // In the colours the part wore (an elite's).
            Renderer worn = part.Visual != null ? part.Visual.GetComponent<Renderer>() : null;
            Renderer shown = prop.GetComponentInChildren<MeshRenderer>();
            if (worn != null && shown != null)
                shown.sharedMaterials = worn.sharedMaterials;
            if (!prop.TryGetComponent(out Rigidbody body))
                return;
            Vector3 away = -transform.forward * Random.Range(1.5f, 3f) + transform.right * Random.Range(-1.2f, 1.2f);
            body.linearVelocity = away + Vector3.up * Random.Range(3f, 4.5f);
            body.angularVelocity = Random.insideUnitSphere * 12f;
        }

        // Staggered by fire and still up: a finisher can take it (its body glows meanwhile).
        public bool CanBeFinished => !IsDead && _tint.Glowing;

        // Glows (the reaction settings' StaggerGlowColor) while it can be finished; a hit flash shows over it.
        void Glow(float seconds)
        {
            _tint.Glow(_settings, seconds);
            if (_tint.Glowing)
                _manager?.Track(this);
        }

        void Flash() => _tint.Flash(_settings);

        // Blood (the kind's effects): the hit spurts back towards the shooter, a kill sprays out along the shot.
        void ShowHit(in DamageInfo info, bool killed)
        {
            if (_effects == null || _settings == null)
                return;
            Vector3 along = info.Force.sqrMagnitude > 0.0001f ? info.Force.normalized : (transform.position - info.Point).normalized;
            if (along.sqrMagnitude < 0.0001f)
                along = -transform.forward;
            PooledEffect hit = info.Critical && _settings.CriticalEffect != null ? _settings.CriticalEffect : _settings.HitEffect;
            _effects.Spawn(hit, info.Point, Quaternion.LookRotation(-along));
            if (killed)
                _effects.Spawn(_settings.KillEffect, info.Point, Quaternion.LookRotation(along));
        }

        void Die(Vector3 push)
        {
            using var _ = DieMarker.Auto();
            IsDead = true;
            _deadFor = 0f;
            _manager?.AddCorpse(this);
            if (_knockback != null && _knockback.Active)
                _tumble.Start(_killPower, transform.InverseTransformDirection(_knockback.Velocity.normalized), _settings);
            if (_settings != null && _settings.CorpseEffect != null && _effects != null && _visual != null)
                using (CorpseMarker.Auto())
                    _effects.Spawn(_settings.CorpseEffect, transform.position, transform.rotation, _visual, _settings.CorpseTime + _settings.SinkTime);
            foreach (Collider c in _colliders)
                c.enabled = false;
            if (_eyes != null)
                _eyes.SetLit(false);
            _brain.Die();
            if (_brain.Animation != null)
                using (DeathClipMarker.Auto())
                    _brain.Animation.Die(push);
            _brain.Voice?.Death();
            RollLoot();
        }

        void RollLoot()
        {
            using var _ = LootMarker.Auto();
            if (_loot == null || _brain.Definition == null || _brain.Definition.Loot == null || _lootRandom == null)
                return;
            CorpseLoot.Roll(_brain.Definition.Loot, _brain.Definition.LootRolls + _brain.Mods.ExtraLootRolls, _lootRandom, _lootRoll);
            CorpseLoot.Burst(_lootRoll, transform.position, _system, _spawns, _manager?.LyingLoot);
            _loot.Fill(_lootRoll);
            HoldsLoot = !_loot.Items.IsEmpty;
            _loot.SetSearchable(HoldsLoot);
            if (HoldsLoot)
                _manager?.AddLootBody(this);
        }

        // The cap or dawn took its loot: it sinks now.
        internal void ExpireLoot()
        {
            if (!HoldsLoot)
                return;
            ReleaseLoot(0f);
            _loot.Clear();
        }

        void OnLootEmptied(LootContainer _)
        {
            if (IsDead && HoldsLoot)
                ReleaseLoot(_system != null ? _system.LootedBodySinkDelay : 0f);
        }

        // Stops holding the body: it sinks after `delay` seconds.
        void ReleaseLoot(float delay)
        {
            HoldsLoot = false;
            _manager?.RemoveLootBody(this);
            _loot.SetSearchable(false);
            if (_settings != null)
                _deadFor = Mathf.Max(0f, _settings.CorpseTime - delay);
        }

        // Returns false once there's nothing left to move (EnemyBodyManager drops it).
        internal bool Advance(float deltaTime)
        {
            if (!isActiveAndEnabled)
                return false;
            _brain.Animation?.TickHitStop();
            _tint.Advance(_settings, deltaTime, IsDead);
            if (_knockback != null)
            {
                Vector3 step = _knockback.Advance(deltaTime);
                if (step != Vector3.zero)
                    _brain.Legs.Push(step);
            }
            bool lunging = !IsDead && Time.time < _lungeEnd;
            if (lunging && _brain.Combat.LungeBlocked(_lungeVelocity * deltaTime))
            {
                _lungeEnd = 0f;
                lunging = false;
            }
            if (lunging)
                _brain.Legs.Push(_lungeVelocity * deltaTime);
            if (!IsDead)
                return (_knockback != null && _knockback.Active) || _tint.Busy || lunging;

            _deadFor += deltaTime;
            _tumble.Advance(deltaTime, _settings.TumbleTilt, transform.lossyScale.y);
            if (HoldsLoot)
            {
                // Its death clip has played out by CorpseTime: the Animator stops (it was set to animate off screen too).
                if (_deadFor >= _settings.CorpseTime && _brain.Animation != null)
                    _brain.Animation.Freeze();
                _deadFor = Mathf.Min(_deadFor, _settings.CorpseTime);
                return true;
            }
            float sink = Mathf.Clamp01((_deadFor - _settings.CorpseTime) / _settings.SinkTime);
            if (_visual != null)
                _visual.localPosition = _visualRest + Vector3.down * (sink * _settings.SinkDepth);
            if (sink < 1f)
                return true;
            gameObject.SetActive(false);
            return false;
        }
    }
}
