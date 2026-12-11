using MB13.Aipocalypse.Core.AudioSystem;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.EnvironmentSystem;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.Ghosts;
using MB13.Aipocalypse.Core.HandSystem;
using MB13.Aipocalypse.Core.Interaction;
using MB13.Aipocalypse.Core.LocalizationSystem;
using MB13.Aipocalypse.Core.PlayerSystem.Needs;
using MB13.Aipocalypse.Core.Stats;
using MB13.Aipocalypse.Core.SurfaceSystem;
using MB13.Aipocalypse.Core.TimeSystem;
using MB13.Aipocalypse.Core.WeaponSystem;
using MB13.Aipocalypse.Core.World;
using MB13.Aipocalypse.Input;
using MessagePipe;
using Sirenix.OdinInspector;
using Unity.Cinemachine;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;
using VContainer;

namespace MB13.Aipocalypse.Core.PlayerSystem
{
    // The player's view: builds its parts, turns input into an intent and ticks them in order (look → move → vitals → head
    // motion → interaction → held item → pose sequence → light). Life and death: PlayerLife; move sounds: PlayerFeedback.
    [RequireComponent(typeof(CharacterController))]
    public sealed class Player : MonoBehaviour, IPlayer, IEquipmentOwner, IGunUser, IRepairer, ILooter, IConsumer
    {
        // Metres below the eye that auto-collected items fly to (about the chest).
        const float MagnetPullDrop = 0.5f;
        static readonly LocalizedString CantUseNow = Loc.Hud("use.cant_use");
        static readonly LocalizedString HealthFull = Loc.Hud("use.health_full");

        [SerializeField] PlayerTuning _tuning;
        [SerializeField] CharacterController _controller;
        [SerializeField, Tooltip("At eye height; head bob and landing dip move it")] Transform _cameraRoot;
        [SerializeField, Tooltip("Child of the camera root; pitch rotates it and the Cinemachine camera tracks it")] Transform _cameraPitch;
        [SerializeField, Tooltip("Its lens narrows while the held item zooms (aiming down sights)")] CinemachineCamera _camera;
        [SerializeField, FormerlySerializedAs("_weaponCamera"), Tooltip("Keeps the held model's field of view while the world zooms")] FirstPersonView _firstPersonView;
        [SerializeField] EquipmentConfig _equipmentConfig;
        [SerializeField] EquipmentRig _equipmentRig;
        [SerializeField, Tooltip("Optional: floating hands on the held item's grips")] FirstPersonHands _hands;
        [SerializeField, Tooltip("Starting reserve ammo, or infinite")] AmmoConfig _ammoConfig;
        [SerializeField, Tooltip("Optional: lights the dark around the player; a worn lantern takes it over. A child of the root")] Light _visionLight;
        [SerializeField, Tooltip("How dark it is for the vision light (Darkness source); the scene's director ticks it. None or no director = always day")]
        TimeOfDayWeight _darkness;

        InputService _input;
        TimeService _time;
        IStatProvider _stats;
        PlayerRegistry _registry;

        PlayerLife _life;
        PlayerMotor _motor;
        PlayerCameraRig _cameraRig;
        PlayerLook _look;
        PlayerHeadBob _headBob;
        HeldItemSway _heldSway;
        PlayerZoom _zoom;
        PlayerInteractor _interactor;
        PlayerWhistle _whistle;
        PlayerShove _shove;
        PlayerKillPayout _payout;
        System.IDisposable _groundShakes;
        HeldItemClearance _heldClearance;
        PlayerBreathing _breathing;
        PlayerBreathSound _breathSound;
        PlayerAim _aim;
        PoseSequencePlayer _sequence;
        PlayerFeedback _feedback;
        HeldItemDriver _held;
        readonly GrassCover _grassCover = new();
        float _nextCoverAt;
        PlayerRepair _repair;
        PlayerLooting _looting;
        ItemMagnet _magnet;
        PlayerEffects _effects;
        PlayerNeeds _needs;
        MovementReadout _readout;
        PlayerFooting _footing;
        float _lastHurtTime = float.NegativeInfinity;
        float _extraLoad;

