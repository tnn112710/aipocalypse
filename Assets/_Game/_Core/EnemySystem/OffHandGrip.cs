using System.Collections.Generic;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Puts the off hand on a two-handed weapon's shaft while a gripping clip plays: humanoid retargeting leaves it a hand's
    // width beside the shaft in the vendor clips. The fist goes to the point of the shaft nearest to where the clip puts it.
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
        [SerializeField, Range(0f, 1f), Tooltip("Where the fist's centre is, from the wrist (0) to the middle finger's base (1).")]
        float _fist = 0.6f;

        readonly List<AnimatorClipInfo> _infos = new();
        HashSet<AnimationClip> _grips;
        Animator _animator;
        Transform _wrist, _knuckle;
        float _weight;

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _grips = new HashSet<AnimationClip>(_gripClips);
            bool left = _hand == AvatarIKGoal.LeftHand;
            if (_animator.isHuman)
            {
                _wrist = _animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                _knuckle = _animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            }
        }

        void OnDisable()
        {
            _weight = 0f;
        }

        void OnAnimatorIK(int layer)
        {
            if (layer != 0 || _weapon == null)
                return;
            _weight = Mathf.MoveTowards(_weight, GripShare(), Time.deltaTime / _blendTime);
            if (_weight <= 0.001f)
            {
                _animator.SetIKPositionWeight(_hand, 0f);
                return;
            }
            Vector3 start = _weapon.TransformPoint(_shaftStart), end = _weapon.TransformPoint(_shaftEnd);
            Vector3 wristToFist = _wrist != null && _knuckle != null ? (_knuckle.position - _wrist.position) * _fist : Vector3.zero;
            Vector3 fist = (_wrist != null ? _wrist.position : _animator.GetIKPosition(_hand)) + wristToFist;
            _animator.SetIKPosition(_hand, Nearest(start, end, fist) - wristToFist);
            _animator.SetIKPositionWeight(_hand, _weight);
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
