using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.Shared.Utility;
using MB13.Aipocalypse.Core.Combat;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // The Ambush subtree's waiting branch (119): with nothing to hunt or search, it walks home and lies there buried and still
    // (CreatureTag.Hidden; MeleeSettings.HideDepth) until it notices the player (its short SpotRange, a noise, a hit); the hunt
    // branch's abort then takes over and it rises. Runs until aborted.
    [Category("Aipocalypse/Ambush")]
    public sealed class LieInWait : ActionNode
    {
        EnemyBrain _brain;
        bool _hidden;
        bool _started;

        IEnemyLegs Legs => _brain.Legs;

        public override void OnAwake() => _brain = GetComponent<EnemyBrain>();

        public override void OnStart()
        {
            _started = true;
            _hidden = false;
            Legs.MoveTo(Legs.Home, 30f);
        }

        public override TaskStatus OnUpdate()
        {
            if (_hidden)
                return TaskStatus.Running;
            MeleeSettings melee = _brain.Definition.Melee;
            float atHome = melee != null ? melee.HideAtHome : 1.5f;
            if (Legs.Settled || FlatMath.SqrDistance(_brain.transform.position, Legs.Home) <= atHome * atHome)
            {
                Legs.Halt();
                _hidden = true;
                _brain.Mods.AddTag(CreatureTag.Hidden);
                _brain.Body?.SetBuried(melee != null ? melee.HideDepth : 1f);
            }
            return TaskStatus.Running;
        }

        // Aborted (it noticed the player, or was hit): it rises. OnEnd can run twice (BD's interrupted pass): guarded.
        public override void OnEnd()
        {
            if (!_started)
                return;
            _started = false;
            if (!_hidden)
                return;
            _hidden = false;
            _brain.Mods.RemoveTag(CreatureTag.Hidden);
            _brain.Body?.SetBuried(0f);
        }
    }
}
