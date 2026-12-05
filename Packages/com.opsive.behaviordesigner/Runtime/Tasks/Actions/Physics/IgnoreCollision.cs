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
    [Opsive.Shared.Utility.Description("Ignores collision between two colliders with optional duration.")]
    public class IgnoreCollision : Action
    {
        [Tooltip("The first Collider.")]
        [SerializeField] protected SharedVariable<Collider> m_Collider1;
        [Tooltip("The second Collider.")]
        [SerializeField] protected SharedVariable<Collider> m_Collider2;
        [Tooltip("Whether to ignore the collision.")]
        [SerializeField] protected SharedVariable<bool> m_Ignore = true;
        [Tooltip("The duration to ignore collision (0 = permanent).")]
        [SerializeField] protected SharedVariable<float> m_Duration = 0.0f;

        private float m_RestoreTime;
        private bool m_HasSetIgnore;
        private Collider m_AppliedCollider1;
        private Collider m_AppliedCollider2;
        private bool m_PreviousIgnore;
        private float m_AppliedDuration;

        /// <summary>
        /// Called when the action starts.
        /// </summary>
        public override void OnStart()
        {
            base.OnStart();
            m_HasSetIgnore = false;
        }

        /// <summary>
        /// Updates the collision ignore state.
        /// </summary>
        /// <returns>The status of the action.</returns>
        public override TaskStatus OnUpdate()
        {
            if (!m_HasSetIgnore) {
                var first = m_Collider1.Value;
                var second = m_Collider2.Value;
                if (first == null || second == null) { return TaskStatus.Success; }

                m_AppliedCollider1 = first;
                m_AppliedCollider2 = second;
                m_AppliedDuration = m_Duration.Value;
                m_RestoreTime = Time.time + m_AppliedDuration;
                m_PreviousIgnore = Physics.GetIgnoreCollision(first, second);
                Physics.IgnoreCollision(first, second, m_Ignore.Value);
                m_HasSetIgnore = true;
                if (m_AppliedDuration <= 0.0f) { return TaskStatus.Success; }
                return TaskStatus.Running;
            }

            if (m_AppliedDuration <= 0.0f) { return TaskStatus.Success; }
            if (Time.time < m_RestoreTime) { return TaskStatus.Running; }

            RestoreCollisionSetting();
            return TaskStatus.Success;
        }

        /// <summary>
        /// Restores a temporary collision setting when the action ends or is interrupted.
        /// </summary>
        public override void OnEnd()
        {
            RestoreCollisionSetting();
            base.OnEnd();
        }

        /// <summary>
        /// Restores the original setting for the exact collider pair that was modified.
        /// </summary>
        private void RestoreCollisionSetting()
        {
            if (m_HasSetIgnore && m_AppliedDuration > 0.0f &&
                m_AppliedCollider1 != null && m_AppliedCollider2 != null) {
                Physics.IgnoreCollision(m_AppliedCollider1, m_AppliedCollider2, m_PreviousIgnore);
            }
            m_HasSetIgnore = false;
            m_AppliedCollider1 = null;
            m_AppliedCollider2 = null;
        }

        /// <summary>
        /// Resets the action values back to their default.
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            m_Collider1 = null;
            m_Collider2 = null;
            m_Ignore = true;
            m_Duration = 0.0f;
        }
    }
}
#endif