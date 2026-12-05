#if GRAPH_DESIGNER
/// ---------------------------------------------
/// Behavior Designer
/// Copyright (c) Opsive. All Rights Reserved.
/// https://www.opsive.com
/// ---------------------------------------------
namespace Opsive.BehaviorDesigner.Runtime.Tasks.Actions.Time
{
    using Opsive.GraphDesigner.Runtime.Variables;
    using UnityEngine;

    [Opsive.Shared.Utility.Category("Time")]
    [Opsive.Shared.Utility.Description("Sets the application target frame rate immediately.")]
    public class SetFrameRate : Action
    {
        [Tooltip("The target frame rate (-1 = platform default).")]
        [SerializeField] protected SharedVariable<int> m_TargetFrameRate = 60;
        // Kept for graphs authored with the deprecated frame-rate ramp.
        [SerializeField, HideInInspector] protected SharedVariable<float> m_TransitionDuration = 0.0f;

        /// <summary>
        /// Updates the frame rate.
        /// </summary>
        /// <returns>The status of the action.</returns>
        public override TaskStatus OnUpdate()
        {
            Application.targetFrameRate = m_TargetFrameRate.Value;
            return TaskStatus.Success;
        }

        /// <summary>
        /// Resets the action values back to their default.
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            m_TargetFrameRate = 60;
            m_TransitionDuration = 0.0f;
        }
    }
}
#endif