using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {
        public static bool debugLogs = false;
        bool debugTabFoldout = false;
        public enum ECategory { Setup, Elasticity, Modifiers, IK, Morphing, Custom }
        public ECategory Category = ECategory.Setup;

        #region Fitting Save Check

        AnimationDesignerSave _foundFittingSave = null;

        bool FittingSaveValidated
        {
            get
            {
                if (_foundFittingSave) if (latestAnimator)
                {
                    Avatar av = latestAnimator.GetAvatar();
                    if (av != null) if (_foundFittingSave.TargetAvatar == av) if (_foundFittingSave != S) return true;
                }

                return false;
            }
        }

        #endregion

        void DisplaySaveHeaderTab()
        {
            if (latestAnimator == null) return;

            if (latestFilesInDraft == 0)
            {
                CheckDraftsFoldersForFileCount();

                if (S && (S.Armature == null || S.Armature.BonesSetup.Count == 0)) return;
            }

            GUILayout.Space(4);

            EditorGUILayout.BeginHorizontal();

            #region Found fitting save - refresh button

            if (FittingSaveValidated)
            {
                if (_foundFittingSave != S)
                {
                    if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Refresh, "Designer Save file using same animator Avatar like current animator was found - click to choose it without need of searching for it"), EditorStyles.label, GUILayout.Height(16), GUILayout.Width(18)))
                    {

                        QueueEditorEvent(() => SetSetup(_foundFittingSave));
                    }

                    GUILayout.Space(4);
                }
            }

            #endregion


            AnimationDesignerSave selectedSave = (AnimationDesignerSave)EditorGUILayout.ObjectField(ProjectFileSave, typeof(AnimationDesignerSave), false);

            if (selectedSave != ProjectFileSave)
            {
                _toSet_ProjectFileSave = selectedSave;
                _toSet_ProjectFileSave_Clear = selectedSave == null;
                Repaint();
            }

            GUILayout.Space(4);


            #region Button to display menu of draft setup files

            if (BaseDirectory)
            {

                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold, "Display quick selection menu for AnimationDesigner Saves contained in the target directory"), EditorStyles.label, GUILayout.Width(16), GUILayout.Height(16)))
                {
                    CheckDraftsFoldersForFileCount(true);

                    string path = AssetDatabase.GetAssetPath(BaseDirectory);
                    var files = System.IO.Directory.GetFiles(path, "*.asset");
                    if (files != null)
                    {
                        GenericMenu draftsMenu = new GenericMenu();
                        draftsMenu.AddItem(new GUIContent("None"), ProjectFileSave == null, () => { _toSet_ProjectFileSave_Clear = true; });

                        for (int i = 0; i < files.Length; i++)
                        {
                            AnimationDesignerSave fs = AssetDatabase.LoadAssetAtPath<AnimationDesignerSave>(files[i]);

                            if (fs)
                            {
                                draftsMenu.AddItem(new GUIContent(fs.name), ProjectFileSave == fs, () => { _toSet_ProjectFileSave = fs; });
                            }
                        }

                        draftsMenu.ShowAsContext();
                    }
                }

                GUILayout.Space(3);
            }


            #endregion


            if (ProjectFileSave != null)
            {
                //if (GUILayout.Button(new GUIContent(ADGUIResources.TexTargetingIcon, "Select AnimationAdjusterSave File"), ADGUIResources.ButtonStyle, GUILayout.Width(20), GUILayout.Height(19))) Selection.activeObject = ProjectFileSave;
                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Rename, "Opens popup for renaming AnimationDesignerSave filename"), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(19))) ADCollectionUtils.RequestRename(this, ProjectFileSave);
                GUILayout.Space(4);

                bool isAutoSave = EditorPrefs.GetInt("FimpAutoSave", 0) == 1;
                if (isAutoSave) GUI.backgroundColor = Color.green;

                if (GUILayout.Button(new GUIContent(ADGUIResources.FindIcon("ADPackage/AD_AutoSave"), "Enabling Auto-Save every 3 minutes"), ADGUIResources.ButtonStyle, GUILayout.Width(24), GUILayout.Height(22)))
                {
                    int current = EditorPrefs.GetInt("FimpAutoSave", 0);
                    if (current == 1) current = 0; else current = 1;
                    EditorPrefs.SetInt("FimpAutoSave", current);
                }

                GUI.backgroundColor = Color.white;
                GUILayout.Space(4);
            }

            if (DisplaySave)
            {
                if (ProjectFileSave == null) if (isReady) GUI.backgroundColor = Color.green;

                GUILayout.Space(2);

                if (GUILayout.Button(new GUIContent("New Designer Set", _help_animDesSave), GUILayout.Width(131)))
                {
                    AnimationDesignerSave source = DisplaySave;

                    if (ProjectFileSave == null)
                    {
                        CreateDesignerSave(source, false);
                    }
                    else
                    {
                        GenericMenu menu = new GenericMenu();

                        menu.AddItem(new GUIContent("New Animation Designer Save - Copy All Designs"), false, () => CreateDesignerSave(source, false));
                        menu.AddItem(new GUIContent("New Cleared Animation Designer Save"), false, () => CreateDesignerSave(source, true));
                        menu.AddItem(new GUIContent("Cancel"), false, () => { });

                        menu.ShowAsContext();
                    }
                }

                GUILayout.Space(2);

                GUI.backgroundColor = preBG;
            }

            if (ProjectFileSave)
            {

                #region Preset File Check

                if (wasChecked != ProjectFileSave)
                {
                    so_currentSetup = null;
                    isInDefaultDirectory = false;

                    wasChecked = ProjectFileSave;
                    if (BaseDirectory)
                    {
                        string qPath = AssetDatabase.GetAssetPath(BaseDirectory);
                        string sPath = AssetDatabase.GetAssetPath(ProjectFileSave);
                        qPath = Path.GetFileName(qPath);
                        sPath = Path.GetFileName(Path.GetDirectoryName(sPath));
                        if (sPath.Contains(qPath)) isInDefaultDirectory = true;
                    }
                }

                #endregion


                if (isInDefaultDirectory)
                {
                    //if (GUILayout.Button(new GUIContent(" Move", _FolderDir, "Move ADesigner Save file in project directory"), GUILayout.Height(20), GUILayout.Width(74)))
                    //{
                    //    string path = ADCollectionUtils.GetPathPopup("Move ADesigner Save file to new directory in project", "AnimationDesignerSave");
                    //    if (!string.IsNullOrEmpty(path))
                    //    {
                    //        UnityEditor.AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(ProjectFileSave), path);
                    //        AssetDatabase.SaveAssets();
                    //    }

                    //    wasChecked = null;
                    //}
                }
                else
                {
                    if (BaseDirectory != null)
                        if (GUILayout.Button(new GUIContent(" Back", _FolderDir, "Move ADesigner Save file in project to default Setups directory"), GUILayout.Height(20), GUILayout.Width(56)))
                        {
                            string path = AssetDatabase.GetAssetPath(BaseDirectory);

                            if (!string.IsNullOrEmpty(path))
                            {
                                path += "/" + ProjectFileSave.name + ".asset";
                                UnityEditor.AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(ProjectFileSave), path);
                                AssetDatabase.SaveAssets();
                            }

                            wasChecked = null;
                        }
                }

            }
            else
            {
                //wasChecked = null;
            }

            if (_helpC_animDesInfo == null || _helpC_animDesInfo.text == "") _helpC_animDesInfo = new GUIContent(ADGUIResources.Tex_Info, _help_animDesSave);
            if (GUILayout.Button(_helpC_animDesInfo, EditorStyles.label, GUILayout.Width(17))) EditorUtility.DisplayDialog("'New Save' button info", _help_animDesSaveLong, "Ok");

            GUILayout.Space(2);

            //s
            EditorGUILayout.EndHorizontal();

            if (!S) return;

            if (S.Limbs.Count > 1)
            {
                if (ProjectFileSave == null)
                {
                    if (S.MainSetupsForClips.Count > 1)
                    {
                        if (S.ModificatorsSetupsForClips.Count > 0)
                        {
                            if (S.ModificatorsSetupsForClips[0].BonesModificators.Count > 1)
                            {
                                GUI.color = new Color(1f, 0.5f, 0.3f);
                                EditorGUILayout.HelpBox("Don't forget to save your work in the save file!", MessageType.Warning);
                                GUI.color = preGuiC;
                                return;
                            }
                        }

                        GUI.color = new Color(1f, 0.8f, 0.6f);
                        EditorGUILayout.HelpBox("Don't forget to save your work in the save file!", MessageType.Info);
                        GUI.color = preGuiC;
                    }
                    else
                    {
                        bool enableds = false;
                        if (S.ElasticnessSetupsForClips != null)
                        {
                            if (S.ElasticnessSetupsForClips.Count > 0)
                                if (S.ElasticnessSetupsForClips[0].LimbsSets != null)
                                    if (S.ElasticnessSetupsForClips[0].LimbsSets.Count > 0)
                                    {
                                        for (int i = 0; i < S.ElasticnessSetupsForClips[0].LimbsSets.Count; i++)
                                        {
                                            if (S.ElasticnessSetupsForClips[0].LimbsSets[i].Enabled)
                                            {
                                                enableds = true;
                                                break;
                                            }
                                        }
                                    }
                        }

                        if (enableds)
                        {
                            GUI.color = new Color(1f, 0.85f, 0.7f);
                            EditorGUILayout.HelpBox("Don't forget to save your work in the save file!", MessageType.Info);
                            GUI.color = preGuiC;
                        }
                        else
                            EditorGUILayout.HelpBox("Don't forget to save your work in the save file!", MessageType.None);
                    }
                }
            }

        }


        public void DrawPlaybackStopButton()
        {
            if (Transport != this)
            {
                Transport.DrawPlaybackStopButton();
                return;
            }

            if (GUILayout.Button(new GUIContent(Tex_Stop), EditorStyles.label, GUILayout.Width(22), GUILayout.Height(20)))
            {
                ObservePreviewSeek(0f);
                playPreview = false;
                animationElapsed = 0f;

                SampleCurrentAnimation();
                PlayableResetInitialPosition();
            }
        }

        public void DrawPlaybackButton()
        {
            if (Transport != this)
            {
                Transport.DrawPlaybackButton();
                return;
            }

            if (playPreview) GUI.color = Color.gray;
            if (GUILayout.Button(new GUIContent(Tex_Play), EditorStyles.label, GUILayout.Width(22), GUILayout.Height(20))) { playPreview = !playPreview; }
            GUI.color = preGuiC;
        }

        bool updateDesigner = true;
        void DrawPlaybackTab()
        {
            if (TargetClip == null) GUI.backgroundColor = new Color(1f, 1f, 0.5f, 1f);
            EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

            GUILayout.Space(4);

            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = preBG;

            updateDesigner = EditorGUILayout.Toggle(updateDesigner, GUILayout.Width(18));

            if (ADSearchable.IsSetted) if (_SelectorHelperId == "prjClp") { TargetClip = ADSearchable.Get<AnimationClip>(); showDesignedClips = false; _SelectorHelperId = "prjClp"; }

            if (TargetClip == null) GUI.color = new Color(1f, 1f, 0.5f, 1f);
            EditorGUIUtility.labelWidth = 100;
            TargetClip = ADClipImporterUtilities.ClipField(new GUIContent("Work With Clip:"), TargetClip, true);
            EditorGUIUtility.labelWidth = 0;
            GUI.color = preGuiC;


            #region Button to display Clips Selector

            if (latestAnimator)
            {
                DrawAlreadyEditedClipsFoldDownButton();
                DrawAnimationClipsFoldDownButton();
                GUILayout.Space(3);
                Color previousColor = GUI.color;
                if (showDesignedClips) GUI.color = Color.green;
                bool listClicked = GUILayout.Button(new GUIContent(ADGUIResources.FindIcon("ADPackage/AD_ClipsBrowser"), "Designed Clips List"), EditorStyles.label, GUILayout.Width(28), GUILayout.Height(18));
                GUI.color = previousColor;

                HandleDesignedClipDrop(GUILayoutUtility.GetLastRect());

                if (listClicked)
                {
                    showDesignedClips = !showDesignedClips;
                    if (showDesignedClips) Transport.playPreview = false;
                }
                GUILayout.Space(3);
                DrawAdditionalClipSetupButton();
            }

            #endregion


            DrawExtraTopToolsSwitchButton();

            EditorGUILayout.EndHorizontal();

            if (showDesignedClips)
            {
                DrawDesignedClipsList();
                EditorGUILayout.EndVertical();

                return;
            }

            if (_TopDisplayExtraTools) DrawExtraTopToolsBar();

            if (_anim_MainSet != null)
                if (_anim_MainSet.SetIDHash != 0)
                {
                    if (_anim_MainSet != S.MainSetupsForClips[0])
                    {
                        GUI.color = new Color(1f, 1f, 1f, preGuiC.a * 0.8f);
                        EditorGUILayout.LabelField(new GUIContent("Displaying additional version of clip", ADGUIResources.Tex_Add), EditorStyles.centeredGreyMiniLabel, GUILayout.Height(14));
                        GUI.color = preGuiC;
                    }
                }


            if (S && TargetClip)
            {
                var empty = S.EmptyClips.Find(entry => entry.Clip == TargetClip);
                if (empty != null)
                {
                    EditorGUI.BeginChangeCheck();
                    GUILayout.Space(3);
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(8);
                    EditorGUILayout.LabelField(new GUIContent("Generated Clip Mode:", "Generated Clip Mode means that currently edited animation clip is a generated empty dummy clip as base for your animation clip design"), EditorStyles.boldLabel, GUILayout.Width(150));
                    EditorGUIUtility.labelWidth = 120;
                    float duration = ADFields.FloatField("Duration (seconds)", empty.Duration);
                    GUILayout.Space(8);
                    EditorGUILayout.EndHorizontal();
                    EditorGUIUtility.labelWidth = 0;

                    if (EditorGUI.EndChangeCheck())
                    {
                        S.SetEmptyClipDuration(empty, duration);
                        OnTargetAnimationClipChange();
                    }
                }
            }
            if (TargetClip)
                if (latestAnimator != null)
                {
                    if (latestAnimator.IsHuman())
                    {
                        if (TargetClip.isHumanMotion == false)
                        {
                            EditorGUILayout.BeginHorizontal();
                            EditorGUILayout.HelpBox("Selected Clip is not Humanoid Animation Clip!", MessageType.Warning);
                            if (S.LatestCorrect) if (S.LatestCorrect.isHumanMotion) if (GUILayout.Button("Restore Previous")) { TargetClip = S.LatestCorrect; }
                            EditorGUILayout.EndHorizontal();
                        }
                        else
                        {
                            S.LatestCorrect = TargetClip;
                        }
                    }
                    else
                    {
                        if (TargetClip.isHumanMotion)
                        {
                            EditorGUILayout.BeginHorizontal();
                            EditorGUILayout.HelpBox("Selected Clip is Humanoid Animation Clip! It should be Generic!", MessageType.Warning);
                            if (S.LatestCorrect) if (S.LatestCorrect.isHumanMotion == false) if (GUILayout.Button("Restore Previous")) { TargetClip = S.LatestCorrect; }
                            EditorGUILayout.EndHorizontal();
                        }
                        else
                        {
                            S.LatestCorrect = TargetClip;
                        }
                    }
                }


            if (TargetClip != null)
            {
                GUILayout.Space(3);

                if (debugTabFoldout == false) DrawPlaybackPanel();
            }


            if (TargetClip == null)
            {
                GUILayout.Space(4);
                EditorGUILayout.HelpBox("Choose some animation clip to start working on it", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }

        public void DrawPlaybackPanel()
        {
            EditorGUILayout.BeginHorizontal();
            DrawPlaybackStopButton();
            DrawPlaybackButton();
            GUILayout.Space(6);
            DrawPlaybackSpeedSlider();
            EditorGUILayout.EndHorizontal();
            DrawPlaybackTimeSlider();
        }

        [NonSerialized] Vector2 playbackRulerRange = new Vector2(0f, 100f);
        [NonSerialized] AnimationClip playbackRulerClip;

        static readonly GUIContent playbackSliderLayoutContent = new GUIContent("mmmm");

        public void DrawPlaybackTimeSlider() => DrawPlaybackTimeSlider(false);

        public void DrawPlaybackTimeSlider(bool sliderOnly)
        {
            AnimationDesignerWindow transport = Transport;

            EditorGUILayout.BeginHorizontal();
            if (!sliderOnly)
            {
                transport.DrawKeyframeModeButton();
                GUILayout.Space(2);
            }

            Color previousColor = GUI.color;
            Color previousBackgroundColor = GUI.backgroundColor;

            EditorGUILayout.BeginHorizontal();
            Rect timeRect = GUILayoutUtility.GetRect(playbackSliderLayoutContent, GUI.skin.horizontalSlider, GUILayout.ExpandWidth(true), GUILayout.Height(EditorGUIUtility.singleLineHeight));

            bool keyframeRuler = transport.KeyframeMode && !sliderOnly;
            transport.DrawPlaybackTimeRuler(timeRect, keyframeRuler, zoomHost: keyframeRuler ? this : null);

            if (!sliderOnly)
            {
                Rect reset = GUILayoutUtility.GetRect(18f, EditorGUIUtility.singleLineHeight, GUILayout.Width(18f));
                if (keyframeRuler) ADTimelineGUI.DrawTimeRangeReset(reset, ref playbackRulerRange, this);

                GUI.color = new Color(1f, 0.75f, 0.75f, 1f);
                GUI.backgroundColor = GUI.color;
                EditorGUILayout.LabelField(System.Math.Round(transport.animationElapsed, 2).ToString(), GUILayout.Width(26));
                EditorGUILayout.LabelField("sec", GUILayout.Width(22));
            }

            EditorGUILayout.EndHorizontal();
            GUI.backgroundColor = previousBackgroundColor;
            GUI.color = previousColor;

            if (!sliderOnly)
            {
                // Reserve the same frame counter width in both playback modes
                GUILayout.Space(4);
                float frameLabelWidth = EditorStyles.centeredGreyMiniLabel.CalcSize(new GUIContent(transport.LastKeyframeIndex.ToString())).x;

                GUILayout.Label(keyframeRuler ? transport.CurrentKeyframeIndex.ToString() : "", EditorStyles.centeredGreyMiniLabel, GUILayout.Width(frameLabelWidth));
            }

            EditorGUILayout.EndHorizontal();
        }

        internal void DrawPlaybackTimeRuler(Rect rect, bool keyframeRuler, float viewStart = 0f, float viewEnd = 1f, AnimationDesignerWindow zoomHost = null)
        {
            ADExtendedPlaybackWindow.HandleContextMenu(rect);

            if (GUI.enabled && Event.current.type == EventType.MouseDown && Event.current.button == 0 && rect.Contains(Event.current.mousePosition))
            {
                GUI.FocusControl(null);
                EditorGUIUtility.editingTextField = false;
            }

            RefreshKeyframeTiming();

            if (zoomHost)
            {
                if (zoomHost.playbackRulerClip != TargetClip)
                {
                    zoomHost.playbackRulerClip = TargetClip;
                    zoomHost.playbackRulerRange = new Vector2(0f, 100f);
                }

                int lastFrame = LastKeyframeIndex;
                ADTimelineGUI.NavigateTimeRange(rect, rect, ref zoomHost.playbackRulerRange, lastFrame, zoomHost);

                // The inline ruler ends at the last export frame, including clips with a fractional final frame
                float frameRange = lastFrame * NormalizedKeyframeInterval / 100f;
                viewStart = zoomHost.playbackRulerRange.x * frameRange;
                viewEnd = zoomHost.playbackRulerRange.y * frameRange;
            }

            float progress = _play_mod_Length > 0f ? animationElapsed / _play_mod_Length : 0f;
            Color previousColor = GUI.color;
            Color previousBackgroundColor = GUI.backgroundColor;
            bool previousChanged = GUI.changed;

            if (!keyframeRuler)
            {
                GUI.color = new Color(1f, 0.75f, 0.75f, 1f);
                GUI.backgroundColor = GUI.color;
            }

            EditorGUI.BeginChangeCheck();
            progress = ADTimelineGUI.PlaybackRuler(this, rect, progress, LastKeyframeIndex, KeyframeInterval, NormalizedKeyframeInterval, keyframeRuler, viewStart, viewEnd);
            bool timeChanged = EditorGUI.EndChangeCheck();

            GUI.changed = previousChanged;
            GUI.backgroundColor = previousBackgroundColor;
            GUI.color = previousColor;

            if (timeChanged) PreviewAnimationProgress(progress);
        }

        void DrawKeyframeModeButton()
        {
            GUIContent content = new GUIContent(EditorGUIUtility.IconContent("animationkeyframe").image, "Keyframe Mode: preview, edit animation curves and scrub in export keyframe steps. Scroll over the ruler to zoom and middle-drag to pan");
            if (KeyframeMode) GUI.backgroundColor = Color.green;
            bool enabled = GUILayout.Toggle(KeyframeMode, content, ADGUIResources.ButtonStyle, GUILayout.Width(24), GUILayout.Height(20));
            GUI.backgroundColor = Color.white;

            if (enabled != KeyframeMode) SetKeyframeMode(enabled);
        }

        /// <summary> Handle playback keys before sliders consume them, while preserving text editing and dragging </summary>
        internal void HandlePlaybackShortcuts(EditorWindow host)
        {
            if (focusedWindow != host) return;
            if (EditorGUIUtility.editingTextField) return;
            if (GUIUtility.hotControl != 0) return;

            Event e = Event.current;

            if (e.type != EventType.KeyDown) return;
            if ((e.modifiers & (EventModifiers.Shift | EventModifiers.Control | EventModifiers.Alt | EventModifiers.Command)) != 0) return;
            if (e.keyCode != KeyCode.Space && e.keyCode != KeyCode.LeftArrow && e.keyCode != KeyCode.RightArrow) return;

            AnimationDesignerWindow transport = Transport;

            if (showDesignedClips) return;
            if (transport.showDesignedClips) return;
            if (!transport.TargetClip) return;

            if (e.keyCode == KeyCode.Space)
            {
                transport.playPreview = !transport.playPreview;
                transport.lastUpdateTime = EditorApplication.timeSinceStartup;
                transport.Repaint();
            }
            else
            {
                StepPreviewKeyframe(e.keyCode == KeyCode.RightArrow ? 1 : -1);
            }

            e.Use();
        }

        /// <summary> Step the owning session on its export frame grid, including Secondary synchronization </summary>
        internal void StepPreviewKeyframe(int direction)
        {
            if (!TargetClip) return;
            if (showDesignedClips || Transport.showDesignedClips) return;

            RefreshKeyframeTiming();
            ScrubKeyframe(CurrentKeyframeIndex + direction);
        }

        int sliderScrubControl;
        AnimationClip resumeSliderClip;

        internal static void CaptureTimelineControl(int id, AnimationDesignerWindow window, bool scrub)
        {
            GUI.FocusControl(null);
            EditorGUIUtility.editingTextField = false;
            GUIUtility.hotControl = id;
            if (!window) return;

            if (scrub) window.ObserveEditorInput(EventType.MouseDown);

            var transport = window.Transport;
            bool resume = scrub && transport.playPreview && ADTimelineGUI.ResumePlaybackAfterScrubbing;
            transport.sliderScrubControl = scrub ? id : 0;
            transport.resumeSliderClip = resume ? transport.TargetClip : null;
        }

        internal static void ReleaseTimelineControl(int id, AnimationDesignerWindow window)
        {
            GUIUtility.hotControl = 0;
            if (!window) return;

            var transport = window.Transport;
            if (transport.sliderScrubControl != id) return;

            window.ObserveEditorInput(EventType.MouseUp);

            bool resume = transport.resumeSliderClip && transport.resumeSliderClip == transport.TargetClip;
            transport.sliderScrubControl = 0;
            transport.resumeSliderClip = null;

            if (!resume) return;

            transport.playPreview = true;
            transport.lastUpdateTime = EditorApplication.timeSinceStartup;
            transport.Repaint();
        }

        bool resumePlaybackAfterScrub;
        bool previewScrubbing;

        /// <summary> Pause the shared transport during scrubbing and restore its previous playback state </summary>
        internal void SetPreviewScrubbing(bool scrubbing)
        {
            if (Transport != this)
            {
                Transport.SetPreviewScrubbing(scrubbing);
                return;
            }

            ObserveEditorInput(scrubbing ? EventType.MouseDown : EventType.MouseUp);
            previewScrubbing = scrubbing;

            if (scrubbing)
            {
                resumePlaybackAfterScrub = playPreview;
                playPreview = false;
            }
            else
            {
                if (resumePlaybackAfterScrub) playPreview = true;

                resumePlaybackAfterScrub = false;
            }
        }

        /// <summary> Immediately preview a manual seek with the complete procedural pose </summary>
        internal void PreviewAnimationProgress(float progr)
        {
            if (IsPreviewSamplingPaused) return;

            bool externalSeek = false;
            SeekExternalSession(Mathf.Clamp01(progr) * _play_mod_Length, true, ref externalSeek);
            if (externalSeek)
            {
                ObservePreviewSeek(Mathf.Clamp01(progr) * _play_mod_Length);
                return;
            }

            if (Transport != this)
            {
                ObservePreviewSeek(Mathf.Clamp01(progr) * _play_mod_Length);
                PreviewSecondaryAnimationProgress(progr);
                return;
            }

            playPreview = false;
            SetAnimationProgressManually(progr);
            SampleManualPreviewTime();
        }

        void SampleManualPreviewTime()
        {
            // Share wall time with Update so mouse events do not advance springs multiple times per frame
            _dtForcingUpdate = true;
            UpdateEditorDeltaTime();
            SimulateKeyframePreview(KeyframeMode ? KeyframeInterval : dt);

            UpdateLinkedSessions();
            Repaint();
            SceneView.RepaintAll();
        }

        public void SetAnimationProgressManually(float progr)
        {
            ObservePreviewSeek(Mathf.Clamp01(progr) * _play_mod_Length);

            bool externalSeek = false;
            SeekExternalSession(Mathf.Clamp01(progr) * _play_mod_Length, true, ref externalSeek);
            if (externalSeek) return;

            if (Transport != this)
            {
                Transport.SetAnimationProgressManually(progr);
                return;
            }

            progr = Mathf.Clamp01(progr);
            float time = progr * _play_mod_Length;

            if (KeyframeMode)
            {
                RefreshKeyframeInterval();
                time = SnapToKeyframe(time);
                keyframeTimeAccumulator = 0d;
            }

            SetManualPreviewTime(time);
        }

        public void DrawPlaybackSpeedSlider()
        {
            if (Transport != this)
            {
                Transport.DrawPlaybackSpeedSlider();
                return;
            }

            EditorGUIUtility.labelWidth = 120;
            EditorGUIUtility.fieldWidth = 30;
            playbackSpeed = ADFields.Slider("Playback Speed: ", playbackSpeed, 0.1f, 2f);

            var rect = EditorGUILayout.GetControlRect(GUILayout.MaxWidth(40)); rect.y -= 1;
            EditorGUI.LabelField(rect, new GUIContent("(" + System.Math.Round(animationElapsed / _play_mod_Length, 2).ToString("0.00") + ")", "Current animation preview normalized time (0-1) progress value"), EditorStyles.centeredGreyMiniLabel);

            EditorGUIUtility.fieldWidth = 0;
            EditorGUIUtility.labelWidth = 0;
        }

        private void CreateDesignerSave(AnimationDesignerSave source, bool clearDesigns)
        {
            if (!source) return;

            string path = "";

            if (BaseDirectory != null)
            {
                string testName = "Save";

                if (latestAnimator != null) testName = latestAnimator.gameObject.name;

                path = AssetDatabase.GetAssetPath(BaseDirectory);
                var files = Directory.GetFiles(path, "*.asset");
                path += "/AnimDesigner_" + testName + (files.Length + 1) + ".asset";
            }

            AnimationDesignerSave scrInstance = Instantiate(source);

            if (clearDesigns)
            {
                scrInstance.MainSetupsForClips.Clear();
                scrInstance.ElasticnessSetupsForClips.Clear();
                scrInstance.ModificatorsSetupsForClips.Clear();
                scrInstance.IKSetupsForClips.Clear();
                scrInstance.CustomModuleSetupsForClips.Clear();
                scrInstance.MorphingSetupsForClips.Clear();

                scrInstance.EmptyClips.Clear();
                scrInstance.SecondaryAnimationBindings.Clear();
                scrInstance.LatestCorrect = null;
            }

            if (string.IsNullOrEmpty(path)) path = ADCollectionUtils.GenerateScriptablePath(scrInstance, "ADSave_");

            if (string.IsNullOrEmpty(path))
            {
                DestroyImmediate(scrInstance);
                return;
            }

            AssetDatabase.CreateAsset(scrInstance, path);
            AssetDatabase.SaveAssets();

            ProjectFileSave = scrInstance;
            Repaint();
        }

        void DrawAlreadyEditedClipsFoldDownButton()
        {
            if (ProjectFileSave != null)
            {
                //UnityEngine.Debug.Log("ProjectFileSave " + ProjectFileSave + " clipscount " + ProjectFileSave.MainSetupsForClips.Count);
                if (ProjectFileSave != null)
                {
                    GUILayout.Space(-5);
                    GUI.color = new Color(1f, 1f, 1f, preGuiC.a * 0.6f);
                    if (DropdownButton("Display quick selection menu for animation clips which was edited with the AnimationDesignerSave file", true))
                    {
                        List<AnimationClip> clips = ProjectFileSave.GetWorkClips();

                        GenericMenu clipsMenu = new GenericMenu();

                        clipsMenu.AddItem(new GUIContent("New empty animation clip"), false, () =>
                        {
                            AnimationDesignerSave save = ProjectFileSave;

                            EditorApplication.delayCall += () => ShowNewEmptyClipDialog(save);
                        });
                        clipsMenu.AddSeparator("");
                        clipsMenu.AddItem(new GUIContent("-- Already Edited Clips --"), false, () => { });
                        clipsMenu.AddItem(new GUIContent(""), false, () => { });
                        clipsMenu.AddItem(new GUIContent(""), false, () => { });

                        var groupedClips = new HashSet<AnimationClip>();
                        foreach (var folder in ProjectFileSave.DesignedClipFolders)
                        {
                            foreach (var clip in folder.Clips)
                            {
                                if (!clip || !clips.Contains(clip)) continue;

                                groupedClips.Add(clip);
                                clipsMenu.AddItem(new GUIContent(folder.Name + "/" + clip.name), TargetClip == clip, () => { TargetClip = clip; });
                            }
                        }

                        for (int i = 0; i < clips.Count; i++)
                        {
                            var clp = clips[i];
                            if (groupedClips.Contains(clp)) continue;

                            clipsMenu.AddItem(new GUIContent(clp.name), TargetClip == clp, () => { TargetClip = clp; });
                        }

                        if (TargetClip != null)
                        {
                            clipsMenu.AddItem(new GUIContent(""), false, () => { });
                            clipsMenu.AddItem(new GUIContent(""), false, () => { });
                            clipsMenu.AddItem(new GUIContent(""), false, () => { });
                            AnimationClip toRemove = TargetClip;
                            AnimationDesignerSave saveToModify = ProjectFileSave;
                            clipsMenu.AddItem(new GUIContent("REMOVE Designer Save Data for '" + TargetClip.name + "'"), false, () =>
                            {
                                TargetClip = null;
                                SelectedSetupHash = 0;
                                saveToModify.RemoveSaveDataForClip(toRemove);

                                InvalidateMorphClipCache();
                                Repaint();
                            });
                        }

                        clipsMenu.ShowAsContext();
                    }
                    GUI.color = preGuiC;
                }
            }
        }

        private void ShowNewEmptyClipDialog(AnimationDesignerSave save)
        {
            if (!this) return;
            if (!save) return;

            NewEmptyClipWindow window = CreateInstance<NewEmptyClipWindow>();
            window.titleContent = new GUIContent("New Animation Clip");
            window.wantsMouseMove = true;
            window.wantsMouseEnterLeaveWindow = true;
            window.minSize = new Vector2(400f, 100f);
            window.maxSize = window.minSize;
            window.position = new Rect(position.center - window.minSize * 0.5f, window.minSize);
            window.CreateClip = (clipName, duration) =>
            {
                if (!this) return;
                if (!save) return;

                try
                {
                    TargetClip = save.CreateEmptyClip(clipName, duration);
                    Repaint();
                }
                catch (Exception exception)
                {
                    EditorUtility.DisplayDialog("New Animation Clip", exception.Message, "OK");
                }
            };

#if UNITY_EDITOR_WIN
            window.CaptureOwnerWindow();
#endif

            try
            {
                window.ShowModalUtility();
            }
            finally
            {
                if (window) DestroyImmediate(window);
            }
        }

        private class NewEmptyClipWindow : EditorWindow
        {
            public Action<string, float> CreateClip;

            private string clipName = "New Animation";
            private float duration = 2f;
            private bool focusName = true;
            private KeyCode pendingShortcut = KeyCode.None;

#if UNITY_EDITOR_WIN
            private IntPtr ownerWindow;

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern IntPtr GetActiveWindow();

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern bool IsWindow(IntPtr window);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern bool IsWindowEnabled(IntPtr window);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern bool EnableWindow(IntPtr window, bool enabled);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern IntPtr SetActiveWindow(IntPtr window);

            public void CaptureOwnerWindow()
            {
                IntPtr activeWindow = GetActiveWindow();

                if (activeWindow == IntPtr.Zero) return;
                if (!IsWindowEnabled(activeWindow)) return;

                ownerWindow = activeWindow;
            }

            /// <summary> Enables the owner before destroying the modal window to avoid activating another application </summary>
            private void RestoreOwnerWindow()
            {
                if (ownerWindow == IntPtr.Zero) return;

                IntPtr owner = ownerWindow;
                ownerWindow = IntPtr.Zero;

                if (!IsWindow(owner)) return;

                EnableWindow(owner, true);
                SetActiveWindow(owner);
            }

            private void OnDisable()
            {
                RestoreOwnerWindow();
            }
#endif

            private void CloseDialog()
            {
#if UNITY_EDITOR_WIN
                RestoreOwnerWindow();
#endif

                Close();
            }

            private void OnGUI()
            {
                Event currentEvent = Event.current;
                bool shortcutKey = currentEvent.keyCode == KeyCode.Escape || currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.KeypadEnter;

                if (currentEvent.type == EventType.KeyDown && shortcutKey)
                {
                    pendingShortcut = currentEvent.keyCode;
                    currentEvent.Use();

                    return;
                }

                // Consume the release before closing so the shortcut cannot reach the restored owner window
                if (currentEvent.type == EventType.KeyUp && shortcutKey)
                {
                    KeyCode releasedKey = currentEvent.keyCode;
                    currentEvent.Use();

                    if (pendingShortcut != releasedKey) return;

                    pendingShortcut = KeyCode.None;

                    if (releasedKey == KeyCode.Escape)
                    {
                        CloseDialog();

                        return;
                    }

                    if (GUI.enabled && !string.IsNullOrWhiteSpace(clipName)) ConfirmClip();

                    return;
                }

                if (currentEvent.type == EventType.MouseMove || currentEvent.type == EventType.MouseEnterWindow) Repaint();

                EditorGUIUtility.AddCursorRect(new Rect(0f, 0f, position.width, position.height), MouseCursor.Arrow);

                GUILayout.Space(8f);
                GUI.SetNextControlName("ClipName");
                clipName = EditorGUILayout.TextField("Clip Name", clipName);

                if (focusName && currentEvent.type == EventType.Repaint)
                {
                    EditorGUI.FocusTextInControl("ClipName");
                    focusName = false;
                }

                duration = ADFields.Slider("Initial clip duration", duration, 0.5f, 5f);

                GUILayout.Space(8f);
                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                bool cancel = GUILayout.Button("Cancel", GUILayout.Width(90f));

                bool previousEnabled = GUI.enabled;
                bool canCreate = previousEnabled && !string.IsNullOrWhiteSpace(clipName);

                GUI.enabled = canCreate;
                bool create = GUILayout.Button("Create", GUILayout.Width(90f));
                GUI.enabled = previousEnabled;

                EditorGUILayout.EndHorizontal();

                if (cancel)
                {
                    CloseDialog();

                    return;
                }

                if (canCreate && create) ConfirmClip();
            }

            private void ConfirmClip()
            {
                if (string.IsNullOrWhiteSpace(clipName)) return;

                Action<string, float> createClip = CreateClip;
                string name = clipName.Trim();
                float initialDuration = duration;

                CloseDialog();
                EditorApplication.delayCall += () => createClip?.Invoke(name, initialDuration);
            }
        }

        void DrawAnimationClipsFoldDownButton()
        {
            if (currentMecanim == null) return;
            if (currentMecanim.runtimeAnimatorController == null) return;

            if (DropdownButton("Display quick selection menu for animation clips aready in animator"))
            {
                var clips = GetAllClipsFrom(currentMecanim);

                GenericMenu clipsMenu = new GenericMenu();
                clipsMenu.AddItem(new GUIContent("-- Clips In the Animator Controller --"), false, () => { });
                clipsMenu.AddItem(new GUIContent(""), false, () => { });
                clipsMenu.AddItem(new GUIContent(""), false, () => { });

                clipsMenu.AddItem(new GUIContent("None"), TargetClip == null, () => { TargetClip = null; });

                for (int i = 0; i < clips.Count; i++)
                {
                    var clp = clips[i];
                    clipsMenu.AddItem(new GUIContent(clp.name), TargetClip == clp, () => { TargetClip = clp; });
                }

                clipsMenu.ShowAsContext();
            }
        }

        enum EDesignedClipsView { All, Folders }
        enum EFolderClipFilter { All, Unassigned, AssignedInOtherFolders }

        EDesignedClipsView designedClipsView;
        EFolderClipFilter folderClipFilter = EFolderClipFilter.Unassigned;
        readonly HashSet<AnimationClip> assignedFolderClips = new HashSet<AnimationClip>();
        AnimationDesignerSave.DesignedClipFolder selectedClipFolder;
        string newFolderName;
        static Texture2D folderClipDragBars;
        Vector2 clipDragStart;
        readonly Dictionary<AnimationClip, ADClipSettings_Main> mainClipSetups = new Dictionary<AnimationClip, ADClipSettings_Main>();

        bool showDesignedClips;
        string designedClipSearch = "";
        string activeDesignedClipSearch = "";
        readonly Dictionary<AnimationClip, int> searchVariantIndices = new Dictionary<AnimationClip, int>();
        readonly HashSet<AnimationClip> expandedDesignedClips = new HashSet<AnimationClip>();
        readonly HashSet<AnimationClip> clipsWithVariants = new HashSet<AnimationClip>();
        readonly HashSet<AnimationClip> displayedDesignedClips = new HashSet<AnimationClip>();

        void DrawDesignedClipsList()
        {
            if (Event.current.type == EventType.Layout) activeDesignedClipSearch = designedClipSearch.Trim();

            bool searching = activeDesignedClipSearch.Length > 0;
            if (!searching) DrawExternalClipFolder();

            GUILayout.Space(6);

            Rect listArea = EditorGUILayout.BeginVertical();
            if (!searching && designedClipsView == EDesignedClipsView.Folders) HandleModelFolderDrop(listArea);

            Rect listHeader = EditorGUILayout.BeginHorizontal();
            if (!searching && designedClipsView == EDesignedClipsView.All) HandleModelFolderDrop(listHeader);

            DrawProjectAnimationClipsFoldDownButton();
            GUIContent title = new GUIContent(!searching && designedClipsView == EDesignedClipsView.Folders ? "Manage folders for designed clips:" : "Designed Clips List:");
            Rect available = GUILayoutUtility.GetRect(0f, 18f, GUILayout.ExpandWidth(true));
            float titleWidth = Mathf.Min(ADGUIResources.HeaderStyle.CalcSize(title).x, Mathf.Max(0f, available.width - 45f));
            float titleX = Mathf.Clamp(listHeader.center.x - titleWidth * 0.5f, available.xMin, available.xMax - titleWidth);

            Rect searchRect = available;
            searchRect.x += 5f;
            searchRect.y += 3;
            searchRect.width = Mathf.Max(0f, titleX - searchRect.x - 12f);

            designedClipSearch = EditorGUI.TextField(searchRect, designedClipSearch, EditorStyles.toolbarSearchField);

            GUI.Label(new Rect(titleX, available.y, titleWidth, available.height), title, ADGUIResources.HeaderStyle);

            if (searching)
            {
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(6);
                DrawDesignedClipSearchResults(activeDesignedClipSearch);
                EditorGUILayout.EndVertical();

                return;
            }

            Color background = GUI.backgroundColor;
            
            if (designedClipsView == EDesignedClipsView.All) GUI.backgroundColor = Color.green;
            if (GUILayout.Button("All", EditorStyles.miniButtonLeft, GUILayout.Width(30))) designedClipsView = EDesignedClipsView.All;
            
            GUI.backgroundColor = designedClipsView == EDesignedClipsView.Folders ? Color.green : background;
            if (GUILayout.Button("Folders", designedClipsView == EDesignedClipsView.All ? EditorStyles.miniButtonRight : EditorStyles.miniButtonMid, GUILayout.Width(60))) designedClipsView = EDesignedClipsView.Folders;

            if (designedClipsView == EDesignedClipsView.Folders)
            {
                if (GUILayout.Button(new GUIContent(" +", ADGUIResources.FindIcon("ADPackage/AD_Folder")), EditorStyles.miniButtonRight, GUILayout.Width(36)))
                {
                    selectedClipFolder = null;
                    newFolderName = "";
                }
            }

            GUI.backgroundColor = background;

            EditorGUILayout.EndHorizontal();
            GUILayout.Space(6);

            mainClipSetups.Clear();
            clipsWithVariants.Clear();

            foreach (var set in S.MainSetupsForClips)
            {
                if (set == null || !set.SettingsForClip) continue;

                if (set.SetIDHash != 0) clipsWithVariants.Add(set.SettingsForClip);
                if (set.SetIDHash == 0 || !mainClipSetups.ContainsKey(set.SettingsForClip)) mainClipSetups[set.SettingsForClip] = set.SetIDHash == 0 ? set : null;
            }

            if (designedClipsView == EDesignedClipsView.Folders)
            {
                DrawDesignedClipFolders();
                EditorGUILayout.EndVertical();

                return;
            }
            else
            {
                GUILayout.Space(4);
            }

            displayedDesignedClips.Clear();

            foreach (var folder in S.DesignedClipFolders)
            {
                EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
                bool expanded = !folder.Collapsed;
                Rect headerRect = EditorGUILayout.BeginHorizontal();
                HandleDesignedClipDrop(headerRect, folder);
                HandleDesignedFolderMenu(headerRect, folder);
                if (GUILayout.Button(ADGUIResources.GetFoldSimbol(expanded, true), EditorStyles.label, GUILayout.Width(22f), GUILayout.Height(19f))) expanded = !expanded;
                GUIContent folderContent = new GUIContent(" " + folder.Name + " (" + folder.Clips.Count + ")", ADGUIResources.FindIcon("ADPackage/AD_Folder"));
                if (GUILayout.Button(folderContent, EditorStyles.boldLabel, GUILayout.Height(19f))) expanded = !expanded;

                bool previousEnabled = GUI.enabled;
                GUI.enabled = previousEnabled && IsReady && !IsExportingAnimation && folder.Clips.Exists(clip => clip && mainClipSetups.ContainsKey(clip));
                bool export = GUILayout.Button(new GUIContent("Export", EditorGUIUtility.IconContent("AnimationClip Icon").image), GUILayout.Width(72f), GUILayout.Height(20f));
                GUI.enabled = previousEnabled;

                if (export) ShowFolderExportMenu(folder);
                EditorGUILayout.EndHorizontal();

                bool collapsed = !expanded;

                if (folder.Collapsed != collapsed)
                {
                    folder.Collapsed = collapsed;
                    S._SetDirty();
                }

                if (expanded) GUILayout.Space(2);

                foreach (var clip in folder.Clips)
                {
                    if (!clip || !mainClipSetups.ContainsKey(clip)) continue;

                    displayedDesignedClips.Add(clip);
                    if (expanded) DrawDesignedClipRow(clip);
                }

                if (expanded) GUILayout.Space(6);

                EditorGUILayout.EndVertical();
            }

            if (S.DesignedClipFolders.Count > 0 && displayedDesignedClips.Count < mainClipSetups.Count)
            {
                GUILayout.Space(4);
                EditorGUILayout.LabelField("Unassigned Clips", EditorStyles.boldLabel);
                GUILayout.Space(4);
            }

            foreach (var setup in S.MainSetupsForClips)
            {
                if (setup == null || !setup.SettingsForClip) continue;
                if (displayedDesignedClips.Add(setup.SettingsForClip)) DrawDesignedClipRow(setup.SettingsForClip);
            }

            if (mainClipSetups.Count == 0) EditorGUILayout.LabelField("No designed clips in this save.", EditorStyles.centeredGreyMiniLabel);
            else
            {
                GUILayout.Space(4);
            }

            EditorGUILayout.EndVertical();
            HandleDesignedClipDrop(listArea);
        }

        void HandleModelFolderDrop(Rect listArea)
        {
            Event evt = Event.current;
            if (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform) return;
            if (!listArea.Contains(evt.mousePosition)) return;

            bool modelFoldersAdded = false;

            foreach (var item in DragAndDrop.objectReferences)
            {
                if (!(item is ModelImporter) && !(item is GameObject && AssetDatabase.IsMainAsset(item))) continue;

                string path = item is ModelImporter importer ? importer.assetPath : AssetDatabase.GetAssetPath(item);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter)) continue;

                if (evt.type == EventType.DragUpdated)
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                    evt.Use();

                    return;
                }

                var folder = new AnimationDesignerSave.DesignedClipFolder();

                foreach (var asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
                {
                    if (asset is AnimationClip clip) folder.Clips.Add(clip);
                }

                if (folder.Clips.Count == 0) continue;

                string baseName = Path.GetFileNameWithoutExtension(path);
                folder.Name = baseName;

                int suffix = 2;

                while (S.DesignedClipFolders.Exists(other => string.Equals(other.Name, folder.Name, StringComparison.OrdinalIgnoreCase)))
                    folder.Name = baseName + " (" + suffix++ + ")";

                if (EnableUndo) Undo.RecordObject(S, "Import Model Clip Folder");

                foreach (var clip in folder.Clips) S.GetSetupForClip(S.MainSetupsForClips, clip, 0);

                S.DesignedClipFolders.Add(folder);
                selectedClipFolder = folder;
                newFolderName = null;
                modelFoldersAdded = true;

                S._SetDirty();
            }

            if (!modelFoldersAdded) return;

            DragAndDrop.AcceptDrag();
            evt.Use();

            InvalidateMorphClipCache();
            Repaint();
            GUIUtility.ExitGUI();
        }

        void DrawDesignedClipRow(AnimationClip clip)
        {
            bool hasVariants = clipsWithVariants.Contains(clip);
            bool expanded = hasVariants && expandedDesignedClips.Contains(clip);
            var main = mainClipSetups[clip];

            Color previousBackground = GUI.backgroundColor;
            if (clip == TargetClip) GUI.backgroundColor = Color.green;

            EditorGUILayout.BeginHorizontal();
            if (hasVariants)
            {
                Rect foldRect = GUILayoutUtility.GetRect(16f, 18f, GUILayout.Width(16f));
                bool open = EditorGUI.Foldout(foldRect, expanded, GUIContent.none);
                if (open) expandedDesignedClips.Add(clip);
                else expandedDesignedClips.Remove(clip);
            }
            else GUILayout.Space(20f);

            ADClipImporterUtilities.ClipField(GUIContent.none, clip, false, GUILayout.Width(55f));
            DrawDesignedClipName(main, clip.name);
            bool select = GUILayout.Button("Select", GUILayout.Width(48f));
            bool variant = GUILayout.Button("New Variant", GUILayout.Width(82f));

            ADInspectorGUI.RedGUIBackground();
            bool remove = GUILayout.Button(ADGUIResources.GUIC_Remove, ADGUIResources.ButtonStyle, GUILayout.Width(22f), GUILayout.Height(18f));
            GUI.backgroundColor = previousBackground;
            EditorGUILayout.EndHorizontal();

            if (select || variant)
            {
                SelectDesignedClip(clip, variant ? GetNewVariantHash(clip) : 0);
                showDesignedClips = select && ADInspectorGUI.IsRightMouseButton();
            }

            if (remove) ConfirmRemoveDesignedClip(clip);

            if (!expanded) return;

            int variantIndex = 0;
            foreach (var version in S.MainSetupsForClips)
            {
                if (version == null || version.SettingsForClip != clip || version.SetIDHash == 0) continue;

                variantIndex++;

                if (clip == TargetClip && version.SetIDHash == SelectedSetupHash) GUI.backgroundColor = Color.green;

                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(36f);
                string prefix = GetVariantLabelPrefix(version, variantIndex);
                GUILayout.Label(prefix, GUILayout.ExpandWidth(false));
                DrawDesignedClipName(version, string.Empty);
                bool selectVersion = GUILayout.Button("Select", GUILayout.Width(48f));
                ADInspectorGUI.RedGUIBackground();
                bool removeVersion = GUILayout.Button(ADGUIResources.GUIC_Remove, ADGUIResources.ButtonStyle, GUILayout.Width(22f), GUILayout.Height(18f));
                GUI.backgroundColor = previousBackground;
                EditorGUILayout.EndHorizontal();

                if (selectVersion)
                {
                    SelectDesignedClip(clip, version.SetIDHash);
                    showDesignedClips = ADInspectorGUI.IsRightMouseButton();
                }

                if (removeVersion) QueueRemoveVariant(clip, version.SetIDHash);
            }
        }

        void ConfirmRemoveDesignedClip(AnimationClip clip)
        {
            AnimationDesignerSave save = S;
            string prompt = "Remove \"" + clip.name + "\" from this Designer Save? Any settings and variants for this clip in this Animation Designer Save (" + S.name + ") will be removed.";

            if (!save.OwnsEmptyClip(clip)) prompt += "\n\nThe animation file in the Project will be kept.";

            if (EditorUtility.DisplayDialog("Remove Clip Design", prompt, "Remove", "Cancel"))
            {
                QueueEditorEvent(() =>
                {
                    if (TargetClip == clip)
                    {
                        TargetClip = null;
                        SelectedSetupHash = 0;
                    }

                    save.RemoveSaveDataForClip(clip);
                    InvalidateMorphClipCache();
                    Repaint();
                });
            }
        }

        static string GetDesignedClipSearchLabel(ADClipSettings_Main set, int index, string query)
        {
            string sourceName = set.SettingsForClip.name;
            string label = sourceName;

            if (set.SetIDHash != 0) label = GetVariantMenuLabel(set, index) + " (variant)";
            else if (!string.IsNullOrEmpty(set.AlternativeName) && set.AlternativeName != label) label += "  -  " + set.AlternativeName;

            if (sourceName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return label;
            if (label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return label;
            if (set.AlternativeName != null && set.AlternativeName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return label;

            return null;
        }

        void DrawDesignedClipSearchResults(string query)
        {
            searchVariantIndices.Clear();
            bool found = false;

            foreach (var set in S.MainSetupsForClips)
            {
                if (set == null || !set.SettingsForClip) continue;

                AnimationClip clip = set.SettingsForClip;
                int index = 0;

                if (set.SetIDHash != 0)
                {
                    searchVariantIndices.TryGetValue(clip, out index);
                    searchVariantIndices[clip] = ++index;
                }

                string label = GetDesignedClipSearchLabel(set, index, query);

                if (label == null) continue;

                found = true;
                Color previousBackground = GUI.backgroundColor;
                EditorGUILayout.BeginHorizontal();
                ADClipImporterUtilities.ClipField(GUIContent.none, clip, false, GUILayout.Width(55f));
                bool nameClicked = GUILayout.Button(new GUIContent(label, label), EditorStyles.label, GUILayout.MinWidth(30f), GUILayout.ExpandWidth(true));

                if (TargetClip == clip && SelectedSetupHash == set.SetIDHash) GUI.backgroundColor = Color.green;

                bool select = GUILayout.Button("Select", GUILayout.Width(48f));
                ADInspectorGUI.RedGUIBackground();
                bool remove = GUILayout.Button(ADGUIResources.GUIC_Remove, ADGUIResources.ButtonStyle, GUILayout.Width(22f), GUILayout.Height(18f));
                GUI.backgroundColor = previousBackground;
                EditorGUILayout.EndHorizontal();

                if (nameClicked || select)
                {
                    if (nameClicked)
                    {
                        designedClipSearch = string.Empty;
                        GUI.FocusControl(null);
                    }

                    SelectDesignedClip(clip, set.SetIDHash);
                    showDesignedClips = ADInspectorGUI.IsRightMouseButton();
                }

                if (remove)
                {
                    if (set.SetIDHash == 0) ConfirmRemoveDesignedClip(clip);
                    else QueueRemoveVariant(clip, set.SetIDHash);
                }
            }

            if (!found) EditorGUILayout.LabelField("No matching clips or variants.", EditorStyles.centeredGreyMiniLabel);
        }

        void SelectDesignedClip(AnimationClip clip, int variantHash)
        {
            TargetClip = clip;

            if (_validate_lastClipSwitch != clip) OnClipSwitch();

            SelectedSetupHash = variantHash;
        }

        void DrawDesignedClipFolders()
        {
            var folders = S.DesignedClipFolders;
            if (selectedClipFolder != null && !folders.Contains(selectedClipFolder)) selectedClipFolder = null;

            if (newFolderName != null)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label("Name new folder:", GUILayout.ExpandWidth(false));
                newFolderName = EditorGUILayout.TextField(newFolderName);
                string name = newFolderName.Trim();

                bool enabled = GUI.enabled;
                GUI.enabled = enabled && name.Length > 0 && !name.Contains("/") && !folders.Exists(folder => string.Equals(folder.Name, name, StringComparison.OrdinalIgnoreCase));
                if (GUILayout.Button("Create", GUILayout.Width(55f)))
                {
                    if (EnableUndo) Undo.RecordObject(S, "Add Clip Folder");
                    folders.Add(new AnimationDesignerSave.DesignedClipFolder { Name = name });
                    newFolderName = null;
                    S._SetDirty();
                }
                GUI.enabled = enabled;
                if (GUILayout.Button("Cancel", GUILayout.Width(55f))) newFolderName = null;
                EditorGUILayout.EndHorizontal();
            }

            GUILayout.Space(5);
            for (int i = 0; i < folders.Count; i++)
            {
                var folder = folders[i];

                EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
                Color headerBackground = GUI.backgroundColor;
                if (selectedClipFolder == folder) GUI.backgroundColor = Color.green;
                Rect headerRect = EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUI.backgroundColor = headerBackground;

                HandleDesignedClipDrop(headerRect, folder);
                HandleDesignedFolderMenu(headerRect, folder);
                if (GUILayout.Button(new GUIContent(ADGUIResources.FindIcon("ADPackage/AD_Folder"), "Select or collapse folder"), EditorStyles.label, GUILayout.Width(20f), GUILayout.Height(18f))) selectedClipFolder = selectedClipFolder == folder ? null : folder;
                GUILayout.Space(2);
                DrawDesignedClipFolderName(folder);
                if (GUILayout.Button(selectedClipFolder == folder ? "Collapse" : "Select", GUILayout.Width(60f))) selectedClipFolder = selectedClipFolder == folder ? null : folder;

                Color previousBackground = GUI.backgroundColor;
                ADInspectorGUI.RedGUIBackground();
                bool remove = GUILayout.Button(new GUIContent(ADGUIResources.GUIC_Remove.image, "Remove folder and its assignments. Clip settings are preserved."), ADGUIResources.ButtonStyle, GUILayout.Width(22f), GUILayout.Height(20f));
                GUI.backgroundColor = previousBackground;
                EditorGUILayout.EndHorizontal();

                if (selectedClipFolder == folder && !remove) DrawDesignedFolderContents(folder);
                EditorGUILayout.EndVertical();

                if (remove)
                {
                    if (EnableUndo) Undo.RecordObject(S, "Remove Clip Folder");
                    folders.RemoveAt(i--);
                    if (selectedClipFolder == folder) selectedClipFolder = null;

                    S._SetDirty();
                }
            }

            if (selectedClipFolder == null) return;

            var currentFolder = selectedClipFolder;
            ADInspectorGUI.DrawUILineCommon(12);

            Color filterBackground = GUI.backgroundColor;
            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = folderClipFilter == EFolderClipFilter.All ? Color.green : filterBackground;
            if (GUILayout.Button("All", EditorStyles.miniButtonLeft)) folderClipFilter = EFolderClipFilter.All;
            GUI.backgroundColor = folderClipFilter == EFolderClipFilter.Unassigned ? Color.green : filterBackground;
            if (GUILayout.Button("Unassigned", EditorStyles.miniButtonMid)) folderClipFilter = EFolderClipFilter.Unassigned;
            GUI.backgroundColor = folderClipFilter == EFolderClipFilter.AssignedInOtherFolders ? Color.green : filterBackground;
            if (GUILayout.Button("Assigned in other folders", EditorStyles.miniButtonRight)) folderClipFilter = EFolderClipFilter.AssignedInOtherFolders;
            GUI.backgroundColor = filterBackground;
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);

            assignedFolderClips.Clear();
            foreach (var folder in folders)
            {
                if (folder == currentFolder) continue;

                foreach (var clip in folder.Clips) assignedFolderClips.Add(clip);
            }

            foreach (var clip in mainClipSetups.Keys)
            {
                if (currentFolder.Clips.Contains(clip)) continue;

                bool assigned = assignedFolderClips.Contains(clip);
                if (folderClipFilter == EFolderClipFilter.Unassigned && assigned) continue;
                if (folderClipFilter == EFolderClipFilter.AssignedInOtherFolders && !assigned) continue;

                EditorGUILayout.BeginHorizontal();
                DrawDraggableFolderClip(clip);
                EditorGUILayout.EndHorizontal();
            }
        }

        void DrawDesignedFolderContents(AnimationDesignerSave.DesignedClipFolder currentFolder)
        {
            GUILayout.Space(4);

            for (int i = 0; i < currentFolder.Clips.Count; i++)
            {
                AnimationClip clip = currentFolder.Clips[i];
                if (!clip || !mainClipSetups.ContainsKey(clip)) continue;

                Rect row = EditorGUILayout.BeginHorizontal();
                if (Event.current.type != EventType.Repaint) HandleFolderReorder(row, currentFolder, i);
                DrawDraggableFolderClip(clip);
                if (GUILayout.Button("Remove from this folder", GUILayout.Width(150f)))
                {
                    if (EnableUndo) Undo.RecordObject(S, "Remove Clip From Folder");
                    currentFolder.Clips.RemoveAt(i--);
                    S._SetDirty();
                }
                EditorGUILayout.EndHorizontal();
                if (Event.current.type == EventType.Repaint) HandleFolderReorder(row, currentFolder, i);
            }

            GUILayout.Space(3f);
            Rect dropArea = GUILayoutUtility.GetRect(0f, 38f, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(dropArea, new Color(0.18f, 0.25f, 0.19f));

            GUIContent caption = new GUIContent("Drag & Drop Animation Clips Here");
            GUIStyle label = EditorStyles.whiteLabel;
            Vector2 size = label.CalcSize(caption);
            Rect captionRect = new Rect(Mathf.Round(dropArea.center.x - size.x * 0.5f), Mathf.Round(dropArea.center.y - size.y * 0.5f), size.x, size.y);
            Rect iconRect = new Rect(captionRect.x - 20f, dropArea.center.y - 8f, 16f, 16f);

            if (iconRect.x >= dropArea.x) GUI.DrawTexture(iconRect, ADGUIResources.Tex_Drag, ScaleMode.ScaleToFit);
            GUI.Label(captionRect, caption, label);

            HandleDesignedClipDrop(dropArea, currentFolder);
        }

        void HandleDesignedClipDrop(Rect area, AnimationDesignerSave.DesignedClipFolder folder = null)
        {
            Event evt = Event.current;
            if (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform) return;
            if (!area.Contains(evt.mousePosition)) return;
            if (!S) return;

            bool added = false;

            foreach (var item in DragAndDrop.objectReferences)
            {
                if (!(item is AnimationClip clip) || !EditorUtility.IsPersistent(clip)) continue;
                if (folder != null && folder.Clips.Contains(clip)) continue;
                if (folder == null && S.MainSetupsForClips.Exists(set => set != null && set.SettingsForClip == clip)) continue;

                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                if (evt.type == EventType.DragUpdated)
                {
                    evt.Use();

                    return;
                }

                if (!added && EnableUndo) Undo.RecordObject(S, folder == null ? "Add Designed Clips" : "Add Clips To Folder");

                S.GetSetupForClip(S.MainSetupsForClips, clip, 0);
                if (folder != null) folder.Clips.Add(clip);
                added = true;
            }

            if (!added) return;

            DragAndDrop.AcceptDrag();
            evt.Use();

            S._SetDirty();
            InvalidateMorphClipCache();
            Repaint();
            GUIUtility.ExitGUI();
        }

        void HandleDesignedFolderMenu(Rect rect, AnimationDesignerSave.DesignedClipFolder folder)
        {
            Event evt = Event.current;
            if (!rect.Contains(evt.mousePosition)) return;

            if (evt.type == EventType.ContextClick)
            {
                evt.Use();

                return;
            }

            if (evt.type != EventType.MouseDown) return;
            if (evt.button != 1 && !(Application.platform == RuntimePlatform.OSXEditor && evt.control && evt.button == 0)) return;

            evt.Use();
            if (!ADInspectorGUI.IsRightMouseButton()) return;

            AnimationDesignerSave save = S;
            int index = save.DesignedClipFolders.IndexOf(folder);
            GenericMenu menu = new GenericMenu();

            void MoveFolder(int direction)
            {
                int source = save.DesignedClipFolders.IndexOf(folder);
                if (source < 0) return;

                int destination = source + direction;
                if (destination < 0 || destination >= save.DesignedClipFolders.Count) return;

                if (EnableUndo) Undo.RecordObject(save, "Reorder Clip Folders");
                save.DesignedClipFolders.RemoveAt(source);
                save.DesignedClipFolders.Insert(destination, folder);

                save._SetDirty();
                Repaint();
            }

            if (index > 0) menu.AddItem(new GUIContent("Move up in order"), false, () => MoveFolder(-1));
            else menu.AddDisabledItem(new GUIContent("Move up in order"));

            if (index >= 0 && index < save.DesignedClipFolders.Count - 1) menu.AddItem(new GUIContent("Move down in order"), false, () => MoveFolder(1));
            else menu.AddDisabledItem(new GUIContent("Move down in order"));

            menu.ShowAsContext();
        }

        void DrawDesignedClipFolderName(AnimationDesignerSave.DesignedClipFolder folder)
        {
            string name = EditorGUILayout.DelayedTextField(folder.Name, GUILayout.MinWidth(30f)).Trim();
            GUILayout.Label("(" + folder.Clips.Count + ")", GUILayout.ExpandWidth(false));

            if (name == folder.Name) return;
            if (name.Length == 0 || name.Contains("/")) return;
            if (S.DesignedClipFolders.Exists(other => other != folder && string.Equals(other.Name, name, StringComparison.OrdinalIgnoreCase))) return;

            if (EnableUndo) Undo.RecordObject(S, "Rename Clip Folder");
            folder.Name = name;

            S._SetDirty();
        }

        void DrawDraggableFolderClip(AnimationClip clip)
        {
            Rect dragRect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight, GUILayout.MinWidth(20f));
            Rect nameRect = dragRect;
            nameRect.xMin += 18f;

            if (!folderClipDragBars) folderClipDragBars = Resources.Load<Texture2D>("ADPackage/AD_DragBars");
            if (folderClipDragBars) GUI.DrawTexture(new Rect(dragRect.x, dragRect.center.y - 8f, 16f, 16f), folderClipDragBars, ScaleMode.ScaleToFit);

            GUI.Label(nameRect, clip.name, EditorStyles.helpBox);
            EditorGUIUtility.AddCursorRect(dragRect, MouseCursor.Pan);
            GUILayout.Label(clip.length.ToString("0.00") + " s", GUILayout.Width(52f));
            ADClipImporterUtilities.ClipField(GUIContent.none, clip, false, GUILayout.Width(55f));

            Event evt = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive, dragRect);
            if (evt.type == EventType.MouseDown && evt.button == 0 && dragRect.Contains(evt.mousePosition))
            {
                GUIUtility.hotControl = id;
                clipDragStart = evt.mousePosition;
                evt.Use();
            }

            if (GUIUtility.hotControl != id) return;

            if (evt.type == EventType.MouseDrag && (evt.mousePosition - clipDragStart).sqrMagnitude >= 16f)
            {
                DragAndDrop.PrepareStartDrag();
                DragAndDrop.objectReferences = new UnityEngine.Object[] { clip };
                DragAndDrop.StartDrag(clip.name);
                GUIUtility.hotControl = 0;
                evt.Use();
            }
            else if (evt.type == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                evt.Use();
            }
        }

        void HandleFolderReorder(Rect row, AnimationDesignerSave.DesignedClipFolder folder, int rowIndex)
        {
            Event evt = Event.current;
            if (!row.Contains(evt.mousePosition)) return;
            if (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform && evt.type != EventType.Repaint) return;
            if (evt.type == EventType.Repaint && DragAndDrop.visualMode != DragAndDropVisualMode.Move) return;

            var objects = DragAndDrop.objectReferences;
            if (objects.Length != 1) return;

            var clip = objects[0] as AnimationClip;
            if (!clip) return;

            int source = folder.Clips.IndexOf(clip);
            if (source < 0) return;

            bool below = evt.mousePosition.y >= row.center.y;
            int destination = below ? rowIndex + 1 : rowIndex;
            if (source < destination) destination--;

            if (evt.type == EventType.Repaint)
            {
                if (source != destination) EditorGUI.DrawRect(new Rect(row.x, below ? row.yMax - 2f : row.y, row.width, 2f), Color.green);

                return;
            }

            DragAndDrop.visualMode = DragAndDropVisualMode.Move;
            if (evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                if (source != destination)
                {
                    if (EnableUndo) Undo.RecordObject(S, "Reorder Folder Clips");
                    folder.Clips.RemoveAt(source);
                    folder.Clips.Insert(destination, clip);

                    S._SetDirty();
                }
            }

            evt.Use();
            Repaint();
        }

        void DrawDesignedClipName(ADClipSettings_Main set, string fallback)
        {
            string name = set != null && !string.IsNullOrEmpty(set.AlternativeName) ? set.AlternativeName : fallback;
            string edited = EditorGUILayout.DelayedTextField(name, GUILayout.MinWidth(30f));

            if (set == null || string.IsNullOrEmpty(edited) || edited == name) return;

            if (EnableUndo) Undo.RecordObject(S, "Rename Clip Version");
            set.AlternativeName = edited;
            set.AlternativeUsePrefix = false;
            S._SetDirty();
        }

        void QueueRemoveVariant(AnimationClip clip, int hash)
        {
            if (hash == 0) return;

            AnimationDesignerSave save = S;
            QueueEditorEvent(() =>
            {
                if (EnableUndo) Undo.RegisterCompleteObjectUndo(save, "Remove Clip Variant");
                bool Matches(IADSettings set) => set != null && set.SettingsForClip == clip && set.SetIDHash == hash;

                save.MainSetupsForClips.RemoveAll(Matches);
                save.ElasticnessSetupsForClips.RemoveAll(Matches);
                save.ModificatorsSetupsForClips.RemoveAll(Matches);
                save.IKSetupsForClips.RemoveAll(Matches);
                save.MorphingSetupsForClips.RemoveAll(Matches);
                save.RemoveModuleSetups(Matches);

                if (TargetClip == clip && SelectedSetupHash == hash) SelectedSetupHash = 0;
                save._SetDirty();
                Repaint();
            });
        }

        int GetNewVariantHash(AnimationClip clip)
        {
            var versions = S.GetAllDesignerSetsFor(clip);
            int number = versions.Count + 1;
            int hash;

            do
            {
                hash = (number++).ToString().GetHashCode();
            }
            while (hash == 0 || versions.Exists(set => set.SetIDHash == hash));

            return hash;
        }

        int latestProjAnimsGuidsCount = 0;
        List<AnimationClip> latestProjAnimClipAssets = new List<AnimationClip>();

        void DrawProjectAnimationClipsFoldDownButton()
        {
            if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_SearchDirectory, "Clicking it first time will trigger project scan for Animation Clips!\n\nDisplay quick selection menu for animation clips found in project (trying to display only ones which will work with the current armature setup)"), EditorStyles.label, GUILayout.Width(28), GUILayout.Height(18)))
            {
                List<AnimationClip> clips = new List<AnimationClip>();
                List<string> clipNames = new List<string>();

                try
                {
                    string animTypeName = "fitting";
                    bool humano = false;

                    if (latestAnimator != null)
                    {
                        if (latestAnimator.IsHuman())
                        {
                            animTypeName = "Humanoid";
                            humano = true;
                        }
                        else
                        {
                            if (currentLegacy) animTypeName = "Legacy";
                            else if (currentMecanim) animTypeName = "Generic";
                        }
                    }

                    string title = "Searching project for " + animTypeName + " animation clips...";
                    string info = "Searching the next time will be faster...";

                    string[] guids = AssetDatabase.FindAssets(string.Format("t:{0}", typeof(AnimationClip).ToString().Replace("UnityEngine.", "")));
                    bool search = true;

                    if (latestProjAnimClipAssets.Count > 0)
                    {
                        if (latestProjAnimsGuidsCount == guids.Length) search = false;
                    }

                    if (search)
                    {
                        latestProjAnimClipAssets.Clear();
                        latestProjAnimsGuidsCount = guids.Length;

                        for (int i = 0; i < guids.Length; i++)
                        {
                            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                            AnimationClip asset = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
                            if (asset != null) latestProjAnimClipAssets.Add(asset);

                            if (i == 0 || i % 50 == 0)
                            {
                                if (EditorUtility.DisplayCancelableProgressBar(title, info, (float)i / (float)guids.Length))
                                { EditorUtility.ClearProgressBar(); latestProjAnimsGuidsCount = 0; return; }
                            }
                        }
                    }

                    // Choosing right animation clips
                    info = "Choosing right animation clips...";

                    for (int i = 0; i < latestProjAnimClipAssets.Count; i++)
                    {
                        var clip = latestProjAnimClipAssets[i];
                        bool add = false;

                        if (S.LatestAnimator.IsHuman())
                        {
                            if (clip.isHumanMotion && clip.humanMotion) add = true;
                        }
                        else
                        {
                            if (currentMecanim)
                            {
                                if (!clip.isHumanMotion && !clip.humanMotion && clip.legacy == false) add = true;
                            }
                            else if (currentLegacy)
                            {
                                if (!clip.isHumanMotion && !clip.humanMotion && clip.legacy) add = true;
                            }
                        }

                        if (add)
                            if (clips.Contains(clip) == false)
                            {
                                clips.Add(clip);

                                var mainAsset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(clip));
                                string clipPath = System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(clip)).ToLower();

                                string nme = clip.name;
                                string nmeToLower = nme.ToLower();
                                string foldName = "";

                                string category = "";

                                if (nmeToLower.Contains("idle")) category = "Idle";
                                else if (nmeToLower.Contains("walk")) category = "Walk";
                                else if (nmeToLower.Contains("run")) category = "Run";
                                else if (nmeToLower.Contains("jog")) category = "Jog";
                                else if (nmeToLower.Contains("sprint")) category = "Sprint";
                                else if (nmeToLower.Contains("attack")) category = "Attack";
                                else if (nmeToLower.Contains("hit")) category = "Hit";
                                else if (nmeToLower.Contains("damage")) category = "Damage";
                                else if (nmeToLower.Contains("jump")) category = "Jump";
                                else if (nmeToLower.Contains("skill")) category = "Skill";
                                else if (nmeToLower.Contains("punch")) category = "Punch";
                                else if (nmeToLower.Contains("dash")) category = "Dash";

                                if (!humano)
                                {
                                    if (!string.IsNullOrWhiteSpace(nme))
                                    {
                                        if (clip.name.Contains("|"))
                                        {
                                            string preName = clip.name.Substring(0, clip.name.IndexOf('|'));
                                            category = ":" + preName;
                                        }
                                    }
                                }

                                if (mainAsset != null)
                                    if (mainAsset.name.Length > 6)
                                        nme += "  (" + mainAsset.name + ")";

                                if (category == "")
                                {
                                    foldName = "Others/" + clip.name;
                                    //if (clip.name.Length > 4) foldName = "Others/" + clip.name.Substring(0, Mathf.Min(clip.name.Length, 6)).ToLower();
                                }
                                else
                                {
                                    foldName = category;
                                }

                                //if (mainAsset != null) nme += " (" + mainAsset.name + ")";

                                if (clip.name != clipPath) clipNames.Add(foldName + "/" + nme);
                                else
                                {
                                    if (clip.name.Length > 4)
                                    {
                                        clipNames.Add(foldName + "/" + nme);
                                    }
                                    else
                                    {
                                        clipNames.Add(nme);
                                    }
                                }
                            }

                        if (i % 10 == 0) EditorUtility.DisplayProgressBar(title, info, (float)i / (float)guids.Length);
                    }

                }
                catch (Exception)
                {
                    EditorUtility.ClearProgressBar();
                }

                EditorUtility.ClearProgressBar();

                if (clips.Count > 0)
                {

                    _SelectorHelperId = "prjClp";
                    AnimationDesignerWindow.ShowElementsSelector(latestAnimator.IsHuman() ? "Choose Project Humanoid Animation Clip" : "Choose Project Animation Clip", clips, clipNames, AnimationDesignerWindow.GetMenuDropdownRect(), true);

                }

            }
        }

        public static AnimationClip _CopyFrom_Clip;
        public static AnimationDesignerSave _CopyFrom_Setup;
        public static int _CopyFrom_VersHash = 0;

        void RenameSelectedClipVariant(bool usePrefix)
        {
            var set = _anim_MainSet;

            string currentName = string.IsNullOrEmpty(set.AlternativeName) ? TargetClip.name : set.AlternativeName;

            ADCollectionUtils.RequestRename(this, null, currentName, newName =>
            {
                set.AlternativeName = newName;
                set.AlternativeUsePrefix = usePrefix;
            });
        }

        static string GetVariantLabelPrefix(ADClipSettings_Main set, int index) => "Version " + index + (string.IsNullOrEmpty(set.AlternativeName) ? "" : " -");

        static string GetVariantMenuLabel(ADClipSettings_Main set, int index)
        {
            if (set.SetIDHash == 0) return "Main Animation Design";

            string label = GetVariantLabelPrefix(set, index);
            if (!string.IsNullOrEmpty(set.AlternativeName)) label += " " + set.AlternativeName.Replace('/', '\uFF0F');

            return label;
        }

        void DuplicateAndSelectVariant(AnimationDesignerSave save, AnimationClip clip, int sourceHash)
        {
            if (!save || S != save || TargetClip != clip) return;

            if (EnableUndo) Undo.RegisterCompleteObjectUndo(save, "Duplicate Designer Set");

            int hash = save.DuplicateDesignerSet(clip, sourceHash);
            SelectDesignedClip(clip, hash);
            Repaint();
        }

        void DrawAdditionalClipSetupButton()
        {
            if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Add, "If you want to create more animation clips variants out of this one source animation clip or select ones already added"), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(18)))
            {
                var allVersions = S.GetAllDesignerSetsFor(TargetClip);

                if (Event.current != null)
                {

                    if (allVersions.Count == 1 || Event.current.button == 0)
                    {

                        GenericMenu draftsMenu = new GenericMenu();
                        draftsMenu.AddItem(new GUIContent("+ Create Additional Variant for the Clip +"), false, () =>
                        {
                            SelectedSetupHash = GetNewVariantHash(TargetClip);
                            //_toSet_AdditionalDesignerSetSwitchTo = TargetClip.name + " - Version " + (allVersions.Count + 1).ToString();
                        });

                        draftsMenu.AddItem(new GUIContent("+ Duplicate current set as new variant +"), false, () =>
                        {
                            AnimationDesignerSave save = S;
                            AnimationClip clip = TargetClip;
                            int sourceHash = SelectedSetupHash;

                            QueueEditorEvent(() => DuplicateAndSelectVariant(save, clip, sourceHash));
                            Repaint();
                        });

                        if (_CopyFrom_Clip == null || _CopyFrom_Clip != TargetClip)
                        {
                            draftsMenu.AddItem(new GUIContent("Copy all setup of this AnimationClip variant"), false, () =>
                            {
                                _CopyFrom_Clip = TargetClip;
                                _CopyFrom_Setup = S;
                                _CopyFrom_VersHash = _anim_MainSet.SetIDHash;
                            });
                        }

                        if (_CopyFrom_Clip != null && _CopyFrom_Clip != TargetClip)
                        {
                            draftsMenu.AddItem(new GUIContent("+ Paste all setup from " + _CopyFrom_Clip.name), false, () =>
                            {
                                //copyy(_CopyFrom_Setup, _CopyFrom_Clip, _CopyFrom_VersHash, S, TargetClip, _anim_MainSet.SetIDHash);
                                //AnimationDesignerSave.CopyAllSettingsFromTo(_CopyFrom_Setup, _CopyFrom_Clip, _CopyFrom_VersHash, S, TargetClip, _anim_MainSet.SetIDHash);

                                var fromS = _CopyFrom_Setup;
                                var fromC = _CopyFrom_Clip;
                                var fromH = _CopyFrom_VersHash;

                                QueueEditorEvent(() =>
                                {
                                    fromS.CopySettingsFromTo(fromC, fromH, _anim_MainSet.SetIDHash, S, TargetClip);
                                });

                                _CopyFrom_Clip = null;
                                _CopyFrom_Setup = null;
                                _CopyFrom_VersHash = 0;
                            });
                        }

                        draftsMenu.AddItem(GUIContent.none, false, () => { });
                        draftsMenu.AddItem(GUIContent.none, false, () => { });

                        for (int i = 0; i < allVersions.Count; i++)
                        {
                            ADClipSettings_Main set = allVersions[i];
                            string display = GetVariantMenuLabel(set, i);
                            draftsMenu.AddItem(new GUIContent(display), SelectedSetupHash == set.SetIDHash, () => SelectDesignedClip(set.SettingsForClip, set.SetIDHash));
                        }

                        draftsMenu.AddItem(GUIContent.none, false, () => { });

                        draftsMenu.AddItem(new GUIContent("Rename current selected clip variant"), false, () => RenameSelectedClipVariant(false));

                        draftsMenu.AddItem(new GUIContent("Rename current selected clip variant (with 'AC_' prefix)"), false, () => RenameSelectedClipVariant(true));


                        if (_anim_MainSet != allVersions[0])
                        {
                            draftsMenu.AddSeparator("");
                            draftsMenu.AddSeparator("");
                            draftsMenu.AddItem(new GUIContent("X REMOVE selected clip variant"), false, () =>
                            {
                                QueueRemoveVariant(TargetClip, SelectedSetupHash);
                            });
                        }

                        draftsMenu.ShowAsContext();
                    }
                    else // Copy Button
                    {

                        GenericMenu draftsMenu = new GenericMenu();
                        draftsMenu.AddItem(new GUIContent("< Choose Clip Set To Copy Settings From >"), false, () => { });
                        draftsMenu.AddItem(GUIContent.none, false, () => { });

                        for (int i = 0; i < allVersions.Count; i++)
                        {
                            var set = allVersions[i];
                            if (_anim_MainSet.SetIDHash == set.SetIDHash) continue;

                            string display = GetVariantMenuLabel(set, i);

                            int fromId = set.SetIDHash;
                            int toId = _anim_MainSet.SetIDHash;
                            AnimationClip clp = TargetClip;

                            draftsMenu.AddItem(new GUIContent("Copy from '" + display + "'"), _anim_MainSet.SetIDHash == set.SetIDHash, () =>
                            {
                                QueueEditorEvent(() =>
                                {
                                    S.CopySettingsFromTo(clp, fromId, toId, S, null);
                                });
                            });
                        }

                        draftsMenu.ShowAsContext();

                    }
                }
            }
        }

        public static bool _TopDisplayExtraTools = false;
        void DrawExtraTopToolsSwitchButton()
        {
            if (_TopDisplayExtraTools) GUI.backgroundColor = new Color(0.7f, 1f, 0.7f, 1f); else GUI.backgroundColor = new Color(0.7f, 0.7f, 0.7f, 1f);

            //if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Tweaks, "Display more tools"), ADGUIResources.ButtonStyle, GUILayout.Width(20), GUILayout.Height(18)))
            //{
            //    _TopDisplayExtraTools = !_TopDisplayExtraTools;
            //}

            _TopDisplayExtraTools = false; // Turns out not needed for now

            GUI.backgroundColor = Color.white;
        }

        void DrawExtraTopToolsBar()
        {
            bool previousEnabled = GUI.enabled;

            GUILayout.Space(6);
            EditorGUILayout.BeginHorizontal();

            GUILayout.FlexibleSpace();
            ADInspectorGUI.RedGUIBackground();

            if (TargetClip == null || ProjectFileSave == null) GUI.enabled = false;

            if (GUILayout.Button(new GUIContent("Remove Clip Design", ADGUIResources.Tex_Remove, "Removes clip design and variant versions for currently selected AnimationClip (Work With Clip field)"), ADGUIResources.ButtonStyle, GUILayout.Width(160), GUILayout.Height(18)))
            {
                int index = 0;
                for (int i = 0; i < ProjectFileSave.MainSetupsForClips.Count; i++)
                {
                    if (ProjectFileSave.MainSetupsForClips[i].settingsForClip == TargetClip) { index = i; break; }
                }

                ProjectFileSave.RemoveSaveDataForClip(TargetClip);
                SelectedSetupHash = 0;

                if (ProjectFileSave.MainSetupsForClips.Count > 0)
                {
                    index = Mathf.Clamp(index - 1, 0, ProjectFileSave.MainSetupsForClips.Count - 1);
                    TargetClip = ProjectFileSave.MainSetupsForClips[index].settingsForClip;
                }
                else
                {
                    TargetClip = null;
                }

                InvalidateMorphClipCache();
            }

            GUI.enabled = previousEnabled;
            ADInspectorGUI.RestoreGUIBackground();


            EditorGUILayout.EndHorizontal();
            GUILayout.Space(4);
        }

        bool DropdownButton(string tooltip, bool dropRight = false)
        {
            Texture2D foldTex = dropRight ? ADGUIResources.Tex_RightFold : ADGUIResources.Tex_DownFold;
            if (GUILayout.Button(new GUIContent(foldTex, tooltip), EditorStyles.label, GUILayout.Width(16), GUILayout.Height(16))) return true;
            return false;
        }


        void DrawCategoriesTab()
        {

            GUILayout.Space(4);
            DrawCategorySelector(ref Category);

            bool drewComments = Category != ECategory.Custom && DrawSetupComments(ADModule_Comment.ECommentDisplay.AlwaysBelowBookmarks);
            if (!drewComments) GUILayout.Space(3);

            GUI.color = new Color(0.7f, 1f, 0.7f, preGuiC.a);
            GUI.backgroundColor = GUI.color;
            EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
            GUI.backgroundColor = preBG;
            GUI.color = preGuiC;

            if ((debugTabFoldout || updateDesigner == false) && Category != ECategory.Setup)
            {
                GUILayout.Space(4);

                if (debugTabFoldout)
                    EditorGUILayout.HelpBox("Now Focusing on Model Setup Pose", MessageType.Info);
                else
                    EditorGUILayout.HelpBox("Disabled all effects to compare animations", MessageType.Info);

                GUILayout.Space(4);
            }
            else
            {
                if (Category != ECategory.Setup && _anim_MainSet == null)
                {
                    EditorGUILayout.HelpBox("Lacking main setup data for animation clip!", MessageType.Error);
                }
                else
                {
                    if (Category != ECategory.Morphing) morphClipCacheSave = null;

                    switch (Category)
                    {
                        case ECategory.Setup: DrawSetupTab(); break;
                        case ECategory.IK: DrawIKTab(); break;
                        case ECategory.Modifiers: DrawModificatorsTab(); break;
                        //case ECategory.Springs: DrawSpringsTab(); break;
                        case ECategory.Elasticity: DrawElasticnessTab(); break;
                        case ECategory.Morphing: DrawMorphingTab(); break;
                        case ECategory.Custom: DrawCustomModulesTab(); break;
                    }
                }
            }

            EditorGUILayout.EndVertical();

        }


        #region Section Buttons

        public static Texture2D Tex_Play { get { if (__texPlay != null) return __texPlay; __texPlay = Resources.Load<Texture2D>("ADPackage/AD_Play"); return __texPlay; } }
        private static Texture2D __texPlay = null;
        public static Texture2D Tex_Stop { get { if (__texStp != null) return __texStp; __texStp = Resources.Load<Texture2D>("ADPackage/AD_Stop"); return __texStp; } }
        private static Texture2D __texStp = null;
        public static Texture2D Tex_WaitIMG { get { if (__texWaitImage != null) return __texWaitImage; __texWaitImage = Resources.Load<Texture2D>("ADPackage/AD_WaitImage"); return __texWaitImage; } }
        private static Texture2D __texWaitImage = null;

        public static Texture2D Tex_Arm { get { if (__texArm != null) return __texArm; __texArm = Resources.Load<Texture2D>("ADPackage/AD_Arm"); return __texArm; } }
        private static Texture2D __texArm = null;
        public static Texture2D Tex_Leg { get { if (_texLeg != null) return _texLeg; _texLeg = Resources.Load<Texture2D>("ADPackage/AD_Leg"); return _texLeg; } }
        private static Texture2D _texLeg = null;
        public static Texture2D Tex_Elastic { get { if (__texElast != null) return __texElast; __texElast = Resources.Load<Texture2D>("ADPackage/AD_Elastic"); return __texElast; } }
        private static Texture2D __texElast = null;
        public static Texture2D Tex_Hips { get { if (_texHips != null) return _texHips; _texHips = Resources.Load<Texture2D>("ADPackage/AD_Hips"); return _texHips; } }
        private static Texture2D _texHips = null;
        public static Texture2D Tex_IK { get { if (__texIK != null) return __texIK; __texIK = Resources.Load<Texture2D>("ADPackage/AD_IK"); return __texIK; } }
        private static Texture2D __texIK = null;
        public static Texture2D Tex_Chain { get { if (__texChain != null) return __texChain; __texChain = Resources.Load<Texture2D>("ADPackage/AD_Chain"); return __texChain; } }
        private static Texture2D __texChain = null;
        public static Texture2D Tex_AD { get { if (__texad != null) return __texad; __texad = Resources.Load<Texture2D>("ADPackage/AD_Logo32"); return __texad; } }
        private static Texture2D __texad = null;
        public static Texture2D Tex_Blank { get { if (__texBlank != null) return __texBlank; __texBlank = new Texture2D(1, 1); return __texBlank; } }
        private static Texture2D __texBlank = null;

        public static Texture2D Tex_Magnet { get { if (__texmagnt != null) return __texmagnt; __texmagnt = Resources.Load<Texture2D>("ADPackage/AD_Magnet"); return __texmagnt; } }
        private static Texture2D __texmagnt = null;

        public static Texture2D Tex_Pixel { get { if (__texpixl != null) return __texpixl; __texpixl = new Texture2D(1, 1); __texpixl.SetPixel(0, 0, Color.white); __texpixl.Apply(false, true); return __texpixl; } }
        private static Texture2D __texpixl = null;

        public static Texture2D Tex_CModules { get { if (__texCMods != null) return __texCMods; __texCMods = Resources.Load<Texture2D>("ADPackage/AD_ModuleIcon"); return __texCMods; } }
        private static Texture2D __texCMods = null;

        private void DrawCategorySelector(ref ECategory categoryVar)
        {
            bool previousChanged = GUI.changed;

            EditorGUILayout.BeginHorizontal();

            int height = 30;

            StartUndoCheckFor(this, ": Category");
            DrawSectionSelButton(ref Category, ECategory.Setup, ADGUIResources.Tex_GearSetup, height);
            DrawSectionSelButton(ref Category, ECategory.Elasticity, Tex_Elastic, height);
            DrawSectionSelButton(ref Category, ECategory.Modifiers, ADGUIResources.Tex_Limits, height);
            DrawSectionSelButton(ref Category, ECategory.IK, Tex_IK, height);
            //DrawSectionSelButton(ref Category, ECategory.Springs, Tex_Hips, height);
            DrawSectionSelButton(ref Category, ECategory.Morphing, ADGUIResources.TexBehaviourIcon, height);
            DrawSectionSelButton(ref Category, ECategory.Custom, Tex_CModules, height, 32);
            GUI.color = preGuiC;
            EndUndoCheckFor(this);

            EditorGUILayout.EndHorizontal();


            #region Selection Helper Guide

            if ((int)Category < 5)
            {
                float animVal = 0f;
                if (!sectionFocusMode) animVal = timeSin01;

                Rect preR = GUILayoutUtility.GetLastRect();
                float startWdth = preR.width - 32f;
                float startPx = preR.position.x;
                float elWdth = (startWdth / 5f); // 5 but Custom modules button is shorter
                preR.position += new Vector2(0, preR.height + 1);
                preR.height = 3;
                preR.width = elWdth * 0.5f;
                float barWdth = preR.width - 32f; // 32 is custom modules button width
                preR.position = new Vector2(startPx * 1.0f + elWdth * (float)((int)Category) + elWdth * 0.5f - barWdth * 0.5f - 16f, preR.position.y);

                GUI.color = new Color(0.3f, 0.85f, 0.3f, 0.4f - animVal * 0.2f);
                GUI.DrawTexture(preR, Tex_Blank);
                GUI.color = preGuiC;
            }

            #endregion

            GUI.changed = previousChanged;
        }

        void DrawSectionSelButton(ref ECategory cat, ECategory target, Texture icon, int height, int overrideWidth = 0)
        {
            if (cat == target) GUI.backgroundColor = Color.green;

            GUILayoutOption opt2 = null;
            if (overrideWidth > 0) opt2 = GUILayout.Width(overrideWidth);
            else opt2 = GUILayout.MinWidth(32);

            if (GUILayout.Button(new GUIContent(icon, target.ToString()), ADGUIResources.ButtonStyle, GUILayout.Height(height), opt2))
            {
                if (ADInspectorGUI.IsRightMouseButton() && (target == ECategory.Setup || target == ECategory.Elasticity || target == ECategory.Modifiers || target == ECategory.Morphing || target == ECategory.Custom || target == ECategory.IK))
                {
                    if (target == ECategory.Setup || target == ECategory.Elasticity) ShowClipTabSettingsMenu(target);
                    else ShowEffectTabSettingsMenu(target);
                    GUI.backgroundColor = preBG;

                    return;
                }

                if (target == ECategory.Setup)
                {
                    S._Tips_RootAndHipsMakeSureCounter += 1;
                }

                if (Event.current.button == 1) sectionFocusMode = !sectionFocusMode;
                cat = target;
            }

            GUI.backgroundColor = preBG;
        }

        #endregion


        [NonSerialized] GUIContent gc_SaveAsClip = null;
        [NonSerialized] GUIContent gc_OverrClip = null;

        /// <summary> Call S.GatherBones(); </summary>
        bool _Trigger_SoftPrepareArmature = false;
        /// <summary> Call S.GetArmature(); repaintRequest = true; S._SetDirty(); </summary>
        bool _Trigger_PrepareArmature = false;
        public bool ExportLegacy = false;
        public bool ForceExportGeneric = false;
        bool _foldout_rareExport = false;

        void DrawBakingTab()
        {

            if (S == null) return;
            if (S.Armature == null) return;
            if (sectionFocusMode && Category == ECategory.Setup) return;

            bool previousEnabled = GUI.enabled;

            try
            {
                GUILayout.Space(4);

                EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                GUILayout.Space(4);

                if (S.Armature.BonesSetup.Count == 0 || S.Armature.BonesSetup[0].TempTransform == null)
                {
                    GUI.backgroundColor = Color.yellow;
                    if (GUILayout.Button("Prepare Armature before Saving Clips")) { _Trigger_SoftPrepareArmature = true; }
                    GUI.backgroundColor = preBG;
                    GUI.enabled = false;
                }
                else
                {
                    float wd = position.width - 92;
                    ForceExportGeneric = false;

                    if (currentMecanim)
                    {
                        if (gc_SaveAsClip == null) gc_SaveAsClip = new GUIContent("  Save As New Animation Clip", EditorGUIUtility.IconContent("AnimationClip Icon").image);

                        EditorGUILayout.BeginHorizontal();

                        if (wd < 140) wd = 140;
                        else
                        {
                            GUILayout.Space(10);
                        }

                        if (S._detectedAvatarHierarchyIssue)
                        {
                            wd -= 120;
                            GUI.color = Color.yellow;
                            if (GUILayout.Button(new GUIContent(" Detected Issue!", ADGUIResources.Tex_Warning, "Click for more info!"), EditorStyles.label, GUILayout.MaxWidth(120)))
                            {
                                if ( EditorUtility.DisplayDialog("Detected Avatar Hierarchy Mismatch", "Your character object on the scene is suspected to contain skeleton hierarchy mismatch in comparison to its animation avatar.\n\nThis can cause exported animation clip to be all frames in T-Pose instead of being properly animated!\n\nTry dragging your character model file from the project browser onto scene and work using it instead current character object you have on the scene - it most likely will fix it. Feel free to check also the user manual for more details!", "Ok, hide the alert", "Ok"))
                                {
                                    S._detectedAvatarHierarchyIssue = false;
                                }
                            }
                            GUI.color = preGuiC;
                        }

                        EditorGUIUtility.SetIconSize(new Vector2(18, 18));

                        if (GUILayout.Button(gc_SaveAsClip))
                        {
                            string newClip = SaveClipPopup(Event.current.button == 1);
                            if (string.IsNullOrEmpty(newClip) == false) { ExportLegacy = false; QueueEditorEvent(() => { ExportToFile(newClip); }); }
                        }

                        if (GUILayout.Button(new GUIContent(" Save+", gc_SaveAsClip.image, "Extra export options"), GUILayout.Height(22)))
                        {
                            SavePlusGenericMenu(Event.current.button == 1);

                            //string newClip = SaveClipPopup(Event.current.button == 1);
                            //if (string.IsNullOrEmpty(newClip) == false) { ExportLegacy = false; QueueEditorEvent(() => { ExportToFile(newClip, true); }); }
                        }
                        EditorGUIUtility.SetIconSize(Vector2.zero);

                        if (wd < 140) wd = 140;
                        else
                        {
                            GUILayout.Space(10);
                        }

                        EditorGUILayout.EndHorizontal();

                    }
                    else if (currentLegacy)
                    {
                        EditorGUILayout.BeginHorizontal();
                        if (wd < 140) wd = 140;
                        else
                        {
                            GUILayout.Space(10);
                        }

                        if (GUILayout.Button(new GUIContent("  Save As Legacy Animation Clip", EditorGUIUtility.IconContent("Animation Icon").image), GUILayout.Height(22), GUILayout.Width(wd - 70)))
                        {
                            string newClip = SaveClipPopup(Event.current.button == 1);
                            if (string.IsNullOrEmpty(newClip) == false) { ExportLegacy = true; QueueEditorEvent(() => { ExportToFile(newClip); }); }
                        }

                        if (GUILayout.Button(new GUIContent("  Save+", EditorGUIUtility.IconContent("Animation Icon").image, "Extra export options"), GUILayout.Width(55), GUILayout.Height(22)))
                        {
                            SavePlusGenericMenu(Event.current.button == 1);
                        }

                        EditorGUILayout.EndHorizontal();
                    }


                }

                //if (sectionFocusMode == false)

                if (TargetClip && LatestSaved && latestSavedSource == TargetClip && isReady)
                {
                    string latestSavedPath = AssetDatabase.GetAssetPath(LatestSaved);

                    if (System.IO.Path.GetExtension(latestSavedPath).Equals(".anim", System.StringComparison.OrdinalIgnoreCase))
                    {
                        GUILayout.Space(3);
                        EditorGUILayout.BeginHorizontal();

                        GUI.enabled = false;
                        EditorGUIUtility.labelWidth = 110;
                        ADClipImporterUtilities.ClipField(new GUIContent("Latest Generated: "), LatestSaved, true);
                        EditorGUIUtility.labelWidth = 0;
                        GUI.enabled = previousEnabled;

                        if (gc_OverrClip == null) gc_OverrClip = new GUIContent(" Overwrite", EditorGUIUtility.IconContent("AnimationClip Icon").image);
                        if (GUILayout.Button(gc_OverrClip, GUILayout.Height(19), GUILayout.Width(80)))
                        {
                            ExportLegacy = LatestSaved.legacy;
                            QueueEditorEvent(() => { ExportToFile(latestSavedPath); });
                        }

                        EditorGUILayout.EndHorizontal();
                    }
                }

                GUI.enabled = previousEnabled;


                if (sectionFocusMode == false)
                {
                    GUILayout.Space(4);

                    _utilTip_humanoidExportInfoTipDispl = false;
                    if (_utilTip_humanoidExportInfoTipElapsed < 10f)
                    {
                        if (TargetClip != null) if (TargetClip.isHumanMotion)
                        {
                            _utilTip_humanoidExportInfoTipDispl = true;
                            EditorGUILayout.HelpBox("Exported Humanoid Animation may look slightly different than scene animation because of Unity's humanoid rig retargeting, but in most cases it should be not noticable.", MessageType.None);
                        }
                    }


                    if (S)
                    {
                        EditorGUILayout.BeginHorizontal();

                        StartUndoCheck(": Export Settings");

                        EditorGUIUtility.labelWidth = 118;
                        EditorGUIUtility.fieldWidth = 30;
                        if (S.Export_OptimizeCurves <= 0.001f || S.Export_OptimizeCurves > 0.12f) GUI.color = new Color(1f, 1f, 0.2f, 1f);
                        float optimizationPercent = S.Export_OptimizeCurves / 0.03f * 100f;

                        EditorGUI.BeginChangeCheck();
                        Rect optimizationRect = EditorGUILayout.GetControlRect(GUILayout.MaxWidth(300));
                        HandleExportSettingMenu(optimizationRect, EExportSetting.Optimize);
                        optimizationPercent = ADFields.Slider(optimizationRect, "Optimize New File: ", optimizationPercent, 0f, 100f);

                        if (EditorGUI.EndChangeCheck()) S.Export_OptimizeCurves = Mathf.Clamp(optimizationPercent, 0f, 100f) / 100f * 0.03f;
                        GUI.color = preGuiC;
                        EditorGUIUtility.fieldWidth = 0;
                        EditorGUIUtility.labelWidth = 0;

                        DrawExportSizeEstimate();

                        EditorGUILayout.EndHorizontal();
                        GUILayout.Space(2);

                        if (_anim_MainSet != null)
                        {
                            if (TargetClip != null)
                                if (_lastClipLooping)
                                {
                                    EditorGUILayout.BeginHorizontal();
                                    _anim_MainSet.Export_LoopAdditionalKeys = EditorGUILayout.IntSlider(new GUIContent("Loop Addional Frames:", "Trying to smooth additional frames from end of the clip towards first frame pose. In some models it will solve looping perfectly, in some it can produce some noticable body-rotation swap."), _anim_MainSet.Export_LoopAdditionalKeys, 0, 8);
                                    Anim_MainSet.Export_WrapLoopBakeMode = (ADBoneReference.EWrapBakeAlgrithmType)EditorGUILayout.EnumPopup(GUIContent.none, Anim_MainSet.Export_WrapLoopBakeMode, GUILayout.Width(39));
                                    EditorGUILayout.EndHorizontal();
                                }
                        }

                        EndUndoCheck();

                        if ( S.Export_OptimizeCurves > 0.01f)
                        {
                            EditorGUILayout.HelpBox("Higher optimization equals HIGHER RISK for idle FEET SLIDING effect", MessageType.None);
                        }
                    }

                }



                GUILayout.Space(2);

                if (sectionFocusMode == false)
                {

                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
                    GUILayout.Space(2);
                    if (GUILayout.Button(new GUIContent(ADGUIResources.GetFoldSimbol(additionalBakeSettingsFoldout, true) + "   Additional Export Settings"), EditorStyles.boldLabel, GUILayout.Width(220)))
                    {
                        additionalBakeSettingsFoldout = !additionalBakeSettingsFoldout;
                    }

                    if (additionalBakeSettingsFoldout)
                    {

                        StartUndoCheck(": Export Settings");


                        GUILayout.Space(5);
                        EditorGUIUtility.labelWidth = 240;
                        Rect originalBakeRect = EditorGUILayout.GetControlRect();
                        HandleExportSettingMenu(originalBakeRect, EExportSetting.OriginalBake);
                        S.Export_SetAllOriginalBake = EditorGUI.Toggle(originalBakeRect, new GUIContent("Set Root Motion Original + Baked", "Automatically switching all animation clip settings to be baked + original motion.\n(the settings of the animation clip you see in the inspector window when animation clip is selected)"), S.Export_SetAllOriginalBake);

                        if (latestAnimator.IsHuman())
                        {
                            //includeHeadKeyframes = EditorGUILayout.Toggle(new GUIContent("Include Jaw/Eyes Keyframes", "Including keyframes for eye/jaw bones with same state as in original clip. Not including will result in lower filesize."), includeHeadKeyframes);
                            //includeFingersKeyframes = EditorGUILayout.Toggle(new GUIContent("Include Fingers Keyframes", "Include fingers keyframes, not including will result in fingers in mid-fist pose and lower filesize."), includeFingersKeyframes);
                        }

                        S.Export_CopyEvents = EditorGUILayout.Toggle(new GUIContent("Copy Events", "Coppying animation clip events from original clip to new generated one"), S.Export_CopyEvents);
                        S.Export_CopyCurves = EditorGUILayout.Toggle(new GUIContent("Copy Curves", "Copy undefined curves from the original animation clip, it can be blendshapes curves or some others"), S.Export_CopyCurves);

                        GUILayout.Space(4);
                        Rect precisionRect = EditorGUILayout.BeginVertical();
                        HandleExportSettingMenu(precisionRect, EExportSetting.Precision);
                        GUIDrawFloatPercentage(ref S.Export_HipsAndLegsPrecisionBoost, new GUIContent("Hips and Legs Precision Boost", "Retains more baked keys on curves affecting foot placement. At 100%, disables AD key reduction on these curves; it does not increase the bake framerate.\n\nHumanoid: protects body/root and foot IK curves, leg/foot muscles, and torso/shoulder/arm/neck muscles that affect hips through body orientation or center of mass. Fingers, face, terminal head/hand/toe rotations and forearm/neck axial twist keep normal compression. Foot IK does not need to be configured.\n\nGeneric: protects hips/root and limbs marked as Foot IK (even if IK is disabled). Later FBX importer compression is separate."));
                        EditorGUILayout.EndVertical();
                        GUILayout.Space(4);
                        //GUIDrawFloatPercentage(ref S.Export_AdaptBakeFramerate, new GUIContent("Adapt Baking Framerate", "This parameter puts effect on the elasticness limbs. Setting it up to 100% will result in motion adapted to 60fps, it means that animation clip motion should look the same like in editor scene view, otherwise elasticness simulation can get more stiff when working with source animation clip framerate."));
                        //GUILayout.Space(4);


                        if (_anim_MainSet != null)
                        {
                            _anim_MainSet.Export_ForceRootMotion = EditorGUILayout.Toggle(new GUIContent("Force Original with RootMotion", "Some models don't contains root motion curves but unity applies it internally which makes detecting it problematically, in such case this toggle should be enabled"), _anim_MainSet.Export_ForceRootMotion);
                            _anim_MainSet.Export_LoopClip = (ADClipSettings_Main.ELoopClipDetection)EditorGUILayout.EnumPopup("Export with Loop:", _anim_MainSet.Export_LoopClip);
                        }

                        GUILayout.Space(4);
                        ADInspectorGUI.FoldHeaderStart(ref _foldout_rareExport, "Rare Export Settings", ADGUIResources.BGInBoxStyle, null, 20);
                        if (_foldout_rareExport)
                        {
                            if (latestAnimator.IsHuman() == false)
                                S.Export_IncludeRootMotionInKeyAnimation = EditorGUILayout.Toggle(new GUIContent("RootMotion+Key", "Enable it if your rig requires both root motion curves and keyframe animation in the same time to work correctly with root motion (rare case)"), S.Export_IncludeRootMotionInKeyAnimation);

                            S.Export_BakeRootIndividually = EditorGUILayout.Toggle(new GUIContent("Bake Root Individually", "(Whole Setup Variable) Required if root bone is containing root motion curves and individual keyframe position/rotation animation. If it's not required, enabling this feature can cause problems in exported animation!"), S.Export_BakeRootIndividually);

                            _anim_MainSet.Export_RootMotionTangents = (ADClipSettings_Main.ERootMotionCurveAdjust)EditorGUILayout.EnumPopup("Root Motion Tangents:", _anim_MainSet.Export_RootMotionTangents);
                            //EditorGUILayout.CurveField("DebugCRV:", S.Export_DebugCurve);
                        }
                        GUILayout.EndVertical();
                        GUILayout.Space(4);

                        EditorGUIUtility.labelWidth = 0;

                        GUILayout.Space(6);
                        EditorGUILayout.BeginHorizontal();

                        if (currentMecanim)
                        {
                            if (currentMecanim.isHuman)
                            {
                                GUILayout.Space(6);

                                if (GUILayout.Button(new GUIContent("  Save As Generic", EditorGUIUtility.IconContent("Animator Icon").image), GUILayout.Height(22), GUILayout.Width(150)))
                                {
                                    ForceExportGeneric = true;
                                    ExportLegacy = false;
                                    string newClip = SaveClipPopup();
                                    if (string.IsNullOrEmpty(newClip) == false) { QueueEditorEvent(() => { ExportToFile(newClip); }); }
                                }

                                if (GUILayout.Button(new GUIContent("  Save As Legacy", EditorGUIUtility.IconContent("Animation Icon").image), GUILayout.Height(22), GUILayout.Width(150)))
                                {
                                    ForceExportGeneric = true;
                                    ExportLegacy = true;
                                    string newClip = SaveClipPopup();
                                    if (string.IsNullOrEmpty(newClip) == false) { QueueEditorEvent(() => { ExportToFile(newClip); }); }
                                }

                                GUILayout.Space(6);
                            }
                        }

                        EditorGUILayout.EndHorizontal();

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(6);

#if FIMSPACE_UNITY_FBX_EXPORTER

                        EditorGUIUtility.labelWidth = 64;
                        S.FBXExportReference = EditorGUILayout.ObjectField(new GUIContent("FBX Base:", "Reference to project file model file (needs to be same as the character model you use for designing animation, so simply select here its asset from the project browser)"), S.FBXExportReference, typeof(GameObject), false, GUILayout.MaxWidth(250)) as GameObject;
                        EditorGUIUtility.labelWidth = 0;

                        if (GUILayout.Button(new GUIContent(" FBX", ADGUIResources.Tex_ExportIcon), GUILayout.Height(22), GUILayout.Width(60)))
                        {
                            var gMenu = new GenericMenu();

                            if (S.FBXExportReference)
                            {
                                gMenu.AddItem(new GUIContent("Export as new FBX File"), false, () =>
                                {
                                    string newFbx = SaveFBXPopup();

                                    if (string.IsNullOrEmpty(newFbx) == false)
                                    {
                                        ForceExportGeneric = true;
                                        ExportLegacy = false;
                                        QueueEditorEvent(() => { ExportToFBX(newFbx); });
                                    }
                                });
                            }
                            else
                            {
                                gMenu.AddDisabledItem(new GUIContent("Export as new FBX File"), false);
                            }

                            gMenu.AddItem(new GUIContent("Inject Clip to existing .fbx file"), false, () =>
                            {
                                string targetFbx = SelectExistingFBXPopup();

                                if (string.IsNullOrEmpty(targetFbx) == false)
                                {
                                    ForceExportGeneric = true;
                                    ExportLegacy = false;
                                    QueueEditorEvent(() => { InjectClipToFBX(targetFbx); });
                                }
                            });

                            gMenu.ShowAsContext();
                        }

#else
                        if (GUILayout.Button(new GUIContent(" FBX", ADGUIResources.Tex_ExportIcon), GUILayout.Height(22), GUILayout.Width(60)))
                        {
                            bool openPackageManager = EditorUtility.DisplayDialog("FBX Exporter Package Required", "FBX export requires Unity FBX Exporter 5.0.0 or newer. Open the package in Package Manager to install or update it.", "Open in Package Manager", "Cancel");

                            if (openPackageManager) UnityEditor.PackageManager.UI.Window.Open("com.unity.formats.fbx");
                        }
#endif

                        EditorGUILayout.EndHorizontal();


                        EndUndoCheck();
                    }

                    EditorGUILayout.EndVertical();
                }

                //if (GUILayout.Button("Export FBX")){}

                EditorGUILayout.EndVertical();
                GUILayout.Space(3);

            }
            catch (Exception exc)
            {
                UnityEngine.Debug.Log("exc " + exc.HResult);
                Debug.LogException(exc);
            }
        }


        void SavePlusGenericMenu(bool rmb)
        {
            var saveMenu = new GenericMenu();

            saveMenu.AddItem(new GUIContent("Force exporting all possible animation curves"), false, () =>
            {
                string newClip = SaveClipPopup(rmb);
                if (string.IsNullOrEmpty(newClip) == false) { ExportLegacy = false; QueueEditorEvent(() => { ExportToFile(newClip, false, true); }); }
            });

            // Save and remember directory it's saved in for the next saves
            saveMenu.AddItem(new GUIContent("Save and remember directory"), false, () =>
            {
                string newClip = SaveClipPopup(rmb);
                if (string.IsNullOrEmpty(newClip) == false) { ExportLegacy = false; QueueEditorEvent(() => { ExportToFile(newClip, true); }); }
            });

            saveMenu.AddSeparator("");

            saveMenu.AddItem(new GUIContent("Set default export directory for this Designer File"), false, () =>
            {
                string selectedFolder = EditorUtility.SaveFolderPanel("Choose target directory in the project for saving animation clips.", Application.dataPath, "");

                if (string.IsNullOrEmpty(selectedFolder)) return;

                if (!AnimationDesignerSave.TryResolveExportDirectory(selectedFolder, out string directory))
                {
                    EditorUtility.DisplayDialog("Export Directory", "Choose an existing folder inside this project's Assets folder.", "OK");
                    return;
                }

                S.RememberExportDirectory(directory);
            });

            saveMenu.AddSeparator("");

            saveMenu.AddItem(new GUIContent("Enable Export Info Log"), debugLogs, () =>
            {
                debugLogs = !debugLogs;
            });

            saveMenu.ShowAsContext();
        }


        bool DrawTargetClipField(string title, bool withFoldDown = false)
        {
            bool clicked = false;
            GUILayout.Space(4);
            GUI.color = new Color(1f, 1f, 1f, 0.6f);
            ADClipImporterUtilities.ClipField(new GUIContent(title), TargetClip, true);
            GUI.color = preGuiC;

            var r = GUILayoutUtility.GetLastRect();
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { clicked = true; }

            if (withFoldDown)
            {
                DrawAlreadyEditedClipsFoldDownButton();
                DrawAnimationClipsFoldDownButton();
            }

            GUILayout.Space(4);
            return clicked;
        }

        GameObject tPosePF = null;
        private GUIContent _helpC_animDesInfo = null;
        private readonly string _help_animDesSave = "Save your Animation Designer work in the file, to get back to it any time - procedural rig setup, your designs for different animation clips will be saved in the AnimationDesingnerSave file.\n\nDON'T create separate save files for each animation clip - each one Save File is container for your whole rig and MULTIPLE animation clips designs.";
        private readonly string _help_animDesSaveLong = "Generating new AnimationDesignerSave file in animation designer's default directory.\n\nSave File stores procedural rig setup for one character model.\n\nYou can select your model and get back to your animation designs any time.\n\nIf you don't save designer file, setup will be lost after closing Unity Editor.";
        Color _c_prep = new Color(0.4f, 0.8f, 1f, 1f);

        void DrawPrepareFoundButtonIfSaveDetected()
        {
            if (FittingSaveValidated)
            {
                GUI.backgroundColor = Color.green;

                if (GUILayout.Button(new GUIContent("     Found save file of current model!\n   Switch to it? - Back To Design", Tex_AD), GUILayout.Height(36)))
                {
                    QueueEditorEvent(() => SetSetup(_foundFittingSave));
                }

                GUI.backgroundColor = preBG;
                GUILayout.Space(6);
            }
        }



        void DrawRootBoneField()
        {
            EditorGUILayout.BeginHorizontal();
            Transform skelRoot = (Transform)EditorGUILayout.ObjectField(new GUIContent("Skeleton Root"), S.Armature.RootBoneReference.TempTransform, typeof(Transform), true);
            if (skelRoot != S.SkelRootBone) { S.Armature.SetRootBoneRef(skelRoot); S._SetDirty(); }

            GUI.color = preGuiC;
            if (S.SkelRootBone == latestAnimator) GUILayout.Label(new GUIContent(ADGUIResources.Tex_Warning, "Skeleton root is same as animator transform, it probably will produce glitches!"), GUILayout.Width(16));

            EditorGUILayout.EndHorizontal();
        }



        void DrawBaseToolsTab()
        {
            if (S.Armature.BonesSetup.Count == 0)
            {
                DrawPrepareFoundButtonIfSaveDetected();

                GUI.backgroundColor = _c_prep;

                string armDesTitle = "";
                if (!FittingSaveValidated) armDesTitle = "  Prepare Armature - Start New Design"; else armDesTitle = "  Prepare Armature - Continue Design";

                if (GUILayout.Button(new GUIContent(armDesTitle, ADGUIResources.Tex_Bone), GUILayout.Height(26))) { _Trigger_PrepareArmature = true; }
                GUI.backgroundColor = preBG;
                //GUI.backgroundColor = Color.yellow;
                //if (GUILayout.Button("Prepare Armature")) { S.GetArmature(); repaintRequest = true; S._SetDirty(); }
            }
            else
            {
                if (S.Armature.BonesSetup[0].TempTransform == null)
                {
                    GUI.backgroundColor = Color.green;
                    DrawRefreshArmatureStartDesignButton(); // if (GUILayout.Button(new GUIContent("     Refresh Armature Bone References\n   Start Design", Tex_AD), GUILayout.Height(40))) { S.GatherBones(); repaintRequest = true; }
                    GUI.backgroundColor = preBG;

                    //DrawRootBoneField();
                    //for (int i = 0; i < S.Armature.BonesSetup.Count; i++) EditorGUILayout.LabelField("[" + i + "] " + S.Armature.BonesSetup[i].BoneName);
                }
            }

            if (debugTabFoldout)
            {
                GUILayout.Space(-4);
                GUI.color = Color.green * 1.2f;
                EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyleH);
                if (debugTabFoldout) GUI.color = preGuiC;
            }
            else
            {
                return;
            }

            //if (GUILayout.Button(new GUIContent(ADGUIResources.GetFoldSimbol(debugTabFoldout, true) + "   Base Tools"), EditorStyles.boldLabel, GUILayout.Width(120)))
            //{
            //    debugTabFoldout = !debugTabFoldout;
            //}

            if (debugTabFoldout == false)
            {
                foldoutArmature = false;
                //GUILayout.Space(8);
                //RefreshArmatureButton(20);

                //FocusModeSwitchButton();
                //GizmosModsButton();
                //GizmosSwitchButton();
                //EditorGUILayout.EndHorizontal();

            }
            else
            {
                //EditorGUILayout.BeginHorizontal();


                #region Main Buttons


                GUILayout.Space(6);

                if (S.Armature.BonesSetup.Count == 0)
                {
                    //GUI.backgroundColor = preBG;
                    //GizmosModsButton();
                    //GizmosSwitchButton();
                    //EditorGUILayout.EndHorizontal();
                }
                else
                {
                    //GUILayout.FlexibleSpace();
                    //FocusModeSwitchButton();
                    //GizmosModsButton();
                    //GizmosSwitchButton();
                    //EditorGUILayout.EndHorizontal();

                    int bHeight = 22;

                    EditorGUILayout.BeginHorizontal();

                    GUI.color = Color.white * 0.8f;
                    if (GUILayout.Button(new GUIContent("  Armature", ADGUIResources.Tex_Refresh), GUILayout.Height(bHeight))) { S.GetArmature(true); repaintRequest = true; }
                    GUI.color = preGuiC;

                    if (S.Armature.BonesSetup[0].TempTransform == null) GUI.backgroundColor = Color.green;
                    else GUI.color = Color.white * 0.8f;

                    GUILayout.Space(6);
                    if (GUILayout.Button(new GUIContent("   Refresh Armature Bone References", ADGUIResources.Tex_Refresh), GUILayout.Height(bHeight))) { S.GatherBones(); repaintRequest = true; }
                    GUI.backgroundColor = preBG;
                    GUI.color = preGuiC;
                    EditorGUILayout.EndHorizontal();


                    GUILayout.Space(8);
                    EditorGUILayout.LabelField("T-Pose is used by IK to work correctly", EditorStyles.centeredGreyMiniLabel);
                    GUILayout.Space(5);


                    EditorGUILayout.BeginHorizontal();
                    if (S.TPose.BonesCoords.Count == 0)
                    {
                        if (GUILayout.Button("Prepare T-Pose", GUILayout.Height(bHeight)))
                        {
                            S.CaptureTPose(); repaintRequest = true;
                        }
                    }
                    else
                    {
                        if (GUILayout.Button(new GUIContent("  T-Pose", ADGUIResources.Tex_Refresh), GUILayout.Height(bHeight)))
                        {
                            if (EditorUtility.DisplayDialog("Overwrite T-Pose", "Are you sure that character is now set in T-Pose? (Previous T-Pose setup will be lost)", "Yes, now it's correct!", "No!"))
                            {
                                S.CaptureTPose(); repaintRequest = true;
                            }
                        }

                        GUILayout.Space(6);

                        if (GUILayout.Button("Check model T-Pose", GUILayout.Height(bHeight)))
                        {
                            S.RestoreTPose(); repaintRequest = true;
                        }
                    }
                    EditorGUILayout.EndHorizontal();

                    GUILayout.Space(7);


                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField(new GUIContent("Recovering Lost T-Pose:", "If you set wrong T-Pose by mistake, you can try setting bones coordinates like prefab or model file"));

                    if (latestAnimator != null)
                    {
                        string pth = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(latestAnimator.gameObject);

                        if (string.IsNullOrEmpty(pth))
                        {
                            if (S)
                            {
                                UnityEngine.Object av = S.TargetAvatar;
                                if (!av) av = latestAnimator.GetAvatar();
                                if (av) { pth = AssetDatabase.GetAssetPath(av); }
                            }
                        }

                        if (string.IsNullOrEmpty(pth) == false)
                        {
                            if (GUILayout.Button(new GUIContent(ADGUIResources.TexTargetingIcon, "Trying to find model with T-Pose in project browser (using right mouse button will try automatically set new T-Pose)"), ADGUIResources.ButtonStyle, GUILayout.Width(19), GUILayout.Height(17)))
                            {
                                GameObject aObj = AssetDatabase.LoadAssetAtPath<GameObject>(pth);
                                if (aObj) EditorGUIUtility.PingObject(aObj);

                                if (aObj)
                                    if (Event.current.button == 1)
                                        tPosePF = aObj;
                            }
                        }
                        else
                        {

                        }
                    }


                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.BeginHorizontal();

                    tPosePF = (GameObject)EditorGUILayout.ObjectField(new GUIContent("Read From Model File: ", "If you set wrong T-Pose by mistake, you can try setting bones coordinates like model file or prefab file"), tPosePF, typeof(GameObject), true);

                    if (tPosePF)
                    {
                        bool done = S.TrySettingPoseFromObject(tPosePF);

                        if (done)
                        {
                            repaintRequest = true;
                            S.CaptureTPose();
                        }

                        if (done)
                        {
                            EditorUtility.DisplayDialog("Restoring T-Pose", "Resoring T-Pose Done and everything is set!", "Ok");
                        }
                        else
                            EditorUtility.DisplayDialog("Restoring T-Pose", "Couldn't restore T-Pose out of " + tPosePF.name + " object. Bone names or bones structure is different or there is no Animator component!", "Ok");

                        tPosePF = null;
                    }

                    EditorGUILayout.EndHorizontal();


                    if (Ar != null)
                    {
                        if (!Ar.Humanoid)
                        {
                            GUILayout.Space(6);

                            AnimationClip armatureVerifyWith = null;
                            EditorGUIUtility.labelWidth = 310;
                            armatureVerifyWith = ADClipImporterUtilities.ClipField(new GUIContent("Verify Armature Using Animation Clip Of The Model: ", "You can verify model-baking bindings, using one of the animation clips for this model."), armatureVerifyWith, true);
                            EditorGUIUtility.labelWidth = 0;

                            if (armatureVerifyWith != null)
                            {
                                Ar.VerifyArmatureWithAnimationClip(armatureVerifyWith, true, S);
                            }
                        }

                        if (Ar.Humanoid)
                        {
                            EditorGUIUtility.labelWidth = 190;
                            Ar.UseRootBoneForAvatar = EditorGUILayout.Toggle(new GUIContent("Use Root Bone For Avatar: ", "Some humanoid rigs may require using other root bone than animator transform for correct export.\n(Using 'Skeleton Root' field)"), Ar.UseRootBoneForAvatar);
                            EditorGUIUtility.labelWidth = 0;
                        }
                    }

                    GUILayout.Space(8);

                    if (GUILayout.Button((foldoutArmature ? "\u25BC" : "\u25B2") + "  Armature Report: " + S.Armature.BonesSetup.Count + " Bones", EditorStyles.centeredGreyMiniLabel))
                    {
                        foldoutArmature = !foldoutArmature;
                    }

                    if (foldoutArmature)
                    {
                        GUIContent guiC_remove = new GUIContent(ADGUIResources.Tex_Remove, "Remove bone from the armature list. !Be sure you know what you're doing!");
                        GUILayoutOption[] gC_opt = new GUILayoutOption[] { GUILayout.Width(24), GUILayout.Height(18) };

                        EditorGUILayout.BeginVertical(ADGUIResources.ViewBoxStyle);
                        int toRemove = -1;
                        for (int i = 0; i < S.Armature.BonesSetup.Count; i++)
                        {
                            Transform preT = S.Armature.BonesSetup[i].TempTransform;

                            EditorGUILayout.BeginHorizontal();

                            S.Armature.BonesSetup[i].TempTransform = (Transform)EditorGUILayout.ObjectField(S.Armature.BonesSetup[i].TempTransform, typeof(Transform), true);

                            if (preT != S.Armature.BonesSetup[i].TempTransform)
                            {
                                S.Armature.BonesSetup[i] = new ADBoneReference(S.Armature.BonesSetup[i].TempTransform, i, latestAnimator);
                            }

                            //S.Armature.BonesSetup[i].CompressionFactor = GUILayout.HorizontalSlider(S.Armature.BonesSetup[i].CompressionFactor, 0f,1f, GUILayout.Width(100));

                            if (S.Armature.BonesSetup[i].HumanoidBoneDefined == false)
                            {
                                EditorGUI.BeginChangeCheck();
                                GUILayout.Space(4);
                                EditorGUIUtility.labelWidth = 45;
                                S.Armature.BonesSetup[i].BakeBone = EditorGUILayout.Toggle("Bake:", S.Armature.BonesSetup[i].BakeBone, GUILayout.Width(68));
                                EditorGUIUtility.labelWidth = 0;

                                if (S.Armature.BonesSetup[i].BakeBone)
                                {
                                    EditorGUIUtility.labelWidth = 82;
                                    S.Armature.BonesSetup[i].BakePosition = EditorGUILayout.Toggle("Bake Position:", S.Armature.BonesSetup[i].BakePosition, GUILayout.Width(100));
                                }

                                if (EditorGUI.EndChangeCheck())
                                {
                                    EditorUtility.SetDirty(S);
                                    so_currentSetup.ApplyModifiedProperties();//
                                }
                                EditorGUIUtility.labelWidth = 0;
                            }

                            if (GUILayout.Button(guiC_remove, ADGUIResources.ButtonStyle, gC_opt))
                            {
                                toRemove = i;
                            }

                            EditorGUILayout.EndHorizontal();
                        }

                        if (toRemove != -1)
                        {
                            QueueEditorEvent(() => { S.Armature.BonesSetup.RemoveAt(toRemove); });
                        }

                        GUILayout.Space(8);
                        if (GUILayout.Button(" + Add Custom Bone to the Armature + ")) { S.Armature.BonesSetup.Add(new ADBoneReference(null, -1, latestAnimator)); }
                        GUILayout.Space(2);

                        EditorGUILayout.EndVertical();
                    }

                    GUILayout.Space(5);

                }

                #endregion

                if (HasLinkedSessions) EditorGUILayout.HelpBox("Animation preview is paused in all linked windows while this tab is open. Close this tab in each window to resume sampling.", MessageType.Warning);
            }

            if (debugTabFoldout == false) GUILayout.Space(-2);

            EditorGUILayout.EndVertical();

        }

        bool foldoutArmature = false;
        void RefreshArmatureButton(int height)
        {
            if (S.Armature.BonesSetup.Count == 0)
            {
                DrawPrepareFoundButtonIfSaveDetected();

                GUI.backgroundColor = _c_prep;
                if (GUILayout.Button(new GUIContent("  Prepare Armature", ADGUIResources.Tex_Bone), GUILayout.Height(24))) { _Trigger_PrepareArmature = true; }
                GUI.backgroundColor = preBG;
            }
            else
            {
                if (S.Armature.BonesSetup[0].TempTransform == null) GUI.backgroundColor = Color.green;
                DrawRefreshArmatureStartDesignButton(); // if (GUILayout.Button(new GUIContent("  Refresh Armature Bone References", ADGUIResources.Tex_Refresh), GUILayout.Height(height))) { S.GatherBones(); repaintRequest = true; }
                GUI.backgroundColor = preBG;
            }
        }

        void DrawRefreshArmatureStartDesignButton()
        {
            if (GUILayout.Button(new GUIContent("     Refresh Armature Bone References\n   Continue Design", Tex_AD), GUILayout.Height(40))) 
            { 
                S.GatherBones(); _serializationChanges = true; repaintRequest = true; 
                
                if (S.Armature.BonesSetup.Count > 0)
                    if (S.Armature.BonesSetup[0].TempTransform == null)
                        UnityEngine.Debug.Log("[Animation Designer] Some error occured during gathering bone references from the object on the scene. Check its skeleton bone parenting order to fix it.");
            }
        }

        void RefreshArmatureSaveAndSkeletonSetup()
        {
            _serializationChanges = true;
            _reloadingAlpha = 0f;

            if (S.Armature.BonesSetup.Count == 0)
                S.GetArmature();
            else
                S.GatherBones();

            S._SetDirty();
            repaintRequest = true;
        }

    }

}
