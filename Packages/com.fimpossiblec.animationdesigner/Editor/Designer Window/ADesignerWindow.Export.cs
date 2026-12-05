using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Editor courutine usings
//using Unity.EditorCoroutines.Editor;
//using System.Collections;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {
        //bool includeHeadKeyframes = false;
        //bool includeFingersKeyframes = false;
        bool additionalBakeSettingsFoldout = false;
        //float optimizeCurves = 0.01f;
        public static bool isBaking = false;
        internal static AnimationDesignerWindow ExportOwner;

        public static bool _forceExportGeneric
        {
            get { var owner = ExportOwner ? ExportOwner : Get; return owner && owner.ForceExportGeneric; }
            set { var owner = ExportOwner ? ExportOwner : Get; if (owner) owner.ForceExportGeneric = value; }
        }

        public static bool _exportLegacy
        {
            get { var owner = ExportOwner ? ExportOwner : Get; return owner && owner.ExportLegacy; }
            set { var owner = ExportOwner ? ExportOwner : Get; if (owner) owner.ExportLegacy = value; }
        }

        public static int CurrentBakeFrame = 0;
        public static bool DebugSurgic = false;

        float exportFramerate = 0f;

        static void CopyClipImportSettings(ModelImporterClipAnimation source, ModelImporterClipAnimation target)
        {
            target.additiveReferencePoseFrame = source.additiveReferencePoseFrame;
            target.curves = source.curves;
            target.cycleOffset = source.cycleOffset;
            target.events = source.events;
            target.hasAdditiveReferencePose = source.hasAdditiveReferencePose;
            target.heightFromFeet = source.heightFromFeet;
            target.heightOffset = source.heightOffset;
            target.keepOriginalOrientation = source.keepOriginalOrientation;
            target.keepOriginalPositionXZ = source.keepOriginalPositionXZ;
            target.keepOriginalPositionY = source.keepOriginalPositionY;
            target.lockRootHeightY = source.lockRootHeightY;
            target.lockRootPositionXZ = source.lockRootPositionXZ;
            target.lockRootRotation = source.lockRootRotation;
            target.loop = source.loop;
            target.loopPose = source.loopPose;
            target.loopTime = source.loopTime;
            target.maskSource = source.maskSource;
            target.maskType = source.maskType;
            target.mirror = source.mirror;
            target.rotationOffset = source.rotationOffset;
            target.wrapMode = source.wrapMode;
        }

        static void CopyClipImportSettings(AnimationClip source, ModelImporterClipAnimation target)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(source);
            target.cycleOffset = settings.cycleOffset;
            target.events = source.events;
            target.heightFromFeet = settings.heightFromFeet;
            target.heightOffset = settings.level;
            target.keepOriginalOrientation = settings.keepOriginalOrientation;
            target.keepOriginalPositionXZ = settings.keepOriginalPositionXZ;
            target.keepOriginalPositionY = settings.keepOriginalPositionY;
            target.lockRootHeightY = settings.loopBlendPositionY;
            target.lockRootPositionXZ = settings.loopBlendPositionXZ;
            target.lockRootRotation = settings.loopBlendOrientation;
            target.loop = source.isLooping;
            target.loopPose = settings.loopBlend;
            target.loopTime = settings.loopTime;
            target.mirror = settings.mirror;
            target.rotationOffset = settings.orientationOffsetY;
            target.wrapMode = source.wrapMode;
        }

        void ShowFolderExportMenu(AnimationDesignerSave.DesignedClipFolder folder)
        {
            GenericMenu menu = new GenericMenu();
            AnimationDesignerSave save = S;
            Transform animator = latestAnimator;
            var clips = folder.Clips.FindAll(clip => clip && mainClipSetups.ContainsKey(clip));

            void QueueExport(string destination, ModelImporterAnimationType type, bool newFbx = false, bool inject = false, bool overwrite = false)
            {
                QueueEditorEvent(() =>
                {
                    if (S != save || latestAnimator != animator) return;
                    if (!IsReady || IsExportingAnimation) return;

                    ExportFolderClips(clips, destination, type, newFbx, inject, overwrite);
                });
            }

            void ChooseDirectory(ModelImporterAnimationType type, bool overwrite = false)
            {
                string initial = save.GetExportDirectory();
                string selected = EditorUtility.SaveFolderPanel("Export " + folder.Name, string.IsNullOrEmpty(initial) ? Application.dataPath : Application.dataPath + initial.Substring("Assets".Length), "");

                if (string.IsNullOrEmpty(selected)) return;

                if (!AnimationDesignerSave.TryResolveExportDirectory(selected, out string directory))
                {
                    EditorUtility.DisplayDialog("Export Folder", "Choose a folder inside this project's Assets folder.", "OK");

                    return;
                }

                QueueExport(directory, type, overwrite: overwrite);
            }

            if (latestAnimator.IsHuman()) menu.AddItem(new GUIContent("Humanoid"), false, () => ChooseDirectory(ModelImporterAnimationType.Human));
            else menu.AddDisabledItem(new GUIContent("Humanoid"));

            menu.AddItem(new GUIContent("Generic"), false, () => ChooseDirectory(ModelImporterAnimationType.Generic));
            menu.AddItem(new GUIContent("Legacy"), false, () => ChooseDirectory(ModelImporterAnimationType.Legacy));

            if (latestAnimator.IsHuman()) menu.AddItem(new GUIContent("Overwrite/Humanoid"), false, () => ChooseDirectory(ModelImporterAnimationType.Human, true));
            else menu.AddDisabledItem(new GUIContent("Overwrite/Humanoid"));

            menu.AddItem(new GUIContent("Overwrite/Generic"), false, () => ChooseDirectory(ModelImporterAnimationType.Generic, true));
            menu.AddItem(new GUIContent("Overwrite/Legacy"), false, () => ChooseDirectory(ModelImporterAnimationType.Legacy, true));
#if FIMSPACE_UNITY_FBX_EXPORTER
            menu.AddSeparator("");
            if (save.FBXExportReference)
            {
                menu.AddItem(new GUIContent("New FBX"), false, () =>
                {
                    string directory = save.GetExportDirectory();
                    if (string.IsNullOrEmpty(directory)) directory = "Assets";

                    string path = EditorUtility.SaveFilePanelInProject("Export folder as FBX", folder.Name, "fbx", "Save all animations as takes in one FBX.", directory);

                    if (!string.IsNullOrEmpty(path)) QueueExport(path, ModelImporterAnimationType.Generic, newFbx: true);
                });

                menu.AddItem(new GUIContent("Inject to existing FBX"), false, () =>
                {
                    string path = SelectExistingFBXPopup();

                    if (!string.IsNullOrEmpty(path)) QueueExport(path, ModelImporterAnimationType.Generic, inject: true);
                });
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("New FBX", "Assign FBX Base first"));
                menu.AddDisabledItem(new GUIContent("Inject to existing FBX", "Assign FBX Base first"));
            }
