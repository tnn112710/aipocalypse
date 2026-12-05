using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class ADArmatureLimb
    {
        public AD_ArmIK IKArmProcessor { get; private set; }
        public AD_TwoBoneIK IKLegProcessor { get; private set; }
        public AD_CCDIK IKCCDProcessor { get; private set; }
        private AD_LimbIK feetStretchProcessor;

        [SerializeField] private string feetBoneOverridePath = "";

        [System.NonSerialized] private Transform cachedFeetOverride;
        [System.NonSerialized] private Transform cachedFeetOverrideRoot;
        [System.NonSerialized] private string cachedFeetOverridePath;

        public bool HasIKFeetBoneOverride => !string.IsNullOrEmpty(feetBoneOverridePath);

        /// <summary> Store the optional extension bone relative to the rig, shared by every clip </summary>
        public void SetIKFeetBoneOverride(Transform bone)
        {
            feetBoneOverridePath = bone == null ? "" : AnimationUtility.CalculateTransformPath(bone, LatestAnimator);
            cachedFeetOverride = null;
            cachedFeetOverridePath = null;
        }

        bool ikCCDOk = false;
        bool ikError = false;

        public void CheckForIKInitialization(AnimationDesignerSave save, ADClipSettings_IK.IKSet ikSet, ADClipSettings_Main main, float progr, float dt, float boneBlend, bool reInitialize)
        {
            ikError = false;

            ikSet.RefreshMod(save, main);

            for (int i = 0; i < Bones.Count; i++)
            {
                Bones[i].RefreshTransformReference(save.Armature, false);
            }

            if (ikSet.IKType == ADClipSettings_IK.IKSet.EIKType.ArmIK)
            {
                if (IKArmProcessor == null || reInitialize || IKArmProcessor.IsCorrect == false || ikSet.requestReinitialize)
                {
                    if (Bones.Count == 4)
                    {
                        for (int i = 0; i < Bones.Count; i++)
                        {
                            if (Bones[i].T == null) { ikError = true; return; }
                        }

                        save.RestoreTPose();
                        IKArmProcessor = new AD_ArmIK();
                        IKArmProcessor.SetBones(Bones[0].T, Bones[1].T, Bones[2].T, Bones[3].T);
                        IKArmProcessor.Init(save.LatestAnimator.transform);
                        ikSet.requestReinitialize = false;
                    }
                }
            }

            if (ikSet.IKType == ADClipSettings_IK.IKSet.EIKType.FootIK)
                if (IKLegProcessor == null || reInitialize || ikSet.requestReinitialize || IKLegProcessor.Initialized == false || IKLegProcessor.Bones == null || IKLegProcessor.Bones.Length == 0 || IKLegProcessor.StartBone == null || GetIKFeetBone() != (feetStretchProcessor == null ? null : feetStretchProcessor.FeetIKBone.transform))
                    if (Bones.Count == 3)
                    {
                        if (Bones[0].T == null) { ikError = true; return; }
                        save.RestoreTPose();
                        IKLegProcessor = new AD_TwoBoneIK(Bones[0].T, Bones[1].T, Bones[2].T);
                        IKLegProcessor.AllowEditModeInit = true;
                        //IKLegProcessor.UseEnsuredRotation = true;
                        IKLegProcessor.Init(LatestAnimator.transform);

                        feetStretchProcessor = null;
                        Transform feet = GetIKFeetBone();

                        if (feet != null)
                        {
                            feetStretchProcessor = new AD_LimbIK();
                            feetStretchProcessor.SetLegWithFeet(Bones[0].T, Bones[1].T, Bones[2].T, feet);
                            feetStretchProcessor.Init(LatestAnimator.transform);
                            feetStretchProcessor.UseEndBoneMapping = false;

                            // Match Legs Animator with its default FeetSensitivity of 0.5
                            feetStretchProcessor.FeetStretchSensitivity = 1f;
                            feetStretchProcessor.FeetFadeQuicker = 1.125f;
                            feetStretchProcessor.FeetStretchLimit = 0.9f;
                        }

                        ikSet.requestReinitialize = false;
                    }

            ikCCDOk = false;

            if (ikSet.IKType == ADClipSettings_IK.IKSet.EIKType.ChainIK)
                if (IKCCDProcessor == null || reInitialize || ikSet.requestReinitialize || IKCCDProcessor.Initialized == false || IKCCDProcessor.Bones == null || IKCCDProcessor.Bones.Length == 0 || IKCCDProcessor.StartBone == null)
                    if (Bones.Count > 2)
                    {
                        ikCCDOk = true;
                        Transform[] chain = new Transform[Bones.Count];
                        for (int i = 0; i < Bones.Count; i++) { if (Bones[i].T == null) { ikError = true; return; } chain[i] = Bones[i].T; }
                        save.RestoreTPose();
                        IKCCDProcessor = new AD_CCDIK(chain);
                        IKCCDProcessor.Init(save.LatestAnimator.transform);
                        ikSet.requestReinitialize = false;
                    }

            if (reInitialize)
            {
                UpdateIKParams(ikSet, GetIKBlending(ikSet, progr, boneBlend));
                IKLateUpdateSimulation(ikSet, dt, progr, boneBlend, main);
            }
        }



        /// <summary> Detects the toes bone used to extend the leg reach by lifting the heel </summary>
        public Transform GetIKFeetBone()
        {
            if (Bones.Count != 3) return null;

            Transform ankle = Bones[2].T;

            if (ankle == null) return null;

            if (HasIKFeetBoneOverride)
            {
                if (!LatestAnimator) return null;

                if (cachedFeetOverrideRoot != LatestAnimator || cachedFeetOverridePath != feetBoneOverridePath || !cachedFeetOverride)
                {
                    cachedFeetOverrideRoot = LatestAnimator;
                    cachedFeetOverridePath = feetBoneOverridePath;
                    cachedFeetOverride = LatestAnimator.Find(feetBoneOverridePath);
                }

                if (cachedFeetOverride == ankle) return null;
                if (cachedFeetOverride && !cachedFeetOverride.IsChildOf(ankle)) return null;

                return cachedFeetOverride;
            }

            Animator animator = ankle.GetComponentInParent<Animator>();

            if (animator != null && animator.isHuman)
            {
                if (animator.GetBoneTransform(HumanBodyBones.LeftFoot) == ankle) return animator.GetBoneTransform(HumanBodyBones.LeftToes);
                if (animator.GetBoneTransform(HumanBodyBones.RightFoot) == ankle) return animator.GetBoneTransform(HumanBodyBones.RightToes);
            }

            for (int i = 0; i < ankle.childCount; i++)
            {
                Transform child = ankle.GetChild(i);

                if (child.name.IndexOf("toe", System.StringComparison.OrdinalIgnoreCase) >= 0) return child;
            }

            if (ankle.childCount == 1) return ankle.GetChild(0);

            return null;
        }


        public float GetIKBlending(ADClipSettings_IK.IKSet ik, float progr, float boneBlend)
        {
            return AnimationBlend * ik.Blend * ik.BlendEvaluation.EvaluateWithTimeOffset(progr) * boneBlend;
        }

        public void UpdateIKInTPose()
        {
            if (ikCCDOk) IKCCDProcessor.Init(LatestAnimator.transform);

        }

        public void UpdateIKParams(ADClipSettings_IK.IKSet ik, float blend)
        {
            if (ik.Enabled == false) return;
            if (ikError) return;

            if (ik.IKType == ADClipSettings_IK.IKSet.EIKType.ArmIK)
            {
                if (IKArmProcessor == null || IKArmProcessor.UpperarmTransform == null  ) { ikError = true; return; }
                IKArmProcessor.IKWeight = blend;
                IKArmProcessor.IKPositionWeight = 1f;
                IKArmProcessor.HandRotationWeight = ik.IKRotationBlend;
                IKArmProcessor.UpperarmRotationOffset = Quaternion.Euler(ik.ThighOffset);
                IKArmProcessor.IKTargetPosition = Bones[3].pos;
                IKArmProcessor.IKTargetRotation = Bones[3].rot;
                IKArmProcessor.ManualHintPositionWeight = 1f;
                IKArmProcessor.ShoulderBlend = ik.ShoulderBlend;
                IKArmProcessor.AutoHintMode = AD_ArmIK.FIK_HintMode.Default;
            }
            else if (ik.IKType == ADClipSettings_IK.IKSet.EIKType.FootIK)
            {
                if (IKLegProcessor == null || IKLegProcessor.Bones == null || IKLegProcessor.Bones.Length == 0) { ikError = true; return; }

                // Publish the current feet availability before modules can evaluate or limit IK targets
                ik.FeetIKAvailable = ik.UseFeet && feetStretchProcessor != null;
                if (ik.FeetIKAvailable) ik.FeetIKAvailable = feetStretchProcessor.FeetIKBone.transform != null;

                IKLegProcessor.IKWeight = blend;
                IKLegProcessor.IKTargetPosition = Bones[2].pos;
                IKLegProcessor.PositionWeight = 1f;
                IKLegProcessor.IKTargetRotation = Bones[2].rot;
                IKLegProcessor.StartBoneRotationOffset = Quaternion.Euler(ik.ThighOffset);

                IKLegProcessor.RotationWeight = ik.IKRotationBlend;
                IKLegProcessor.AutoHintMode = AD_TwoBoneIK.FIK_HintMode.Default;
            }
            else if (ik.IKType == ADClipSettings_IK.IKSet.EIKType.ChainIK)
            {
                if (IKCCDProcessor == null || IKCCDProcessor.StartBone == null) { ikError = true; return; }
                IKCCDProcessor.IKWeight = blend;
                IKCCDProcessor.ContinousSolving = false;
                IKCCDProcessor.ReactionQuality = 32;
                IKCCDProcessor.IKTargetPosition = Bones[Bones.Count - 1].pos + LatestAnimator.transform.forward * IKCCDProcessor.ActiveLength * 0.05f;
                IKCCDProcessor.AutoWeightBones();
                IKCCDProcessor.AutoLimitAngle();
            }

        }

        public void IKCapture(ADClipSettings_IK.IKSet ik)
        {
            if (ik.Enabled == false) { return; }

            if (ikError) { return; }

            if (ik.IKType == ADClipSettings_IK.IKSet.EIKType.ArmIK)
            {
                if (IKArmProcessor != null) IKArmProcessor.CaptureKeyframeAnimation();
            }
            else if (ik.IKType == ADClipSettings_IK.IKSet.EIKType.FootIK)
            {
                if (IKLegProcessor != null) IKLegProcessor.RefreshAnimatorCoords();
            }

        }

        public void IKUpdateSimulation(ADClipSettings_IK.IKSet ik, float dt, float progr, float boneBlend)
        {
            if (IKLegProcessor != null)
            {
                IKLegProcessor.HintSwivelOffset = 0f;
                IKLegProcessor.HintRotationOffset = Quaternion.identity;
                IKLegProcessor.HintHeadingBlend = 0f;
            }

            if (ik.Enabled == false) { return; }

            if (ikError) { return; }

            float blend = GetIKBlending(ik, progr, boneBlend);

            if (blend <= 0f) return;

            UpdateIKParams(ik, blend);
        }


        public void IKLateUpdateSimulation(ADClipSettings_IK.IKSet ik, float dt, float progr, float boneBlend, ADClipSettings_Main main) => IKLateUpdateSimulation(ik, dt, progr, boneBlend, main, null, 0f);

        internal void IKLateUpdateSimulation(ADClipSettings_IK.IKSet ik, float dt, float progr, float boneBlend, ADClipSettings_Main main, ADClipSettings_CustomModules modules, float frame)
        {
            _LatestIKRot = Quaternion.identity;

            if (ik.Enabled == false) return;
            if (ikError) return;

            float blend = GetIKBlending(ik, progr, boneBlend);
            if (blend <= 0f) return;

            if (ik.IKType == ADClipSettings_IK.IKSet.EIKType.ArmIK)
            {
                _LatestIKPos = ik.GetTargetIKPosition(IKArmProcessor.IKTargetPosition, LatestAnimator.transform, progr, IKArmProcessor, null);
                _LatestIKPos = Vector3.LerpUnclamped(IKArmProcessor.IKTargetPosition, _LatestIKPos, blend);

                _LatestHintPos = ik.GetHintPosition(IKArmProcessor.GetHintDefaultPosition(), LatestAnimator.transform, progr);

                bool moduleHint = ApplyModuleIKHint(modules, frame, progr);

                _LatestIKRot = ik.GetTargetIKRotation(IKArmProcessor.IKTargetRotation, LatestAnimator.transform, progr);
                _LatestIKRot = Quaternion.SlerpUnclamped(IKArmProcessor.IKTargetRotation, _LatestIKRot, blend);

                if (ik.IKHintOffset == Vector3.zero && !moduleHint)
                {
                    if (ik.AutoHintMode == ADClipSettings_IK.IKSet.EIKAutoHintMode.FollowHipsRotation) IKArmProcessor.AutoHintMode = AD_ArmIK.FIK_HintMode.OnGoal;
                    else IKArmProcessor.AutoHintMode = AD_ArmIK.FIK_HintMode.Default;
                }
                else
                {
                    IKArmProcessor.AutoHintMode = AD_ArmIK.FIK_HintMode.Default;
                }

                // Limit reach after the shoulder has moved the upper arm origin
                IKArmProcessor.MaxStretching = ik.MaxLegStretch * ik.MaxLegStretchEvaluation.EvaluateWithTimeOffset(progr);

                if (IKArmProcessor.MaxStretching >= 1.1f) IKArmProcessor.MaxStretching = 1.2f;

                ApplyModuleIKTarget(modules, frame, progr, EADIKTargetChannels.Both);

                IKArmProcessor.IKTargetPosition = _LatestIKPos;
                IKArmProcessor.IKTargetRotation = _LatestIKRot;
                IKArmProcessor.IKManualHintPosition = _LatestHintPos;
                IKArmProcessor.Update();
            }
            else if (ik.IKType == ADClipSettings_IK.IKSet.EIKType.FootIK)
            {
                ik.FeetIKAvailable = ik.UseFeet && feetStretchProcessor != null;

                if (ik.FeetIKAvailable) ik.FeetIKAvailable = feetStretchProcessor.FeetIKBone.transform != null;

                if (ik.IsLegGroundingMode)
                {
                    IKLegProcessor.PositionWeight = 1f;
                    IKLegProcessor.RotationWeight = 1f;

                    Vector3 p = IKLegProcessor.IKTargetPosition; Quaternion q = IKLegProcessor.IKTargetRotation;
                    ik.ComputeFootIKGrounding(ref p, ref q, LatestAnimator.transform, progr, IKLegProcessor, main);
                    _LatestIKPos = p; _LatestIKRot = q;
                }
                else
                {
                    _LatestIKPos = ik.GetTargetIKPosition(IKLegProcessor.IKTargetPosition, LatestAnimator.transform, progr, null, IKLegProcessor);
                    _LatestIKPos = Vector3.LerpUnclamped(IKLegProcessor.IKTargetPosition, _LatestIKPos, blend);

                    _LatestIKRot = ik.GetTargetIKRotation(IKLegProcessor.IKTargetRotation, LatestAnimator.transform, progr);
                    _LatestIKRot = Quaternion.SlerpUnclamped(IKLegProcessor.IKTargetRotation, _LatestIKRot, blend);
                }


                _LatestHintPos = ik.GetHintPosition(IKLegProcessor.GetHintDefaultPosition(), LatestAnimator.transform, progr);

                bool moduleHint = ApplyModuleIKHint(modules, frame, progr);

                if (ik.IKHintOffset != Vector3.zero || moduleHint)
                {
                    IKLegProcessor.IKManualHintPosition = _LatestHintPos;
                    IKLegProcessor.ManualHintPositionWeight = 1f;
                }
                else
                {
                    if (ik.AutoHintMode == ADClipSettings_IK.IKSet.EIKAutoHintMode.FollowHipsRotation) IKLegProcessor.AutoHintMode = AD_TwoBoneIK.FIK_HintMode.OnGoal;
                    else IKLegProcessor.AutoHintMode = AD_TwoBoneIK.FIK_HintMode.Default;
                    IKLegProcessor.ManualHintPositionWeight = 0f;
                }

                ApplyModuleIKTarget(modules, frame, progr, EADIKTargetChannels.Both);

                float footRotationWeight = IKLegProcessor.RotationWeight;
                Quaternion feetLocalRotation = Quaternion.identity;
                Quaternion adjustedFeetLocalRotation = Quaternion.identity;
                Transform feet = null;

                if (ik.FeetIKAvailable)
                {
                    feet = feetStretchProcessor.FeetIKBone.transform;
                    feetLocalRotation = feet.localRotation;
                    feetStretchProcessor.IKTargetPosition = _LatestIKPos;
                    feetStretchProcessor.IKTargetRotation = _LatestIKRot;

                    // Blend the resulting rotation once in the solver, rather than attenuating heel lift twice
                    feetStretchProcessor.FeetStretchWeight = footRotationWeight > 0f ? 1f : 0f;
                    feetStretchProcessor.FeetStretchFadeOut = 0f;

                    float feetMaxStretch = ik.MaxLegStretch * ik.MaxLegStretchEvaluation.EvaluateWithTimeOffset(progr);

                    feetStretchProcessor.ApplyMaxStretchingPreprocessing(feetMaxStretch, 3f, useExactStretchLimit: true);
                    IKLegProcessor.RotationWeight = footRotationWeight * feetStretchProcessor.StretchRotationWeight;

                    _LatestIKPos = feetStretchProcessor.IKTargetPosition;
                    _LatestIKRot = feetStretchProcessor.IKTargetRotation;

                    adjustedFeetLocalRotation = feet.localRotation;
                    feet.localRotation = feetLocalRotation;
                }

                IKLegProcessor.IKTargetPosition = _LatestIKPos;
                IKLegProcessor.IKTargetRotation = _LatestIKRot;
                IKLegProcessor.Update();

                if (feet != null) feet.localRotation = Quaternion.Slerp(feetLocalRotation, adjustedFeetLocalRotation, IKLegProcessor.IKWeight * IKLegProcessor.RotationWeight);

                IKLegProcessor.RotationWeight = footRotationWeight;

            }
            else if (ik.IKType == ADClipSettings_IK.IKSet.EIKType.ChainIK)
            {
                _LatestIKPos = ik.GetTargetIKPosition(IKCCDProcessor.IKTargetPosition, LatestAnimator.transform, progr, null, null);

                _LatestIKRot = ik.GetTargetIKRotation(IKCCDProcessor.IKTargetRotation, LatestAnimator.transform, progr);

                ApplyModuleIKTarget(modules, frame, progr, EADIKTargetChannels.Position);

                IKCCDProcessor.Smoothing = ik.ChainSmoothing;

                IKCCDProcessor.IKTargetPosition = _LatestIKPos;
                IKCCDProcessor.IKTargetRotation = _LatestIKRot;
                IKCCDProcessor.SolveAnimationPose();

                // CCD solves the position only, so orient the tip after its parents have been solved
                if (modules != null)
                {
                    Transform tip = IKCCDProcessor.EndBone.transform;
                    Quaternion solvedRotation = tip.rotation;
                    Pose target = new Pose(_LatestIKPos, solvedRotation);

                    modules.ApplyIKTargetModules(this, frame, progr, EADIKTargetChannels.Rotation, ref target, blend);

                    if (!target.rotation.Equals(solvedRotation))
                    {
                        tip.rotation = target.rotation;
                        _LatestIKRot = target.rotation;
                    }
                }

                IKCCDProcessor.RememberAppliedPose();
            }
        }

        /// <summary> Apply module hint offsets without changing automatic hint behavior when no offset is active </summary>
        bool ApplyModuleIKHint(ADClipSettings_CustomModules modules, float frame, float progress)
        {
            if (modules == null) return false;

            Pose hint = new Pose(_LatestHintPos, Quaternion.identity);
            modules.ApplyIKTargetModules(this, frame, progress, EADIKTargetChannels.Hint, ref hint);
            bool changed = (hint.position - _LatestHintPos).sqrMagnitude > 0.0000000001f;
            _LatestHintPos = hint.position;

            return changed;
        }

        void ApplyModuleIKTarget(ADClipSettings_CustomModules modules, float frame, float progress, EADIKTargetChannels channels)
        {
            if (modules == null) return;

            Pose target = new Pose(_LatestIKPos, _LatestIKRot);
            modules.ApplyIKTargetModules(this, frame, progress, channels, ref target);

            _LatestIKPos = target.position;
            _LatestIKRot = target.rotation;
        }

        public Vector3 _LatestIKPos { get; private set; } = Vector3.zero;
        public Quaternion _LatestIKRot { get; private set; } = Quaternion.identity;
        public Vector3 _LatestHintPos { get; private set; } = Vector3.zero;

    }
}