#if GRAPH_DESIGNER
/// ---------------------------------------------
/// Behavior Designer
/// Copyright (c) Opsive. All Rights Reserved.
/// https://www.opsive.com
/// ---------------------------------------------
namespace Opsive.BehaviorDesigner.Runtime.Tasks.Actions.Utility
{
    using Opsive.GraphDesigner.Runtime.Variables;
    using UnityEngine;

    [Opsive.Shared.Utility.Category("Utility")]
    [Opsive.Shared.Utility.Description("Limits how often an action can execute by enforcing a minimum time between executions.")]
    public class RateLimiter : Action
    {
        [Tooltip("The minimum amount of time (in seconds) that must pass between executions.")]
        [SerializeField] protected SharedVariable<float> m_MinInterval = 1f;
        [Tooltip("Should the interval use unscaled time?")]
        [SerializeField] protected SharedVariable<bool> m_UseUnscaledTime = false;

        private float m_LastScaledExecutionTime = -1f;
        private float m_LastUnscaledExecutionTime = -1f;

        /// <summary>
        /// Executes the action logic.
        /// </summary>
        /// <returns>The status of the action.</returns>
        public override TaskStatus OnUpdate()
        {
            var useUnscaledTime = m_UseUnscaledTime.Value;
            var currentTime = useUnscaledTime ? Time.unscaledTime : Time.time;
            var lastExecutionTime = useUnscaledTime ? m_LastUnscaledExecutionTime : m_LastScaledExecutionTime;
            if (lastExecutionTime < 0 || currentTime - lastExecutionTime >= m_MinInterval.Value) {
                m_LastScaledExecutionTime = Time.time;
                m_LastUnscaledExecutionTime = Time.unscaledTime;
                return TaskStatus.Success;
            }

            return TaskStatus.Running;
        }

        /// <summary>
        /// Resets the action values back to their default.
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            m_MinInterval = 1f;
            m_UseUnscaledTime = false;
        }
    }
}
#endif