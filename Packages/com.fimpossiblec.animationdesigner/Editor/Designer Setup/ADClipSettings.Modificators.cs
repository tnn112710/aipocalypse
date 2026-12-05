using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerSave : ScriptableObject
    {
        public List<ADClipSettings_Modificators> Modificators = new List<ADClipSettings_Modificators>();
    }

    /// <summary>
    /// Modificators setup for single AnimationClip
    /// </summary>
    [System.Serializable]
    public partial class ADClipSettings_Modificators : IADSettings
    {
        public AnimationClip settingsForClip;
        public List<ModificatorSet> BonesModificators = new List<ModificatorSet>();

        public float AllModificatorsBlend = 1f;

        public ADClipSettings_Modificators() { }

        /// <summary> Used for identifying different variants when modifying the same AnimationClip multiple times </summary>
        [SerializeField, HideInInspector] private string setId = "";
        [SerializeField, HideInInspector] private int setIdHash = 0;
        public void AssignID(string name) { setId = name; setIdHash = setId.GetHashCode(); }
        public string SetID { get { return setId; } }
        public int SetIDHash { get { return setIdHash; } }
        public AnimationClip SettingsForClip { get { return settingsForClip; } }
        public void OnConstructed(AnimationClip clip, int hash) { settingsForClip = clip; setIdHash = hash; }

        public static ADClipSettings_Modificators CopyingFrom = null;
        public ADClipSettings_Modificators Copy()
        {
            ADClipSettings_Modificators cpy = (ADClipSettings_Modificators)MemberwiseClone();
            cpy.BonesModificators = new List<ModificatorSet>();
            PasteValuesTo(this, cpy);
            return cpy;
        }

        public static void PasteValuesTo(ADClipSettings_Modificators from, ADClipSettings_Modificators to, AnimationDesignerSave save = null)
        {
            if (!save && AnimationDesignerWindow.DrawingWindow) save = AnimationDesignerWindow.DrawingWindow.S;

            int count = from.BonesModificators.Count;

            for (int i = 0; i < count; i++)
            {
                var copying = from.BonesModificators[i];
                Transform target = save ? save.GetBoneByName(copying.BoneName) : copying.Transform;
                var newMod = new ModificatorSet();
                newMod.BoneName = copying.BoneName;
                newMod.ModName = copying.ModName;

                if (target) newMod.SetBoneTransform(target);

                ModificatorSet.PasteValuesTo(copying, newMod);
                to.BonesModificators.Add(newMod);
            }

            if (save) EditorUtility.SetDirty(save);
        }

        public void RefreshMods(AnimationDesignerSave save, ADClipSettings_Main main)
        {
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                BonesModificators[i].RefreshMod(save, main);
            }
        }

        public ADClipSettings_Modificators Copy(ADClipSettings_Modificators to, AnimationDesignerSave save, bool noCopy)
        {
            ADClipSettings_Modificators cpy = to;
            if (noCopy == false) cpy = (ADClipSettings_Modificators)MemberwiseClone();

            cpy.AllModificatorsBlend = AllModificatorsBlend;
            cpy.BonesModificators = new List<ModificatorSet>();
            for (int i = 0; i < BonesModificators.Count; i++)
            {
                ModificatorSet nSet = new ModificatorSet(BonesModificators[i].T, save);
                cpy.BonesModificators.Add(nSet);
                nSet.ModName = BonesModificators[i].ModName;
                ModificatorSet.PasteValuesTo(BonesModificators[i], nSet);
            }

            cpy.setId = to.setId;
            cpy.setIdHash = to.setIdHash;

            return cpy;
        }

        [System.Serializable]
        public partial class ModificatorSet : INameAndIndex
        {

            #region Processing References

            //[NonSerialized] ADBoneID Parent;
            public Transform Transform = null;
            public Transform T { get { return Transform; } }


            public Vector3 pos { get { return T.position; } }
            public Quaternion rot { get { return T.rotation; } }



            #endregion


            public enum EModification
            {
                AdditiveRotation,
                OverrideRotation,
                AdditivePosition,
                OverridePosition,
                ElasticRotation,
                LookAtPosition,
                MotionAmplitude,
                RotationLimits,
                PositionLimits
            }


            public EModification Type = EModification.AdditiveRotation;


            public enum EOrder
            {
                InheritElasticity,
                AffectIK,
                Last_Override,
                BeforeEverything
            }


            public EOrder UpdateOrder = EOrder.InheritElasticity;


            public string ModName;
            public string BoneName;
            public string GetName { get { return ModName; } }

            public int Index;

            public bool FixedAxisRotation = false;
            public bool ChildRotIndependent = false;
            public ADTransformMemory RotationChildOverride;

            public bool HasRotationChildOverride { get { return RotationChildOverride != null && !string.IsNullOrEmpty(RotationChildOverride._S_ArmatureBoneName); } }

            public Transform RotationChild
            {
                get
                {
                    if (HasRotationChildOverride) return RotationChildOverride.Transform;
                    if (T == null) return null;
                    if (T.childCount == 0) return null;

                    return T.GetChild(0);
                }
            }

            /// <summary> Assign a remembered child override or restore automatic detection with null </summary>
            public void SetRotationChild(Transform child, AnimationDesignerSave save)
            {
                if (child == null)
                {
                    RotationChildOverride = null;

                    return;
                }

                if (child == T) return;
                if (child.parent == null) return;

                RotationChildOverride = new ADTransformMemory();
                RotationChildOverride.Allocate(save, "RotationChild", "Child:", "Child used by Rotate Child");
                RotationChildOverride.DefineNewBoneArmatureRelation(child);
                RotationChildOverride.UpdateMemory();
            }

            public int GetIndex { get { return Index; } }

            public float GUIAlpha { get { if (Enabled == false) return 0.1f; if (Blend < 0.5f) return 0.2f + Blend; return 1f; } }

            [NonSerialized] public bool RemoveMe = false;

            public ModificatorSet()
            {
                ModName = "Unknown Mod";
            }

            public ModificatorSet(Transform t, AnimationDesignerSave save)
            {
                if (t == null)
                {
                    UnityEngine.Debug.Log("[Animation Designer] Null Transform!");
                    return;
                }

                SetBoneTransform(t);

                if (t.name.Length > 9)
                {
                    ModName = t.name.Substring(t.name.Length - 7, 7) + " Mod";
                }
                else
                    ModName = t.name + " Mod";


                Enabled = true;
                Blend = 1f;
                BlendEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);

                #region Finding humanoid bone name

                if (save.LatestAnimator != null)
                {
                    Animator a = save.LatestAnimator.GetAnimator();

                    if (a)
                        if (a.isHuman)
                        {
                            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                            {
                                HumanBodyBones b = (HumanBodyBones)i;
                                if (a.GetBoneTransform(b) == t)
                                {
                                    ModName = b.ToString() + " Mod";
                                    return;
                                }
                            }
                        }
                }

                #endregion

            }


            #region Refresh

            public void SetBoneTransform(Transform t)
            {
                if (Transform != t && MotionSettings != null) MotionSettings.ReferenceBoneName = "";

                Transform = t;
                BoneName = t ? t.name : "";
                RotationMuscle = null;
                RotationBone = null;
            }

            public void RefreshMod(AnimationDesignerSave save, ADClipSettings_Main main)
            {
                if (RotationChildOverride != null) RotationChildOverride.InitializeReference(save);

                RefreshMotionReferences(save);

                if (alignToBoneName != "")
                {
                    if (alignTo == null || alignTo.name != alignToBoneName)
                    {
                        alignTo = save.GetBoneByName(alignToBoneName);
                    }
                }

            }


            #endregion


            #region Gizmos Related

            internal void DrawBoxGizmo(float size)
            {
                if (T == null) return;
                Handles.CubeHandleCap(0, T.position, T.rotation, size, EventType.Repaint);
            }

            internal void DrawBoneGizmo(Transform child, float boneFatness)
            {
                if (child == null) return;
                ADHandles.DrawBoneHandle(T.position, child.position, boneFatness, true);
            }

            #endregion


            #region Main Settings

            public bool Enabled = false;
            public float Blend = 1f;
            public AnimationCurve BlendEvaluation;

            public float RotationBlend = 1f;
            public float PositionBlend = 1f;

            public bool RootMotionTransformSpace = false;

            #endregion


            #region Offsets

            public Vector3 RotationValue = Vector3.zero;
            public AnimationCurve RotationEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public Vector3 PositionValue = Vector3.zero;
            public bool PositionOffsetInWorldSpace;
            public AnimationCurve PositionEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);

            public Vector3 RotationValue2 = Vector3.zero;
            public AnimationCurve RotationEvaluate2 = AnimationCurve.EaseInOut(0f, 0.5f, 1f, 0.5f);

            #endregion


            #region Elastic Params

            public float RotationsRapidity = 0.7f;
            public float RotationsDamping = 0.25f;
            public float RotationsSwinginess = 0.6f;
            public float RotationsBoost = 0f;

            #endregion


            #region Align

            string selectorHelperId = "";

            public string alignToBoneName = "";
            public Transform alignTo = null;
            public float AlignToBlend = 1f;

            #endregion

            public int ModeSwitcher = 0;
            public float LookAtRoll;
            public Vector3 LookAtUp;

            public static ModificatorSet CopyingFrom = null;
            public static ModificatorSet CopyingFromRef = null;
            public bool Foldown = false;

            public static void PasteValuesTo(ModificatorSet from, ModificatorSet to)
            {
                to.BlendEvaluation = AnimationDesignerWindow.CopyCurve(from.BlendEvaluation);
                to.PositionEvaluate = AnimationDesignerWindow.CopyCurve(from.PositionEvaluate);
                to.RotationEvaluate = AnimationDesignerWindow.CopyCurve(from.RotationEvaluate);
                to.Blend = from.Blend;
                to.Enabled = from.Enabled;
                to.Type = from.Type;
                to.UpdateOrder = from.UpdateOrder;

                to.RotationBlend = from.RotationBlend;
                to.LookAtRoll = from.LookAtRoll;
                to.LookAtUp = from.LookAtUp;
                to.PositionBlend = from.PositionBlend;

                to.RotationValue = from.RotationValue;
                to.PositionValue = from.PositionValue;
                to.PositionOffsetInWorldSpace = from.PositionOffsetInWorldSpace;

                to.RotationsRapidity = from.RotationsRapidity;
                to.RotationsDamping = from.RotationsDamping;
                to.RotationsSwinginess = from.RotationsSwinginess;

                to.RotationEvaluate2 = AnimationDesignerWindow.CopyCurve(from.RotationEvaluate2);
                to.RotationValue2 = from.RotationValue2;
                to.FixedAxisRotation = from.FixedAxisRotation;
                to.ChildRotIndependent = from.ChildRotIndependent;
                to.RotationChildOverride = from.RotationChildOverride == null ? null : from.RotationChildOverride.Copy();
                to.MotionSettings = from.MotionSettings == null ? null : from.MotionSettings.Copy();

                if (to.RotationChildOverride != null) to.RotationChildOverride.DampReferences();
            }

            void DrawRotationChildSelector(AnimationDesignerSave save)
            {
                float previousLabelWidth = EditorGUIUtility.labelWidth;

                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(16);
                Transform child = RotationChild;
                Color previousChildColor = GUI.color;

                if (!HasRotationChildOverride) GUI.color = new Color(1f, 1f, 1f, 0.65f);

                Transform selectedChild = (Transform)EditorGUILayout.ObjectField(new GUIContent(" Child:", "Detected first child or a custom transform. Clear the field or click Auto to restore automatic detection."), child, typeof(Transform), true);
                GUI.color = previousChildColor;
                EditorGUIUtility.labelWidth = 64;
                bool childSelectedFromMenu = ADSearchable.IsSetted && selectorHelperId == "rotationChild" + GetIndex;

                if (childSelectedFromMenu)
                {
                    selectedChild = ADSearchable.Get<Transform>();
                    selectorHelperId = "";
                }

                GUILayout.Space(1);

                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold, "Choose child from Animation Designer bones"), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(18)))
                {
                    selectorHelperId = "rotationChild" + GetIndex;
                    Rect selectorRect = AnimationDesignerWindow.GetMenuDropdownRect();

                    if (save.LatestAnimator.IsHuman())
                    {
                        AnimationDesignerWindow.ShowHumanoidBonesSelector("Choose Your Character Model Bone", save.LatestAnimator.GetAnimator(), selectorRect, save.GetNonHumanoidBonesList, true, true, true, "Humanoid Bones/", "Other Bones/");
                    }
                    else
                    {
                        AnimationDesignerWindow.ShowBonesSelector("Choose Your Character Model Bone", save.GetAllArmatureBonesList, selectorRect, true);
                    }
                }

                if (selectedChild != child || childSelectedFromMenu)
                {
                    Undo.RecordObject(save, "Change Modifier Child");
                    SetRotationChild(selectedChild, save);

                    EditorUtility.SetDirty(save);
                }

                if (HasRotationChildOverride)
                {
                    if (GUILayout.Button("Auto", EditorStyles.miniButton, GUILayout.Width(42)))
                    {
                        Undo.RecordObject(save, "Reset Modifier Child");
                        SetRotationChild(null, save);

                        EditorUtility.SetDirty(save);
                    }
                }

                EditorGUILayout.EndHorizontal();

                EditorGUIUtility.labelWidth = previousLabelWidth;
            }

            #region GUI Related

            internal void DrawHeaderGUI(List<ModificatorSet> modsList, bool advanced, ref int selector)
            {
                if (T != null) BoneName = T.name;

                Color preBg = GUI.backgroundColor;

                EditorGUILayout.BeginHorizontal();

                Enabled = EditorGUILayout.Toggle(Enabled, GUILayout.Width(24));

                if (GUILayout.Button(ADGUIResources.GetFoldSimbol(Foldown, true), EditorStyles.label, GUILayout.Width(22), GUILayout.Height(19)))
                {
                    Foldown = !Foldown;
                }

                ModName = EditorGUILayout.TextField(ModName);
                GUILayout.Space(4);


                #region Left - Right Arrow Keys

                //if (advanced)
                if (modsList != null)
                {
                    if (Index > 0)
                        if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_ArrowLeft, "Moving modificator to be executed before other modifiers"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                        {
                            modsList[Index] = modsList[Index - 1];
                            modsList[Index - 1] = this;
                            selector -= 1;
                        }

                    if (Index < modsList.Count - 1)
                        if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_ArrowRight, "Moving modificator to be executed after other modifiers"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                        {
                            modsList[Index] = modsList[Index + 1];
                            modsList[Index + 1] = this;
                            selector += 1;
                        }
                }

                #endregion


                //T.position += new Vector3(Mathf.Infinity, Mathf.Infinity, -Mathf.Infinity * 10f);

                GUILayout.Space(4);
                GUI.backgroundColor = new Color(1f, 0.5f, 0.5f, 1f);
                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Remove), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                {
                    RemoveMe = true;
                }
                GUI.backgroundColor = preBg;

                EditorGUILayout.EndHorizontal();

                GUILayout.Space(5);
            }

            [NonSerialized] private Dictionary<string, ADInlineCurveEditor.FieldState> parameterCurveEditors;

            /// <summary> Draw compact parameter curves beside controls and inline graphs below their rows </summary>
            private void DrawModifierCurve(ref AnimationCurve curve, string key, string label, float progress, float minimum = 0f, float maximum = 1f, bool inlinePass = false, int width = 60)
            {
                if (parameterCurveEditors == null) parameterCurveEditors = new Dictionary<string, ADInlineCurveEditor.FieldState>();

                ADInlineCurveEditor.FieldState state;

                if (!parameterCurveEditors.TryGetValue(key, out state))
                {
                    state = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };
                    parameterCurveEditors.Add(key, state);
                }

                if ((state.ViewMode == ADInlineCurveEditor.EViewMode.Inline) != inlinePass) return;

                AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;
                UnityEngine.Object undoTarget = owner && owner.EnableUndo ? owner.S : null;
                float snap = owner && owner.KeyframeMode ? owner.NormalizedKeyframeInterval : 0f;
                GUIContent content = new GUIContent(inlinePass || width == 0 ? label : "", label);

                if (ADInlineCurveEditor.DrawField(ref curve, state, content, new Rect(0f, minimum, 1f, maximum - minimum), progress, snap, undoTarget: undoTarget, owner: owner, onScrub: owner ? (Action<float>)owner.PreviewAnimationProgress : null, labelWidth: inlinePass || width == 0 ? 150f : 0f, compactWidth: width, curveName: label))
                {
                    if (owner && owner.S) owner.S._SetDirty();

                    if (owner)
                    {
                        owner.SampleCurrentAnimation();
                        owner.Repaint();
                    }

                    SceneView.RepaintAll();
                }
            }

            internal void DrawTopGUI(float animProgr, ADClipSettings_Main main, int i)
            {
                if (!Enabled) GUI.enabled = false;

                if (!Foldown)
                {
                    EditorGUILayout.BeginHorizontal();
                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref Blend, new GUIContent("Modifier Blend  "), ghostMultiplier: BlendEvaluation.EvaluateWithTimeOffset(animProgr));
                    DrawModifierCurve(ref BlendEvaluation, nameof(BlendEvaluation), "Blend Along Clip Time:", animProgr, width: 120);
                    EditorGUILayout.EndHorizontal();

                }
                else
                {
                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref Blend, new GUIContent("Modifier Blend  "), ghostMultiplier: BlendEvaluation.EvaluateWithTimeOffset(animProgr));
                    DrawModifierCurve(ref BlendEvaluation, nameof(BlendEvaluation), "Blend Along Clip Time:", animProgr, width: 0);
                }

                DrawModifierCurve(ref BlendEvaluation, nameof(BlendEvaluation), "Blend Along Clip Time:", animProgr, inlinePass: true);

                GUILayout.Space(4);

                if (main != null)
                {
                    if (T != null)
                    {
                        if (T == main.RootMotionTransform)
                        {
                            if (UpdateOrder != EOrder.BeforeEverything)
                                EditorGUILayout.HelpBox("You're modifying Root Motion Transform! You should change update order to 'Before Everything' to avoid Elasticity Glitches", MessageType.None);
                        }
                    }
                }

                if (i > 0)
                    if (Type == EModification.OverridePosition || Type == EModification.OverrideRotation)
                    {
                        EditorGUILayout.HelpBox("Make sure that overriding modifiers are on the left of modificators list to not erase effect of other modificators!", MessageType.None);
                    }

                GUI.enabled = true;
            }

            internal void DrawParamsGUI(float animProgr, AnimationDesignerSave save)
            {
                bool previousEnabled = GUI.enabled;
                Color previousBackgroundColor = GUI.backgroundColor;
                float previousLabelWidth = EditorGUIUtility.labelWidth;

                GUI.enabled = previousEnabled && Enabled;
                Color preC = GUI.color;

                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                EditorGUILayout.BeginVertical(ADGUIResources.ViewBoxStyle);
                EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxBlankStyle);
                GUI.color = preC;

                EditorGUIUtility.labelWidth = 64;

                //ADInspectorGUI.DrawUILine(0.5f, 0.3f, 1, 8, 0.975f);
                EditorGUILayout.BeginHorizontal();
                Type = (EModification)EditorGUILayout.EnumPopup("Type:", Type);
                GUILayout.Space(8);
                UpdateOrder = (EOrder)EditorGUILayout.EnumPopup(UpdateOrder, GUILayout.Width(50));
                EditorGUILayout.EndHorizontal();


                ADInspectorGUI.DrawUILine(0.5f, 0.3f, 1, 9, 0.975f);
                GUILayout.Space(6);

                if (Type == EModification.AdditiveRotation || Type == EModification.OverrideRotation)
                {
                    #region Rotation  Mod GUI

                    EditorGUILayout.BeginHorizontal();
                    RotationValue = ADFields.Vector3Field(" Angles:", RotationValue);
                    var rotRect = GUILayoutUtility.GetLastRect();

                    rotRect.width = 40;
                    if ( GUI.Button(rotRect, GUIContent.none, EditorStyles.label))
                    {
                        if ( ADCollectionUtils.IsRightMouseButton())
                        {
                            GenericMenu menu = new GenericMenu();
                            menu.AddItem(new GUIContent("Get current bone rotation angles"), false, () =>
                            {
                                if (T == null) return;

                                Undo.RecordObject(save, "Get Modifier Rotation");
                                RotationValue = FixedAxisRotation ? (Quaternion.Inverse(save.LatestAnimator.rotation) * T.rotation).eulerAngles : T.localEulerAngles;

                                EditorUtility.SetDirty(save);
                            });

                            menu.ShowAsContext();
                        }
                    }

                    if (FixedAxisRotation) GUI.backgroundColor = Color.green;
                    if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Rotation, "Use character axes for rotation. Override Rotation targets an orientation relative to the character."), GUILayout.Width(24), GUILayout.Height(19)))
                    {
                        FixedAxisRotation = !FixedAxisRotation;
                    }
                    GUI.backgroundColor = previousBackgroundColor;


                    DrawModifierCurve(ref RotationEvaluate, nameof(RotationEvaluate), "Rotation Evaluation", animProgr, -1f, 1f);
                    EditorGUILayout.EndHorizontal();

                    DrawModifierCurve(ref RotationEvaluate, nameof(RotationEvaluate), "Rotation Evaluation", animProgr, -1f, 1f, inlinePass: true);

                    //if (FixedAxisRotation)
                    //{
                    //    if (AnimationDesignerWindow.Get)
                    //        if (AnimationDesignerWindow.Get.AnimatorTransform)
                    //            if (AnimationDesignerWindow.Get.AnimatorTransform.rotation != Quaternion.identity)
                    //            {
                    //                EditorGUILayout.BeginHorizontal();
                    //                EditorGUILayout.HelpBox("Modified character is not rotated in 0,0,0 - it will make fixed axis rotation to export wrong rotations.", MessageType.Warning);
                    //                if (GUILayout.Button("Fix")) { AnimationDesignerWindow.Get.AnimatorTransform.rotation = Quaternion.identity; }
                    //                EditorGUILayout.EndHorizontal();
                    //            }
                    //}



                    if (Foldown)
                    {
                        GUILayout.Space(5);
                        EditorGUILayout.BeginHorizontal();

                        EditorGUIUtility.labelWidth = 90;
                        RotationValue2 = ADFields.Vector3Field(" Rotate Child:", RotationValue2);
                        EditorGUIUtility.labelWidth = 44;

                        DrawModifierCurve(ref RotationEvaluate2, nameof(RotationEvaluate2), "Child Rotation Evaluation", animProgr, -1f, 1f);
                        EditorGUILayout.EndHorizontal();

                        DrawModifierCurve(ref RotationEvaluate2, nameof(RotationEvaluate2), "Child Rotation Evaluation", animProgr, -1f, 1f, inlinePass: true);

                        DrawRotationChildSelector(save);
                        GUILayout.Space(6);

                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref RotationBlend, new GUIContent("Angles Blend"));

                        if (Type == EModification.OverrideRotation)
                        {
                            if (GUILayout.Button("Get Animator Rotation") && T != null)
                                RotationValue = FixedAxisRotation ? (Quaternion.Inverse(save.LatestAnimator.rotation) * T.rotation).eulerAngles : T.localEulerAngles;
                        }
                    }

                    #endregion
                }
                else if (Type == EModification.AdditivePosition || Type == EModification.OverridePosition)
                {
                    #region Position Mod GUI

                    GUILayout.Space(6);

                    EditorGUILayout.BeginHorizontal();
                    EditorGUIUtility.labelWidth = 94;

                    GUIContent positionLabel = Type == EModification.OverridePosition ? new GUIContent(" Target Position:", "Position in character space. Zero components preserve the animated axis.") : new GUIContent(" Position Offset:");

                    PositionValue = ADFields.Vector3Field(positionLabel, PositionValue);
                    DrawModifierCurve(ref PositionEvaluate, nameof(PositionEvaluate), "Position Evaluation", animProgr, -1f, 1f);
                    //AnimationDesignerWindow.DrawCurveProgress(optionalBlendGhost)

                    EditorGUILayout.EndHorizontal();

                    DrawModifierCurve(ref PositionEvaluate, nameof(PositionEvaluate), "Position Evaluation", animProgr, -1f, 1f, inlinePass: true);

                    if (Type == EModification.OverridePosition)
                        EditorGUILayout.HelpBox("Axes set to 0 keep their animation. Only non-zero axes are overridden.", MessageType.None);

                    if (Foldown)
                    {
                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref PositionBlend, new GUIContent("Offset Blend"));

                        if (Type == EModification.AdditivePosition) PositionOffsetInWorldSpace = EditorGUILayout.ToggleLeft(new GUIContent("World Space", "Apply the position offset along world axes in world units."), PositionOffsetInWorldSpace);
                    }

                    #endregion
                }
                else if (Type == EModification.ElasticRotation)
                {
                    #region Elastic Rotation GUI

                    EditorGUIUtility.labelWidth = 84;

                    RotationsBoost = ADFields.Slider(new GUIContent("   Boost", ADGUIResources.Tex_Rotation, "Multiplying Elasticity effect to see effect results more clearly"), RotationsBoost, 0f, 1f);
                    GUILayout.Space(3);
                    RotationsRapidity = ADFields.Slider("Rapidity", RotationsRapidity, 0f, 1f);
                    RotationsDamping = ADFields.Slider("Damping", RotationsDamping, 0f, 1f);
                    RotationsSwinginess = ADFields.Slider("Swinginess", RotationsSwinginess, 0f, 1f);

                    #endregion
                }
                else if (Type == EModification.LookAtPosition)
                {
                    #region Look At Position GUI


                    EditorGUIUtility.labelWidth = 130;
                    PositionValue = ADFields.Vector3Field(" Local Look Position:", PositionValue);
                    LookAtRoll = ADFields.FloatField(new GUIContent("Roll / Twist", "Additional rotation around the look direction, in degrees."), LookAtRoll);
                    LookAtUp = ADFields.Vector3Field(new GUIContent("Override Up", "Up direction in character space. Zero preserves the default orientation. Parallel Up preserves the current roll."), LookAtUp);
                    GUILayout.Space(6);

                    string currMode = ModeSwitcher == 0 ? "Inherit Animation Mode" : "Override Animation Mode";

                    if (GUILayout.Button(currMode, EditorStyles.layerMaskField))
                    {
                        GenericMenu menu = new GenericMenu();

                        menu.AddItem(new GUIContent("Inherit Animation"), ModeSwitcher == 0, () => { ModeSwitcher = 0; });
                        menu.AddItem(new GUIContent("Override Animation"), ModeSwitcher == 1, () => { ModeSwitcher = 1; });

                        menu.ShowAsContext();
                    }


                    #region Align Fields



                    GUILayout.Space(6);
                    EditorGUILayout.BeginHorizontal();
                    GUI.color = new Color(1f, 1f, 1f, 0.7f);
                    EditorGUIUtility.labelWidth = 218;
                    alignTo = (Transform)EditorGUILayout.ObjectField("Look Towards Transform (Optional):", alignTo, typeof(Transform), true);
                    EditorGUIUtility.labelWidth = 0;
                    GUI.color = preC;
                    GUILayout.Space(6);

                    if (ADSearchable.IsSetted)
                        if (selectorHelperId != "")
                            if (selectorHelperId == "algn" + GetIndex)
                            {
                                object g = ADSearchable.Get();

                                if (g == null) alignTo = null; else alignTo = (Transform)g;

                                if (alignTo)
                                    alignToBoneName = alignTo.name;
                                else
                                    alignToBoneName = "";

                                selectorHelperId = "";
                            }


                    if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(18)))
                    {
                        selectorHelperId = "algn" + GetIndex;
                        AnimationDesignerWindow.ShowBonesSelector("Choose Your Character Model Bone", save.GetAllArmatureBonesList, AnimationDesignerWindow.GetMenuDropdownRect(), true);
                    }

                    EditorGUILayout.EndHorizontal();
                    if (alignTo != null) AnimationDesignerWindow.GUIDrawFloatPercentage(ref AlignToBlend, new GUIContent("Align To Blend:"));

                    #endregion


                    #endregion
                }

                else if (IsMotionModifier)
                {
                    GUILayout.Space(-5);
                    DrawMotionModifierGUI(animProgr, save);
                }

                #region Value ghost

                //if (TestBlend > 0f)
                //    if (optionalBlendGhost > 0f)
                //    {
                //        Rect r = GUILayoutUtility.GetLastRect();
                //        r.position += new Vector2(188, 0);
                //        r.width -= 188 + 56;

                //        GUI.color = new Color(1f, 1f, 1f, 0.055f);
                //        GUI.HorizontalSlider(r, TestBlend * optionalBlendGhost, 0f, 1f);
                //        GUI.color = preC;
                //    }

                #endregion

                EditorGUILayout.EndVertical();
                GUI.enabled = previousEnabled;
                EditorGUILayout.EndVertical();
                EditorGUIUtility.labelWidth = previousLabelWidth;
            }

            internal ModificatorSet Copy()
            {
                ModificatorSet cpy = (ModificatorSet)MemberwiseClone();
                cpy.parameterCurveEditors = null;

                PasteValuesTo(this, cpy);
                return cpy;
            }


            #endregion


        }

    }

}
