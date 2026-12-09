using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using Unity.Profiling;
using UnityEngine;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A procedural flinch on every hit, on any rig: the struck part (head, chest, spine, a thigh) is knocked away from the shot
    // by a damped spring layered over the animation, so steady fire visibly rocks the body without restarting a clip.
    // Plain data per body (EnemyBody); HitFlinchManager springs the moving ones after the Animators have written the pose.
    public sealed class HitFlinch
    {
        // Bone slots: humanoid bones, or a generic rig's EnemyReactionSettings.FlinchBones in the same order.
        const int Head = 0, Chest = 1, Spine = 2, LeftLeg = 3, RightLeg = 4, Slots = 5;
        // Share of a kick the neighbouring torso bone takes, so the body sways as one.
        const float Carry = 0.35f;
        const float RestAngle = 0.05f, RestSpeed = 0.5f;

        static readonly HumanBodyBones[] Human =
            { HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.Spine, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg };

        readonly Transform[] _bones = new Transform[Slots];
        readonly Vector3[] _angle = new Vector3[Slots];
        readonly Vector3[] _speed = new Vector3[Slots];
        readonly Animator _animator;
        readonly Renderer _visibility;
        EnemyReactionSettings _settings;

        internal bool Tracked { get; set; }

        HitFlinch(Animator animator, Renderer visibility)
        {
            _animator = animator;
            _visibility = visibility;
        }

        // Null when the rig has none of the bones (an unanimated kind).
        public static HitFlinch For(Animator animator, Renderer visibility, IReadOnlyList<string> genericBones)
        {
            if (animator == null)
                return null;
            var flinch = new HitFlinch(animator, visibility);
            bool any = false;
            Transform[] all = null;
            for (int i = 0; i < Slots; i++)
            {
                Transform bone = null;
                if (animator.isHuman)
                {
                    bone = animator.GetBoneTransform(Human[i]);
                    if (bone == null && i == Chest)
                        bone = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                }
                else if (genericBones != null && i < genericBones.Count && !string.IsNullOrEmpty(genericBones[i]))
                {
                    all ??= animator.GetComponentsInChildren<Transform>(true);
                    foreach (Transform t in all)
                        if (t.name == genericBones[i])
                        {
                            bone = t;
                            break;
                        }
                }
                flinch._bones[i] = bone;
                any |= bone != null;
            }
            return any ? flinch : null;
        }

        // A hit at `point` moving along `push` with `power` (DamageInfo.StaggerPower) landing in `zone`.
        public void Kick(HitZone zone, Vector3 point, Vector3 push, float power, EnemyReactionSettings settings)
        {
            _settings = settings;
            push.y = 0f;
            if (push.sqrMagnitude < 0.0001f || power <= 0f || settings.FlinchDegrees <= 0f)
                return;
            // Tilts the bone's top along the push.
            Vector3 axis = Vector3.Cross(Vector3.up, push.normalized);
            float omega = 2f * Mathf.PI * settings.FlinchFrequency;
            float kick = Mathf.Min(power, settings.FlinchPowerCap) * settings.FlinchDegrees * omega;
            int struck = Struck(zone, point);
            if (struck < 0)
                return;
            Add(struck, axis * kick * (zone == HitZone.Head ? settings.FlinchHeadScale : 1f));
            int carry = struck == Head ? Chest : struck == Chest ? Spine : struck == Spine ? Chest : Spine;
            Add(carry, axis * (kick * Carry));
        }

        void Add(int slot, Vector3 speed)
        {
            if (slot >= 0 && _bones[slot] != null)
                _speed[slot] += speed;
        }

        int Struck(HitZone zone, Vector3 point)
        {
            switch (zone)
            {
                case HitZone.Head:
                    return _bones[Head] != null ? Head : Chest;
                case HitZone.Limb:
                {
                    Transform left = _bones[LeftLeg], right = _bones[RightLeg];
                    if (left == null || right == null)
                        return left != null ? LeftLeg : right != null ? RightLeg : Spine;
                    return (point - left.position).sqrMagnitude <= (point - right.position).sqrMagnitude ? LeftLeg : RightLeg;
                }
                default:
                    Transform chest = _bones[Chest];
                    return chest != null && (_bones[Spine] == null || point.y >= chest.position.y - 0.1f) ? Chest : _bones[Spine] != null ? Spine : Chest;
            }
        }

        // Springs every bone back and lays the offsets over this frame's pose. False once all are at rest.
        internal bool Advance(float deltaTime)
        {
            // Paused (no time): the offsets hold and are laid on again.
            if (_settings == null)
                return false;
            float omega = 2f * Mathf.PI * _settings.FlinchFrequency;
            float stiffness = omega * omega, damping = 2f * _settings.FlinchDamping * omega, max = _settings.FlinchMaxDegrees;
            // Offsets go on top of what the Animator wrote this frame; a culled or frozen Animator writes nothing, so they'd pile up.
            bool apply = _animator != null && _animator.isActiveAndEnabled && (_visibility == null || _visibility.isVisible);
            bool moving = false;
            for (int i = 0; i < Slots; i++)
            {
                Transform bone = _bones[i];
                if (bone == null)
                    continue;
                Vector3 speed = _speed[i] + (-stiffness * _angle[i] - damping * _speed[i]) * deltaTime;
                Vector3 angle = Vector3.ClampMagnitude(_angle[i] + speed * deltaTime, max);
                _speed[i] = speed;
                _angle[i] = angle;
                float degrees = angle.magnitude;
                if (degrees > RestAngle || speed.sqrMagnitude > RestSpeed * RestSpeed)
                    moving = true;
                else
                {
                    _angle[i] = Vector3.zero;
                    _speed[i] = Vector3.zero;
                    continue;
                }
                if (apply && degrees > 0.0001f)
                    bone.rotation = Quaternion.AngleAxis(degrees, angle / degrees) * bone.rotation;
            }
            return moving;
        }

        // Back at rest at once (revived).
        public void Reset()
        {
            for (int i = 0; i < Slots; i++)
            {
                _angle[i] = Vector3.zero;
                _speed[i] = Vector3.zero;
            }
        }
    }

    // Springs every flinching body (HitFlinch) once a frame after the Animators have written the pose (VContainer's late tick
    // runs after the animation update); bodies join on a hit and leave at rest, so idle enemies cost nothing.
    public sealed class HitFlinchManager : ILateTickable
    {
        static readonly ProfilerMarker Marker = new("Aipocalypse.HitFlinchManager.Advance");
        readonly List<HitFlinch> _active = new(32);

        public int Count => _active.Count;

        public void Track(HitFlinch flinch)
        {
            if (flinch == null || flinch.Tracked)
                return;
            flinch.Tracked = true;
            _active.Add(flinch);
        }

        public void LateTick() => Advance(Time.deltaTime);

        public void Advance(float deltaTime)
        {
            using var _ = Marker.Auto();
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                HitFlinch flinch = _active[i];
                if (flinch.Advance(deltaTime))
                    continue;
                flinch.Tracked = false;
                int last = _active.Count - 1;
                _active[i] = _active[last];
                _active.RemoveAt(last);
            }
        }
    }
}
