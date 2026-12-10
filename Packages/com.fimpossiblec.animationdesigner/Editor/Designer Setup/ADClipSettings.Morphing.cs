using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    [System.Serializable]
    public class ADClipSettings_Morphing : IADSettings
    {
        public AnimationClip settingsForClip;
        public List<MorphingSet> Morphs = new List<MorphingSet>();

        public ADClipSettings_Morphing() { }

        /// <summary> Used for identifying different variants when modifying the same AnimationClip multiple times </summary>
        [SerializeField, HideInInspector] private string setId = "";
        [SerializeField, HideInInspector] private int setIdHash = 0;
        public void AssignID(string name) { setId = name; setIdHash = setId.GetHashCode(); }
        public string SetID { get { return setId; } }
        public int SetIDHash { get { return setIdHash; } }
        public AnimationClip SettingsForClip { get { return settingsForClip; } }

        public static ADClipSettings_Morphing CopyingFrom = null;
        public static ADClipSettings_Morphing CopyingFromRef = null;

        public void OnConstructed(AnimationClip clip, int hash) { settingsForClip = clip; setIdHash = hash; }

        public void RefreshWithSetup(ADClipSettings_Main main)
        {
            for (int i = 0; i < Morphs.Count; i++)
            {
                var morph = Morphs[i];
                morph.Refresh(main);
            }
        }

        public ADClipSettings_Morphing Copy(ADClipSettings_Morphing to, AnimationDesignerSave save, bool noCopy)
        {
            ADClipSettings_Morphing cpy = to;
            if (noCopy == false) cpy = (ADClipSettings_Morphing)MemberwiseClone();

            cpy.Morphs = new List<MorphingSet>();
            for (int i = 0; i < Morphs.Count; i++)
            {
                MorphingSet nSet = new MorphingSet(Morphs[i].Enabled, Morphs[i].MorphName, i, Morphs[i].Blend);
                cpy.Morphs.Add(nSet);
                MorphingSet.PasteValuesTo(Morphs[i], nSet);
            }

            cpy.setId = to.setId;
            cpy.setIdHash = to.setIdHash;

            return cpy;
        }

        internal static void PasteValuesTo(ADClipSettings_Morphing from, ADClipSettings_Morphing to)
        {
            for (int i = 0; i < from.Morphs.Count; i++)
            {
                var cpyMorph = from.Morphs[i];
                to.Morphs.Add(new MorphingSet(cpyMorph.Enabled, cpyMorph.MorphName, to.Morphs.Count, cpyMorph.Blend));
                MorphingSet.PasteValuesTo(from.Morphs[i], to.Morphs[to.Morphs.Count-1]);
            }
        }

#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
        [System.Serializable]
        public class MorphingSet : INameAndIndex
        {

            #region Display and Helper Variables

            public int Index;
            public string MorphName;

            public static MorphingSet CopyingFrom = null;
            public static MorphingSet CopyingFromRef = null;

            public bool Foldown = true;
            [NonSerialized] public bool RemoveMe = false;
            public string GetName { get { return MorphName; } }
            public int GetIndex { get { return Index; } }
            public float GUIAlpha { get { if (Enabled == false) return 0.1f; if (Blend < 0.5f) return 0.2f + Blend; return 1f; } }


            #endregion


            public bool Enabled = false;
            public float Blend = 1f;
            public AnimationCurve BlendEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);

            public AnimationClip MorphWithClip;
            public float TimeStretchMultiplier = 1;
            public float CycleOffset = 0f;
            public float TrimFirstFrames, TrimLastFrames;

            public bool UseClipTimeModify = true;
            public AnimationCurve TimeEvaluation = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            [NonSerialized] public Vector3 MorphRootPosition = Vector3.zero;
            public AnimationCurve RootMotionBlend = AnimationCurve.Linear(0f, 0f, 1f, 0f);

            public enum EOrder
            {
                InheritElasticity,
                OverrideModsAndIK,
                BeforeIK
            }

            public EOrder UpdateOrder = EOrder.InheritElasticity;

            public enum EBlend
            {
                /// <summary> Default override animation blending </summary>
                Normal,
                /// <summary> Additive local coordinates relative to the morph clip's first frame </summary>
                Additive,
                /// <summary> Additive local coords apply basing on lastest frame animation pose reference </summary>
                AdditiveDynamic,
                /// <summary> Additive local coords apply basing on t-pose reference </summary>
                AdditiveStatic
            }

            public EBlend MotionBlend = EBlend.Normal;

            public MorphingSet()
            {
                Enabled = true;
                Index = -1;
                MorphName = "New Morph";
                Blend = 1f;
                MorphRootPosition = Vector3.zero;
            }

            public MorphingSet(bool enabled = false, string id = "", int index = -1, float blend = 1f)
            {
                Enabled = enabled;
                Index = index;
                MorphName = id;
                Blend = blend;
                MorphRootPosition = Vector3.zero;
                //BlendEvaluation = AnimationDesignerWindow.GetExampleCurve(0f, 1f, 0.3f, 1f, 0.3f);
            }

            #region Morphing limb settings

            private Vector3 SampleMorphAnimationAtTime(AnimationDesignerSave save, int id, float morphClipTime)
            {
                if (TrimFirstFrames > 0f || TrimLastFrames > 0f)
                {
                    float length = MorphWithClip.length;
                    float progress = length > 0f ? morphClipTime / length : 0f;
                    morphClipTime = Mathf.Lerp(TrimFirstFrames, 1f - TrimLastFrames, progress) * length;
                }

                return save.EditorOwner.SampleMorphAnimationClip(MorphWithClip, morphClipTime, id, true);
            }

            private void SampleMorphAnimation(AnimationDesignerSave save, int id)
            {
                AnimationDesignerWindow owner = save.EditorOwner;
                float progress = UseClipTimeModify ? owner.MainSampleProgress : owner.GetAnimationProgressFromSampleTime(null, null);
                progress = progress * TimeStretchMultiplier + CycleOffset;

                if (progress < 0f || progress > 1.0001f) progress = Mathf.Repeat(progress, 1f);

                float length = MorphWithClip.length;
                float sampleTime = owner.EnsureMorphClipTime(progress * length, MorphWithClip, this);

                if (length > 0f && TimeEvaluation != null && TimeEvaluation.length > 0)
                    sampleTime = TimeEvaluation.EvaluateWithTimeOffset(sampleTime / length) * length;

                MorphRootPosition = SampleMorphAnimationAtTime(save, id, sampleTime);
            }

            void ValidateData(AnimationDesignerSave save)
            {
                if (MorphingLimbSets == null)
                {
                    MorphingLimbSets = new List<MorphLimbSettings>();
                    RefreshLimbs(save);
                }
            }

            public void CaptureMorph(AnimationDesignerSave save, ADClipSettings_Main main, int id)
            {
                if (MorphWithClip == null) return;

                _latestMain = main;
                ValidateData(save);

                Vector3 additiveReferenceRootPosition = Vector3.zero;
                if (MotionBlend == EBlend.Additive)
                {
                    // Use the first included frame as the additive reference, independent of cycle offset and time remapping
                    additiveReferenceRootPosition = SampleMorphAnimationAtTime(save, id, 0f);

                    for (int l = 0; l < MorphingLimbSets.Count; l++)
                    {
                        MorphLimbSettings morphLimb = MorphingLimbSets[l];
                        if (morphLimb.LimbEnabled == false) continue;

                        if (l == 0)
                            morphLimb.CaptureAdditiveReferenceLimbState(null, save);
                        else
                            morphLimb.CaptureAdditiveReferenceLimbState(save.Limbs[morphLimb.LimbIndex], null);
                    }
                }

                SampleMorphAnimation(save, id);

                if (MotionBlend == EBlend.Additive)
                    MorphRootPosition -= additiveReferenceRootPosition;

                for (int l = 0; l < MorphingLimbSets.Count; l++)
                {
                    MorphLimbSettings morphLimb = MorphingLimbSets[l];
                    if (morphLimb.LimbEnabled == false) continue;

                    if (l == 0)
                        morphLimb.CaptureLimbState(null, save); // pelvis
                    else
                        morphLimb.CaptureLimbState(save.Limbs[morphLimb.LimbIndex], null);
                }
            }


            public void ApplyMorph(float animProgr, AnimationDesignerSave save)
            {
                ApplyMorphPose(animProgr, save);
                ApplyMorphRoot(animProgr, save);
            }

            internal void ApplyMorphPose(float animProgr, AnimationDesignerSave save)
            {
                if (MorphWithClip == null) return;
                if (MorphingLimbSets.Count == 0) return;

                float blendEval = BlendEvaluation.EvaluateWithTimeOffset(animProgr) * Blend;

                // Apply pelvis
                MorphLimbSettings morphLimb = MorphingLimbSets[0];
                if (morphLimb.LimbEnabled)
                {
                    morphLimb.ApplyCapturedLimbState(this, null, blendEval, save);
                }

                for (int l = 1; l < MorphingLimbSets.Count; l++)
                {
                    morphLimb = MorphingLimbSets[l];
                    if (morphLimb.LimbEnabled == false) continue;

                    morphLimb.ApplyCapturedLimbState(this, save.Limbs[morphLimb.LimbIndex], blendEval, save);
                }

            }

            internal void ApplyMorphRoot(float progress, AnimationDesignerSave save)
            {
                if (!MorphWithClip) return;
                if (RootMotionBlend == null || RootMotionBlend.length == 0) return;
                Transform root = save.LatestAnimator;
                if (!root || !root.UsingRootMotion()) return;

                float weight = RootMotionBlend.EvaluateWithTimeOffset(progress) * BlendEvaluation.EvaluateWithTimeOffset(progress) * Blend;
                if (weight == 0f) return;

                if (MotionBlend == EBlend.Normal)
                {
                    Vector3 target = save.EditorOwner.MorphRootOrigin + MorphRootPosition;
                    root.position = Vector3.LerpUnclamped(root.position, target, weight);
                }
                else
                {
                    root.position += MorphRootPosition * weight;
                }

                save.EditorOwner.RememberPreviewOutput();
            }


            [System.Serializable]
            public class MorphLimbSettings
            {
                public bool LimbEnabled = false;
                public float LimbBlend = 1f;

                public float PositionBlend = 1f;
                public float RotationBlend = 1f;

                public int LimbIndex = -1;

                public void Refresh()
                {
                    Captured.Clear();
                    if (AdditiveReferenceCaptured != null) AdditiveReferenceCaptured.Clear();
                }

                public void PasteValuesTo(MorphLimbSettings to)
                {
                    to.LimbEnabled = LimbEnabled;
                    to.LimbBlend = LimbBlend;
                    to.LimbIndex = LimbIndex;

                    to.PositionBlend = PositionBlend;
                    to.RotationBlend = RotationBlend;
                }

                public void CaptureLimbState(ADArmatureLimb limb, AnimationDesignerSave save)
                {
                    CaptureLimbState(limb, save, Captured);
                }

                public void CaptureAdditiveReferenceLimbState(ADArmatureLimb limb, AnimationDesignerSave save)
                {
                    if (AdditiveReferenceCaptured == null) AdditiveReferenceCaptured = new List<MorphCapture>();
                    CaptureLimbState(limb, save, AdditiveReferenceCaptured);
                }

                private void CaptureLimbState(ADArmatureLimb limb, AnimationDesignerSave save, List<MorphCapture> target)
                {
                    target.Clear();

                    if (limb == null) // Pelvis
                    {
                        target.Add(new MorphCapture(save));
                        return;
                    }

                    for (int l = 0; l < limb.Bones.Count; l++)
                    {
                        if (limb.Bones[l] == null) continue;
                        if (limb.Bones[l].T == null) continue;
                        target.Add(new MorphCapture(limb.Bones[l]));
                    }
                }

                public void ApplyCapturedLimbState(MorphingSet set, ADArmatureLimb limb, float parentBlend, AnimationDesignerSave save)
                {
                    if (PositionBlend == 0f) PositionBlend = 1f;
                    if (RotationBlend == 0f) RotationBlend = 1f;

                    if (limb == null)
                    {
                        float blendVal = parentBlend * LimbBlend;

                        if (set.MotionBlend == EBlend.Normal)
                        {
                            save.ReferencePelvis.localPosition = Vector3.LerpUnclamped(save.ReferencePelvis.localPosition, Captured[0].keyLocalPos, blendVal * PositionBlend);
                            save.ReferencePelvis.localRotation = Quaternion.SlerpUnclamped(save.ReferencePelvis.localRotation, Captured[0].keyLocalRot, blendVal * RotationBlend);
                        }
                        else if (set.MotionBlend == EBlend.Additive)
                        {
                            if (AdditiveReferenceCaptured == null || AdditiveReferenceCaptured.Count == 0) return;

                            Vector3 deltaPos = Captured[0].keyLocalPos - AdditiveReferenceCaptured[0].keyLocalPos;
                            save.ReferencePelvis.localPosition += deltaPos * (blendVal * PositionBlend);

                            Quaternion delta = Quaternion.Inverse(AdditiveReferenceCaptured[0].keyLocalRot) * Captured[0].keyLocalRot;
                            Quaternion additive = Quaternion.SlerpUnclamped(Quaternion.identity, delta, blendVal * RotationBlend);
                            save.ReferencePelvis.localRotation = save.ReferencePelvis.localRotation * additive;
                        }
                        else if (set.MotionBlend == EBlend.AdditiveDynamic)
                        {
                            save.ReferencePelvis.localPosition = Vector3.LerpUnclamped(save.ReferencePelvis.localPosition, Captured[0].keyLocalPos, blendVal * PositionBlend);

                            Quaternion delta = Quaternion.Inverse(save.ReferencePelvis.localRotation) * Captured[0].keyLocalRot;
                            Quaternion additive = Quaternion.SlerpUnclamped(Quaternion.identity, delta, blendVal * RotationBlend);
                            save.ReferencePelvis.localRotation = save.ReferencePelvis.localRotation * additive;
                        }
                        else if (set.MotionBlend == EBlend.AdditiveStatic)
                        {
                            Quaternion referenceRot;
                            Vector3 referencePos = save.ReferencePelvis.localPosition;

                            var refPose = save.TPose.GetPoseOf(save.ReferencePelvis.name);
                            if (refPose != null) { referenceRot = refPose.LocalRotation; referencePos = refPose.LocalPosition; }
                            else referenceRot = save.ReferencePelvis.localRotation;

                            save.ReferencePelvis.localPosition = Vector3.LerpUnclamped(save.ReferencePelvis.localPosition, Captured[0].keyLocalPos, blendVal * PositionBlend);

                            Quaternion delta = Quaternion.Inverse(referenceRot) * Captured[0].keyLocalRot;
                            Quaternion additive = Quaternion.SlerpUnclamped(Quaternion.identity, delta, blendVal * RotationBlend);
                            save.ReferencePelvis.localRotation = save.ReferencePelvis.localRotation * additive;
                        }

                        return;
                    }

                    if (Captured.Count != limb.Bones.Count)
                    {
                    }
                    else
                    {
                        if (set.MotionBlend == EBlend.Normal)
                        {
                            for (int l = 0; l < Captured.Count; l++)
                            {
                                var key = Captured[l];
                                var bone = limb.Bones[l];
                                float blendVal = parentBlend * LimbBlend * limb.AnimationBlend;
                                bone.T.localPosition = Vector3.LerpUnclamped(bone.T.localPosition, key.keyLocalPos, blendVal * PositionBlend);
                                bone.T.localRotation = Quaternion.SlerpUnclamped(bone.T.localRotation, key.keyLocalRot, blendVal * RotationBlend);
                            }
                        }
                        else if (set.MotionBlend == EBlend.Additive)
                        {
                            if (AdditiveReferenceCaptured == null || AdditiveReferenceCaptured.Count != Captured.Count) return;

                            for (int l = 0; l < Captured.Count; l++)
                            {
                                var key = Captured[l];
                                var referenceKey = AdditiveReferenceCaptured[l];
                                var bone = limb.Bones[l];
                                float blendVal = parentBlend * LimbBlend * limb.AnimationBlend;

                                Vector3 deltaPos = key.keyLocalPos - referenceKey.keyLocalPos;
                                bone.T.localPosition += deltaPos * (blendVal * PositionBlend);

                                Quaternion delta = Quaternion.Inverse(referenceKey.keyLocalRot) * key.keyLocalRot;
                                Quaternion additive = Quaternion.SlerpUnclamped(Quaternion.identity, delta, blendVal * RotationBlend);
                                bone.T.localRotation = bone.T.localRotation * additive;
                            }
                        }
                        else if (set.MotionBlend == EBlend.AdditiveDynamic)
                        {
                            for (int l = 0; l < Captured.Count; l++)
                            {
                                var key = Captured[l];
                                var bone = limb.Bones[l];
                                float blendVal = parentBlend * LimbBlend * limb.AnimationBlend;

                                bone.T.localPosition = Vector3.LerpUnclamped( bone.T.localPosition, key.keyLocalPos, blendVal * PositionBlend );

                                Quaternion delta = key.keyLocalRot * Quaternion.Inverse(bone.T.localRotation);
                                Quaternion additive = Quaternion.SlerpUnclamped(Quaternion.identity, delta, blendVal * RotationBlend);
                                bone.T.localRotation = bone.T.localRotation * additive;
                            }
                        }
                        else if (set.MotionBlend == EBlend.AdditiveStatic)
                        {
                            for (int l = 0; l < Captured.Count; l++)
                            {
                                var key = Captured[l];
                                var bone = limb.Bones[l];
                                float blendVal = parentBlend * LimbBlend * limb.AnimationBlend;

                                bone.T.localPosition = Vector3.LerpUnclamped(bone.T.localPosition, key.keyLocalPos, blendVal * PositionBlend);

                                Quaternion delta;
                                if (set.MotionBlend == EBlend.Additive) delta = Quaternion.Inverse(bone.InitLocalRot) * key.keyLocalRot;
                                else delta = key.keyLocalRot * Quaternion.Inverse(bone.T.localRotation);
                                Quaternion additive = Quaternion.SlerpUnclamped(Quaternion.identity, delta, blendVal * RotationBlend);
                                bone.T.localRotation = bone.T.localRotation * additive;
                            }
                        }
                    }
                }

                public struct MorphCapture
                {
                    public Vector3 keyLocalPos;
                    public Quaternion keyLocalRot;

                    public MorphCapture(AnimationDesignerSave save) : this()
                    {
                        // Capture pelvis
                        keyLocalPos = save.ReferencePelvis.localPosition;
                        keyLocalRot = save.ReferencePelvis.localRotation;
                    }

                    public MorphCapture(ADBoneID aDBoneID) : this()
                    {
                        keyLocalPos = aDBoneID.T.localPosition;
                        keyLocalRot = aDBoneID.T.localRotation;
                    }
                }

                [NonSerialized] public List<MorphCapture> Captured = new List<MorphCapture>();
                [NonSerialized] public List<MorphCapture> AdditiveReferenceCaptured = new List<MorphCapture>();
            }

            /// <summary> LimbSets[0] is reserved for pelvis! </summary>
            [SerializeField] List<MorphLimbSettings> MorphingLimbSets = new List<MorphLimbSettings>();
            internal void SwapLimbs(AnimationDesignerSave save, int first, int second)
            {
                if (MorphingLimbSets == null || MorphingLimbSets.Count == 0) return;

                RefreshLimbs(save);
                var moved = MorphingLimbSets[first + 1];
                MorphingLimbSets[first + 1] = MorphingLimbSets[second + 1];
                MorphingLimbSets[second + 1] = moved;
                MorphingLimbSets[first + 1].LimbIndex = first;
                moved.LimbIndex = second;
            }

            internal void RefreshLimbs(AnimationDesignerSave save)
            {
                if (MorphingLimbSets.Count != save.Limbs.Count + 1)
                {
                    ADCollectionUtils.AdjustCount(MorphingLimbSets, save.Limbs.Count + 1, false);
                }

                for (int l = 0; l < MorphingLimbSets.Count; l++)
                {
                    MorphingLimbSets[l].LimbIndex = l - 1;
                }
            }

            #endregion


            #region Copy Paste


            public static void PasteValuesTo(MorphingSet from, MorphingSet to)
            {
                to.BlendEvaluation = AnimationDesignerWindow.CopyCurve(from.BlendEvaluation);
                to.TimeEvaluation = AnimationDesignerWindow.CopyCurve(from.TimeEvaluation);
                to.RootMotionBlend = AnimationDesignerWindow.CopyCurve(from.RootMotionBlend);
                to.MotionBlend = from.MotionBlend;
                to.Blend = from.Blend;
                to.Enabled = from.Enabled;

                to.UpdateOrder = from.UpdateOrder;
                to.TimeStretchMultiplier = from.TimeStretchMultiplier;
                to.TrimFirstFrames = from.TrimFirstFrames;
                to.TrimLastFrames = from.TrimLastFrames;
                to.CycleOffset = from.CycleOffset;
                to.UseClipTimeModify = from.UseClipTimeModify;

                if (to.MorphWithClip == null) to.MorphWithClip = from.MorphWithClip;

                if (to.MorphingLimbSets.Count == 0)
                {
                    for (int l = 0; l < from.MorphingLimbSets.Count; l++) to.MorphingLimbSets.Add(new MorphLimbSettings());
                }

                if (from.MorphingLimbSets.Count == to.MorphingLimbSets.Count)
                    for (int l = 0; l < from.MorphingLimbSets.Count; l++)
                    {
                        from.MorphingLimbSets[l].PasteValuesTo(to.MorphingLimbSets[l]);
                    }
            }


            #endregion


            #region GUI Related


            private ADClipSettings_Main _latestMain = null;
            public void Refresh(ADClipSettings_Main main)
            {
                _latestMain = main;
            }

            [NonSerialized] private Dictionary<string, ADInlineCurveEditor.FieldState> parameterCurveEditors;

            /// <summary> Draw switchable morph curves with compact fields and full-width inline graphs </summary>
            private void DrawMorphCurve(ref AnimationCurve curve, string key, GUIContent label, float progress, int width = 0, bool inlinePass = false, float labelWidth = 150f)
            {
                if (parameterCurveEditors == null) parameterCurveEditors = new Dictionary<string, ADInlineCurveEditor.FieldState>();

                ADInlineCurveEditor.FieldState state;

                if (!parameterCurveEditors.TryGetValue(key, out state))
                {
                    state = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };
                    parameterCurveEditors.Add(key, state);
                }

                bool inline = state.ViewMode == ADInlineCurveEditor.EViewMode.Inline;

                if (width > 0 && inline != inlinePass) return;

                AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;
                UnityEngine.Object undoTarget = owner && owner.EnableUndo ? owner.S : null;
                float snap = owner && owner.KeyframeMode ? owner.NormalizedKeyframeInterval : 0f;
                GUIContent content = width > 0 && !inline ? new GUIContent("", label.tooltip) : label;

                if (ADInlineCurveEditor.DrawField(ref curve, state, content, new Rect(0f, 0f, 1f, 1f), progress, snap, undoTarget: undoTarget, owner: owner, onScrub: owner ? (Action<float>)owner.PreviewAnimationProgress : null, labelWidth: width > 0 && !inline ? 0f : labelWidth, compactWidth: width, curveName: label.text))
                {
                    if (owner && owner.S) owner.S._SetDirty();

                    if (owner)
                    {
                        owner.SampleCurrentAnimation();
                        owner.Repaint();
                    }

                    SceneView.RepaintAll();
                }
            }

            internal void DrawTopGUI(float animProgr, ADClipSettings_Main main, int i)
            {
                _latestMain = main;

                #region Backup Code

                //EditorGUILayout.BeginHorizontal();

                //Enabled = EditorGUILayout.Toggle(Enabled, GUILayout.Width(24));

                //if (!string.IsNullOrEmpty(MorphName))
                //{
                //    EditorGUILayout.LabelField(MorphName + " : Settings", ADGUIResources.HeaderStyle);
                //}

                #region Copy Paste Buttons

                //if (CopyingFrom != null)
                //{
                //    if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("Clipboard").image, "Paste copied values"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                //    {
                //        PasteValuesTo(CopyingFrom, this);
                //    }
                //}

                //if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("TreeEditor.Duplicate").image, "Copy morphing parameters values below to paste them into other limb"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                //{
                //    CopyingFrom = this;
                //}

                #endregion

                //EditorGUILayout.EndHorizontal();

                #endregion

                if (!Enabled) GUI.enabled = false;

                if (!Foldown)
                {
                    EditorGUILayout.BeginHorizontal();
                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref Blend, new GUIContent("Morph Blend  "), ghostMultiplier: BlendEvaluation.EvaluateWithTimeOffset(animProgr));
                    DrawMorphCurve(ref BlendEvaluation, nameof(BlendEvaluation), new GUIContent("Morph Blend Along Clip Time"), animProgr, width: 120);
                    EditorGUILayout.EndHorizontal();

                    DrawMorphCurve(ref BlendEvaluation, nameof(BlendEvaluation), new GUIContent("Morph Blend Along Clip Time"), animProgr, width: 120, inlinePass: true);

                    GUILayout.Space(5);
                }

                GUI.enabled = true;
            }


            internal void DrawHeaderGUI(List<MorphingSet> morphsList, bool advanced, ref int selector)
            {
                Color preBg = GUI.backgroundColor;

                EditorGUILayout.BeginHorizontal();

                Enabled = EditorGUILayout.Toggle(Enabled, GUILayout.Width(24));

                if (GUILayout.Button(ADGUIResources.GetFoldSimbol(Foldown, true), EditorStyles.label, GUILayout.Width(22), GUILayout.Height(19)))
                {
                    Foldown = !Foldown;
                }

                MorphName = EditorGUILayout.TextField(MorphName);
                GUILayout.Space(4);


                #region Left - Right Arrow Keys

                if (morphsList != null)
                {
                    if (Index > 0)
                        if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_ArrowLeft, "Moving morph to be executed before other morphs"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                        {
                            morphsList[Index] = morphsList[Index - 1];
                            morphsList[Index - 1] = this;
                            selector -= 1;
                        }

                    if (Index < morphsList.Count - 1)
                        if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_ArrowRight, "Moving morph to be executed after other morphs"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                        {
                            morphsList[Index] = morphsList[Index + 1];
                            morphsList[Index + 1] = this;
                            selector += 1;
                        }
                }

                #endregion


                //T.position += new Vector3(Mathf.Infinity, Mathf.Infinity, -Mathf.Infinity * 10f);

                GUILayout.Space(4);
                GUI.backgroundColor = new Color(1f, 0.5f, 0.5f, 1f);
                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Remove), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                {
                    RemoveMe = true;
                }
                GUI.backgroundColor = preBg;

                EditorGUILayout.EndHorizontal();

                GUILayout.Space(5);
            }


            internal void DrawParamsGUI(float animProgr, AnimationDesignerSave save)
            {
                if (Foldown)
                {
                    ValidateData(save);
                    RefreshLimbs(save);
                    MorphLimbSettings morphLimb;

                    GUILayout.Space(4);
                    EditorGUILayout.LabelField(" Prepare Morphing Mask ", ADGUIResources.HeaderStyle);
                    GUILayout.Space(7);


                    for (int i = 1; i < MorphingLimbSets.Count; i++)
                    {
                        morphLimb = MorphingLimbSets[i];
                        GUILayout.BeginHorizontal();
                        morphLimb.LimbEnabled = EditorGUILayout.Toggle("", morphLimb.LimbEnabled, GUILayout.Width(16));
                        if (morphLimb.LimbEnabled == false) GUI.enabled = false;
                        GUILayout.Label(save.Limbs[morphLimb.LimbIndex].LimbName, GUILayout.Width(110));
                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref morphLimb.LimbBlend, new GUIContent("Blend"));
                        if (morphLimb.LimbEnabled == false) GUI.enabled = true;
                        GUILayout.EndHorizontal();
                    }

                    GUILayout.Space(3);
                    // first limbSets[0] is pelvis
                    GUILayout.BeginHorizontal(); morphLimb = MorphingLimbSets[0];
                    morphLimb.LimbEnabled = EditorGUILayout.Toggle("", morphLimb.LimbEnabled, GUILayout.Width(16));
                    if (morphLimb.LimbEnabled == false) GUI.enabled = false;
                    GUILayout.Label("Pelvis", GUILayout.Width(110));
                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref morphLimb.LimbBlend, new GUIContent("Blend"));
                    if (morphLimb.LimbEnabled == false) GUI.enabled = true;
                    GUILayout.EndHorizontal();

                    if (save.LatestAnimator)
                    {
                        if (save.LatestAnimator.UsingRootMotion())
                        {
                            GUILayout.Space(4);
                            DrawMorphCurve(ref RootMotionBlend, nameof(RootMotionBlend), new GUIContent("Root Motion Blend: ", "Control root motion blend over play progress."), animProgr);
                        }
                    }

                    GUILayout.Space(14);
                    GUILayout.BeginHorizontal();
                    GUILayout.Space(14);
                    if (GUILayout.Button(" Close Limb Selector ", ADGUIResources.ButtonStyle, GUILayout.Height(17))) Foldown = !Foldown;

                    if (GUILayout.Button("Switch All", ADGUIResources.ButtonStyle, GUILayout.Width(70), GUILayout.Height(17)))
                    {
                        for (int i = 0; i < MorphingLimbSets.Count; i++)
                        {
                            morphLimb = MorphingLimbSets[i];
                            morphLimb.LimbEnabled = !morphLimb.LimbEnabled;
                            EditorUtility.SetDirty(save);
                        }
                    }

                    GUILayout.Space(14);
                    GUILayout.EndHorizontal();

                    GUILayout.Space(4);

                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
                    EditorGUIUtility.labelWidth = 174;
                    UseClipTimeModify = EditorGUILayout.Toggle("Inherit Main Clip Time Flow: ", UseClipTimeModify);
                    EditorGUIUtility.labelWidth = 80;
                    DrawMorphCurve(ref TimeEvaluation, nameof(TimeEvaluation), new GUIContent("Time Flow: ", "Easily control time flow for the played morph clip."), animProgr, labelWidth: 80f);
                    GUILayout.Space(5);
                    EditorGUIUtility.labelWidth = 0;
                    EditorGUILayout.EndVertical();

                    return;
                }

                GUILayout.Space(5);

                if (!Enabled) GUI.enabled = false;
                Color preC = GUI.color;

                GUILayout.BeginHorizontal();
                EditorGUIUtility.labelWidth = 84;
                MorphWithClip = ADClipImporterUtilities.ClipField(new GUIContent("Morph With:"), MorphWithClip, false);

                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold, "Choose an animation embedded in this AD Save, including hidden clips"), EditorStyles.popup, GUILayout.Width(20), GUILayout.Height(18)))
                {
                    List<AnimationClip> embeddedClips = save.EditorOwner.GetMorphEmbeddedClips();
                    GenericMenu menu = new GenericMenu();

                    menu.AddItem(new GUIContent("--- Clips Embedded in AD Save File ---"), false, () => { });
                    menu.AddSeparator("");

                    if (embeddedClips.Count == 0) menu.AddDisabledItem(new GUIContent("No embedded clips"));

                    for (int i = 0; i < embeddedClips.Count; i++)
                    {
                        AnimationClip clip = embeddedClips[i];
                        string label = (i + 1) + ". " + clip.name.Replace('/', '\u2215');

                        menu.AddItem(new GUIContent(label), MorphWithClip == clip, () =>
                        {
                            if (!save) return;
                            if (!clip) return;

                            Undo.RecordObject(save, "Select Morph Animation");
                            MorphWithClip = clip;

                            save._SetDirty();
                            if (save.EditorOwner) save.EditorOwner.Repaint();
                        });
                    }

                    menu.ShowAsContext();
                }
            


                EditorGUIUtility.labelWidth = 0;
                GUILayout.Space(4);
                EditorGUIUtility.labelWidth = 24;
                CycleOffset = ADFields.FloatField(new GUIContent(EditorGUIUtility.IconContent("Animation.FilterBySelection").image, "Clip progress cycle offset"), CycleOffset, GUILayout.Width(52));
                if (CycleOffset < -1f) CycleOffset = -1f; else if (CycleOffset > 1f) CycleOffset = 1f;
                GUILayout.Space(4);
                TimeStretchMultiplier = ADFields.FloatField(new GUIContent(EditorGUIUtility.IconContent("UnityEditor.AnimationWindow").image, "Time stretch multiplier value for animation clip"), TimeStretchMultiplier, GUILayout.Width(58));
                GUILayout.EndHorizontal();
                EditorGUIUtility.labelWidth = 0;


                if (MorphWithClip)
                {
                    float first = TrimFirstFrames;
                    float last = 1f - TrimLastFrames;

                    EditorGUI.BeginChangeCheck();

                    GUILayout.Space(4);
                    EditorGUILayout.BeginHorizontal();

                    EditorGUIUtility.labelWidth = 50;
                    EditorGUILayout.MinMaxSlider(new GUIContent("Trim:", "Source frames included in this morph"), ref first, ref last, 0f, 1f);
                    
                    float frames = MorphWithClip.length * MorphWithClip.frameRate;
                    EditorGUIUtility.labelWidth = 0;
                    EditorGUILayout.LabelField(Mathf.RoundToInt(first * frames) + "  to  " + Mathf.RoundToInt(last * frames), EditorStyles.centeredGreyMiniLabel, GUILayout.MaxWidth(70));
                    EditorGUILayout.EndHorizontal();

                    if (EditorGUI.EndChangeCheck())
                    {
                        TrimFirstFrames = first;
                        TrimLastFrames = 1f - last;
                    }


                }

                // Selected clips infos
                if (_latestMain != null) if (_latestMain.SettingsForClip != null) if (MorphWithClip != null)
                        {
                            AnimationClip mainCl = _latestMain.SettingsForClip;
                            AnimationClip morphCl = MorphWithClip;

                            bool wrong = false;
                            if (mainCl.humanMotion != morphCl.humanMotion)
                            {
                                wrong = true;
                                if (mainCl.humanMotion)
                                    EditorGUILayout.HelpBox("Selected morph animation clip is not humanoid clip!", MessageType.Error);
                                else
                                    EditorGUILayout.HelpBox("Selected morph animation clip is humanoid clip!", MessageType.Error);
                            }

                            if (mainCl.length <= 0f)
                            {
                                wrong = true;
                                EditorGUILayout.HelpBox("Clip duration must be greater than zero!", MessageType.Error);
                            }

                            if (!wrong)
                            {
                                string info = "Main Clip Length: " + System.Math.Round(mainCl.length, 1) + "    Morph Clip Length: " + System.Math.Round(morphCl.length, 1);
                                info += "\nMorph Time Strech Factor  =  x" + System.Math.Round((morphCl.length / mainCl.length) * (1f - TrimFirstFrames - TrimLastFrames) * TimeStretchMultiplier, 2);
                                EditorGUILayout.LabelField(info, EditorStyles.centeredGreyMiniLabel, GUILayout.Height(30));
                            }

                        }


                GUILayout.Space(4);

                GUILayout.BeginHorizontal();
                UpdateOrder = (EOrder)EditorGUILayout.EnumPopup("Morph Update Order:", UpdateOrder);
                if (GUILayout.Button("Mask", ADGUIResources.ButtonStyle, GUILayout.Height(20), GUILayout.Width(50))) { Foldown = !Foldown; }
                GUILayout.EndHorizontal();

                GUILayout.Space(2);
                MotionBlend = (EBlend)EditorGUILayout.EnumPopup("Motion Blending:", MotionBlend);
                GUILayout.Space(4);

                //AnimationDesignerWindow.GUIDrawFloatPercentage(ref TestBlend, new GUIContent("  TestBlend", ADGUIResources.Tex_Rotation));

                GUI.enabled = true;
            }


            #endregion

        }
    }

}
