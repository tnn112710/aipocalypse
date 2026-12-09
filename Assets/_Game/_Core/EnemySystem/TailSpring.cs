using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A tail with no animation of its own (the vendor clips leave it in its bind pose, so a body on its back points it at the
    // sky): each segment's tip is a damped spring pulled towards its rest direction and by gravity, kept at its length and
    // above the ground. Alive it sways and sags a little; dead, the spring lets go and the tail falls and lies on the ground.
    // Plain data per body (EnemyBody); TailSpringManager runs every visible one after the Animators.
    public sealed class TailSpring
    {
        readonly Transform[] _bones;
        readonly Quaternion[] _rest;
        readonly float[] _length;
        readonly Vector3[] _tip;
        readonly Vector3[] _speed;
        readonly Transform _root;
        readonly Animator _animator;
        readonly Renderer _visibility;
        readonly EnemyAnimationSettings _settings;
        readonly EnemyBody _body;
        bool _placed;

        internal bool Tracked { get; set; }

        TailSpring(Transform[] bones, Transform root, Animator animator, Renderer visibility, EnemyAnimationSettings settings, EnemyBody body)
        {
            _bones = bones;
            _root = root;
            _animator = animator;
            _visibility = visibility;
            _settings = settings;
            _body = body;
            int segments = bones.Length - 1;
            _rest = new Quaternion[segments];
            _length = new float[segments];
            _tip = new Vector3[segments];
            _speed = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                _rest[i] = bones[i].localRotation;
                _length[i] = Vector3.Distance(bones[i].position, bones[i + 1].position);
            }
        }

        public GameObject Owner => _body.gameObject;

        // The chain from the bone named settings.TailRoot down its first children; null when the rig has none (or a single bone).
        public static TailSpring For(Animator animator, Renderer visibility, EnemyAnimationSettings settings, EnemyBody body)
        {
            if (animator == null || settings == null || string.IsNullOrEmpty(settings.TailRoot))
                return null;
            Transform start = null;
            foreach (Transform t in animator.GetComponentsInChildren<Transform>(true))
                if (t.name == settings.TailRoot)
                {
                    start = t;
                    break;
                }
            var chain = new List<Transform>();
            for (Transform t = start; t != null; t = t.childCount > 0 ? t.GetChild(0) : null)
                chain.Add(t);
            return chain.Count < 2 ? null : new TailSpring(chain.ToArray(), body.transform, animator, visibility, settings, body);
        }

        // Back to the animated pose at once (revived): the next frame starts from rest.
        public void Reset() => _placed = false;

        // False once there's nothing more to do (the body was put away, or its frozen corpse keeps the last pose).
        internal bool Advance(float deltaTime)
        {
            if (_body == null || !_body.isActiveAndEnabled)
                return false;
            // A frozen corpse (EnemyAnimator.Freeze) keeps the tail where it lies; culled, nothing is drawn: skip the work.
            if (_animator == null || !_animator.enabled)
                return !_body.IsDead;
            if (_visibility != null && !_visibility.isVisible)
            {
                _placed = false;
                return true;
            }
            bool dead = _body.IsDead;
            float stiffness = dead ? _settings.TailDeadStiffness : _settings.TailStiffness;
            float gravity = dead ? 1f : _settings.TailGravity;
            float damping = Mathf.Exp(-_settings.TailDamping * deltaTime);
            float ground = _root.position.y + _settings.TailRadius;
            for (int i = 0; i < _rest.Length; i++)
            {
                Transform bone = _bones[i], child = _bones[i + 1];
                // Nothing animates the tail: put it back to rest first, so the bends below never pile up frame after frame.
                bone.localRotation = _rest[i];
                Vector3 target = child.position;
                if (!_placed)
                {
                    _tip[i] = target;
                    _speed[i] = Vector3.zero;
                }
                Vector3 speed = _speed[i] + ((target - _tip[i]) * stiffness + Physics.gravity * gravity) * deltaTime;
                speed *= damping;
                Vector3 tip = _tip[i] + speed * deltaTime;
                Vector3 from = bone.position;
                Vector3 along = tip - from;
                tip = from + (along.sqrMagnitude > 1e-8f ? along.normalized : (target - from).normalized) * _length[i];
                if (tip.y < ground)
                    tip.y = ground;
                _speed[i] = deltaTime > 0f ? (tip - _tip[i]) / deltaTime : speed;
                _tip[i] = tip;
                Vector3 current = child.position - from;
                Vector3 wanted = tip - from;
                if (current.sqrMagnitude > 1e-8f && wanted.sqrMagnitude > 1e-8f)
                    bone.rotation = Quaternion.FromToRotation(current, wanted) * bone.rotation;
            }
            _placed = true;
            return true;
        }
    }

    // Runs every enemy's TailSpring once a frame after the Animators have written the pose (VContainer's late tick); a body
    // leaves when it's put away. Culled tails cost one visibility check.
    public sealed class TailSpringManager : ILateTickable
    {
        static readonly ProfilerMarker Marker = new("Aipocalypse.TailSpringManager.Advance");
        readonly List<TailSpring> _active = new(32);

        public int Count => _active.Count;

        public void Track(TailSpring tail)
        {
            if (tail == null || tail.Tracked)
                return;
            tail.Tracked = true;
            _active.Add(tail);
        }

        public void LateTick() => Advance(Time.deltaTime);

        public void Advance(float deltaTime)
        {
            using var _ = Marker.Auto();
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                TailSpring tail = _active[i];
                if (tail.Advance(deltaTime))
                    continue;
                tail.Tracked = false;
                int last = _active.Count - 1;
                _active[i] = _active[last];
                _active.RemoveAt(last);
            }
        }
    }
}
