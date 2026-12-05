using FimpossibleC.AnimationDesignerInternal;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules;

namespace FimpossibleC.AnimationDesigner
{
    public partial class ADModule_HipsStepBumps : ADCustomModuleBase
    {
        const string AnalysisClipOverride = "Hips Step Bumps Optional Clip";
        const string AnalyzedClip = "Hips Step Bumps Source Clip";
        const string Depth = "Bump Depth";
        const string DropTime = "Drop Time";
        const string RecoveryTime = "Recovery Time";
        const string Smoothing = "Smoothing";
        const string TimeOffset = "Step Time Offset";

        const float DefaultDepth = 0.035f;
        const float DefaultDrop = 0.045f;
        const float DefaultRecovery = 0.16f;
        const float MinimumDuration = 0.001f;
        const float ContactMergeSeconds = 0.001f;

        static readonly GUIContent WorkWithClipLabel = new GUIContent("Work With Clip:");

        public override string ModuleTitleName => "Inverse Kinematics (IK)/Hips Step Bumps";
        public override bool SupportBlending => true;
        public override bool SupportsDirectPoseSampling => true;
        public override EExecutionPriority ExecutionPriority => EExecutionPriority.First;

        public override void OnInfluenceIKUpdate(float animationProgress, float deltaTime, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            if (!main.Pelvis) return;
            if (main.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Playable && save.EditorOwner && save.EditorOwner.IsCalmingPreview) return;

            AnimationClip clip = main.SettingsForClip;
            if (!clip || clip.length <= 0f) return;

            AnimationClip optionalClip = GetOptionalClip(set);
            AnimationClip analysisClip = optionalClip ? optionalClip : clip;
            BumpTrack track = GetTrack(set, analysisClip);

            if (track == null || track.Keys.Count == 0) return;

            float depth = Mathf.Max(0f, GetVariable(Depth, set, DefaultDepth).Float);
            if (depth == 0f) return;

            float drop = Mathf.Max(MinimumDuration, GetVariable(DropTime, set, DefaultDrop).Float);
            float recovery = Mathf.Max(MinimumDuration, GetVariable(RecoveryTime, set, DefaultRecovery).Float);
            float smoothing = Mathf.Clamp01(GetVariable(Smoothing, set, 1f).Float);
            float offset = GetVariable(TimeOffset, set, 0f).Float;
            float clipProgress = save.EditorOwner ? save.EditorOwner.MainSampleProgress : animationProgress;
            float clipLength = clip.length;
            float loopLength = clip.isLooping ? clipLength : 0f;
            float time = clipProgress * clipLength - offset;
            float strength = 0f;

            foreach (BumpKey key in track.Keys)
            {
                if (key.DepthMultiplier <= 0f) continue;

                float fromContact = time - key.Progress * clipLength;
                float weight = EvaluateBump(fromContact, drop * key.DropMultiplier, recovery * key.RecoveryMultiplier, smoothing, loopLength);
                strength = Mathf.Max(strength, weight * key.DepthMultiplier);
            }

            if (strength == 0f) return;

            // Add to the same local-space offset that LateUpdateSimulation consumes before limb IK
            main.PelvisFrameCustomPositionOffset += Vector3.down * (depth * strength * GetEvaluatedBlend(set, animationProgress));
        }

        AnimationClip GetOptionalClip(CustomModuleSet set) => GetVariable(AnalysisClipOverride, set)?.GetUnityObjRef() as AnimationClip;

        void SetOptionalClip(CustomModuleSet set, AnimationClip clip)
        {
            var variable = GetVariable(AnalysisClipOverride, set, clip);

            if (variable == null) return;

            variable.SetValue(clip);
            variable.HideFlag = true;
        }

        /// <summary> Evaluate the drop leading into the contact and the recovery after it </summary>
        static float EvaluateBump(float fromContact, float drop, float recovery, float smoothing, float loopLength)
        {
            float sinceContact = fromContact;
            float untilContact = -fromContact;

            if (loopLength > 0f)
            {
                sinceContact = Mathf.Repeat(sinceContact, loopLength);
                untilContact = Mathf.Repeat(untilContact, loopLength);
            }

            if (sinceContact == 0f || untilContact == 0f) return 1f;

            float strength = 0f;

            if (sinceContact > 0f && recovery > 0f) strength = Mathf.Clamp01(1f - sinceContact / recovery);
            if (untilContact > 0f && drop > 0f) strength = Mathf.Max(strength, Mathf.Clamp01(1f - untilContact / drop));

            return Mathf.Lerp(strength, Mathf.SmoothStep(0f, 1f, strength), smoothing);
        }

