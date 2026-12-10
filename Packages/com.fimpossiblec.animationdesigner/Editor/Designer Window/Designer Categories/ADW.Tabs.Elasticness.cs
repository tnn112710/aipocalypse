using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;

namespace FimpossibleC.AnimationDesigner
{



    public partial class AnimationDesignerWindow : EditorWindow
    {

        #region GUI Related

        [SerializeField] int _sel_elasticLimb = -1;
        public static ADClipSettings_Elasticness ElasticSettingsCopyFrom = null;
        bool displayElasticnessBonesBlending = true;
        bool drawAllElasticnesEval = false;

        [NonSerialized] private ADInlineCurveEditor.FieldState allElasticityCurveEditor;

        [System.NonSerialized] private string copiedElasticityLimbSettings;

        /// <summary> Show copy, paste and reset actions for this limb's Elasticity settings </summary>
        private void ShowElasticityLimbSettingsMenu(ADClipSettings_Elasticness setup, ADArmatureLimb limb)
        {
            AnimationDesignerSave save = S;

            if (!save) return;
            if (limb == null) return;

            ADClipSettings_Elasticness.ElasticnessSet target = setup.GetElasticnessSettingsForLimb(limb, save);
            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Copy settings"), false, () =>
            {
                ADClipSettings_Elasticness.ElasticnessSet snapshot = target.Copy();

                copiedElasticityLimbSettings = JsonUtility.ToJson(snapshot);
            });

            if (string.IsNullOrEmpty(copiedElasticityLimbSettings)) menu.AddDisabledItem(new GUIContent("Paste settings"));
            else
            {
                menu.AddItem(new GUIContent("Paste settings"), false, () =>
                {
                    ApplyElasticityLimbSettings(save, setup, limb, target, false);
                });
            }

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Reset settings"), false, () =>
            {
                ApplyElasticityLimbSettings(save, setup, limb, target, true);
            });

