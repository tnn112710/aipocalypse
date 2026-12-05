using System.Collections.Generic;
using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow
    {
        [SerializeField] AnimationDesignerSave SecondaryWindowSave;
        [SerializeField] AnimationDesignerWindow PlaybackOwner;
        [SerializeField] List<AnimationDesignerSecondaryWindow> SecondaryWindows = new List<AnimationDesignerSecondaryWindow>();
        [SerializeField] AnimationDesignerSave BoundMainSave;
        [SerializeField] AnimationClip BoundMainClip;
        [SerializeField] int BoundMainSetHash;

        AnimationDesignerSave.SecondaryAnimationBinding SecondaryBinding;
        float LastSecondaryTime = -1f;
        float LastPrimaryTime = -1f;
        Transform SimpleSecondaryPoseOwner;
        readonly List<ADBoneKeyPose> SimpleSecondaryInitialPose = new List<ADBoneKeyPose>();

        /// <summary> Capture the untouched hierarchy once for the simple secondary preview </summary>
        void PrepareSimpleSecondaryPose()
        {
            if (SimpleSecondaryPoseOwner == latestSecondaryAnimator && SimpleSecondaryInitialPose.Count > 0) return;

            ReleaseSimpleSecondaryPreview();

            if (!latestSecondaryAnimator) return;

            SimpleSecondaryPoseOwner = latestSecondaryAnimator;
            Transform[] transforms = latestSecondaryAnimator.GetComponentsInChildren<Transform>(true);

            foreach (Transform bone in transforms) SimpleSecondaryInitialPose.Add(new ADBoneKeyPose(bone));
        }

        /// <summary> Disconnect animation before restoring the exact local transforms captured before preview </summary>
        void ReleaseSimpleSecondaryPreview()
        {
            if (playableSecondaryAnimatorPreview != null) playableSecondaryAnimatorPreview.Dispose();

            playableSecondaryAnimatorPreview = null;

            foreach (ADBoneKeyPose pose in SimpleSecondaryInitialPose) pose.ApplyCoords();

            SimpleSecondaryInitialPose.Clear();
            SimpleSecondaryPoseOwner = null;
        }

        void ValidateSimpleSecondaryPreview()
        {
            bool active = latestSecondaryAnimator && latestSecondaryAnimatorClip && TargetClip && S && IsReady;

            if (active) active = !IsAnimatorOwnedBySecondary(latestSecondaryAnimator);
            if (active) active = latestSecondaryAnimatorClip.length > 0f && TargetClip.length > 0f;

            if (!active || SimpleSecondaryPoseOwner != latestSecondaryAnimator)
            {
                ReleaseSimpleSecondaryPreview();
                return;
            }

            if (_anim_MainSet != null && _anim_MainSet.AnimationSamplingMode != ADClipSettings_Main.EAnimationSamplingMode.Playable)
            {
                if (playableSecondaryAnimatorPreview != null) playableSecondaryAnimatorPreview.Dispose();

                playableSecondaryAnimatorPreview = null;
            }
        }

        bool SecondaryInitialized;
        [SerializeField] bool SecondarySyncSettingsFoldout = true;
        bool SecondaryExportSettingsFoldout = false;
        enum ESecondarySeek { None, Interactive, Rebuild }
        ESecondarySeek pendingSecondarySeek = ESecondarySeek.Rebuild;
        bool ManualPreviewTimePending;

        public bool IsSecondarySession => this is AnimationDesignerSecondaryWindow;
        bool IsPreviewSamplingPaused
        {
            get
            {
                var owner = Transport;

                return owner.debugTabFoldout || owner.SecondaryWindows.Exists(window => window && window.debugTabFoldout);
            }
        }

        bool HasLinkedSessions => IsSecondarySession || SecondaryWindows.Exists(window => window != null);
        AnimationDesignerWindow Transport => IsSecondarySession && PlaybackOwner ? PlaybackOwner : this;

        /// <summary> GUI helpers retain a drawing owner independently of the primary window singleton </summary>
        internal static AnimationDesignerWindow DrawingWindow;

        // Compatibility entry points for integrations that only target the primary window
        public static int _toSet_SetSwitchToHash
        {
            get { return Get ? Get.SelectedSetupHash : 0; }
            set { if (Get) Get.SelectedSetupHash = value; }
        }

        public static int _last_toSet_SetSwitchToHash
        {
            get { return Get ? Get.LastSelectedSetupHash : 0; }
            set { if (Get) Get.LastSelectedSetupHash = value; }
        }

        public static bool isCalmingModel
        {
            get { return Get && Get.IsCalmingPreview; }
            set { if (Get) Get.IsCalmingPreview = value; }
        }

        void DrawSecondaryWindowLauncher()
        {
            if (IsSecondarySession) return;

            GUILayout.Space(4);
            EditorGUIUtility.labelWidth = 170;
            SecondaryWindowSave = (AnimationDesignerSave)EditorGUILayout.ObjectField("Secondary Designer Save:", SecondaryWindowSave, typeof(AnimationDesignerSave), false);
            EditorGUIUtility.labelWidth = 0;

            if (!SecondaryWindowSave) return;

            string problem = ValidateSecondaryParticipant(SecondaryWindowSave, latestSecondaryAnimator);

            if (!string.IsNullOrEmpty(problem)) EditorGUILayout.HelpBox(problem, MessageType.Info);

            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && string.IsNullOrEmpty(problem) && TargetClip && ProjectFileSave;
            bool open = GUILayout.Button("Switch To Animation Designer Secondary Window");
            GUI.enabled = previousEnabled;

            if (!ProjectFileSave) EditorGUILayout.HelpBox("Save the main Animation Designer setup before linking a secondary setup.", MessageType.Info);
            if (open) OpenSecondaryWindow(SecondaryWindowSave, latestSecondaryAnimator, latestSecondaryAnimatorClip);
        }

        string ValidateSecondaryParticipant(AnimationDesignerSave save, Transform animator)
        {
            if (!save) return "Assign an Animation Designer Save for this participant.";
            if (save == S) return "Each participant needs a different Animation Designer Save.";
            if (!animator) return "Assign the Secondary Animator above.";
            if (EditorUtility.IsPersistent(animator)) return "Choose an animator in the scene.";
            if (animator == latestAnimator) return "Choose a different character for the secondary participant.";
            if (!animator.GetComponent<Animator>()) return "The secondary character needs an Animator component.";

            foreach (var window in Resources.FindObjectsOfTypeAll<AnimationDesignerWindow>())
            {
                if (!window || window == this) continue;
                if (window.IsSecondarySession && !window.PlaybackOwner) continue;
                if (window.PlaybackOwner == this && window.S == save && window.latestAnimator == animator) continue;
                if (window.S == save) return "This save is already being edited by another participant.";
                if (window.latestAnimator == animator) return "This animator is already being edited by another participant.";
            }

            return null;
        }

        public AnimationDesignerSecondaryWindow OpenSecondaryWindow(AnimationDesignerSave save, Transform animator, AnimationClip clip)
        {
            string problem = ValidateSecondaryParticipant(save, animator);

            if (!string.IsNullOrEmpty(problem)) throw new System.InvalidOperationException(problem);
            if (!ProjectFileSave || !TargetClip) throw new System.InvalidOperationException("Select a saved main setup and an animation clip first.");

            var existing = SecondaryWindows.Find(window => window && window.S == save && window.latestAnimator == animator);

            if (!existing)
            {
                foreach (var candidate in Resources.FindObjectsOfTypeAll<AnimationDesignerSecondaryWindow>())
                {
                    if (candidate.PlaybackOwner || candidate.S != save || candidate.latestAnimator != animator) continue;

                    existing = candidate;
                    existing.ConnectSecondary(this, save, animator, clip);
                    SecondaryWindows.Add(existing);
                    break;
                }
            }

            if (existing)
            {
                existing.Focus();

                return existing;
            }

            if (SimpleSecondaryPoseOwner == animator) ReleaseSimpleSecondaryPreview();

            var secondary = AnimationDesignerSecondaryWindow.Open(this, save, animator, clip);
            SecondaryWindows.Add(secondary);

            return secondary;
        }

        internal void ConnectSecondary(AnimationDesignerWindow primary, AnimationDesignerSave save, Transform animator, AnimationClip clip)
        {
            SecondaryInitialized = false;
            SecondaryBinding = null;
            PlaybackOwner = primary;
            ProjectFileSave = save;
            DisplaySave = save;
            latestAnimator = animator;

            if (TargetClip != clip) SelectedSetupHash = 0;

            TargetClip = clip;
            BaseDirectory = primary.BaseDirectory;
            ModuleSetupsDirectory = primary.ModuleSetupsDirectory;
            CustomModuleScriptFilesDirectory = primary.CustomModuleScriptFilesDirectory;
            currentMecanim = animator.GetComponent<Animator>();
            originalAnimatorController = currentMecanim.runtimeAnimatorController;

            BindSecondaryToMain(true);
            InitializeSecondarySession();
        }

        void InitializeSecondarySession()
        {
            if (SecondaryInitialized) return;
            if (!ProjectFileSave) return;
            if (!latestAnimator) return;

            DisplaySave = ProjectFileSave;
            S.EditorOwner = this;
            S.LatestAnimator = latestAnimator;
            currentMecanim = latestAnimator.GetComponent<Animator>();

            if (!currentMecanim) return;

            if (currentMecanim.runtimeAnimatorController && currentMecanim.runtimeAnimatorController != SessionMecanimController)
                originalAnimatorController = currentMecanim.runtimeAnimatorController;

            S.OnOpened();

            if (S.Armature == null) S.Armature = new ADArmatureSetup();
            if (S.TPose == null) S.TPose = new ADArmaturePose();

            RefreshSave();
            S.RefreshSkeleton(latestAnimator);

            if (S.Armature == null || S.Armature.BonesSetup.Count == 0) S.GetArmature();
            else S.GatherBones();

            so_currentSetup = new SerializedObject(S);
            _latest_ProjectFileSave = ProjectFileSave;
            _latest_DisplaySave = DisplaySave;
            _serializationChanges = false;
            _switchingReferences = false;
            _reloadingAlpha = 1f;
            SecondaryInitialized = true;
            pendingSecondarySeek = ESecondarySeek.Rebuild;

            RefreshSecondaryClip();
        }

        /// <summary> Resolve by both source clip and design variant so pair-specific edits remain independent </summary>
        void BindSecondaryToMain(bool create)
        {
            if (!PlaybackOwner) return;
            if (!S) return;

            var main = PlaybackOwner;
            bool changed = BoundMainSave != main.ProjectFileSave || BoundMainClip != main.TargetClip || BoundMainSetHash != main.SelectedSetupHash;

            if (!changed && SecondaryBinding != null && S.SecondaryAnimationBindings.Contains(SecondaryBinding)) return;

            BoundMainSave = main.ProjectFileSave;
            BoundMainClip = main.TargetClip;
            BoundMainSetHash = main.SelectedSetupHash;
            SecondaryBinding = S.FindSecondaryBinding(BoundMainSave, BoundMainClip, BoundMainSetHash);

            if (SecondaryBinding == null && create)
            {
                Undo.RecordObject(S, "Link Secondary Animation");

                SecondaryBinding = new AnimationDesignerSave.SecondaryAnimationBinding
                {
                    MainSave = BoundMainSave,
                    MainClip = BoundMainClip,
                    MainSetHash = BoundMainSetHash,
                    Clip = TargetClip,
                    SetHash = SelectedSetupHash,
                    OverridePlacement = main.moveSecondaryAnimator,
                    Position = main.seconadaryAnimatorPosition,
                    Rotation = main.seconadaryAnimatorRotation
                };
                S.SecondaryAnimationBindings.Add(SecondaryBinding);
                EditorUtility.SetDirty(S);
            }

            if (SecondaryBinding != null)
            {
                TargetClip = SecondaryBinding.Clip;
                SelectedSetupHash = SecondaryBinding.SetHash;
            }

            LastSecondaryTime = -1f;
            pendingSecondarySeek = ESecondarySeek.Rebuild;

            if (SecondaryBinding != null && SecondaryBinding.OverridePlacement)
            {
                latestAnimator.SetPositionAndRotation(SecondaryBinding.Position, Quaternion.Euler(SecondaryBinding.Rotation));
            }
        }

        void RefreshSecondaryClip(bool reinitialize = true)
        {
            if (!TargetClip) return;
            if (!IsReady) return;

            _latestClip = TargetClip;
            LastSelectedSetupHash = SelectedSetupHash;
            GetTargetClipSettings();

            CheckComponentsInitialization(reinitialize);
            RefreshClipLengthModValues();
            RefreshKeyframeInterval();
            LastSecondaryTime = -1f;
            pendingSecondarySeek = ESecondarySeek.Rebuild;
        }

        void RestoreLinkedSessions()
        {
            SecondaryWindows.RemoveAll(window => !window);

            if (S) S.EditorOwner = this;
        }

        bool IsAnimatorOwnedBySecondary(Transform animator)
        {
            return SecondaryWindows.Exists(window => window && window.latestAnimator == animator && window.SecondaryBinding != null && window.TargetClip);
        }

        void SetManualPreviewTime(float time)
        {
            animationElapsed = time;
            ManualPreviewTimePending = true;
        }

        void UpdateLinkedSessions()
        {
            bool manualSeek = ManualPreviewTimePending;
            ManualPreviewTimePending = false;

            foreach (var secondary in SecondaryWindows)
            {
                if (!secondary) continue;

                secondary.EvaluateSecondaryPreview(manualSeek);
            }
        }

        void EvaluateSecondaryPreview(bool manualSeek)
        {
            if (!PlaybackOwner) return;
            if (!S) return;
            if (!latestAnimator) return;
            if (!TargetClip) return;
            if (SecondaryBinding == null) return;
            if (BoundMainSave != PlaybackOwner.ProjectFileSave || BoundMainClip != PlaybackOwner.TargetClip || BoundMainSetHash != PlaybackOwner.SelectedSetupHash) return;
            if (!IsReady) return;
            if (!ClipIsValid) return;
            if (isBaking) return;

            KeyframeMode = PlaybackOwner.KeyframeMode;

            if (_latestClip != TargetClip || LastSelectedSetupHash != SelectedSetupHash) RefreshSecondaryClip();

            RefreshClipLengthModValues();
            RefreshKeyframeInterval();

            float primaryTime = PlaybackOwner.animationElapsed;
            float targetTime = primaryTime;

            if (SecondaryBinding.TimeMode == AnimationDesignerSave.ESecondaryTimeMode.Normalized)
                targetTime = PlaybackOwner._play_mod_Length > 0f ? primaryTime / PlaybackOwner._play_mod_Length * _play_mod_Length : 0f;

            targetTime = Mathf.Clamp(targetTime + SecondaryBinding.TimeOffset, 0f, _play_mod_Length);

            float step = targetTime - LastSecondaryTime;
            bool reset = pendingSecondarySeek == ESecondarySeek.Rebuild || LastSecondaryTime < 0f || step < 0f || primaryTime < LastPrimaryTime;

            if (reset && !manualSeek && pendingSecondarySeek != ESecondarySeek.Interactive)
            {
                RebuildSessionPreview(targetTime);
            }
            else
            {
                animationElapsed = targetTime;
                SimulateKeyframePreview(Mathf.Max(0f, PlaybackOwner.deltaTime));
            }

            LastSecondaryTime = targetTime;
            LastPrimaryTime = primaryTime;
            pendingSecondarySeek = ESecondarySeek.None;
            Repaint();
        }

        /// <summary> Reconstruct procedural motion deterministically after a seek, without sharing spring state </summary>
        void RebuildSessionPreview(float targetTime)
        {
            animationElapsed = 0f;
            SimulateKeyframePreview(0f);
            ResetComponentsStates(true);

            float interval = Mathf.Max(1f / 120f, KeyframeInterval);
            float simulated = 0f;

            while (simulated + interval < targetTime)
            {
                simulated += interval;
                animationElapsed = simulated;
                SimulateKeyframePreview(interval);
            }

            animationElapsed = targetTime;
            SimulateKeyframePreview(targetTime - simulated);
        }

        /// <summary> Convert secondary clip time back into the shared transport time </summary>
        internal static float MapSecondaryTimeToPrimary(float time, float secondaryLength, float primaryLength, float offset, bool normalized)
        {
            if (primaryLength <= 0f) return 0f;
            if (float.IsNaN(time) || float.IsInfinity(time)) return 0f;
            if (float.IsNaN(offset) || float.IsInfinity(offset)) offset = 0f;

            time -= offset;

            if (normalized)
            {
                if (secondaryLength <= 0f) return 0f;

                time *= primaryLength / secondaryLength;
            }

            return Mathf.Clamp(time, 0f, primaryLength);
        }

        float GetPrimaryPreviewTime(float localTime)
        {
            PlaybackOwner.RefreshClipLengthModValues();

            return MapSecondaryTimeToPrimary(localTime, _play_mod_Length, PlaybackOwner._play_mod_Length, SecondaryBinding.TimeOffset, SecondaryBinding.TimeMode == AnimationDesignerSave.ESecondaryTimeMode.Normalized);
        }

        /// <summary> Seek from a secondary curve using its own duration and synchronization mapping </summary>
        void PreviewSecondaryAnimationProgress(float progress)
        {
            if (!PlaybackOwner) return;
            if (SecondaryBinding == null) return;
            if (float.IsNaN(progress) || float.IsInfinity(progress)) return;

            RefreshClipLengthModValues();
            float primaryTime = GetPrimaryPreviewTime(Mathf.Clamp01(progress) * _play_mod_Length);

            PlaybackOwner.playPreview = false;
            PlaybackOwner.SetManualPreviewTime(primaryTime);
            PlaybackOwner.SampleManualPreviewTime();
        }

        void DrawSecondarySession()
        {
            if (!PlaybackOwner)
            {
                EditorGUILayout.HelpBox("Open the main Animation Designer and use Secondary Animator to reconnect this window.", MessageType.Info);
                return;
            }

            if (Event.current.type == EventType.Layout)
            {
                InitializeSecondarySession();
                BindSecondaryToMain(false);
            }

            if (!S) return;
            if (!latestAnimator) return;

            if (Event.current.type == EventType.Layout)
            {
                UseEditorEvents();
                _serializationChanges = false;
                _switchingReferences = false;
            }

            // IMGUI controls can consume MouseDrag before the changed settings are applied
            bool dragging = Event.current.type == EventType.MouseDrag;
            preGuiC = GUI.color;
            preBG = GUI.backgroundColor;

            bool previousEnabled = GUI.enabled;
            GUI.enabled = false;

            EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxBlankStyle);

            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.ObjectField(ProjectFileSave, typeof(AnimationDesignerSave), false);
            EditorGUIUtility.labelWidth = 20;
            EditorGUILayout.ObjectField(new GUIContent(EditorGUIUtility.IconContent("Animator Icon").image), latestAnimator, typeof(Transform), true, GUILayout.MaxWidth(70));
            EditorGUIUtility.labelWidth = 0;

            EditorGUILayout.EndHorizontal();
            GUILayout.Space(3);

            GUI.enabled = previousEnabled;

            if (SecondaryBinding == null)
            {
                EditorGUILayout.HelpBox("The current main save / clip / variant is not linked to this Secondary setup. Your selected clip and variant are preserved. Link them to continue synchronized editing.", MessageType.Info);
                ADClipImporterUtilities.ClipField(new GUIContent("Preserved Secondary Clip"), TargetClip, false);

                GUI.enabled = previousEnabled && PlaybackOwner.ProjectFileSave && PlaybackOwner.TargetClip;
                bool link = GUILayout.Button("Link Current Secondary Setup To Main Clip");
                GUI.enabled = previousEnabled;

                if (link)
                {
                    QueueEditorEvent(() => BindSecondaryToMain(true));
                    Repaint();
                }

                EditorGUILayout.EndVertical();

                return;
            }

//            if (GUILayout.Button("Save Secondary Setup", EditorStyles.miniButton))
//            {
//                EditorUtility.SetDirty(S);
//#if UNITY_2021_2_OR_NEWER
//                AssetDatabase.SaveAssetIfDirty(S);
//#else
//                AssetDatabase.SaveAssets();
//#endif
//            }

            EditorGUILayout.BeginHorizontal();
            Rect syncFoldoutRect = GUILayoutUtility.GetRect(120f, EditorGUIUtility.singleLineHeight, GUILayout.Width(120));
            SecondarySyncSettingsFoldout = EditorGUI.Foldout(syncFoldoutRect, SecondarySyncSettingsFoldout, "Synchronized with", true);
            EditorGUI.BeginChangeCheck();
            GUI.enabled = false;
            ADClipImporterUtilities.ClipField(GUIContent.none, PlaybackOwner.TargetClip, true);
            GUI.enabled = previousEnabled;
            GUILayout.Space(4);
            EditorGUIUtility.labelWidth = 40;
            var mode = (AnimationDesignerSave.ESecondaryTimeMode)EditorGUILayout.EnumPopup("Sync:", SecondaryBinding.TimeMode, GUILayout.Width(100));
            EditorGUIUtility.labelWidth = 0;
            EditorGUILayout.EndHorizontal();

            float offset = SecondaryBinding.TimeOffset;

            if (SecondarySyncSettingsFoldout)
            {
                if (TargetClip && PlaybackOwner.TargetClip)
                {
                    RefreshClipLengthModValues();
                    PlaybackOwner.RefreshClipLengthModValues();

                    string timeDifference = "Time Difference: N/A";

                    if (_play_mod_Length > 0f && PlaybackOwner._play_mod_Length > 0f)
                    {
                        float lengthRatio = PlaybackOwner._play_mod_Length / _play_mod_Length;
                        timeDifference = "Time Difference: " + (lengthRatio * 100f).ToString("0.#") + "% (x" + lengthRatio.ToString("0.###") + ")  |  " + PlaybackOwner._play_mod_Length.ToString("0.##") + "s / " + _play_mod_Length.ToString("0.##") + "s";
                    }

                    EditorGUILayout.LabelField(new GUIContent(timeDifference, "Main duration divided by Secondary duration, after trimming and duration multipliers. For Main 20s and Secondary 10s, the ratio is 200% (x2). Durations are shown as Main / Secondary. This compares clip lengths, independently of sync mode or playback speed."), EditorStyles.centeredGreyMiniLabel);
                }

                GUILayout.Space(3);
                offset = ADFields.FloatField(new GUIContent(" Sync Time Offset (s)", EditorGUIUtility.IconContent("Animation.FilterBySelection").image, "Offsets this character against the main playback in seconds. Positive values advance its pose; negative values delay it. Clamps at the clip boundaries. This pairing offset does not shift the separately exported clip."), SecondaryBinding.TimeOffset);
            }

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(S, "Secondary Playback Mapping");
                SecondaryBinding.TimeMode = mode;
                SecondaryBinding.TimeOffset = float.IsNaN(offset) || float.IsInfinity(offset) ? 0f : offset;
                EditorUtility.SetDirty(S);
            }

            if (SecondarySyncSettingsFoldout && TargetClip && !showDesignedClips)
            {
                ADClipSettings_Main timingSetup = S.GetSetupForClip(S.MainSetupsForClips, TargetClip, SelectedSetupHash);

                if (timingSetup != null)
                {
                    GUILayout.Space(5);
                    StartUndoCheck(": Secondary Clip Timing");
                    EditorGUI.BeginChangeCheck();
                    DrawClipTimingSettings(timingSetup, false);

                    if (EditorGUI.EndChangeCheck())
                    {
                        RefreshClipLengthModValues();
                        RefreshKeyframeInterval();
                        S._SetDirty();
                    }

                    EndUndoCheck();
                }
            }

            GUILayout.Space(8);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawPlaybackTab();

            if (TargetClip != SecondaryBinding.Clip || SelectedSetupHash != SecondaryBinding.SetHash)
            {
                Undo.RecordObject(S, "Secondary Clip Setup");
                SecondaryBinding.Clip = TargetClip;
                SecondaryBinding.SetHash = SelectedSetupHash;
                EditorUtility.SetDirty(S);
                RefreshSecondaryClip();
            }

            isReady = IsReady;

            if (!showDesignedClips)
            {
                if (isReady && TargetClip) DrawCategoriesTab();
                else if (GUILayout.Button("Prepare Character Armature")) RefreshArmatureSaveAndSkeletonSetup();
            }

            EditorGUILayout.EndScrollView();

            if (isReady && TargetClip && !showDesignedClips)
            {
                GUILayout.Space(5);
                GUILayout.FlexibleSpace();
                EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
                GUILayout.Space(2);

                if (GUILayout.Button(new GUIContent(ADGUIResources.GetFoldSimbol(SecondaryExportSettingsFoldout, true) + "   Export Settings"), EditorStyles.boldLabel, GUILayout.Width(220)))
                    SecondaryExportSettingsFoldout = !SecondaryExportSettingsFoldout;

                if (SecondaryExportSettingsFoldout) DrawBakingTab();

                EditorGUILayout.EndVertical();
            }

            so_currentSetup.ApplyModifiedProperties();

            if (GUI.changed)
            {
                EditorUtility.SetDirty(S);
                if (pendingSecondarySeek != ESecondarySeek.Rebuild) pendingSecondarySeek = dragging ? ESecondarySeek.Interactive : ESecondarySeek.Rebuild;
            }

            GUI.color = preGuiC;
            GUI.backgroundColor = preBG;

            EditorGUILayout.EndVertical();
        }

        protected void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUtilityPropUndoRedo;

            CloseExternalSession();
            ReleasePreviewResources();
            SecondaryInitialized = false;
        }

        void ReleasePreviewResources()
        {
            RestoreStillPointBalance();
            ReleaseUtilityPropPreview();
            ReleaseSimpleSecondaryPreview();
            ReleaseMecanimSession();

            if (playablePreview != null) playablePreview.Dispose();
            if (playableSecondaryAnimatorPreview != null) playableSecondaryAnimatorPreview.Dispose();

            foreach (var preview in playableMorphPreviews)
            {
                if (preview != null) preview.Dispose();
            }

            playablePreview = null;
            playableSecondaryAnimatorPreview = null;
            playableMorphPreviews.Clear();

            if (S && S.EditorOwner == this)
            {
                foreach (var setup in S.CustomModuleSetupsForClips)
                {
                    foreach (var module in setup.CustomModules) module.ReleaseProcessor();
                }

                S.EditorOwner = null;
            }
        }

        void ReleaseSessionResources()
        {
            ReleasePreviewResources();

            if (PlaybackOwner) PlaybackOwner.SecondaryWindows.Remove(this as AnimationDesignerSecondaryWindow);

            foreach (var secondary in SecondaryWindows)
            {
                if (!secondary) continue;

                secondary.PlaybackOwner = null;
                secondary.ReleasePreviewResources();
                secondary.Repaint();
            }

            SecondaryWindows.Clear();
        }
    }

}
