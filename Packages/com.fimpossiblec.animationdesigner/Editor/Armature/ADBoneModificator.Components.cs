using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{

#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class ADClipSettings_Modificators
    {

        #region Triggering Stacks

        internal void CheckInitialization(AnimationDesignerSave save, bool reInitialize, ADClipSettings_Main main)
        {
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                BonesModificators[i].CheckInitialization(save, reInitialize);
                BonesModificators[i].RefreshMod(save, main);
            }
        }


        internal void RefreshTransformReferences(AnimationDesignerSave save)
        {
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                BonesModificators[i].RefreshTransformReference(save, true);
            }
        }


        internal void ResetStates()
        {
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                if (BonesModificators[i].T == null) Debug.Log("[Animation Designer] Bone Modificator '" + BonesModificators[i].ModName + "' contains null bone! Please check it and assing bone again.");
                BonesModificators[i].ModificatorReset();
            }
        }

        internal void PreLateUpdateModificators(float dt)
        {
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                var b = BonesModificators[i];
                if (b.Enabled == false) continue;
                BonesModificators[i].ModificatorPreLateUpdate(dt);
            }
        }

        internal void BeforeLateUpdateModificators(float dt, float progr, AnimationDesignerSave save, ADClipSettings_Main _anim_MainSet)
        {
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                var b = BonesModificators[i];
                if (b.Enabled == false) continue;
                if (b.UpdateOrder != ModificatorSet.EOrder.BeforeEverything) continue;
                BonesModificators[i].ModificatorLateUpdateSimulation(dt, progr, this, save, _anim_MainSet);
            }
        }


        internal void PreElasticnessLateUpdateModificators(float dt, float progr, AnimationDesignerSave save, ADClipSettings_Main _anim_MainSet)
        {
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                var b = BonesModificators[i];
                if (b.Enabled == false) continue;

                //BonesModificators[i].ModificatorPreLateUpdate(dt);

                if (b.UpdateOrder != ModificatorSet.EOrder.InheritElasticity) continue;
                BonesModificators[i].ModificatorLateUpdateSimulation(dt, progr, this, save, _anim_MainSet);
            }
        }


        internal void LateUpdateModificators(float dt, float progr, AnimationDesignerSave save, ADClipSettings_Main _anim_MainSet)
        {

            for (int i = 0; i < BonesModificators.Count; i++)
            {
                var b = BonesModificators[i];
                if (b.Enabled == false) continue;
                if (b.UpdateOrder != ModificatorSet.EOrder.AffectIK) continue;
                BonesModificators[i].ModificatorLateUpdateSimulation(dt, progr, this, save, _anim_MainSet);
            }
        }

        internal void LastLateUpdateModificators(float dt, float progr, AnimationDesignerSave save, ADClipSettings_Main _anim_MainSet)
        {
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                var b = BonesModificators[i];
                if (b.Enabled == false) continue;
                if (b.UpdateOrder != ModificatorSet.EOrder.Last_Override) continue;
                BonesModificators[i].ModificatorLateUpdateSimulation(dt, progr, this, save, _anim_MainSet);
            }
        }


        #endregion