        /// <summary> Find every airborne-to-grounded transition in the FootAnalyze curve </summary>
        static void CollectContacts(ADLegAnimationClipMotion analysis, List<float> contacts)
        {
            AnimationClip clip = analysis.targetClip;
            int samples = analysis.sampledData.Count;
            float previous = clip.isLooping ? -1f / samples : 0f;
            bool wasGrounded = analysis.GroundedIn(previous);

            for (int i = 0; i < samples; i++)
            {
                float progress = (float)i / samples;
                bool grounded = analysis.GroundedIn(progress);

                if (grounded && !wasGrounded)
                {
                    float airborne = previous;
                    float planted = progress;

                    for (int subdivision = 0; subdivision < 8; subdivision++)
                    {
                        float midpoint = (airborne + planted) * 0.5f;

                        if (analysis.GroundedIn(midpoint)) planted = midpoint;
                        else airborne = midpoint;
                    }

                    if (planted < 0f) planted += 1f;

                    contacts.Add(planted * clip.length);
                }

                previous = progress;
                wasGrounded = grounded;
            }
        }

        void AnalyzeSteps(AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_IK ik, CustomModuleSet set, AnimationClip clip)
        {
            List<float> contacts = new List<float>();

            foreach (ADArmatureLimb limb in save.Limbs)
            {
                if (!ik.TryGetFootIKLimb(limb, out ADClipSettings_IK.IKSet settings)) continue;

                if (settings == null) settings = new ADClipSettings_IK.IKSet();

                ADLegAnimationClipMotion analysis = settings.AnalyzeFootClip(save, limb, clip, main, settings.HeelGroundedTreshold, settings.ToesGroundedTreshold, settings.HoldOnGround, main.ResetRootPosition, false);

                if (analysis != null && analysis.analyzed) CollectContacts(analysis, contacts);
            }

            contacts.Sort();
            BumpTrack track = new BumpTrack();
            float clipLength = clip.length;
            float previousTime = float.NegativeInfinity;

            foreach (float time in contacts)
            {
                if (time - previousTime < ContactMergeSeconds) continue;

                track.Keys.Add(new BumpKey(Mathf.Clamp01(time / clipLength)));
                previousTime = time;
            }

            StoreTrack(set, clip, track);
        }

        void ShowEmbeddedClipMenu(AnimationDesignerSave save, CustomModuleSet set, AnimationClip optionalClip)
        {
            List<AnimationClip> embeddedClips = save.EditorOwner.GetMorphEmbeddedClips(refresh: true);
            GenericMenu menu = new GenericMenu();

            menu.AddItem(WorkWithClipLabel, !optionalClip, () =>
            {
                if (!save) return;
                SelectEmbeddedClip(save, set, null);
            });

            menu.AddSeparator("");

            if (embeddedClips.Count == 0) menu.AddDisabledItem(new GUIContent("No clips embedded in AD Save"));

            for (int i = 0; i < embeddedClips.Count; i++)
            {
                AnimationClip embeddedClip = embeddedClips[i];
                string label = (i + 1) + ". " + embeddedClip.name.Replace('/', '\u2215');

                menu.AddItem(new GUIContent(label), optionalClip == embeddedClip, () =>
                {
                    if (!save) return;
                    if (!embeddedClip) return;

                    SelectEmbeddedClip(save, set, embeddedClip);
                });
            }

            menu.ShowAsContext();
        }

        void SelectEmbeddedClip(AnimationDesignerSave save, CustomModuleSet set, AnimationClip clip)
        {
            if (GetOptionalClip(set) == clip) return;

            if (save.EditorOwner && save.EditorOwner.EnableUndo) Undo.RecordObject(save, "Select Step Analysis Clip");
            SetOptionalClip(set, clip);

            save._SetDirty();
            if (save.EditorOwner) save.EditorOwner.Repaint();
        }

