using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using Opsive.Shared.Utility;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // It lost the player and is searching for them (EnemyBrain.Searching, EnemyDefinition.SearchTime).
    [Category("Aipocalypse/Melee")]
    public sealed class IsSearching : ConditionalNode
    {
        EnemyBrain _brain;

        public override void OnAwake() => _brain = GetComponent<EnemyBrain>();
        public override TaskStatus OnUpdate() => _brain.Searching ? TaskStatus.Success : TaskStatus.Failure;
    }

    // Runs (MeleeSettings.ApproachSpeedMultiplier) to where it last saw or heard the player, then turns to look round until
    // the search time runs out. Seeing them again cuts in through the hunt's abort.
    [Category("Aipocalypse/Melee")]
    public sealed class SearchLastKnown : ActionNode
    {
        // Seconds between two looks round once it got there (min, max), and how far off it looks.
        static readonly Vector2 LookInterval = new(0.9f, 1.8f);
        const float LookDistance = 4f;

        EnemyBrain _brain;
        EnemyMover _mover;
        bool _arrived;
        float _nextLook;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
            _mover = GetComponent<EnemyMover>();
        }

        public override void OnStart()
        {
            _arrived = false;
            _nextLook = 0f;
            MeleeSettings melee = _brain.Definition.Melee;
            if (melee != null)
                _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, this, multiply: melee.ApproachSpeedMultiplier));
            _mover.MoveTo(_brain.LastKnown, _brain.Definition.SearchTime);
        }

        public override TaskStatus OnUpdate()
        {
            if (!_brain.Searching)
            {
                _brain.EndSearch();
                return TaskStatus.Success;
            }
            if (!_arrived)
            {
                if (!_mover.Settled)
                    return TaskStatus.Running;
                _arrived = true;
                _brain.Stats.RemoveModifiers(this);
            }
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + Random.Range(LookInterval.x, LookInterval.y);
                Vector2 look = Random.insideUnitCircle.normalized * LookDistance;
                _mover.Face(_brain.transform.position + new Vector3(look.x, 0f, look.y));
            }
            return TaskStatus.Running;
        }

        public override void OnEnd()
        {
            _brain.Stats.RemoveModifiers(this);
            _mover.Halt();
        }
    }
}
