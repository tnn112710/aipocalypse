using System.Collections;
using Pathfinding;
using Pathfinding.ECS;
using Unity.Mathematics;
using MB13.Aipocalypse.Core.NavigationSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An enemy's legs: walks its FollowerEntity to a destination at its MoveSpeed stat. Behaviour tasks decide where; hits
    // push it (EnemyBody). Off-mesh links are one-way drops (off a ledge or a rock, NodeLink2): it walks to the edge and hops
    // down in a short arc, Airborne meanwhile (its fall clip), instead of A*'s straight glide.
    [RequireComponent(typeof(FollowerEntity))]
    public sealed class EnemyMover : MonoBehaviour, IEnemyLegs
    {
        // Face re-targets once the wanted facing turns past this (cos 10 deg).
        const float FacingTolerance = 0.985f;

        FollowerEntity _agent;
        AstarPath _navigation;
        // The prefab's local avoidance setting, restored on each activation.
        bool _avoids;
        bool _avoidsRead;
        float _deadline;
        // Facing set by Face (zero while walking or halted), so a still target doesn't re-path every think.
        Vector3 _facing;
        // Standing still (halted or facing) locks its local avoidance: others steer round it instead of nudging it, which
        // made crowded farm animals shake. Off for enemies.
        bool _holdGround;
        int _traversableTags = NavTags.Walkers;
        // Nearest-node lookups on the graphs its body size walks (BodyGraphs).
        NearestNodeConstraint _nearest = NearestNodeConstraint.Walkable;
        float _movedAt = float.NegativeInfinity;
        // Turning on the spot (Face): A* turns a standing agent at its max rotation speed, too quick for a body whose legs
        // step round slower. When set, Face lowers the max to this and walking restores the prefab's.
        float _faceTurnSpeed;
        // Facing a point while it walks (KeepFacing): the agent turns along its path, TickFacing turns the model on top.
        bool _keepFacing;
        Vector3 _facePoint;
        Transform _model;
        Quaternion _modelRest = Quaternion.identity;
        float _modelWorldYaw;
        // Degrees per second the agent turns while the model keeps facing (nobody sees the agent turn).
        const float HiddenTurnSpeed = 1440f;
        float _walkTurnSpeed;
        bool _walkTurnRead;

        DropLink _drop;

        // Dropping off a ledge right now (EnemyAnimator: Airborne).
        public bool Airborne { get; private set; }

        // Where it was when it started (wander circles around it), or where its last hunt for an objective ended (Rehome).
        public Vector3 Home { get; private set; }

        public void Rehome() => Home = transform.position;
        public bool Arrived => _agent.reachedDestination;
        public bool TimedOut => Time.time >= _deadline;
        // A walk is over: arrived (once the new path has had a moment to replace the old one's arrival) or timed out.
        public bool Settled => TimedOut || (Time.time - _movedAt > 0.3f && Arrived);
        // World velocity (m/s), for animation.
        public Vector3 Velocity => _agent.velocity;
        // How fast its legs carry it (EnemyAnimator): LegSpeed of its movement and the agent's own wish.
        public float OwnSpeed => LegSpeed(_agent.velocity, _agent.desiredVelocity);

        // The part of `velocity` along where it wants to go (`desired`), at most its wanted speed, over the ground: a knockback
        // push or a shove from behind slides it rather than being run.
        public static float LegSpeed(Vector3 velocity, Vector3 desired)
        {
            var want = new Vector2(desired.x, desired.z);
            float wanted = want.magnitude;
            if (wanted < 0.0001f)
                return 0f;
            float along = Vector2.Dot(new Vector2(velocity.x, velocity.z), want) / wanted;
            return Mathf.Clamp(along, 0f, wanted);
        }
        // Its body's radius on the ground (the FollowerEntity's): whether it fits through a gap.
        public float Radius => _agent.radius;

        public void Initialize(AstarPath navigation, EnemyDefinition definition, EnemyStats stats) =>
            Initialize(navigation, stats.Get(EnemyStat.MoveSpeed), definition.StopDistance, size: definition.Size, turnSpeed: definition.TurnSpeed);

        // For walkers that aren't enemies (farm animals, robots). `holdGround`: can't be pushed by others while standing still.
        // `traversableTags`: which A* tags it may walk (NavTags; robots alone walk RobotsOnly ground).
        // `faceTurnSpeed`: degrees a second when turning on the spot (0: the agent's max rotation speed). `size`: the graphs it
        // walks (BodyGraphs). `turnSpeed`: degrees a second it turns while walking (0: the agent's own).
        public void Initialize(AstarPath navigation, float speed, float stopDistance, bool holdGround = false, int traversableTags = NavTags.Walkers,
            float faceTurnSpeed = 0f, BodySize size = BodySize.Normal, float turnSpeed = 0f)
        {
            _holdGround = holdGround;
            _faceTurnSpeed = faceTurnSpeed;
            _traversableTags = traversableTags;
            _navigation = navigation;
            _agent = GetComponent<FollowerEntity>();
            if (!_avoidsRead)
            {
                _avoids = _agent.enableLocalAvoidance;
                _avoidsRead = true;
            }
            _agent.enableLocalAvoidance = _avoids;
            Airborne = false;
            _drop ??= new DropLink(this);
            _agent.onTraverseOffMeshLink = _drop;
            if (!_walkTurnRead)
            {
                _walkTurnSpeed = _agent.movementSettings.follower.maxRotationSpeed;
                _walkTurnRead = true;
            }
            if (turnSpeed > 0f)
            {
                _walkTurnSpeed = turnSpeed;
                if (_faceTurnSpeed <= 0f)
                    _faceTurnSpeed = turnSpeed;
            }
            MaxTurn(_walkTurnSpeed);
            PathRequestSettings pathfinding = _agent.pathfindingSettings;
            pathfinding.traversableTags = traversableTags;
            pathfinding.graphMask = BodyGraphs.Mask(navigation, size);
            _nearest = BodyGraphs.Walkable(navigation, size);
            _agent.pathfindingSettings = pathfinding;
            Home = transform.position;
            _agent.maxSpeed = AgentSpeed(speed, transform.localScale.y);
            _agent.stopDistance = stopDistance;
            _agent.isStopped = true;
            Lock(true);
            _keepFacing = false;
            _modelWorldYaw = transform.eulerAngles.y;
            if (_model != null)
                _model.localRotation = _modelRest;
        }

        // Puts it at `position` with no path left over (pooled respawns: call after enabling, the agent's entity exists then).
        public void Teleport(Vector3 position)
        {
            if (_agent == null)
                _agent = GetComponent<FollowerEntity>();
            _agent.Teleport(position, true);
        }

        public void SetSpeed(float speed)
        {
            if (_agent != null)
                _agent.maxSpeed = AgentSpeed(speed, transform.localScale.y);
        }

        // The agent's speed setting for `speed` m/s: A* multiplies it by the body's scale (bosses, elites).
        public static float AgentSpeed(float speed, float scale) => speed / Mathf.Max(Mathf.Abs(scale), 0.01f);

        // Moves it by `delta` on top of its own walking (knockback); the agent keeps itself on the navmesh.
        // Shoves it by `delta` (a lunge, a knockback). Standing (Face), its spot moves with it, or it would walk back to where
        // it stood, turning its back on its target.
        public void Push(Vector3 delta)
        {
            if (_agent == null)
                return;
            _agent.Move(delta);
            if (_facing != Vector3.zero && !_agent.isStopped)
                _agent.SetDestination(transform.position + delta, _facing);
        }

        // A walkable point within `radius` of `center`, reachable from here and at least `minDistance` away.
        // The ground it may wander to (SpawnOrders.Territory, set by its brain each life); null = anywhere.
        public Bounds? Territory { get; set; }

        public bool TryFindDestination(Vector3 center, float radius, float minDistance, int attempts, out Vector3 destination)
        {
            destination = default;
            var origin = _navigation.GetNearest(transform.position, _nearest);
            if (origin.node == null)
                return false;
            for (int i = 0; i < attempts; i++)
            {
                var offset = Random.insideUnitCircle * radius;
                var nearest = _navigation.GetNearest(center + new Vector3(offset.x, 0f, offset.y), _nearest);
                if (nearest.node == null || !NavTags.Allows(_traversableTags, nearest.node.Tag) || !PathUtilities.IsPathPossible(origin.node, nearest.node))
                    continue;
                if ((nearest.position - center).sqrMagnitude > radius * radius)
                    continue;
                if ((nearest.position - transform.position).sqrMagnitude < minDistance * minDistance)
                    continue;
                if (!SpawnOrders.Contains(Territory, nearest.position))
                    continue;
                destination = nearest.position;
                return true;
            }
            return false;
        }

        // Sets off; TimedOut turns true after `timeout` seconds.
        public void MoveTo(Vector3 destination, float timeout)
        {
            _agent.destination = destination;
            _facing = Vector3.zero;
            _deadline = Time.time + timeout;
            _movedAt = Time.time;
            _agent.isStopped = false;
            MaxTurn(_keepFacing ? HiddenTurnSpeed : _walkTurnSpeed);
            Lock(false);
        }

        // Walks to `destination` and ends up facing `facing` (A* leads in on an arc): a dog stepping round to face something.
        public void MoveTo(Vector3 destination, Vector3 facing, float timeout)
        {
            _agent.SetDestination(destination, facing);
            _facing = Vector3.zero;
            _deadline = Time.time + timeout;
            _movedAt = Time.time;
            _agent.isStopped = false;
            MaxTurn(_keepFacing ? HiddenTurnSpeed : _walkTurnSpeed);
            Lock(false);
        }

        // The navmesh point under `point` when one is within `tolerance` of it (flat).
        // Whether it could walk to `point`: navmesh within `tolerance` of it (across) that connects to where it stands (a rock
        // or pillar top has its own islands of navmesh).
        public bool CanReach(Vector3 point, float tolerance, out Vector3 onMesh)
        {
            var nearest = _navigation.GetNearest(point, _nearest);
            onMesh = nearest.position;
            if (nearest.node == null || !NavTags.Allows(_traversableTags, nearest.node.Tag))
                return false;
            Vector3 off = onMesh - point;
            off.y = 0f;
            if (off.magnitude > tolerance)
                return false;
            var own = _navigation.GetNearest(transform.position, _nearest);
            return own.node != null && PathUtilities.IsPathPossible(own.node, nearest.node);
        }

        public bool OnGround(Vector3 point, float tolerance, out Vector3 onMesh)
        {
            var nearest = _navigation.GetNearest(point, _nearest);
            onMesh = nearest.position;
            if (nearest.node == null || !NavTags.Allows(_traversableTags, nearest.node.Tag))
                return false;
            Vector3 off = onMesh - point;
            off.y = 0f;
            return off.magnitude <= tolerance;
        }

        // Keeps its model turned to `point` while it walks (backing off, circling a target): the agent turns along its path
        // (fast: the model hides it), the model keeps its own facing on top, so it steps back or sideways instead of turning
        // its back; a controller with side and back moves blends them (EnemyAnimator). Until StopFacing or Face; then the
        // model turns back in line with the agent.
        public void KeepFacing(Vector3 point)
        {
            _facePoint = point;
            if (_model == null)
                return;
            if (!_keepFacing && !KeepsFacing)
                _modelWorldYaw = _model.eulerAngles.y;
            _keepFacing = true;
            MaxTurn(HiddenTurnSpeed);
        }

        public void StopFacing()
        {
            if (!_keepFacing)
                return;
            _keepFacing = false;
            MaxTurn(_walkTurnSpeed);
        }

        // The child that turns while KeepFacing (the animated model); null = it never turns apart from the agent.
        public void SetModel(Transform model)
        {
            _model = model;
            _modelRest = model != null ? model.localRotation : Quaternion.identity;
        }

        // Turned (or turning back) apart from the agent: EnemyManager ticks it each frame.
        public bool KeepsFacing => _keepFacing || (_model != null && Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, _modelWorldYaw)) > 0.5f);

        // Each frame while KeepsFacing (EnemyManager): turns the model (in the world, whatever the agent does) towards the
        // point, or back in line with the agent, at its walking turn speed.
        internal void TickFacing(float deltaTime)
        {
            if (_model == null)
                return;
            float rootYaw = transform.eulerAngles.y;
            float target = rootYaw;
            if (_keepFacing)
            {
                Vector3 direction = _facePoint - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.0001f)
                    target = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            }
            float speed = _walkTurnSpeed > 0f ? _walkTurnSpeed : 360f;
            _modelWorldYaw = Mathf.MoveTowardsAngle(_modelWorldYaw, target, speed * deltaTime);
            _model.localRotation = Quaternion.Euler(0f, Mathf.DeltaAngle(rootYaw, _modelWorldYaw), 0f) * _modelRest;
        }

        // Stands where it is and turns towards `point` (A* turns an agent in place toward the facing of a destination it's on).
        public void Face(Vector3 point)
        {
            _keepFacing = false;
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                return;
            direction.Normalize();
            if (!_agent.isStopped && Vector3.Dot(direction, _facing) >= FacingTolerance)
                return;
            _facing = direction;
            if (_faceTurnSpeed > 0f)
                MaxTurn(_faceTurnSpeed);
            _agent.SetDestination(transform.position, direction);
            _deadline = float.PositiveInfinity;
            _agent.isStopped = false;
            Lock(true);
        }

        // Dead: others walk through the body instead of steering round it (its colliders are off too).
        public void StopAvoiding()
        {
            if (_agent != null)
                _agent.enableLocalAvoidance = false;
        }

        public void Halt()
        {
            _facing = Vector3.zero;
            if (_agent == null)
                return;
            _agent.isStopped = true;
            Lock(true);
        }

        void MaxTurn(float degreesPerSecond)
        {
            if (!_walkTurnRead)
                return;
            MovementSettings settings = _agent.movementSettings;
            if (Mathf.Approximately(settings.follower.maxRotationSpeed, degreesPerSecond))
                return;
            settings.follower.maxRotationSpeed = degreesPerSecond;
            _agent.movementSettings = settings;
        }

        void Lock(bool standing)
        {
            if (!_holdGround)
                return;
            Pathfinding.ECS.RVO.RVOAgent settings = _agent.rvoSettings;
            if (settings.locked == standing)
                return;
            settings.locked = standing;
            _agent.rvoSettings = settings;
        }

        // Seconds a drop of `height` metres takes: about a free fall, plus the hop off the edge.
        public static float DropTime(float height) => Mathf.Clamp(Mathf.Sqrt(2f * Mathf.Max(0f, height) / 9.81f) + 0.2f, 0.35f, 1f);

        // Where a drop from `start` to `end` is at `t` (0..1): straight over the ground, falling faster as it goes, with a
        // little hop up off the edge first.
        public static Vector3 DropPoint(Vector3 start, Vector3 end, float t)
        {
            t = Mathf.Clamp01(t);
            Vector3 flat = Vector3.Lerp(start, end, t);
            flat.y = start.y + (end.y - start.y) * t * t + DropHop * 4f * t * (1f - t);
            return flat;
        }

        // Metres it rises off the edge.
        const float DropHop = 0.35f;

        sealed class DropLink : IOffMeshLinkHandler, IOffMeshLinkStateMachine
        {
            readonly EnemyMover _mover;

            public DropLink(EnemyMover mover) => _mover = mover;

            public IOffMeshLinkStateMachine GetOffMeshLinkStateMachine(AgentOffMeshLinkTraversalContext context) => this;

            public IEnumerable OnTraverseOffMeshLink(AgentOffMeshLinkTraversalContext context)
            {
                float3 start = context.link.relativeStart, end = context.link.relativeEnd;
                float3 up = context.movementPlane.ToWorld(float2.zero, 1f);
                quaternion facing = quaternion.LookRotationSafe(context.movementPlane.ToWorld(context.movementPlane.ToPlane(end - start), 0f), up);
                while (!context.MoveTowards(start, facing, true, false).reached)
                    yield return null;
                context.DisableLocalAvoidance();
                _mover.Airborne = true;
                float duration = DropTime(start.y - end.y), elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += context.deltaTime;
                    context.Teleport(DropPoint(start, end, elapsed / duration));
                    yield return null;
                }
                _mover.Airborne = false;
            }

            public void OnFinishTraversingOffMeshLink(AgentOffMeshLinkTraversalContext context) => _mover.Airborne = false;

            public void OnAbortTraversingOffMeshLink() => _mover.Airborne = false;
        }
    }
}