        [ShowInInspector, ReadOnly, HideInEditorMode] public Health Health => _life?.Health;
        [ShowInInspector, ReadOnly, HideInEditorMode] public Stamina Stamina { get; private set; }
        [ShowInInspector, ReadOnly, HideInEditorMode] public Fatigue Fatigue { get; private set; }
        [ShowInInspector, ReadOnly, HideInEditorMode] public PlayerVision Vision { get; private set; }
        public Equipment Equipment { get; private set; }
        public AmmoReserve Ammo { get; private set; }
        public PlayerInteractor Interactor => _interactor;
        public PlayerRepair Repair => _repair;
        public PlayerWhistle Whistle => _whistle;
        public PlayerLooting Looting => _looting;
        public PlayerEffects Effects => _effects;
        public PlayerNeeds Needs => _needs;

        public T Part<T>() where T : class => _interactor as T ?? _repair as T ?? _whistle as T ?? _looting as T ?? _effects as T ?? _needs as T;
        public CarryLoad Load { get; private set; }
        public int LoadRefusals { get; private set; }
        public float Darkness => _darkness != null ? Mathf.Max(0f, _darkness.Weight) : 0f;
        public float ExtraLoad
        {
            get => _extraLoad;
            set
            {
                _extraLoad = Mathf.Max(0f, value);
                UpdateLoad();
            }
        }
        public HeldItem HeldItem => _equipmentRig != null ? _equipmentRig.Current : null;
        public bool IsDead => _life != null && _life.IsDead;
        // A pose sequence (dying, sitting…) has the camera and the body until it's stopped.
        public bool InSequence => _sequence != null && _sequence.IsPlaying;
        public bool SequenceSettled => _sequence != null && _sequence.IsSettled;
        public PoseSequence CurrentSequence => _sequence?.Current;
        public bool IsSprinting => _motor != null && _motor.IsSprinting;
        public bool IsCrouching => _motor != null && _motor.IsCrouching;
        public float Cover { get; private set; }
        public Vector2 CrosshairPosition => _aim != null ? _aim.CrosshairPosition : default;
        public float CrosshairSpread => _aim != null ? _aim.CrosshairSpread : 0f;
        // Where the player entered the scene; respawns go back there.
        public Vector3 SpawnPosition => _life != null ? _life.SpawnPosition : transform.position;
        public Transform View => _cameraPitch;
        public bool Invulnerable
        {
            get => _life != null && _life.Invulnerable;
            set
            {
                if (_life != null)
                    _life.Invulnerable = value;
            }
        }
        public bool IgnoredByEnemies { get; set; }
        public IPlayerIntentSource IntentSource { get; set; }
        public bool ShowMovementReadout { get; set; }
        public bool IsTargetable => !IsDead && !IgnoredByEnemies;

        Transform ITargetable.Transform => transform;
        TargetKind ITargetable.Kind => TargetKind.Player;
        Transform IWeaponUser.Eye => _cameraPitch;
        Transform IWeaponUser.Root => transform;
        AimOrigin IGunUser.AimFrom => _tuning.HeldItem.AimFrom;
        float IGunUser.AirSpreadScale => _stats.GetScale(StatId.AirSpreadScale);
        float IGunUser.FatigueRecoilScale => Fatigue.RecoilMultiplier;
        float IGunUser.SteadinessScale => _stats.GetScale(StatId.HeldItemSwayScale);
        AimWhileFiring IGunUser.AimWhileFiring => _tuning.HeldItem.AimWhileFiringAt(
            Mathf.RoundToInt(_stats.Get(StatId.AimWhileFiringLevel, _tuning.HeldItem.AimWhileFiringLevel)));
        Quaternion IGunUser.AimOffset => _heldSway.AimRotation;
        float IWeaponUser.MeleePower => Fatigue.MeleePower * _stats.GetScale(StatId.MeleePowerScale);

        bool IRepairer.HasTool => _repair != null && _repair.HasTool;
        bool IRepairer.IsRepairing => _repair != null && _repair.IsBusy;

        void IWeaponUser.Exert(float stamina) => Stamina.Spend(stamina * _stats.GetScale(StatId.AttackStaminaCostScale));

