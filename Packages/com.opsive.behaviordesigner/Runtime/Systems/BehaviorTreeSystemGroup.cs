#if GRAPH_DESIGNER
/// ---------------------------------------------
/// Behavior Designer
/// Copyright (c) Opsive. All Rights Reserved.
/// https://www.opsive.com
/// ---------------------------------------------
namespace Opsive.BehaviorDesigner.Runtime.Groups
{
    using Opsive.BehaviorDesigner.Runtime.Components;
    using Unity.Collections;
    using Unity.Entities;
    using UnityEngine;

    /// <summary>
    /// System group which runs all of the behavior tree systems.
    /// </summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BeginSimulationEntityCommandBufferSystem))]
    public partial class BehaviorTreeSystemGroup : ComponentSystemGroup
    {
        private bool m_Alive;
        private EntityQuery m_PendingWorkQuery;

        public bool Alive { get => m_Alive; }

        /// <summary>
        /// Disable the group if there are no behavior trees.
        /// </summary>
        [RuntimeInitializeOnLoadMethod]
        private static void Init()
        {
            if (BehaviorTree.BehaviorTreeCount > 0) {
                return;
            }

            var worlds = World.All;
            for (int i = 0; i < worlds.Count; ++i) {
                var systemGroup = worlds[i].GetExistingSystemManaged<BehaviorTreeSystemGroup>();
                if (systemGroup == null) {
                    continue;
                }
                systemGroup.Enabled = false;
            }
        }

        /// <summary>
        /// The group has been created.
        /// </summary>
        protected override void OnCreate()
        {
            base.OnCreate();

            m_Alive = true;
            using var builder = new EntityQueryBuilder(Allocator.Temp);
            m_PendingWorkQuery = builder.WithAll<BranchComponent>()
                .WithAny<EnabledFlag, EvaluateFlag, InterruptFlag, InterruptedFlag, BehaviorTreeLifecycleTransitionComponent>()
                .WithAbsent<BakedBehaviorTree>()
                .Build(this);
        }

        /// <summary>
        /// Update the system group.
        /// </summary>
        protected override void OnUpdate()
        {
            // Starting a branch or requesting a manual tick wakes the group. Check at the start of the
            // update so cleanup jobs can finish asynchronously and late tick requests stay pending.
            if (m_PendingWorkQuery.IsEmpty) {
                Enabled = false;
                return;
            }

            base.OnUpdate();
        }

        /// <summary>
        /// The group has been destroyed.
        /// </summary>
        protected override void OnDestroy()
        {
            base.OnDestroy();

            m_Alive = false;
        }
    }
}
#endif