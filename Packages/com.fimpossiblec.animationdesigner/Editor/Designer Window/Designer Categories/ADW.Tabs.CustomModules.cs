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

        int _sel_cmodule_index = -1;
        [NonSerialized] ADClipSettings_CustomModules editedCModuleSet;

        [NonSerialized] private List<ADVariable> copiedModuleVariables;

        /// <summary> Show value copying actions without replacing the module or its variable definitions </summary>
        private void ShowModuleVariablesMenu(ADClipSettings_CustomModules setup, ADClipSettings_CustomModules.CustomModuleSet target)
        {
            AnimationDesignerSave save = S;

            if (!save) return;
            if (target == null) return;

            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Copy variables"), false, () =>
            {
                copiedModuleVariables = new List<ADVariable>();

                if (target.ModuleVariables == null) return;

                foreach (ADVariable variable in target.ModuleVariables)
                {
                    if (variable == null) continue;

                    copiedModuleVariables.Add(variable.Copy());
                }
            });

            bool hasMatch = false;

            if (copiedModuleVariables != null && target.ModuleVariables != null)
            {
                foreach (ADVariable destination in target.ModuleVariables)
                {
                    if (destination == null) continue;

                    foreach (ADVariable source in copiedModuleVariables)
                    {
                        if (!destination.CanPasteValueFrom(source)) continue;

                        hasMatch = true;
                        break;
                    }

                    if (hasMatch) break;
                }
            }

            if (!hasMatch) menu.AddDisabledItem(new GUIContent("Paste matching variables"));
            else
            {
                menu.AddItem(new GUIContent("Paste matching variables"), false, () =>
                {
                    if (!save) return;
                    if (S != save) return;
                    if (!setup.CustomModules.Contains(target)) return;
                    if (target.ModuleVariables == null) return;
                    if (copiedModuleVariables == null) return;

                    var clips = new HashSet<AnimationClip>();

                    target.CollectModuleClips(clips);
                    Undo.RegisterCompleteObjectUndo(save, "Paste Matching Module Variables");

                    foreach (ADVariable destination in target.ModuleVariables)
                    {
                        if (destination == null) continue;

                        foreach (ADVariable source in copiedModuleVariables)
                        {
                            if (destination.PasteMatchingValueFrom(source)) break;
                        }
                    }

                    save.RemoveUnusedModuleClips(clips);

                    save._SetDirty();
                    CheckComponentsInitialization(true);
                    SampleCurrentAnimation();
                    Repaint();
                    SceneView.RepaintAll();
                });
            }

            menu.AddSeparator("");
            int targetIndex = setup.CustomModules.IndexOf(target);

            if (targetIndex >= 0 && targetIndex < setup.CustomModules.Count - 1) menu.AddItem(new GUIContent("Move right in order"), false, () => MoveCustomModule(save, setup, target, 1));
            else menu.AddDisabledItem(new GUIContent("Move right in order"));

            if (targetIndex > 0) menu.AddItem(new GUIContent("Move left in order"), false, () => MoveCustomModule(save, setup, target, -1));
            else menu.AddDisabledItem(new GUIContent("Move left in order"));

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Duplicate"), false, () => DuplicateClipElement(save, save.CustomModuleSetupsForClips, setup, setup.CustomModules, target, ref _sel_cmodule_index, (item, index) => item.Index = index, "Duplicate Module"));
            menu.AddItem(new GUIContent("Remove"), false, () =>
            {
                if (!save) return;
                if (S != save) return;

                int index = setup.CustomModules.IndexOf(target);

                if (index < 0) return;

                setup.RemoveModule(save, index);

                if (_sel_cmodule_index == index) _sel_cmodule_index = Mathf.Min(index, setup.CustomModules.Count - 1);
                else if (_sel_cmodule_index > index) _sel_cmodule_index--;

                for (int i = 0; i < setup.CustomModules.Count; i++) setup.CustomModules[i].Index = i;
                CheckComponentsInitialization(true);
                SampleCurrentAnimation();
                Repaint();
                SceneView.RepaintAll();
            });

            menu.ShowAsContext();
        }

        /// <summary> Move a module by one position while preserving the selected item </summary>
        private void MoveCustomModule(AnimationDesignerSave save, ADClipSettings_CustomModules setup, ADClipSettings_CustomModules.CustomModuleSet target, int direction)
        {
            if (!save) return;
            if (S != save) return;
            if (editedCModuleSet != setup) return;

            int index = setup.CustomModules.IndexOf(target);
            int destination = index + direction;

            if (index < 0) return;
            if (destination < 0) return;
            if (destination >= setup.CustomModules.Count) return;

            if (EnableUndo) Undo.RecordObject(save, "Reorder Module");

            setup.CustomModules[index] = setup.CustomModules[destination];
            setup.CustomModules[destination] = target;

            if (_sel_cmodule_index == index) _sel_cmodule_index = destination;
            else if (_sel_cmodule_index == destination) _sel_cmodule_index = index;

            for (int i = 0; i < setup.CustomModules.Count; i++) setup.CustomModules[i].Index = i;

            save._SetDirty();
            CheckComponentsInitialization(true);
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }

        public bool IsExportingAnimation => isBaking || exportingPreviewOrigin;

        /// <summary> Whether the module inspector is active and available for temporary pose previews </summary>
        public bool IsCustomModulePreviewActive(ADClipSettings_CustomModules.CustomModuleSet set)
        {
            if (IsExportingAnimation) return false;
            if (!IsVisible) return false;
            if (!isReady) return false;
            if (Category != ECategory.Custom) return false;
            if (debugTabFoldout || !updateDesigner) return false;
            if (editedCModuleSet == null) return false;
            if (!S) return false;
            if (!S.CustomModuleSetupsForClips.Contains(editedCModuleSet)) return false;
            if (editedCModuleSet.SettingsForClip != TargetClip) return false;
            if (editedCModuleSet.SetIDHash != SelectedSetupHash) return false;
            if (_sel_cmodule_index < 0) return false;
            if (_sel_cmodule_index >= editedCModuleSet.CustomModules.Count) return false;

            return editedCModuleSet.CustomModules[_sel_cmodule_index] == set;
        }

        void DrawCustomModulesTab()
        {

            if (isReady == false) { EditorGUILayout.HelpBox("First prepare Armature", MessageType.Info); return; }
            if (TargetClip == null) { EditorGUILayout.HelpBox("No AnimationClip to work on!", MessageType.Info); return; }

            GUILayout.Space(3);
            ADClipSettings_CustomModules cModule = S.GetSetupForClip(S.CustomModuleSetupsForClips, TargetClip, SelectedSetupHash);
            editedCModuleSet = cModule;

            #region Undo Support
            if (CanStartUndoCheck()) Undo.RecordObject(S, "Edit Extra Modules");
            #endregion


            #region Top GUI View 

            GUILayout.Space(3);
            EditorGUILayout.BeginHorizontal();

            _anim_MainSet.TurnOnModules = EditorGUILayout.Toggle(_anim_MainSet.TurnOnModules, GUILayout.Width(24));
            if (_anim_MainSet.TurnOnModules == false) GUI.enabled = false;

            DrawTargetClipField("Custom Modules For:", true);





            EditorGUILayout.EndHorizontal();

            //GUILayout.Space(4);
            //AnimationDesignerWindow.GUIDrawFloatPercentage(ref cModule.AllModulesBlend, new GUIContent("All Modules Blend"), 6);
            ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 7, 0.975f);

            if (cModule.CustomModules.Count == 0) GUI.backgroundColor = preGuiC;


            #endregion


            if (cModule.CustomModules.Count == 0)
            {
                EditorGUILayout.HelpBox("No Selected Modules for '" + TargetClip.name + "' animation clip yet!", MessageType.Info);
            }
            else
            {
                #region Refresh Indexes

                for (int i = 0; i < cModule.CustomModules.Count; i++)
                {
                    cModule.CustomModules[i].Index = i;
                }

                #endregion

                DrawSelectorGUI(cModule.CustomModules, ref _sel_cmodule_index, 18, position.width - 22, -1, true, onRightClick: module => ShowModuleVariablesMenu(cModule, module), onAdd: () => ShowAddModuleMenu(cModule));

                if (_sel_cmodule_index >= cModule.CustomModules.Count) _sel_cmodule_index = cModule.CustomModules.Count - 1;

                // Selecting module
                if (_sel_cmodule_index > -1)
                {
                    var moduleIns = cModule.CustomModules[_sel_cmodule_index];
                    moduleIns.CheckInitialization(S);

                    GUILayout.Space(5);

                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                    if (moduleIns.ModuleReference)
                    {
                        #region Undo Support
                        if (CanStartUndoCheck()) Undo.RecordObject(moduleIns.ModuleReference, "Edit Extra Module Settings");
                        #endregion

                        moduleIns.Processor.baseSerializedObject.Update();
                    }

                    EditorGUI.BeginChangeCheck();

                    moduleIns.DrawHeaderGUI(this);

                    moduleIns.DrawTopGUI(animationProgress);

                    moduleIns.DrawParamsGUI(animationProgress, _anim_MainSet, S, cModule);

                    if (EditorGUI.EndChangeCheck())
                    {
                        S._SetDirty();

                        if (moduleIns.ModuleReference)
                        {
                            moduleIns.Processor.baseSerializedObject.ApplyModifiedProperties();

                            moduleIns.SaveProcessorProperties();
                        }
                    }

                    GUILayout.Space(4);
                    EditorGUILayout.EndVertical();

                    GUILayout.Space(5);
                }
                else
                {
                    GUILayout.Space(5);
                    EditorGUILayout.HelpBox("No Module Selected", MessageType.Info);
                    GUILayout.Space(5);
                }

            }

            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(); // To Avoid error for ending vertical

            // Proceeding Removing
            for (int i = cModule.CustomModules.Count - 1; i >= 0; i--)
            {
                if (!cModule.CustomModules[i].RemoveMe) continue;

                cModule.RemoveModule(S, i);
            }


            GUILayout.Space(10);

            EditorGUILayout.BeginHorizontal();
            GUIContent c = new GUIContent(" +  Add Module  + ");
            Color previousBackground = GUI.backgroundColor;
            var rect = GUILayoutUtility.GetRect(c, EditorStyles.miniButton);
            rect.height = 22;


            #region Module Add Button 

            if (cModule.CustomModules.Count == 0) GUI.backgroundColor = Color.green;

            bool addClicked = GUI.Button(rect, c);
            GUI.backgroundColor = previousBackground;
            GUILayout.Space(5);

            if (addClicked) ShowAddModuleMenu(cModule);

            #endregion

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(9);
            CustomModules_DrawTooltipField();

        }

        void ShowAddModuleMenu(ADClipSettings_CustomModules setup)
        {
            AnimationDesignerSave save = S;
            AnimationClip clip = TargetClip;
            int setupHash = SelectedSetupHash;

            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Add Empty Field"), false, () => QueueAddModule(null));
            menu.AddSeparator("");

            ADClipSettings_CustomModules.CustomModuleSet.AddQuickSelectionMenuItems(menu, ModuleSetupsDirectory, null, QueueAddModule);

            menu.ShowAsContext();

            void QueueAddModule(ADCustomModuleBase module)
            {
                QueueEditorEvent(() =>
                {
                    if (!save) return;
                    if (S != save) return;
                    if (TargetClip != clip || SelectedSetupHash != setupHash) return;

                    if (!module && !ReferenceEquals(module, null)) return;

                    if (EnableUndo) Undo.RecordObject(save, "Add Module");

                    setup.AddNewModule(save, module);
                    _sel_cmodule_index = setup.CustomModules.Count - 1;

                    Repaint();
                });
            }
        }

        #endregion


        #region Gizmos Related

        void _Gizmos_ModulesCategory()
        {
            if (_sel_cmodule_index != -1)
                if (editedCModuleSet != null)
                    if (editedCModuleSet.CustomModules.ContainsIndex(_sel_cmodule_index, true))
                    {
                        Handles.color = new Color(0.4f, 0.8f + timeSin01 * 0.2f, 0.4f - timeSin01 * 0.1f, 0.8f + timeSin01 * 0.2f);
                        editedCModuleSet.CustomModules[_sel_cmodule_index].DrawSceneHandles(1f + timeSin01 * 0.5f, animationProgress);
                    }

        }

        #endregion


        #region Update Loop Related

        void _Update_ModulesCategory()
        {

            CustomModules_UpdateTooltips();

        }

        #endregion


        #region Tip Field


        float _tip_cmoduls_alpha = 0f;
        string _tip_cmoduls = "";
        float _cmoduls_elapsed = -4f;
        int _tip_cmoduls_index = 0;

        void CustomModules_DrawTooltipField()
        {
            if (_tip_cmoduls_alpha > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, _tip_cmoduls_alpha);
                EditorGUILayout.LabelField(_tip_cmoduls, EditorStyles.centeredGreyMiniLabel, GUILayout.Height(28));
                GUI.color = preGuiC;
            }
            else
                EditorGUILayout.LabelField(" ", EditorStyles.centeredGreyMiniLabel);
        }


        void CustomModules_UpdateTooltips()
        {
            _cmoduls_elapsed += dt;

            if (_tip_cmoduls == "") Tooltip_CheckCustomModulesText();

            if (_cmoduls_elapsed > 0f)
            {
                if (_cmoduls_elapsed < 8f)
                {
                    _tip_cmoduls_alpha = Mathf.Lerp(_tip_cmoduls_alpha, 1f, dt * 3f);
                }
                else
                {
                    _tip_cmoduls_alpha = Mathf.Lerp(_tip_cmoduls_alpha, -0.05f, dt * 6f);
                }

                if (_cmoduls_elapsed > 16f)
                {
                    _cmoduls_elapsed = -4f;
                    _tip_cmoduls_alpha = 0f;
                    Tooltip_CheckCustomModulesText();
                }
            }
        }

        void Tooltip_CheckCustomModulesText()
        {
            if (_tip_cmoduls_index == 0) _tip_cmoduls = "Try using custom modules for extra\nanimation features, or create your own extension!";
            else if (_tip_cmoduls_index == 1) _tip_cmoduls = "Modules like Strafe Creator can turn\na forward walk animation into a strafe animation";

            _tip_cmoduls_index += 1;
            if (_tip_cmoduls_index == 2) _tip_cmoduls_index = 0;
        }

        #endregion

    }
}