        void ILooter.BeginLoot(LootContainer container)
        {
            if (!IsDead && !InSequence)
                _looting?.Begin(container);
        }

        // Throws an item that's already out of the inventory to the ground in front (the inventory screen's drop).
        public void ThrowAway(ItemInstance item)
        {
            if (item != null && !item.IsEmpty)
                _interactor?.Throw(item, transform.eulerAngles.y + _tuning.Interaction.DropYaw);
        }

        [Inject]
        void Construct(InputService input, TimeService time, ControlSettings controls, IStatProvider stats, DamageService damage, AudioService audio,
            IPublisher<PlayerDied> died, IPublisher<PlayerDeathSequenceEnded> deathEnded, IPublisher<PlayerRevived> revived, PlayerRegistry registry,
            IObjectResolver resolver, SurfaceService surfaces, ScreenLog screenLog)
        {
            _input = input;
            if (Cheats.Enabled)
                _readout = new MovementReadout(screenLog);
            _time = time;
            _registry = registry;

            PlayerVitalsTuning vitals = _tuning.Vitals;
            // Consumable buffs sit over the base stats: everything below reads the buffed values.
            _effects = new PlayerEffects(stats, vitals.HealPauseOnHit);
            stats = _effects;
            _stats = stats;
            _life = new PlayerLife(this, transform, stats.Get(StatId.MaxHealth, vitals.MaxHealth), vitals, damage, died, deathEnded, revived);
            Stamina = new Stamina(stats.Get(StatId.MaxStamina, vitals.MaxStamina), vitals.StaminaRegenDelay, vitals.ExhaustionRecoverFraction, vitals.WindedTime);
            // Needs' tiers sit over the buffs: everything built after this reads the stats with hunger and thirst applied.
            if (_tuning.Needs != null)
            {
                _needs = new PlayerNeeds(_tuning.Needs, _effects, _life.Health, Stamina);
                stats = _needs.Stats;
                _stats = stats;
                // Built before this layer existed: a tier row on a max applies from the start.
                _life.Health.SetMax(stats.Get(StatId.MaxHealth, vitals.MaxHealth));
                Stamina.SetMax(stats.Get(StatId.MaxStamina, vitals.MaxStamina));
            }
            Fatigue = new Fatigue(vitals.Fatigue);
            _breathing = new PlayerBreathing(vitals.Breathing);
            _breathSound = new PlayerBreathSound(audio, _tuning.Sounds);
            _motor = new PlayerMotor(_controller, _tuning.Movement, stats, Stamina);
            _cameraRig = new PlayerCameraRig(_cameraRoot, _cameraPitch, _tuning.Camera.EyeHeight);
            _look = new PlayerLook(transform, _cameraRig, _tuning.Camera);
            _headBob = new PlayerHeadBob(_cameraRig, _tuning.Camera);
            _heldSway = new HeldItemSway(_tuning.HeldItem.HeldSway, _tuning.HeldItem.AimSway, stats);
            _zoom = new PlayerZoom(_camera, _firstPersonView, controls)
            {
                AimPunch = _tuning.Camera.AimPunch,
                AimPunchStiffness = _tuning.Camera.AimPunchStiffness,
            };
            _aim = new PlayerAim(_equipmentRig, _zoom);
            _interactor = new PlayerInteractor(_cameraPitch, gameObject, _tuning.Interaction);
            // Optional: scenes without the dog have no whistle fallback.
            resolver.TryResolve(out IWhistleFallback whistleFallback);
            _whistle = new PlayerWhistle(_cameraPitch, gameObject, _tuning.Interaction, audio, _tuning.Sounds.WhistleSound, whistleFallback);
            if (_tuning.Combat != null)
            {
                _shove = new PlayerShove(_cameraPitch, gameObject, _tuning.Combat, damage, audio, Stamina, _headBob);
                _payout = new PlayerKillPayout(this, _tuning.Combat, resolver.Resolve<ISubscriber<DamageDealt>>());
            }
            _groundShakes = resolver.Resolve<ISubscriber<GroundShook>>().Subscribe(
                shook => _headBob.AddTrauma(shook.At(Vector3.Distance(transform.position, shook.Position))));
            _heldClearance = new HeldItemClearance(_cameraPitch, transform, _tuning.HeldItem, _equipmentRig);
            if (_visionLight != null && _tuning.Vision != null)
                Vision = new PlayerVision(_visionLight, _tuning.Vision);
            _sequence = new PoseSequencePlayer(transform, _cameraRig, audio);
            // Optional: scenes without the spawn system's water have no wading.
            resolver.TryResolve(out IWaterLevel water);
            _footing = new PlayerFooting(_tuning.Movement, water);
            _feedback = new PlayerFeedback(_motor, _headBob, _heldSway, audio, _tuning.Sounds, _life, surfaces, transform, _tuning.Movement.GroundLayers,
                _footing);

            _life.Died += OnDied;
            _life.Hurt += OnHurt;
            _life.Reviving += OnReviving;
            _sequence.Ended += OnSequenceEnded;
            _motor.Landed += _life.OnLanded;
            _motor.Dodged += OnDodged;
            // The motor lives and dies with the player: no unsubscribe.
            _motor.LoadRefused += () => LoadRefusals++;
            _stats.Changed += OnStatsChanged;
            _looting = new PlayerLooting(_tuning.Interaction);

            if (_equipmentConfig != null && _equipmentRig != null)
            {
                Equipment = _equipmentConfig.CreateEquipment();
                _life.ArmourReduction = () => ArmourRule.TotalReduction(Equipment.Inventory.Gear);
                // Before the rig binds: its guns reload from it.
                Ammo = _ammoConfig != null ? _ammoConfig.CreateReserve(Equipment.Inventory) : new AmmoReserve(Equipment.Inventory);
                _magnet = new ItemMagnet(transform, Equipment, _tuning.Interaction, _stats);
                _interactor.Thrown += _magnet.Ignore;
                Equipment.EquipFirstImmediately();
                _equipmentRig.Bind(Equipment, this, resolver);
                _held = new HeldItemDriver(transform, Equipment, _equipmentRig, _equipmentConfig, _tuning, _motor, _look, _headBob, _zoom, _heldSway,
                    _aim, _heldClearance, _interactor, Stamina, Fatigue, _breathing, _hands);
                Equipment.Inventory.Changed += UpdateLoad;
                UpdateLoad();
            }
            else
            {
                Debug.LogError($"{name}: Equipment Config or Equipment Rig not assigned; equipment is off.", this);
                Ammo = new AmmoReserve(new Inventory(new ItemContainer(0), new ItemContainer(0), 0, 0f));
            }

            _repair = new PlayerRepair(gameObject, _cameraPitch, Equipment, _equipmentRig, _interactor, _tuning.Interaction);

            // Last, so views outside the prefab (HUD) see a fully built player.
            _registry.Register(this);
        }

