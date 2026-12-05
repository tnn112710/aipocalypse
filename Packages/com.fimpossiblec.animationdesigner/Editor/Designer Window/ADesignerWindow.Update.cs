using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {
        bool playPreview = false;
        float playbackSpeed = 1f;

        public bool KeyframeMode { get; private set; }
        public float KeyframeInterval { get; private set; }
        public int CurrentKeyframeIndex => KeyframeInterval > 0f ? Mathf.RoundToInt(animationElapsed / KeyframeInterval) : 0;
        public float CurrentKeyframeTime => CurrentKeyframeIndex * KeyframeInterval;

        double keyframeTimeAccumulator;

        public float NormalizedKeyframeInterval => _play_mod_Length > 0f ? KeyframeInterval / _play_mod_Length : 0f;
        public int LastKeyframeIndex => NormalizedKeyframeInterval > 0f ? Mathf.FloorToInt(1f / NormalizedKeyframeInterval + 0.00001f) : 0;

        /// <summary> Use the output timeline for IK keys, independent of source sampling speed and direction </summary>
        internal float GetIKKeyframePosition()
        {
            if (KeyframeInterval <= 0f) return 0f;

            float frame = animationElapsed / KeyframeInterval;
            if (!isBaking) return frame;

            int totalFrames = Mathf.Max(1, Mathf.CeilToInt(_play_mod_Length_PlusJustMul * exportFramerate));
            int trimStart = Mathf.RoundToInt(_play_mod_clipStartTrim * totalFrames);
            trimStart = Mathf.Clamp(trimStart, 0, Mathf.Max(0, totalFrames - 1));

            float trimSeconds = _play_mod_Length_PlusJustMul * ((float)trimStart / totalFrames);

            return (animationElapsed - trimSeconds) / KeyframeInterval;
        }

        public void RefreshKeyframeTiming()
        {
            if (!TargetClip) return;

            RefreshClipLengthModValues();
            RefreshKeyframeInterval();
        }

        internal bool PreviewingTimelineOutput { get; private set; }

        /// <summary> Evaluate the selected frame synchronously for a module capturing the pose </summary>
        internal void SampleKeyframeForCapture(bool processed)
        {
            bool handled = false;
            SampleExternalKeyframeForCapture(processed, ref handled);

            if (!handled) PreviewKeyframe(CurrentKeyframeIndex);
        }

        partial void SampleExternalKeyframeForCapture(bool processed, ref bool handled);

        public void PreviewKeyframe(int frame) => SeekKeyframe(frame, false);

        /// <summary> Sample a timeline gesture directly without replaying linked animators from the start of the clip </summary>
        internal void ScrubKeyframe(int frame, bool skipUnchangedFrame = false) => SeekKeyframe(frame, true, skipUnchangedFrame);

        void SeekKeyframe(int frame, bool scrub, bool skipUnchangedFrame = false)
        {
            if (IsPreviewSamplingPaused) return;
            if (!TargetClip) return;

            RefreshKeyframeTiming();
            float time = Mathf.Clamp(frame, 0, LastKeyframeIndex) * KeyframeInterval;

            ObservePreviewSeek(time);

            bool externalSeek = false;
            SeekExternalSession(time, scrub, ref externalSeek);
            if (externalSeek) return;

            var transport = Transport;
            if (transport != this)
            {
                if (SecondaryBinding == null) return;

                time = GetPrimaryPreviewTime(time);
            }

            if (!scrub)
            {
                transport.PreviewTransportKeyframe(time);
                return;
            }

            if (skipUnchangedFrame && !transport.playPreview && transport.animationElapsed == time) return;

            transport.playPreview = false;
            transport.keyframeTimeAccumulator = 0d;
            transport.SetManualPreviewTime(time);
            transport.SampleManualPreviewTime();
        }

        void PreviewTransportKeyframe(float time)
        {
            ManualPreviewTimePending = false;

            foreach (var secondary in SecondaryWindows)
            {
                if (secondary) secondary.pendingSecondarySeek = ESecondarySeek.Rebuild;
            }

            playPreview = false;
            keyframeTimeAccumulator = 0d;
            animationElapsed = time;

            if (HasLinkedSessions) RebuildSessionPreview(animationElapsed);
            else SimulateKeyframePreview(0f);

            UpdateLinkedSessions();
            Repaint();
            SceneView.RepaintAll();
        }

        /// <summary> Stretch the authoring frame interval with the clip duration while preserving stored frame indices </summary>
        void RefreshKeyframeInterval()
        {
            float framerate = _anim_MainSet != null && _anim_MainSet.ExportFramerate > 0 ? _anim_MainSet.ExportFramerate : TargetClip.frameRate;
            float gridMultiplier = _anim_MainSet != null ? _anim_MainSet.KeyframeGridMultiplier : 1f;
            int keys = Mathf.Max(1, Mathf.CeilToInt(TargetClip.length * gridMultiplier * framerate));

            KeyframeInterval = _play_mod_Length_PlusJustMul / keys;
        }

        public float SnapToKeyframe(float time)
        {
            if (KeyframeInterval <= 0f) return time;

            int lastKey = Mathf.Max(0, Mathf.FloorToInt(_play_mod_Length / KeyframeInterval + 0.00001f));
            int key = Mathf.Clamp(Mathf.RoundToInt(time / KeyframeInterval), 0, lastKey);

            return key * KeyframeInterval;
        }

        void SetKeyframeMode(bool enabled)
        {
            KeyframeMode = enabled;
            keyframeTimeAccumulator = 0d;
            lastUpdateTime = EditorApplication.timeSinceStartup;

            RefreshClipLengthModValues();
            RefreshKeyframeInterval();
            if (enabled) animationElapsed = SnapToKeyframe(animationElapsed);
        }

        /// <summary> Accumulate wall time and simulate every complete export keyframe step </summary>
        void UpdateKeyframePlayback()
        {
            RefreshKeyframeInterval();

            // A paused seek from a secondary curve can fall between primary keys
            if (playPreview || !HasLinkedSessions) animationElapsed = SnapToKeyframe(animationElapsed);

            if (!playPreview || KeyframeInterval <= 0f)
            {
                keyframeTimeAccumulator = 0d;
                SimulateKeyframePreview(0f);
                return;
            }

            keyframeTimeAccumulator += dt * playbackSpeed;

            while (keyframeTimeAccumulator >= KeyframeInterval)
            {
                keyframeTimeAccumulator -= KeyframeInterval;
                AdvanceKeyframePreview();
            }
        }

        void AdvanceKeyframePreview()
        {
            animationElapsed = (CurrentKeyframeIndex + 1) * KeyframeInterval;

            if (animationElapsed > _play_mod_Length + 0.00001f)
            {
                animationElapsed = 0f;
                triggerLoopRestoreForNonLooped = true;
            }

            SimulateKeyframePreview(KeyframeInterval);
            UpdateLinkedSessions();
        }

        void SimulateKeyframePreview(float step)
        {
            dt = step;
            adaptDt = step;
            deltaTime = step;

            CheckComponentsInitialization(false);
            SampleCurrentAnimation();

            // Sampling a non-looping clip can temporarily change the simulation delta
            dt = step;
            deltaTime = step;
            if (!updateDesigner) return;

            UpdateSimulationAfterAnimators(null);
            LateUpdateSimulation();
        }

        float animationElapsed = 0f;
        float animationProgress = 0f;
        public float LastAnimationProgress { get { return animationProgress; } }

        float animationProgressForEval = 0f;
        float timeElapsed = 0f;
        float timeSin = 0f;
        float timeSin01 = 0f;
        float timePerlin = 0f;

        GameObject _latest_SceneObj = null;
        int _latest_SceneObjRepaintFor = -1;

        private float _play_sett_startTime = 0f;
        private float _play_sett_stopTime = 0f;

        /// <summary> Is it a dream? Or Unity seriously made it so unnceccesary overcomplicated???? </summary>
        private float _play_humanoidPreviewCorrection = 0f;
        private float _play_humanoidPreviewCorrectionMul = 1f;

        private float _play_mod_clipOrigLen = 1f;
        private float _play_mod_clipLenMul = 1f;
        private float _play_mod_clipStartTrim = 0f;
        private float _play_mod_trimmedStart = 0f;
        //private float _play_mod_trimmedEnd = 0f;
        private float _play_mod_clipEndTrim = 0f;
        private float _play_mod_dtMod = 1f;

        /// <summary> Clip length in seconds after export modifications (with trimming) </summary>
        private float _play_mod_Length = 1f;
        /// <summary> Clip length in seconds trimmed, without duration multiplier </summary>
        private float _play_mod_TrimmedLength = 1f;
        /// <summary> Clip length in seconds after export modifications </summary>
        private float _play_mod_Length_PlusJustMul = 1f;
        public float GetClipLengthModified()
        {
            if (!TargetClip) return 1f;

            _play_mod_clipLenMul = GetClipDurationMul();
            _play_mod_clipStartTrim = GetClipLeftTrim();
            _play_mod_clipEndTrim = GetClipRightTrim(false);

            float minimumRange = Mathf.Min(1f, 1f / Mathf.Max(1f, _play_mod_clipOrigLen * TargetClip.frameRate));
            _play_mod_clipStartTrim = Mathf.Clamp(_play_mod_clipStartTrim, 0f, 1f - minimumRange);
            _play_mod_clipEndTrim = Mathf.Clamp(_play_mod_clipEndTrim, 0f, 1f - minimumRange - _play_mod_clipStartTrim);

            _play_mod_TrimmedLength = _play_mod_clipOrigLen * (1f - _play_mod_clipStartTrim - _play_mod_clipEndTrim);

            return _play_mod_TrimmedLength * _play_mod_clipLenMul;
        }

        protected void Update()
        {
            SyncUtilityPropPreview();

            if (IsSecondarySession) return;

            bool externalSession = false;
            UpdateExternalSession(ref externalSession);
            if (externalSession) return;

            ValidateSimpleSecondaryPreview();
            RestoreLinkedSessions();
            if (!wasSceneRepaint) Repaint();
            wasSceneRepaint = false;

            if (_switchingReferences) return;
            if (_serializationChanges) return;


            #region Forcing window repaint when switching scene selections

            if (_latest_SceneObj != Selection.activeGameObject)
            {
                _latest_SceneObj = Selection.activeGameObject;
                _latest_SceneObjRepaintFor = 10;
            }

            if (_latest_SceneObjRepaintFor > 0)
            {
                _latest_SceneObjRepaintFor -= 1;
                if (!_serializationChanges) Repaint();
            }

            #endregion


            #region Return Conditions + TPoseRestore

            if (!S) return;
            if (!IsReady) return;
            if (!S.SkelRootBone) return;
            if (!S.ReferencePelvis) return;
            if (!TargetClip)
            {
                if (!restoredTPose)
                {
                    S.RestoreTPose();
                    restoredTPose = true;
                }

                return;
            }

            if (isBaking) return;

            restoredTPose = false;

            #endregion


            _dtForcingUpdate = true;


            UpdateEditorDeltaTime();


            UtilsUpdate();


            timeElapsed += dt;
            timeSin = Mathf.Sin(timeElapsed * 4f);
            timeSin01 = (timeSin + 1f) * 0.5f;
            timePerlin = Mathf.PerlinNoise(timeElapsed * 5f, 1000f + timeElapsed * 6f);


            if (IsPreviewSamplingPaused) return;

            RefreshClipLengthModValues();

            if (KeyframeMode)
            {
                UpdateKeyframePlayback();
                SectionsUpdateLoop();
                if (!playPreview) UpdateLinkedSessions();
                return;
            }

            if (TargetClip)
            {
                if (animationElapsed > _play_mod_Length * 2f)
                {
                    animationElapsed = 0f;
                    triggerLoopRestoreForNonLooped = true;
                }
            }

            if (playPreview)
            {
                animationElapsed += dt * playbackSpeed;

                if (animationElapsed >= _play_mod_Length)
                {
                    animationElapsed -= _play_mod_Length;
                    triggerLoopRestoreForNonLooped = true;
                }
            }

            CheckComponentsInitialization(false);
            SampleCurrentAnimation();

            if (updateDesigner)
            {
                UpdateSimulationAfterAnimators(null);
                LateUpdateSimulation();
            }

            SectionsUpdateLoop();
            UpdateLinkedSessions();

        }


        void SectionsUpdateLoop()
        {
            switch (Category)
            {
                case ECategory.Setup: _Update_SetupCategory(); break;
                case ECategory.IK: _Update_IKCategory(); break;
                case ECategory.Modifiers: _Update_ModsCategory(); break;
                case ECategory.Elasticity: _Update_ElasticnessCategory(); break;
                case ECategory.Morphing: _Gizmos_MorphingCategory(); break;
                case ECategory.Custom: _Update_ModulesCategory(); break;
            }
        }


        //public float SetTimeByProgress(float animProgress)
        //{

        //}

        //public float SetAnimationTimeBySeconds(float animSeconds)
        //{

        //}


        #region Clip export mods

        public float GetCurrentAnimationProgress()
        {
            return 0f;
        }


        public float GetClipDurationMul()
        {
            if (S == null) return 1f;
            if (TargetClip == null) return 1f;
            if (_anim_MainSet == null) { _anim_MainSet = S.GetSetupForClip(S.MainSetupsForClips, TargetClip, SelectedSetupHash); return 1f; }
            if (float.IsNaN(_anim_MainSet.ClipDurationMultiplier) || float.IsInfinity(_anim_MainSet.ClipDurationMultiplier)) return 1f;
            if (_anim_MainSet.ClipDurationMultiplier <= 0f) return 1f;
            if (_anim_MainSet.ClipDurationMultiplier > 100f) return 1f;
            return _anim_MainSet.ClipDurationMultiplier;
        }

        public float GetClipLeftTrim()
        {
            if (S == null) return 0f;
            if (TargetClip == null) return 0f;
            if (_anim_MainSet == null) { _anim_MainSet = S.GetSetupForClip(S.MainSetupsForClips, TargetClip, SelectedSetupHash); return 0f; }
            if (_anim_MainSet.ClipTrimFirstFrames < 0f) return 0f;
            if (_anim_MainSet.ClipTrimFirstFrames > 1f) return 0f;
            return _anim_MainSet.ClipTrimFirstFrames;
        }

        public float GetClipRightTrim(bool oneMinus)
        {
            float defa = oneMinus ? 1f : 0f;
            if (S == null) return defa;
            if (TargetClip == null) return defa;
            if (_anim_MainSet == null) { _anim_MainSet = S.GetSetupForClip(S.MainSetupsForClips, TargetClip, SelectedSetupHash); return defa; }
            if (_anim_MainSet.ClipTrimLastFrames < 0f) return defa;
            if (_anim_MainSet.ClipTrimLastFrames > 1f) return defa;
            if (oneMinus) return 1f - _anim_MainSet.ClipTrimLastFrames; else return _anim_MainSet.ClipTrimLastFrames;
        }

        public void RefreshClipLengthModValues()
        {
            if (TargetClip) _play_mod_clipOrigLen = TargetClip.length;

            _play_sett_startTime = 0f;
            _play_sett_stopTime = 0f;
            _play_humanoidPreviewCorrection = 0f;
            _play_humanoidPreviewCorrectionMul = 1f;

            bool skipAnimRange = currentClipSettings == null;
            if (Anim_MainSet != null && Anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Playable) skipAnimRange = true;

            bool isHumanoidIKSetup = false;
            if (currentMecanim != null) if (currentMecanim.isHuman) if (Anim_MainSet != null)
                        if (Anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Mecanim)
                        {
                            skipAnimRange = true;
                            isHumanoidIKSetup = true;
                        }

            if (skipAnimRange == false)
            {
                bool change = false;
                if (currentClipSettings.startTime != 0f)
                {
                    change = true;
                    _play_sett_startTime = currentClipSettings.startTime;
                }

                if (currentClipSettings.stopTime != TargetClip.length)
                {
                    change = true;
                    _play_sett_stopTime = currentClipSettings.stopTime;
                }

                if (change)
                {
                    _play_mod_clipOrigLen = _play_sett_stopTime - _play_sett_startTime;
                }
            }

            if (isHumanoidIKSetup && currentClipSettings != null)
            {
                _play_mod_clipOrigLen = currentClipSettings.stopTime - currentClipSettings.startTime;
                _play_humanoidPreviewCorrection = currentClipSettings.startTime;
                _play_humanoidPreviewCorrectionMul = TargetClip.length / _play_mod_clipOrigLen;
            }

            _play_mod_clipLenMul = GetClipDurationMul();
            _play_mod_clipStartTrim = GetClipLeftTrim();
            _play_mod_clipEndTrim = GetClipRightTrim(false);
            _play_mod_Length = GetClipLengthModified();
            _play_mod_Length_PlusJustMul = _play_mod_clipOrigLen * _play_mod_clipLenMul;
            _play_mod_trimmedStart = _play_mod_clipOrigLen * _play_mod_clipStartTrim;
            _play_mod_dtMod = 1f / _play_mod_clipLenMul;
        }

        #endregion


        /// <summary> Checking if humanoid clip on humanoid rig etc. </summary>
        bool ClipIsValid
        {
            get
            {
                if (latestAnimator.IsHuman())
                {
                    if (TargetClip.isHumanMotion == false) return false;
                }
                else
                {
                    if (TargetClip.isHumanMotion) return false;
                }

                return true;
            }
        }

        internal float MainSampleProgress { get; private set; }
        float clipTimeFlowProgress;

        /// <summary> Use the actual source sampling time for Clip Time Flow, which differs from trimmed playback progress </summary>
        internal float GetCurvePlaybackProgress(AnimationCurve curve)
        {
            if (_anim_MainSet != null && ReferenceEquals(curve, _anim_MainSet.ClipEvaluateTimeCurve)) return clipTimeFlowProgress;

            return animationProgress;
        }

        /// <summary> Convert a source-time movement on Clip Time Flow back to the trimmed output timeline before seeking </summary>
        internal void PreviewCurvePlaybackProgress(AnimationCurve curve, float progress)
        {
            if (float.IsNaN(progress) || float.IsInfinity(progress)) return;

            if (_anim_MainSet != null && ReferenceEquals(curve, _anim_MainSet.ClipEvaluateTimeCurve))
            {
                RefreshClipLengthModValues();

                if (_play_mod_Length <= 0f) return;

                float cycles = 1f + Mathf.Max(0, _anim_MainSet.AdditionalAnimationCycles);
                float sourceDelta = progress - clipTimeFlowProgress;
                if (_anim_MainSet.ClipTimeReverse) sourceDelta = -sourceDelta;

                float elapsed = animationElapsed + sourceDelta * _play_mod_clipOrigLen * _play_mod_clipLenMul / cycles;
                progress = elapsed / _play_mod_Length;
            }

            PreviewAnimationProgress(Mathf.Clamp01(progress));
        }

        public bool latestAutoElapse = false;
        private bool triggerLoopRestoreForNonLooped = false;
        public bool IsCalmingPreview = false;

        public void SampleCurrentAnimation(bool autoElapse = true)
        {
            if (!isBaking && IsPreviewSamplingPaused) return;

            // Not sampling if humanoid playing generic animation and vice versa
            if (ClipIsValid == false) return;
            latestAutoElapse = autoElapse;

            RestoreStillPointBalance();
            for (int i = Limbs.Count - 1; i >= 0; i--) Limbs[i].IKCCDProcessor?.RestoreAnimationPose();

            PreCalibrateLimbs();

            float sampleTime = GetMainClipAnimationSampleTime(autoElapse);

            bool resetHipsAfterSampling = false;

            #region Reset on no-looped clip

            if (triggerLoopRestoreForNonLooped)
            {
                triggerLoopRestoreForNonLooped = false;

                if (!isBaking)
                {
                    if( _anim_MainSet != null )
                        if( _anim_MainSet.settingsForClip != null )
                        {
                            if( _anim_MainSet.Export_LoopClip != ADClipSettings_Main.ELoopClipDetection.ForceLoop )
                                if( _anim_MainSet.Export_LoopClip == ADClipSettings_Main.ELoopClipDetection.NoLoop || _anim_MainSet.settingsForClip.isLooping == false )
                                {
                                    animationElapsed = 0f;
                                    animationProgressForEval = 0f;
                                    animationProgress = 0f;
                                    sampleTime = GetMainClipAnimationSampleTime(autoElapse);
                                    dt = 0.25f; deltaTime = dt;
                                    IsCalmingPreview = true;

                                    for( int i = 0; i < 32; i++ ) // CalmModel down model by simulating 0 frame for few seconds in the single tick
                                    {
                                        UpdateSimulationAfterAnimators( null );
                                        LateUpdateSimulation();
                                    }

                                    IsCalmingPreview = false;
                                    resetHipsAfterSampling = true;
                                }

                        }
                }
            }

            #endregion

            float clipTime = sampleTime;
            float animationProgressClipTime = animationElapsed;
            if (updateDesigner)
                if (Ar != null) UpdateSimulationOnSampling(Ar.rootBake, ref clipTime, ref animationProgressClipTime);

            clipTimeFlowProgress = _play_mod_clipOrigLen > 0f ? clipTime / _play_mod_clipOrigLen : 0f;
            float evlaluatedTime = clipTime;

            if ((updateDesigner || isBaking) && _anim_MainSet.ClipEvaluateTimeCurve != null)
                if (_anim_MainSet.ClipEvaluateTimeCurve.length > 1)
                {
                    bool isDefault = _anim_MainSet.IsUsingDefaultTimeEvaluation();

                    if (!isDefault)
                    {
                        if (_play_mod_Length != 0f)
                            evlaluatedTime = _anim_MainSet.ClipEvaluateTimeCurve.Evaluate
                                (clipTimeFlowProgress) * _play_mod_clipOrigLen;
                    }
                }

            MainSampleProgress = _play_mod_clipOrigLen > 0f ? (evlaluatedTime - _play_sett_startTime) / _play_mod_clipOrigLen : 0f;

            S.CalibratePelvisBeforeAnimationSampling();
            SampleAnimationClip(TargetClip, evlaluatedTime, _play_humanoidPreviewCorrection, _play_humanoidPreviewCorrectionMul);

            // Reset springs from the newly sampled start pose, not the previous end pose
            if (resetHipsAfterSampling) _anim_MainSet.ResetState(S);
            NotifyModulesAfterAnimationSampling();
            //TargetClip.SampleAnimation(latestAnimator.gameObject, evlaluatedTime + _play_humanoidPreviewCorrection);
            //UpdateHumanoidIKPreview(TargetClip, evlaluatedTime * _play_humanoidPreviewCorrectionMul);

            #region Secondary Animator Play

            //if (isBaking == false)
            {
                if (latestSecondaryAnimator != null && !IsAnimatorOwnedBySecondary(latestSecondaryAnimator))
                    if (latestSecondaryAnimatorClip != null)
                    {
                        if (latestSecondaryAnimatorClip.length != 0f && TargetClip.length != 0f)
                        {
                            ValidateSimpleSecondaryPreview();
                            PrepareSimpleSecondaryPose();

                            float secondaryAnimTime = animationProgress * latestSecondaryAnimatorClip.length;

                            if( latestSecondaryAnimatorMecanim == null || latestSecondaryAnimatorMecanim.transform != latestSecondaryAnimator )
                                latestSecondaryAnimatorMecanim = latestSecondaryAnimator.gameObject.GetComponent<Animator>();

                            bool previousSecondaryFireEvents = latestSecondaryAnimatorMecanim != null && latestSecondaryAnimatorMecanim.fireEvents;
                            if( latestSecondaryAnimatorMecanim != null ) latestSecondaryAnimatorMecanim.fireEvents = false;

                            try
                            {
                                if( latestSecondaryAnimatorMecanim && _anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Playable )
                                {
                                    UpdatePlayableAnimationPreview( ref playableSecondaryAnimatorPreview, latestSecondaryAnimatorMecanim, latestSecondaryAnimatorClip, secondaryAnimTime );
                                }
                                else
                                {
                                    latestSecondaryAnimatorClip.SampleAnimation( latestSecondaryAnimator.gameObject, secondaryAnimTime );
                                }
                            }
                            finally
                            {
                                if( latestSecondaryAnimatorMecanim != null ) latestSecondaryAnimatorMecanim.fireEvents = previousSecondaryFireEvents;
                            }

                            if( moveSecondaryAnimator )
                            {
                                Quaternion secAnimRotation = Quaternion.Euler( seconadaryAnimatorRotation );

                                Animator secAnim = latestSecondaryAnimator.gameObject.GetComponent<Animator>();

                                if( secAnim && secAnim.applyRootMotion && latestSecondaryAnimatorClip.hasMotionCurves ) // For root motion additive
                                {
                                    latestSecondaryAnimator.transform.position = seconadaryAnimatorPosition + secAnimRotation * latestSecondaryAnimator.position;
                                    latestSecondaryAnimator.transform.rotation *= secAnimRotation;
                                }
                                else
                                {
                                    latestSecondaryAnimator.transform.position = seconadaryAnimatorPosition;
                                    latestSecondaryAnimator.transform.rotation = secAnimRotation;
                                }
                            }
                        }
                    }
            }

            #endregion


            animationProgress = GetAnimationProgressFromSampleTime(autoElapse, null);
            animationProgressForEval = GetAnimationProgressFromSampleTime(false, animationProgressClipTime);
            //animationProgressForEval = animationProgress;
        }


        void PlayableResetInitialPosition()
        {
            if (!isBaking && !exportingPreviewOrigin)
            {
                RefreshPreviewOrigin();

                if (previewOriginTarget == latestAnimator && latestAnimator)
                {
                    latestAnimator.localPosition = previewOriginPosition;
                    latestAnimator.localRotation = previewOriginRotation;
                    RememberPreviewOutput();
                }

                return;
            }

            if (TrySampleEmptyClipPose(TargetClip)) return;

            if (_anim_MainSet.AnimationSamplingMode == ADClipSettings_Main.EAnimationSamplingMode.Playable) // As for now it is more comfortable to reset local position for playable
                    if (_anim_MainSet.settingsForClip != null)
                        if (currentMecanim && currentMecanim.applyRootMotion)
                        {
                            float resetTime = isBaking ? 0f : GetMainClipAnimationSampleTime(true);

                            UpdatePlayableAnimationPreview(ref playablePreview, currentMecanim, _anim_MainSet.settingsForClip, resetTime);
                            currentMecanim.transform.localPosition = Vector3.zero;
                        }
        }

        internal float EnsureMorphClipTime(float morphClipTime, AnimationClip clip, ADClipSettings_Morphing.MorphingSet morphSet)
        {
            if (updateDesigner)
                if (Ar != null) UpdateSimulationOnSamplingMorph(Ar.rootBake, clip, morphSet, ref morphClipTime);
            return morphClipTime;
        }

        public float GetMainClipAnimationSampleTime(bool? autoElapse)
        {
            if (_anim_MainSet == null) return 0f;
            if (!TargetClip) return 0f;
            if (_play_mod_clipOrigLen <= 0f) return _play_sett_startTime;
            if (_play_mod_clipLenMul <= 0f) return _play_sett_startTime;

            if (autoElapse == null) autoElapse = latestAutoElapse;

            float cyclesMul = 1f;
            if (_anim_MainSet.AdditionalAnimationCycles > 0) cyclesMul = 1f + (float)_anim_MainSet.AdditionalAnimationCycles;

            float elapsed = animationElapsed;

            if (_anim_MainSet != null)
            {
                if (TargetClip.length > 0f)
                    if (_anim_MainSet.Export_ClipTimeOffset > 0.001f)
                        elapsed += _anim_MainSet.Export_ClipTimeOffset * _play_mod_Length;
            }

            float sampleTime = elapsed / _play_mod_clipLenMul;

            if (autoElapse.Value == true) sampleTime = (_play_mod_trimmedStart * _play_mod_clipLenMul + elapsed) / _play_mod_clipLenMul;

            if (cyclesMul > 1f)
            {
                sampleTime *= cyclesMul;
                sampleTime %= _play_mod_clipOrigLen;
            }

            if (_anim_MainSet != null)
            {
                if (_anim_MainSet.Export_ClipTimeOffset > 0.001f)
                {
                    sampleTime %= _play_mod_clipOrigLen;
                }

                float sampleTimeNorm = sampleTime / _play_mod_clipOrigLen;

                if (_anim_MainSet.ClipTimeReverse)
                {
                    sampleTime = (1f - sampleTimeNorm) * _play_mod_clipOrigLen;
                }

                if (_anim_MainSet.ClipSampleTimeCurve != null)
                    if (_anim_MainSet.ClipSampleTimeCurve.length > 0)
                    {
                        sampleTime = Mathf.LerpUnclamped(0f, sampleTime, _anim_MainSet.ClipSampleTimeCurve.EvaluateWithTimeOffset(sampleTimeNorm));
                    }
            }

            sampleTime += _play_sett_startTime;
            return sampleTime;
        }

        public float GetAnimationProgressFromSampleTime(bool? autoElapse, float? sampleTime = null)
        {
            if (autoElapse == null) autoElapse = latestAutoElapse;

            if (sampleTime == null) sampleTime = animationElapsed;

            float animationProgress = this.animationProgress;

            if (_play_mod_Length > 0f)
            {

                if (autoElapse == true) animationProgress = sampleTime.Value / _play_mod_Length;
                else
                {
                    if (isBaking == false)
                        animationProgress = ADLogicMethods.InverseLerpUnclamped(0f, _play_mod_Length_PlusJustMul - (_play_mod_clipEndTrim * _play_mod_Length_PlusJustMul + (_play_mod_clipStartTrim * _play_mod_Length_PlusJustMul)), sampleTime.Value);
                    else
                        animationProgress = ADLogicMethods.InverseLerpUnclamped(_play_mod_clipStartTrim * _play_mod_Length_PlusJustMul, _play_mod_Length_PlusJustMul - (_play_mod_clipEndTrim * _play_mod_Length_PlusJustMul), sampleTime.Value);
                    //UnityEngine.Debug.Log("progr = " + sampleTime.Value + "  clipStartTrim = " + _play_mod_clipStartTrim + "|" + (_play_mod_clipStartTrim * _play_mod_Length_PlusJustMul) + "   endTrim =  " + _play_mod_clipEndTrim + "|" + (_play_mod_Length_PlusJustMul - (_play_mod_clipEndTrim * _play_mod_Length_PlusJustMul)) + "   lengJustMul: " + _play_mod_Length_PlusJustMul + "  =>  " + animationProgress);
                }
                //if (!autoElapse)
                //{
                //    UnityEngine.Debug.Log("elapsed  = " + sampleTime + "   " + animationElapsed);
                //    UnityEngine.Debug.Log("trim < " + (_play_mod_clipStartTrim * _play_mod_Length_PlusJustMul) + "  " + (_play_mod_Length_PlusJustMul - (_play_mod_clipEndTrim * _play_mod_Length_PlusJustMul)) + " > = " + (animationElapsed));
                //}
            }

            if (System.Single.IsNaN(animationProgress)) animationProgress = 0f;

            return animationProgress;
        }

        void PreCalibrateLimbs()
        {
            for (int i = 0; i < Limbs.Count; i++) Limbs[i].ComponentBlendingPreLateUpdateCalibrate(_anim_morphSet);
        }

        void StartBake(AnimationClip originalClip, AnimationDesignerSave save, ADArmatureSetup armature)
        {
            armature.Bake_Prepare(latestAnimator, originalClip, save, _anim_MainSet);
        }


        void BakingLoop(ref AnimationClip clip, int i, int keys, int startKey, int endKey, ADArmatureSetup armature)
        {
            if (bakeFramerateRatio <= 1.05f || i == startKey || i == endKey) // No need for oversimulating
            {
                animationElapsed = (((float)(i) / (float)(keys)) * _play_mod_Length_PlusJustMul);
                if (System.Single.IsNaN(animationElapsed)) animationElapsed = 0f;
                deltaTime = dt;

                SampleCurrentAnimation(false);
                //if (AnimationDesignerWindow.isBaking) if (animationProgress > 0.7f) UnityEngine.Debug.Log("pr = " + animationProgress);
                UpdateSimulationAfterAnimators(armature.rootBake);

                LateUpdateSimulation();

                armature.Bake_CaptureFramePose(animationElapsed);
                if (_anim_MainSet.TurnOnModules && _anim_cModuleSet != null) _anim_cModuleSet.OnExportFrameCaptured(animationElapsed);
            }
            else // Oversimulating for 60fps density
            {
                float overSimulates = Mathf.Ceil(bakeFramerateRatio); // Density of additional frames if required

                for (int o = 0; o < overSimulates; o++)
                {
                    deltaTime = dt / overSimulates;
                    float overSimProgr = (float)o / overSimulates;

                    animationElapsed = (((float)((float)(i) + overSimProgr) / (float)(keys)) * _play_mod_Length_PlusJustMul);

                    SampleCurrentAnimation(false);
                    UpdateSimulationAfterAnimators(armature.rootBake);
                    LateUpdateSimulation();
                }

                armature.Bake_CaptureFramePose(animationElapsed);
                if (_anim_MainSet.TurnOnModules && _anim_cModuleSet != null) _anim_cModuleSet.OnExportFrameCaptured(animationElapsed);
            }
        }


        void FinishBake(ref AnimationClip clip, AnimationClip originalClip, ADClipSettings_Main main, ADArmatureSetup armature, AnimationDesignerSave save)
        {
            float optimization = save.Export_OptimizeCurves;
            bool keepAllKeys = main.TurnOnModules && _anim_cModuleSet != null && _anim_cModuleSet.RequiresUnoptimizedExport();

            try
            {
                if (keepAllKeys) save.Export_OptimizeCurves = 0f;

                armature.Bake_Complete(ref clip, save, originalClip, main);
            }
            finally
            {
                save.Export_OptimizeCurves = optimization;
            }
        }

        /// <summary> Simulate to calm down model after export </summary>
        void CalmModel()
        {
            try
            {
                dt = 0.2f;
                animationElapsed = 0f;
                deltaTime = dt;

                for (int i = 0; i < 54; i++)
                {
                    BakingPreSimulation();
                }

            }
            catch (System.Exception exc)
            {
                UnityEngine.Debug.Log("[Animation Designer] Something wrong happened during post-simulating (not important stage of baking)");
                UnityEngine.Debug.LogException(exc);
            }
        }


        #region Editor Window Delta Time

        // Delta time for window in editor

        /// <summary> Static delta time computed on clip length and framerate </summary>
        public float dt { get; private set; } = 0.1f;
        /// <summary> Static delta time computed on clip length and framerate but adapted to 60fps </summary>
        protected float adaptDt = 0.1f;

        /// <summary> Delta time which should be used in simulation methods - it's active and changing when oversimulating desnity frames for 60fps </summary>
        protected float deltaTime = 0.1f;

        /// <summary> When clip is 30fps, we simulate bake in 60fps so we need [60f / framerate] (2f) times more simulation steps</summary>
        protected float bakeFramerateRatio = 1f;

        double lastUpdateTime = 0f;
        protected bool _dtWasUpdating = false;
        protected bool _dtForcingUpdate = false;

        protected virtual void UpdateEditorDeltaTime()
        {
            if (_dtForcingUpdate)
            {
                if (!_dtWasUpdating)
                {
                    lastUpdateTime = EditorApplication.timeSinceStartup;
                    _dtWasUpdating = true;
                }
            }
            else
            {
                _dtWasUpdating = false;
            }

            if (_dtWasUpdating)
            {
                if (isBaking == false)
                {
                    dt = (float)(EditorApplication.timeSinceStartup - lastUpdateTime);
                    adaptDt = dt;
                    deltaTime = dt;
                    bakeFramerateRatio = 1f;
                }

                lastUpdateTime = EditorApplication.timeSinceStartup;
            }


            _dtForcingUpdate = false;
        }


        #endregion

    }

}
