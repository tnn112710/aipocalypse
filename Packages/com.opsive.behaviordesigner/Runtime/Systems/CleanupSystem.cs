#if GRAPH_DESIGNER
/// ---------------------------------------------
/// Behavior Designer
/// Copyright (c) Opsive. All Rights Reserved.
/// https://www.opsive.com
/// ---------------------------------------------
namespace Opsive.BehaviorDesigner.Runtime.Systems
{
    using Opsive.BehaviorDesigner.Runtime;
    using Opsive.BehaviorDesigner.Runtime.Components;
    using Opsive.BehaviorDesigner.Runtime.Groups;
    using Opsive.BehaviorDesigner.Runtime.Tasks;
    using Unity.Burst;
    using Unity.Burst.Intrinsics;
    using Unity.Collections;
    using Unity.Entities;

    /// <summary>
    /// Clears per-tick branch state and rearms automatic trees.
    /// </summary>
    [DisableAutoCreation]
    [UpdateInGroup(typeof(BehaviorTreeSystemGroup), OrderLast = true)]
    [BurstCompile]
    public partial struct EvaluationCleanupSystem : ISystem
    {
        private EntityQuery m_BranchResetQuery;
        private EntityQuery m_RearmQuery;

        /// <summary>
        /// Creates the required objects for use within the job system.
        /// </summary>
        /// <param name="state">The current SystemState.</param>
        [BurstCompile]
        private void OnCreate(ref SystemState state)
        {
            m_BranchResetQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithPresent<EvaluateFlag>()
                .WithAllRW<BranchComponent>()
                .WithAbsent<BakedBehaviorTree>()
                .Build(ref state);
            m_BranchResetQuery.SetChangedVersionFilter(ComponentType.ReadWrite<BranchComponent>());
            m_RearmQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<EnabledFlag, BranchComponent>()
                .WithDisabledRW<EvaluateFlag>()
                .WithAbsent<BakedBehaviorTree>()
                .Build(ref state);
        }

        /// <summary>
        /// Updates the data object values for use within the job system.
        /// </summary>
        /// <param name="state">The current SystemState.</param>
        [BurstCompile]
        private void OnUpdate(ref SystemState state)
        {
            // EvaluateFlag may already be off when the tree finishes its tick. Reset at the end of
            // this update so a later tick can run even if it is requested inside the next traversal.
            state.Dependency = new BranchResetJob().ScheduleParallel(m_BranchResetQuery, state.Dependency);
            if (!m_RearmQuery.IsEmpty) {
                state.Dependency = new RearmJob().ScheduleParallel(m_RearmQuery, state.Dependency);
            }
        }

        /// <summary>
        /// Resets branch execution state in chunks with branch changes since the last cleanup.
        /// </summary>
        [BurstCompile]
        private partial struct BranchResetJob : IJobEntity
        {
            /// <summary>
            /// Resets the branch state for the next tick.
            /// </summary>
            /// <param name="branches">The branch buffer for this tree.</param>
            private void Execute(ref DynamicBuffer<BranchComponent> branches)
            {
                BehaviorTraversalCore.ResetBranchExecutionState(ref branches);
            }
        }

        /// <summary>
        /// Enables evaluation for automatic trees that are waiting for the next update.
        /// </summary>
        [BurstCompile]
        [WithDisabled(typeof(EvaluateFlag))]
        private partial struct RearmJob : IJobEntity
        {
            /// <summary>
            /// Rearms evaluation for the matched tree.
            /// </summary>
            /// <param name="evaluate">The disabled evaluation flag.</param>
            private void Execute(EnabledRefRW<EvaluateFlag> evaluate)
            {
                evaluate.ValueRW = true;
            }
        }
    }

    /// <summary>
    /// Resets the InterruptedFlag enabled value.
    /// </summary>
    [DisableAutoCreation]
    [UpdateInGroup(typeof(BehaviorTreeSystemGroup), OrderLast = true)]
    [BurstCompile]
    public partial struct InterruptedCleanupSystem : ISystem
    {
        private EntityQuery m_InterruptedCleanupQuery;
        private ComponentTypeHandle<InterruptedFlag> m_InterruptedComponentHandle;

