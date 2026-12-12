using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Entities;
using Pathfinding;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A flying kind's flight (151, 152, 157; FlightSettings): on the ground it walks with its A* mover; it takes off, flies with
    // its AirLegs and lands by its kind's rules. While it takes off or lands the tree waits (it is committed and open). A broken
    // wing in the air crashes it (a long stun); dying in the air drops the body. Plain C#, one per brain.
    public sealed class EnemyFlight
    {
        public enum FlightMode
        {
            Ground,
            TakingOff,
            Air,
            Landing,
            Falling,
        }

        readonly EnemyBrain _brain;
        readonly AirLegs _air;
        FollowerEntity _agent;
        FlightSettings _settings;
        FlightSystem _system;
        float _modeEnd;
        float _airSince;
        float _groundUntil;
        bool _dead;
        bool _crashed;
        Vector3 _landAt;

        public EnemyFlight(EnemyBrain brain, AirLegs air)
        {
            _brain = brain;
            _air = air;
        }

        public FlightMode Mode { get; private set; }
        public bool Flying => Mode == FlightMode.Air;
        public AirLegs Air => _air;
        public FlightSettings Settings => _settings;
        // Can never fly again this life (its wing broke).
        public bool Grounded => _brain.Mods.Has(CreatureTag.WingBroken);

        public CreatureTag Tags => Mode switch
        {
            FlightMode.Air => CreatureTag.Airborne,
            FlightMode.TakingOff => CreatureTag.Airborne | CreatureTag.TakingOff,
            FlightMode.Landing => CreatureTag.Airborne | CreatureTag.Landing,
            FlightMode.Falling => CreatureTag.Airborne | CreatureTag.Downed,
            _ => CreatureTag.None,
        };

        internal void Begin(FlightSettings settings, FlightSystem system)
        {
            _settings = settings;
            _system = system;
            _dead = false;
            _crashed = false;
            if (_agent == null)
                _agent = _brain.GetComponent<FollowerEntity>();
            float cruise = Mathf.Lerp(settings.CruiseHeight.x, settings.CruiseHeight.y, _brain.NextRoll());
            _air.Begin(settings, system != null ? system.Heights : null, system != null ? system.Canopy : null, cruise);
            _air.SetSpeed(_brain.Stats.Get(EnemyStat.MoveSpeed));
            if (_brain.Animation != null && _brain.Animation.Animator != null && _brain.Animation.Animator.transform != _brain.transform)
                _air.SetModel(_brain.Animation.Animator.transform);
            else if (_brain.Body != null && _brain.Body.Visual != null)
                _air.SetModel(_brain.Body.Visual);
            _groundUntil = Time.time + Mathf.Lerp(settings.GroundTime.x, settings.GroundTime.y, _brain.NextRoll());
            if (settings.StartsFlying || !settings.CanLand)
            {
                SetAgent(false);
                _air.PlaceAt(cruise);
                _air.SetAltitude(cruise, 4f);
                Enter(FlightMode.Air, 0f);
            }
            else
            {
                SetAgent(true);
                Enter(FlightMode.Ground, 0f);
            }
        }

        // One think, before the tree: false while it takes off or lands (the tree waits).
        internal bool Tick(float now, float deltaTime)
        {
            switch (Mode)
            {
                case FlightMode.TakingOff:
                    if (now < _modeEnd)
                        return false;
                    Enter(FlightMode.Air, 0f);
                    return true;
                case FlightMode.Landing:
                    if (now < _modeEnd && _air.Altitude > 0.05f)
                        return false;
                    Touchdown();
                    return true;
                case FlightMode.Falling:
                    return false;
                case FlightMode.Air:
                    if (ShouldLand(now))
                        Land(LandingPoint());
                    return Mode == FlightMode.Air;
                default:
                    if (ShouldTakeOff(now))
                    {
                        TakeOff();
                        return false;
                    }
                    return true;
            }
        }

        // Each frame (FlightSystem): its air legs while up, the fall while it drops.
        internal void FrameTick(float deltaTime)
        {
            if (Mode == FlightMode.Falling)
            {
                if (_air.Fall(deltaTime, _settings.FallGravity))
                    Crashed();
                return;
            }
            if (Mode != FlightMode.Ground)
                _air.Tick(deltaTime);
        }

        bool ShouldTakeOff(float now)
        {
            if (Grounded || now < _groundUntil || _brain.Staggered)
                return false;
            if (_settings.TakeOffWhenEnraged && _brain.Mods.Has(CreatureTag.Enraged))
                return true;
            float health = _brain.Body != null && _brain.Body.Health != null ? _brain.Body.Health.Normalized : 1f;
            if (_settings.TakeOffBelowHealth > 0f && health < _settings.TakeOffBelowHealth && _brain.Senses.Alerted)
                return true;
            ITargetable target = _brain.Target;
            if (_settings.TakeOffWhenTargetAbove > 0f && target != null)
            {
                Vector3 at = target.PointFor(_brain.transform.position);
                if (at.y - _brain.transform.position.y > _settings.TakeOffWhenTargetAbove && !_brain.Mover.CanReach(at, 1.5f, out _))
                    return true;
            }
            return false;
        }

        bool ShouldLand(float now)
        {
            if (!_settings.CanLand)
                return false;
            if (_settings.Stamina > 0f && now - _airSince > _settings.Stamina)
                return true;
            return _settings.LandWhenTired && _brain.Mods.Has(CreatureTag.Tired);
        }

        // Near its target (LandDistance), on ground its mover can walk; else under it.
        Vector3 LandingPoint()
        {
            Vector3 self = _brain.transform.position;
            ITargetable target = _brain.Target;
            if (target != null)
            {
                Vector3 at = target.PointFor(self);
                Vector3 back = self - at;
                back.y = 0f;
                Vector3 want = at + (back.sqrMagnitude > 0.01f ? back.normalized : Vector3.forward) * _settings.LandDistance;
                if (_brain.Mover.OnGround(want, 4f, out Vector3 onMesh))
                    return onMesh;
            }
            return _brain.Mover.OnGround(self, 10f, out Vector3 under) ? under : new Vector3(self.x, _air.GroundAt(self), self.z);
        }

        public void TakeOff()
        {
            if (Mode != FlightMode.Ground || Grounded)
                return;
            _brain.Combat.DropPending();
            _brain.Legs.Halt();
            SetAgent(false);
            _air.Teleport(_brain.transform.position);
            _air.PlaceAt(0f);
            _air.SetAltitude(_air.CruiseHeight, _air.CruiseHeight / _settings.TakeOffTime);
            _air.Halt();
            Enter(FlightMode.TakingOff, _settings.TakeOffTime);
            if (_brain.Animation != null)
                _brain.Animation.TakeOff();
        }

        public void Land(Vector3 point)
        {
            if (Mode != FlightMode.Air)
                return;
            _brain.Combat.DropPending();
            _landAt = point;
            _air.MoveTo(point, _settings.LandTime * 3f);
            _air.SetAltitude(0f, Mathf.Max(1f, _air.Altitude / _settings.LandTime));
            Enter(FlightMode.Landing, _settings.LandTime * 3f);
            if (_brain.Animation != null)
                _brain.Animation.Land();
        }

        // A swoop at the target (EnemyAttack.AirMove): at `at` by `arriveAt`, back up after `until`.
        public void Swoop(Vector3 at, float arriveAt, float until) => _air.Swoop(at, arriveAt, until);

        // Its wing broke (BreakablePart → WingBroken): in the air it crashes.
        internal void WingBroke()
        {
            if (Mode == FlightMode.Ground)
                return;
            _crashed = true;
            Enter(FlightMode.Falling, 0f);
        }

        // Still in the world to tick (pooled or destroyed: not).
        internal bool Present => _air != null && _air.isActiveAndEnabled;

        // Despawned (pooled) or put away: off the per-frame tick until its next life begins.
        internal void Stopped() => _system?.Remove(this);

        internal void Died()
        {
            _dead = true;
            if (Mode == FlightMode.Ground)
            {
                _system?.Remove(this);
                return;
            }
            Enter(FlightMode.Falling, 0f);
        }

        void Crashed()
        {
            _air.ResetPose();
            if (_dead)
            {
                _system?.Remove(this);
                return;
            }
            Touchdown();
            if (_crashed && _settings.CrashStun > 0f)
                _brain.Stagger(_settings.CrashStun);
        }

        void Touchdown()
        {
            _air.ResetPose();
            Vector3 at = _brain.Mover.OnGround(_brain.transform.position, 6f, out Vector3 onMesh) ? onMesh : _brain.transform.position;
            _brain.transform.position = at;
            SetAgent(true);
            _brain.Mover.Teleport(at);
            _groundUntil = Time.time + Mathf.Lerp(_settings.GroundTime.x, _settings.GroundTime.y, _brain.NextRoll());
            Enter(FlightMode.Ground, 0f);
            if (_brain.Animation != null)
                _brain.Animation.SetFlying(false);
        }

        void Enter(FlightMode mode, float seconds)
        {
            Mode = mode;
            _modeEnd = Time.time + seconds;
            bool up = mode != FlightMode.Ground;
            _brain.UseLegs(up ? _air : null);
            if (up)
            {
                _system?.Add(this);
                if (mode == FlightMode.Air)
                    _airSince = Time.time;
            }
            else
                _system?.Remove(this);
            if (_brain.Animation != null && mode == FlightMode.Air)
                _brain.Animation.SetFlying(true);
        }

        // The A* agent drives the body on the ground only: off while flying (enabling it again puts it back on the navmesh).
        void SetAgent(bool on)
        {
            if (_agent != null && _agent.enabled != on)
                _agent.enabled = on;
        }
    }

    // Ticks flyers each frame (their AirLegs, or their fall) and owns the shared AirHeightMap; registered by EnemyInstaller.
    public sealed class FlightSystem : ITickable
    {
        readonly List<EnemyFlight> _flights = new();

        public FlightSystem(CanopyMap canopy)
        {
            Canopy = canopy;
            Heights = new AirHeightMap();
        }

        public AirHeightMap Heights { get; }
        public CanopyMap Canopy { get; }
        public int Count => _flights.Count;

        internal void Add(EnemyFlight flight)
        {
            if (!_flights.Contains(flight))
                _flights.Add(flight);
        }

        internal void Remove(EnemyFlight flight) => _flights.Remove(flight);

        public void Tick()
        {
            float deltaTime = Time.deltaTime;
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                EnemyFlight flight = _flights[i];
                if (!flight.Present)
                {
                    _flights.RemoveAt(i);
                    continue;
                }
                flight.FrameTick(deltaTime);
            }
        }
    }
}
