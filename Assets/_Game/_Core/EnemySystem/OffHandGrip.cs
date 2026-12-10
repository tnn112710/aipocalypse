using System.Collections.Generic;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Puts the off hand on a two-handed weapon's shaft while a gripping clip plays: humanoid retargeting leaves it a hand's
    // width beside the shaft in the vendor clips. The off hand copies the main hand's own grip, mirrored: where the shaft
    // runs through its fist and along which axis (measured from the main hand on the model, which holds the weapon by
    // construction). Each frame the hand turns the least it can to lay that axis along the shaft, then moves so the shaft
    // runs through the fist at the point nearest to where the clip put it.
    // Humanoid IK (IK Pass on the base layer), only in the Animator's IK callback: no Update, fine on crowd enemies. In the
    // callback the bones already hold this frame's pose before IK (measured: last frame's would leave it 15 cm off).
    [RequireComponent(typeof(Animator))]
    public sealed class OffHandGrip : MonoBehaviour
    {
        [SerializeField, Tooltip("The weapon, held by the main hand.")] Transform _weapon;
        [SerializeField, Tooltip("The part of the shaft the off hand may hold, in the weapon's local space.")] Vector3 _shaftStart;
        [SerializeField] Vector3 _shaftEnd;
        [SerializeField] AvatarIKGoal _hand = AvatarIKGoal.LeftHand;
        [SerializeField, Tooltip("Base-layer clips during which the off hand holds the shaft; the others let go.")]
        List<AnimationClip> _gripClips = new();
        [SerializeField, Min(0.01f), Tooltip("Seconds the hand takes to reach or let go of the shaft.")] float _blendTime = 0.15f;

        readonly List<AnimatorClipInfo> _infos = new();
        HashSet<AnimationClip> _grips;
        Animator _animator;
        Hand _off, _main;
        // The main hand's grip in its own frame (Hand.Frame): the point of the shaft in its fist and the shaft's direction.
        Vector3 _gripPoint, _gripAxis;
        bool _hasGrip;
        float _weight;

        // A hand's frame from its knuckles, the same on either side once mirrored: x across the knuckles (towards the index),
        // y from the wrist towards the fingers, z off the palm (`side` flips it on one hand: a mirror isn't a rotation).
        readonly struct Hand
        {
            readonly Transform _wrist, _index, _little, _middle;
            readonly float _side;

            public Hand(Animator animator, bool left, float side)
            {
                _wrist = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                _index = animator.GetBoneTransform(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
                Transform little = animator.GetBoneTransform(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
                _little = little != null ? little : animator.GetBoneTransform(left ? HumanBodyBones.LeftRingProximal : HumanBodyBones.RightRingProximal);
                _middle = animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                _side = side;
            }

            public bool Valid => _wrist != null && _index != null && _little != null && _middle != null;
            public Vector3 Wrist => _wrist.position;
            public Vector3 Knuckle => _middle.position;

            public void Frame(out Vector3 x, out Vector3 y, out Vector3 z)
            {
                x = (_index.position - _little.position).normalized;
                y = Vector3.ProjectOnPlane(_middle.position - _wrist.position, x).normalized;
                z = Vector3.Cross(x, y) * _side;
            }
        }

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _grips = new HashSet<AnimationClip>(_gripClips);
            if (!_animator.isHuman || _weapon == null)
                return;
            bool left = _hand == AvatarIKGoal.LeftHand;
            _off = new Hand(_animator, left, -1f);
            _main = new Hand(_animator, !left, 1f);
            if (!_off.Valid || !_main.Valid)
                return;
            // The main hand holds the weapon in the model's own pose: where the shaft's line passes its knuckles.
            Vector3 start = _weapon.TransformPoint(_shaftStart), end = _weapon.TransformPoint(_shaftEnd);
            Vector3 axis = (end - start).normalized;
            _main.Frame(out Vector3 x, out Vector3 y, out Vector3 z);
            Vector3 point = start + axis * Vector3.Dot(_main.Knuckle - start, axis) - _main.Wrist;
            _gripPoint = new Vector3(Vector3.Dot(point, x), Vector3.Dot(point, y), Vector3.Dot(point, z));
            _gripAxis = new Vector3(Vector3.Dot(axis, x), Vector3.Dot(axis, y), Vector3.Dot(axis, z));
            _hasGrip = true;
        }

        void OnDisable() => _weight = 0f;

        void OnAnimatorIK(int layer)
        {
            if (layer != 0 || !_hasGrip)
                return;
            _weight = Mathf.MoveTowards(_weight, GripShare(), Time.deltaTime / _blendTime);
            if (_weight <= 0.001f)
            {
                _animator.SetIKPositionWeight(_hand, 0f);
                _animator.SetIKRotationWeight(_hand, 0f);
                return;
            }
            Vector3 start = _weapon.TransformPoint(_shaftStart), end = _weapon.TransformPoint(_shaftEnd);
            Vector3 shaft = (end - start).normalized;
            _off.Frame(out Vector3 x, out Vector3 y, out Vector3 z);
            // Turn the hand the least it can so its grip axis lies along the shaft (either way round).
            Vector3 axis = x * _gripAxis.x + y * _gripAxis.y + z * _gripAxis.z;
            Quaternion turn = Quaternion.FromToRotation(axis, Vector3.Dot(axis, shaft) >= 0f ? shaft : -shaft);
            Vector3 fist = turn * (x * _gripPoint.x + y * _gripPoint.y + z * _gripPoint.z);
            Vector3 onShaft = Nearest(start, end, _off.Wrist + fist);
            _animator.SetIKPosition(_hand, onShaft - fist);
            _animator.SetIKRotation(_hand, turn * _animator.GetIKRotation(_hand));
            _animator.SetIKPositionWeight(_hand, _weight);
            _animator.SetIKRotationWeight(_hand, _weight);
        }

        public static Vector3 Nearest(Vector3 start, Vector3 end, Vector3 point)
        {
            Vector3 along = end - start;
            float share = along.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - start, along) / along.sqrMagnitude) : 0f;
            return start + along * share;
        }

        // How much of the base layer is a gripping clip now (blended through transitions).
        float GripShare()
        {
            float share = 0f;
            bool blending = _animator.IsInTransition(0);
            float next = blending ? _animator.GetAnimatorTransitionInfo(0).normalizedTime : 0f;
            _animator.GetCurrentAnimatorClipInfo(0, _infos);
            foreach (AnimatorClipInfo info in _infos)
                if (_grips.Contains(info.clip))
                    share += info.weight * (1f - next);
            if (blending)
            {
                _animator.GetNextAnimatorClipInfo(0, _infos);
                foreach (AnimatorClipInfo info in _infos)
                    if (_grips.Contains(info.clip))
                        share += info.weight * next;
            }
            return Mathf.Clamp01(share);
        }
    }
}