#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
        public partial class ModificatorSet
        {
            public ADMuscleQuaternion RotationMuscle { get; private set; }
            public ADUniRotateBone RotationBone { get; private set; }

            internal void CheckInitialization(AnimationDesignerSave s, bool reInitialize)
            {
                RefreshTransformReference(s);
                //throw new NotImplementedException();

                if (T == null) return;

                if (RotationMuscle == null || RotationMuscle.IsCorrect == false || reInitialize)
                {
                    s.RestoreTPose();
                    RotationMuscle = new ADMuscleQuaternion();
                    RotationMuscle.Initialize(T.rotation);
                }

                if (s.Armature != null)
                    if (s.Armature.RootBoneReference != null)
                        if (RotationBone == null || reInitialize)
                        {
                            s.RestoreTPose();
                            RotationBone = new ADUniRotateBone(T, s.LatestAnimator.transform);
                        }
            }


            public void RefreshTransformReference(AnimationDesignerSave save, bool force = false)
            {
                if (T == null || force)
                {
                    Transform target = string.IsNullOrEmpty(BoneName) ? null : save.GetBoneByName(BoneName);

                    if (target != T)
                    {
                        RotationMuscle = null;
                        RotationBone = null;
                    }

                    Transform = target;
                }

                RefreshMotionReferences(save, force);

                if (RotationChildOverride != null)
                {
                    if (force) RotationChildOverride.DampReferences();

                    RotationChildOverride.InitializeReference(save);
                }
            }


            internal void ModificatorReset()
            {
                if (T == null) return;
                if (RotationMuscle != null) RotationMuscle.OverrideProceduralRotation(rot);
            }

            public float GetBlending(float progr, float boneBlend)
            {
                return Blend * BlendEvaluation.EvaluateWithTimeOffset(progr) * boneBlend;
            }

            internal void ModificatorPreLateUpdate(float dt)
            {

                if (Type == EModification.LookAtPosition)
                {
                    if (RotationBone != null)
                    {
                        //RotationBone.PreCalibrate();
                        RotationBone.RefreshCustomAxis(Vector3.up, Vector3.forward);
                    }
                }

            }


            internal void ModificatorLateUpdateSimulation(float dt, float animationProgress, ADClipSettings_Modificators set, AnimationDesignerSave save, ADClipSettings_Main main)
            {
                if (T == null) return;

                float blendC = GetBlending(animationProgress, 1f) * set.AllModificatorsBlend * main.ModsEvaluation.EvaluateWithTimeOffset(animationProgress);
                bool rotationModifier = Type == EModification.AdditiveRotation || Type == EModification.OverrideRotation;
                Transform child = rotationModifier ? RotationChild : null;
                Quaternion childRotation = child != null ? child.rotation : Quaternion.identity;
                Vector3 previousPosition = T.position;

                if (Type == EModification.AdditiveRotation)
                {
                    Vector3 anglesOff = RotationValue;
                    anglesOff *= blendC * RotationBlend * RotationEvaluate.EvaluateWithTimeOffset(animationProgress);

                    if (anglesOff != Vector3.zero)
                    {
                        if (FixedAxisRotation)
                        {
                            Quaternion characterRotation = save.LatestAnimator.rotation;

                            T.rotation = characterRotation * Quaternion.Euler(anglesOff) * Quaternion.Inverse(characterRotation) * T.rotation;
                        }
                        else
                        {
                            T.localRotation *= Quaternion.Euler(anglesOff);
                        }
                    }
                }
                else if (Type == EModification.AdditivePosition)
                {
                    Vector3 posOff = PositionValue;
                    posOff *= blendC * PositionBlend * PositionEvaluate.EvaluateWithTimeOffset(animationProgress);

                    if (PositionOffsetInWorldSpace) T.position += posOff;
                    else T.localPosition += posOff;
                }
                else if (Type == EModification.OverrideRotation)
                {
                    float blend = blendC * RotationBlend * RotationEvaluate.EvaluateWithTimeOffset(animationProgress);

                    if (blend != 0f)
                    {
                        if (FixedAxisRotation)
                        {
                            Quaternion targetRotation = save.LatestAnimator.rotation * Quaternion.Euler(RotationValue);

                            T.rotation = Quaternion.SlerpUnclamped(T.rotation, targetRotation, blend);
                        }
                        else
                        {
                            T.localRotation = Quaternion.SlerpUnclamped(T.localRotation, Quaternion.Euler(RotationValue), blend);
                        }
                    }
                }
                else if (Type == EModification.OverridePosition)
                {
                    float blend = blendC * PositionBlend * PositionEvaluate.EvaluateWithTimeOffset(animationProgress);

                    if (blend != 0f && PositionValue != Vector3.zero)
                    {
                        Vector3 current = save.LatestAnimator.InverseTransformPoint(T.position);
                        Vector3 target = current;

                        // Preserve the existing zero-component convention for unaffected axes
                        if (PositionValue.x != 0f) target.x = PositionValue.x;
                        if (PositionValue.y != 0f) target.y = PositionValue.y;
                        if (PositionValue.z != 0f) target.z = PositionValue.z;

                        T.position = save.LatestAnimator.TransformPoint(Vector3.LerpUnclamped(current, target, blend));
                    }
                }
                else if (Type == EModification.ElasticRotation)
                {
                    if (RotationMuscle == null) return;

                    RotationMuscle.Acceleration = RotationsRapidity * 10000f + RotationsBoost * 4000f;
                    RotationMuscle.AccelerationLimit = RotationsRapidity * 5000f + RotationsBoost * 1200f;

                    RotationMuscle.BrakePower = 1f - RotationsSwinginess;
                    RotationMuscle.Damping = RotationsDamping * 40f;

                    RotationMuscle.Update(dt, T.transform.rotation);

                    T.rotation = Quaternion.LerpUnclamped(T.rotation, RotationMuscle.ProceduralRotation, blendC);
                }
                else if (Type == EModification.LookAtPosition)
                {
                    if (RotationBone != null)
                    {
                        if (RotationBone.root)
                        {
                            Vector3 target = RotationBone.root.TransformPoint(PositionValue);

                            if (alignTo != null) if (AlignToBlend > 0f) target = Vector3.Lerp(target, alignTo.position, AlignToBlend);

                            Quaternion newRot;
                            Vector3 toTarget = target - RotationBone.transform.position;

                            if (toTarget.sqrMagnitude < 0.00000001f) return;

                            if (ModeSwitcher == 0)
                            {
                                Vector2 lookAngles = RotationBone.GetCustomLookAngles(toTarget, RotationBone);
                                newRot = RotationBone.RotateCustomAxis(lookAngles.x, lookAngles.y, RotationBone) * RotationBone.transform.rotation;
                            }
                            else 
                            {
                                Vector3 refRot = Quaternion.LookRotation(target - RotationBone.transform.position, Vector3.up).eulerAngles;
                                newRot = RotationBone.transform.parent.rotation * RotationBone.initialLocalRotation;
                                newRot *= Quaternion.AngleAxis(refRot.x, RotationBone.right);
                                newRot *= Quaternion.AngleAxis(refRot.y, RotationBone.up);
                                newRot *= Quaternion.AngleAxis(refRot.z, RotationBone.forward);
                            }

                            newRot = ADMotionUtilities.ApplyLookRoll(newRot, toTarget, RotationBone.up, RotationBone.root.TransformDirection(LookAtUp), LookAtRoll);

                            if (blendC == 1f) T.rotation = newRot;
                            else T.rotation = Quaternion.LerpUnclamped(T.rotation, newRot, blendC);
                        }
                    }
                }

                if (IsMotionModifier) ApplyMotionModifier(animationProgress, blendC, save);

                if (UpdateOrder == EOrder.BeforeEverything && T == save.SkelRootBone)
                {
                    if (Type == EModification.AdditivePosition || Type == EModification.OverridePosition || Type == EModification.MotionAmplitude || Type == EModification.PositionLimits)
                        save.PreviewRootModsOffset += T.position - previousPosition;
                }

                if (!rotationModifier) return;
                if (child == null) return;
                if (child == T) return;
                if (RotationEvaluate2 == null) return;
                if (RotationValue2 == Vector3.zero) return;

                float childBlend = blendC * RotationBlend * RotationEvaluate2.EvaluateWithTimeOffset(animationProgress);

                if (childBlend == 0f) return;

                if (ChildRotIndependent) child.rotation = childRotation;

                if (FixedAxisRotation)
                {
                    Quaternion characterRotation = save.LatestAnimator.rotation;

                    child.rotation = characterRotation * Quaternion.Euler(RotationValue2 * childBlend) * Quaternion.Inverse(characterRotation) * child.rotation;
                }
                else
                {
                    child.localRotation *= Quaternion.Euler(RotationValue2 * childBlend);
                }

            }

            internal void DrawGizmos(float boneFatness)
            {
                if (T == null) return;
                if (T.childCount == 0) return;

                Transform ch = T.GetChild(0);
                Vector3 toCh = ch.position - pos;

                float len = toCh.magnitude;
                Vector3 fatOff = Vector3.one * (len * 0.01f);
                Handles.CubeHandleCap(0, T.position, T.rotation, len * 0.05f, EventType.Repaint);
                ADHandles.DrawBoneHandle(T.position, ch.position, boneFatness, true);
                ADHandles.DrawBoneHandle(T.position + fatOff, ch.position + fatOff, boneFatness, true);
                ADHandles.DrawBoneHandle(T.position - fatOff, ch.position - fatOff, boneFatness, true);
                Handles.CubeHandleCap(0, ch.position, ch.rotation, len * 0.05f, EventType.Repaint);
            }

            internal void DampReferences()
            {
                Transform = null;
                RotationMuscle = null;
                RotationBone = null;

                if (RotationChildOverride != null) RotationChildOverride.DampReferences();
                if (MotionSettings != null && MotionSettings.SpaceReference != null) MotionSettings.SpaceReference.DampReferences();
            }
        }

        internal void DampReferences()
        {
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                BonesModificators[i].DampReferences();
            }
        }
    }

}
