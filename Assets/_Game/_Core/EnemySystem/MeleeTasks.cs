using System.Collections.Generic;
using MB13.Aipocalypse.Core.Entities;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using Opsive.Shared.Utility;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Tasks of the shared Melee subtree. Tuning comes from the enemy's definition (EnemyDefinition.Melee); the hunted target
    // is EnemyBrain.Target.
    [Category("Aipocalypse/Melee")]
    public sealed class ChooseTarget : ConditionalNode
    {
        EnemyBrain _brain;

        public override void OnAwake() => _brain = GetComponent<EnemyBrain>();

        // Also the abort check: re-run every think while the hunt or the wander below it runs.
        public override TaskStatus OnUpdate() => _brain.ChooseTarget() != null ? TaskStatus.Success : TaskStatus.Failure;
    }

    // What it last hunted died (EnemyBrain.TargetDefeated).
    [Category("Aipocalypse/Melee")]
    public sealed class TargetDefeated : ConditionalNode
    {
        EnemyBrain _brain;

        public override void OnAwake() => _brain = GetComponent<EnemyBrain>();
        public override TaskStatus OnUpdate() => _brain.TargetDefeated ? TaskStatus.Success : TaskStatus.Failure;
    }

    // Stands where it is and celebrates (a random dance, repeated) until something aborts it (a new target).
    [Category("Aipocalypse/Melee")]
    public sealed class Celebrate : ActionNode
    {
        EnemyBrain _brain;
        IEnemyLegs Legs => _brain.Legs;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
        }

        public override void OnStart()
        {
            Legs.Halt();
            if (_brain.Animation != null)
                _brain.Animation.Celebrate(true);
        }

        public override TaskStatus OnUpdate() => TaskStatus.Running;

        public override void OnEnd()
        {
            if (_brain.Animation != null)
                _brain.Animation.Celebrate(false);
        }
    }
}