#endif
            menu.ShowAsContext();
        }

        void ExportFolderClips(List<AnimationClip> clips, string directory, ModelImporterAnimationType type, bool newFbx, bool inject, bool overwrite)
        {
            AnimationClip previousClip = TargetClip;
            AnimationClip previousSaved = LatestSaved;
            int previousVariant = SelectedSetupHash;
            float previousTime = animationElapsed;
            bool previousPlaying = playPreview;
            bool previousDesigner = updateDesigner;
            bool previousGeneric = ForceExportGeneric;
            bool previousLegacy = ExportLegacy;
            int exported = 0;
            AnimationClip lastExportedClip = null;

            try
            {
                playPreview = false;
                updateDesigner = true;
                ForceExportGeneric = type != ModelImporterAnimationType.Human;
                ExportLegacy = type == ModelImporterAnimationType.Legacy;

                if (newFbx)
                {
                    if (ExportNewFBX(directory, clips))
                    {
                        lastExportedClip = LatestSaved;
                        ShowNotification(new GUIContent("Exported " + clips.Count + " takes"));
                    }

                    return;
                }

                if (inject)
                {
                    if (InjectClipsToFBX(directory, clips))
                    {
                        lastExportedClip = LatestSaved;
                        ShowNotification(new GUIContent("Injected " + clips.Count + " clips"));
                    }

                    return;
                }

                var reservedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (overwrite)
                {
                    foreach (var setup in S.MainSetupsForClips)
                    {
                        if (setup != null && setup.SettingsForClip) reservedPaths.Add(AssetDatabase.GetAssetPath(setup.SettingsForClip));
                    }
                }

                foreach (var clip in clips)
                {
                    TargetClip = clip;
                    OnClipSwitch();
                    if (clip == previousClip) SelectedSetupHash = previousVariant;

                    OnTargetAnimationClipChange();

                    string name = GetExportClipName(clip.name);

                    foreach (char invalid in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');

                    string path = directory + "/" + name + ".anim";

                    if (overwrite)
                    {
                        int suffix = 1;

                        while (!reservedPaths.Add(path)) path = directory + "/" + name + " " + suffix++ + ".anim";
                    }
                    else
                    {
                        path = AssetDatabase.GenerateUniqueAssetPath(path);
                    }

                    bool saved = overwrite && System.IO.File.Exists(path) ? OverwriteFolderClip(path) : ExportClipAsset(path, false, false, true, ExportLegacy);

                    if (!saved) break;

                    lastExportedClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    exported++;
                }

                ShowNotification(new GUIContent("Exported " + exported + " of " + clips.Count + " clips"));
            }
            catch (Exception exc)
            {
                Debug.LogException(exc);
                EditorUtility.DisplayDialog("Folder Export", "Export stopped at " + TargetClip.name + " after saving " + exported + " clips. See the Console for details.", "OK");
            }
            finally
            {
                ForceExportGeneric = previousGeneric;
                ExportLegacy = previousLegacy;
                updateDesigner = previousDesigner;
                LatestSaved = previousSaved;
                TargetClip = previousClip;
                OnClipSwitch();
                SelectedSetupHash = previousVariant;
                GetTargetClipSettings();

                playPreview = previousPlaying;
                animationElapsed = previousTime;
                if (previousClip) SimulateKeyframePreview(0f);

                lastUpdateTime = EditorApplication.timeSinceStartup;
                Repaint();

                if (lastExportedClip) EditorGUIUtility.PingObject(lastExportedClip);
            }
        }

        string GetExportClipName(string fallback)
        {
            if (_anim_MainSet == null || string.IsNullOrWhiteSpace(_anim_MainSet.AlternativeName)) return fallback;

            return (_anim_MainSet.AlternativeUsePrefix ? "Anim - " : "") + _anim_MainSet.AlternativeName;
        }

        bool OverwriteFolderClip(string path)
        {
            var existing = AssetDatabase.LoadMainAssetAtPath(path) as AnimationClip;
            if (!existing) throw new InvalidOperationException("Expected an animation clip at " + path);

            string temporaryPath = AssetDatabase.GenerateUniqueAssetPath("Assets/ADFolderBake_" + Guid.NewGuid().ToString("N") + ".anim");

            try
            {
                if (!ExportClipAsset(temporaryPath, false, false, true, ExportLegacy)) return false;

                var baked = AssetDatabase.LoadAssetAtPath<AnimationClip>(temporaryPath);
                baked.name = existing.name;
                EditorUtility.CopySerialized(baked, existing);

                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);

                return true;
            }
            finally
            {
                AssetDatabase.DeleteAsset(temporaryPath);
            }
        }

        public void ExportToFile(string path, bool rememberSavePath = false, bool forceAllCurves = false) => ExportClipAsset(path, rememberSavePath, forceAllCurves, false);

        bool ExportClipAsset(string path, bool rememberSavePath, bool forceAllCurves, bool snapshot, bool? legacyOverride = null)
        {
            if (!latestAnimator) return false;
            if (exportingPreviewOrigin) return false;

            RefreshPreviewOrigin();

            Transform target = latestAnimator;
            Transform parent = target.parent;
            Vector3 position = target.localPosition;
            Quaternion rotation = target.localRotation;
            Vector3 scale = target.localScale;
            Vector3 parentPosition = parent ? parent.position : Vector3.zero;
            Quaternion parentRotation = parent ? parent.rotation : Quaternion.identity;
            Vector3 parentScale = parent ? parent.localScale : Vector3.one;
            bool previousBaking = isBaking;
            AnimationDesignerWindow previousExportOwner = ExportOwner;
            ExportOwner = this;
            exportingPreviewOrigin = true;

            try
            {
                return ExportToFileInternal(path, rememberSavePath, forceAllCurves, snapshot, legacyOverride);
            }
            finally
            {
                if (parent)
                {
                    parent.SetPositionAndRotation(parentPosition, parentRotation);
                    parent.localScale = parentScale;
                }

                if (target)
                {
                    target.localPosition = position;
                    target.localRotation = rotation;
                    target.localScale = scale;
                }

                ExportOwner = previousExportOwner;
                isBaking = previousBaking;
                if (IsSecondarySession) pendingSecondarySeek = ESecondarySeek.Rebuild;
                exportingPreviewOrigin = false;
                RememberPreviewOutput();
                EditorUtility.ClearProgressBar();
            }
        }

        bool ExportToFileInternal(string path, bool rememberSavePath, bool forceAllCurves, bool snapshot, bool? legacyOverride)
        {
            isBaking = true;
            RefreshClipLengthModValues();

            //EditorCoroutineUtility.StartCoroutine(IEExportToFile(path), latestAnimator);
            //return;

            AnimationClip originalClip = TargetClip;
            AnimationClipSettings originalSettings = AnimationUtility.GetAnimationClipSettings(originalClip);
            AnimationClip newGeneratedClip = AssetDatabase.LoadAssetAtPath(path, typeof(AnimationClip)) as AnimationClip;
            ADBoneReference.LoopBakedPose = originalClip.isLooping;

            bool exists = false;
            if (newGeneratedClip == null) newGeneratedClip = new AnimationClip();
            else exists = true;


            exportFramerate = TargetClip.frameRate;
            newGeneratedClip.frameRate = TargetClip.frameRate;
            if (newGeneratedClip.frameRate <= 0f) newGeneratedClip.frameRate = 30;
            playPreview = false;

            if (_anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Playable)
            {
                animationElapsed = 0f;
                PlayableResetInitialPosition();
            }

            Vector3 preAnimPos = latestAnimator.transform.position;
            Quaternion preAnimRot = latestAnimator.transform.rotation;
            Vector3 preAnimLocalScale = latestAnimator.transform.localScale;

            #region Parent Save

            Transform preParent = latestAnimator.transform.parent;

            Vector3 preParentPos = Vector3.zero;
            Quaternion preParentRot = Quaternion.identity;
            Vector3 preParentScale = Vector3.one;

            if (preParent)
            {
                preParentPos = preParent.position;
                preParentRot = preParent.rotation;
                preParentScale = preParent.localScale;

                preParent.transform.position = Vector3.zero;
                preParent.transform.rotation = Quaternion.identity;
                preParent.transform.localScale = Vector3.one;
            }

            #endregion

            latestAnimator.transform.position = Vector3.zero;
            latestAnimator.transform.rotation = Quaternion.identity;
            latestAnimator.transform.localScale = Vector3.one;

            bool clipIsLooping = false;

            try
            {
                var targetArmature = Ar;
                var targetSetup = S;

                if ( forceAllCurves) // Generate export-only temporary setup and armature
                {
                    targetSetup = GameObject.Instantiate(targetSetup);
                    targetSetup.LatestAnimator = S.LatestAnimator;

                    targetArmature = targetSetup.Armature;
                    targetArmature.RootBoneReference = Ar.RootBoneReference;
                    targetArmature.PelvisBoneReference = Ar.PelvisBoneReference;
                    targetArmature.LatestAnimator = Ar.LatestAnimator;

                    for (int b = 0; b < targetArmature.BonesSetup.Count; b++)
                    {
                        targetArmature.BonesSetup[b].TempTransform = Ar.BonesSetup[b].TempTransform;
                        targetArmature.BonesSetup[b].CompressionFactor = Ar.BonesSetup[b].CompressionFactor;
                    }

                    targetArmature.VerifyArmatureWithAnimationClip(TargetClip, false, targetSetup);

                    foreach (var limb in targetArmature.BonesSetup)
                    {
                        limb.BakeBone = true;
                        limb.BakePosition = true;
                        limb.BakeScale = true;
                        //UnityEngine.Debug.Log("Limb: " + limb.BoneName + " - " + limb.TempTransform);
                    }
                }

                _anim_MainSet = targetSetup.GetSetupForClip(targetSetup.MainSetupsForClips, TargetClip, SelectedSetupHash);

                if (_anim_MainSet.ExportFramerate > 0)
                {
                    exportFramerate = _anim_MainSet.ExportFramerate;
                    newGeneratedClip.frameRate = exportFramerate;
                }

                animationElapsed = 0f;
                animationProgress = 0f;

                ForceZeroFramePose();
                CalmModel();
                if (_anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Playable) PlayableResetInitialPosition();

                StartBake(originalClip, targetSetup, targetArmature);

                int keys = Mathf.Max(1, Mathf.CeilToInt(_play_mod_clipOrigLen * _play_mod_clipLenMul * exportFramerate));
                //int trimmedKeysCount = Mathf.CeilToInt(_play_mod_Length * TargetClip.frameRate);

                int keysStartOffset = 0;
                int keysEndOffset = 0;
                if (_play_mod_clipStartTrim > 0f) keysStartOffset = Mathf.RoundToInt(_play_mod_clipStartTrim * keys);
                if (_play_mod_clipEndTrim > 0f) keysEndOffset = Mathf.RoundToInt(_play_mod_clipEndTrim * keys);

                int startKey = Mathf.Clamp(keysStartOffset, 0, keys - 1);
                int endKey = Mathf.Clamp(keys - keysEndOffset, startKey + 1, keys);

                int targetKeysCountAfterTrim = endKey - startKey;
                //UnityEngine.Debug.Log("startkey = " + startKey + " end = " + endKey + " trimCNT = " + targetKeysCountAfterTrim);

                ComputeBakeStepDelta((float)keys); // Prepare constant delta time for simulation
                ResetComponentsStates(true);

                float overSimulates = Mathf.Ceil(bakeFramerateRatio); // Density of additional frames if required

                //UnityEngine.Debug.Log("Framerate ratio: " + bakeFramerateRatio + " framerate " + TargetClip.frameRate + " oversimulates = " + overSimulates);

                #region Pre-simulating cycle for better modificators loop posing

                if (_anim_MainSet.Export_LoopClip == ADClipSettings_Main.ELoopClipDetection.AutoDetect)
                {
                    if (originalClip.legacy)
                    {
                        if (originalClip.wrapMode == WrapMode.Loop) clipIsLooping = true;
                    }
                    else
                    {
                        if (originalClip.isLooping || originalSettings.loopBlend || originalSettings.loopTime)
                        {

                            clipIsLooping = true;
                        }
                    }
                }
                else
                {
                    clipIsLooping = _anim_MainSet.Export_LoopClip == ADClipSettings_Main.ELoopClipDetection.ForceLoop;
                }


                if (clipIsLooping && keys > 1)
                {
                    int preLoops = 8;
                    if (keys > 100) preLoops = 6;
                    if (keys > 200) preLoops = 4;
                    if (keys > 400) preLoops = 1;

                    for (int l = 0; l < preLoops; l++)
                    {
                        for (int i = startKey; i <= endKey; i++)
                        {
                            EditorUtility.DisplayProgressBar("Pre-Simulating Animation Clip for better Loop Match...", (i + l * keys) + " / " + (keys * preLoops), (float)(i + l * keys) / (float)(keys * preLoops));

                            if (bakeFramerateRatio <= 1.05f)
                            {
                                animationElapsed = (((float)(i) / (float)(keys - 1)) * _play_mod_Length_PlusJustMul);
                                //animationElapsed = ((float)i / (float)(keys - 1)) * _play_mod_Length;
                                deltaTime = dt;
                                BakingPreSimulation();
                            }
                            else
                            {
                                //UnityEngine.Debug.Log("oversimulates = " + overSimulates + " ratio = " +bakeFramerateRatio);

                                for (int o = 0; o < overSimulates; o++)
                                {
                                    deltaTime = dt / overSimulates;
                                    float overSimProgr = (float)o / overSimulates;

                                    animationElapsed = (((float)((float)(i) + overSimProgr) / (float)(keys - 1)) * _play_mod_Length_PlusJustMul);
                                    //animationElapsed = ((float)((float)i + overSimProgr) / (float)(keys - 1)) * _play_mod_Length;
                                    BakingPreSimulation();
                                }
                            }
                        }
                    }
                }
                else // Presimulating but just on simple zero frame
                {
                    for (int i = startKey; i <= endKey; i++)
                    {
                        EditorUtility.DisplayProgressBar("Pre-Simulating Animation Clip for better Loop Match...", (i) + " / " + (keys), (float)(i) / (float)(keys));

                        if (bakeFramerateRatio <= 1.05f)
                        {
                            animationElapsed = 0f;
                            deltaTime = dt;
                            BakingPreSimulation();
                        }
                        else
                        {
                            for (int o = 0; o < overSimulates; o++)
                            {
                                deltaTime = dt / overSimulates;
                                float overSimProgr = (float)o / overSimulates;

                                animationElapsed = 0f;
                                BakingPreSimulation();
                            }
                        }
                    }
                }

                #endregion

                animationElapsed = 0f;
                animationProgress = 0f;
                BakingPreSimulation();

                for (int i = startKey; i <= endKey; i++)
                {
                    CurrentBakeFrame = i;
                    bool breakBake = EditorUtility.DisplayCancelableProgressBar("Baking Animation Clip...", i + " / " + keys, (float)i / (float)keys);

                    BakingLoop(ref newGeneratedClip, i, keys, startKey, endKey, targetArmature);

                    if (breakBake)
                    {
                        EditorUtility.ClearProgressBar();
                        if (!exists) DestroyImmediate(newGeneratedClip);

                        return false;
                    }
                }

                if (_anim_MainSet == null) { UnityEngine.Debug.Log("[Animation Designer Error] There is no 'main settings' reference!"); }
                if (_anim_MainSet != null) if (clipIsLooping) ADBoneReference.LoopWrapAdditionalFrames = _anim_MainSet.Export_LoopAdditionalKeys;
                if (exists) newGeneratedClip.ClearCurves();
                FinishBake(ref newGeneratedClip, originalClip, _anim_MainSet, targetArmature, targetSetup);

                #region Additional processes like copying events

                List<AnimationEvent> aEvents = new List<AnimationEvent>();

                if (S.Export_CopyEvents)
                    for (int e = 0; e < originalClip.events.Length; e++)
                    {
                        aEvents.Add(originalClip.events[e]);
                    }

                if (S.Export_CopyCurves)
                {
                    var origCurves = AnimationUtility.GetCurveBindings(originalClip);
                    var newCurves = AnimationUtility.GetCurveBindings(newGeneratedClip);

                    for (int o = 0; o < origCurves.Length; o++)
                    {
                        EditorCurveBinding origB = origCurves[o];

                        bool contains = false;
                        for (int n = 0; n < newCurves.Length; n++)
                        {
                            if (newCurves[n].propertyName == origB.propertyName)
                            {
                                contains = true;
                                break;
                            }
                        }

                        if (!contains)
                        {
                            AnimationCurve curve = AnimationUtility.GetEditorCurve(originalClip, origB);
                            ADAnimationGenerateUtils.DistrubuteCurveOnTime(ref curve, 0f, newGeneratedClip.length);
                            newGeneratedClip.SetCurve(origB.path, origB.type, origB.propertyName, curve);
                        }

                    }
                }


                if (_anim_cModuleSet != null) _anim_cModuleSet.OnExportFinalizeModules(originalClip, newGeneratedClip, S, _anim_MainSet, aEvents);


                if (_anim_ikSet != null)
                    if (_anim_ikSet.LimbIKSetups != null)
                        for (int i = 0; i < _anim_ikSet.LimbIKSetups.Count; i++)
                        {
                            _anim_ikSet.LimbIKSetups[i].GenerateGroundingEventsFor(newGeneratedClip, aEvents);
                            //_anim_ikSet.LimbIKSetups[i].ExportGroundingCurveFor(ref newGeneratedClip);
                        }

                AnimationUtility.SetAnimationEvents(newGeneratedClip, aEvents.ToArray());


                #endregion


            }
            catch (Exception exc)
            {
                EditorUtility.ClearProgressBar();
                if (snapshot) throw;

                UnityEngine.Debug.Log("[Animation Designer] Error occured during baking the animation clip!");
                UnityEngine.Debug.LogException(exc);
                bool externalExport = false;
                ReportExternalExportFailure(ref externalExport);
                if (externalExport) throw;

                EditorUtility.DisplayDialog("Error Occured!", "Some Error Occured during animation baking.\nPlease check console logs.\n(Also take look on your limbs setup if you're not lacking some of the bone transforms!)", "Ok");
            }



            isBaking = false;
            EditorUtility.ClearProgressBar();

            //if (exists) { var toDestr = AssetDatabase.LoadAssetAtPath(path, typeof(AnimationClip)); if (toDestr) DestroyImmediate(toDestr, true); }
            if (!exists) AssetDatabase.CreateAsset(newGeneratedClip, path);
            else
            {
                //UnityEngine.Debug.Log("[Animation Designer] Overwriting Animation Clip File - If you changed clip duration try saving animation clip file in new file. Unity seems to handle animation clip overwriting glitchy.");
            }

            newGeneratedClip.frameRate = exportFramerate;
            newGeneratedClip.legacy = legacyOverride ?? (ExportLegacy || originalClip.legacy);
            newGeneratedClip.wrapMode = originalClip.wrapMode;

            if (newGeneratedClip.wrapMode == WrapMode.Loop && !clipIsLooping)
            {
                newGeneratedClip.wrapMode = WrapMode.Default;
            }

            if (latestAnimator.IsHuman() && ForceExportGeneric == false)
            {
                if (S.Export_SetAllOriginalBake)
                {
                    originalSettings.keepOriginalPositionXZ = true;
                    originalSettings.keepOriginalOrientation = true;
                    originalSettings.keepOriginalPositionY = true;
                    originalSettings.loopBlendPositionXZ = true;
                    originalSettings.loopBlendOrientation = true;
                    originalSettings.loopBlendPositionY = true;

                    //if (newGeneratedClip.hasRootCurves || ADRootMotionBakeHelper.ClipContainsRootPositionCurves(newGeneratedClip) )
                    //{
                    //    originalSettings.keepOriginalPositionXZ = false;
                    //    originalSettings.loopBlendPositionXZ = false;
                    //}

                    //if (originalClip.isLooping || originalClip.isLooping || originalSettings.loopBlend || originalSettings.loopTime)
                    if (clipIsLooping)
                    {
                        bool loopBl = true;
                        if (_anim_MainSet != null)
                            if (_anim_MainSet.Export_LoopAdditionalKeys > 0) loopBl = false;

                        originalSettings.loopBlend = loopBl;
                        originalSettings.loopTime = true;
                    }
                    else
                    {
                        originalSettings.loopBlend = false;
                        originalSettings.loopTime = false;
                    }
                }
                else
                {
                    if (!clipIsLooping)
                    {
                        originalSettings.loopBlend = false;
                        originalSettings.loopTime = false;
                    }
                }

                newGeneratedClip.EnsureQuaternionContinuity();
            }
            else
            {
                if (clipIsLooping)
                {
                    if (currentLegacy) newGeneratedClip.wrapMode = WrapMode.Loop;
                    else
                    {
                        bool loopBl = true;
                        if (_anim_MainSet != null)
                            if (_anim_MainSet.Export_LoopAdditionalKeys > 0) loopBl = false;

                        originalSettings.loopBlend = loopBl;
                        originalSettings.loopTime = true;
                    }
                }
                else
                {
                    newGeneratedClip.wrapMode = WrapMode.Default;
                    originalSettings.loopTime = false;
                }
            }




            if (_anim_MainSet.Export_DisableRootMotionExport)
            {
                originalSettings.keepOriginalOrientation = true;
                originalSettings.orientationOffsetY = 0f;
            }

            if (_anim_MainSet.Export_ClipTimeOffset > 0.001f) originalSettings.cycleOffset = 0f;

            originalSettings.startTime = _play_mod_Length_PlusJustMul * _play_mod_clipStartTrim;
            originalSettings.stopTime = originalSettings.startTime + _play_mod_Length;
            AnimationUtility.SetAnimationClipSettings(newGeneratedClip, originalSettings);

            EditorUtility.SetDirty(newGeneratedClip);

            if (snapshot)
            {
                AssetDatabase.SaveAssetIfDirty(newGeneratedClip);
            }
            else
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            // Reimport for refresh
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            // Commend below are left for debugging if needed!
            if (debugLogs)
            {
                UnityEngine.Debug.Log("--- Animation Designer Debug Log Below ---\n(multiple logs because too long logs are not handles by unity)");
                string debug = "ORIGINAL CLIP INFO:\n";
                debug += GetClipReportLog(TargetClip);
                UnityEngine.Debug.Log(debug);

                debug = "EXPORTED CLIP INFO:\n";
                debug += GetClipReportLog(newGeneratedClip);
                UnityEngine.Debug.Log(debug);

                debug = "ADDITIONAL INFO:\n";
                debug += "Oversimulates: " + Mathf.Ceil(bakeFramerateRatio);
                debug += "\nBake frame ratio: " + bakeFramerateRatio;
                debug += "\nClip Length Multiplier: " + _anim_MainSet.ClipDurationMultiplier;
                debug += "\nClip Trims: " + _anim_MainSet.ClipTrimFirstFrames + "   <->   " + (1f - _anim_MainSet.ClipTrimLastFrames);
                UnityEngine.Debug.Log(debug);

            }

            newGeneratedClip = AssetDatabase.LoadAssetAtPath(path, typeof(AnimationClip)) as AnimationClip;

            if (rememberSavePath && newGeneratedClip && S)
            {
                string clipPath = AssetDatabase.GetAssetPath(newGeneratedClip);
                string directory = System.IO.Path.GetDirectoryName(clipPath)?.Replace('\\', '/');

                S.RememberExportDirectory(directory);
            }

            if (!snapshot)
            {
                Selection.activeObject = null;

                if (!newGeneratedClip) UnityEngine.Debug.Log("[Animation Designer] Something went wrong when creating animation clip file! No file created!");
                else EditorGUIUtility.PingObject(newGeneratedClip);

                LatestSaved = newGeneratedClip;
                latestSavedSource = newGeneratedClip ? originalClip : null;
            }


            #region Parent restore

            if (preParent)
            {
                preParent.transform.position = preParentPos;
                preParent.transform.rotation = preParentRot;
                preParent.transform.localScale = preParentScale;
            }

            #endregion


            latestAnimator.transform.position = preAnimPos;
            latestAnimator.transform.rotation = preAnimRot;
            latestAnimator.transform.localScale = preAnimLocalScale;

            CalmModel();

            latestAnimator.transform.position = preAnimPos;
            latestAnimator.transform.rotation = preAnimRot;
            latestAnimator.transform.localScale = preAnimLocalScale;

            return newGeneratedClip != null;
        }



        #region Editor Coroutine Baking Debugging




        //public IEnumerator IEExportToFile(string path)
        //{
        //    float coroMul = 0.175f;

        //    UnityEngine.Debug.Log("START");
        //    yield return new WaitForSecondsRealtime(1f * coroMul);

        //    AnimationClip originalClip = TargetClip;
        //    AnimationClipSettings originalSettings = AnimationUtility.GetAnimationClipSettings(originalClip);
        //    AnimationClip newGeneratedClip = AssetDatabase.LoadAssetAtPath(path, typeof(AnimationClip)) as AnimationClip;

        //    ADBoneReference.LoopBakedPose = originalClip.isLooping;

        //    bool exists = false;
        //    if (newGeneratedClip == null) newGeneratedClip = new AnimationClip(); else exists = true;

        //    newGeneratedClip.frameRate = TargetClip.frameRate;
        //    if (newGeneratedClip.frameRate <= 0f) newGeneratedClip.frameRate = 30;
        //    playPreview = false;


        //    UnityEngine.Debug.Log("ZERO");
        //    yield return new WaitForSecondsRealtime(1f * coroMul);


        //    Vector3 preAnimPos = latestAnimator.transform.position;
        //    Quaternion preAnimRot = latestAnimator.transform.rotation;
        //    Vector3 preAnimLocalScale = latestAnimator.transform.localScale;

        //    #region Parent Save

        //    Transform preParent = latestAnimator.transform.parent;

        //    Vector3 preParentPos = Vector3.zero;
        //    Quaternion preParentRot = Quaternion.identity;
        //    Vector3 preParentScale = Vector3.one;

        //    if (preParent)
        //    {
        //        preParentPos = preParent.position;
        //        preParentRot = preParent.rotation;
        //        preParentScale = preParent.localScale;

        //        preParent.transform.position = Vector3.zero;
        //        preParent.transform.rotation = Quaternion.identity;
        //        preParent.transform.localScale = Vector3.one;
        //    }

        //    #endregion

        //    latestAnimator.transform.position = Vector3.zero;
        //    latestAnimator.transform.rotation = Quaternion.identity;
        //    latestAnimator.transform.localScale = Vector3.one;

        //    UnityEngine.Debug.Log("RESET");
        //    yield return new WaitForSecondsRealtime(1f * coroMul);

        //    //ForceTPose();
        //    ForceZeroFramePose();
        //    CalmModel();
        //    StartBake(originalClip);

        //    int keys = Mathf.CeilToInt(TargetClip.length * _play_mod_clipLenMul * TargetClip.frameRate);
        //    //int trimmedKeysCount = Mathf.CeilToInt(_play_mod_Length * TargetClip.frameRate);

        //    int keysStartOffset = 0;
        //    int keysEndOffset = 0;
        //    if (_play_mod_clipStartTrim <= 0.001f) keysStartOffset = 0; else keysStartOffset = Mathf.RoundToInt(_play_mod_clipStartTrim * (TargetClip.length * TargetClip.frameRate) * _play_mod_clipLenMul);
        //    if (_play_mod_clipEndTrim <= 0.001f) keysEndOffset = 0; else keysEndOffset = Mathf.RoundToInt(_play_mod_clipEndTrim * (TargetClip.length * TargetClip.frameRate) * _play_mod_clipLenMul);

        //    int startKey = keysStartOffset;
        //    int endKey = keys - keysEndOffset;
        //    int targetKeysCountAfterTrim = endKey - startKey;

        //    ComputeBakeStepDelta(targetKeysCountAfterTrim); // Prepare constant delta time for simulation
        //    ResetComponentsStates(true);

        //    float overSimulates = Mathf.Ceil(bakeFramerateRatio); // Density of additional frames if required


        //    UnityEngine.Debug.Log("COMPONENTS RESETTED");
        //    yield return new WaitForSecondsRealtime(1f * coroMul);
        //    UnityEngine.Debug.Log("PRESIMULATING (oversimulates = " + overSimulates + " - ClipFramerate: " + TargetClip.frameRate + ")");


        //    #region Pre-simulating cycle for better modificators loop posing

        //    bool preSimulate = false;

        //    if (originalClip.legacy)
        //    {
        //        if (originalClip.wrapMode == WrapMode.Loop) preSimulate = true;
        //    }
        //    else
        //    {
        //        if (originalClip.isLooping || originalSettings.loopBlend || originalSettings.loopTime)
        //        {

        //            preSimulate = true;
        //        }
        //    }

        //    if (preSimulate)
        //    {
        //        int preLoops = 8;
        //        if (keys > 100) preLoops = 6;
        //        if (keys > 200) preLoops = 4;
        //        if (keys > 400) preLoops = 1;

        //        for (int l = 0; l < preLoops; l++)
        //        {
        //            for (int i = startKey; i <= endKey; i++)
        //            {
        //                //EditorUtility.DisplayProgressBar("Pre-Simulating Animation Clip for better Loop Match...", (i + l * keys) + " / " + (keys * preLoops), (float)(i + l * keys) / (float)(keys * preLoops));

        //                if (bakeFramerateRatio <= 1.05f)
        //                {
        //                    animationElapsed = (((float)(i) / (float)(keys - 1)) * _play_mod_Length_PlusJustMul);
        //                    //animationElapsed = ((float)i / (float)(keys - 1)) * _play_mod_Length;
        //                    deltaTime = dt;
        //                    BakingPreSimulation();
        //                    yield return new WaitForSecondsRealtime((0.001f / (4f + l * 2f)) * coroMul);
        //                }
        //                else
        //                {
        //                    //UnityEngine.Debug.Log("oversimulates = " + overSimulates + " ratio = " +bakeFramerateRatio);

        //                    for (int o = 0; o < overSimulates; o++)
        //                    {
        //                        deltaTime = dt / overSimulates;
        //                        float overSimProgr = (float)o / overSimulates;

        //                        animationElapsed = (((float)((float)(i) + overSimProgr) / (float)(keys - 1)) * _play_mod_Length_PlusJustMul);
        //                        //animationElapsed = ((float)((float)i + overSimProgr) / (float)(keys - 1)) * _play_mod_Length;
        //                        BakingPreSimulation();
        //                        yield return new WaitForSecondsRealtime((0.001f / (4f + l * 2f)) * coroMul);
        //                    }
        //                }
        //            }
        //        }
        //    }
        //    else // Presimulating but just on simple zero frame
        //    {
        //        UnityEngine.Debug.Log("PRESIMULATING ON ZERO FRAME - NOT LOOPED CLIP");

        //        for (int i = startKey; i <= endKey; i++)
        //        {
        //            //EditorUtility.DisplayProgressBar("Pre-Simulating Animation Clip for better Loop Match...", (i) + " / " + (keys), (float)(i) / (float)(keys));

        //            if (bakeFramerateRatio <= 1.05f)
        //            {
        //                animationElapsed = 0f;
        //                deltaTime = dt;
        //                BakingPreSimulation();
        //                yield return new WaitForSecondsRealtime((0.001f / (4f)) * coroMul);
        //            }
        //            else
        //            {
        //                for (int o = 0; o < overSimulates; o++)
        //                {
        //                    deltaTime = dt / overSimulates;
        //                    animationElapsed = 0f;
        //                    BakingPreSimulation();
        //                    yield return new WaitForSecondsRealtime((0.001f / (4f)) * coroMul);
        //                }
        //            }
        //        }
        //    }

        //    #endregion

        //    UnityEngine.Debug.Log("PRESIMULATING DONE");
        //    yield return new WaitForSecondsRealtime(1f * coroMul + 1f);
        //    UnityEngine.Debug.Log("BAKING");

        //    yield return new WaitForSecondsRealtime(0.3f);
        //    UnityEngine.Debug.Log("PRE CHECK");
        //    DebugSurgic = true;

        //    animationElapsed = 0f;
        //    animationProgress = 0f;
        //    BakingPreSimulation();
        //    yield return new WaitForSecondsRealtime(0.3f);
        //    UnityEngine.Debug.Log("PRE CHECK DONE");

        //    DebugSurgic = false;

        //    yield return new WaitForSecondsRealtime(1f * coroMul);
        //    if (bakeFramerateRatio <= 1.05f)
        //        UnityEngine.Debug.Log("NO OVERSIMULATING");
        //    else
        //        UnityEngine.Debug.Log("OVERSIMULATING WILL BE APPLIED");

        //    UnityEngine.Debug.Log("BAKING WILL START NOW");
        //    yield return new WaitForSecondsRealtime(1f * coroMul + 1f);

        //    for (float i = startKey; i <= endKey; i++)
        //    {

        //        if (bakeFramerateRatio <= 1.05f || i == startKey || i == endKey) // No need for oversimulating
        //        {
        //            animationElapsed = (((float)(i) / (float)(keys - 1)) * _play_mod_Length_PlusJustMul);
        //            deltaTime = dt;

        //            SampleCurrentAnimation(false);
        //            //UnityEngine.Debug.Log("LBake for " + animationElapsed + " = progress: " + animationProgress + " (" + i + "/" + keys + ")");
        //            UpdateSimulationAfterAnimators(null);
        //            LateUpdateSimulation();

        //            Ar.Bake_CaptureFramePose(animationElapsed);
        //            yield return new WaitForSecondsRealtime(Mathf.Max(0.125f, 0.4f - (float)i * 0.05f) * coroMul);
        //        }
        //        else // Oversimulating for 60fps density
        //        {
        //            overSimulates = Mathf.Ceil(bakeFramerateRatio); // Density of additional frames if required

        //            for (float o = 0; o < overSimulates; o++)
        //            {
        //                deltaTime = dt / overSimulates;
        //                float overSimProgr = o / overSimulates;

        //                animationElapsed = (((float)((float)(i) + overSimProgr) / (float)(keys - 1)) * _play_mod_Length_PlusJustMul);
        //                SampleCurrentAnimation(false);

        //                //UnityEngine.Debug.Log("Bake for " + animationElapsed + " = progress: " + animationProgress + " (" + i + "/" + keys + ")");
        //                UpdateSimulationAfterAnimators(null);
        //                LateUpdateSimulation();
        //                yield return new WaitForSecondsRealtime(Mathf.Max(0.125f, 0.4f - (float)i * 0.05f) * coroMul);
        //            }

        //            Ar.Bake_CaptureFramePose(animationElapsed);
        //        }

        //    }

        //    if (_anim_MainSet != null) ADBoneReference.LoopWrapAdditionalFrames = _anim_MainSet.Export_LoopAdditionalKeys;
        //    if (exists) newGeneratedClip.ClearCurves();
        //    FinishBake(ref newGeneratedClip, originalClip, _anim_MainSet);

        //    UnityEngine.Debug.Log("BAKING DONE");
        //    yield return new WaitForSecondsRealtime(1f * coroMul);

        //    EditorUtility.ClearProgressBar();

        //    if (!exists) AssetDatabase.CreateAsset(newGeneratedClip, path);


        //    newGeneratedClip.frameRate = TargetClip.frameRate;
        //    newGeneratedClip.EnsureQuaternionContinuity();
        //    newGeneratedClip.legacy = newGeneratedClip.legacy;
        //    newGeneratedClip.wrapMode = newGeneratedClip.wrapMode;


        //    if (latestAnimator.IsHuman())
        //    {
        //        if (S.Export_SetAllOriginalBake)
        //        {
        //            originalSettings.keepOriginalPositionXZ = true;
        //            originalSettings.keepOriginalOrientation = true;
        //            originalSettings.keepOriginalPositionY = true;
        //            originalSettings.loopBlendPositionXZ = true;
        //            originalSettings.loopBlendOrientation = true;
        //            originalSettings.loopBlendPositionY = true;

        //            if (TargetClip.isLooping)
        //            {
        //                originalSettings.loopBlend = true;
        //                originalSettings.loopTime = true;
        //            }
        //        }
        //    }

        //    UnityEngine.Debug.Log("SAVE");
        //    yield return new WaitForSecondsRealtime(.1f * coroMul);

        //    originalSettings.startTime = _play_mod_Length_PlusJustMul * _play_mod_clipStartTrim;
        //    //originalSettings.stopTime = newGeneratedClip.length;
        //    originalSettings.stopTime = originalSettings.startTime + _play_mod_Length;

        //    AnimationUtility.SetAnimationClipSettings(newGeneratedClip, originalSettings);
        //    EditorUtility.SetDirty(newGeneratedClip);

        //    AssetDatabase.SaveAssets();
        //    AssetDatabase.Refresh();

        //    // Reimport for refresh
        //    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);



        //    // Commend below are left for debugging if needed!
        //    if (debugLogs)
        //    {
        //        UnityEngine.Debug.Log("--- Animation Designer Debug Log Below ---\n(multiple logs because too long logs are not handles by unity)");
        //        string debug = "ORIGINAL CLIP INFO:\n";
        //        debug += GetClipReportLog(TargetClip);
        //        UnityEngine.Debug.Log(debug);

        //        debug = "EXPORTED CLIP INFO:\n";
        //        debug += GetClipReportLog(newGeneratedClip);
        //        UnityEngine.Debug.Log(debug);

        //        debug = "ADDITIONAL INFO:\n";
        //        debug += "Oversimulates: " + Mathf.Ceil(bakeFramerateRatio);
        //        debug += "\nBake frame ratio: " + bakeFramerateRatio;
        //        debug += "\nClip Length Multiplier: " + _anim_MainSet.ClipDurationMultiplier;
        //        debug += "\nClip Trims: " + _anim_MainSet.ClipTrimFirstFrames + "   <->   " + (1f - _anim_MainSet.ClipTrimLastFrames);
        //        UnityEngine.Debug.Log(debug);

        //    }


        //    newGeneratedClip = AssetDatabase.LoadAssetAtPath(path, typeof(AnimationClip)) as AnimationClip;

        //    Selection.activeObject = null; // Deselecting since I didn't find way to refresh inspector window of selected animation clip (old animation clip was displayed)

        //    if (newGeneratedClip) EditorGUIUtility.PingObject(newGeneratedClip);

        //    LatestSaved = newGeneratedClip;

        //    UnityEngine.Debug.Log("RESET");
        //    yield return new WaitForSecondsRealtime(1.2f * coroMul);

        //    #region Parent restore

        //    if (preParent)
        //    {
        //        preParent.transform.position = preParentPos;
        //        preParent.transform.rotation = preParentRot;
        //        preParent.transform.localScale = preParentScale;
        //    }

        //    #endregion


        //    latestAnimator.transform.position = preAnimPos;
        //    latestAnimator.transform.rotation = preAnimRot;
        //    latestAnimator.transform.localScale = preAnimLocalScale;

        //    UnityEngine.Debug.Log("DONE");
        //    isBaking = false;
        //    CalmModel();
        //}





        #endregion


        void BakingPreSimulation()
        {
            SampleCurrentAnimation(!isBaking);
            UpdateSimulationAfterAnimators(null);
            LateUpdateSimulation();
        }

        /// <summary>
        /// Average delta time for every simulation step on target clip duration in seconds
        /// </summary>
        private void ComputeBakeStepDelta(float keys)
        {
            if (keys > 0f)
            {
                dt = _play_mod_Length_PlusJustMul / keys;
            }
            else
            {
                if (exportFramerate <= 0f) dt = 0.1f;
                else dt = 1f / exportFramerate;
            }


            if (exportFramerate > 5f && exportFramerate < 50f)
            {
                bakeFramerateRatio = 60f / exportFramerate;
                adaptDt = dt / bakeFramerateRatio;
            }

            //elasticDt = dt;

            //if (S.Export_AdaptBakeFramerate > 0f) // Converting delta to be 60fps accurate for elasticness
            //{
            //    float frameR = TargetClip.frameRate; // 30?
            //    if (frameR < 10f) frameR = 10f; // clamp to 10
            //    frameR = frameR / 60f;
            //    //frameR = 1 / frameR; // 
            //    frameR = dt * frameR;
            //    if (frameR < 0.0001f) frameR = 0.0001f; else if (frameR > 0.05f) frameR = 0.05f;

            //    elasticDt = Mathf.LerpUnclamped(dt, frameR, S.Export_AdaptBakeFramerate);
            //}

        }

        static ModelImporterClipAnimation FindClipImportSettings( ModelImporterClipAnimation[] clips, string clipName )
        {
            if( clips == null ) return null;
            for( int i = 0; i < clips.Length; i++ ) if( string.Equals( clips[i].name, clipName, StringComparison.OrdinalIgnoreCase ) ) return clips[i];
            return null;
        }

        string GetClipReportLog(AnimationClip clip)
        {
            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
            string log = clip.name + "-Report (" + bindings.Length + "):\n\n";
            log += "frameRate: " + clip.frameRate + "\n";
            log += "apparentSpeed: " + clip.apparentSpeed + "\n";
            log += "averageAngularSpeed: " + clip.averageAngularSpeed + "\n";
            log += "averageDuration: " + clip.averageDuration + "\n";
            log += "humanMotion: " + clip.humanMotion + "\n";
            log += "isHumanMotion: " + clip.isHumanMotion + "\n";
            log += "isLooping: " + clip.isLooping + "\n";
            log += "legacy: " + clip.legacy + "\n";
            log += "length: " + clip.length + "\n";
            log += "wrapMode: " + clip.wrapMode + "\n";
            log += "genericRoot: " + clip.hasGenericRootTransform + "\n";
            log += "rootCurves: " + clip.hasRootCurves + "\n\n";

            foreach (var binding in bindings)
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
                log += (binding.path + "/" + binding.propertyName + ", Keys: " + curve.keys.Length + " \n");
            }

            return log;
        }



    }
}