        void DrawAnalysisControls(AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_IK ik, CustomModuleSet set, AnimationClip optionalClip, bool canAnalyze)
        {
            AnimationClip clip = main.SettingsForClip;
            AnimationClip analysisClip = optionalClip ? optionalClip : clip;
            AnimationClip storedSource = GetVariable(AnalyzedClip, set)?.GetUnityObjRef() as AnimationClip;

            BumpTrack storedTrack = GetTrack(set, storedSource);
            bool replacesKeys = storedTrack != null && storedTrack.Keys.Count > 0;

            GUIContent analyzeLabel = replacesKeys
                ? new GUIContent(" Analyze Steps", ADGUIResources.Tex_Refresh, "Replace all existing step keyframes with contacts detected in the selected clip.")
                : new GUIContent("Analyze Steps", "Detect contacts in the selected clip and create step keyframes.");

            EditorGUILayout.BeginHorizontal();

            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && canAnalyze && analysisClip.length > 0f;
            bool analyze = GUILayout.Button(analyzeLabel, GUILayout.MaxWidth(190), GUILayout.Height(20));
            GUI.enabled = previousEnabled;

            GUILayout.FlexibleSpace();
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            Color previousColor = GUI.color;

            EditorGUIUtility.labelWidth = 62f;
            if (!optionalClip) GUI.color = previousColor * new Color(1f, 1f, 1f, 0.65f);
            AnimationClip selection = ADClipImporterUtilities.ClipField(new GUIContent("From Clip:", "Analyze this clip and transfer its contacts to the edited clip by normalized time. The dimmed clip is Work With Clip."), analysisClip, false, GUILayout.MaxWidth(120));
            GUI.color = previousColor;
            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (selection != analysisClip)
            {
                optionalClip = selection == clip ? null : selection;
                SetOptionalClip(set, optionalClip);

                selectedProgress = -1f;
                analysisClip = optionalClip ? optionalClip : clip;
            }

            if (save.EditorOwner && GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold, "Choose an animation embedded in this AD Save, including hidden clips"), EditorStyles.popup, GUILayout.Width(20), GUILayout.Height(18)))
                ShowEmbeddedClipMenu(save, set, optionalClip);

            EditorGUILayout.EndHorizontal();

            if (!analyze) return;

            RecordUndo(save, "Analyze Hips Step Bumps");
            AnalyzeSteps(save, main, ik, set, analysisClip);

            selectedProgress = -1f;
            GUI.changed = true;
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            AnimationClip clip = main.SettingsForClip;

            if (!clip || clip.length <= 0f) return;

            ADClipSettings_IK ik = save.GetSetupForClip(save.IKSetupsForClips, clip, main.SetIDHash);
            bool hasLegs = false;
            bool hasEnabledFootIK = false;

            foreach (ADArmatureLimb limb in save.Limbs)
            {
                if (!ik.TryGetFootIKLimb(limb, out ADClipSettings_IK.IKSet settings)) continue;

                hasLegs = true;

                if (settings != null && settings.Enabled && settings.IKType == ADClipSettings_IK.IKSet.EIKType.FootIK) hasEnabledFootIK = true;
            }

            bool hasReferencePose = save.LatestAnimator && save.ReferencePelvis && save.TPose != null;

            if (!hasLegs) EditorGUILayout.HelpBox("Set up a three-bone leg limb in Armature or configure a limb as Foot IK.", MessageType.Info);
            else if (!hasReferencePose) EditorGUILayout.HelpBox("Set up the rig and its reference pose in Armature before analyzing steps.", MessageType.Info);
            else if (!main.TurnOnIK) EditorGUILayout.HelpBox("Enable the IK bookmark to apply the pelvis offset.", MessageType.Info);
            else if (!hasEnabledFootIK) EditorGUILayout.HelpBox("Enable Foot IK on the legs to keep the feet in place as the pelvis drops.", MessageType.Info);

            var depth = GetVariable(Depth, set, DefaultDepth);
            var drop = GetVariable(DropTime, set, DefaultDrop);
            var recovery = GetVariable(RecoveryTime, set, DefaultRecovery);
            var smoothing = GetVariable(Smoothing, set, 1f);

            GUILayout.Space(4);
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.fieldWidth = 30;

            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 81;
            depth.Float = Mathf.Max(0f, ADFields.FloatField(new GUIContent("Bump Depth:", "Maximum downward offset in the same units as Pelvis Y Offset."), depth.Float));
            GUILayout.FlexibleSpace();
            EditorGUIUtility.labelWidth = 76;
            GUILayout.Space(5);
            smoothing.Float = ADFields.Slider(new GUIContent("Smoothing:", "Blend between linear and eased motion."), smoothing.Float, 0f, 1f);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);

            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 90;
            drop.Float = Mathf.Max(MinimumDuration, ADFields.FloatField(new GUIContent("Drop Time (s):", "Edited clip seconds spent lowering the pelvis before the peak."), drop.Float));
            GUILayout.FlexibleSpace();
            EditorGUIUtility.labelWidth = 110;
            recovery.Float = Mathf.Max(MinimumDuration, ADFields.FloatField(new GUIContent("Recovery Time (s):", "Edited clip seconds for the pelvis to return to the animated pose."), recovery.Float));
            EditorGUILayout.EndHorizontal();
            EditorGUIUtility.labelWidth = previousLabelWidth;

            EditorGUIUtility.fieldWidth = 0;

            ADInspectorGUI.DrawUILineCommon(10);

            DrawStepKeyframes(save, main, ik, set, hasLegs && hasReferencePose, progress);
        }
    }

}
