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
        public override TaskStatus OnUpdate() => _brain.Senses.Searching ? TaskStatus.Success : TaskStatus.Failure;
    }

    // Searches where it last saw or heard the player (EnemyBrain.LastKnown). A fresh noise first makes it stop and stare that
    // way (EnemyBrain.StareUntil); then it goes there, at a run (MeleeSettings.ApproachSpeedMultiplier) when the search is
    // urgent (shot at, hit, called) or at a walk, and looks round until the search time runs out. A new noise moves the spot
    // and it sets off again. Spotting the player cuts in through the hunt's abort.
    [Category("Aipocalypse/Melee")]
    public sealed class SearchLastKnown : ActionNode
    {
        // Seconds between two looks round once it got there (min, max), and how far off it looks.
        static readonly Vector2 LookInterval = new(0.9f, 1.8f);
        const float LookDistance = 4f;

        EnemyBrain _brain;
        IEnemyLegs Legs => _brain.Legs;
        bool _arrived;
        bool _moving;
        bool _urgent;
        int _version;
        int _interruptions;
        float _nextLook;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
        }

        public override void OnStart()
        {
            _arrived = false;
            _moving = false;
            _nextLook = 0f;
            _version = _brain.Senses.SearchVersion;
            _interruptions = _brain.Interruptions;
            if (Time.time < _brain.Senses.StareUntil)
                Legs.Face(_brain.Senses.LastKnown);
            else
                SetOff();
        }

        public override TaskStatus OnUpdate()
        {
            if (!_brain.Senses.Searching)
            {
                _brain.Senses.GiveUpSearch();
                return TaskStatus.Success;
            }
            if (_version != _brain.Senses.SearchVersion || _interruptions != _brain.Interruptions)
            {
                _version = _brain.Senses.SearchVersion;
                _interruptions = _brain.Interruptions;
                _arrived = false;
                if (Time.time < _brain.Senses.StareUntil)
                {
                    _moving = false;
                    Legs.Face(_brain.Senses.LastKnown);
                }
                else
                    SetOff();
                return TaskStatus.Running;
            }
            if (!_moving)
            {
                if (Time.time < _brain.Senses.StareUntil)
                    return TaskStatus.Running;
                SetOff();
                return TaskStatus.Running;
            }
            if (!_arrived)
            {
                if (_urgent != _brain.Senses.SearchUrgent)
                    Pace();
                if (!Legs.Settled)
                    return TaskStatus.Running;
                _arrived = true;
                _brain.Stats.RemoveModifiers(this);
            }
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + Random.Range(LookInterval.x, LookInterval.y);
                Vector2 look = Random.insideUnitCircle.normalized * LookDistance;
                Legs.Face(_brain.transform.position + new Vector3(look.x, 0f, look.y));
            }
            return TaskStatus.Running;
        }

        public override void OnEnd()
        {
            _brain.Stats.RemoveModifiers(this);
            Legs.Halt();
        }

        void SetOff()
        {
            _moving = true;
            Pace();
            // A guess off the walkable ground (past a wall, outside the area) searches the nearest walkable spot instead.
            Vector3 spot = Legs.OnGround(_brain.Senses.LastKnown, float.PositiveInfinity, out Vector3 snapped) ? snapped : _brain.Senses.LastKnown;
            Legs.MoveTo(spot, _brain.Definition.SearchTime);
        }

        // Runs when the search is urgent, else walks.
        void Pace()
        {
            _urgent = _brain.Senses.SearchUrgent;
            _brain.Stats.RemoveModifiers(this);
            MeleeSettings melee = _brain.Definition.Melee;
            if (_urgent && melee != null)
                _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, this, multiply: melee.ApproachSpeedMultiplier));
        }
    }
}
