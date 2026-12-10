using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {

        #region GUI Related


        [SerializeField] int _sel_mod_index = -1;

        public Vector3 angle;
        [NonSerialized] ADClipSettings_Modificators editedModSet;
        bool drawAllModsEval = false;

        [NonSerialized] private ADInlineCurveEditor.FieldState allModifiersCurveEditor;



        //bool _ModificatorLimbMode = false;
        [NonSerialized] private string copiedModifierSettings;

        /// <summary> Show clipboard and reset actions for a modifier </summary>
        private void ShowModifierSettingsMenu(ADClipSettings_Modificators setup, ADClipSettings_Modificators.ModificatorSet target)
        {
            AnimationDesignerSave save = S;

            if (!save) return;
            if (target == null) return;

            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Copy settings"), false, () =>
            {
                copiedModifierSettings = JsonUtility.ToJson(target);
            });

            if (string.IsNullOrEmpty(copiedModifierSettings)) menu.AddDisabledItem(new GUIContent("Paste settings"));
            else
            {
                menu.AddItem(new GUIContent("Paste settings"), false, () =>
                {
                    ApplyModifierSettings(save, setup, target, false);
                });
            }

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Reset settings"), false, () =>
            {
                ApplyModifierSettings(save, setup, target, true);
            });

            menu.AddSeparator("");
            int targetIndex = setup.BonesModificators.IndexOf(target);

            if (targetIndex >= 0 && targetIndex < setup.BonesModificators.Count - 1) menu.AddItem(new GUIContent("Move right in order"), false, () => MoveModifier(save, setup, target, 1));
            else menu.AddDisabledItem(new GUIContent("Move right in order"));

            if (targetIndex > 0) menu.AddItem(new GUIContent("Move left in order"), false, () => MoveModifier(save, setup, target, -1));
            else menu.AddDisabledItem(new GUIContent("Move left in order"));

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Duplicate"), false, () => DuplicateClipElement(save, save.ModificatorsSetupsForClips, setup, setup.BonesModificators, target, ref _sel_mod_index, (item, index) => item.Index = index, "Duplicate Modifier"));
            menu.AddItem(new GUIContent("Remove"), false, () =>
            {
                if (!save) return;
                if (S != save) return;

                int index = setup.BonesModificators.IndexOf(target);

                if (index < 0) return;

                if (EnableUndo) Undo.RecordObject(save, "Remove Modifier");

                setup.BonesModificators.RemoveAt(index);

                if (_sel_mod_index == index) _sel_mod_index = Mathf.Min(index, setup.BonesModificators.Count - 1);
                else if (_sel_mod_index > index) _sel_mod_index--;

                for (int i = 0; i < setup.BonesModificators.Count; i++) setup.BonesModificators[i].Index = i;

                save._SetDirty();
                CheckComponentsInitialization(true);
                SampleCurrentAnimation();
                Repaint();
                SceneView.RepaintAll();
            });

            menu.ShowAsContext();
        }

        /// <summary> Move a modifier by one position while preserving the selected item </summary>
        private void MoveModifier(AnimationDesignerSave save, ADClipSettings_Modificators setup, ADClipSettings_Modificators.ModificatorSet target, int direction)
        {
            if (!save) return;
            if (S != save) return;
            if (editedModSet != setup) return;

            int index = setup.BonesModificators.IndexOf(target);
            int destination = index + direction;

            if (index < 0) return;
            if (destination < 0) return;
            if (destination >= setup.BonesModificators.Count) return;

            if (EnableUndo) Undo.RecordObject(save, "Reorder Modifier");

            setup.BonesModificators[index] = setup.BonesModificators[destination];
            setup.BonesModificators[destination] = target;

            if (_sel_mod_index == index) _sel_mod_index = destination;
            else if (_sel_mod_index == destination) _sel_mod_index = index;

            for (int i = 0; i < setup.BonesModificators.Count; i++) setup.BonesModificators[i].Index = i;

            save._SetDirty();
            CheckComponentsInitialization(true);
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }

        /// <summary> Replace modifier settings while preserving the destination bone and selector identity </summary>
        private void ApplyModifierSettings(AnimationDesignerSave save, ADClipSettings_Modificators setup, ADClipSettings_Modificators.ModificatorSet target, bool reset)
        {
            if (!save) return;
            if (S != save) return;

            int index = setup.BonesModificators.IndexOf(target);

            if (index < 0) return;

            ADClipSettings_Modificators.ModificatorSet replacement = new ADClipSettings_Modificators.ModificatorSet();

            if (!reset) JsonUtility.FromJsonOverwrite(copiedModifierSettings, replacement);
            else replacement.Type = target.Type;

            replacement.SetBoneTransform(target.Transform);
            replacement.BoneName = target.BoneName;
            replacement.ModName = target.ModName;
            replacement.Index = target.Index;
            replacement.Foldown = target.Foldown;

            if (EnableUndo) Undo.RecordObject(save, reset ? "Reset Modifier Settings" : "Paste Modifier Settings");

            setup.BonesModificators[index] = replacement;

            save._SetDirty();
            CheckComponentsInitialization(true);
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }

        void DrawModificatorsTab()
        {
            if (isReady == false) { EditorGUILayout.HelpBox("First prepare Armature", MessageType.Info); return; }
            if (TargetClip == null) { EditorGUILayout.HelpBox("No AnimationClip to work on!", MessageType.Info); return; }

            //ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 8, 0.975f);
            //EditorGUILayout.LabelField(new GUIContent("Single Bones Modifications", "Design additional motion to selected bone transforms"), ADGUIResources.HeaderStyleBig);
            //GUILayout.Space(6);

            GUILayout.Space(3);
            ADClipSettings_Modificators modSet = S.GetSetupForClip(S.ModificatorsSetupsForClips, TargetClip, SelectedSetupHash);
            editedModSet = modSet;
            

            GUILayout.Space(3);
            EditorGUILayout.BeginHorizontal();
            if (DrawTargetClipField(ADGUIResources.GetFoldSimbol(drawAllModsEval, true) + "  Bone Modifiers For:", true)) drawAllModsEval = !drawAllModsEval;
            //DrawTargetClipField("Bone Modificators For:", true);


            #region Copy Paste Buttons

            Color preBG = GUI.backgroundColor;
            #endregion

            EditorGUILayout.EndHorizontal();


            if (drawAllModsEval)
            {
                if (allModifiersCurveEditor == null) allModifiersCurveEditor = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };

                UnityEngine.Object undoTarget = EnableUndo ? S : null;
                float snap = KeyframeMode ? NormalizedKeyframeInterval : 0f;

                if (ADInlineCurveEditor.DrawField(ref _anim_MainSet.ModsEvaluation, allModifiersCurveEditor, new GUIContent("All Mods Blend:"), new Rect(0f, 0f, 1f, 1f), animationProgress, snap, undoTarget: undoTarget, owner: this, onScrub: PreviewAnimationProgress, labelWidth: 150f))
                {
                    if (S) S._SetDirty();

                    SampleCurrentAnimation();
                    Repaint();
                    SceneView.RepaintAll();
                }
            }

            GUILayout.Space(4);
            AnimationDesignerWindow.GUIDrawFloatPercentage(ref modSet.AllModificatorsBlend, new GUIContent("All Modifiers Blend:  "));
            ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 14, 0.975f);

            #region Adding Modificator

            // Adding new modificator

            if (ADSearchable.IsSetted && _SelectorHelperId == "Mod")
            {
                object choice = ADSearchable.Get();
                _SelectorHelperId = "";

                bool rootMotion = choice is ADClipSettings_Modificators.ModificatorSet.EModification;
                Transform bone = rootMotion ? S.SkelRootBone : choice as Transform;

                if (bone)
                {
                    if (EnableUndo) Undo.RecordObject(S, "Add Bone Modificator");

                    var job = new ADClipSettings_Modificators.ModificatorSet(bone, S);

                    if (rootMotion)
                    {
                        job.Type = (ADClipSettings_Modificators.ModificatorSet.EModification)choice;
                        job.ModName = job.Type == ADClipSettings_Modificators.ModificatorSet.EModification.AdditivePosition ? "Root Motion Position Offset" : "Root Motion Rotation Offset";
                        job.UpdateOrder = ADClipSettings_Modificators.ModificatorSet.EOrder.BeforeEverything;
                    }

                    modSet.BonesModificators.Add(job);
                    _sel_mod_index = modSet.BonesModificators.Count - 1;

                    S._SetDirty();
                }
            }

            #endregion

            EditorGUILayout.BeginHorizontal();
            GUIContent c = new GUIContent(" +  Add Job for a Bone  + ");
            var rect = GUILayoutUtility.GetRect(c, EditorStyles.miniButton);
            rect.height = 24;

            if (modSet.BonesModificators.Count == 0) GUI.backgroundColor = Color.green;

            #region Bone Add Button 

            if (GUI.Button(rect, c))
            {
                rect.width = Mathf.Min(350, rect.width);

                _SelectorHelperId = "Mod";

                if (latestAnimator.IsHuman())
                {
                    ShowHumanoidBonesSelector("Choose Your Character Model Bone", latestAnimator.GetAnimator(), rect, S.GetNonHumanoidBonesList, true, true, true, "Humanoid Bones/", "Other Bones/", addRootMotionJobs: S.SkelRootBone != null);
                }
                else
                {
                    List<Transform> bnList = S.GetAllArmatureBonesList;
                    if (S.SkelRootBone != null) if (bnList.Contains(S.SkelRootBone) == false) bnList.Add(S.SkelRootBone);
                    ShowBonesSelector("Choose Your Character Model Bone", bnList, rect, false, S, addRootMotionJobs: S.SkelRootBone != null);
                }
            }


            #endregion

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(8);

            if (modSet.BonesModificators.Count == 0) GUI.backgroundColor = preGuiC;

            GUILayout.Space(5);

            if (modSet.BonesModificators.Count == 0)
            {
                EditorGUILayout.HelpBox("No Bones Modifiers in '" + TargetClip.name + "' animation clip yet!", MessageType.Info);
            }
            else
            {

                #region Refresh Indexes

                for (int i = 0; i < modSet.BonesModificators.Count; i++)
                {
                    modSet.BonesModificators[i].Index = i;
                }

                #endregion


                #region Modificators Selector and Mod GUI


                StartUndoCheckFor(this, ": Modificator Limbs");
                DrawSelectorGUI(modSet.BonesModificators, ref _sel_mod_index, 18, position.width - 22, onRightClick: modifier => ShowModifierSettingsMenu(modSet, modifier));
                EndUndoCheckFor(this);

                if (_sel_mod_index >= modSet.BonesModificators.Count) _sel_mod_index = modSet.BonesModificators.Count - 1;


                if (_sel_mod_index > -1)
                {
                    var mod = modSet.BonesModificators[_sel_mod_index];
                    GUILayout.Space(5);

                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                    StartUndoCheck(" :Modificator");

                    mod.DrawHeaderGUI(modSet.BonesModificators, !sectionFocusMode, ref _sel_mod_index);

                    if (modSet.BonesModificators.ContainsIndex(_sel_mod_index))
                    {

                        if (mod.Foldown)
                        {
                            #region Changing Bone

                            if (ADSearchable.IsSetted)
                            {
                                if (_SelectorHelperId == "ModChange")
                                {
                                    mod.Transform = ADSearchable.Get<Transform>();
                                    _SelectorHelperId = "";
                                }
                            }

                            EditorGUILayout.BeginHorizontal();
                            Transform preT = mod.T;
                            Transform newT = (Transform)EditorGUILayout.ObjectField("Modify:", mod.T, typeof(Transform), true);
                            if (preT != newT) { mod.SetBoneTransform(newT); }

                            if (DropdownButton("Change Bone to be modified by Modificator"))
                            {
                                _SelectorHelperId = "ModChange";

                                if (latestAnimator.IsHuman())
                                    ShowHumanoidBonesSelector("Choose Your Character Model Bone", latestAnimator.GetAnimator(), rect, S.GetNonHumanoidBonesList, true, true, true, "Humanoid Bones/", "Other Bones/");
                                else
                                    ShowBonesSelector("Choose Your Character Model Bone", S.GetAllArmatureBonesList, rect);
                            }

                            EditorGUILayout.EndHorizontal();

                            #endregion

                        }

                        mod.DrawTopGUI(animationProgressForEval, _anim_MainSet, _sel_mod_index);
                        mod.DrawParamsGUI(animationProgressForEval, S);
                    }

                    EndUndoCheck();

                    GUILayout.Space(4);
                    EditorGUILayout.EndVertical();

                    GUILayout.Space(5);
                }
                else
                {
                    GUILayout.Space(5);
                    EditorGUILayout.HelpBox("No Modificator Selected", MessageType.Info);
                    GUILayout.Space(5);
                }


                #endregion

            }




            if (sectionFocusMode)
            {
                if (Get)
                {
                    GUILayout.Space(3);
                    EditorGUILayout.BeginHorizontal();
                    DrawPlaybackStopButton();
                    DrawPlaybackButton();
                    GUILayout.Space(5);
                    DrawPlaybackTimeSlider();
                    EditorGUILayout.EndHorizontal();
                    GUILayout.Space(5);
                }
            }

            EditorGUILayout.EndVertical();

            Modificators_DrawTooltipField();

            EditorGUILayout.BeginVertical(); // To Avoid error for ending vertical

            // Proceeding Removing
            for (int i = modSet.BonesModificators.Count - 1; i >= 0; i--)
                if (modSet.BonesModificators[i].RemoveMe)
                    modSet.BonesModificators.RemoveAt(i);

        }

        #endregion


        #region Gizmos Related

        void _Gizmos_ModsCategory()
        {

            if (_sel_mod_index != -1)
                if (editedModSet != null)
                    if (editedModSet.BonesModificators.ContainsIndex(_sel_mod_index, true))
                    {
                        Handles.color = new Color(0.4f, 0.4f, 0.8f + timeSin01 * 0.2f, 0.8f + timeSin01 * 0.2f);

                        var mod = editedModSet.BonesModificators[_sel_mod_index];
                        mod.DrawGizmos(1f + timeSin01 * 0.5f);


                        // Local position gizmo handle
                        if (mod.Type == ADClipSettings_Modificators.ModificatorSet.EModification.LookAtPosition)
                        {
                            if (mod.alignTo == null)
                            {
                                Vector3 prePos = latestAnimator.transform.TransformPoint(mod.PositionValue);
                                Vector3 newPos = ADHandles.PositionHandle(prePos, Quaternion.identity, 0.1f);
                                if (Vector3.Distance(prePos, newPos) > 0.001f)
                                {
                                    mod.PositionValue = latestAnimator.transform.InverseTransformPoint(newPos);
                                }

                                if (mod.Transform) Handles.DrawDottedLine(mod.Transform.position, prePos, 2f);

                            }
                            else
                            {
                                if (mod.Transform) Handles.DrawDottedLine(mod.Transform.position, mod.alignTo.position, 2f);
                            }
                        }
                        else if (mod.Type == ADClipSettings_Modificators.ModificatorSet.EModification.AdditiveRotation)
                        {

                            if (mod.Transform)
                            {

                                if (Event.current.type == EventType.MouseDown)
                                {
                                    if (_modAdditiveRotStartAngles == null)
                                    {
                                        _modAdditiveRotStartAngles = mod.RotationValue;
                                    }
                                }

                                Quaternion preRot = Quaternion.Euler(mod.RotationValue);// (_modAdditiveRotStartAngles == null ? mod.Transform.rotation : _modAdditiveRotStartAngles.Value) * Quaternion.Euler(mod.RotationValue);

                                float boneLength = 0.1f; // Helper scale for rotation handle
                                if (mod.Transform.parent) boneLength = Vector3.Distance(mod.Transform.position, mod.Transform.parent.position) * 1.0f;

                                bool wasUp = false;
                                if (Event.current.type == EventType.MouseUp) wasUp = true;

                                Color preC = Handles.color;
                                Handles.color = new Color(preC.r, preC.g, preC.b, preC.a * 0.7f);
                                Quaternion newRot = ADHandles.RotationHandle(preRot, mod.Transform.position, Mathf.Max(0.125f, boneLength));
                                Handles.color = new Color(preC.r, preC.g, preC.b, preC.a * 0.7f);

                                if (_modAdditiveRotStartAngles != null)
                                {
                                    float diff = Quaternion.Angle(Quaternion.Euler(_modAdditiveRotStartAngles.Value), newRot);

                                    if (diff > 0.5f)
                                    {
                                        mod.RotationValue = ADMath.WrapVector(newRot.eulerAngles);
                                        //mod.RotationValue = (ADMath.QToLocal(_modAdditiveRotStartAngles.Value, newRot).eulerAngles);
                                        //mod.RotationValue = ADMath.WrapVector( ADAnimationGenerateUtils.EnsureQuaternionContinuity(_modAdditiveRotStartModRot, ADMath.QToLocal(_modAdditiveRotStartAngles.Value, newRot)).eulerAngles);

                                        if (Event.current.type == EventType.Used)
                                            if (wasUp)
                                            {
                                                _modAdditiveRotStartAngles = null;
                                            }
                                    }
                                }
                            }

                        }

                    }


        }

        Vector3? _modAdditiveRotStartAngles = null;

        #endregion


        #region Update Loop Related

        void _Update_ModsCategory()
        {

            Modificators_UpdateTooltips();

        }

        #endregion


        #region Tip Field


        float _tip_mods_alpha = 0f;
        string _tip_mods = "";
        float _tip_mods_elapsed = -4f;
        int _tip_mods_index = 0;

        void Modificators_DrawTooltipField()
        {
            if (_tip_mods_alpha > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, _tip_mods_alpha);
                EditorGUILayout.LabelField(_tip_mods, EditorStyles.centeredGreyMiniLabel, GUILayout.Height(30));
                GUI.color = preGuiC;
            }
            else
                EditorGUILayout.LabelField(" ", EditorStyles.centeredGreyMiniLabel, GUILayout.Height(30));
        }


        void Modificators_UpdateTooltips()
        {
            _tip_mods_elapsed += dt;

            if (_tip_mods == "") Tooltip_CheckModificatorsText();

            if (_tip_mods_elapsed > 0f)
            {
                if (_tip_mods_elapsed < 8f)
                {
                    _tip_mods_alpha = Mathf.Lerp(_tip_mods_alpha, 1f, dt * 3f);
                }
                else
                {
                    _tip_mods_alpha = Mathf.Lerp(_tip_mods_alpha, -0.05f, dt * 6f);
                }

                if (_tip_mods_elapsed > 16f)
                {
                    _tip_mods_elapsed = -4f;
                    _tip_mods_alpha = 0f;
                    Tooltip_CheckModificatorsText();
                }
            }
        }

        void Tooltip_CheckModificatorsText()
        {
            if (_tip_mods_index == 0) _tip_mods = "You can add multiple modifiers to a single bone";
            else if (_tip_mods_index == 1) _tip_mods = "Bone modifiers target single bones rather than whole limbs";
            else if (_tip_mods_index == 2) _tip_mods = "You can add a modifier to the root bone to create root motion";
            else if (_tip_mods_index == 3) _tip_mods = "Right-click a category button to toggle Focus Mode";
            else if (_tip_mods_index == 4) _tip_mods = "If you have trouble getting a pose to loop,\nuse a curve to fade effects at the start and end of the clip";
            else if (_tip_mods_index == 5) _tip_mods = "The effect of each rotation axis depends on the rig setup\nTry larger X/Y/Z values to see how your model reacts";

            _tip_mods_index += 1;
            if (_tip_mods_index == 6) _tip_mods_index = 0;
        }

        #endregion


    }

}