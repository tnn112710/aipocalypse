using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A body that goes limp when it dies (EnemyBody): the Model's main bones carry rigidbodies and joints, kinematic with their
    // colliders off while it lives; at death the Animator stops (EnemyAnimator.GoLimp), the bodies take over with its running
    // speed and the killing hit throws them. Once it lies still they freeze again so the corpse can sink with its Model.
    // Built by the kind's builder (BuildKobolds.Ragdoll). No Update.
    public sealed class EnemyRagdoll : MonoBehaviour
    {
        [SerializeField, Tooltip("The bone bodies, hips first")] Rigidbody[] _bodies = new Rigidbody[0];
        [SerializeField, Tooltip("Their colliders: off while it lives (its hit colliders take the shots)")] Collider[] _colliders = new Collider[0];

        public bool IsLimp { get; private set; }
        // Where the body lies (its hips).
        public Vector3 Center => _bodies.Length > 0 && _bodies[0] != null ? _bodies[0].position : transform.position;

        void Awake() => Stiffen();

        public bool Owns(Collider collider) => System.Array.IndexOf(_colliders, collider) >= 0;

        // Alive: the Animator moves the bones.
        public void Stiffen()
        {
            IsLimp = false;
            foreach (Rigidbody body in _bodies)
                body.isKinematic = true;
            foreach (Collider collider in _colliders)
                collider.enabled = false;
        }

        // Killed: every bone keeps moving at `velocity` (its run), the one nearest `point` is thrown by `push` (m/s, already
        // scaled and capped by the reaction settings).
        public void GoLimp(Vector3 velocity, Vector3 push, Vector3 point)
        {
            IsLimp = true;
            foreach (Collider collider in _colliders)
                collider.enabled = true;
            Rigidbody nearest = null;
            float best = float.MaxValue;
            foreach (Rigidbody body in _bodies)
            {
                body.isKinematic = false;
                body.linearVelocity = velocity;
                body.angularVelocity = Vector3.zero;
                float distance = (body.worldCenterOfMass - point).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = body;
                }
            }
            if (nearest != null)
                nearest.AddForceAtPosition(push, point, ForceMode.VelocityChange);
            if (_bodies.Length > 0 && nearest != _bodies[0])
                _bodies[0].AddForce(push * 0.5f, ForceMode.VelocityChange);
        }

        // Lying still: physics lets go, so sinking the Model moves the bones with it.
        public void Freeze()
        {
            foreach (Rigidbody body in _bodies)
                body.isKinematic = true;
            foreach (Collider collider in _colliders)
                collider.enabled = false;
        }
    }
}
