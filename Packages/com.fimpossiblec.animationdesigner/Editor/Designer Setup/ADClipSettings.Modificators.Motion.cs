using FimpossibleC.AnimationDesignerInternal;
using System;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    [Serializable]
    public class ADModifierMotionSettings
    {
        public ADMotionSpace Space = ADMotionSpace.Local;
        public ADMotionChannels Channels = ADMotionChannels.Rotation;
        public Vector3 RotationAxisAmplitude = Vector3.one;
        public float ChildAmplitude;
        public AnimationCurve ChildAmplitudeCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f);
        public ADTransformMemory SpaceReference;

        public string ReferenceBoneName = "";
        public Vector3 ReferencePosition;
        public Quaternion ReferenceRotation = Quaternion.identity;

        public ADMotionAxes PositionAxes = ADMotionAxes.All;
        public Vector3 MinimumPosition = -Vector3.one;
        public Vector3 MaximumPosition = Vector3.one;

        public ADMotionAxis TwistAxis = ADMotionAxis.Y;
        public Vector2 TwistLimits = new Vector2(-180f, 180f);
        public float SwingLimit = 180f;
        public float Softness;

        public ADModifierMotionSettings Copy()
        {
            var copy = (ADModifierMotionSettings)MemberwiseClone();
            copy.ChildAmplitudeCurve = ChildAmplitudeCurve == null ? null : AnimationDesignerWindow.CopyCurve(ChildAmplitudeCurve);
            copy.SpaceReference = SpaceReference == null ? null : SpaceReference.Copy();

            if (copy.SpaceReference != null) copy.SpaceReference.DampReferences();

            return copy;
        }
    }

    public partial class ADClipSettings_Modificators
    {
        public partial class ModificatorSet
        {
            public ADModifierMotionSettings MotionSettings;

            bool IsMotionModifier => Type == EModification.MotionAmplitude || Type == EModification.RotationLimits || Type == EModification.PositionLimits;

            public bool CaptureMotionReference(AnimationDesignerSave save, bool useTPose = false)
            {
                if (T == null) return false;
                if (MotionSettings == null) MotionSettings = new ADModifierMotionSettings();

                Transform frame;

                if (!TryGetMotionFrame(save, out frame)) return false;

                Action capture = () =>
                {
                    MotionSettings.ReferencePosition = ADMotionUtilities.ReadPosition(T, frame);
                    MotionSettings.ReferenceRotation = ADMotionUtilities.ReadRotation(T, frame);
                    MotionSettings.ReferenceBoneName = BoneName;
                };

                if (useTPose) return ADMotionUtilities.WithTPose(save, capture);

                capture();

                return true;
            }

            bool TryGetMotionFrame(AnimationDesignerSave save, out Transform frame)
            {
                Transform custom = MotionSettings.SpaceReference == null ? null : MotionSettings.SpaceReference.Transform;

                return ADMotionUtilities.TryGetFrame(MotionSettings.Space, T, save.LatestAnimator, custom, out frame);
            }

            internal void RefreshMotionReferences(AnimationDesignerSave save, bool force = false)
            {
                if (MotionSettings == null) return;
                if (MotionSettings.SpaceReference == null) return;

                if (force) MotionSettings.SpaceReference.DampReferences();

                MotionSettings.SpaceReference.InitializeReference(save);
            }

            internal void ApplyMotionModifier(float progress, float blend, AnimationDesignerSave save)
            {
                if (MotionSettings == null) return;
                if (T == null) return;
                if (blend == 0f && Type != EModification.MotionAmplitude) return;

                var settings = MotionSettings;

                if (Type != EModification.PositionLimits && settings.ReferenceBoneName != BoneName) return;
                if (Type != EModification.PositionLimits && string.IsNullOrEmpty(settings.ReferenceBoneName)) return;
                if (!TryGetMotionFrame(save, out Transform frame)) return;

                Vector3 currentPosition = ADMotionUtilities.ReadPosition(T, frame);
                Quaternion currentRotation = ADMotionUtilities.ReadRotation(T, frame);
                Quaternion referenceWorldRotation = ADMotionUtilities.WorldRotation(settings.ReferenceRotation, frame);
                Vector3 targetPosition = currentPosition;
                Quaternion targetRotation = currentRotation;
                float positionWeight = blend * PositionEvaluate.EvaluateWithTimeOffset(progress);
                float rotationWeight = blend * RotationEvaluate.EvaluateWithTimeOffset(progress);

                if (Type == EModification.MotionAmplitude)
                {
                    if (settings.Channels != ADMotionChannels.Rotation)
                        targetPosition = settings.ReferencePosition + (currentPosition - settings.ReferencePosition) * PositionBlend;

                    if (settings.Channels != ADMotionChannels.Position)
                    {
                        Vector3 amplitude = Vector3.LerpUnclamped(Vector3.one, settings.RotationAxisAmplitude * RotationBlend, rotationWeight);
                        targetRotation = settings.ReferenceRotation * ADMotionUtilities.ScaleRotation(Quaternion.Inverse(settings.ReferenceRotation) * currentRotation, amplitude);
                        rotationWeight = 1f;
                    }
                }
                else if (Type == EModification.PositionLimits)
                {
                    for (int axis = 0; axis < 3; axis++)
                        targetPosition[axis] = ADMotionUtilities.Limit(currentPosition[axis], settings.MinimumPosition[axis], settings.MaximumPosition[axis], settings.Softness);

                    positionWeight = Mathf.Clamp01(blend);
                    rotationWeight = 0f;
                }
                else if (Type == EModification.RotationLimits)
                {
                    targetRotation = ADMotionUtilities.LimitRotation(currentRotation, settings.ReferenceRotation, settings.TwistAxis, settings.TwistLimits, settings.SwingLimit, settings.Softness);
                    rotationWeight = Mathf.Clamp01(rotationWeight * RotationBlend);
                    positionWeight = 0f;
                }

                targetPosition = ADMotionUtilities.MaskPosition(currentPosition, targetPosition, settings.PositionAxes);

                if (positionWeight != 0f && targetPosition != currentPosition)
                    T.position = ADMotionUtilities.WorldPosition(Vector3.LerpUnclamped(currentPosition, targetPosition, positionWeight), frame);

                if (rotationWeight != 0f && targetRotation != currentRotation)
                    T.rotation = ADMotionUtilities.WorldRotation(Quaternion.SlerpUnclamped(currentRotation, targetRotation, rotationWeight), frame);

                if (Type != EModification.MotionAmplitude) return;
                if (settings.Channels == ADMotionChannels.Position) return;
                if (settings.ChildAmplitude == 0f) return;
                if (settings.ChildAmplitudeCurve == null) return;

                Transform child = RotationChild;

                if (child == null) return;
                if (child == T) return;
                if (T.IsChildOf(child)) return;

                float childAmount = settings.ChildAmplitude * settings.ChildAmplitudeCurve.EvaluateWithTimeOffset(progress);
                Quaternion motion = Quaternion.Inverse(settings.ReferenceRotation) * currentRotation;
                Quaternion childMotion = ADMotionUtilities.ScaleRotation(motion, settings.RotationAxisAmplitude * childAmount);
                Quaternion correction = referenceWorldRotation * childMotion * Quaternion.Inverse(referenceWorldRotation);

                if (childAmount != 0f) child.rotation = correction * child.rotation;
            }

            void DrawMotionModifierGUI(float progress, AnimationDesignerSave save)
            {
                if (MotionSettings == null) MotionSettings = new ADModifierMotionSettings();

                var settings = MotionSettings;
                float previousLabelWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 135f;
                ADMotionSpace space = (ADMotionSpace)EditorGUILayout.EnumPopup("Space", settings.Space);

                if (space != settings.Space)
                {
                    settings.Space = space;
                    settings.ReferenceBoneName = "";
                }

                if (settings.Space == ADMotionSpace.Custom)
                {
                    Transform previous = settings.SpaceReference == null ? null : settings.SpaceReference.Transform;
                    Transform selected = previous;

                    if (ADSearchable.IsSetted && selectorHelperId == "motionSpace" + GetIndex)
                    {
                        selected = ADSearchable.Get<Transform>();
                        selectorHelperId = "";
                    }

                    EditorGUILayout.BeginHorizontal();
                    selected = (Transform)EditorGUILayout.ObjectField("Space Transform", selected, typeof(Transform), true);

                    if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(18)))
                    {
                        selectorHelperId = "motionSpace" + GetIndex;
                        Rect rect = AnimationDesignerWindow.GetMenuDropdownRect();

                        if (save.LatestAnimator.IsHuman())
                        {
                            AnimationDesignerWindow.ShowHumanoidBonesSelector("Choose Reference Bone", save.LatestAnimator.GetAnimator(), rect, save.GetNonHumanoidBonesList, true, true, true);
                        }
                        else
                        {
                            AnimationDesignerWindow.ShowBonesSelector("Choose Reference Bone", save.GetAllArmatureBonesList, rect, true);
                        }
                    }

                    EditorGUILayout.EndHorizontal();

                    if (selected != previous)
                    {
                        bool valid = selected == null;

                        if (selected != null && selected.parent != null && selected.IsChildOf(save.LatestAnimator)) valid = true;
                        if (selected == T) valid = false;
                        if (selected != null && T != null && selected.IsChildOf(T)) valid = false;

                        if (valid)
                        {
                            Undo.RecordObject(save, "Change Modifier Space");
                            settings.SpaceReference = new ADTransformMemory();
                            settings.SpaceReference.Allocate(save, "MotionSpace", "Space Transform", "Reference space for bone motion");
                            settings.SpaceReference.DefineNewBoneArmatureRelation(selected);
                            settings.ReferenceBoneName = "";

                            EditorUtility.SetDirty(save);
                        }
                        else
                        {
                            EditorGUILayout.HelpBox("Choose another bone in this character, outside the modified bone's descendants.", MessageType.Warning);
                        }
                    }
                }

                if (!TryGetMotionFrame(save, out Transform frame))
                    EditorGUILayout.HelpBox("Choose a valid reference space outside the modified bone and its descendants.", MessageType.Info);

                GUILayout.Space(5);

                if (Type == EModification.MotionAmplitude)
                {
                    GUILayout.Space(-4);
                    settings.Channels = (ADMotionChannels)EditorGUILayout.EnumPopup("Channels", settings.Channels);
                    EditorGUILayout.HelpBox("Amplitude: 0 = reference pose, 1 = original motion, above 1 = stronger motion. Curves control the correction blend.", MessageType.None);

                    if (settings.Channels != ADMotionChannels.Position)
                    {
                        GUILayout.Space(5);
                        EditorGUILayout.BeginHorizontal();
                        RotationBlend = ADFields.FloatField("Rotation Amplitude", RotationBlend);
                        DrawModifierCurve(ref RotationEvaluate, "MotionRotation", "Rotation Amplitude Curve", progress);
                        EditorGUILayout.EndHorizontal();

                        DrawModifierCurve(ref RotationEvaluate, "MotionRotation", "Rotation Amplitude Curve", progress, inlinePass: true);
                        settings.RotationAxisAmplitude = ADFields.Vector3Field(new GUIContent("Rotation Axes", "Per-axis multipliers in the reference pose axes. Scales the rotation vector, not Euler angles. One preserves motion, zero removes that component."), settings.RotationAxisAmplitude);

                        if (Foldown)
                        {
                            GUILayout.Space(5);
                            EditorGUILayout.BeginHorizontal();
                            EditorGUIUtility.labelWidth = 150f;
                            settings.ChildAmplitude = ADFields.FloatField(new GUIContent("Apply On Child Amount", "Applies reference-pose motion to the child using Rotation Axes and this curve. Independent of Rotation Amplitude and the modifier blend. Zero adds no rotation."), settings.ChildAmplitude);
                            EditorGUIUtility.labelWidth = 135f;
                            DrawModifierCurve(ref settings.ChildAmplitudeCurve, "ChildAmplitude", "Child Amplitude Curve", progress);
                            EditorGUILayout.EndHorizontal();

                            DrawModifierCurve(ref settings.ChildAmplitudeCurve, "ChildAmplitude", "Child Amplitude Curve", progress, inlinePass: true);

                            DrawRotationChildSelector(save);

                            Transform child = RotationChild;

                            if (child == T || (child != null && T != null && T.IsChildOf(child)))
                                EditorGUILayout.HelpBox("Choose a child or another bone outside the modified bone's ancestors.", MessageType.Warning);
                        }
                    }

                    if (settings.Channels != ADMotionChannels.Rotation)
                    {
                        GUILayout.Space(5);
                        EditorGUILayout.BeginHorizontal();
                        PositionBlend = ADFields.FloatField("Position Amplitude", PositionBlend);
                        DrawModifierCurve(ref PositionEvaluate, "MotionPosition", "Position Amplitude Curve", progress);
                        EditorGUILayout.EndHorizontal();

                        DrawModifierCurve(ref PositionEvaluate, "MotionPosition", "Position Amplitude Curve", progress, inlinePass: true);
                        settings.PositionAxes = (ADMotionAxes)EditorGUILayout.EnumFlagsField("Position Axes", settings.PositionAxes);
                    }
                }
                else if (Type == EModification.RotationLimits)
                {
                    settings.TwistAxis = (ADMotionAxis)EditorGUILayout.EnumPopup("Twist Axis", settings.TwistAxis);
                    settings.TwistLimits = ADFields.Vector2Field(new GUIContent("Twist Min / Max", "Signed angles relative to the reference pose, in degrees."), settings.TwistLimits);
                    settings.TwistLimits.x = Mathf.Clamp(settings.TwistLimits.x, -180f, 180f);
                    settings.TwistLimits.y = Mathf.Clamp(settings.TwistLimits.y, -180f, 180f);
                    settings.SwingLimit = ADFields.Slider("Swing Limit", settings.SwingLimit, 0f, 180f);
                    settings.Softness = ADFields.Slider("Soft Limit", settings.Softness, 0f, 1f);

                    EditorGUILayout.BeginHorizontal();
                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref RotationBlend, new GUIContent("Limit Blend"));
                    DrawModifierCurve(ref RotationEvaluate, "RotationLimit", "Rotation Limit Blend Curve", progress);
                    EditorGUILayout.EndHorizontal();

                    DrawModifierCurve(ref RotationEvaluate, "RotationLimit", "Rotation Limit Blend Curve", progress, inlinePass: true);
                }
                else if (Type == EModification.PositionLimits)
                {
                    settings.PositionAxes = (ADMotionAxes)EditorGUILayout.EnumFlagsField("Limited Axes", settings.PositionAxes);
                    settings.MinimumPosition = ADFields.Vector3Field("Minimum", settings.MinimumPosition);
                    settings.MaximumPosition = ADFields.Vector3Field("Maximum", settings.MaximumPosition);
                    settings.Softness = ADFields.Slider("Soft Limit", settings.Softness, 0f, 1f);
                    EditorGUILayout.HelpBox("Limits use the selected space. Equal bounds lock an enabled axis, including at zero. Reversed bounds are sorted automatically.", MessageType.None);
                }

                if (Type != EModification.PositionLimits)
                {
                    bool missingReference = string.IsNullOrEmpty(settings.ReferenceBoneName) || settings.ReferenceBoneName != BoneName;
                    Color previousBackground = GUI.backgroundColor;

                    if (missingReference) GUI.backgroundColor = Color.green;

                    GUILayout.Space(5);
                    EditorGUILayout.BeginHorizontal();
                    bool captureCurrent = GUILayout.Button("Capture Current Pose");
                    bool previousEnabled = GUI.enabled;
                    GUI.enabled = previousEnabled && save.TPose != null && save.TPose.BonesCoords.Count > 0;
                    bool captureTPose = GUILayout.Button("Use T-Pose");
                    GUI.enabled = previousEnabled;
                    EditorGUILayout.EndHorizontal();
                    GUI.backgroundColor = previousBackground;

                    if (captureCurrent || captureTPose)
                    {
                        Undo.RecordObject(save, "Capture Modifier Reference");
                        bool captured = CaptureMotionReference(save, captureTPose);

                        if (captured) EditorUtility.SetDirty(save);
                    }

                    if (string.IsNullOrEmpty(settings.ReferenceBoneName) || settings.ReferenceBoneName != BoneName)
                        EditorGUILayout.HelpBox("No reference pose assigned. Use Capture Current Pose or Use T-Pose to enable this modifier.", MessageType.Info);
                }

                EditorGUIUtility.labelWidth = previousLabelWidth;
            }
        }
    }

}