        /// <summary>
        /// Creates the required objects for use within the job system.
        /// </summary>
        /// <param name="state">The current SystemState.</param>
        [BurstCompile]
        private void OnCreate(ref SystemState state)
        {
            m_InterruptedCleanupQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<InterruptedFlag>()
                .Build(ref state);
            m_InterruptedComponentHandle = state.GetComponentTypeHandle<InterruptedFlag>();
        }

        /// <summary>
        /// Updates the data object values for use within the job system.
        /// </summary>
        /// <param name="state">The current SystemState.</param>
        [BurstCompile]
        private void OnUpdate(ref SystemState state)
        {
            if (m_InterruptedCleanupQuery.IsEmpty) {
                return;
            }

            m_InterruptedComponentHandle.Update(ref state);
            var interruptedJob = new InterruptedCleanupJob()
            {
                InterruptedComponentHandle = m_InterruptedComponentHandle,
            };
            state.Dependency = interruptedJob.ScheduleParallel(m_InterruptedCleanupQuery, state.Dependency);
        }

        /// <summary>
        /// Job that resets the InterruptedFlag value.
        /// </summary>
        [BurstCompile(CompileSynchronously = true)]
        public partial struct InterruptedCleanupJob : IJobChunk
        {
            [UnityEngine.Tooltip("A reference to the Interrupted Component Handle.")]
            public ComponentTypeHandle<InterruptedFlag> InterruptedComponentHandle;

            /// <summary>
            /// Resets the InterruptedFlag value.
            /// </summary>
            /// <param name="chunk">The chunk containing interrupted trees.</param>
            /// <param name="unfilteredChunkIndex">The index of the chunk before filtering.</param>
            /// <param name="useEnabledMask">Should the enabled mask be used?</param>
            /// <param name="chunkEnabledMask">The enabled mask for the chunk.</param>
            [BurstCompile]
            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var enumerator = new ChunkEntityEnumerator(useEnabledMask, chunkEnabledMask, chunk.Count);
                while (enumerator.NextEntityIndex(out var i)) {
                    chunk.SetComponentEnabled<InterruptedFlag>(ref InterruptedComponentHandle, i, false);
                }
            }
        }
    }

    /// <summary>
    /// Completes behavior tree lifecycle transitions after their graph branches have ended.
    /// </summary>
    [DisableAutoCreation]
    [UpdateInGroup(typeof(BehaviorTreeSystemGroup), OrderLast = true)]
    [UpdateAfter(typeof(EvaluationCleanupSystem))]
    public partial struct LifecycleTransitionSystem : ISystem
    {
        private EntityQuery m_TransitionQuery;

        /// <summary>
        /// Creates the lifecycle transition query.
        /// </summary>
        /// <param name="state">The current system state.</param>
        private void OnCreate(ref SystemState state)
        {
            m_TransitionQuery = SystemAPI.QueryBuilder()
                .WithAll<BehaviorTreeLifecycleTransitionComponent, TaskComponent>()
                .Build();
        }

        /// <summary>
        /// Completes any transition whose lifecycle branch has returned a terminal status.
        /// </summary>
        /// <param name="state">The current system state.</param>
        private void OnUpdate(ref SystemState state)
        {
            // Lifecycle transitions are rare. Avoid the dependency sync and temporary allocation while none are active.
            if (m_TransitionQuery.IsEmpty) {
                return;
            }

            state.CompleteDependency();
            using var entities = m_TransitionQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < entities.Length; ++i) {
                var entity = entities[i];
                var transitionComponent = state.EntityManager.GetComponentData<BehaviorTreeLifecycleTransitionComponent>(entity);
                var taskComponents = state.EntityManager.GetBuffer<TaskComponent>(entity);
                if (transitionComponent.ConnectedIndex >= taskComponents.Length) {
                    BehaviorTree.CompleteLifecycleTransition(state.World, entity, transitionComponent.Transition);
                    continue;
                }

                var status = taskComponents[transitionComponent.ConnectedIndex].Status;
                if (status == TaskStatus.Success || status == TaskStatus.Failure) {
                    BehaviorTree.CompleteLifecycleTransition(state.World, entity, transitionComponent.Transition);
                }
            }
        }
    }
}
#endif