using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {


        #region GUI Related

        [SerializeField] int _sel_morph_index = -1;
        public static ADClipSettings_Morphing MorphSettingsCopyFrom = null;

        private AnimationDesignerSave morphClipCacheSave;
        internal readonly System.Collections.Generic.List<AnimationClip> MorphEmbeddedClips = new System.Collections.Generic.List<AnimationClip>();

        /// <summary> Invalidate clip choices without loading assets while drawing the designer </summary>
        private void InvalidateMorphClipCache()
        {
            morphClipCacheSave = null;
            MorphEmbeddedClips.Clear();
        }

        /// <summary> Load embedded clip choices only when their selection menu is opened </summary>
        internal System.Collections.Generic.List<AnimationClip> GetMorphEmbeddedClips(bool refresh = false)
        {
            if (refresh || morphClipCacheSave != S) RefreshMorphClipCache();

            return MorphEmbeddedClips;
        }

        private void AddMorphClipReference(AnimationClip clip, string savePath, System.Collections.Generic.HashSet<AnimationClip> seen)
        {
            if (!clip) return;
            if (!seen.Add(clip)) return;

            bool embedded = !string.IsNullOrEmpty(savePath) && AssetDatabase.GetAssetPath(clip) == savePath;
            bool hidden = (clip.hideFlags & HideFlags.HideInHierarchy) != 0;

            if (embedded || hidden) MorphEmbeddedClips.Add(clip);
        }

        private void CollectMorphClipReferences<T>(System.Collections.Generic.List<T> settings, string savePath, System.Collections.Generic.HashSet<AnimationClip> seen) where T : class, IADSettings
        {
            if (settings == null) return;

            foreach (T setup in settings)
            {
                if (setup == null) continue;

                AddMorphClipReference(setup.SettingsForClip, savePath, seen);
            }
        }

        /// <summary> Gather clip references without traversing serialized animation keys or curve data </summary>
        private void RefreshMorphClipCache()
        {
            MorphEmbeddedClips.Clear();
            morphClipCacheSave = S;

            if (!S) return;

            string path = AssetDatabase.GetAssetPath(S);
            var seen = new System.Collections.Generic.HashSet<AnimationClip>();

            if (!string.IsNullOrEmpty(path))
            {
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    AddMorphClipReference(asset as AnimationClip, path, seen);
            }

            if (S.EmptyClips != null)
            {
                foreach (AnimationDesignerSave.EmptyClip entry in S.EmptyClips)
                {
                    if (entry == null) continue;

                    AddMorphClipReference(entry.Clip, path, seen);
                }
            }

            CollectMorphClipReferences(S.MainSetupsForClips, path, seen);
            CollectMorphClipReferences(S.ElasticnessSetupsForClips, path, seen);
            CollectMorphClipReferences(S.IKSetupsForClips, path, seen);
            CollectMorphClipReferences(S.ModificatorsSetupsForClips, path, seen);
            CollectMorphClipReferences(S.MorphingSetupsForClips, path, seen);
            CollectMorphClipReferences(S.CustomModuleSetupsForClips, path, seen);

            foreach (ADClipSettings_Morphing setup in S.MorphingSetupsForClips)
            {
                if (setup == null) continue;

                foreach (ADClipSettings_Morphing.MorphingSet morph in setup.Morphs)
                {
                    if (morph == null) continue;

                    AddMorphClipReference(morph.MorphWithClip, path, seen);
                }
            }

            foreach (ADClipSettings_CustomModules setup in S.CustomModuleSetupsForClips)
            {
                if (setup == null) continue;

                foreach (ADClipSettings_CustomModules.CustomModuleSet module in setup.CustomModules)
                {
                    if (module == null) continue;
                    if (module.ModuleVariables == null) continue;

                    foreach (ADVariable variable in module.ModuleVariables)
                    {
                        if (variable == null) continue;

                        AddMorphClipReference(variable.GetUnityObjRef() as AnimationClip, path, seen);
                    }
                }
            }

            MorphEmbeddedClips.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));
        }

        [System.NonSerialized] private string copiedMorphSettings;

        /// <summary> Show copy, paste and reset actions for a morph </summary>
        private void ShowMorphSettingsMenu(ADClipSettings_Morphing setup, ADClipSettings_Morphing.MorphingSet target)
        {
            AnimationDesignerSave save = S;

            if (!save) return;
            if (target == null) return;

            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Copy settings"), false, () =>
            {
                copiedMorphSettings = JsonUtility.ToJson(target);
            });

            if (string.IsNullOrEmpty(copiedMorphSettings)) menu.AddDisabledItem(new GUIContent("Paste settings"));
            else
            {
                menu.AddItem(new GUIContent("Paste settings"), false, () =>
                {
                    ApplyMorphSettings(save, setup, target, false);
                });
            }

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Reset settings"), false, () =>
            {
                ApplyMorphSettings(save, setup, target, true);
            });

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Duplicate"), false, () => DuplicateClipElement(save, save.MorphingSetupsForClips, setup, setup.Morphs, target, ref _sel_morph_index, (item, index) => item.Index = index, "Duplicate Morph"));
            menu.AddItem(new GUIContent("Remove"), false, () =>
            {
                if (!save) return;
                if (S != save) return;

                int index = setup.Morphs.IndexOf(target);

                if (index < 0) return;

                if (EnableUndo) Undo.RecordObject(save, "Remove Morph");

                setup.Morphs.RemoveAt(index);

                if (_sel_morph_index == index) _sel_morph_index = Mathf.Min(index, setup.Morphs.Count - 1);
                else if (_sel_morph_index > index) _sel_morph_index--;

                for (int i = 0; i < setup.Morphs.Count; i++) setup.Morphs[i].Index = i;

                save._SetDirty();
                CheckComponentsInitialization(true);
                SampleCurrentAnimation();
                Repaint();
                SceneView.RepaintAll();
            });

            menu.ShowAsContext();
        }

        /// <summary> Apply independent morph settings while retaining the destination name and assigned clip </summary>
        private void ApplyMorphSettings(AnimationDesignerSave save, ADClipSettings_Morphing setup, ADClipSettings_Morphing.MorphingSet target, bool reset)
        {
            if (!save) return;
            if (S != save) return;

            int index = setup.Morphs.IndexOf(target);

            if (index < 0) return;

            ADClipSettings_Morphing.MorphingSet replacement = new ADClipSettings_Morphing.MorphingSet();

            if (!reset) JsonUtility.FromJsonOverwrite(copiedMorphSettings, replacement);

            replacement.MorphName = target.MorphName;
            replacement.Index = target.Index;
            replacement.Foldown = target.Foldown;

            if (reset || target.MorphWithClip) replacement.MorphWithClip = target.MorphWithClip;

            replacement.RefreshLimbs(save);
            replacement.Refresh(_anim_MainSet);

            if (EnableUndo) Undo.RecordObject(save, reset ? "Reset Morph Settings" : "Paste Morph Settings");

            setup.Morphs[index] = replacement;

            save._SetDirty();
            CheckComponentsInitialization(true);
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }

        void DrawMorphingTab()
        {
            if (isReady == false) { EditorGUILayout.HelpBox("First prepare Armature", MessageType.Info); return; }

            if (TargetClip == null)
            {
                EditorGUILayout.HelpBox("Animation Clip is required", MessageType.Info);
                return;
            }

            if (S.Limbs.Count == 0)
            {
                EditorGUILayout.HelpBox("Morphs requires prepared limbs! Go to setup tab.", MessageType.Info);
                return;
            }

            GUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();

            _anim_MainSet.TurnOnMorphs = EditorGUILayout.Toggle(_anim_MainSet.TurnOnMorphs, GUILayout.Width(24));
            if (_anim_MainSet.TurnOnMorphs == false) GUI.enabled = false;

            EditorGUIUtility.labelWidth = 162;
            DrawTargetClipField("Morphs Configuration For: ", true);
            EditorGUIUtility.labelWidth = 0;

            ADClipSettings_Morphing setup = S.GetSetupForClip(S.MorphingSetupsForClips, TargetClip, SelectedSetupHash);

            #region Copy Paste Buttons

            Color preBG = GUI.backgroundColor;
            #endregion

            EditorGUILayout.EndHorizontal();


            _LimbsRefresh();

            ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 8, 0.975f);
            GUILayout.Space(6);



            if (_anim_MainSet.TurnOnMorphs == true)
            {
                if (setup.Morphs.Count == 0)
                {
                    EditorGUILayout.HelpBox("No Morphs! add first morph to see more settings!", MessageType.Info);
                }
                else
                {

                    #region Refresh Indexes

                    for (int i = 0; i < setup.Morphs.Count; i++)
                    {
                        setup.Morphs[i].Index = i;
                    }

                    #endregion

                    StartUndoCheckFor(this, " :Morph Select");
                    DrawSelectorGUI(setup.Morphs, ref _sel_morph_index, 18, position.width - 22, onRightClick: morph => ShowMorphSettingsMenu(setup, morph));
                    EndUndoCheckFor(this);

                    GUILayout.Space(5);


                    if (_sel_morph_index >= setup.Morphs.Count) _sel_morph_index = setup.Morphs.Count - 1;

                    if (_sel_morph_index > -1)
                    {
                        var mod = setup.Morphs[_sel_morph_index];
                        GUILayout.Space(5);

                        EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                        StartUndoCheck(": Morphs");

                        mod.DrawHeaderGUI(setup.Morphs, !sectionFocusMode, ref _sel_morph_index);

                        if (setup.Morphs.ContainsIndex(_sel_morph_index))
                        {

                            if (mod.Foldown)
                            {
                                #region Changing Bone

                                //if (ADSearchable.IsSetted)
                                //{
                                //    if (_SelectorHelperId == "ModChange")
                                //    {
                                //        mod.Transform = ADSearchable.Get<Transform>();
                                //        _SelectorHelperId = "";
                                //    }
                                //}

                                //EditorGUILayout.BeginHorizontal();
                                //Transform preT = mod.T;
                                //Transform newT = (Transform)EditorGUILayout.ObjectField("Modify:", mod.T, typeof(Transform), true);
                                //if (preT != newT) { mod.SetBoneTransform(newT); }

                                //if (DropdownButton("Change Bone to be modified by Modificator"))
                                //{
                                //    _SelectorHelperId = "ModChange";

                                //    if (latestAnimator.IsHuman())
                                //        ShowHumanoidBonesSelector("Choose Your Character Model Bone", latestAnimator.GetAnimator(), rect, S.GetNonHumanoidBonesList, false, false, false, "Humanoid Bones/", "Other Bones/");
                                //    else
                                //        ShowBonesSelector("Choose Your Character Model Bone", S.GetAllArmatureBonesList, rect);
                                //}

                                //EditorGUILayout.EndHorizontal();

                                #endregion

                            }

                            mod.DrawTopGUI(animationProgress, _anim_MainSet, _sel_morph_index);
                            mod.DrawParamsGUI(animationProgress, S);
                        }

                        EndUndoCheck();

                        GUILayout.Space(4);
                        EditorGUILayout.EndVertical();

                        GUILayout.Space(5);
                    }
                    else
                    {
                        GUILayout.Space(5);
                        EditorGUILayout.HelpBox("No Morph Selected", MessageType.Info);
                        GUILayout.Space(5);
                    }
                }

            }
            else
            {
                EditorGUILayout.HelpBox("Morphing is turned Off!", MessageType.None);
                GUILayout.Space(5);
            }



            EditorGUILayout.EndVertical();

            if (_anim_MainSet.TurnOnMorphs)
            {
                GUILayout.Space(5);
                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(0.3f, 1f, 0.3f, 1f);
                if (GUILayout.Button(" +  Add New Morph  + ", ADGUIResources.ButtonStyle, GUILayout.Height(18)))
                {
                    setup.Morphs.Add(new ADClipSettings_Morphing.MorphingSet(true, "Morph " + setup.Morphs.Count, setup.Morphs.Count));

                    _sel_morph_index = setup.Morphs.Count - 1;
                }
                GUI.backgroundColor = preBG;
                GUILayout.EndHorizontal();
                GUILayout.Space(5);
            }

            IK_DrawTooltipField();

            EditorGUILayout.BeginVertical(); // To Avoid error for ending vertical

            // Proceeding Removing
            for (int i = setup.Morphs.Count - 1; i >= 0; i--)
                if (setup.Morphs[i].RemoveMe)
                    setup.Morphs.RemoveAt(i);
        }


        #endregion


        #region Gizmos Related

        void _Gizmos_MorphingCategory()
        {

        }

        #endregion


        #region Update Loop Related

        void _Update_MorphingCategory()
        {

        }

        #endregion


    }

}