        void Start()
        {
            if (_motor == null)
                Debug.LogError($"{name}: not injected. The Player prefab needs PlayerScope on its root.", this);
        }

        static readonly ProfilerMarker IntentMarker = new("Aipocalypse.Player.Intent");
        static readonly ProfilerMarker MoveMarker = new("Aipocalypse.Player.Move");
        static readonly ProfilerMarker VitalsMarker = new("Aipocalypse.Player.Vitals");
        static readonly ProfilerMarker InteractMarker = new("Aipocalypse.Player.Interact");
        static readonly ProfilerMarker HeldMarker = new("Aipocalypse.Player.Held");
        static readonly ProfilerMarker VisionMarker = new("Aipocalypse.Player.Vision");

        void Update()
        {
            float deltaTime = Time.deltaTime;
            bool paused = _time != null && _time.IsPaused;
            _breathSound?.SetPaused(paused);
            _sequence?.SetPaused(paused);
            if (_motor == null || deltaTime <= 0f)
                return;

            bool inSequence = InSequence;
            bool canAct = !IsDead && !inSequence && _input.GameplayEnabled;
            IntentMarker.Begin();
            PlayerIntent intent = canAct ? ReadIntent(deltaTime) : default;
            if (canAct && _shove != null)
                intent = _shove.Filter(intent, Equipment != null ? Equipment.SlotOf(HotbarKey.Melee) : -1, HeldItem is HeldGun,
                    IntentSource == null && _input.MeleeHeld, Time.time);
            HeldItem held = HeldItem;
            if (intent.Sprint && held != null && held.StopsSprint(intent.Fire, intent.Aim))
                intent.Sprint = false;
            IntentMarker.End();
            MoveMarker.Begin();
            _footing.Tick(transform.position);
            _motor.GroundMultiplier = _footing.SpeedScale;
            if (_footing.BlocksSprint)
                intent.Sprint = false;

            if (!inSequence)
                _look.Tick(intent.LookDegrees);
            _motor.Tick(intent, deltaTime);
            _cameraRig.SetCrouchDrop(_motor.CrouchEyeDrop);
            if (!IsDead)
                _magnet?.Tick(deltaTime, _cameraRoot.position + Vector3.down * MagnetPullDrop);
            // A lethal landing kills inside the motor tick: the rest of this frame already belongs to the dead.
            if (canAct && (IsDead || InSequence))
            {
                canAct = false;
                inSequence = InSequence;
                intent = default;
            }
            MoveMarker.End();
            VitalsMarker.Begin();
            if (!IsDead)
                _effects.Tick(deltaTime, Health);
            float regen = Stamina.RegenRate(_stats.Get(StatId.StaminaRegen, _tuning.Vitals.StaminaRegenPerSecond), _motor.IsIdle, _motor.IsWalking,
                _tuning.Vitals.WalkRegenShare);
            Stamina.Tick(deltaTime, regen, _motor.IsIdle || _motor.IsWalking);
            Fatigue.Tick(Stamina.Normalized, _stats.GetScale(StatId.FatiguePenaltyScale), deltaTime, Stamina.IsWinded);
            _needs?.Tick(deltaTime);
            _breathing.Tick(Stamina.Normalized, Stamina.IsExhausted && !IsDead, deltaTime);
            _breathSound.Tick(_breathing, IsDead);
            if (!inSequence)
                _headBob.Tick(_motor, deltaTime);
            VitalsMarker.End();
            InteractMarker.Begin();
            // Repair work first, on last frame's focus: an interact press that stops it mustn't also use the focus.
            bool wasRepairing = _repair.IsBusy;
            if (canAct)
                _repair.Tick(intent, deltaTime);
            else
                _repair.Cancel();
            if (_repair.IsBusy || wasRepairing)
                intent = WithoutItemUse(intent);
            if (canAct && !_repair.IsBusy && !wasRepairing)
                _interactor.Tick(intent.Interact, intent.InteractHold, intent.InteractReleased, intent.Collect);
            else
                _interactor.Clear();
            if (canAct)
                _whistle.Tick(intent.Whistle, Time.time);
            else
                _whistle.Clear();
            DrawGhost();
            InteractMarker.End();
            HeldMarker.Begin();
            _held?.Tick(intent, ownsZoom: !inSequence, deltaTime);
            HeldMarker.End();
            if (ShowMovementReadout)
                _readout?.Show(_motor, _held, Fatigue, _footing);
            // After the held item, so the sequence's camera and field of view win over its kick and zoom.
            if (inSequence)
            {
                // Space skips the death sequence to the death screen.
                if (IsDead && _input.SkipPressed)
                    _sequence.SkipToEnd();
                _sequence.Tick(deltaTime);
                _zoom.Tick(_sequence.FovScale);
            }
            VisionMarker.Begin();
            TickVision(deltaTime);
            VisionMarker.End();
        }

