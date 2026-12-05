using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;
using CustomModuleSet = FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules.CustomModuleSet;
using EOrder = FimpossibleC.AnimationDesigner.ADClipSettings_Modificators.ModificatorSet.EOrder;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_CopyMotion : ADCustomModuleBase
    {
        public enum CopyMode { MatchTransform, MaintainOffset, MotionDelta }

        public override string ModuleTitleName => "Animation Helper/Copy Motion";
        public override bool SupportBlending => true;

        private CustomModuleSet SelectorSet;
        private string SelectorID;

        protected virtual ADVariable V(CustomModuleSet set, string id, object initial) => GetVariable(id, set, initial);
        ADVariable Curve(CustomModuleSet set, string id)
        {
            ADVariable variable = GetVariable(id, set);

            if (variable != null) return variable;

            return V(set, id, AnimationCurve.Linear(0f, 1f, 1f, 1f));
        }

        EOrder Order(CustomModuleSet set) => (EOrder)V(set, "Update Order", (int)EOrder.Last_Override).GetIntValue();
        public override EExecutionPriority GetExecutionPriority(CustomModuleSet set) => (EExecutionPriority)V(set, "Execution Priority", (int)EExecutionPriority.Default).GetIntValue();

        internal virtual Transform ResolveBone(CustomModuleSet set, string id, Transform root)
        {
            if (root == null) return null;

            string path = V(set, id, "").GetStringValue();

            if (string.IsNullOrEmpty(path)) return null;
            if (path == ".") return root;

            return root.Find(path);
        }

        Quaternion ReadReferenceRotation(CustomModuleSet set, string id)
        {
            Vector4 value = V(set, id, new Vector4(0f, 0f, 0f, 1f)).GetVector4Value();

            return new Quaternion(value.x, value.y, value.z, value.w).normalized;
        }

        void StoreReference(CustomModuleSet set, string id, Transform bone, Transform frame)
        {
            V(set, id + "Position", Vector3.zero).SetValue(ADMotionUtilities.ReadPosition(bone, frame));
            Quaternion rotation = ADMotionUtilities.ReadRotation(bone, frame);

            V(set, id + "Rotation", new Vector4(0f, 0f, 0f, 1f)).SetValue(new Vector4(rotation.x, rotation.y, rotation.z, rotation.w));
        }

        internal virtual bool CaptureReference(CustomModuleSet set, AnimationDesignerSave save, bool useTPose)
        {
            Transform target = ResolveBone(set, "Target", save.LatestAnimator);
            Transform source = ResolveBone(set, "Source", save.LatestAnimator);

            if (target == null) return false;
            if (source == null) return false;
            if (source == target) return false;
            if (source.IsChildOf(target)) return false;

            ADMotionSpace space = (ADMotionSpace)V(set, "Space", (int)ADMotionSpace.Character).GetIntValue();
            Transform custom = ResolveBone(set, "Space Bone", save.LatestAnimator);

            if (!ADMotionUtilities.TryGetFrame(space, target, save.LatestAnimator, custom, out Transform targetFrame)) return false;
            if (!ADMotionUtilities.TryGetFrame(space, source, save.LatestAnimator, custom, out Transform sourceFrame)) return false;

            System.Action capture = () =>
            {
                StoreReference(set, "TargetReference", target, targetFrame);
                StoreReference(set, "SourceReference", source, sourceFrame);

                V(set, "Reference Captured", false).SetValue(true);
            };

            if (useTPose) return ADMotionUtilities.WithTPose(save, capture);

            capture();

            return true;
        }

        internal virtual void ApplyCopy(CustomModuleSet set, AnimationDesignerSave save, float progress)
        {
            if (save == null) return;

            Transform target = ResolveBone(set, "Target", save.LatestAnimator);
            Transform source = ResolveBone(set, "Source", save.LatestAnimator);

            if (target == null) return;
            if (source == null) return;
            if (source == target) return;
            if (source.IsChildOf(target)) return;

            CopyMode mode = (CopyMode)V(set, "Mode", (int)CopyMode.MaintainOffset).GetIntValue();
            ADMotionChannels channels = (ADMotionChannels)V(set, "Channels", (int)ADMotionChannels.Rotation).GetIntValue();
            bool twistOnly = channels != ADMotionChannels.Position && V(set, "Twist Only", false).GetBoolValue();

            if ((mode != CopyMode.MatchTransform || twistOnly) && !V(set, "Reference Captured", false).GetBoolValue()) return;

            ADMotionSpace space = (ADMotionSpace)V(set, "Space", (int)ADMotionSpace.Character).GetIntValue();
            Transform custom = ResolveBone(set, "Space Bone", save.LatestAnimator);

            if (!ADMotionUtilities.TryGetFrame(space, target, save.LatestAnimator, custom, out Transform targetFrame)) return;
            if (!ADMotionUtilities.TryGetFrame(space, source, save.LatestAnimator, custom, out Transform sourceFrame)) return;

            float blend = GetEvaluatedBlend(set, progress);
            Vector3 currentPosition = ADMotionUtilities.ReadPosition(target, targetFrame);
            Quaternion currentRotation = ADMotionUtilities.ReadRotation(target, targetFrame);
            Vector3 sourcePosition = ADMotionUtilities.ReadPosition(source, sourceFrame);
            Quaternion sourceRotation = ADMotionUtilities.ReadRotation(source, sourceFrame);
            Vector3 sourceReferencePosition = V(set, "SourceReferencePosition", Vector3.zero).GetVector3Value();
            Quaternion sourceReferenceRotation = ReadReferenceRotation(set, "SourceReferenceRotation");

            if (twistOnly)
            {
                ADMotionAxis axis = (ADMotionAxis)V(set, "Twist Axis", (int)ADMotionAxis.Y).GetIntValue();
                Quaternion delta = Quaternion.Inverse(sourceReferenceRotation) * sourceRotation;

                sourceRotation = sourceReferenceRotation * ADMotionUtilities.Twist(delta, ADMotionUtilities.Axis(axis));
            }

            Vector3 desiredPosition = sourcePosition;
            Quaternion desiredRotation = sourceRotation;

            if (mode == CopyMode.MaintainOffset)
            {
                Quaternion delta = sourceRotation * Quaternion.Inverse(sourceReferenceRotation);
                Vector3 targetReferencePosition = V(set, "TargetReferencePosition", Vector3.zero).GetVector3Value();
                Quaternion targetReferenceRotation = ReadReferenceRotation(set, "TargetReferenceRotation");

                desiredPosition = sourcePosition + delta * (targetReferencePosition - sourceReferencePosition);
                desiredRotation = delta * targetReferenceRotation;
            }
            else if (mode == CopyMode.MotionDelta)
            {
                desiredPosition = currentPosition + sourcePosition - sourceReferencePosition;
                desiredRotation = currentRotation * (Quaternion.Inverse(sourceReferenceRotation) * sourceRotation);
            }

            desiredPosition += V(set, "Position Offset", Vector3.zero).GetVector3Value();
            desiredRotation *= Quaternion.Euler(V(set, "Rotation Offset", Vector3.zero).GetVector3Value());
            ADMotionAxes axes = (ADMotionAxes)V(set, "Position Axes", (int)ADMotionAxes.All).GetIntValue();
            desiredPosition = ADMotionUtilities.MaskPosition(currentPosition, desiredPosition, axes);

            float positionWeight = blend * V(set, "Position Blend", 1f).Float;
            positionWeight *= Curve(set, "Position Curve").GetCurve().EvaluateWithTimeOffset(progress);
            float rotationWeight = blend * V(set, "Rotation Blend", 1f).Float;
            rotationWeight *= Curve(set, "Rotation Curve").GetCurve().EvaluateWithTimeOffset(progress);
            Vector3 before = target.position;

            if (channels != ADMotionChannels.Rotation && positionWeight != 0f)
                target.position = ADMotionUtilities.WorldPosition(Vector3.LerpUnclamped(currentPosition, desiredPosition, positionWeight), targetFrame);

            if (channels != ADMotionChannels.Position && rotationWeight != 0f)
                target.rotation = ADMotionUtilities.WorldRotation(Quaternion.SlerpUnclamped(currentRotation, desiredRotation, rotationWeight), targetFrame);

            if (Order(set) == EOrder.BeforeEverything && target == save.SkelRootBone) save.PreviewRootModsOffset += target.position - before;
        }

        public override void OnBeforeIKUpdate(float progress, float dt, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnBeforeIKUpdate(progress, dt, save, main, modules, set);

            if (Order(set) == EOrder.BeforeEverything) ApplyCopy(set, save, progress);
        }

        public override void OnInheritElasticnessUpdate(float progress, float dt, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnInheritElasticnessUpdate(progress, dt, save, main, modules, set);

            if (Order(set) == EOrder.InheritElasticity) ApplyCopy(set, save, progress);
        }

        public override void OnInfluenceIKUpdate(float progress, float dt, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnInfluenceIKUpdate(progress, dt, save, main, modules, set);

            if (Order(set) == EOrder.AffectIK) ApplyCopy(set, save, progress);
        }

        public override void OnLastUpdate(float progress, float dt, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnLastUpdate(progress, dt, save, main, modules, set);

            if (Order(set) == EOrder.Last_Override) ApplyCopy(set, save, progress);
        }

        protected virtual Transform DrawBone(CustomModuleSet set, AnimationDesignerSave save, string id)
        {
            Transform previous = ResolveBone(set, id, save.LatestAnimator);
            Transform selected = previous;

            if (SelectorSet == set && SelectorID == id && ADSearchable.IsSetted)
            {
                selected = ADSearchable.Get<Transform>();
                SelectorID = null;
            }

            EditorGUILayout.BeginHorizontal();
            selected = (Transform)EditorGUILayout.ObjectField(id == "Source" ? "Source:" : id == "Target" ? "Target:" : "Space Bone:", selected, typeof(Transform), true);

            if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(18)))
            {
                SelectorSet = set;
                SelectorID = id;
                Rect rect = AnimationDesignerWindow.GetMenuDropdownRect();

                if (save.LatestAnimator.IsHuman())
                {
                    AnimationDesignerWindow.ShowHumanoidBonesSelector("Choose Character Bone", save.LatestAnimator.GetAnimator(), rect, save.GetNonHumanoidBonesList, true, true, true);
                }
                else
                {
                    AnimationDesignerWindow.ShowBonesSelector("Choose Character Bone", save.GetAllArmatureBonesList, rect, true);
                }
            }

            EditorGUILayout.EndHorizontal();

            if (selected != previous)
            {
                if (selected == null || selected.IsChildOf(save.LatestAnimator))
                {
                    V(set, id, "").SetValue(selected == null ? "" : selected == save.LatestAnimator ? "." : AnimationUtility.CalculateTransformPath(selected, save.LatestAnimator));
                    V(set, "Reference Captured", false).SetValue(false);

                    GUI.changed = true;
                }
                else
                {
                    EditorGUILayout.HelpBox("Choose a transform belonging to the current character.", MessageType.Warning);
                }
            }

            if (previous == null && !string.IsNullOrEmpty(V(set, id, "").GetStringValue()))
            {
                EditorGUILayout.HelpBox("Missing bone: " + V(set, id, "").GetStringValue(), MessageType.Warning);

                if (GUILayout.Button("Clear Missing " + id))
                {
                    V(set, id, "").SetValue("");
                    V(set, "Reference Captured", false).SetValue(false);

                    GUI.changed = true;
                }
            }

            return ResolveBone(set, id, save.LatestAnimator);
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            if (save == null) return;
            if (save.LatestAnimator == null) return;

            if (OwnerWindow && OwnerWindow.CanStartUndoCheck()) Undo.RecordObject(save, "Edit Copy Motion");
            EditorGUI.BeginChangeCheck();
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 135f;

            Transform target = DrawBone(set, save, "Target");
            Transform source = DrawBone(set, save, "Source");
            ADMotionSpace space = (ADMotionSpace)V(set, "Space", (int)ADMotionSpace.Character).GetIntValue();
            ADMotionSpace newSpace = (ADMotionSpace)EditorGUILayout.EnumPopup("Space:", space);

            if (space != newSpace)
            {
                V(set, "Space", 0).SetValue((int)newSpace);
                V(set, "Reference Captured", false).SetValue(false);
            }

            Transform custom = newSpace == ADMotionSpace.Custom ? DrawBone(set, save, "Space Bone") : null;
            CopyMode mode = (CopyMode)EditorGUILayout.EnumPopup("Mode:", (CopyMode)V(set, "Mode", (int)CopyMode.MaintainOffset).GetIntValue());
            V(set, "Mode", 0).SetValue((int)mode);
            ADMotionChannels channels = (ADMotionChannels)EditorGUILayout.EnumPopup("Channels:", (ADMotionChannels)V(set, "Channels", (int)ADMotionChannels.Rotation).GetIntValue());
            V(set, "Channels", 0).SetValue((int)channels);

            EditorGUILayout.HelpBox(mode == CopyMode.MatchTransform ? "Match the source transform in the selected space." : mode == CopyMode.MaintainOffset ? "Follow the source while preserving the captured position and rotation offset." : "Add the source's motion since the captured pose to the target animation.", MessageType.None);

            if (channels != ADMotionChannels.Rotation)
            {
                V(set, "Position Axes", (int)ADMotionAxes.All).SetValue((int)(ADMotionAxes)EditorGUILayout.EnumFlagsField("Position Axes:", (ADMotionAxes)V(set, "Position Axes", (int)ADMotionAxes.All).GetIntValue()));
                V(set, "Position Offset", Vector3.zero).SetValue(ADFields.Vector3Field("Position Offset:", V(set, "Position Offset", Vector3.zero).GetVector3Value()));
                V(set, "Position Blend", 1f).Float = ADFields.Slider("Position Blend:", V(set, "Position Blend", 1f).Float, 0f, 1f);
                AnimationCurve positionCurve = Curve(set, "Position Curve").GetCurve();

                ADCurveField.Draw(ref positionCurve, set, "PositionCurve", "Position Curve:");
                Curve(set, "Position Curve").SetValue(positionCurve);
            }

            if (channels != ADMotionChannels.Position)
            {
                V(set, "Rotation Offset", Vector3.zero).SetValue(ADFields.Vector3Field("Rotation Offset:", V(set, "Rotation Offset", Vector3.zero).GetVector3Value()));
                V(set, "Rotation Blend", 1f).Float = ADFields.Slider("Rotation Blend:", V(set, "Rotation Blend", 1f).Float, 0f, 1f);
                AnimationCurve rotationCurve = Curve(set, "Rotation Curve").GetCurve();

                ADCurveField.Draw(ref rotationCurve, set, "RotationCurve", "Rotation Curve:");
                Curve(set, "Rotation Curve").SetValue(rotationCurve);
                V(set, "Twist Only", false).SetValue(EditorGUILayout.Toggle("Twist Only:", V(set, "Twist Only", false).GetBoolValue()));

                if (V(set, "Twist Only", false).GetBoolValue())
                    V(set, "Twist Axis", (int)ADMotionAxis.Y).SetValue((int)(ADMotionAxis)EditorGUILayout.EnumPopup("Twist Axis:", (ADMotionAxis)V(set, "Twist Axis", (int)ADMotionAxis.Y).GetIntValue()));
            }

            GUILayout.Space(5);
            bool valid = target != null && source != null && target != source;

            if (valid && source.IsChildOf(target)) valid = false;
            if (valid && !ADMotionUtilities.TryGetFrame(newSpace, target, save.LatestAnimator, custom, out Transform targetFrame)) valid = false;
            if (valid && !ADMotionUtilities.TryGetFrame(newSpace, source, save.LatestAnimator, custom, out Transform sourceFrame)) valid = false;

            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && valid;
            EditorGUILayout.BeginHorizontal();
            bool captureCurrent = GUILayout.Button("Capture Current Pose");
            GUI.enabled = previousEnabled && valid && save.TPose != null && save.TPose.BonesCoords.Count > 0;
            bool captureTPose = GUILayout.Button("Use T-Pose");
            EditorGUILayout.EndHorizontal();
            GUI.enabled = previousEnabled;

            if (captureCurrent || captureTPose)
            {
                if (CaptureReference(set, save, captureTPose)) GUI.changed = true;
            }

            if (!valid)
            {
                EditorGUILayout.HelpBox("Choose different source and target bones. The source cannot be a descendant of the target, and the reference space cannot depend on either bone.", MessageType.Info);
            }
            else if ((mode != CopyMode.MatchTransform || (channels != ADMotionChannels.Position && V(set, "Twist Only", false).GetBoolValue())) && !V(set, "Reference Captured", false).GetBoolValue())
            {
                EditorGUILayout.HelpBox("Capture a reference pose to enable this mode.", MessageType.Info);
            }

            V(set, "Update Order", (int)EOrder.Last_Override).SetValue((int)(EOrder)EditorGUILayout.EnumPopup("Update Order:", Order(set)));
            V(set, "Execution Priority", (int)EExecutionPriority.Default).SetValue((int)(EExecutionPriority)EditorGUILayout.EnumPopup("Execution Priority:", GetExecutionPriority(set)));
            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (EditorGUI.EndChangeCheck()) EditorUtility.SetDirty(save);
        }
    }

}
