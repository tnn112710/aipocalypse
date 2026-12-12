using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A flyer's legs (150): steers straight for where it's going at its cruise height above whatever is under it (AirHeightMap,
    // CanopyMap), looking ahead for trees and rocks and climbing or turning round them, with momentum, banking and a hover
    // bob. No 3D pathfinding: the sky over our maps is open. EnemyManager ticks it each frame while it's in use (EnemyFlight).
    public sealed class AirLegs : MonoBehaviour, IEnemyLegs
    {
        FlightSettings _settings;
        AirHeightMap _heights;
        CanopyMap _canopy;
        Transform _model;
        Quaternion _modelRest = Quaternion.identity;
        Vector3 _modelRestPosition;
        Vector3 _velocity;
        Vector3 _destination;
        Vector3 _facePoint;
        bool _moving;
        bool _keepFacing;
        bool _facingOnly;
        bool _hasFacingEnd;
        Vector3 _facingEnd;
        float _deadline;
        float _movedAt;
        float _speed = 3f;
        float _cruise = 5f;
        float _bank;
        float _bobPhase;
        // Altitude above the ground it's heading for right now (a take-off, a swoop, a landing), or its cruise height.
        float _altitude;
        float _altitudeTarget;
        float _altitudeRate;
        // A swoop or dive: Time.time it ends, the world height it reaches and its speed meanwhile.
        float _swoopUntil;
        float _swoopHeight;
        float _swoopSpeed;

        public bool Airborne => true;
        public Vector3 Home { get; private set; }
        public Bounds? Territory { get; set; }
        public bool Arrived => !_moving || FlatMath.SqrDistance(transform.position, _destination) <= 1f;
        public bool TimedOut => Time.time >= _deadline;
        public bool Settled => TimedOut || (Time.time - _movedAt > 0.3f && Arrived);
        public Vector3 Velocity => _velocity;
        public float OwnSpeed => _velocity.magnitude;
        public float Radius => _settings != null ? _settings.Radius : 0.6f;
        public bool KeepsFacing => _keepFacing;
        // Metres above the ground under it now.
        public float Altitude => _altitude;
        public float CruiseHeight => _cruise;

        public void Begin(FlightSettings settings, AirHeightMap heights, CanopyMap canopy, float cruise)
        {
            _settings = settings;
            _heights = heights;
            _canopy = canopy;
            _cruise = cruise;
            _velocity = Vector3.zero;
            _moving = false;
            _keepFacing = false;
            _facingOnly = false;
            _swoopUntil = 0f;
            Home = transform.position;
        }

        public void SetModel(Transform model)
        {
            _model = model;
            if (model != null)
            {
                _modelRest = model.localRotation;
                _modelRestPosition = model.localPosition;
            }
        }

        public void Rehome() => Home = transform.position;

        public void SetSpeed(float speed) => _speed = speed * (_settings != null ? _settings.SpeedMultiplier : 1f);

        public void Teleport(Vector3 position)
        {
            transform.position = position;
            _velocity = Vector3.zero;
        }

        public void Push(Vector3 delta) => _velocity += delta * 4f;

        public bool TryFindDestination(Vector3 center, float radius, float minDistance, int attempts, out Vector3 destination)
        {
            for (int i = 0; i < attempts; i++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                Vector3 point = center + new Vector3(offset.x, 0f, offset.y);
                if (FlatMath.SqrDistance(point, transform.position) < minDistance * minDistance || !SpawnOrders.Contains(Territory, point))
                    continue;
                destination = point;
                return true;
            }
            destination = default;
            return false;
        }

        public void MoveTo(Vector3 destination, float timeout)
        {
            _destination = destination;
            _moving = true;
            _facingOnly = false;
            _hasFacingEnd = false;
            _deadline = Time.time + timeout;
            _movedAt = Time.time;
        }

        public void MoveTo(Vector3 destination, Vector3 facing, float timeout)
        {
            MoveTo(destination, timeout);
            _hasFacingEnd = true;
            _facingEnd = facing;
        }

        // The air reaches anything in its territory: the ground under `point`.
        public bool CanReach(Vector3 point, float tolerance, out Vector3 onGround)
        {
            onGround = new Vector3(point.x, GroundAt(point), point.z);
            return SpawnOrders.Contains(Territory, point);
        }

        public bool OnGround(Vector3 point, float tolerance, out Vector3 onGround)
        {
            onGround = new Vector3(point.x, GroundAt(point), point.z);
            return true;
        }

        public void KeepFacing(Vector3 point)
        {
            _facePoint = point;
            _keepFacing = true;
        }

        public void StopFacing() => _keepFacing = false;

        public void Face(Vector3 point)
        {
            _facePoint = point;
            _facingOnly = true;
            _moving = false;
            _deadline = float.PositiveInfinity;
        }

        public void StopAvoiding() { }

        public void Halt()
        {
            _moving = false;
            _facingOnly = false;
        }

        // Climbs (or sinks) to `altitude` metres above the ground at `rate` m/s: a take-off, a landing, its cruise.
        public void SetAltitude(float altitude, float rate)
        {
            _altitudeTarget = altitude;
            _altitudeRate = rate;
        }

        // Starts at `altitude` above the ground right away (spawned flying).
        public void PlaceAt(float altitude)
        {
            _altitude = _altitudeTarget = altitude;
            Vector3 position = transform.position;
            position.y = GroundAt(position) + altitude;
            transform.position = position;
        }

        // Dives at `at` so it gets there by `arriveAt`, holds that height until `until`, then climbs back to its altitude:
        // a swoop at the player.
        public void Swoop(Vector3 at, float arriveAt, float until)
        {
            _swoopHeight = at.y;
            _swoopUntil = until;
            float seconds = Mathf.Max(0.1f, arriveAt - Time.time);
            _swoopSpeed = Mathf.Max(_speed, Vector3.Distance(transform.position, at) / seconds);
            MoveTo(at, until - Time.time + 0.5f);
        }

        // The ground under `point`: the terrain and anything solid, trees' crowns included.
        public float GroundAt(Vector3 point)
        {
            float ground = _heights != null && _settings != null ? _heights.HeightAt(point, _settings.Obstacles, point.y - 50f) : point.y - _cruise;
            return _canopy != null ? Mathf.Max(ground, _canopy.TopAt(point, ground) - (_settings != null ? _settings.Clearance : 2f)) : ground;
        }

        // One frame (EnemyManager): steer, climb or sink, turn, bank and bob.
        internal void Tick(float deltaTime)
        {
            if (_settings == null || deltaTime <= 0f)
                return;
            Vector3 position = transform.position;
            // Height: towards its altitude target over the ground, or down to a swoop's height.
            _altitude = Mathf.MoveTowards(_altitude, _altitudeTarget, _altitudeRate * deltaTime);
            float ground = GroundAt(position + Vector3.ProjectOnPlane(_velocity, Vector3.up) * _settings.LookAhead);
            float wantY = Time.time < _swoopUntil ? _swoopHeight : ground + _altitude;
            if (_altitude > 0.5f && Time.time >= _swoopUntil)
                wantY = Mathf.Max(wantY, ground + _settings.Clearance);

            bool swooping = Time.time < _swoopUntil;
            float speed = swooping ? _swoopSpeed : _speed;
            Vector3 desired = Vector3.zero;
            if (_moving)
            {
                Vector3 to = _destination - position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance > 0.5f)
                    desired = to / distance * (swooping ? speed : Mathf.Min(speed, distance * 1.5f));
                else
                    _moving = false;
            }
            desired += Avoid(position, desired) * speed;
            desired.y = Mathf.Clamp((wantY - position.y) * (swooping ? 4f : 2f), -speed * 1.5f, speed * 1.5f);
            // A swoop is sharp: it steers hard (no momentum to carry it past the target).
            _velocity = Vector3.MoveTowards(_velocity, desired, _settings.Acceleration * (swooping ? 3f : 1f) * deltaTime);
            position += _velocity * deltaTime;
            transform.position = position;

            Turn(deltaTime);
            Pose(deltaTime);
        }

        // Steers round what's ahead: a sphere cast along its way; it climbs over and turns away from what it would hit.
        Vector3 Avoid(Vector3 position, Vector3 desired)
        {
            Vector3 way = _velocity.sqrMagnitude > 0.25f ? _velocity : desired;
            float length = way.magnitude * _settings.LookAhead + Radius;
            if (length < 0.5f || !Physics.SphereCast(position, Radius, way.normalized, out RaycastHit hit, length, _settings.Obstacles, QueryTriggerInteraction.Ignore))
                return Vector3.zero;
            Vector3 away = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            _altitude = Mathf.Max(_altitude, hit.point.y - GroundAt(position) + _settings.Clearance);
            return away * (1f - hit.distance / length);
        }

        void Turn(float deltaTime)
        {
            Vector3 look = _keepFacing || _facingOnly ? _facePoint - transform.position
                : _hasFacingEnd && !_moving ? _facingEnd
                : _velocity;
            look.y = 0f;
            if (look.sqrMagnitude < 0.01f)
                return;
            Quaternion want = Quaternion.LookRotation(look);
            float before = transform.eulerAngles.y;
            transform.rotation = Quaternion.RotateTowards(Quaternion.Euler(0f, before, 0f), want, _settings.TurnSpeed * deltaTime);
            float turned = Mathf.DeltaAngle(before, transform.eulerAngles.y) / Mathf.Max(deltaTime, 0.0001f);
            _bank = Mathf.Lerp(_bank, Mathf.Clamp(-turned / _settings.TurnSpeed, -1f, 1f) * _settings.BankAngle, deltaTime * 4f);
        }

        void Pose(float deltaTime)
        {
            if (_model == null)
                return;
            _bobPhase += deltaTime * _settings.HoverBobRate * Mathf.PI * 2f;
            float hover = 1f - Mathf.Clamp01(_velocity.magnitude / Mathf.Max(0.1f, _speed));
            _model.localPosition = _modelRestPosition + Vector3.up * (Mathf.Sin(_bobPhase) * _settings.HoverBob * hover);
            _model.localRotation = Quaternion.Euler(0f, 0f, _bank) * _modelRest;
        }

        // Falls straight down under gravity to the ground (dead, or a wing broke): true once it's down.
        internal bool Fall(float deltaTime, float gravity)
        {
            Vector3 position = transform.position;
            // Straight down to the ground itself (the height map's cells would leave it on a tree top).
            LayerMask mask = _settings != null ? _settings.Obstacles : (LayerMask)1;
            float ground = Physics.Raycast(position + Vector3.up, Vector3.down, out RaycastHit hit, 500f, mask, QueryTriggerInteraction.Ignore)
                ? hit.point.y : position.y;
            _velocity.y -= gravity * deltaTime;
            _velocity.x *= 1f - deltaTime;
            _velocity.z *= 1f - deltaTime;
            position += _velocity * deltaTime;
            if (position.y <= ground)
            {
                position.y = ground;
                transform.position = position;
                _velocity = Vector3.zero;
                return true;
            }
            transform.position = position;
            return false;
        }

        // Back in line with the root when it lands.
        internal void ResetPose()
        {
            _bank = 0f;
            if (_model == null)
                return;
            _model.localPosition = _modelRestPosition;
            _model.localRotation = _modelRest;
        }
    }
}