        // What's being rebuilt, else what the player looks at, as it will be (a broken fence standing).
        void DrawGhost()
        {
            IGhostSource source = _repair.Target as IGhostSource ?? _interactor.Focus as IGhostSource;
            if (source != null && source.TryGetGhost(gameObject, out GhostView ghost))
                GhostDrawer.Draw(ghost, _tuning.Interaction.Ghost);
        }

        void OnControllerColliderHit(ControllerColliderHit hit) => _motor?.OnControllerHit(hit);

        void OnDestroy()
        {
            _registry?.Unregister(this);
            _payout?.Dispose();
            _groundShakes?.Dispose();
            if (_life != null)
            {
                _life.Died -= OnDied;
                _life.Hurt -= OnHurt;
                _life.Reviving -= OnReviving;
                _motor.Landed -= _life.OnLanded;
                _motor.Dodged -= OnDodged;
                _stats.Changed -= OnStatsChanged;
                _feedback.Dispose();
                _effects.Dispose();
                _needs?.Dispose();
            }
            _breathSound?.Stop();
            if (_sequence != null)
            {
                _sequence.Ended -= OnSequenceEnded;
                _sequence.Stop();
            }
            if (Equipment != null)
                Equipment.Inventory.Changed -= UpdateLoad;
            Equipment?.Dispose();
        }

