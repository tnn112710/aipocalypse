using FimpossibleC.AnimationDesignerInternal;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {
        [System.NonSerialized] private ADInlineCurveEditor.FieldState clipTimeFlowEditor;

        enum EExportSetting { DisableRootMotion, Framerate, Optimize, OriginalBake, Precision }

        void HandleExportSettingMenu(Rect rect, EExportSetting setting, ADClipSettings_Main main = null)
        {
            Event evt = Event.current;
            if (!GUI.enabled || !rect.Contains(evt.mousePosition)) return;

            if (evt.type == EventType.MouseDown && (evt.button == 1 || (Application.platform == RuntimePlatform.OSXEditor && evt.control && evt.button == 0))) evt.Use();
            if (evt.type != EventType.ContextClick) return;

            AnimationDesignerSave save = S;
            System.Action apply;
            bool shared = false;

            switch (setting)
            {
                case EExportSetting.DisableRootMotion:
                    bool disabled = main.Export_DisableRootMotionExport;
                    apply = () => ApplyToClips(setup => setup.Export_DisableRootMotionExport = disabled);
                    break;
                case EExportSetting.Framerate:
                    float fps = main.ExportFramerate == 0f && TargetClip ? TargetClip.frameRate : main.ExportFramerate;
                    apply = () => ApplyToClips(setup => setup.ExportFramerate = fps);
                    break;
                case EExportSetting.Optimize:
                    float optimization = save.Export_OptimizeCurves;
                    apply = () => save.Export_OptimizeCurves = optimization;
                    shared = true;
                    break;
                case EExportSetting.OriginalBake:
                    bool original = save.Export_SetAllOriginalBake;
                    apply = () => save.Export_SetAllOriginalBake = original;
                    shared = true;
                    break;
                default:
                    float precision = save.Export_HipsAndLegsPrecisionBoost;
                    apply = () => save.Export_HipsAndLegsPrecisionBoost = precision;
                    shared = true;
                    break;
            }

            void ApplyToClips(System.Action<ADClipSettings_Main> set)
            {
                foreach (var setup in save.MainSetupsForClips)
                {
                    if (setup != null && setup.SettingsForClip) set(setup);
                }
            }

            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Apply this value to all clips in animation designer"), shared, () =>
            {
                if (!save) return;
                if (EnableUndo) Undo.RecordObject(save, "Apply Export Setting to All Clips");

                apply();
                save._SetDirty();
                Repaint();
            });

            evt.Use();
            menu.ShowAsContext();
        }

        /// <summary> Shared clip timing controls for setup and the secondary window header </summary>
        void DrawClipTimingSettings(ADClipSettings_Main mainSetup, bool includeClipOffset)
        {
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            float previousFieldWidth = EditorGUIUtility.fieldWidth;
            Color previousBackground = GUI.backgroundColor;

            EditorGUIUtility.labelWidth = 150;
            EditorGUIUtility.fieldWidth = 32;
            EditorGUILayout.BeginHorizontal();

            float clipDurMax = 3f * (1f + Mathf.Max(0, mainSetup.AdditionalAnimationCycles));

            if (mainSetup.ClipDurationMultiplier > clipDurMax)
            {
                mainSetup.ClipDurationMultiplier = ADFields.FloatField(new GUIContent("Clip Duration Multiplier:", "If you want to make modified output clip slower or faster"), mainSetup.ClipDurationMultiplier);
                if (mainSetup.ClipDurationMultiplier > 100f) mainSetup.ClipDurationMultiplier = 100f;
            }
            else if (TargetClip)
            {
                mainSetup.ClipDurationMultiplier = ADFields.Slider(new GUIContent("Clip Duration Multiplier:", "If you want to make modified output clip slower or faster"), mainSetup.ClipDurationMultiplier, 3.5f / Mathf.Max(0.01f, TargetClip.frameRate * TargetClip.length), clipDurMax + 0.00001f);
            }
            else
            {
                EditorGUILayout.HelpBox("Animation clip is not set!!!", MessageType.Error);
            }

            EditorGUIUtility.fieldWidth = previousFieldWidth;

            if (mainSetup.ClipTimeReverse) GUI.backgroundColor = Color.white * 0.8f;
            if (GUILayout.Button(new GUIContent(ADGUIResources.FindIcon("ADPackage/AD_Reverse"), "Reverse Clip Time"), ADGUIResources.ButtonStyle, GUILayout.Height(18), GUILayout.Width(20))) mainSetup.ClipTimeReverse = !mainSetup.ClipTimeReverse;
            GUI.backgroundColor = previousBackground;
            EditorGUILayout.EndHorizontal();

            if (clipTimeFlowEditor == null) clipTimeFlowEditor = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default, DefaultKeyInterpolation = AnimationUtility.TangentMode.Linear };

            UnityEngine.Object curveUndoTarget = EnableUndo ? S : null;
            float curveSnap = KeyframeMode ? NormalizedKeyframeInterval : 0f;

            if (ADInlineCurveEditor.DrawField(ref mainSetup.ClipEvaluateTimeCurve, clipTimeFlowEditor, new GUIContent("Clip Time Flow:", "Control how the time flows for the animation.\nYou can remove curve keys to not use time evaluation at all."), new Rect(0f, 0f, 1f, 1f), animationProgress, curveSnap, undoTarget: curveUndoTarget, owner: this, onScrub: PreviewAnimationProgress, labelWidth: 150f))
            {
                if (S) S._SetDirty();

                SampleCurrentAnimation();
                Repaint();
                SceneView.RepaintAll();
            }

            if (includeClipOffset)
            {
                GUILayout.Space(3);
                EditorGUIUtility.labelWidth = 180;
                mainSetup.Export_ClipTimeOffset = ADFields.Slider("Clip Time Offset:", mainSetup.Export_ClipTimeOffset, 0f, 1f);
            }

            GUILayout.Space(5);
            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 35;

            int lastFrame = TargetClip ? Mathf.Max(1, Mathf.RoundToInt(TargetClip.length * TargetClip.frameRate)) : 1;
            Vector2 trim = new Vector2(mainSetup.ClipTrimFirstFrames, 1f - mainSetup.ClipTrimLastFrames);
            EditorGUILayout.MinMaxSlider(new GUIContent("Trim:", "Source frame range included in the output clip"), ref trim.x, ref trim.y, 0f, 1f);

            float minimumRange = 1f / lastFrame;
            trim.x = Mathf.Clamp(trim.x, 0f, 1f - minimumRange);
            trim.y = Mathf.Clamp(trim.y, trim.x + minimumRange, 1f);

            EditorGUIUtility.labelWidth = 32;
            EditorGUI.BeginChangeCheck();
            int fromFrame = EditorGUILayout.DelayedIntField(new GUIContent("From", "First source frame. Scroll up/down to adjust by one frame. Hold Shift for five frames."), Mathf.RoundToInt(trim.x * lastFrame), GUILayout.Width(78));
            Rect fromRect = GUILayoutUtility.GetLastRect();
            Event evt = Event.current;

            if (GUI.enabled && evt.type == EventType.ScrollWheel && evt.delta.y != 0f && fromRect.Contains(evt.mousePosition))
            {
                fromFrame += (evt.delta.y < 0f ? 1 : -1) * (evt.shift ? 5 : 1);
                GUI.FocusControl(null);
                GUI.changed = true;
                evt.Use();
            }

            if (EditorGUI.EndChangeCheck()) trim.x = Mathf.Clamp(fromFrame, 0, Mathf.RoundToInt(trim.y * lastFrame) - 1) / (float)lastFrame;

            EditorGUIUtility.labelWidth = 18;
            EditorGUI.BeginChangeCheck();
            int toFrame = EditorGUILayout.DelayedIntField(new GUIContent("To", "Last source frame. Scroll up/down to adjust by one frame. Hold Shift for five frames."), Mathf.RoundToInt(trim.y * lastFrame), GUILayout.Width(64));
            Rect toRect = GUILayoutUtility.GetLastRect();

            if (GUI.enabled && evt.type == EventType.ScrollWheel && evt.delta.y != 0f && toRect.Contains(evt.mousePosition))
            {
                toFrame += (evt.delta.y < 0f ? 1 : -1) * (evt.shift ? 5 : 1);
                GUI.FocusControl(null);
                GUI.changed = true;
                evt.Use();
            }

            if (EditorGUI.EndChangeCheck()) trim.y = Mathf.Clamp(toFrame, Mathf.RoundToInt(trim.x * lastFrame) + 1, lastFrame) / (float)lastFrame;

            mainSetup.ClipTrimFirstFrames = trim.x;
            mainSetup.ClipTrimLastFrames = 1f - trim.y;

            EditorGUILayout.EndHorizontal();
            EditorGUIUtility.labelWidth = previousLabelWidth;
        }

        void DrawSetupTab()
        {
            if (!DrawSetupComments(ADModule_Comment.ECommentDisplay.SetupBookmarkUpper)) GUILayout.Space(6);

            DrawPreSetupTab();
            DrawLimbsSetup();

            if (latestAnimator != null)
                if (Limbs.Count == 0)
                    if (latestAnimator.IsHuman() == false)
                    {
                        GUILayout.Space(4);

                        if (GUILayout.Button(new GUIContent("  Run Auto-Limb Detection Algorithm\n  <size=10>(Character must contain correct T-Pose)\n(And be Facing it's Z-Axis)</size>", ADGUIResources.TexWaitIcon, "Left mouse button to use all child transforms of root bone.\n\nRight mouse button to use just setted up armature bones."), ADGUIResources.ButtonStyleR, GUILayout.Height(52)))
                            AutoDetection_Limbs();

                        GUILayout.Space(4);
                    }

            EditorGUILayout.EndVertical();
            GUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(10);
            GUI.color = new Color(1f, 1f, 1f, 0.6f);
            EditorGUILayout.HelpBox("Prepare Limbs - Few transform game objects, to use them with IK or Limb Elasticity", MessageType.None);
            GUI.color = preGuiC;
            GUILayout.Space(10);
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(4);
            EditorGUILayout.BeginVertical();



            if (S)
            {
                ADClipSettings_Main mainSetup = S.GetSetupForClip(S.MainSetupsForClips, TargetClip, SelectedSetupHash);
                if (mainSetup != null)
                {
                    DrawSetupComments(ADModule_Comment.ECommentDisplay.SetupBookmarkMiddle);

                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                    GUILayout.Space(3);
                    EditorGUILayout.BeginHorizontal();
                    float preLb = EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth = 160;
                    if (DrawTargetClipField(ADGUIResources.GetFoldSimbol(additionalSetupSettingsFoldout, true) + "  Additional Settings For:", true)) additionalSetupSettingsFoldout = !additionalSetupSettingsFoldout;
                    EditorGUIUtility.labelWidth = preLb;
                    EditorGUILayout.EndHorizontal();

                    if (additionalSetupSettingsFoldout)
                    {
                        GUILayout.Space(6);
                        //EditorGUILayout.LabelField("This are experimental parameters!", EditorStyles.centeredGreyMiniLabel);
                        //GUILayout.Space(3);

                        StartUndoCheck(": Additional Settings");


                        EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                        if (!IsSecondarySession) DrawClipTimingSettings(mainSetup, true);
                        else
                        {
                            EditorGUIUtility.labelWidth = 180;
                            mainSetup.Export_ClipTimeOffset = ADFields.Slider("Clip Time Offset:", mainSetup.Export_ClipTimeOffset, 0f, 1f);
                        }

                        GUILayout.Space(3);
                        EditorGUILayout.BeginHorizontal();

                        if (mainSetup.AdditionalAnimationCycles < 7)
                            mainSetup.AdditionalAnimationCycles = EditorGUILayout.IntSlider("Additional Cycles:", mainSetup.AdditionalAnimationCycles, 0, 7);
                        else
                            mainSetup.AdditionalAnimationCycles = EditorGUILayout.IntField("Additional Cycles:", mainSetup.AdditionalAnimationCycles);

                        Color previousMoreBackground = GUI.backgroundColor;

                        if (mainSetup._GUI_DrawAdvanvedTime) GUI.backgroundColor = Color.green;
                        if (GUILayout.Button(ADGUIResources.GUIC_More, ADGUIResources.ButtonStyle, ADInspectorGUI._button_w20h18)) mainSetup._GUI_DrawAdvanvedTime = !mainSetup._GUI_DrawAdvanvedTime;

                        GUI.backgroundColor = previousMoreBackground;
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(5);

                        if (mainSetup._GUI_DrawAdvanvedTime)
                        {
                            GUILayout.Space(3);
                            DrawCurve(ref mainSetup.ClipSampleTimeCurve, "Clip Time Modify:", 0, 0, 0, 1, 3, 0f, 1f, 1f, 1f, "Multiplying sampling time during playback");
                        }

                        if (mainSetup.AdditionalAnimationCycles < 0) mainSetup.AdditionalAnimationCycles = 0;
                        if (mainSetup.AdditionalAnimationCycles > 0) EditorGUILayout.HelpBox("With additional cycles some features can work wrong! Like 'Grounding Mode' for legs IK or the origianal clip Root Motion", MessageType.Warning);


                        EditorGUILayout.EndVertical();

                        GUILayout.Space(6);

                        EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
                        EditorGUIUtility.labelWidth = 180;
                        mainSetup.ResetRootPosition = EditorGUILayout.Toggle(new GUIContent("Reset Root Position:", "Keep sampled animation in place on the Animator XZ plane, preserving height and rotation. Applies before modifiers and morph blending. Root-motion curve export is controlled separately below."), mainSetup.ResetRootPosition);
                        EditorGUILayout.BeginHorizontal();
                        Rect rootMotionRect = EditorGUILayout.GetControlRect();
                        HandleExportSettingMenu(rootMotionRect, EExportSetting.DisableRootMotion, mainSetup);

                        mainSetup.Export_DisableRootMotionExport = EditorGUI.Toggle(rootMotionRect, new GUIContent("Disable RootMotion Export:", "Ignore saving any root motion in the exported clip"), mainSetup.Export_DisableRootMotionExport);
                        EditorGUIUtility.labelWidth = 110;
                        mainSetup.Export_JoinRootMotion = EditorGUILayout.Toggle(new GUIContent("Join RootMotion:", "If original clip has some root motion, now it can be combined"), mainSetup.Export_JoinRootMotion);
                        EditorGUIUtility.labelWidth = 180;
                        EditorGUILayout.EndHorizontal();

                        GUILayout.Space(4);

                        Rect framerateRect = EditorGUILayout.GetControlRect();
                        HandleExportSettingMenu(framerateRect, EExportSetting.Framerate, mainSetup);

                        if (TargetClip != null && mainSetup.ExportFramerate == 0f)
                        {
                            float fps = TargetClip.frameRate;
                            GUI.color = new Color(1f, 1f, 1f, 0.7f);
                            fps = ADFields.FloatField(framerateRect, "Export Framerate:", fps);
                            GUI.color = Color.white;
                            if (fps != TargetClip.frameRate) mainSetup.ExportFramerate = fps;
                        }
                        else
                        {
                            mainSetup.ExportFramerate = ADFields.FloatField(framerateRect, "Export Framerate:", mainSetup.ExportFramerate);
                            if (mainSetup.ExportFramerate <= 0f) mainSetup.ExportFramerate = 0f;
                            if (mainSetup.ExportFramerate > 240f) mainSetup.ExportFramerate = 240f;
                        }

                        EditorGUIUtility.labelWidth = 0;
                        EditorGUILayout.EndVertical();

                        EndUndoCheck();
                        // Undo breaks unity editor on humanoid IK undo!

                        if (currentMecanim)
                            //if (currentMecanim.isHuman)
                            {
                                GUILayout.Space(8);
                                EditorGUIUtility.labelWidth = 170;
                                EditorGUILayout.BeginHorizontal();
                                mainSetup.Additional_AnimationSampling = (ADClipSettings_Main.EAnimationSamplingMode)EditorGUILayout.EnumPopup(new GUIContent("Animation Sampling Mode: ", "How Animation Designer should sample animation. In previous versions there was used 'Mecanim' as default animation sampling mode (it was 'Humanoid IK' toggle)"), mainSetup.Additional_AnimationSampling);
                                //mainSetup.Additional_UseHumanoidMecanimIK = EditorGUILayout.Toggle(new GUIContent("Humanoid IK: ", "Using mecanim humanoid foot ik on the preview for extra precision for the animations. (more cpu usage)"), mainSetup.Additional_UseHumanoidMecanimIK);

                                EditorGUILayout.EndHorizontal();
                                EditorGUIUtility.labelWidth = 0;
                            }

                        GUILayout.Space(4);

                        if (TargetClip && !IsSecondarySession)
                        {
                            ADInspectorGUI.DrawUILineCommon();

                            EditorGUILayout.BeginHorizontal();

                            latestSecondaryAnimator = (Transform)EditorGUILayout.ObjectField(new GUIContent("Secondary Animator:", "Playing animation on some other character, the played clip will be synced with animation designer edited clip - can be useful for creating finisher animations."), latestSecondaryAnimator, typeof(Transform), true);
                            
                            if (latestSecondaryAnimator)
                            {
                                latestSecondaryAnimatorClip = ADClipImporterUtilities.ClipField(new GUIContent(""), latestSecondaryAnimatorClip, true);
                            }

                            EditorGUILayout.EndHorizontal();


                            if (latestSecondaryAnimator != null)
                            {
                                if (latestSecondaryAnimatorClip != null)
                                {
                                    if (TargetClip.length != 0f && latestSecondaryAnimatorClip.length != 0f)
                                    {
                                        if (TargetClip.length != latestSecondaryAnimatorClip.length)
                                        {
                                            EditorGUILayout.HelpBox("Clips don't have the same duration! Ratio: " + (TargetClip.length / latestSecondaryAnimatorClip.length), MessageType.None);
                                        }

                                        GUILayout.Space(1);

                                        EditorGUIUtility.labelWidth = 190;
                                        moveSecondaryAnimator = EditorGUILayout.Toggle(new GUIContent(" Move Secondary Animator:", ADGUIResources.Tex_Movement), moveSecondaryAnimator);
                                        EditorGUIUtility.labelWidth = 0;

                                        if (moveSecondaryAnimator)
                                        {
                                            GUILayout.Space(1);
                                            EditorGUI.indentLevel++;

                                            seconadaryAnimatorPosition = ADFields.Vector3Field("Position: ", seconadaryAnimatorPosition);
                                            seconadaryAnimatorRotation = ADFields.Vector3Field("Rotation: ", seconadaryAnimatorRotation);

                                            EditorGUI.indentLevel--;
                                        }

                                        GUILayout.Space(4);
                                    }
                                }
                            }

                            if (latestSecondaryAnimator)
                                DrawSecondaryWindowLauncher();

                            GUILayout.Space(3);
                        }

                        //if (TargetClip.isLooping == false || (TargetClip.legacy && TargetClip.wrapMode != WrapMode.Loop))
                        //{
                        //    if (GUILayout.Button("Set original clip 'Loop'"))
                        //    {
                        //        string path = AssetDatabase.GetAssetPath(TargetClip);
                        //        if (!string.IsNullOrEmpty(path))
                        //        {
                        //            var mainAsset = AssetDatabase.LoadMainAssetAtPath(path);
                        //            if (mainAsset)
                        //            {
                        //                var sett = AnimationUtility.GetAnimationClipSettings(TargetClip);
                        //                sett.loopTime = true;
                        //                if (TargetClip.legacy) TargetClip.wrapMode = WrapMode.Loop;

                        //                AnimationUtility.SetAnimationClipSettings(TargetClip, sett);

                        //                EditorUtility.SetDirty(TargetClip);
                        //                EditorUtility.SetDirty(mainAsset);
                        //                AssetDatabase.Refresh();
                        //                AssetDatabase.SaveAssets();
                        //                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                        //            }
                        //        }

                        //    }
                        //}
                    }

                    GUILayout.Space(3);
                    EditorGUILayout.EndVertical();
                }
            }

            DrawUtilityProps();
            DrawSetupComments(ADModule_Comment.ECommentDisplay.SetupBookmarkLower);
        }

        bool DrawSetupComments(ADModule_Comment.ECommentDisplay position)
        {
            if (!S || !TargetClip) return false;

            foreach (var modules in S.CustomModuleSetupsForClips)
            {
                if (modules == null || modules.SettingsForClip != TargetClip) continue;
                if (modules.SetIDHash != SelectedSetupHash) continue;

                bool belowBookmarks = position == ADModule_Comment.ECommentDisplay.AlwaysBelowBookmarks;
                bool upper = position == ADModule_Comment.ECommentDisplay.SetupBookmarkUpper;
                float spaceBefore = belowBookmarks ? 4f : upper ? 2f : 0f;
                bool drewComment = false;

                foreach (var set in modules.CustomModules)
                {
                    if (set == null || !set.Enabled) continue;
                    if (set.ModuleReference is ADModule_Comment comment) drewComment |= comment.DrawSetupComment(S, set, position, drewComment ? 0f : spaceBefore);
                }

                if (drewComment && !belowBookmarks) GUILayout.Space(upper ? 2f : 5f);

                return drewComment;
            }

            return false;
        }

        bool additionalSetupSettingsFoldout = false;

        #region GUI Related


        void DrawPreSetupTab()
        {
            EditorGUILayout.LabelField(new GUIContent(" Armature Setup", EditorGUIUtility.IconContent("AvatarSelector").image, "Setup for the animated character armature"), ADGUIResources.HeaderStyleBig);
            GUILayout.Space(4);
            ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 8, 0.975f);

            if (S.SkelRootBone == latestAnimator) GUI.color = new Color(1f, 1f, 0f, 1f);


            DrawRootBoneField();
            //EditorGUILayout.BeginHorizontal();
            //Transform skelRoot = (Transform)EditorGUILayout.ObjectField(new GUIContent("Skeleton Root"), S.Armature.RootBoneReference.TempTransform, typeof(Transform), true);
            //if (skelRoot != S.SkelRootBone) { S.Armature.SetRootBoneRef(skelRoot); S._SetDirty(); }

            //GUI.color = preGuiC;
            //if (S.SkelRootBone == latestAnimator) GUILayout.Label(new GUIContent(ADGUIResources.Tex_Warning, "Skeleton root is same as animator transform, it probably will produce glitches!"), GUILayout.Width(16));

            //EditorGUILayout.EndHorizontal();

            Transform pelvRef;
            bool calibratePelvis;
            EditorGUILayout.BeginHorizontal();
            pelvRef = (Transform)EditorGUILayout.ObjectField(new GUIContent("Skeleton Pelvis"), S.Armature.PelvisBoneReference.TempTransform, typeof(Transform), true);
            calibratePelvis = EditorGUILayout.ToggleLeft(
                new GUIContent("Calibrate", "Restore the pelvis local position and rotation from the saved default pose before every animation sample."),
                S.CalibratePelvis, GUILayout.Width(78f));
            EditorGUILayout.EndHorizontal();

            if (pelvRef != S.ReferencePelvis) { S.Armature.SetPelvisRef(pelvRef); S._SetDirty(); }
            if (calibratePelvis != S.CalibratePelvis)
            {
                Undo.RecordObject(S, "Change pelvis calibration");
                S.CalibratePelvis = calibratePelvis;
                S._SetDirty();
            }

            if (currentMecanim != null)
            {
                bool applyRootMotion = EditorGUILayout.Toggle("Apply Root Motion", currentMecanim.applyRootMotion);

                if (applyRootMotion != currentMecanim.applyRootMotion)
                {
                    Undo.RecordObject(currentMecanim, "Change Apply Root Motion");
                    currentMecanim.applyRootMotion = applyRootMotion;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(currentMecanim);
                }
            }

            if (S._Tips_RootAndHipsMakeSureCounter < 8)
            {
                GUILayout.Space(5);
                MessageType rootHipsWarnType = MessageType.Warning;
                if (S._Tips_RootAndHipsMakeSureCounter > 2) rootHipsWarnType = MessageType.Info;
                if (S._Tips_RootAndHipsMakeSureCounter > 4) rootHipsWarnType = MessageType.None;
                EditorGUILayout.HelpBox("MAKE SURE that Skeleton Root  (first skeleton bone - NOT Animator object)\nand Skeleton Pelvis  (parent object of legs)  is assigned correctly!", rootHipsWarnType);
                Rect mesR = GUILayoutUtility.GetLastRect();

                if (GUI.Button(mesR, new GUIContent("", "Click to dismiss"), GUIStyle.none))
                {
                    S._Tips_RootAndHipsMakeSureCounter = 8;

                    S._SetDirty();
                }
            }

        }


        [SerializeField] int _sel_SetupDisplayLimb = -1;

        void _LimbsRefresh()
        {

            if (DisplaySave.Armature.LatestAnimator == null)
                DisplaySave.Armature.LatestAnimator = DisplaySave.LatestAnimator;

            if (Limbs.Count == 0)
            {
                DisplaySave.PrepareAutoLimbs(DisplaySave.Armature);
            }

            for (int i = 0; i < DisplaySave.Limbs.Count; i++)
            {
                DisplaySave.Limbs[i].GizmosBlend = 1f;
                DisplaySave.Limbs[i].Index = i;
                DisplaySave.Limbs[i].RefresTransformReferences(DisplaySave.Armature);
            }
        }

        [System.NonSerialized] private ADArmatureLimb copiedLimbSetup;
        [System.NonSerialized] private List<ADBoneID> copiedLimbBones;

        /// <summary> Copy bone records without sharing their runtime simulation state </summary>
        private static List<ADBoneID> CopyLimbSetupBones(List<ADBoneID> bones)
        {
            List<ADBoneID> copies = new List<ADBoneID>();

            for (int i = 0; i < bones.Count; i++)
            {
                ADBoneID bone = bones[i];

                if (bone == null)
                {
                    copies.Add(new ADBoneID(""));

                    continue;
                }

                ADBoneID copy = new ADBoneID(bone.BoneName, bone.BonePath);
                copy.BodyBoneId = bone.BodyBoneId;
                copy.AnimationBlend = bone.AnimationBlend;
                copy.ElasticnessBlend = bone.ElasticnessBlend;
                copy.LimbEffectsBlend = bone.LimbEffectsBlend;

                copies.Add(copy);
            }

            return copies;
        }

        /// <summary> Show clipboard and chain actions for a limb setup </summary>
        private void ShowLimbSetupMenu(ADArmatureLimb limb)
        {
            AnimationDesignerSave save = DisplaySave;

            if (!save) return;
            if (limb == null) return;

            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Copy settings"), false, () =>
            {
                copiedLimbSetup = new ADArmatureLimb();
                copiedLimbSetup.LimbType = limb.LimbType;
                copiedLimbSetup.GizmosBlend = limb.GizmosBlend;
                copiedLimbSetup.AnimationBlend = limb.AnimationBlend;
                copiedLimbSetup.Calibrate = limb.Calibrate;
                copiedLimbSetup.ExecuteFirst = limb.ExecuteFirst;
            });

            menu.AddItem(new GUIContent("Copy bones"), false, () =>
            {
                copiedLimbBones = CopyLimbSetupBones(limb.Bones);
            });

            if (copiedLimbSetup != null)
            {
                menu.AddItem(new GUIContent("Paste settings"), false, () =>
                {
                    if (!save) return;
                    if (!save.Limbs.Contains(limb)) return;

                    if (EnableUndo) Undo.RecordObject(save, "Paste Limb Settings");

                    limb.LimbType = copiedLimbSetup.LimbType;
                    limb.GizmosBlend = copiedLimbSetup.GizmosBlend;
                    limb.AnimationBlend = copiedLimbSetup.AnimationBlend;
                    limb.ExecuteFirst = copiedLimbSetup.ExecuteFirst;

                    if (copiedLimbSetup.Calibrate && !limb.Calibrate)
                    {
                        save.RestoreTPose();
                        limb.CheckComponentsBlendingInitialization(true);
                    }

                    limb.Calibrate = copiedLimbSetup.Calibrate;

                    save._SetDirty();
                    Repaint();
                    SceneView.RepaintAll();
                });
            }

            if (copiedLimbBones != null)
            {
                menu.AddItem(new GUIContent("Paste bones"), false, () =>
                {
                    if (!save) return;
                    if (!save.Limbs.Contains(limb)) return;

                    if (EnableUndo) Undo.RecordObject(save, "Paste Limb Bones");

                    limb.SetSetupBones(CopyLimbSetupBones(copiedLimbBones));
                    limb.RefresTransformReferences(save.Armature);

                    save._SetDirty();
                    Repaint();
                    SceneView.RepaintAll();
                });
            }

            menu.AddItem(new GUIContent("Remove"), false, () =>
            {
                if (!save) return;

                int index = save.Limbs.IndexOf(limb);

                if (index < 0) return;

                if (EnableUndo) Undo.RecordObject(save, "Remove Limb");

                save.Limbs.RemoveAt(index);

                if (DisplaySave == save)
                {
                    if (_sel_SetupDisplayLimb == index) _sel_SetupDisplayLimb = -1;
                    else if (_sel_SetupDisplayLimb > index) _sel_SetupDisplayLimb--;
                }

                save._SetDirty();
                Repaint();
                SceneView.RepaintAll();
            });

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Clear Whole Chain"), false, () =>
            {
                if (!save) return;
                if (!save.Limbs.Contains(limb)) return;

                if (EnableUndo) Undo.RecordObject(save, "Clear Limb Chain");

                limb.SetSetupBones(new List<ADBoneID>());

                save._SetDirty();
                Repaint();
                SceneView.RepaintAll();
            });

            AddLimbOrderMenu(menu, save, limb);
            menu.ShowAsContext();
        }

        void AddLimbOrderMenu(GenericMenu menu, AnimationDesignerSave save, ADArmatureLimb limb)
        {
            int index = save.Limbs.IndexOf(limb);

            menu.AddSeparator("");
            if (index > 0) menu.AddItem(new GUIContent("Move left in order"), false, () => MoveLimb(save, limb, false));
            else menu.AddDisabledItem(new GUIContent("Move left in order"));

            if (index >= 0 && index + 1 < save.Limbs.Count) menu.AddItem(new GUIContent("Move right in order"), false, () => MoveLimb(save, limb, true));
            else menu.AddDisabledItem(new GUIContent("Move right in order"));
        }

        void MoveLimb(AnimationDesignerSave save, ADArmatureLimb limb, bool right)
        {
            if (!save || DisplaySave != save) return;

            int index = save.Limbs.IndexOf(limb);
            int next = index + (right ? 1 : -1);

            if (index < 0 || next < 0 || next >= save.Limbs.Count) return;
            if (EnableUndo) Undo.RecordObject(save, "Move Limb");

            save.ChangeLimbsOrder(limb, right);
            _sel_SetupDisplayLimb = AnimationDesignerSave.SwapLimbIndex(_sel_SetupDisplayLimb, index, next);
            _sel_elasticLimb = AnimationDesignerSave.SwapLimbIndex(_sel_elasticLimb, index, next);
            _sel_ikLimb = AnimationDesignerSave.SwapLimbIndex(_sel_ikLimb, index, next);

            save._SetDirty();
            Repaint();
            SceneView.RepaintAll();
        }

        void DrawLimbsSetup()
        {
            GUILayout.Space(3);
            if (isReady == false) { EditorGUILayout.HelpBox("First prepare Armature", MessageType.Info); return; }

            if (Limbs.Count == 0)
            {
                EditorGUILayout.HelpBox("No Limbs To Display", MessageType.Info);
                GUILayout.Space(3);
                GUI.backgroundColor = Color.green;
                if (GUILayout.Button("Add First Limb")) { Limbs.Add(new ADArmatureLimb()); }
                GUI.backgroundColor = preBG;
                _LimbsRefresh();
                return;
            }

            _LimbsRefresh();

            ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 8, 0.975f);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(20);

            EditorGUILayout.LabelField(new GUIContent(" Limb Setups", ADGUIResources.Tex_Bone, "Limbs are parented transform chains. Multiple transform to apply some effects on"), ADGUIResources.HeaderStyleBig);

            if (Limbs.Count > 0)
            {
                if (GUILayout.Button("+", ADGUIResources.ButtonStyle, GUILayout.Width(24), GUILayout.Height(19)))
                {
                    var nLimb = new ADArmatureLimb();
                    nLimb.RefreshLimb(S);

                    Limbs.Add(nLimb);
                    _sel_SetupDisplayLimb = Limbs.Count - 1;
                }
            }

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(9);

            StartUndoCheckFor(this, ": Setup Limb");
            DrawSelectorGUI(DisplaySave.Limbs, ref _sel_SetupDisplayLimb, 22, position.width - 30, onRightClick: ShowLimbSetupMenu);
            EndUndoCheckFor(this);


            if (_sel_SetupDisplayLimb > -1)
                if (Limbs.ContainsIndex(_sel_SetupDisplayLimb, true))
                {
                    var selectedLimb = Limbs[_sel_SetupDisplayLimb];

                    GUILayout.Space(3);
                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                    StartUndoCheck(": Limbs Setup");

                    selectedLimb.DisplaySetupGUI(S);

                    EndUndoCheck();

                    EditorGUILayout.EndVertical();


                    if (selectedLimb.RemoveMe)
                    {
                        Limbs.RemoveAt(_sel_SetupDisplayLimb);
                        _sel_SetupDisplayLimb = -1;
                    }

                }
                else
                {
                    GUILayout.Space(5);
                    EditorGUILayout.HelpBox("No Limb Selected", MessageType.Info);
                    GUILayout.Space(5);
                }

        }

        #endregion


        #region Gizmos Related

        void _Gizmos_SetupCategory()
        {
            if (_sel_SetupDisplayLimb != -1)
                if (Limbs.ContainsIndex(_sel_SetupDisplayLimb, true))
                {
                    Handles.color = new Color(0.2f, 0.9f, 0.7f, 0.4f + timeSin01 * 0.5f);
                    Limbs[_sel_SetupDisplayLimb].DrawGizmos(1.5f);
                }
        }

        #endregion


        #region Update Loop Related

        void _Update_SetupCategory()
        {

        }

        #endregion

    }

}
