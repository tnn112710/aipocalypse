using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.RandomSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using Sirenix.OdinInspector;
using UnityEngine;
using VContainer;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An enemy's physical side: takes hits, knockback and its stagger meter (flinch, stumble, stagger: EnemyBrain), its armour plates
    // (restored each life; a break staggers it), reacts and cries, and when killed lies, sinks and disables itself
    // (enabling revives it). No Update: EnemyBodyManager advances it while it moves or dies. A body that rolled loot (its
    // kind's LootTable, into its LootContainer) lies until it's emptied, then sinks a little later.
    [RequireComponent(typeof(EnemyBrain), typeof(EnemyMover))]
    public sealed class EnemyBody : MonoBehaviour, IDamageable, IShowsOwnHits, IFinishable
    {
        const string LootStream = "loot";
        // A broken plate staggers it this many times its profile's StaggerTime.
        const float PlateBreakStagger = 1.5f;
        // One block for every flash: its only value is set right before each use.
        static MaterialPropertyBlock _flashBlock;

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
        EnemyMover _mover;
        EnemyReactionSettings _settings;
        Knockback _knockback;
        StaggerMeter _stagger;
        EnemyEyes _eyes;
        LootContainer _loot;
        Vector3 _visualRest;
        float _tumbleLeft, _tumbleAir, _tumbleLift, _killPower;
        Vector3 _tumbleAxis;
        Quaternion _tumbleRotation;
        float _deadFor;
        SkinnedMeshRenderer[] _flashRenderers;
        ArmorPlate[] _plates = System.Array.Empty<ArmorPlate>();
        BreakablePart[] _parts = System.Array.Empty<BreakablePart>();
        HitFlinchManager _flinches;
        Vector3 _lungeVelocity;
        float _lungeEnd;
        TailSpringManager _tails;
        TailSpring _tail;
        HitFlinch _flinch;
        bool _flinchBuilt;
        float _flashLeft;
        float _glowLeft;

        int _powerFrame = -1;
        float _framePower;
        bool _pointBlankDone;

        // When it last lost health (Time.time): the HUD shows its bar for a while after.
        public float LastHurtAt { get; private set; } = float.NegativeInfinity;

        public bool IsDead { get; private set; }
        public Health Health => _health;
        public Transform Visual => _visual;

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
                _mover = GetComponent<EnemyMover>();
                _eyes = GetComponent<EnemyEyes>();
                foreach (Collider c in GetComponentsInChildren<Collider>(true))
                    if (!c.isTrigger)
                        _colliders.Add(c);
                if (_visual != null)
                    _visualRest = _visual.localPosition;
                if (TryGetComponent(out _loot))
                    _loot.Emptied += OnLootEmptied;
                _flashRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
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
            ClearFlash();
            _glowLeft = 0f;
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
            if (_visual != null)
                _visual.localPosition = _visualRest;
            if (_tumbleLeft > 0f && _visual != null)
                _visual.localRotation = _tumbleRotation;
            _tumbleLeft = 0f;
            if (_eyes != null)
                _eyes.SetLit(true);
        }

        public void SetMaxHealth(float max) => _health?.SetMax(max);

        public DamageResult TakeDamage(in DamageInfo info)
        {
            if (IsDead || _health == null)
                return default;
            // A boss roaring into its next phase shrugs everything off (its bar shows it can't be hurt).
            if (_brain.Invulnerable)
            {
                Flash();
                return default;
            }
            float applied = _health.Damage(info.Amount);
            if (applied > 0f)
                LastHurtAt = Time.time;
            bool killed = _health.IsDead;
            // The player's hit makes it notice the player (and alarm its neighbours), even the one that kills it.
            _brain.NoticeHitFrom(info.Source);

            // This frame's gunshot power, all pellets of a blast added up (hit stop and point blank read it).
            if (_powerFrame != Time.frameCount)
            {
                _powerFrame = Time.frameCount;
                _framePower = 0f;
                _pointBlankDone = false;
            }
            if (info.Type == DamageType.Gunshot)
                _framePower += info.StaggerPower;
            Vector3 push = info.Force;
            StaggerProfile weight = _settings != null ? _settings.Stagger : null;
            bool pointBlank = !killed && PointBlank(info, weight);
            if (pointBlank)
                push *= _settings.PointBlankPush;
            float pushScale = weight != null ? weight.PushScale : 1f;
            if (killed)
            {
                Vector2 random = _settings.KillPushRandom;
                pushScale = Mathf.Max(pushScale, _settings.KillPushFloor) * _settings.KillPushScale * Random.Range(Mathf.Min(random.x, random.y), Mathf.Max(random.x, random.y));
                _knockback?.Add(push * pushScale, Mathf.Max(_settings.MaxKnockbackSpeed, _settings.MaxKillKnockbackSpeed));
            }
            else
                _knockback?.Add(push * pushScale);
            HitReaction reaction = _stagger != null ? _stagger.Add(info.StaggerPower, info.Zone, info.Critical, Time.time) : HitReaction.Twitch;
            if (pointBlank)
                reaction = HitReaction.Stagger;
            if (push.sqrMagnitude < 0.0001f)
                push = transform.position - info.Point;
            bool heavy = reaction == HitReaction.Stagger || (_knockback != null && _knockback.Speed >= _settings.HeavyHitSpeed);
            if (killed)
            {
                // Heavier kinds take more to throw: the square root of their push scale (Medium 0.71, Heavy 0.39, a boss never).
                _killPower = (info.Type == DamageType.Gunshot ? _framePower : info.StaggerPower) * Mathf.Sqrt(weight != null ? weight.PushScale : 1f);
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
                else if (reaction == HitReaction.Stumble && !_brain.Committed)
                    _brain.Stagger(weight.StumbleTime);
                else if (reaction == HitReaction.Stumble)
                    _brain.Flinch(weight.FlinchSlow, weight.FlinchTime);
                else if (reaction == HitReaction.Flinch)
                    _brain.Flinch(weight.FlinchSlow, weight.FlinchTime);
                // A stagger plays its own full-body clip when the kind has one, instead of the hit on top.
                _brain.CheckMorale(_health.Normalized);
                _brain.CheckPhase(_health.Normalized);
                bool staggerClip = reaction == HitReaction.Stagger && _brain.Animation != null && _brain.Animation.HasStagger;
                float hold = _brain.Animation != null && !staggerClip ? _brain.Animation.Hit(push, heavy) : 0f;
                if (hold > 0f)
                    _brain.Hold(hold);
                _brain.Voice?.Hurt();
            }
            Flash();
            Recoil(info, push, killed);
            if ((_knockback != null && (_knockback.Active || IsDead)) || _flashLeft > 0f)
                _manager?.Track(this);
            ShowHit(info, killed);
            return new DamageResult(applied, killed, reaction == HitReaction.Stagger && !killed);
        }

        // A blast from up close (this frame's gunshots past PointBlankPower within PointBlankRange of the shooter) staggers it
        // outright, once a frame; never a boss.
        bool PointBlank(in DamageInfo info, StaggerProfile weight)
        {
            if (_pointBlankDone || _settings == null || info.Type != DamageType.Gunshot || info.Source == null || weight == null
                || weight.StaggerTime <= 0f || _brain.Definition.Boss != null || _framePower < _settings.PointBlankPower)
                return false;
            Vector3 offset = transform.position - info.Source.transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > _settings.PointBlankRange * _settings.PointBlankRange)
                return false;
            _pointBlankDone = true;
            return true;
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
                stop = Mathf.Max(stop, Mathf.Min((_framePower - _settings.HitStopPowerFloor) * _settings.HitStopPerPower, _settings.HitStopPowerMax));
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
            _brain.LosePlate(plate);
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
            _brain.BreakPart(part);
            if (part.Effect.Stagger > 0f)
                Glow(part.Effect.Stagger);
            ThrowOff(part);
            _brain.Voice?.Hurt();
        }

        // The broken part's prop flies off where it was: up, back from where the body faces, spinning; at this body's size.
        void ThrowOff(BreakablePart part)
        {
            if (part.FlyOff == null || _effects == null)
                return;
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
        public bool CanBeFinished => !IsDead && _glowLeft > 0f;

        // Glows (the reaction settings' StaggerGlowColor) while it can be finished; a hit flash shows over it.
        void Glow(float seconds)
        {
            if (_settings == null || _settings.StaggerGlowColor.a <= 0f || _flashRenderers == null)
                return;
            _glowLeft = seconds;
            ApplyColor(_settings.StaggerGlowColor);
            _manager?.Track(this);
        }

        void ApplyColor(Color color)
        {
            _flashBlock ??= new MaterialPropertyBlock();
            _flashBlock.SetColor(_settings.HitFlashProperty, color);
            foreach (SkinnedMeshRenderer r in _flashRenderers)
                r.SetPropertyBlock(_flashBlock);
        }

        // The body lights up for a moment. A property block takes a renderer off the SRP Batcher, so it's only on while the
        // flash lasts.
        void Flash()
        {
            if (_settings == null || _settings.HitFlashTime <= 0f || _flashRenderers == null || _flashRenderers.Length == 0)
                return;
            _flashBlock ??= new MaterialPropertyBlock();
            _flashBlock.SetColor(_settings.HitFlashProperty, _settings.HitFlashColor);
            foreach (SkinnedMeshRenderer r in _flashRenderers)
                r.SetPropertyBlock(_flashBlock);
            _flashLeft = _settings.HitFlashTime;
        }

        void ClearFlash()
        {
            if (_flashLeft <= 0f || _flashRenderers == null)
                return;
            _flashLeft = 0f;
            foreach (SkinnedMeshRenderer r in _flashRenderers)
                r.SetPropertyBlock(null);
        }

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
            IsDead = true;
            _deadFor = 0f;
            StartTumble();
            if (_settings != null && _settings.CorpseEffect != null && _effects != null && _visual != null)
                _effects.Spawn(_settings.CorpseEffect, transform.position, transform.rotation, _visual, _settings.CorpseTime + _settings.SinkTime);
            foreach (Collider c in _colliders)
                c.enabled = false;
            if (_eyes != null)
                _eyes.SetLit(false);
            _brain.Die();
            if (_brain.Animation != null)
                _brain.Animation.Die(push);
            _brain.Voice?.Death();
            RollLoot();
        }

        // A heavy kill (knockback past TumbleSpeed) throws the body up on an arc and tips it away from the shot (the visual only:
        // the agent slides with the knockback below it).
        void StartTumble()
        {
            _tumbleLeft = 0f;
            if (_settings == null || _visual == null || _knockback == null || !_knockback.Active || _killPower < _settings.TumblePower)
                return;
            float lift = Mathf.Min(_killPower * _settings.TumbleLift, _settings.TumbleMaxLift);
            _tumbleLift = lift;
            _tumbleAir = 2f * lift / Mathf.Abs(Physics.gravity.y);
            _tumbleLeft = _tumbleAir;
            Vector3 along = transform.InverseTransformDirection(_knockback.Velocity.normalized);
            _tumbleAxis = Vector3.Cross(Vector3.up, along).normalized;
            _tumbleRotation = _visual.localRotation;
        }

        void Tumble(float deltaTime)
        {
            if (_tumbleLeft <= 0f)
                return;
            _tumbleLeft = Mathf.Max(0f, _tumbleLeft - deltaTime);
            float t = _tumbleAir - _tumbleLeft;
            float height = Mathf.Max(0f, _tumbleLift * t - 0.5f * Mathf.Abs(Physics.gravity.y) * t * t);
            float tilt = Mathf.Sin(Mathf.PI * t / _tumbleAir) * _settings.TumbleTilt;
            _visual.localPosition = _visualRest + Vector3.up * (height / Mathf.Max(transform.lossyScale.y, 0.01f));
            _visual.localRotation = Quaternion.AngleAxis(tilt, _tumbleAxis) * _tumbleRotation;
            if (_tumbleLeft <= 0f)
            {
                _visual.localPosition = _visualRest;
                _visual.localRotation = _tumbleRotation;
            }
        }

        void RollLoot()
        {
            LootTable table = _brain.Definition != null ? _brain.Definition.Loot : null;
            if (_loot == null || table == null || _lootRandom == null)
                return;
            _lootRoll.Clear();
            int rolls = Mathf.Max(1, _brain.Definition.LootRolls);
            for (int i = 0; i < rolls; i++)
                table.Roll(_lootRandom, _lootRoll);
            BurstLoot();
            _loot.Fill(_lootRoll);
            HoldsLoot = !_loot.Items.IsEmpty;
            _loot.SetSearchable(HoldsLoot);
            if (HoldsLoot)
                _manager?.AddLootBody(this);
        }

        // Auto-collected loot (Tokens) leaves the roll and flies out of the body as a few pickups, for the pickup magnet.
        void BurstLoot()
        {
            int pieces = _system != null ? _system.LootBurstPieces : 0;
            if (pieces <= 0)
                return;
            Vector3 from = transform.position + Vector3.up * _system.LootBurstHeight;
            for (int i = _lootRoll.Count - 1; i >= 0; i--)
            {
                ItemInstance stack = _lootRoll[i];
                ItemDefinition definition = stack.Definition;
                if (!definition.AutoCollect || definition.Prefab == null)
                    continue;
                _lootRoll.RemoveAt(i);
                int left = stack.Count;
                for (int piece = Mathf.Min(pieces, left); piece > 0; piece--)
                {
                    int share = Mathf.CeilToInt(left / (float)piece);
                    left -= share;
                    WorldItem pickup = SpawnPickup(definition.CreateInstance(share), from, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                    if (pickup == null)
                        continue;
                    Vector2 side = Random.insideUnitCircle * _system.LootBurstSpeed;
                    pickup.Throw(new Vector3(side.x, _system.LootBurstLift * Random.Range(0.7f, 1.1f), side.y));
                }
            }
        }

        // From SpawnService's pool when the pickup prefab is a Spawnable (Tokens), so a big kill doesn't instantiate a burst.
        WorldItem SpawnPickup(ItemInstance item, Vector3 position, Quaternion rotation)
        {
            if (_spawns == null || !item.Definition.Prefab.TryGetComponent(out Spawnable pooled))
                return WorldItem.Spawn(item, position, rotation, null);
            Spawnable spawned = _spawns.Spawn(pooled, position, rotation);
            WorldItem pickup = spawned != null ? spawned.GetComponent<WorldItem>() : null;
            pickup?.Hold(item);
            return pickup;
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
            if (_flashLeft > 0f && _flashLeft - deltaTime <= 0f)
            {
                ClearFlash();
                if (_glowLeft > 0f)
                    ApplyColor(_settings.StaggerGlowColor);
            }
            else if (_flashLeft > 0f)
                _flashLeft -= deltaTime;
            if (_glowLeft > 0f)
            {
                _glowLeft -= deltaTime;
                if (_glowLeft <= 0f || IsDead)
                {
                    _glowLeft = 0f;
                    if (_flashLeft <= 0f && _flashRenderers != null)
                        foreach (SkinnedMeshRenderer r in _flashRenderers)
                            r.SetPropertyBlock(null);
                }
            }
            if (_knockback != null)
            {
                Vector3 step = _knockback.Advance(deltaTime);
                if (step != Vector3.zero)
                    _mover.Push(step);
            }
            bool lunging = !IsDead && Time.time < _lungeEnd;
            if (lunging && _brain.LungeBlocked(_lungeVelocity * deltaTime))
            {
                _lungeEnd = 0f;
                lunging = false;
            }
            if (lunging)
                _mover.Push(_lungeVelocity * deltaTime);
            if (!IsDead)
                return (_knockback != null && _knockback.Active) || _flashLeft > 0f || lunging || _glowLeft > 0f;

            _deadFor += deltaTime;
            Tumble(deltaTime);
            if (HoldsLoot)
            {
                // Its death clip has played out by CorpseTime: the Animator stops (it was set to animate off screen too).
                if (_deadFor >= _settings.CorpseTime && _brain.Animation != null)
                    _brain.Animation.Freeze();
                _deadFor = Mathf.Min(_deadFor, _settings.CorpseTime);
                return true;
            }
            float sink =Mathf.Clamp01((_deadFor - _settings.CorpseTime) / _settings.SinkTime);
            if (_visual != null)
                _visual.localPosition = _visualRest + Vector3.down * (sink * _settings.SinkDepth);
            if (sink < 1f)
                return true;
            gameObject.SetActive(false);
            return false;
        }
    }
}