        // Hurt through DamageService.Deal, never directly.
        DamageResult IDamageable.TakeDamage(in DamageInfo info) => _life != null ? _life.TakeDamage(info) : default;

        [Button, HideInEditorMode]
        public void Revive() => _life?.Revive();

        public IMeter Meter(PlayerMeterId id) => id switch
        {
            PlayerMeterId.Health => Health,
            PlayerMeterId.Stamina => Stamina,
            _ => _needs?.Need(id),
        };

        // Camera pitch in degrees, positive = down.
        public float Pitch => _look != null ? _look.Pitch : 0f;

        // Loading a save: stands the body there, facing `yaw` and looking at `pitch`, with the saved health.
        public void RestoreSaved(Vector3 position, float yaw, float pitch, float health)
        {
            if (_motor == null)
                return;
            _motor.Teleport(position, Quaternion.Euler(0f, yaw, 0f));
            _look.ResetPitch(pitch);
            Health.Set(health);
        }

        public void Teleport(Vector3 position, float yaw)
        {
            if (_motor == null)
                return;
            _motor.Teleport(position, Quaternion.Euler(0f, yaw, 0f));
            _look.ResetPitch(0f);
        }

        public void MoveToSpawn()
        {
            if (_life != null)
                _motor.Teleport(_life.SpawnPosition, _life.SpawnRotation);
        }

        // A small upward kick of the view on a landed shot (LandedHitFeedback; PlayerCameraTuning.HitKick).
        public void KickView() => _headBob?.Punch(_tuning.Camera.HitKick);

        // Hands the camera and body to a scripted moment (dying, resting…).
        public void PlaySequence(PoseSequence sequence, Transform anchor = null)
        {
            if (_sequence == null || sequence == null)
                return;
            if (Equipment != null && sequence.LowerHands)
                Equipment.LowerHands();
            else if (Equipment != null && Equipment.HandsLowered)
                Equipment.RaiseHands();
            _sequence.Play(sequence, _look.Pitch, anchor);
        }

        // Gives the camera back, level, and raises the held item again.
        public void StopSequence()
        {
            if (InSequence)
            {
                _sequence.Stop();
                _look.ResetPitch(0f);
                _zoom.Tick(1f);
            }
            if (Equipment != null && Equipment.HandsLowered)
                Equipment.RaiseHands();
        }

        void OnDied(DamageType cause)
        {
            _effects.Clear();
            PlaySequence(_tuning.DeathSequence);
        }

        void OnHurt(DamageInfo info, float applied)
        {
            _lastHurtTime = Time.time;
            // A heavy blow throws the body back; a tackle knocks it down and the view drops with it.
            if (info.Force != Vector3.zero && _motor.Knock(info.Force))
                _headBob?.KnockedDown();
            _effects.OnHurt();
            _needs?.OnHurt();
        }

        void OnDodged(Vector3 direction) => _headBob?.Dodged(Vector3.Dot(direction, transform.right));

        float IConsumer.LastHurtTime => _lastHurtTime;

        string IConsumer.CannotUse(ConsumableDefinition item) =>
            IsDead || InSequence ? CantUseNow.Text() : item.OnlyHeals && Health.Current >= Health.Max ? HealthFull.Text() : null;

        void IConsumer.Use(ConsumableDefinition item) => _effects.Use(item, Health);

        void OnReviving()
        {
            _motor.TryStand();
            Stamina.Restore();
            Fatigue.Reset();
            _breathing.Reset();
            _needs?.ApplyDeathFloor();
            StopSequence();
        }

