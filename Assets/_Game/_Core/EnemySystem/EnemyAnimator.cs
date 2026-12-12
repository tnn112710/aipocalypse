using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Drives an enemy model's Animator from how its mover moves: Speed (m/s), LookX/LookY, Lean, and the Fidget trigger with
    // FidgetIndex; EnemyBody adds hits (Hit + HitIndex) and death (Dead + DeathIndex), the brain the fighting stance
    // (Combat) and arrival (Appear), melee tasks swings (Attack + AttackIndex) and celebrating a kill (Celebrate +
    // CelebrateIndex). No Update of its own:
    // EnemyAnimationManager advances every registered enemy each frame. Controllers follow the parameter contract of the
    // aipocalypse-characters skill (CharacterKit.BuildLocomotionController).
    [RequireComponent(typeof(EnemyMover))]
    public sealed class EnemyAnimator : MonoBehaviour
    {
        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int MoveXId = Animator.StringToHash("MoveX");
        static readonly int MoveZId = Animator.StringToHash("MoveZ");
        static readonly int LookXId = Animator.StringToHash("LookX");
        static readonly int LookYId = Animator.StringToHash("LookY");
        static readonly int LeanId = Animator.StringToHash("Lean");
        static readonly int FidgetId = Animator.StringToHash("Fidget");
        static readonly int FidgetIndexId = Animator.StringToHash("FidgetIndex");
        static readonly int HitId = Animator.StringToHash("Hit");
        static readonly int HitIndexId = Animator.StringToHash("HitIndex");
        static readonly int DeadId = Animator.StringToHash("Dead");
        static readonly int DeathIndexId = Animator.StringToHash("DeathIndex");
        static readonly int AttackId = Animator.StringToHash("Attack");
        static readonly int AttackIndexId = Animator.StringToHash("AttackIndex");
        static readonly int AttackRateId = Animator.StringToHash("AttackRate");
        static readonly int StaggerId = Animator.StringToHash("Stagger");
        static readonly int StaggerStateId = Animator.StringToHash("Stagger");
        static readonly int AppearStateId = Animator.StringToHash("Appear");
        static readonly int AppearRateId = Animator.StringToHash("AppearRate");
        // Fastest an appear clip plays to fit a short beat (a spotted roar much faster than this looks comic).
        const float MaxAppearRate = 2.5f;
        static readonly int CombatId = Animator.StringToHash("Combat");
        static readonly int AppearId = Animator.StringToHash("Appear");
        static readonly int CelebrateId = Animator.StringToHash("Celebrate");
        static readonly int CelebrateIndexId = Animator.StringToHash("CelebrateIndex");
        static readonly int AirborneId = Animator.StringToHash("Airborne");
        static readonly int FlyingId = Animator.StringToHash("Flying");
        static readonly int TakeOffId = Animator.StringToHash("TakeOff");
        static readonly int LandId = Animator.StringToHash("Land");
        static readonly int AttackTagId = Animator.StringToHash("Attack");
        static readonly int CombatStateId = Animator.StringToHash("Combat");
        static readonly int LocomotionStateId = Animator.StringToHash("Locomotion");
        static readonly int EmptyStateId = Animator.StringToHash("Empty");
        // HitIndex: where the hit came from, + Heavy for a hard push.
        const int HitFront = 0, HitBack = 1, HitLeft = 2, HitRight = 3, Heavy = 4;
        // Upper-body hit clips restart at most this often; the procedural flinch (HitFlinch) answers every bullet.
        const float UpperHitInterval = 0.4f;

        [SerializeField, Tooltip("The model's Animator (on the Model child)")] Animator _animator;
        [SerializeField, Min(0), Tooltip("Fidget states in the controller, picked by FidgetIndex 0..n-1")] int _fidgets;
        [SerializeField, Min(0), Tooltip("Death states in the controller, picked at random by DeathIndex 0..n-1")] int _deaths;
        [SerializeField, Tooltip("Directional death states per side the killing hit came from (front, back, left, right: falls away " +
            "from it), DeathIndex 10 × (side + 1) + n; a side without any uses the random deaths")]
        int[] _sideDeaths = new int[4];
        [SerializeField, Min(0), Tooltip("Attack states in the controller, picked at random by AttackIndex 0..n-1")] int _attacks;
        [SerializeField, Tooltip("Ranged kinds: where the projectile leaves from (the throwing hand, the bow)")] Transform _launchPoint;
        [SerializeField, Tooltip("Ranged kinds: the held copy of what's thrown, hidden between the throw and the next wind-up")]
        GameObject _heldProjectile;
        [SerializeField, Tooltip("The held projectile shows only while it draws (an arrow nocked for the shot), not carried between shots")]
        bool _drawHeldProjectile;
        [SerializeField, Tooltip("Attack clips (AttackIndex) that free the Grip layer: the held pose lets go while they play (the " +
            "Archer's shot raises the bow arm the grip holds down). Empty = the grip always holds")]
        int[] _gripFreeAttacks = System.Array.Empty<int>();
        [SerializeField, Min(0), Tooltip("Celebration (dance) states in the controller, picked at random by CelebrateIndex 0..n-1")]
        int _celebrations;
        [SerializeField, Min(0f), Tooltip("Full-body hit clips (no mask: the legs play them too): seconds a hit stands it still, its " +
            "clip faded out by then, and twice as long without one so steady fire can't pin it (BuildCreatures sets it). 0 = " +
            "upper-body hits, played over the walk on every hit")]
        float _hitHold;

        EnemyMover _mover;
        EnemyBrain _brain;
        // What it moves with now: its mover on the ground, its wings in the air (only the mover's drops are Airborne).
        IEnemyLegs Legs => _brain != null ? _brain.Legs : _mover;
        int _hitLayer;
        int _gripLayer = -1;
        // The arms' combat stance held while the legs move (the spec's `ready`: an archer's bow held ready), on while Combat.
        int _readyLayer = -1;
        // Per second the grip layer lets go of or takes back the held pose.
        const float GripBlend = 8f;
        float _nextHitAt;
        float _holdEnd;
        float _hitStopEnd;
        bool _airborne;
        EnemyAnimationSettings _settings;
        LocomotionAnimation _motion;
        float _lastYaw;
        float[] _layerWeights;
        AnimatorCullingMode _culling;

        public Animator Animator => _animator;
        // The controller has a full-body stagger clip (the spec's `stagger`): a stagger plays it instead of a hit.
        public bool HasStagger { get; private set; }
        // Where a thrown thing leaves from; the chest when the prefab names no point.
        public Vector3 LaunchPoint => _launchPoint != null ? _launchPoint.position : transform.position + Vector3.up * 1.2f;

        // The spear in the hand: hidden once thrown, back for the next throw.
        public void ShowHeldProjectile(bool shown)
        {
            if (_heldProjectile != null && _heldProjectile.activeSelf != shown)
                _heldProjectile.SetActive(shown);
        }

        // A throw ended (thrown or cut short): what's carried between throws shows, a drawn-only arrow doesn't.
        public void HoldProjectileAfterThrow() => ShowHeldProjectile(!_drawHeldProjectile);

        // The controller has side and back moves (MoveX / MoveZ): it steps sideways or back while facing somewhere else.
        bool _directional;
        // Share of the appear clip after which it hands back to locomotion (CharacterKit's exit time).
        const float AppearExit = 0.9f;
        readonly System.Collections.Generic.List<AnimatorClipInfo> _clipInfos = new();
        bool _appearRate;
        float _appearFit;
        // Degrees per second the move direction turns (forwards to backwards in a quarter second).
        const float DirectionTurnSpeed = 720f;
        float _moveAngle;

        public void Initialize(EnemyAnimationSettings settings)
        {
            if (_drawHeldProjectile)
                ShowHeldProjectile(false);
            _mover = GetComponent<EnemyMover>();
            _brain = GetComponent<EnemyBrain>();
            _settings = settings;
            _motion = _animator != null && settings != null ? new LocomotionAnimation(settings, _fidgets, Random.Range(0, int.MaxValue)) : null;
            _hitLayer = _animator != null ? _animator.GetLayerIndex("Hit") : -1;
            _gripLayer = _animator != null && _gripFreeAttacks.Length > 0 ? _animator.GetLayerIndex("Grip") : -1;
            _readyLayer = _animator != null ? _animator.GetLayerIndex("Ready") : -1;
            HasStagger = _animator != null && _animator.HasState(0, StaggerStateId);
            _directional = false;
            _appearRate = false;
            _flies = false;
            _moveAngle = 0f;
            if (_animator != null)
                foreach (AnimatorControllerParameter parameter in _animator.parameters)
                {
                    _directional |= parameter.nameHash == MoveXId;
                    _appearRate |= parameter.nameHash == AppearRateId;
                    _flies |= parameter.nameHash == FlyingId;
                }
            _lastYaw = transform.eulerAngles.y;
            if (_motion == null)
            {
                Debug.LogError($"{name}: EnemyAnimator needs its Animator and the definition's Animation settings.", this);
                return;
            }
            Revive();
        }

        // `push`: the hit's direction of travel (its force, or from the hit point to the body). Returns the seconds it must
        // stand still for the clip (full-body hits), 0 when it may keep walking.
        public float Hit(Vector3 push, bool heavy)
        {
            if (_motion == null)
                return 0f;
            int from = SideHitFrom(push);
            if (from < 0 || !HitPlays(Time.time, ref _nextHitAt, _hitHold, UpperHitInterval))
                return 0f;
            _animator.SetInteger(HitIndexId, from + (heavy ? Heavy : 0));
            _animator.SetTrigger(HitId);
            if (_hitHold > 0f)
                _holdEnd = Time.time + _hitHold;
            return _hitHold;
        }

        // Whether a hit at `now` plays its clip. With a `hold` (full-body hit clips) one plays, then none until it has been held
        // and has run twice as long; `nextAt` keeps the time between calls.
        // Upper-body clips (no hold) play at most once per `minInterval`.
        public static bool HitPlays(float now, ref float nextAt, float hold, float minInterval = 0f)
        {
            if (hold <= 0f)
            {
                if (now < nextAt)
                    return false;
                nextAt = now + minInterval;
                return true;
            }
            if (now < nextAt)
                return false;
            nextAt = now + 3f * hold;
            return true;
        }

        // The hold is over: a longer full-body hit clip fades out so it walks on its own legs.
        void EndHold()
        {
            _holdEnd = 0f;
            if (_hitLayer > 0 && !_animator.IsInTransition(_hitLayer) && _animator.GetCurrentAnimatorStateInfo(_hitLayer).shortNameHash != EmptyStateId)
                _animator.CrossFadeInFixedTime(EmptyStateId, 0.2f, _hitLayer);
        }

        // A flying kind's controller (a Flying bool, TakeOff and Land triggers: EnemyFlight); others ignore these.
        bool _flies;

        public void SetFlying(bool flying)
        {
            if (_flies)
                _animator.SetBool(FlyingId, flying);
        }

        public void TakeOff()
        {
            if (_flies)
                _animator.SetTrigger(TakeOffId);
        }

        public void Land()
        {
            if (_flies)
                _animator.SetTrigger(LandId);
        }

        // Fighting stance (combat idle between swings, no fidgets) while engaged.
        public void SetCombat(bool combat)
        {
            if (_motion != null)
                _animator.SetBool(CombatId, combat);
        }

        // Plays the controller's appear clip, if it has one (just spawned; the enemy stands while it plays). With `fit` seconds
        // (the spotted beat) it plays faster so it ends with them (controllers with an AppearRate speed parameter).
        public void Appear(float fit = 0f)
        {
            if (_motion == null)
                return;
            _appearFit = fit;
            if (_appearRate)
                _animator.SetFloat(AppearRateId, 1f);
            _animator.ResetTrigger(FidgetId);
            _animator.SetTrigger(AppearId);
        }

        // Once the appear state starts, its clip's length is known: the rate that ends it (at the exit time) with the beat.
        void FitAppear()
        {
            if (_appearFit <= 0f || !_appearRate)
                return;
            bool next = _animator.IsInTransition(0);
            AnimatorStateInfo state = next ? _animator.GetNextAnimatorStateInfo(0) : _animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash != AppearStateId)
                return;
            if (next)
                _animator.GetNextAnimatorClipInfo(0, _clipInfos);
            else
                _animator.GetCurrentAnimatorClipInfo(0, _clipInfos);
            if (_clipInfos.Count > 0)
                _animator.SetFloat(AppearRateId, Mathf.Clamp(_clipInfos[0].clip.length * AppearExit / _appearFit, 1f, MaxAppearRate));
            _appearFit = 0f;
        }

        // The appear time is over: a trigger still pending (the model was culled off screen) must not play it late.
        public void EndAppear()
        {
            _appearFit = 0f;
            if (_motion != null)
                _animator.ResetTrigger(AppearId);
        }

        // A random celebration, repeated while `on` (the enemy stands); none in the controller = it just idles.
        public void Celebrate(bool on)
        {
            if (_motion == null)
                return;
            if (on && _celebrations > 0)
                _animator.SetInteger(CelebrateIndexId, Random.Range(0, _celebrations));
            _animator.SetBool(CelebrateId, on && _celebrations > 0);
        }

        // Staggered: a swing in progress blends back to the stance (no blow lands), a queued one is dropped.
        public void CancelAttack()
        {
            if (_motion == null)
                return;
            _animator.ResetTrigger(AttackId);
            _animator.SetFloat(AttackRateId, 1f);
            if (_animator.GetCurrentAnimatorStateInfo(0).tagHash == AttackTagId)
                _animator.CrossFadeInFixedTime(_animator.GetBool(CombatId) ? CombatStateId : LocomotionStateId, 0.15f, 0);
        }

        // Staggered (EnemyBrain.Stagger): the full-body stagger clip, legs and all, when the controller has one.
        public void Stagger()
        {
            if (_motion == null || !HasStagger)
                return;
            _animator.ResetTrigger(FidgetId);
            _animator.ResetTrigger(AttackId);
            _animator.SetFloat(AttackRateId, 1f);
            _animator.SetTrigger(StaggerId);
        }

        // Plays a random swing (full body; the enemy stands while it plays) at `rate`: below 1 while it winds up (the draw-back
        // slowed down), then SetAttackRate(1) for the blow.
        public void Attack(float rate = 1f) => Attack(-1, rate);

        // Plays the attack state `index` (an EnemyAttack's Clip; -1 = a random one) at `rate`.
        public void Attack(int index, float rate)
        {
            if (_motion == null || _attacks == 0)
                return;
            _animator.ResetTrigger(FidgetId);
            _animator.SetFloat(AttackRateId, rate);
            _animator.SetInteger(AttackIndexId, index >= 0 && index < _attacks ? index : Random.Range(0, _attacks));
            _animator.SetTrigger(AttackId);
        }

        public int AttackClips => _attacks;

        // Freezes the pose for `seconds` (a hit stop on this enemy only); the Animator still writes it, so the flinch lays on top.
        public void HitStop(float seconds)
        {
            if (_motion == null || seconds <= 0f)
                return;
            _animator.speed = 0f;
            _hitStopEnd = Mathf.Max(_hitStopEnd, Time.unscaledTime + seconds);
        }

        public void SetAttackRate(float rate)
        {
            if (_motion != null)
                _animator.SetFloat(AttackRateId, rate);
        }

        // Plays a death and mutes the layers above the base one (look, lean, hits), even off screen so it's done when seen.
        // Falls away from `push` (the killing hit's direction) when the controller has a death for that side.
        public void Die(Vector3 push)
        {
            if (_motion == null)
                return;
            int side = SideHitFrom(push);
            int sideDeaths = side >= 0 && _sideDeaths != null && side < _sideDeaths.Length ? _sideDeaths[side] : 0;
            _animator.ResetTrigger(HitId);
            _animator.ResetTrigger(FidgetId);
            _animator.ResetTrigger(AttackId);
            _animator.ResetTrigger(AppearId);
            _animator.ResetTrigger(StaggerId);
            _animator.SetBool(CelebrateId, false);
            _animator.SetInteger(DeathIndexId, sideDeaths > 0 ? 10 * (side + 1) + Random.Range(0, sideDeaths) : _deaths > 0 ? Random.Range(0, _deaths) : 0);
            _animator.SetBool(DeadId, true);
            for (int i = 1; i < _animator.layerCount; i++)
                _animator.SetLayerWeight(i, 0f);
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        // The grip and the ready stance let go while an attack that frees them plays (or is being blended into), and hold again
        // after; never on a body. In combat the ready stance holds the weapon (the calm carry grip lets go: they'd fight over
        // the weapon bone); out of it the grip does (user, 2026-12-12: the Archer's bow).
        void BlendGrip(float deltaTime)
        {
            if (_animator.GetBool(DeadId))
                return;
            AnimatorStateInfo state = _animator.IsInTransition(0) ? _animator.GetNextAnimatorStateInfo(0) : _animator.GetCurrentAnimatorStateInfo(0);
            bool free = state.tagHash == AttackTagId && System.Array.IndexOf(_gripFreeAttacks, _animator.GetInteger(AttackIndexId)) >= 0;
            bool ready = _readyLayer >= 0 && _animator.GetBool(CombatId);
            if (_gripLayer >= 0)
                BlendLayer(_gripLayer, free || ready ? 0f : 1f, deltaTime);
            if (_readyLayer >= 0)
                BlendLayer(_readyLayer, ready && !free ? 1f : 0f, deltaTime);
        }

        void BlendLayer(int layer, float target, float deltaTime)
        {
            float weight = _animator.GetLayerWeight(layer);
            if (!Mathf.Approximately(weight, target))
                _animator.SetLayerWeight(layer, Mathf.MoveTowards(weight, target, GripBlend * deltaTime));
        }

        // HitFront / HitBack / HitLeft / HitRight from a push in world space; -1 when it has no horizontal direction. Pushed
        // backwards = hit from the front; pushed to the right = hit from the left.
        int SideHitFrom(Vector3 push)
        {
            Vector3 local = transform.InverseTransformDirection(push);
            if (local.x * local.x + local.z * local.z < 0.0001f)
                return -1;
            return Mathf.Abs(local.z) >= Mathf.Abs(local.x) ? (local.z < 0f ? HitFront : HitBack) : (local.x > 0f ? HitLeft : HitRight);
        }

        // Stops evaluating the Animator: the body keeps its last pose (a body lying with loot, possibly until dawn). Revive
        // turns it back on.
        public void Freeze()
        {
            if (_animator != null && _animator.enabled)
                _animator.enabled = false;
        }

        void Revive()
        {
            _animator.enabled = true;
            if (_layerWeights == null)
            {
                _culling = _animator.cullingMode;
                _layerWeights = new float[_animator.layerCount];
                for (int i = 0; i < _layerWeights.Length; i++)
                    _layerWeights[i] = _animator.GetLayerWeight(i);
            }
            _animator.cullingMode = _culling;
            _nextHitAt = 0f;
            _holdEnd = 0f;
            _hitStopEnd = 0f;
            _animator.speed = 1f;
            _animator.SetBool(DeadId, false);
            _animator.SetBool(CombatId, false);
            _animator.SetBool(CelebrateId, false);
            _animator.SetFloat(AttackRateId, 1f);
            for (int i = 1; i < _layerWeights.Length; i++)
                _animator.SetLayerWeight(i, _layerWeights[i]);
        }

        // Ends a hit stop that ran out; EnemyBody also calls it while the body lies dead (no longer advanced here).
        public void TickHitStop()
        {
            if (_hitStopEnd > 0f && Time.unscaledTime >= _hitStopEnd)
            {
                _hitStopEnd = 0f;
                _animator.speed = 1f;
            }
        }

        public void Advance(float deltaTime)
        {
            TickHitStop();
            if (_motion == null || deltaTime <= 0f)
                return;
            FitAppear();
            float yaw = transform.eulerAngles.y;
            float turnRate = Mathf.DeltaAngle(_lastYaw, yaw) / deltaTime;
            _lastYaw = yaw;
            // Speed in the model's own units: a scaled body (an elite) takes longer strides, so its clips play slower.
            _motion.Advance(deltaTime, Legs.OwnSpeed / Mathf.Max(transform.lossyScale.y, 0.01f), turnRate);

            _animator.SetFloat(SpeedId, _motion.Speed, _settings.SpeedDampTime, deltaTime);
            if (_directional)
            {
                // Side and back moves: the direction of travel in the model's own frame (it may face apart from the agent:
                // KeepFacing), a unit vector turned towards the new heading so the blend never passes through the centre.
                Vector3 local = _animator.transform.InverseTransformDirection(Legs.Velocity);
                local.y = 0f;
                float heading = _motion.Moving && local.sqrMagnitude > 0.0001f ? Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg : 0f;
                _moveAngle = Mathf.MoveTowardsAngle(_moveAngle, heading, DirectionTurnSpeed * deltaTime);
                _animator.SetFloat(MoveXId, Mathf.Sin(_moveAngle * Mathf.Deg2Rad));
                _animator.SetFloat(MoveZId, Mathf.Cos(_moveAngle * Mathf.Deg2Rad));
            }
            _animator.SetFloat(LookXId, _motion.Look.x, _settings.LookDampTime, deltaTime);
            _animator.SetFloat(LookYId, _motion.Look.y, _settings.LookDampTime, deltaTime);
            _animator.SetFloat(LeanId, _motion.Lean, _settings.LeanDampTime, deltaTime);
            if (_gripLayer >= 0 || _readyLayer >= 0)
                BlendGrip(deltaTime);
            if (_holdEnd > 0f && Time.time >= _holdEnd)
                EndHold();
            if (_airborne != _mover.Airborne)
            {
                _airborne = _mover.Airborne;
                _animator.SetBool(AirborneId, _airborne);
            }
            int fidget = _motion.TakeFidget();
            if (fidget >= 0)
            {
                _animator.SetInteger(FidgetIndexId, fidget);
                _animator.SetTrigger(FidgetId);
            }
        }
    }
}