            AddLimbOrderMenu(menu, save, limb);
            menu.ShowAsContext();
        }

        /// <summary> Apply an independent settings copy while retaining the destination limb identity </summary>
        private void ApplyElasticityLimbSettings(AnimationDesignerSave save, ADClipSettings_Elasticness setup, ADArmatureLimb limb, ADClipSettings_Elasticness.ElasticnessSet target, bool reset)
        {
            if (!save) return;
            if (S != save) return;
            if (!save.Limbs.Contains(limb)) return;

            int index = setup.LimbsSets.IndexOf(target);

            if (index < 0) return;

            ADClipSettings_Elasticness.ElasticnessSet replacement = new ADClipSettings_Elasticness.ElasticnessSet();

            if (!reset) JsonUtility.FromJsonOverwrite(copiedElasticityLimbSettings, replacement);

            replacement.ID = target.ID;
            replacement.Index = target.Index;

            if (!reset) replacement.EnsureBoneBlendOverrides(limb.Bones, true);

            if (EnableUndo) Undo.RecordObject(save, reset ? "Reset Elasticity Limb Settings" : "Paste Elasticity Limb Settings");

            setup.LimbsSets[index] = replacement;

            save._SetDirty();
            CheckComponentsInitialization(true);
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }

        void DrawElasticnessTab()
        {
            if (isReady == false) { EditorGUILayout.HelpBox("First prepare Armature", MessageType.Info); return; }

            if (TargetClip == null)
            {
                EditorGUILayout.HelpBox("Animation Clip is required", MessageType.Info);
                return;
            }

            bool previousEnabled = GUI.enabled;

            ADClipSettings_Elasticness setup = S.GetSetupForClip(S.ElasticnessSetupsForClips, TargetClip, SelectedSetupHash);

            #region Clip Header

            GUILayout.Space(6);

            EditorGUILayout.BeginHorizontal();

            _anim_MainSet.TurnOnElasticness = EditorGUILayout.Toggle(_anim_MainSet.TurnOnElasticness, GUILayout.Width(24));

            if (_anim_MainSet.TurnOnElasticness == false) GUI.enabled = false;

            if (DrawTargetClipField(ADGUIResources.GetFoldSimbol(drawAllElasticnesEval, true) + "  Elasticity Set For:", true)) drawAllElasticnesEval = !drawAllElasticnesEval;

            #endregion

            EditorGUILayout.EndHorizontal();


            if (drawAllElasticnesEval)
            {
                if (allElasticityCurveEditor == null) allElasticityCurveEditor = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };

                UnityEngine.Object undoTarget = EnableUndo ? S : null;
                float snap = KeyframeMode ? NormalizedKeyframeInterval : 0f;

                if (ADInlineCurveEditor.DrawField(ref _anim_MainSet.ElasticnessEvaluation, allElasticityCurveEditor, new GUIContent("All Elasticity Blend:"), new Rect(0f, 0f, 1f, 1f), animationProgress, snap, undoTarget: undoTarget, owner: this, onScrub: PreviewAnimationProgress, labelWidth: 150f))
                {
                    if (S) S._SetDirty();

                    SampleCurrentAnimation();
                    Repaint();
                    SceneView.RepaintAll();
                }
            }

            ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 14, 0.975f);

            _LimbsRefresh();

            //if (sectionFocusMode)
            //{
            //    GUILayout.Space(5);
            //    EditorGUILayout.LabelField(new GUIContent("Limbs Elasticness", "Add elasticness effect to the limbs of animated character"), ADGUIResources.HeaderStyleBig);
            //    GUILayout.Space(3);
            //}

            GUILayout.Space(5);

            if (_anim_MainSet.TurnOnElasticness == false)
            {
                EditorGUILayout.HelpBox("Elasticness Turned Off", MessageType.None);
                GUILayout.Space(5);
            }
            else
            {

                #region Refresh Coloring

                for (int i = 0; i < S.Limbs.Count; i++)
                {
                    var settings = setup.GetElasticnessSettingsForLimb(S.Limbs[i], S);

                    if (settings.Enabled == false)
                        S.Limbs[i].GizmosBlend = 0.0f;
                    else
                        S.Limbs[i].GizmosBlend = settings.Blend;
                }

                #endregion
                

                StartUndoCheckFor(this, ": Elasticness Limbs");
                DrawSelectorGUI(S.Limbs, ref _sel_elasticLimb, 18, position.width - 22, onRightClick: limb => ShowElasticityLimbSettingsMenu(setup, limb));
                EndUndoCheckFor(this);

                if (_sel_elasticLimb > -1 && Limbs.ContainsIndex(_sel_elasticLimb, true))
                {
                    var selectedLimb = Limbs[_sel_elasticLimb];
                    var settings = setup.GetElasticnessSettingsForLimb(selectedLimb, S);
                    GUILayout.Space(5);

                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);


                    StartUndoCheck(" :Elasticness");


                    DrawNullTweakGUI(selectedLimb, _sel_elasticLimb);

                    settings.DrawTopGUI(selectedLimb.GetName, ShowModifierGizmos ? settings.BlendEvaluation.EvaluateWithTimeOffset(animationProgress) : float.NaN);


                    #region Curve progress bar

                    float ghostMul = 0f;

                    // Value Ghost
                    if (ShowModifierGizmos)
                    {
                        ghostMul = settings.Blend * settings.BlendEvaluation.EvaluateWithTimeOffset(animationProgress);

                    }

                    #endregion


                    GUILayout.Space(6);
                    ADInspectorGUI.DrawUILine(0.5f, 0.3f, 1, 20, 0.975f);

                    settings.DrawParamsGUI(ghostMul);

                    GUILayout.Space(8);
                    ADInspectorGUI.DrawUILine(0.5f, 0.3f, 1, 18, 0.975f);


                    #region Individual Limb Bones Blendings


                    float narr = position.width * 0.06f;
                    if (position.width < 420) narr = 0f;

                    //GUILayout.Space(-4);

                    string ff = ADGUIResources.GetFoldSimbol(displayElasticnessBonesBlending, false);

                    EditorGUILayout.BeginHorizontal();

                    if (GUILayout.Button(ff + "   Individual Limb Bones Blending   " + ff, ADGUIResources.HeaderStyle, GUILayout.MinWidth(0f)))
                    {
                        displayElasticnessBonesBlending = !displayElasticnessBonesBlending;
                    }

                    EditorGUI.BeginChangeCheck();
                    settings.OverrideBoneBlending = GUILayout.Toggle(settings.OverrideBoneBlending, new GUIContent(" Override", "Override value below just for the current animation clip"), GUILayout.Width(84f));

                    if (EditorGUI.EndChangeCheck()) S._SetDirty();

                    EditorGUILayout.EndHorizontal();

                    if (settings.OverrideBoneBlending) settings.EnsureBoneBlendOverrides(selectedLimb.Bones);

                    if (displayElasticnessBonesBlending)
                    {
                        GUILayout.Space(4);
                        string blendScope = settings.OverrideBoneBlending ? "Limb Bones Blends Below Apply To This Animation Clip Design" : "Limb Bones Blends Below Are Global For All Animation Clips";
                        EditorGUILayout.LabelField(blendScope, EditorStyles.centeredGreyMiniLabel);
                        GUILayout.Space(4);

                        GUIContent gc_b = new GUIContent(ADGUIResources.Tex_Bone, "Elastic effect blend for individual bones");

                        for (int l = 0; l < selectedLimb.Bones.Count; l++)
                        {
                            var bone = selectedLimb.Bones[l];

                            EditorGUILayout.BeginHorizontal();
                            GUILayout.Space(narr);

                            if (bone.T) if (GUILayout.Button(gc_b, EditorStyles.label, GUILayout.Width(18)))
                                { EditorGUIUtility.PingObject(bone.T); }

                            GUILayout.Space(6);

                            EditorGUILayout.LabelField("Blend for " + bone.BoneName, GUILayout.Width(144));
                            GUILayout.Space(8);
                            EditorGUI.BeginChangeCheck();
                            float boneBlend = ADFields.Slider(settings.GetBoneBlend(l, bone), 0f, 1f);

                            if (EditorGUI.EndChangeCheck())
                            {
                                if (settings.OverrideBoneBlending)
                                {
                                    settings.BoneBlendOverrides[l] = boneBlend;
                                }
                                else
                                {
                                    bone.ElasticnessBlend = boneBlend;
                                }

                                S._SetDirty();
                            }
                            GUILayout.Space(2);

                            GUILayout.Space(narr);
                            EditorGUILayout.EndHorizontal();
                        }
                    }
                    else
                    {
                        GUILayout.Space(8);
                    }

                    #endregion


                    EndUndoCheck();


                    GUILayout.Space(4);
                    EditorGUILayout.EndVertical();

                    GUILayout.Space(5);
                }
                else
                {
                    GUILayout.Space(5);
                    EditorGUILayout.HelpBox("No Limb Selected", MessageType.Info);
                    GUILayout.Space(5);
                }

                EditorGUILayout.EndVertical();

                Elasticness_DrawTooltipField();

                EditorGUILayout.BeginVertical(); // To Avoid error for ending vertical
            }

            GUI.enabled = previousEnabled;

            //if (EditorGUI.EndChangeCheck())
            //{
            //    Undo.RecordObject(S, "ADElasticness");
            //    S._SetDirty();
            //    so_currentSetup.ApplyModifiedProperties();
            //}

        }

        public void SampleAnimationClip(AnimationClip clip, float time, float humPrevCorr, float humPrevCorrMul)
        {
            bool restorePreviewRoot = BeginPreviewRootSampling();

            try
            {
                SampleAnimationClipInternal(clip, time, humPrevCorr, humPrevCorrMul);

                if (_anim_MainSet != null && _anim_MainSet.ResetRootPosition && S) S.ResetSampledRootPosition(Vector3.zero, Quaternion.identity);
            }
            finally
            {
                if (restorePreviewRoot) EndPreviewRootSampling();
            }
        }

        void SampleAnimationClipInternal(AnimationClip clip, float time, float humPrevCorr, float humPrevCorrMul)
        {
            if( _anim_MainSet == null ) return;
            if (TrySampleEmptyClipPose(clip)) return;

            Animator animator = currentMecanim;
            bool previousFireEvents = animator != null && animator.fireEvents;
            if( animator != null ) animator.fireEvents = false;

            try
            {
                if( _anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.SampleAnimationClip )
                {
                    clip.SampleAnimation( _anim_MainSet.LatestAnimator.gameObject, time );
                }
                else if( _anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Mecanim )
                {
                    TargetClip.SampleAnimation( latestAnimator.gameObject, time + humPrevCorr );

                    if( currentMecanim == null ) return;
                    if( currentMecanim.isHuman == false ) return;
                    SampleSessionMecanim(clip, time * humPrevCorrMul);
                }
                else if( _anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Playable )
                {
                    if( currentMecanim == null ) { clip.SampleAnimation( _anim_MainSet.LatestAnimator.gameObject, time ); return; }
                    UpdatePlayableAnimationPreview(ref playablePreview, currentMecanim, clip, time, previewSamplingDepth > 0);
                }
            }
            finally
            {
                if( animator != null ) animator.fireEvents = previousFireEvents;
            }
        }

        /// <summary> Releases the previous playable before restoring the exact empty clip pose </summary>
        private bool TrySampleEmptyClipPose(AnimationClip clip)
        {
            if (!S) return false;
            if (!clip) return false;
            if (!S.EmptyClips.Exists(entry => entry.Clip == clip)) return false;

            if (playablePreview != null) playablePreview.Dispose();
            playablePreview = null;

            return S.TrySampleEmptyClip(clip);
        }

        public void SampleMorphAnimationClip(AnimationClip clip, float time, int id) => SampleMorphAnimationClip(clip, time, id, false);

        internal Vector3 SampleMorphAnimationClip(AnimationClip clip, float time, int id, bool restoreRootTransform)
        {
            Vector3 rootPosition = latestAnimator ? latestAnimator.localPosition : Vector3.zero;
            Quaternion rootRotation = latestAnimator ? latestAnimator.localRotation : Quaternion.identity;
            Vector3 sampledRootTranslation = Vector3.zero;
            bool restorePreviewRoot = BeginPreviewRootSampling();

            try
            {
                // Preview sampling already establishes this origin; baking needs the same basis for isolated morph samples
                if (restoreRootTransform && !restorePreviewRoot && latestAnimator)
                {
                    latestAnimator.localPosition = Vector3.zero;
                    latestAnimator.localRotation = Quaternion.identity;
                }

                SampleMorphAnimationClipInternal(clip, time, id, restoreRootTransform);

                if (_anim_MainSet != null && _anim_MainSet.ResetRootPosition && S) S.ResetSampledRootPosition(Vector3.zero, Quaternion.identity);

                if (latestAnimator)
                {
                    sampledRootTranslation = latestAnimator.localPosition;

                    if (restorePreviewRoot) sampledRootTranslation = previewOriginRotation * sampledRootTranslation;
                    if (latestAnimator.parent) sampledRootTranslation = latestAnimator.parent.TransformVector(sampledRootTranslation);
                }
            }
            finally
            {
                if (restorePreviewRoot) EndPreviewRootSampling();

                if (restoreRootTransform && latestAnimator)
                {
                    latestAnimator.localPosition = rootPosition;
                    latestAnimator.localRotation = rootRotation;
                    RememberPreviewOutput();
                }
            }

            return sampledRootTranslation;
        }

        void SampleMorphAnimationClipInternal(AnimationClip clip, float time, int id, bool sampleRootFromStart)
        {
            if (_anim_MainSet == null) return;
            if (S && S.TrySampleEmptyClip(clip)) return;

            if (_anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Playable)
            {
                if (currentMecanim == null) { clip.SampleAnimation(_anim_MainSet.LatestAnimator.gameObject, time); return; }

                while (playableMorphPreviews.Count <= id) { playableMorphPreviews.Add(new ADPlayablePreview(currentMecanim)); }
                if (playableMorphPreviews[id].characterAnimator != currentMecanim) playableMorphPreviews[id] = new ADPlayablePreview(currentMecanim);
                var morphPlayable = playableMorphPreviews[id];

                UpdatePlayableAnimationPreview(ref morphPlayable, currentMecanim, clip, time, sampleRootFromStart || previewSamplingDepth > 0);
            }
            else
            {
                SampleAnimationClip(clip, time, 0f, 1f);
            }
        }

        ADPlayablePreview playablePreview = null;
        //static ADPlayablePreview playableMorphPreview = null;
        List<ADPlayablePreview> playableMorphPreviews = new List<ADPlayablePreview>();
        ADPlayablePreview playableSecondaryAnimatorPreview = null;

        public static void UpdatePlayableAnimationPreview(ref ADPlayablePreview playable, Animator currentMecanim, AnimationClip clip, float time, bool sampleRootMotionFromStart = false)
        {
            // Setup playable handler if not exists yet
            if( playable is null ) { playable = new ADPlayablePreview( currentMecanim ); }
            else if (playable.characterAnimator != currentMecanim)
            {
                playable.Dispose();
                playable = new ADPlayablePreview(currentMecanim);
            }

            bool previousFireEvents = currentMecanim != null && currentMecanim.fireEvents;
            if( currentMecanim != null ) currentMecanim.fireEvents = false;

            try
            {
                // Update existing playable handler
                playable.SetAnimationClipToPreview( clip );
                playable.SetTime(time, sampleRootMotionFromStart);
            }
            finally
            {
                if( currentMecanim != null ) currentMecanim.fireEvents = previousFireEvents;
            }
        }

        /// <summary>
        /// Applying unity humanoid IK on the scene preview after sampling animation
        /// for better precision for animations editing
        /// </summary>
        public void UpdateHumanoidIKPreview(AnimationClip clip, float time)
        {
            if (currentMecanim == null) return;
            if (currentMecanim.isHuman == false) return;
            if (_anim_MainSet.AnimationSamplingMode != ADClipSettings_Main.EAnimationSamplingMode.Mecanim) return;
            SampleSessionMecanim(clip, time);
        }


        //public static void UpdateHumanoidIKPreviewA(Animator mecanim, AnimationClip clip, float time)
        //{
        //    if (clip != null)
        //    {
        //        #region Initialize temporary animator controller

        //        if (_ikHelperAnimController == null)
        //        {
        //            _ikHelperAnimController = new UnityEditor.Animations.AnimatorController();
        //            _ikHelperAnimController.name = "ADesigner-Helper-Controller";
        //        }

        //        if (_ikHelperAnimController.layers.Length == 0)
        //        {
        //            var state = new UnityEditor.Animations.AnimatorState();
        //            state.motion = null;
        //            state.iKOnFeet = true;
        //            state.name = "0";

        //            UnityEditor.Animations.AnimatorControllerLayer layer = new UnityEditor.Animations.AnimatorControllerLayer();
        //            layer.name = "0";
        //            layer.iKPass = true;
        //            layer.stateMachine = new UnityEditor.Animations.AnimatorStateMachine();
        //            layer.stateMachine.AddState(state, Vector3.zero);
        //            layer.stateMachine.defaultState = state;

        //            _ikHelperAnimController.AddLayer(layer);
        //            //_ikHelperAnimController.layers[0].stateMachine.AddState(state, Vector3.zero);
        //            //_ikHelperAnimController.layers[0].stateMachine.defaultState = state;
        //            //_ikHelperAnimController.layers[0].iKPass = true;
        //        }

        //        #endregion

        //        _ikHelperAnimController.layers[0].stateMachine.defaultState.motion = clip;

        //        //var preController = currentMecanim.runtimeAnimatorController;

        //        mecanim.runtimeAnimatorController = (RuntimeAnimatorController)_ikHelperAnimController;
        //        mecanim.Play("0", 0, time / clip.length);
        //        mecanim.Update(0.0000001f);

        //        //currentMecanim.runtimeAnimatorController = preController;
        //    }
        //}


        #endregion


        #region Gizmos Related

        void _Gizmos_ElasticnessCategory()
        {
            if (_sel_elasticLimb != -1)
            {
                if (Limbs.ContainsIndex(_sel_elasticLimb, true) == false) return;

                Handles.color = new Color(0.8f + timeSin01 * 0.2f, 0.4f, 0.3f, 0.6f + timeSin01 * 0.4f);
                Limbs[_sel_elasticLimb].DrawGizmos(1f + timeSin01);
            }
        }

        #endregion


        #region Tip Field


        float _tip_elast_alpha = 0f;
        string _tip_elast = "";
        float _tip_elast_elapsed = -6f;
        int _tip_index = 0;

        void Elasticness_DrawTooltipField()
        {
            if (_tip_elast_alpha > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, _tip_elast_alpha);
                EditorGUILayout.LabelField(_tip_elast, EditorStyles.centeredGreyMiniLabel, GUILayout.Height(30));
                GUI.color = preGuiC;
            }
            else
                EditorGUILayout.LabelField(" ", EditorStyles.centeredGreyMiniLabel, GUILayout.Height(30));
        }


        void Elasticness_UpdateTooltips()
        {
            _tip_elast_elapsed += dt;

            if (_tip_elast == "") Tooltip_CheckElsticnessText();

            if (_tip_elast_elapsed > 0f)
            {
                if (_tip_elast_elapsed < 8f)
                {
                    _tip_elast_alpha = Mathf.Lerp(_tip_elast_alpha, 1f, dt * 3f);
                }
                else
                {
                    _tip_elast_alpha = Mathf.Lerp(_tip_elast_alpha, -0.05f, dt * 6f);
                }

                if (_tip_elast_elapsed > 20f)
                {
                    _tip_elast_elapsed = -6f;
                    _tip_elast_alpha = 0f;
                    Tooltip_CheckElsticnessText();
                }
            }
        }

        void Tooltip_CheckElsticnessText()
        {
            if (_tip_index == 0) _tip_elast = "Elasticity can help make your animations look bouncy,\ncartoonish or heavier";
            else if (_tip_index == 1) _tip_elast = "Elasticity can also affect bone modifier animations\nwhen their update order is 'Inherit Elasticity'";
            else if (_tip_index == 2) _tip_elast = "Right-click a category button to toggle Focus Mode";


            _tip_index += 1;
            if (_tip_index == 3) _tip_index = 0;
        }

        #endregion


        #region Update Loop Related

        void _Update_ElasticnessCategory()
        {

            Elasticness_UpdateTooltips();

        }

        #endregion


    }

}