        void OnSequenceEnded(PoseSequence sequence) => _life.OnDeathSequenceEnded();

        // A perk or buff changed: maxima are cached in the meters, so they're read again.
        void OnStatsChanged()
        {
            Health.SetMax(_stats.Get(StatId.MaxHealth, _tuning.Vitals.MaxHealth));
            Stamina.SetMax(_stats.Get(StatId.MaxStamina, _tuning.Vitals.MaxStamina));
            UpdateLoad();
        }

        // The inventory or a weight stat changed: the motor gets the load's speed and stamina scales.
        void UpdateLoad()
        {
            if (Equipment == null || _motor == null)
                return;
            Inventory inventory = Equipment.Inventory;
            CarryLoadSettings settings = _tuning.Movement.Load;
            CarryLoad.Limits(_stats, inventory.MaxWeight, settings, out float comfortable, out float max);
            Load = CarryLoad.Evaluate(inventory.Weight + _extraLoad, comfortable, max, settings);
            _motor.LoadSpeedMultiplier = Load.SpeedMultiplier;
            _motor.LoadCostMultiplier = Load.CostMultiplier;
            _motor.Overloaded = Load.State == LoadState.Overloaded;
        }

        [Button, HideInEditorMode]
        void AddAmmo(AmmoType type, int amount = 30) => Ammo?.Add(type, amount);

        // Look follows the zoom, so the crosshair sweeps the same share of the screen per mouse move when aiming. An intent
        // source (dev autopilot) replaces the devices.
        PlayerIntent ReadIntent(float deltaTime) => IntentSource?.Read(deltaTime) ?? new PlayerIntent
        {
            Move = _input.Move,
            LookDegrees = _input.ReadLookDegrees(Time.unscaledDeltaTime) * _zoom.LookScale,
            Sprint = _input.SprintHeld,
            Jump = _input.JumpPressed,
            Crouch = _input.CrouchPressed,
            SelectSlot = SlotFor(_input.HotbarKeyPressed),
            CycleSlot = _input.CycleDirection,
            Interact = _input.InteractPressed,
            InteractHold = _input.InteractHoldPerformed,
            InteractReleased = _input.InteractReleased,
            Collect = _input.CollectPressed,
            Drop = _input.DropPressed,
            Fire = _input.AttackHeld,
            FirePressed = _input.AttackPressed,
            Aim = _input.AimHeld,
            Reload = _input.ReloadPressed,
            GunLight = _input.GunLightPressed,
            Whistle = _input.WhistlePressed,
            Dodge = _input.DodgePressed,
        };

        // The hotbar slot a pressed key selects (EquipmentConfig), or null.
        int? SlotFor(HotbarKey? key)
        {
            if (key == null || Equipment == null)
                return null;
            int slot = Equipment.SlotOf(key.Value);
            return slot >= 0 ? slot : null;
        }

        // While the hammer knocks (and on the frame a key stopped it) its keys do nothing else. Switching and dropping still
        // work: they stop the repair.
        static PlayerIntent WithoutItemUse(PlayerIntent intent)
        {
            intent.Fire = false;
            intent.FirePressed = false;
            intent.Aim = false;
            intent.Reload = false;
            intent.Interact = false;
            intent.InteractHold = false;
            intent.InteractReleased = false;
            intent.Collect = false;
            return intent;
        }

        void TickVision(float deltaTime)
        {
            if (Time.time >= _nextCoverAt)
            {
                _nextCoverAt = Time.time + _tuning.Vision.CoverInterval;
                // Read only while crouched: it only hides a crouched player, and a fresh tile costs a read per detail layer.
                Cover = IsCrouching ? _grassCover.At(transform.position, _tuning.Vision.GrassFullDensity) : 0f;
            }
            if (Vision == null)
                return;
            float darkness = Darkness;
            var lantern = Equipment?.Belt?.Definition as LanternDefinition;
            Vision.Tick(darkness, _stats.Get(StatId.VisionRadius, _tuning.Vision.Radius), lantern, Time.time, deltaTime);
        }

        void Reset() => _controller = GetComponent<CharacterController>();
    }
}
