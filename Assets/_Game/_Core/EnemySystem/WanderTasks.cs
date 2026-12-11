using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.Shared.Utility;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Tasks of the shared Wander subtree. Tuning comes from the enemy's definition (EnemyDefinition.Wander).
    [Category("Aipocalypse/Wander")]
    public sealed class ChooseWanderDestination : ActionNode
    {
        EnemyBrain _brain;
        EnemyMover _mover;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
            _mover = GetComponent<EnemyMover>();
        }

        public override TaskStatus OnUpdate()
        {
            WanderSettings wander = _brain.Definition.Wander;
            if (!_mover.TryFindDestination(_mover.Home, wander.Radius, wander.MinTravelDistance, wander.DestinationAttempts, out Vector3 destination))
                return TaskStatus.Failure;
            _brain.Destination = destination;
            return TaskStatus.Success;
        }
    }

    [Category("Aipocalypse/Wander")]
    public sealed class WalkToWanderDestination : ActionNode
    {
        EnemyBrain _brain;
        EnemyMover _mover;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
            _mover = GetComponent<EnemyMover>();
        }

        bool _glancing;

        public override void OnStart()
        {
            _glancing = false;
            _mover.MoveTo(_brain.Destination, _brain.Definition.Wander.TravelTimeout);
        }

        public override TaskStatus OnUpdate()
        {
            // A glimpse of the player: it stops and looks, then walks on.
            if (_brain.Glancing)
            {
                if (!_glancing)
                {
                    _glancing = true;
                    _mover.Halt();
                }
                _mover.Face(_brain.GlancePoint);
                return TaskStatus.Running;
            }
            if (_glancing)
            {
                _glancing = false;
                _mover.MoveTo(_brain.Destination, _brain.Definition.Wander.TravelTimeout);
            }
            return _mover.Arrived ? TaskStatus.Success : _mover.TimedOut ? TaskStatus.Failure : TaskStatus.Running;
        }

        public override void OnEnd() => _mover.Halt();
    }

    [Category("Aipocalypse/Wander")]
    public sealed class PauseWander : ActionNode
    {
        EnemyBrain _brain;
        float _until;

        EnemyMover _mover;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
            _mover = GetComponent<EnemyMover>();
        }

        public override void OnStart() => _until = Time.time + _brain.Definition.Wander.PauseDuration;

        public override TaskStatus OnUpdate()
        {
            if (_brain.Glancing)
            {
                _mover.Face(_brain.GlancePoint);
                return TaskStatus.Running;
            }
            return Time.time >= _until ? TaskStatus.Success : TaskStatus.Running;
        }
    }
}
