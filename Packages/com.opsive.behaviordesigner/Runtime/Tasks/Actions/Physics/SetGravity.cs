#if GRAPH_DESIGNER
/// ---------------------------------------------
/// Behavior Designer
/// Copyright (c) Opsive. All Rights Reserved.
/// https://www.opsive.com
/// ---------------------------------------------
namespace Opsive.BehaviorDesigner.Runtime.Tasks.Actions.PhysicsTasks
{
    using Opsive.GraphDesigner.Runtime.Variables;
    using UnityEngine;

    [Opsive.Shared.Utility.Category("Physics")]
    [Opsive.Shared.Utility.Description("Sets global gravity with an optional transition or applies acceleration to a Rigidbody.")]
    public class SetGravity : Action
    {
        [Tooltip("The target gravity vector.")]
        [SerializeField] protected SharedVariable<Vector3> m_Gravity = new Vector3(0, -9.81f, 0);
        [Tooltip("The global gravity transition duration (0 = instant).")]
        [SerializeField] protected SharedVariable<float> m_TransitionDuration = 0.0f;
        [Tooltip("Whether to set Physics.gravity or apply acceleration to the Rigidbody.")]
        [SerializeField] protected SharedVariable<bool> m_UseGlobalGravity = true;
        [Tooltip("The Rigidbody to accelerate when Use Global Gravity is false.")]
        [SerializeField] protected SharedVariable<Rigidbody> m_Rigidbody;

        private Vector3 m_StartGravity;
        private float m_ElapsedTime;

        /// <summary>
        /// Called when the action starts.
        /// </summary>
        public override void OnStart()
        {
            base.OnStart();
            m_ElapsedTime = 0.0f;
            m_StartGravity = Physics.gravity;
        }

        /// <summary>
        /// Updates the gravity.
        /// </summary>
        /// <returns>The status of the action.</returns>
        public override TaskStatus OnUpdate()
        {
            if (m_UseGlobalGravity.Value) {
                var duration = m_TransitionDuration.Value;
                if (duration > 0.0f) {
                    m_ElapsedTime += Time.deltaTime;
                    var progress = Mathf.Clamp01(m_ElapsedTime / duration);
                    Physics.gravity = Vector3.Lerp(m_StartGravity, m_Gravity.Value, progress);
                    if (progress < 1.0f) { return TaskStatus.Running; }
                } else {
                    Physics.gravity = m_Gravity.Value;
                }
            } else if (m_Rigidbody.Value != null) {
                m_Rigidbody.Value.useGravity = false;
                m_Rigidbody.Value.AddForce(m_Gravity.Value, ForceMode.Acceleration);
            }

            return TaskStatus.Success;
        }

        /// <summary>
        /// Resets the action values back to their default.
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            m_Gravity = new Vector3(0, -9.81f, 0);
            m_TransitionDuration = 0.0f;
            m_UseGlobalGravity = true;
            m_Rigidbody = null;
        }
    }
}
#endif