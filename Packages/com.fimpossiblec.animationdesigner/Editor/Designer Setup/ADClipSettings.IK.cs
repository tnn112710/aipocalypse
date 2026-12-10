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
    public class ADClipSettings_IK : IADSettings
    {

        public AnimationClip settingsForClip;
        public List<IKSet> LimbIKSetups = new List<IKSet>();

        public float HipsAutoBump;
        [UnityEngine.Serialization.FormerlySerializedAs("AutoBumpOffset")] public float BumpsTimeOffset;
        public float HipsSidesShift;
        public float HipsAutoRotate;
        [NonSerialized] private bool hipsAutoMotionExpanded;

        public ADClipSettings_IK() { }

        /// <summary> Used for identifying different variants when modifying the same AnimationClip multiple times </summary>
        [SerializeField, HideInInspector] private string setId = "";
        [SerializeField, HideInInspector] private int setIdHash = 0;
        public void AssignID(string name) { setId = name; setIdHash = setId.GetHashCode(); }
        public string SetID { get { return setId; } }
        public int SetIDHash { get { return setIdHash; } }
        public AnimationClip SettingsForClip { get { return settingsForClip; } }
        public void OnConstructed(AnimationClip clip, int hash) { settingsForClip = clip; setIdHash = hash; }

        public ADClipSettings_IK Copy(ADClipSettings_IK to, bool noCopy)
        {
            ADClipSettings_IK cpy = to;
            if (noCopy == false) cpy = (ADClipSettings_IK)MemberwiseClone();
            
            cpy.LimbIKSetups = new List<IKSet>();

            for (int i = 0; i < LimbIKSetups.Count; i++)
            {
                IKSet nIk = LimbIKSetups[i].Copy();
                cpy.LimbIKSetups.Add(nIk);
            }

            cpy.setId = to.setId;
            cpy.setIdHash = to.setIdHash;
            PasteValuesTo(this, cpy);

            return cpy;
        }

        #region Settings container Methods

        internal static void PasteValuesTo(ADClipSettings_IK from, ADClipSettings_IK to)
        {
            to.HipsAutoBump = from.HipsAutoBump;
            to.BumpsTimeOffset = from.BumpsTimeOffset;
            to.HipsSidesShift = from.HipsSidesShift;
            to.HipsAutoRotate = from.HipsAutoRotate;

            for (int i = 0; i < from.LimbIKSetups.Count; i++)
                if (from.LimbIKSetups[i].Index == to.LimbIKSetups[i].Index)
                    IKSet.PasteValuesTo(from.LimbIKSetups[i], to.LimbIKSetups[i]);
        }


        public IKSet GetIKSettingsForLimb(ADArmatureLimb selectedLimb, AnimationDesignerSave setup)
        {
            for (int i = 0; i < LimbIKSetups.Count; i++)
            {
                var ls = LimbIKSetups[i];

                if (ls.Index == selectedLimb.GetIndex)
                {
                    return ls;
                }
            }

            IKSet set = new IKSet(false, selectedLimb.GetName, selectedLimb.GetIndex);
            set.PrepareFor(selectedLimb);
            LimbIKSetups.Add(set);

            if (setup != null) setup._SetDirty();

            return set;
        }

        /// <summary> Identify a valid leg chain and find its existing IK settings without creating them </summary>
        internal bool TryGetFootIKLimb(ADArmatureLimb limb, out IKSet settings)
        {
            settings = null;

            if (limb == null) return false;
            if (limb.Bones.Count != 3) return false;

            foreach (ADBoneID bone in limb.Bones)
            {
                if (bone == null || bone.T == null) return false;
            }

            foreach (IKSet candidate in LimbIKSetups)
            {
                if (candidate == null || candidate.Index != limb.GetIndex) continue;

                settings = candidate;
                break;
            }

            return limb.LimbType == ADArmatureLimb.ELimbType.Leg || (settings != null && settings.IKType == IKSet.EIKType.FootIK);
        }

        internal bool CanEnableFootIKs(AnimationDesignerSave save, ADClipSettings_Main main)
        {
            foreach (ADArmatureLimb limb in save.Limbs)
            {
                if (!TryGetFootIKLimb(limb, out IKSet settings)) continue;

                if (!main.TurnOnIK || settings == null || !settings.Enabled || settings.IKType != IKSet.EIKType.FootIK) return true;
            }

            return false;
        }

        internal void EnableFootIKs(AnimationDesignerSave save)
        {
            foreach (ADArmatureLimb limb in save.Limbs)
            {
                if (!TryGetFootIKLimb(limb, out IKSet settings)) continue;

                if (settings == null) settings = GetIKSettingsForLimb(limb, save);
                if (settings.IKType != IKSet.EIKType.FootIK) settings.requestReinitialize = true;

                settings.IKType = IKSet.EIKType.FootIK;
                settings.Enabled = true;
            }
        }

        void DrawHipsAutoMotion()
        {
            ADInspectorGUI.DrawUILineCommon();

            hipsAutoMotionExpanded = EditorGUILayout.Foldout(hipsAutoMotionExpanded, new GUIContent(" Hips Auto Motion", ADGUIResources.FindIcon("ADPackage/AD_MiniMotion")), true);
            if (!hipsAutoMotionExpanded) return;

            HipsAutoBump = ADFields.Slider(new GUIContent("HipsAutoBump:", "Lower the hips as a foot takes weight (up to 3% of leg length at 1, or 6% at 2). Negative values lift them instead."), HipsAutoBump, -1f, 2f);
            BumpsTimeOffset = ADFields.Slider(new GUIContent("BumpsTimeOffset:", "Shift the bump in seconds. Positive values delay it."), BumpsTimeOffset, -0.25f, 0.25f);
            HipsSidesShift = ADFields.Slider(new GUIContent("HipsSidesShift:", "Shift toward the supporting foot by up to 3% of its leg length. Negative values reverse the direction."), HipsSidesShift, -1f, 1f);
            HipsAutoRotate = ADFields.Slider(new GUIContent("HipsAutoRotate:", "Alternate pelvis tilt and twist as support changes sides."), HipsAutoRotate, -1f, 1f);
        }

        // Smooth the transfer of weight over a short interval around contact
        static float FootSupport(AnimationCurve curve, float time, float window, bool looping)
        {
            float Sample(float t)
            {
                t = looping ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t);
                float height = curve.EvaluateWithTimeOffset(t);

                return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0f, 0.2f, height));
            }

            return (Sample(time - window) + 2f * Sample(time) + Sample(time + window)) * 0.25f;
        }

        internal void ApplyHipsAutoMotion(AnimationDesignerSave save, ADClipSettings_Main main, float progress)
        {
            if (HipsAutoBump == 0f && HipsSidesShift == 0f && HipsAutoRotate == 0f) return;
            if (!main.Pelvis || !save.LatestAnimator) return;
            if (!settingsForClip || settingsForClip.length <= 0f) return;
            if (save.EditorOwner && save.EditorOwner.IsCalmingPreview) return;

            float secondsToPhase = 1f / settingsForClip.length;
            float window = Mathf.Min(0.045f * secondsToPhase, 0.045f);
            float bumpTime = progress - BumpsTimeOffset * secondsToPhase;
            bool looping = settingsForClip.isLooping;
            Matrix4x4 toAnimator = save.LatestAnimator.worldToLocalMatrix;
            float bump = 0f;
            float leftShift = 0f;
            float rightShift = 0f;
            float left = 0f;
            float right = 0f;

            foreach (var leg in LimbIKSetups)
            {
                if (leg == null || !leg.Enabled || !leg.IsLegGroundingMode) continue;
                if (leg.LegGrounding == IKSet.ELegGroundingView.Analyze) return;

                var data = leg.FootDataAnalyze;
                if (data == null || !data.analyzed || data.GroundingCurve == null || data.GroundingCurve.length == 0) continue;

                var limb = save.Limbs.Find(item => item.GetIndex == leg.Index);
                if (limb == null) continue;

                float blend = Mathf.Clamp01(limb.GetIKBlending(leg, progress, 1f));
                if (blend <= 0f) continue;

                float length = 0f;
                if (HipsAutoBump != 0f || HipsSidesShift != 0f)
                {
                    if (limb.Bones.Count >= 3 && limb.Bones[0]?.T && limb.Bones[1]?.T && limb.Bones[2]?.T)
                    {
                        Vector3 thigh = limb.Bones[0].T.position;
                        Vector3 knee = limb.Bones[1].T.position;
                        Vector3 ankle = limb.Bones[2].T.position;
                        length = toAnimator.MultiplyVector(knee - thigh).magnitude + toAnimator.MultiplyVector(ankle - knee).magnitude;
                    }
                }

                if (HipsAutoBump != 0f)
                {
                    float loading = FootSupport(data.GroundingCurve, bumpTime - window, window, looping);
                    loading -= FootSupport(data.GroundingCurve, bumpTime - 4f * window, window, looping);
                    bump = Mathf.Max(bump, loading * blend * length);
                }

                float support = FootSupport(data.GroundingCurve, progress, window, looping) * blend;
                if (data.ReferenceFootLocalX < 0f)
                {
                    left = Mathf.Max(left, support);
                    leftShift = Mathf.Max(leftShift, support * length);
                }
                else if (data.ReferenceFootLocalX > 0f)
                {
                    right = Mathf.Max(right, support);
                    rightShift = Mathf.Max(rightShift, support * length);
                }
            }

            float balance = right - left;
            float sideOffset = 0.03f * Mathf.Clamp(HipsSidesShift, -1f, 1f) * (rightShift - leftShift);
            float bumpOffset = -0.03f * HipsAutoBump * bump;
            main.FrameHipsAutoMotionOffset = new Vector3(sideOffset, bumpOffset, 0f);

            if (HipsAutoRotate == 0f || balance == 0f) return;

            Quaternion root = save.LatestAnimator.rotation;
            Quaternion tilt = Quaternion.Euler(new Vector3(0.64f, -2.46f, -3.08f) * (balance * HipsAutoRotate));
            main.Pelvis.rotation = root * tilt * Quaternion.Inverse(root) * main.Pelvis.rotation;
        }

        /// <summary> Apply one conservative body-height correction before pelvis and limb IK processing </summary>
        internal void ApplyFlatFeetBodyAlignment(AnimationDesignerSave save, ADClipSettings_Main main, float progress)
        {
            if (save.LatestAnimator == null) return;
            if (main.Pelvis == null) return;
            if (save.EditorOwner && save.EditorOwner.IsCalmingPreview) return;

            foreach (var settings in LimbIKSetups)
            {
                if (!settings.Enabled) continue;
                if (!settings.IsLegGroundingMode) continue;
                if (settings.LegGrounding == IKSet.ELegGroundingView.Analyze) return;
            }

            Vector3 normal = main.IKGroundNormal.normalized;

            if (Mathf.Abs(normal.y) < 0.0001f) return;

            float correction = 0f;
            float limit = float.PositiveInfinity;

            // First gather the smoothed request, then limit it by the current support of every leg
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var settings in LimbIKSetups)
                {
                    if (!settings.Enabled) continue;
                    if (!settings.IsLegGroundingMode) continue;
                    if (settings.FootDataAnalyze == null) continue;
                    if (!settings.FootDataAnalyze.analyzed) continue;
                    if (settings.FootDataAnalyze.sampledData == null || settings.FootDataAnalyze.sampledData.Count == 0) continue;

                    ADArmatureLimb limb = save.Limbs.Find(item => item.GetIndex == settings.Index);

                    if (limb == null) continue;
                    if (limb.Bones.Count < 3) continue;

                    Transform foot = limb.Bones[2].T;

                    if (foot == null) continue;
                    if (!foot.IsChildOf(main.Pelvis)) continue;

                    bool flatMode = settings.FootDataAnalyze._latestAnalyzeMode == ADLegAnimationClipMotion.EAnalyzeMode.FeetFlatPriority;
                    float floor = main.IKGroundLevel + (flatMode ? settings.FloorGroundedOffset : 0f);
                    Vector3 sole = save.LatestAnimator.InverseTransformPoint(foot.TransformPoint(settings.FootDataAnalyze._footLocalToGround));

                    if (settings.UseFeet && settings.MaintainToesStep > 0f && limb.GetIKFeetBone() != null)
                    {
                        Vector3 footForward = foot.TransformVector(settings.FootDataAnalyze._footToToesForw);
                        float toesSupport = IKSet.GetToesStepBlend(footForward, save.LatestAnimator.TransformDirection(normal)) * Mathf.Clamp01(settings.MaintainToesStep);
                        sole += save.LatestAnimator.InverseTransformVector(footForward) * toesSupport;
                    }

                    float height = sole.y - floor + (normal.x * sole.x + normal.z * sole.z) / normal.y;

                    if (pass == 0)
                    {
                        float alignment = flatMode ? settings.FlatFeetBodyAlignment : settings.GroundedBodyAlignment;

                        if (alignment <= 0f) continue;

                        float requested = settings.GetSmoothedBodyGrounding(progress, height, normal, limb);

                        if (settings.FlatFeetBodyAlignmentEvaluation != null && settings.FlatFeetBodyAlignmentEvaluation.length > 0) alignment *= settings.FlatFeetBodyAlignmentEvaluation.EvaluateWithTimeOffset(progress);

                        correction = Mathf.Max(correction, requested * Mathf.Clamp01(alignment));
                    }
                    else
                    {
                        float support = settings.ComputeGroundedBlend(progress) * Mathf.Clamp01(limb.GetIKBlending(settings, progress, 1f));
                        support = Mathf.SmoothStep(0f, 1f, support);

                        // A newly supporting leg constrains the body gradually, instead of switching the minimum height instantly
                        float supportedLimit = Mathf.Lerp(correction, Mathf.Min(correction, Mathf.Max(0f, height)), support);
                        limit = Mathf.Min(limit, supportedLimit);
                    }
                }
            }

            main.PelvisFrameCustomPositionOffset += Vector3.down * Mathf.Min(correction, limit);
        }


        internal void ResetState()
        {
            for (int i = 0; i < LimbIKSetups.Count; i++)
            {
                var lSet = LimbIKSetups[i];
                if (lSet.IKType == IKSet.EIKType.FootIK)
                {
                    if (lSet.IsLegGroundingMode)
                    {
                        lSet.LegGrounding = IKSet.ELegGroundingView.Processing;
                    }
                }
            }
        }


        #endregion

        #region IK Set

#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
        [System.Serializable]
        public class IKSet : INameAndIndex
        {
            [NonSerialized] ADClipSettings_Main refToMainSet = null;

            /// <summary> Alternative IK execution index for this animation clip setup </summary>
            [HideInInspector] public int AlternateExecutionIndex = -2;
            [HideInInspector] public bool UseAlternateExecutionIndex = false;

            public object LastUsedProcessor = null;

            public int Index;
            public string ID;

            public bool Enabled = false;
            public float Blend = 1f;
            public AnimationCurve BlendEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);

            public enum EIKType { ArmIK, FootIK, ChainIK }
            public EIKType IKType = EIKType.ChainIK;

            public enum EOrder { OverrideElasticity, InheritElasticity }
            public EOrder UpdateOrder = EOrder.OverrideElasticity;

            public enum EIKAutoHintMode { Default, FollowHipsRotation }
            public EIKAutoHintMode AutoHintMode = EIKAutoHintMode.Default;

            [NonSerialized] public EWasAdjusted LatelyAdjusted = EWasAdjusted.Offset;
            public enum EWasAdjusted { Offset, Still }

            public IKSet(bool enabled = false, string id = "", int index = -1, float blend = 1f)
            {
                Enabled = enabled;
                Index = index;
                ID = id;
                Blend = blend;
            }


            public IKSet Copy()
            {
                IKSet cpy = (IKSet)MemberwiseClone();
                cpy.AlignToEvaluate = AnimationDesignerWindow.CopyCurve(AlignToEvaluate);
                cpy.AlignTo = AlignTo != null ? AlignTo.Copy() : new ADTransformMemory();

                return cpy;
            }


            #region Basic IK Params


            public float IKPosOffMul = 1f;
            public AnimationCurve IKPosOffEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public Vector3 IKPositionOffset = Vector3.zero;

            public float IKPosStillMul = 0f;
            public AnimationCurve IKPosStillEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public Vector3 IKStillPosition = Vector3.zero;
            public float IKPosYOriginal = 0f;
            public bool IKStillWorldPos = false;
            public bool IKStillWorldRot = false;


            public Vector3 IKHintOffset = Vector3.zero;
            public Vector3 ThighOffset = Vector3.zero;


            public float IKRotationBlend = 1f;
            public float ShoulderBlend = 0.3f;


            public float IKRotOffMul = 1f;
            public AnimationCurve IKRotOffEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public Vector3 IKRotationOffset = Vector3.zero;
            public bool FixedAxisRotation = false;

            public float IKRotStillMul = 0f;
            public AnimationCurve IKRotStillEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public Vector3 IKStillRotation = Vector3.zero;

            public float ChainSmoothing = 0f;


            #endregion



            #region Multi still ik points Params

            public bool UseMultiStillPoints = false;
            [SerializeField] private float inactiveStillPositionBlend = -1f;
            [SerializeField] private bool hasStoredMultiStillBlend;
            public List<StillPoint> MultiStillPoints = new List<StillPoint>();
            public StillPoint _SelectedStillPoint = null;
            [NonSerialized] private float stillPointGrabOffset;
            [NonSerialized] private bool stillPointMoved;
            [NonSerialized] public StillPoint _DraggingStillPoint = null;
            [NonSerialized] public bool _DraggingTime = false;
            public bool _MultiStillDrawExtra = false;

            float GetStillPositionBlend(bool multi)
            {
                if (multi == UseMultiStillPoints) return IKPosStillMul;
                if (multi && !hasStoredMultiStillBlend && inactiveStillPositionBlend == 0f) return 1f;
                if (inactiveStillPositionBlend >= 0f) return inactiveStillPositionBlend;

                return multi ? 1f : 0f;
            }

            void ToggleMultiStillPoints()
            {
                float nextBlend = GetStillPositionBlend(!UseMultiStillPoints);
                if (UseMultiStillPoints) hasStoredMultiStillBlend = true;
                inactiveStillPositionBlend = IKPosStillMul;

                UseMultiStillPoints = !UseMultiStillPoints;
                IKPosStillMul = nextBlend;
            }

            internal void CopyStillPositionBlendsFrom(IKSet source)
            {
                float active = source.GetStillPositionBlend(UseMultiStillPoints);
                inactiveStillPositionBlend = source.GetStillPositionBlend(!UseMultiStillPoints);
                hasStoredMultiStillBlend = true;
                IKPosStillMul = active;
            }

            private Rect GetStillPointRect(Rect timeline, StillPoint point)
            {
                return new Rect(timeline.x + timeline.width * point.time - 8f, timeline.y - 5f, 14f, 14f);
            }

            private void HandleStillPointTimeline(Rect timeline, AnimationDesignerSave save)
            {
                int id = GUIUtility.GetControlID(FocusType.Passive);
                Event evt = Event.current;
                EventType type = evt.GetTypeForControl(id);

                if (type == EventType.MouseDown && evt.button == 0)
                {
                    if (!GUI.enabled || GUIUtility.hotControl != 0) return;
                    if (timeline.width <= 0f) return;

                    StillPoint hit = null;
                    float nearest = float.PositiveInfinity;

                    for (int i = MultiStillPoints.Count - 1; i >= 0; i--)
                    {
                        StillPoint point = MultiStillPoints[i];
                        Rect rect = GetStillPointRect(timeline, point);
                        float distance = Mathf.Abs(evt.mousePosition.x - rect.center.x);
                        rect.xMin -= 6f;
                        rect.xMax += 6f;
                        rect.yMax += 8f;

                        if (!rect.Contains(evt.mousePosition) || distance >= nearest) continue;

                        hit = point;
                        nearest = distance;
                    }

                    if (hit == null && !timeline.Contains(evt.mousePosition)) return;

                    var owner = save.EditorOwner;
                    if (owner && EditorWindow.focusedWindow != owner) owner.Focus();

                    GUI.FocusControl(null);
                    GUIUtility.keyboardControl = 0;
                    EditorGUIUtility.editingTextField = false;
                    GUIUtility.hotControl = id;
                    _DraggingStillPoint = hit;
                    _DraggingTime = hit == null;
                    stillPointMoved = false;

                    if (_DraggingTime)
                    {
                        save.EditorOwner.SetAnimationProgressManually(Mathf.InverseLerp(timeline.xMin, timeline.xMax, evt.mousePosition.x));
                    }
                    else
                    {
                        stillPointGrabOffset = evt.mousePosition.x - (timeline.x + hit.time * timeline.width);
                    }

                    evt.Use();
                    return;
                }

                if (GUIUtility.hotControl != id) return;

                if (type == EventType.MouseDrag && evt.button == 0)
                {
                    if (_DraggingStillPoint != null)
                    {
                        float time = Mathf.InverseLerp(timeline.xMin, timeline.xMax, evt.mousePosition.x - stillPointGrabOffset);

                        if (time != _DraggingStillPoint.time)
                        {
                            Undo.RecordObject(save, "Move IK Still Point");
                            _DraggingStillPoint.time = time;
                            _SelectedStillPoint = _DraggingStillPoint;
                            stillPointMoved = true;
                            GUI.changed = true;
                            save._SetDirty();
                        }
                    }
                    else if (_DraggingTime) save.EditorOwner.SetAnimationProgressManually(Mathf.InverseLerp(timeline.xMin, timeline.xMax, evt.mousePosition.x));

                    evt.Use();
                }
                else if ((type == EventType.MouseUp && evt.button == 0) || type == EventType.Ignore)
                {
                    if (type == EventType.MouseUp && !stillPointMoved && _DraggingStillPoint != null && GetStillPointRect(timeline, _DraggingStillPoint).Contains(evt.mousePosition))
                        _SelectedStillPoint = _SelectedStillPoint == _DraggingStillPoint ? null : _DraggingStillPoint;

                    GUIUtility.hotControl = 0;
                    _DraggingStillPoint = null;
                    _DraggingTime = false;

                    if (type == EventType.MouseUp) evt.Use();
                }
            }

            /// <summary> Sort multi still points by time </summary>
            public void RefreshMultiPointsTiming()
            {
                MultiStillPoints.Sort((a, b) => a.time.CompareTo(b.time));
            }

            [System.Serializable]
            public class StillPoint : ISerializationCallbackReceiver
            {
                public float time = 0f;
                public Vector3 pos = Vector3.zero;
                public Vector3 rot = Vector3.zero;
                public float blendInDuration = 0.05f;
                public float blendOutDuration = 0.05f;
                public float keepFor = 0.1f;
                public float pointBlend = 1f;
                public float positionBlend = 1f;
                public float rotationBlend = 1f;

                public enum ETransitionSettings
                {
                    None, PositionOffset, RotationOffset, PelvisOffset
                }

                public ETransitionSettings TransitionSettingsDraw = ETransitionSettings.None;

                internal const float MaxStabilizeStrength = 2f;

                [Range(0f, MaxStabilizeStrength)] public float FullBodyStabilizeStrength = 0f;

                // Keep the old serialized names so existing points can be migrated
                [SerializeField] bool FullBodyStabilize;
                [SerializeField] float StabilizeStrength = 1f;

                public Vector3 FootTransitionOffset = Vector3.up;
                public AnimationCurve FootTransitionInOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f);
                public AnimationCurve FootTransitionOutOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f);

                public AnimationCurve FootTransitionInProgressCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
                public AnimationCurve FootTransitionOutProgressCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);


                public Vector3 FootTransitionRotationOffset = Vector3.zero;
                public AnimationCurve FootRotTransitionInOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f);
                public AnimationCurve FootRotTransitionOutOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f);

                public Vector3 HipsTransitionPositionOffset = Vector3.zero;
                public AnimationCurve HipsTransitionInOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f);
                public AnimationCurve HipsTransitionOutOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f);
                public Vector3 HipsTransitionOutPositionOffset = Vector3.zero;
                public enum EOffsetMode { InOutTheSame, InOffset, OutOffset }
                public EOffsetMode HipsOffsetMode = EOffsetMode.InOutTheSame;

                public StillPoint(float animProgr, Vector3 vector3, Quaternion rot1)
                {
                    time = animProgr;
                    pos = vector3;
                    rot = rot1.eulerAngles;
                }

                void ISerializationCallbackReceiver.OnBeforeSerialize() { }

                void ISerializationCallbackReceiver.OnAfterDeserialize()
                {
                    if (!FullBodyStabilize) return;

                    FullBodyStabilizeStrength = Mathf.Clamp(StabilizeStrength, 0f, MaxStabilizeStrength);
                    FullBodyStabilize = false;
                }

                internal void RefreshCurves()
                {
                    if (FootTransitionInOffsetCurve == null || FootTransitionInOffsetCurve.length == 0)
                    { FootTransitionInOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f); }

                    if (FootTransitionOutOffsetCurve == null || FootTransitionOutOffsetCurve.length == 0)
                    { FootTransitionOutOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f); }

                    if (FootTransitionInProgressCurve == null || FootTransitionInProgressCurve.length == 0)
                    { FootTransitionInProgressCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); }

                    if (FootTransitionOutProgressCurve == null || FootTransitionOutProgressCurve.length == 0)
                    { FootTransitionOutProgressCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); }


                    if (FootRotTransitionInOffsetCurve == null || FootRotTransitionInOffsetCurve.length == 0)
                    { FootRotTransitionInOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f); }

                    if (FootRotTransitionOutOffsetCurve == null || FootRotTransitionOutOffsetCurve.length == 0)
                    { FootRotTransitionOutOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f); }


                    if (HipsTransitionInOffsetCurve == null || HipsTransitionInOffsetCurve.length == 0)
                    { HipsTransitionInOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f); }

                    if (HipsTransitionOutOffsetCurve == null || HipsTransitionOutOffsetCurve.length == 0)
                    { HipsTransitionOutOffsetCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f); }
                }
            }

            #endregion



            #region Leg Grounding Params

            public enum ELegMode { Grounding, BasicIK }
            public ELegMode LegMode = ELegMode.BasicIK;

            public enum ELegGroundingView { Analyze, Processing }
            public ELegGroundingView LegGrounding = ELegGroundingView.Analyze;

            public float HeelGroundedTreshold = 1f;
            public float FloorGroundedOffset = 0f;
            public float FlatFeetPriority = 1f;
            public float FlatFeetBodyAlignment = 1f;
            public float GroundedBodyAlignment = 0f;
            public AnimationCurve FlatFeetBodyAlignmentEvaluation = AnimationCurve.Linear(0f, 1f, 1f, 1f);
            public ADLegAnimationClipMotion.EAnalyzeMode FloorGroundingAnalyzeMode = ADLegAnimationClipMotion.EAnalyzeMode.HeelFeetTight;

            public float ToesGroundedTreshold = 1f;
            public float HoldOnGround = 0f;

            public bool ExportGroundingCurve = false;

            public float FootGroundBlendDuration = 0.175f;
            public AnimationCurve MaxLegStretchEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public float MaxLegStretch = 1.1f;
            public bool UseFeet = false;
            public float MaintainToesStep = 0f;
            [NonSerialized] internal bool FeetIKAvailable;
            [NonSerialized] ADInlineCurveEditor.FieldState groundingCurveEditor;
            [NonSerialized] ADInlineCurveEditor.FieldState blendCurveEditor;
            [NonSerialized] bool autoAnalyzeGrounding;
            [NonSerialized] double groundingLastDragTime;
            [NonSerialized] bool groundingRefreshPending;
            [NonSerialized] AnimationClip groundingRefreshTimedClip;
            [NonSerialized] bool groundingRefreshImmediate;
            public float GroundLater = 0f;
            public float UnGroundLater = 0f;

            public float FootSwingsMultiply = 1f;
            public float FootRaiseMultiply = 0f;
            public float FootMildMotionX = 0f;
            public float FootMildMotionZ = 0f;
            public float FootLinearize = 0f;
            public float FootLinearizeSpeedMul = 1f;
            public Vector3 FootLinearStartAdjust = Vector3.zero;
            public Vector3 FootLinearEndAdjust = Vector3.zero;
            public float FootSnapToLatestGrounded = 0f;
            public AnimationCurve FootSnapToLatestGroundedEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public float FootSnapToGrFrameOffset = 0.5f;
            public AnimationCurve FootSnapToGrFrameOffsetEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);

            public bool UseGroundedFeet = false;
            private List<ADBoneKeyPose> feetBones = null;


            //public Vector3 GroundedFeetRotation = Vector3.zero;

            bool displayProcessingGroundingCurve = false;

            #endregion



            #region Extra Leg Grounding Params

            public float HoldXPosWhenGrounded = 0f;
            public float HoldZPosWhenGrounded = 0f;

            public float IKWhenGroundedPosOffMul = 1f;
            public AnimationCurve IKWhenGroundedPosOffEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public Vector3 IKWhenGroundedPositionOffset = Vector3.zero;

            public float IKWhenUngroundedPosOffMul = 1f;
            public AnimationCurve IKWhenUngroundedPosOffEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public Vector3 IKWhenUngroundedPositionOffset = Vector3.zero;

            public float IKWhenGroundedRotOffMul = 1f;
            public AnimationCurve IKWhenGroundedRotOffEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public Vector3 IKWhenGroundedRotationOffset = Vector3.zero;

            public float IKWhenUngroundedRotOffMul = 1f;
            public AnimationCurve IKWhenUngroundedRotOffEvaluate = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            public Vector3 IKWhenUngroundedRotationOffset = Vector3.zero;

            #endregion



            #region Extra Params - Curves Gen - align to

            public bool UseFootRotationMapping = false;
            public string LatestLimbName = "";
            public bool GenerateFootGroundCurve = false;
            public string GenerateFootStepEvents = "";
            public string GenerateRightFootStepEvents = "";
            public float GeneratedStepEventsTimeOffset = 0.0f;

            public ADTransformMemory AlignTo = new ADTransformMemory();
            //public string alignToBoneName = "";
            //public Transform alignTo = null;
            public float AlignToBlend = 1f;
            public AnimationCurve AlignToEvaluate = AnimationCurve.Constant(0f, 1f, 1f);
            public float AlignRotationToBlend = 0f;
            public Vector3 AlignOffset = Vector3.zero;

            #endregion



            #region Utility Helper Properties


            public static IKSet CopyingFrom = null;

            public string GetName { get { return ID; } }
            public int GetIndex { get { return Index; } }
            public float GUIAlpha { get { if (Enabled == false) return 0.1f; if (Blend < 0.5f) return 0.2f + Blend; return 1f; } }



            public bool IsLegGroundingMode
            {
                get
                {
                    if (IKType == ADClipSettings_IK.IKSet.EIKType.FootIK)
                        if (LegMode == ADClipSettings_IK.IKSet.ELegMode.Grounding)
                            return true;

                    return false;
                }
            }


            internal void DrawHellFootDetectionMask(ADClipSettings_Main mainSet, ADArmatureLimb limb, float heelGroundedTreshold, float toesGroundedTreshold, float a1 = 1f, float a2 = 1f)
            {
                Color preC = Handles.color;
                Transform animT = mainSet.LatestAnimator.transform;
                Transform footT = limb.LastBone.T;


                Vector3 lowestYPos = animT.position + animT.up * FootDataAnalyze.LowestFootCoords.y;

                // Lowest guide
                Handles.color = new Color(preC.r, preC.g, preC.b, a1);

                Vector3 heelP = GetAnalysisHeelPoint(footT);
                Vector3 toesP = GetAnalysisToesPoint(footT, heelP);
                //Vector3 hell_toesPoint = Vector3.Lerp(heelP, toesP, 0.6f);

                // Toes and heel to lowest
                Handles.color = new Color(preC.r, preC.g, preC.b, a2 * 0.3f);
                Vector3 dPoint = heelP; dPoint.y = lowestYPos.y;
                //Handles.DrawDottedLine(dPoint, heelP, 2f);
                dPoint = toesP; dPoint.y = lowestYPos.y;

                Vector3 heelPT = GetAnalysisTreshHeelPoint(footT, heelGroundedTreshold);
                Vector3 toesPT = GetAnalysisTreshToesPoint(footT, toesGroundedTreshold);

                Handles.DrawDottedLine(heelPT, ChangeY(heelPT, lowestYPos.y), 2f);
                Handles.DrawDottedLine(toesPT, ChangeY(toesPT, lowestYPos.y), 2f);


                Handles.color = new Color(preC.r - 0.3f, preC.g, preC.b - 0.3f, a2 * 0.75f);

                // Guides for heel
                Handles.DrawLine(heelPT, footT.position);
                Handles.DrawLine(heelPT, heelP);
                // Guides for toes
                Handles.color = new Color(preC.r - 0.3f, preC.g, preC.b - 0.3f, a2 * 0.75f);
                Handles.DrawLine(toesPT, footT.position);
                Handles.DrawLine(toesPT, toesP);

                Handles.color = new Color(preC.r, preC.g, preC.b, a2 * 0.3f);

                // Toes and heel tresh points
                float refLen = FootDataAnalyze.GetRefScale(limb.Bones[1].T, footT);
                float treshLen = FootDataAnalyze.GetHeightTresholdScale(limb.Bones[1].T, footT, refLen);

                Handles.color = new Color(Handles.color.r, Handles.color.g, preC.b * 0.2f, a1 * 0.3f);
                dPoint = heelPT;

                // Define Debug Y Pos for foot grounding level
                dPoint.y = animT.position.y + (treshLen * animT.lossyScale.y * 1f) * heelGroundedTreshold;
                Handles.SphereHandleCap(0, dPoint, Quaternion.identity, treshLen * 0.75f, EventType.Repaint);
                Handles.DrawLine(dPoint + Vector3.forward * refLen * 2f, dPoint - Vector3.forward * refLen * 2f);


                dPoint = toesPT;
                dPoint.y = animT.position.y + (treshLen * 1.0f) * toesGroundedTreshold;
                Handles.SphereHandleCap(0, dPoint, Quaternion.identity, treshLen * 1f, EventType.Repaint);
                Handles.DrawLine(dPoint + Vector3.forward * refLen * 2f, dPoint - Vector3.forward * refLen * 2f);

                Handles.color = preC;

                #region Backup

                //Vector3 heelP = GetAnalysisHeelPoint(footT);
                ////heelP = footT.position;

                //// Heel
                //Handles.color = new Color(Handles.color.r, Handles.color.g, Handles.color.b, a1);
                //float treshLen = FootDataAnalyze.GetTresholdLength(limb.Bones[1].T, footT, heelGroundedTreshold);
                //Vector3 toesP = GetAnalysisToesPoint(footT, heelP);
                ////toesP = limb.LastBone.TrPoint(FootDataAnalyze._footToToes);

                //float refLimbLen = limb.GetCurrentLimbLength() * 0.22f;
                //Vector3 off = mainSet.LatestAnimator.transform.right * refLimbLen;

                //_b_hf_detect[0] = (heelP) + off;
                //_b_hf_detect[1] = (toesP) + off;
                //_b_hf_detect[2] = off + (toesP - footT.TransformVector(FootDataAnalyze._footLocalToGround) * treshLen);

                //// Toes
                //treshLen = FootDataAnalyze.GetTresholdLength(limb.Bones[1].T, footT, toesGroundedTreshold);
                //_b_hf_detect[3] = off + heelP - footT.TransformVector(FootDataAnalyze._footLocalToGround) * treshLen;
                //_b_hf_detect[4] = heelP + off;

                //Handles.color = new Color(Handles.color.r, Handles.color.g, Handles.color.b, a2);

                //Vector3 hell_toesPoint = Vector3.Lerp(_b_hf_detect[0], _b_hf_detect[1], 0.4f);
                //Vector3 hell_toesPoint2 = Vector3.Lerp(_b_hf_detect[2], _b_hf_detect[3], 0.4f);
                //Handles.DrawLine(hell_toesPoint, hell_toesPoint2);

                //_b_hf_detect[1] = hell_toesPoint;
                //_b_hf_detect[2] = hell_toesPoint2;
                //Handles.DrawAAPolyLine(2f, _b_hf_detect);

                #endregion

            }


            public bool WasAnalyzed
            {
                get
                {
                    return (FootDataAnalyze != null && FootDataAnalyze.analyzed);
                }
            }


            float clipLength = 1f;
            float clipFramerate = 30f;
            float clipKeyStep = 0.04f;

            #endregion


            #region Utility / Refresh Methods

            Vector3 ChangeY(Vector3 pos, float y)
            {
                Vector3 p = pos;
                pos.y = y;
                return pos;
            }


            public static void PasteValuesTo(IKSet from, IKSet to)
            {
                to.BlendEvaluation = AnimationDesignerWindow.CopyCurve(from.BlendEvaluation);
                to.MaxLegStretchEvaluation = AnimationDesignerWindow.CopyCurve(from.MaxLegStretchEvaluation);
                to.Blend = from.Blend;
                to.Enabled = from.Enabled;

                to.IKRotationBlend = from.IKRotationBlend;

                to.AlignTo = from.AlignTo != null ? from.AlignTo.Copy() : new ADTransformMemory();
                to.AlignToBlend = from.AlignToBlend;
                to.AlignToEvaluate = AnimationDesignerWindow.CopyCurve(from.AlignToEvaluate);
                to.AlignRotationToBlend = from.AlignRotationToBlend;
                to.AlignOffset = from.AlignOffset;

                if (to.OwnerSave) to.AlignTo.InitializeReference(to.OwnerSave);

                //to.IKType = from.IKType;
                to.UpdateOrder = from.UpdateOrder;

                to.IKPosOffMul = from.IKPosOffMul;
                to.IKPosOffEvaluate = from.IKPosOffEvaluate;
                to.IKPositionOffset = from.IKPositionOffset;
                to.CopyStillPositionBlendsFrom(from);
                to.IKStillWorldPos = from.IKStillWorldPos;
                to.IKStillWorldRot = from.IKStillWorldRot;
                to.IKPosStillEvaluate = from.IKPosStillEvaluate;
                to.IKStillPosition = from.IKStillPosition;
                to.IKPosYOriginal = from.IKPosYOriginal;
                to.IKRotOffMul = from.IKRotOffMul;
                to.IKRotOffEvaluate = from.IKRotOffEvaluate;
                to.IKRotationOffset = from.IKRotationOffset;
                to.IKRotStillMul = from.IKRotStillMul;
                to.IKRotStillEvaluate = from.IKRotStillEvaluate;
                to.IKStillRotation = from.IKStillRotation;
                to.IKHintOffset = from.IKHintOffset;
                to.UseGroundedFeet = from.UseGroundedFeet;

                to.FloorGroundedOffset = from.FloorGroundedOffset;
                to.GenerateFootStepEvents = from.GenerateFootStepEvents;
                to.GenerateRightFootStepEvents = from.GenerateRightFootStepEvents;
                to.GeneratedStepEventsTimeOffset = from.GeneratedStepEventsTimeOffset;
                to.FlatFeetPriority = from.FlatFeetPriority;
                to.FlatFeetBodyAlignment = from.FlatFeetBodyAlignment;
                to.GroundedBodyAlignment = from.GroundedBodyAlignment;
                to.FloorGroundingAnalyzeMode = from.FloorGroundingAnalyzeMode;
                to.ExportGroundingCurve = from.ExportGroundingCurve;

                to.GenerateFootGroundCurve = from.GenerateFootGroundCurve;

                to.ChainSmoothing = from.ChainSmoothing;

                PasteGroundingValuesTo(from, to);

            }

            public static void PasteGroundingValuesTo(IKSet from, IKSet to)
            {
                if (from == to) return;
                if (to.UseFeet != from.UseFeet) to.requestReinitialize = true;

                to.FloorGroundedOffset = from.FloorGroundedOffset;
                to.FloorGroundingAnalyzeMode = from.FloorGroundingAnalyzeMode;
                to.GenerateFootStepEvents = from.GenerateFootStepEvents;
                to.GenerateRightFootStepEvents = from.GenerateRightFootStepEvents;
                to.GeneratedStepEventsTimeOffset = from.GeneratedStepEventsTimeOffset;
                to.FlatFeetPriority = from.FlatFeetPriority;
                to.FlatFeetBodyAlignment = from.FlatFeetBodyAlignment;
                to.GroundedBodyAlignment = from.GroundedBodyAlignment;
                to.FlatFeetBodyAlignmentEvaluation = AnimationDesignerWindow.CopyCurve(from.FlatFeetBodyAlignmentEvaluation);
                to.MaxLegStretchEvaluation = AnimationDesignerWindow.CopyCurve(from.MaxLegStretchEvaluation);
                to.FootSnapToLatestGrounded = from.FootSnapToLatestGrounded;
                to.FootSnapToLatestGroundedEvaluation = AnimationDesignerWindow.CopyCurve(from.FootSnapToLatestGroundedEvaluation);
                to.FootSnapToGrFrameOffset = from.FootSnapToGrFrameOffset;
                to.FootSnapToGrFrameOffsetEvaluation = AnimationDesignerWindow.CopyCurve(from.FootSnapToGrFrameOffsetEvaluation);
                to.UseFootRotationMapping = from.UseFootRotationMapping;

                to.IKRotationOffset = from.IKRotationOffset;
                to.FixedAxisRotation = from.FixedAxisRotation;
                to.IKPositionOffset = from.IKPositionOffset;
                to.IKPosOffMul = from.IKPosOffMul;
                to.IKRotOffMul = from.IKRotOffMul;
                to.IKWhenGroundedPositionOffset = from.IKWhenGroundedPositionOffset;
                to.IKWhenGroundedPosOffMul = from.IKWhenGroundedPosOffMul;
                to.IKWhenUngroundedPositionOffset = from.IKWhenUngroundedPositionOffset;
                to.IKWhenUngroundedPosOffMul = from.IKWhenUngroundedPosOffMul;
                to.IKPosOffEvaluate = AnimationDesignerWindow.CopyCurve(from.IKPosOffEvaluate);
                to.IKRotOffEvaluate = AnimationDesignerWindow.CopyCurve(from.IKRotOffEvaluate);
                to.IKWhenGroundedPosOffEvaluate = AnimationDesignerWindow.CopyCurve(from.IKWhenGroundedPosOffEvaluate);
                to.IKWhenUngroundedPosOffEvaluate = AnimationDesignerWindow.CopyCurve(from.IKWhenUngroundedPosOffEvaluate);


                to.LegMode = from.LegMode;
                to.LegGrounding = from.LegGrounding;
                to.HeelGroundedTreshold = from.HeelGroundedTreshold;
                to.ToesGroundedTreshold = from.ToesGroundedTreshold;
                to.HoldOnGround = from.HoldOnGround;
                to.FootGroundBlendDuration = from.FootGroundBlendDuration;
                to.MaxLegStretch = from.MaxLegStretch;
                to.UseFeet = from.UseFeet;
                to.MaintainToesStep = from.MaintainToesStep;
                to.GroundLater = from.GroundLater;
                to.UnGroundLater = from.UnGroundLater;
                to.LegGrounding = from.LegGrounding;

                to.FootSwingsMultiply = from.FootSwingsMultiply;
                to.FootRaiseMultiply = from.FootRaiseMultiply;
                to.FootMildMotionX = from.FootMildMotionX;
                to.FootMildMotionZ = from.FootMildMotionZ;
                to.FootLinearize = from.FootLinearize;
                to.FootLinearizeSpeedMul = from.FootLinearizeSpeedMul;
                to.FootLinearStartAdjust = from.FootLinearStartAdjust;
                to.FootLinearEndAdjust = from.FootLinearEndAdjust;
                to.HoldXPosWhenGrounded = from.HoldXPosWhenGrounded;
                to.HoldZPosWhenGrounded = from.HoldZPosWhenGrounded;
                to.UseGroundedFeet = from.UseGroundedFeet;
            }

            [System.NonSerialized] AnimationDesignerSave OwnerSave;

            public void RefreshMod(AnimationDesignerSave save, ADClipSettings_Main main)
            {
                OwnerSave = save;
                if (main == null) return;
                if (main.settingsForClip == null) return;

                clipLength = main.settingsForClip.length;
                clipFramerate = main.settingsForClip.frameRate;
                clipKeyStep = 1f / clipFramerate;

                if (AlignTo == null) AlignTo = new ADTransformMemory();
                AlignTo.InitializeReference(save);
                AlignTo.DisplayName = "Align To:";

                //if (alignToBoneName != "")
                //{
                //    if (alignTo == null || alignTo.name != alignToBoneName)
                //    {
                //        alignTo = save.GetBoneByName(alignToBoneName);
                //    }
                //}

                refToMainSet = main;
            }

            public float SecToProgr(float sec)
            {
                return ADClipSettings_Main.SecondsToProgress(sec, clipLength);
            }


            #endregion



            #region GUI Related


            bool ikSetupFoldout = false;
            bool ikCoordsFoldout = false;
            bool ikRotsFoldout = false;
            bool ikAnalyzeExtraFoldot = false;
            static bool mainSetFoldout = false;
            bool displayGrInfo = false;

            static bool ikMainGroundFoldout = false;

            //string selectorHelperId = "";

            bool grIkSwingsFoldout = true;
            bool grIkOffsFoldout = false;

            bool grIkOffsConstFoldout = false;
            bool grIkOffsWhenGrFoldout = false;
            bool grIkOffsWhenUngrFoldout = false;

            [SerializeField] bool syncGrLegIKSettingsToOtherLegs = false;

            internal bool requestReinitialize = false;


            internal void DrawTopGUI(string title, float progr)
            {
                EditorGUILayout.BeginHorizontal();

                Enabled = EditorGUILayout.Toggle(Enabled, GUILayout.Width(24));

                if (!string.IsNullOrEmpty(title))
                {
                    EditorGUILayout.LabelField(title + " : Inverse Kinematics (IK)", ADGUIResources.HeaderStyle);
                }

                EditorGUILayout.EndHorizontal();

                GUILayout.Space(5);

                if (!Enabled) GUI.enabled = false;

                if (blendCurveEditor == null) blendCurveEditor = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };

                if (blendCurveEditor.ViewMode == ADInlineCurveEditor.EViewMode.Default)
                {
                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref Blend, new GUIContent("IK Blend:"), ghostMultiplier: BlendEvaluation.EvaluateWithTimeOffset(progr));
                }

                AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;
                float snap = owner && owner.KeyframeMode ? owner.NormalizedKeyframeInterval : 0f;
                UnityEngine.Object undoTarget = owner && owner.EnableUndo ? owner.S : null;

                bool blendChanged;

                if (blendCurveEditor.ViewMode == ADInlineCurveEditor.EViewMode.Inline)
                {
                    blendChanged = ADInlineCurveEditor.DrawFloatField(ref Blend, ref BlendEvaluation, blendCurveEditor, new GUIContent("IK Blend:"), new Rect(0f, 0f, 1f, 1f), progr, undoTarget, owner, percentage: true);
                }
                else
                {
                    blendChanged = ADInlineCurveEditor.DrawField(ref BlendEvaluation, blendCurveEditor, new GUIContent("Blend Along Clip Time"), new Rect(0f, 0f, 1f, 1f), progr, snap, false, undoTarget, owner, owner ? (Action<float>)owner.PreviewAnimationProgress : null, labelWidth: 150f);
                }

                if (blendChanged)
                {
                    if (owner && owner.S) owner.S._SetDirty();

                    if (owner)
                    {
                        owner.SampleCurrentAnimation();
                        owner.Repaint();
                    }

                    SceneView.RepaintAll();
                }


                GUI.enabled = true;
            }


            private void DrawUseFeet(ADArmatureLimb limb, AnimationDesignerSave save)
            {
                EditorGUILayout.BeginHorizontal();
                SetUseFeet(EditorGUILayout.Toggle(new GUIContent("Use Feet", "Use the detected toes bone to extend leg reach by smoothly lifting the heel when Max Leg Stretch is exceeded."), UseFeet), save);

                bool previousFeetEnabled = GUI.enabled;

                GUI.enabled = previousFeetEnabled && UseFeet;
                EditorGUI.BeginChangeCheck();
                Transform feetBone = (Transform)EditorGUILayout.ObjectField(limb.GetIKFeetBone(), typeof(Transform), true);

                if (EditorGUI.EndChangeCheck())
                {
                    bool valid = feetBone == null;

                    if (feetBone && limb.Bones.Count == 3 && limb.Bones[2].T)
                        valid = feetBone != limb.Bones[2].T && feetBone.IsChildOf(limb.Bones[2].T);

                    if (valid)
                    {
                        Undo.RecordObject(save, "Change rig feet bone");
                        limb.SetIKFeetBoneOverride(feetBone);
                        requestReinitialize = true;
                        save._SetDirty();
                    }
                    else
                    {
                        Debug.LogWarning("Use Feet requires an extension/toes bone below this leg's ankle, not the ankle itself or a bone from another leg.");
                    }
                }

                if (limb.HasIKFeetBoneOverride)
                {
                    if (GUILayout.Button(new GUIContent("Auto", "Clear the rig-wide override and detect the feet bone automatically."), GUILayout.Width(40f)))
                    {
                        Undo.RecordObject(save, "Reset rig feet bone");
                        limb.SetIKFeetBoneOverride(null);
                        requestReinitialize = true;
                        save._SetDirty();
                    }
                }

                GUI.enabled = previousFeetEnabled;
                EditorGUILayout.EndHorizontal();
            }

            private void SetUseFeet(bool enabled, AnimationDesignerSave save)
            {
                if (UseFeet == enabled) return;

                Undo.RecordObject(save, "Toggle Use Feet");
                UseFeet = enabled;
                requestReinitialize = true;

                save._SetDirty();
            }

            internal void DrawParamsGUI(float animProgr, ADArmatureLimb limb, ADClipSettings_Main clipMain, AnimationDesignerSave save, ADClipSettings_IK ikSets)
            {
                if (refToMainSet == null) refToMainSet = clipMain;

                if (!Enabled) GUI.enabled = false;
                Color preC = GUI.color;
                Color preBC = GUI.backgroundColor;

                ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 15, 0.975f);

                #region Lately Adjusted Switches

                if (IKPositionOffset == Vector3.zero)
                {
                    if (IKPosStillMul > 0.01f)
                        if (IKStillPosition.sqrMagnitude > 0.0001f)
                            LatelyAdjusted = EWasAdjusted.Still;
                }

                if (IKPosOffMul < 0.01f)
                {
                    if (IKPosStillMul > 0.01f)
                    { LatelyAdjusted = EWasAdjusted.Still; }
                }


                if (UseMultiStillPoints) LatelyAdjusted = EWasAdjusted.Offset;

                #endregion


                #region IK Setup Mode


                Texture2D ikIcon = AnimationDesignerWindow.Tex_Leg;
                if (IKType == EIKType.ArmIK) ikIcon = AnimationDesignerWindow.Tex_Arm;
                else if (IKType == EIKType.ChainIK) ikIcon = AnimationDesignerWindow.Tex_Chain;


                GUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(new GUIContent("  " + ADGUIResources.GetFoldSimbol(ikSetupFoldout, 10, "►") + "  IK Setup", ikIcon), ADGUIResources.FoldStyle, GUILayout.Height(22))) ikSetupFoldout = !ikSetupFoldout;

                IKType = (EIKType)EditorGUILayout.EnumPopup(IKType);

                if (IKType == EIKType.FootIK)
                {
                    GUILayout.Space(6);
                    float previousLabelWidth = EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth = 86;
                    LegMode = (ELegMode)EditorGUILayout.EnumPopup("Foot IK Mode:", LegMode, GUILayout.Width(170));
                    EditorGUIUtility.labelWidth = previousLabelWidth;
                }

                EditorGUILayout.EndHorizontal();

                if (ikSetupFoldout)
                {

                    GUILayout.Space(6);
                    EditorGUILayout.BeginHorizontal();
                    EditorGUIUtility.labelWidth = 84;


                    //IKType = (EIKType)EditorGUILayout.EnumPopup(new GUIContent("   IK Algorithm:", "Algorithm used for computing IK.\nChain IK is dedicated for limbs with more than 3 bones."), IKType);
                    //GUILayout.Space(6);
                    //UpdateOrder = (EOrder)EditorGUILayout.EnumPopup(new GUIContent("Update Order:", "Overriding will make IK position more stiff and in-place, executing before elasticness will allow elasticness applying it's effect over IK position"), UpdateOrder);

                    EditorGUIUtility.labelWidth = 0;
                    EditorGUILayout.EndHorizontal();


                    #region Check Limb Count Correctness

                    if (IKType == EIKType.ArmIK)
                    {
                        if (limb.Bones.Count != 4)
                        {
                            GUILayout.Space(4);
                            EditorGUILayout.HelpBox("Arm IK requires limb with 4 bones to work!", MessageType.Warning);
                            GUILayout.Space(4);
                        }
                    }
                    else if (IKType == EIKType.FootIK)
                    {
                        if (limb.Bones.Count != 3)
                        {
                            GUILayout.Space(4);
                            EditorGUILayout.HelpBox("Foot IK requires limb with 3 bones to work!", MessageType.Warning);
                            GUILayout.Space(4);
                        }
                    }
                    else if (IKType == EIKType.ChainIK)
                    {
                        if (limb.Bones.Count <= 2)
                        {
                            GUILayout.Space(4);
                            EditorGUILayout.HelpBox("Chain IK requires limb with more than 2 bones to work!", MessageType.Warning);
                            GUILayout.Space(4);
                        }
                    }

                    #endregion


                    if (IKType == EIKType.ChainIK || (IKType == EIKType.FootIK && LegMode == ELegMode.Grounding))
                    {
                        GUILayout.Space(8);
                        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                        EditorGUILayout.LabelField("Foot/Chain IK Requires correctly set T-Pose!\nMake sure it's set correctly under the Top Tab (click on the displayed object name)", EditorStyles.centeredGreyMiniLabel, GUILayout.Height(26));
                        EditorGUILayout.EndVertical();

                        if (IKType == EIKType.ChainIK)
                        {
                            GUILayout.Space(4);
                            AnimationDesignerWindow.GUIDrawFloatPercentage(ref ChainSmoothing, new GUIContent("Chain Smoothing: "));
                        }
                    }

                    GUILayout.Space(4);
                    if (requestReinitialize) GUI.color = new Color(0.6f, 0.6f, 0.6f, 1f);
                    if (GUILayout.Button(new GUIContent("Re-Initialize IK Processor", "Should be called after correcting T-Pose of the model or after changing Limb bones hierarchy"))) { requestReinitialize = true; }
                    GUI.color = preC;

                    if (IKType == EIKType.FootIK || IKType == EIKType.ArmIK)
                    {
                        // IK Auto-Hint Mode
                        GUILayout.Space(4);
                        EditorGUILayout.BeginHorizontal();
                        AutoHintMode = (EIKAutoHintMode)EditorGUILayout.EnumPopup(new GUIContent("Auto Hint Mode:", "Auto Hint mode for Knee/Elbow rotation"), AutoHintMode);
                        if (IKHintOffset == Vector3.zero) EditorGUILayout.HelpBox("Different effect when using Hint Offset value", MessageType.None);
                        EditorGUILayout.EndHorizontal();

                        if (IKType == EIKType.FootIK)
                            ThighOffset = ADFields.Vector3Field(new GUIContent("Thigh Offset:", "If thigh bone seems to be rotated in comparison to original animation, you should be able to fix it with this parameter"), ThighOffset);
                        else if (IKType == EIKType.ArmIK)
                            ThighOffset = ADFields.Vector3Field(new GUIContent("Upperarm Offset:", "If upperarm bone seems to be rotated in comparison to original animation, you should be able to fix it with this parameter"), ThighOffset);
                    
                        
                    }

                    GUILayout.Space(6);

                    if (UseAlternateExecutionIndex == false)
                    {
                        if (GUILayout.Button("Enable Alternate Execution Order", GUILayout.Width(280)))
                        {
                            UseAlternateExecutionIndex = true;
                            AlternateExecutionIndex = -1;
                            save._SetDirty();
                        }
                    }
                    else
                    {
                        EditorGUILayout.BeginHorizontal();

                        EditorGUI.BeginChangeCheck();
                        AlternateExecutionIndex = EditorGUILayout.IntSlider("Execution Order: ", AlternateExecutionIndex, -1, save.Limbs.Count);

                        if (GUILayout.Button("Restore Order"))
                        {
                            UseAlternateExecutionIndex = false;
                            AlternateExecutionIndex = -2;
                        }

                        if (EditorGUI.EndChangeCheck()) save._SetDirty();

                        EditorGUILayout.EndHorizontal();
                    }

                    GUILayout.Space(6);
                }

                EditorGUILayout.EndVertical();

                #endregion


                #region Leg Grounding GUI

                if (!UseFeet && IsLegGroundingMode)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.HelpBox("Consider enabling Use Feet for more natural foot orientation and toe contact when grounding.", MessageType.Info);

                    if (GUILayout.Button("Enable IK Feet", GUILayout.Width(100f), GUILayout.Height(38f)))
                    {
                        Undo.RecordObject(save, "Enable IK Feet");
                        UseFeet = true;
                        requestReinitialize = true;
                        GUI.changed = true;

                        save._SetDirty();
                    }

                    EditorGUILayout.EndHorizontal();
                }


                if (IKType == EIKType.FootIK && LegMode == ELegMode.Grounding)
                {
                    if (limb != null) LatestLimbName = limb.GetName;

                    GUILayout.Space(10);
                    EditorGUIUtility.labelWidth = 160;
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Label("View IK Grounding Stage:", GUILayout.Width(160f));

                    if (GUILayout.Toggle(LegGrounding == ELegGroundingView.Analyze, "Analyze", EditorStyles.miniButtonLeft)) LegGrounding = ELegGroundingView.Analyze;

                    if (LegGrounding != ELegGroundingView.Processing && WasAnalyzed) GUI.backgroundColor = new Color(0.85f, 1f, 0.85f, 1f);
                    if (GUILayout.Toggle(LegGrounding == ELegGroundingView.Processing, "Processing", EditorStyles.miniButtonRight)) LegGrounding = ELegGroundingView.Processing;
                    GUI.backgroundColor = Color.white;

                    if (displayGrInfo) GUI.color = Color.white * 0.6f;
                    if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Info), ADGUIResources.ButtonStyle, GUILayout.Width(24), GUILayout.Height(18))) displayGrInfo = !displayGrInfo;
                    if (displayGrInfo) GUI.color = preC;

                    EditorGUILayout.EndHorizontal();
                    EditorGUIUtility.labelWidth = 0;


                    #region Info Display

                    if (displayGrInfo)
                    {
                        if (LegGrounding == ELegGroundingView.Analyze)
                        {
                            EditorGUILayout.HelpBox("Prepare settings for algorithm which will analyze source animation in order to collect useful data and detect foot touching ground moments, then use it for foot animation correction in the 'Processing' stage.", MessageType.Info);
                        }
                        else
                        {
                            EditorGUILayout.HelpBox("Using data gathered during 'Analyze' stage for applying active foot animation correction with parameters below.", MessageType.Info);
                        }
                    }

                    #endregion


                    GUILayout.Space(7);


                    #region Grounding GUI Panels

                    EditorGUILayout.BeginVertical(ADGUIResources.ViewBoxStyle);
                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxBlankStyle);

                    if (LegGrounding == ELegGroundingView.Analyze)
                    {

                        if (Event.current.rawType == EventType.MouseDrag) groundingLastDragTime = EditorApplication.timeSinceStartup;

                        #region Analyze View

                        if (SceneView.lastActiveSceneView != null)
                            if (SceneView.lastActiveSceneView.camera != null)
                            {
                                GUILayout.Space(3);
                                if (SceneView.lastActiveSceneView.camera.orthographic)
                                {
                                    if (AnimationDesignerWindow.ContainsProjectFileSave())
                                        if (GUILayout.Button(new GUIContent("  Switch Camera Back to Perspective", EditorGUIUtility.IconContent("Camera Icon").image), GUILayout.Height(22)))
                                        {
                                            SceneView.lastActiveSceneView.orthographic = false;
                                        }
                                }
                                else
                                {
                                    EditorGUILayout.HelpBox("It's easier to analyze with Scene Isometric Camera", MessageType.None);

                                    if (AnimationDesignerWindow.ContainsProjectFileSave())
                                        if (GUILayout.Button(new GUIContent(" Switch Scene Camera to Isometric", EditorGUIUtility.IconContent("Camera Icon").image), GUILayout.Height(22)))
                                        {
                                            SceneView.lastActiveSceneView.orthographic = true;
                                            Transform refT = refToMainSet.LatestAnimator.transform;
                                            float refScale = save.ScaleRef;
                                            SceneView.lastActiveSceneView.pivot = refT.TransformPoint(Vector3.right * 0.5f + Vector3.up * refScale * 0.2f) * (refScale) * 0.5f;
                                            SceneView.lastActiveSceneView.rotation = Quaternion.LookRotation(-refT.TransformPoint(Vector3.right));
                                            if (save.EditorOwner) save.EditorOwner.FrameTarget(refToMainSet.LatestAnimator.gameObject);
                                        }

                                }
                            }


                        GUILayout.Space(5);
                        EditorGUILayout.HelpBox("During 'Analyze' foot IK is disabled - you see source animation. Switch to 'Processing' to see and tweak the foot IK effect.", MessageType.Info);
                        GUILayout.Space(5);

                        EditorGUILayout.BeginHorizontal();
                        SyncFootIKToggle(save, limb, ikSets);

                        if (save.EditorOwner) save.EditorOwner.DrawOtherGroundingLegButton(save, limb, ikSets);

                        EditorGUILayout.EndHorizontal();
                        GUILayout.Space(3);

                        EditorGUIUtility.labelWidth = 160;
                        HeelGroundedTreshold = ADFields.Slider("Heel Grounding Threshold", HeelGroundedTreshold, -2f, 1f);
                        ToesGroundedTreshold = ADFields.Slider("Toes Grounding Threshold ", ToesGroundedTreshold, -2f, 2f);
                        //GUILayout.Space(4);
                        //HoldOnGround = EditorGUILayout.Slider("Hold On Ground", HoldOnGround, 0f, 0.25f);
                        GUILayout.Space(6);


                        if (FootDataAnalyze != null && FootDataAnalyze.analyzed)
                        {
                            DrawGroundingCurveGUI(save, animProgr);
                        }

                        GUILayout.Space(3);
                        EditorGUILayout.BeginHorizontal();
                        FloorGroundingAnalyzeMode = (ADLegAnimationClipMotion.EAnalyzeMode)EditorGUILayout.EnumPopup("Analyze Mode", FloorGroundingAnalyzeMode);

                        Color previousRefreshColor = GUI.backgroundColor;

                        bool animateRefresh = autoAnalyzeGrounding && groundingRefreshPending;

                        if (autoAnalyzeGrounding) GUI.backgroundColor = Color.green;
                        if (GUILayout.Button(new GUIContent(animateRefresh ? null : ADGUIResources.Tex_Refresh, "Automatically re-analyze when grounding analysis settings change"), ADGUIResources.ButtonStyle, ADInspectorGUI._button_w20h18)) autoAnalyzeGrounding = !autoAnalyzeGrounding;
                        GUI.backgroundColor = previousRefreshColor;

                        if (animateRefresh && Event.current.type == EventType.Repaint)
                        {
                            Rect iconRect = GUILayoutUtility.GetLastRect();
                            iconRect = new Rect(iconRect.center.x - 6f, iconRect.center.y - 6f, 12f, 12f);
                            Matrix4x4 previousMatrix = GUI.matrix;

                            GUIUtility.RotateAroundPivot((float)(EditorApplication.timeSinceStartup * 360d % 360d), iconRect.center);
                            GUI.DrawTexture(iconRect, ADGUIResources.Tex_Refresh, ScaleMode.ScaleToFit);
                            GUI.matrix = previousMatrix;
                        }

                        EditorGUILayout.EndHorizontal();

                        if (FloorGroundingAnalyzeMode == ADLegAnimationClipMotion.EAnalyzeMode.FeetFlatPriority)
                        {
                            FlatFeetPriority = ADFields.Slider("Flat Feet Priority", FlatFeetPriority, 0f, 1f);
                        }

                        bool changed = false;

                        if (FootDataAnalyze != null)
                        {
                            if (HeelGroundedTreshold != FootDataAnalyze._latestHeelTesh) changed = true;
                            if (ToesGroundedTreshold != FootDataAnalyze._latestToesTesh) changed = true;
                            if (HoldOnGround != FootDataAnalyze._latestHoldOnGround) changed = true;
                            if (FloorGroundedOffset != FootDataAnalyze._latestFloorOffset) changed = true;
                            if (FloorGroundingAnalyzeMode != FootDataAnalyze._latestAnalyzeMode) changed = true;
                            if (FlatFeetPriority != FootDataAnalyze._latestFlatFeetPriority) changed = true;
                        }

                        if (FootDataAnalyze == null || FootDataAnalyze.analyzed == false)
                        {
                            GUI.backgroundColor = Color.green;
                            if (GUILayout.Button(new GUIContent("  Analyze animation clip using settings above", ADGUIResources.Tex_Refresh))) { GenerateFootAnalyzeData(save, limb, clipMain.settingsForClip, ikSets, clipMain, HeelGroundedTreshold, ToesGroundedTreshold, HoldOnGround, clipMain.ResetRootPosition); }
                            GUI.backgroundColor = preBC;
                        }
                        else
                        {




                            if (changed && !autoAnalyzeGrounding)
                            {
                                GUI.backgroundColor = new Color(1f, 0.9f, 0.6f, 1f);
                                if (GUILayout.Button(new GUIContent("  Re-Analyze animation clip using settings above", ADGUIResources.Tex_Refresh))) { GenerateFootAnalyzeData(save, limb, clipMain.settingsForClip, ikSets, clipMain, HeelGroundedTreshold, ToesGroundedTreshold, HoldOnGround, clipMain.ResetRootPosition); }
                                GUI.backgroundColor = preBC;
                                EditorGUILayout.HelpBox("Analysis parameters changed: to see difference, hit button above", MessageType.None);
                            }
                        }

                        GUILayout.Space(4);

                        if (FootDataAnalyze == null || FootDataAnalyze.analyzed == false)
                        {
                            EditorGUILayout.HelpBox("Not analyzed yet!", MessageType.Warning);
                        }
                        else
                        {
                            if (changed == false)
                            {
                                EditorGUILayout.HelpBox("Analyze Report: Average Foot Forward Velocity On Ground = " + (-FootDataAnalyze.approximateFootPushDirection.z) + "  Sides: " + (FootDataAnalyze.approximateFootPushDirection.x) + "  Dominant Axis: " + (-FootDataAnalyze.approximateFootPushDirectionDominant), MessageType.None);
                                GUILayout.Space(4);
                            }

                            ADInspectorGUI.FoldHeaderStart(ref ikAnalyzeExtraFoldot, "Extra Operations", ADGUIResources.BGInBoxStyle);

                            if (ikAnalyzeExtraFoldot)
                            {

                                if (save.EditorOwner)
                                    if (save.EditorOwner.TargetClip)
                                    {
                                        GUILayout.Space(3);
                                        FloorGroundedOffset = ADFields.Slider("Grounding Floor Offset", FloorGroundedOffset, -0.1f, 0.1f);

                                        GUILayout.Space(3);

                                        if (GUILayout.Button(new GUIContent("Grounding Curves to Pelvis Motion", "Extracting all analyzed legs grounding curves to pelvis motion which can be modified under 'Main & Hips IK Settings for a Current Clip' foldout below")))
                                        {
                                            AnimationCurve syncCurves = new AnimationCurve();

                                            int samples = Mathf.RoundToInt(refToMainSet.SettingsForClip.length * refToMainSet.SettingsForClip.frameRate) + 1;
                                            float stepProgr = 1f / (float)(samples);

                                            for (int f = 0; f <= samples; f++)
                                            {
                                                float averageValue = 0f;
                                                float progr = f * stepProgr;

                                                for (int i = 0; i < save.Limbs.Count; i++)
                                                {
                                                    var set = ikSets.GetIKSettingsForLimb(save.Limbs[i], save);
                                                    if (set == null) continue;
                                                    if (set.IsLegGroundingMode == false) continue;
                                                    //set.syncGrLegIKSettingsToOtherLegs = false;
                                                    averageValue = Mathf.Lerp(averageValue, set.FootDataAnalyze.GroundingCurve.EvaluateWithTimeOffset(progr), 0.5f);
                                                }

                                                syncCurves.AddKey(progr, 1f - averageValue);
                                            }

                                            syncCurves = ADAnimationGenerateUtils.ReduceKeyframes(syncCurves, 0.05f);
                                            refToMainSet.PelvisOffsetYEvaluate = syncCurves;
                                        }

                                        GUILayout.Space(2);

                                        ExportGroundingCurve = EditorGUILayout.Toggle(new GUIContent("Export Grounding Curve", "It can be useful for developers programming procedural leg grounding algorithms"), ExportGroundingCurve);

                                        if (ExportGroundingCurve)
                                        {
                                            DrawGroundingAddParamsButton(this);
                                            //EditorGUILayout.HelpBox("Add '" + GetName + "-H' float variable to the animator to get values with this animation playing", MessageType.None);
                                            //if (GUI.Button(GUILayoutUtility.GetLastRect(), "", EditorStyles.label)) GUIUtility.systemCopyBuffer = GetName + "-H";
                                        }

                                        GUILayout.Space(2);
                                    }
                            }

                            GUILayout.EndVertical();
                        }



                        #endregion


                        if (autoAnalyzeGrounding && FootDataAnalyze != null && FootDataAnalyze.analyzed && Event.current.type == EventType.Repaint)
                        {
                            bool analysisChanged = HeelGroundedTreshold != FootDataAnalyze._latestHeelTesh
                                || ToesGroundedTreshold != FootDataAnalyze._latestToesTesh
                                || HoldOnGround != FootDataAnalyze._latestHoldOnGround
                                || FloorGroundedOffset != FootDataAnalyze._latestFloorOffset
                                || FloorGroundingAnalyzeMode != FootDataAnalyze._latestAnalyzeMode
                                || FlatFeetPriority != FootDataAnalyze._latestFlatFeetPriority;

                            groundingRefreshPending = analysisChanged;

                            if (analysisChanged)
                            {
                                bool dragSettled = GUIUtility.hotControl == 0 || EditorApplication.timeSinceStartup - groundingLastDragTime >= 0.3d;

                                bool fastAnalysis = groundingRefreshTimedClip == clipMain.settingsForClip && groundingRefreshImmediate;

                                if (fastAnalysis || dragSettled)
                                {
                                    groundingRefreshPending = false;
                                    GenerateFootAnalyzeData(save, limb, clipMain.settingsForClip, ikSets, clipMain, HeelGroundedTreshold, ToesGroundedTreshold, HoldOnGround, clipMain.ResetRootPosition);
                                }
                                else
                                {
                                    if (save.EditorOwner) save.EditorOwner.Repaint();
                                }
                            }
                        }

                        if (GUI.changed) SyncSettingsIfSwitched(save, limb, ikSets);

                    }
                    else if (LegGrounding == ELegGroundingView.Processing)
                    {

                        for (int i = 0; i < ikSets.LimbIKSetups.Count; i++)
                        {
                            if (ikSets.LimbIKSetups[i] == this) continue;
                            ikSets.LimbIKSetups[i].LegGrounding = ELegGroundingView.Processing;
                        }

                        #region Processing View

                        GUILayout.Space(3);
                        if (syncGrLegIKSettingsToOtherLegs) GUI.color = new Color(0.7f, 1f, 0.7f);

                        AnimationDesignerWindow.GUIDrawFloatSeconds("Ground IK Blend Duration", ref FootGroundBlendDuration, 0f, 0.3f, "sec", "How long should be transition from ungrounded to grounded state of the leg animation basing on the prepared grounding curve during analyze stage");

                        if (FlatFeetBodyAlignmentEvaluation == null || FlatFeetBodyAlignmentEvaluation.length == 0) FlatFeetBodyAlignmentEvaluation = AnimationCurve.Linear(0f, 1f, 1f, 1f);

                        bool flatAlignmentMode = FootDataAnalyze._latestAnalyzeMode == ADLegAnimationClipMotion.EAnalyzeMode.FeetFlatPriority;
                        float bodyAlignment = flatAlignmentMode ? FlatFeetBodyAlignment : GroundedBodyAlignment;

                        DrawParameterCurve(ref bodyAlignment, ref FlatFeetBodyAlignmentEvaluation, nameof(FlatFeetBodyAlignmentEvaluation), new GUIContent("Align Body To Floor", "Lower floating hips using the detected foot contacts, limited by the lowest supporting foot."), animProgr, sliderMin: 0f, sliderMax: 1f, curveWidth: 50);

                        if (flatAlignmentMode) FlatFeetBodyAlignment = bodyAlignment;
                        else GroundedBodyAlignment = bodyAlignment;

                        GUILayout.Space(4);

                        DrawParameterCurve(ref MaxLegStretch, ref MaxLegStretchEvaluation, nameof(MaxLegStretchEvaluation), new GUIContent("Max Leg Stretch", "At 1 the leg can fully straighten. With Use Feet, values above 1 add reach tolerance before the heel can lift."), animProgr, sliderMin: 0.5f, sliderMax: 1.1f, curveWidth: 50);
                        DrawUseFeet(limb, save);

                        if (UseFeet)
                        {
                            MaintainToesStep = ADFields.Slider(new GUIContent("Maintain Toes Step", "Preserve the source animation's raised heel while grounded, keeping toe support on the floor. 0 flattens the foot as before; 1 preserves toe steps. Requires a detected IK feet/toes bone."), MaintainToesStep, 0f, 1f);
                        }

                        SyncFootIKToggle(save, limb, ikSets);

                        ADInspectorGUI.DrawUILine(0.4f, 0.4f, 1, 10, 0.975f);

                        if (syncGrLegIKSettingsToOtherLegs) GUI.color = new Color(0.7f, 1f, 0.7f);
                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref HoldXPosWhenGrounded, new GUIContent("Hold X When Grounded", "Holding static, animation average X Position when foot is beign grounded, to remove foot sliding to sides when putting steps.\nIT SHOULD BE SET TO ZERO WHEN DESIGNING STRAFE WALK/RUN ANIMATIONS!"));
                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref HoldZPosWhenGrounded, new GUIContent("Hold Z When Grounded", "Holding static, animation average Z Position when foot is beign grounded, to remove foot sliding to sides when putting steps.\nIT SHOULD BE SET TO ZERO WHEN DESIGNING WALK/RUN FORWARD/BACKWARD ANIMATIONS!"));

                        Animator groundingAnimator = save.LatestAnimator.GetComponent<Animator>();
                        bool groundingRootMotion = groundingAnimator != null && groundingAnimator.applyRootMotion;

                        if (FootLinearize <= 0f) GUI.color = new Color(1f, 1f, 1f, preC.a * 0.6f);
                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref FootLinearize, new GUIContent("Linear Z Movement", "Constant local Z travel between touchdown and liftoff. Keeps X unchanged. Speed scales travel from the touchdown position."));

                        if (FootLinearize > 0f)
                        {
                            //FootLinearizeSpeedMul = EditorGUILayout.FloatField("Linear Speed Multiplier:", FootLinearizeSpeedMul);
                            FootLinearStartAdjust = ADFields.Vector3Field("Linear Start Adjust:", FootLinearStartAdjust);
                            if (FootLinearStartAdjust != Vector3.zero) FootLinearEndAdjust = ADFields.Vector3Field("Linear End Adjust:", FootLinearEndAdjust);
                            if (FootLinearizeSpeedMul < 0.1f) FootLinearizeSpeedMul = 1f; else if (FootLinearizeSpeedMul > 2f) FootLinearizeSpeedMul = 2f;
                        }

                        GUI.color = preC;

                        if (groundingRootMotion) DrawGroundContactLockGUI(animProgr);

                        GUILayout.Space(6);

                        if (syncGrLegIKSettingsToOtherLegs) GUI.color = new Color(0.7f, 1f, 0.7f);
                        ADInspectorGUI.FoldHeaderStart(ref grIkSwingsFoldout, " Leg Swing Animation Modify", ADGUIResources.BGInBoxStyle);

                        if (grIkSwingsFoldout)
                        {
                            GUILayout.Space(4);
                            AnimationDesignerWindow.GUIDrawFloatPercentage(ref FootSwingsMultiply, new GUIContent("Swings Blend", "Blend amount for all of three parameters below"));
                            GUILayout.Space(4);
                            FootRaiseMultiply = ADFields.Slider(new GUIContent("Foot Raise Multiply", "Increasing / decreasing slightly height of foots when legs is ungrounded"), FootRaiseMultiply, -1f, 2f);
                            FootMildMotionZ = ADFields.Slider(new GUIContent("Foot Mild Forward Swings", "Increasing / decreasing slightly forward/backward foot motion"), FootMildMotionZ, -0.5f, 1f);
                            FootMildMotionX = ADFields.Slider(new GUIContent("Foot Mild Sides Swings", "Increasing / decreasing slightly left/right side foot motion"), FootMildMotionX, -0.5f, 1f);
                            GUILayout.Space(4);
                        }

                        EditorGUILayout.EndVertical();

                        if (syncGrLegIKSettingsToOtherLegs) GUI.color = preC;

                        GUILayout.Space(6);

                        if (LegMode == ELegMode.Grounding)
                            ADInspectorGUI.FoldHeaderStart(ref grIkOffsFoldout, " Extra IK Offsets", ADGUIResources.BGInBoxStyle);
                        else
                            ADInspectorGUI.FoldHeaderStart(ref grIkOffsFoldout, " Extra IK Position Offsets", ADGUIResources.BGInBoxStyle);

                        if (grIkOffsFoldout)
                        {
                            GUILayout.Space(6);
                            ADInspectorGUI.FoldHeaderStart(ref grIkOffsConstFoldout, " Constant IK Offsets", ADGUIResources.BGInBoxStyle);
                            if (grIkOffsConstFoldout)
                            {
                                GUILayout.Space(4);
                                DrawIkBasicPositionOffsetsGUI(animProgr, ref IKPositionOffset, ref IKPosOffMul, ref IKPosOffEvaluate, "Knee", 24f);

                                DrawIkBasicRotationOffsetsGUI(animProgr, save);

                                GUILayout.Space(-3);
                                EditorGUIUtility.labelWidth = 190;
                                UseFootRotationMapping = EditorGUILayout.Toggle(new GUIContent("Align Foot Rotation To Ground", "Automatically mapping foot rotation to be aligned with ground, if it fails, you can disable it, but in 90% situations it should work correctly"), UseFootRotationMapping);
                                EditorGUIUtility.labelWidth = 0;
                                GUILayout.Space(6);
                            }
                            EditorGUILayout.EndVertical();



                            GUILayout.Space(8);
                            ADInspectorGUI.FoldHeaderStart(ref grIkOffsWhenGrFoldout, " When Grounded IK Offsets", ADGUIResources.BGInBoxStyle);
                            if (grIkOffsWhenGrFoldout)
                            {
                                GUILayout.Space(4);
                                DrawIkBasicPositionOffsetsGUI(animProgr, ref IKWhenGroundedPositionOffset, ref IKWhenGroundedPosOffMul, ref IKWhenGroundedPosOffEvaluate, "", 24f);
                                //DrawIkBasicRotationOffsetsGUI(ref IKWhenGroundedRotationOffset, ref IKWhenGroundedRotOffMul, ref IKWhenUngroundedRotOffEvaluate);

                                if (!groundingRootMotion)
                                {
                                    GUILayout.Space(2);
                                    DrawGroundContactLockGUI(animProgr);
                                    GUILayout.Space(4);
                                }

                                EditorGUIUtility.labelWidth = 170;
                                UseGroundedFeet = EditorGUILayout.Toggle(new GUIContent("Restore Toe/Child Rotations", "Transitioning leg child bones rotations to the T-Pose local rotation when foot is being grounded to solve rare case of feet animation when foot is on the ground"), UseGroundedFeet);
                                EditorGUIUtility.labelWidth = 0;
                                GUILayout.Space(4);
                            }
                            EditorGUILayout.EndVertical();



                            GUILayout.Space(8);
                            ADInspectorGUI.FoldHeaderStart(ref grIkOffsWhenUngrFoldout, " When Ungrounded IK Offsets", ADGUIResources.BGInBoxStyle);
                            if (grIkOffsWhenUngrFoldout)
                            {
                                GUILayout.Space(4);
                                DrawIkBasicPositionOffsetsGUI(animProgr, ref IKWhenUngroundedPositionOffset, ref IKWhenUngroundedPosOffMul, ref IKWhenUngroundedPosOffEvaluate, "", 24f);
                                //DrawIkBasicRotationOffsetsGUI(ref IKWhenUngroundedRotationOffset, ref IKWhenUngroundedRotOffMul, ref IKWhenUngroundedRotOffEvaluate);
                                GUILayout.Space(6);
                            }

                            EditorGUILayout.EndVertical();

                        }

                        EditorGUILayout.EndVertical();


                        if (FootDataAnalyze != null)
                        {
                            GUILayout.Space(6);

                            if (displayProcessingGroundingCurve == false)
                            {
                                if (GUILayout.Button("^ Quick View for Ground Contact Curve ^", EditorStyles.centeredGreyMiniLabel))
                                {
                                    displayProcessingGroundingCurve = true;

                                    if (groundingCurveEditor == null) groundingCurveEditor = new ADInlineCurveEditor.FieldState();

                                    groundingCurveEditor.ViewMode = ADInlineCurveEditor.EViewMode.Inline;
                                }
                            }
                            else
                            {
                                if (GUILayout.Button(" Quick View for Ground Contact Curve ", EditorStyles.centeredGreyMiniLabel)) displayProcessingGroundingCurve = !displayProcessingGroundingCurve;
                                DrawGroundingCurveGUI(save, animProgr);

                            }
                        }



                        //GUILayout.Space(9);
                        //EditorGUILayout.LabelField("TODO: Impulse for Spring On Grounded", EditorStyles.centeredGreyMiniLabel);


                        #endregion

                        if (GUI.changed) SyncSettingsIfSwitched(save, limb, ikSets);

                    }


                    EditorGUILayout.EndVertical();
                    EditorGUILayout.EndVertical();


                    #endregion



                    GUILayout.Space(5);

                    EditorGUIUtility.labelWidth = 170;
                    //GenerateFootGroundCurve = EditorGUILayout.Toggle(new GUIContent("Export Foot Grounding Height Curve:", "Including foot height animation curve (analyze tab - Grounding Curve) during generating clip file with name of the limb. ('" + limb.GetName + "')"), GenerateFootGroundCurve);

                    float previousEventLabelWidth = EditorGUIUtility.labelWidth;
                    EditorGUILayout.BeginHorizontal();
                    GenerateFootStepEvents = EditorGUILayout.TextField(new GUIContent("Generate foot-step events:", "[Left empty to not use this feature]\nGenerating footstep events in animation clip basing on the 'Grounding' curve from the Analyze Tab.\nYou can check this events when you double-click on the generated AnimationClip file in the project browser."), GenerateFootStepEvents);

                    if (!string.IsNullOrEmpty(GenerateFootStepEvents))
                    {
                        GUILayout.Space(6);
                        EditorGUIUtility.labelWidth = 42f;
                        GenerateRightFootStepEvents = EditorGUILayout.TextField(new GUIContent("Right:", "Optional right-foot event name. Filling this field splits events into left/right legs: the first name is used for the left leg, this name for the right leg. Leave empty to use the first name for both. Each event carries normalized step height in floatParameter."), GenerateRightFootStepEvents);
                    }

                    EditorGUILayout.EndHorizontal();
                    EditorGUIUtility.labelWidth = previousEventLabelWidth;
                    EditorGUIUtility.labelWidth = 0;

                    if (string.IsNullOrEmpty(GenerateFootStepEvents) == false)
                    {
                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Space(16);
                        EditorGUILayout.LabelField("Events Time Offset:", GUILayout.Width(124));
                        GeneratedStepEventsTimeOffset = GUILayout.HorizontalSlider(GeneratedStepEventsTimeOffset, -0.2f, 0.2f);
                        GUILayout.Space(6);
                        EditorGUILayout.LabelField(System.Math.Round(GeneratedStepEventsTimeOffset, 2) + " sec", GUILayout.Width(60));
                        EditorGUILayout.EndHorizontal();
                    }

                    if (GUI.changed) SyncSettingsIfSwitched(save, limb, ikSets);

                    ikSets.DrawHipsAutoMotion();
                    GUILayout.Space(2);
                }

                #endregion

                else
                {

                    #region Basic IK Position / Rotation Settings


                    if (IKType == EIKType.ArmIK)
                    {
                        GUILayout.Space(10);
                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref ShoulderBlend, new GUIContent("   IK Shoulders Blend:", ADGUIResources.Tex_Default, "When ik target position is too far, shoulders rotation can be triggered to ease reaching far elements animation."));
                        GUILayout.Space(4);

                        EditorGUIUtility.labelWidth = 114;
                        DrawParameterCurve(ref MaxLegStretch, ref MaxLegStretchEvaluation, nameof(MaxLegStretchEvaluation), new GUIContent("Max Arm Stretch:", "Limiting maximum arm limb stretch, so it will never snap to totally straight pose."), animProgr, sliderMin: 0.5f, sliderMax: 1.1f, curveWidth: 50);
                        EditorGUIUtility.labelWidth = 0;
                        GUILayout.Space(4);
                    }
                    else if (IKType == EIKType.FootIK)
                    {
                        GUILayout.Space(4);
                        DrawParameterCurve(ref MaxLegStretch, ref MaxLegStretchEvaluation, nameof(MaxLegStretchEvaluation), new GUIContent("Max Leg Stretch"), animProgr, sliderMin: 0.5f, sliderMax: 1.1f, curveWidth: 50);
                        DrawUseFeet(limb, save);
                        GUILayout.Space(4);


                        if (ExportGroundingCurve)
                        {
                            DrawGroundingAddParamsButton(this);
                        }
                    }

                    GUILayout.Space(6);

                    save.EditorOwner.DrawIKModifyHeader(ref ikCoordsFoldout, false, ikSets, this, limb);

                    if (ikCoordsFoldout)
                    {
                        GUILayout.Space(4);

                        string hintTitle = "";
                        if (IKType == EIKType.ArmIK) hintTitle = "Elbow"; else if (IKType == EIKType.FootIK) hintTitle = "Knee";
                        DrawIkBasicPositionOffsetsGUI(animProgr, ref IKPositionOffset, ref IKPosOffMul, ref IKPosOffEvaluate, hintTitle);

                        EditorGUILayout.BeginHorizontal();


                        if (UseMultiStillPoints) GUI.backgroundColor = new Color(0.5f, 0.5f, 0.5f, 1f);
                        if (GUILayout.Button(ADGUIResources.FindIcon("ADPackage/AD_Snap"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                        {
                            if (save.EditorOwner.EnableUndo) Undo.RecordObject(save, "Toggle Multi-Still Points");

                            ToggleMultiStillPoints();
                            save._SetDirty();
                        }
                        GUI.backgroundColor = preBC;

                        if (UseMultiStillPoints)
                        {
                            if (MultiStillPoints == null) MultiStillPoints = new List<StillPoint>();
                            EditorGUILayout.LabelField("Multi-Still Points Mode", EditorStyles.centeredGreyMiniLabel);
                            GUI.backgroundColor = new Color(0.7f, 1f, 0.7f, 1f);

                            if (MultiStillPoints.Count == 0)
                            {
                                if (GUILayout.Button("+ Add Point", ADGUIResources.ButtonStyle, GUILayout.Width(78), GUILayout.Height(19)))
                                {
                                    StillPoint p = new StillPoint(animProgr, GatherStillPosition(limb.LastBone.T), CaptureStillRotation(limb.LastBone.T));
                                    MultiStillPoints.Add(p);
                                }
                            }
                            else
                            {
                                if (GUILayout.Button("+", ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                                {
                                    StillPoint p = new StillPoint(animProgr, GatherStillPosition(limb.LastBone.T), CaptureStillRotation(limb.LastBone.T));
                                    MultiStillPoints.Add(p);
                                }
                            }
                            GUI.backgroundColor = preBC;

                        }
                        else
                        {
                            EditorGUI.BeginChangeCheck();

                            EditorGUIUtility.labelWidth = 104;
                            IKStillPosition = ADFields.Vector3Field(" IK Still Position:", IKStillPosition);
                            EditorGUIUtility.labelWidth = 0;

                            //IKStillPosition = EditorGUILayout.Vector3Field(new GUIContent("  IK Still Position:", ADGUIResources.Tex_Movement), IKStillPosition);
                            if (IKPosStillMul < 0.1f) { if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Refresh, "Copy current animator hand position and paste into stil position"), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(17))) { IKStillPosition = GatherStillPosition(limb.LastBone.T); IKPosStillMul = 1f; } }
                            //if (IKPosStillMul < 0.1f) { if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Refresh, "Copy current animator hand position and paste into stil position"), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(17))) { if (IKStillWorldPos) { if (refToMainSet.LatestAnimator.parent == null) IKStillPosition = limb.LastBone.pos; else IKStillPosition = refToMainSet.LatestAnimator.parent.InverseTransformPoint(limb.LastBone.pos); } else IKStillPosition = refToMainSet.LatestAnimator.transform.InverseTransformPoint(limb.LastBone.pos); IKPosStillMul = 1f; } }

                            if (EditorGUI.EndChangeCheck()) LatelyAdjusted = EWasAdjusted.Still;
                        }

                        GUILayout.Space(6);
                        EditorGUIUtility.labelWidth = 22;
                        IKStillWorldPos = EditorGUILayout.Toggle(new GUIContent(ADGUIResources.Tex_Website, "Enable IK align to world position. Still points follow the character's scene placement and stay fixed during root motion."), IKStillWorldPos, GUILayout.Width(38));
                        EditorGUIUtility.labelWidth = 0;

                        EditorGUILayout.EndHorizontal();

                        EditorGUI.BeginChangeCheck();

                        GUILayout.Space(4);
                        DrawParameterCurve(ref IKPosStillMul, ref IKPosStillEvaluate, nameof(IKPosStillEvaluate), new GUIContent("Still Blend:", "How much still ik target position should be applied."), animProgr, percentage: true, curveWidth: 70);

                        if (EditorGUI.EndChangeCheck()) if (!UseMultiStillPoints) LatelyAdjusted = EWasAdjusted.Still;


                        if (!UseMultiStillPoints)
                        {
                            GUILayout.Space(9);
                            AnimationDesignerWindow.GUIDrawFloatPercentage(ref IKPosYOriginal, new GUIContent("Still Y Original:", "Keeping Y position of original animation wrist position for the ik target position. It can be useful for carrying animations. If switching it offsets your hand ik position too low or too high, try adjusting it with 'Position Offset' parameter above."));
                            GUILayout.Space(3);
                        }
                        else
                        {
                            GUILayout.Space(8);

                            #region Multi still points panel

                            Rect lRect = EditorGUILayout.GetControlRect(GUILayout.Height(16));

                            float minX = lRect.position.x;
                            float maxX = lRect.position.x + lRect.width;

                            lRect.position += new Vector2(0, -6);

                            #region Draw timeline rect

                            GUI.Box(lRect, GUIContent.none, EditorStyles.helpBox);

                            float wd = lRect.width;
                            float wdprgr = wd * animProgr;

                            GUI.color = new Color(1f, .5f, .5f, 0.4f);
                            Rect timeRect = new Rect(lRect.x + wdprgr - 2, lRect.y, 4, 16);
                            GUI.DrawTexture(timeRect, ADGUIResources.Tex_Rectangle);
                            GUI.color = preC;
                            bool someSelected = false;
                            #endregion

                            HandleStillPointTimeline(lRect, save);

                            for (int i = 0; i < MultiStillPoints.Count; i++)
                            {
                                var point = MultiStillPoints[i];

                                #region Draw magnet

                                Rect pointDraw = GetStillPointRect(lRect, point);

                                if (_SelectedStillPoint == point)
                                {
                                    someSelected = true;
                                    GUI.color = Color.white;
                                }
                                else GUI.color = new Color(0.7f, 0.7f, 0.7f, 0.85f);

                                GUI.Label(pointDraw, AnimationDesignerWindow.Tex_Magnet, EditorStyles.label);

                                #endregion

                                GUI.color = new Color(0.7f, 0.7f, 0.7f, 0.9f);
                                float range = wd * point.blendInDuration;
                                Rect lRange = new Rect(pointDraw.x - range + 7, pointDraw.y + 15, range, 1);
                                if (lRange.x < minX) { lRange.width -= (minX - lRange.x); lRange.x = minX; }
                                GUI.DrawTexture(lRange, AnimationDesignerWindow.Tex_Pixel);

                                range = wd * (point.blendOutDuration);
                                lRange = new Rect(pointDraw.x + wd * point.keepFor + 7, pointDraw.y + 17, range, 1);
                                if (lRange.x + lRange.width > maxX) { float diff = ((lRange.x + lRange.width) - maxX); lRange.width -= diff; }
                                if (lRange.x < maxX) GUI.DrawTexture(lRange, AnimationDesignerWindow.Tex_Pixel);

                                GUI.color = preC;
                                range = wd * (point.keepFor);
                                lRange = new Rect(pointDraw.x + 7, pointDraw.y + 17, range, 1);
                                if (lRange.x + lRange.width > maxX) { float diff = ((lRange.x + lRange.width) - maxX); lRange.width -= diff; }
                                GUI.DrawTexture(lRange, AnimationDesignerWindow.Tex_Pixel);
                            }


                            GUI.color = preC;

                            GUILayout.Space(6);

                            if (someSelected == false) _SelectedStillPoint = null;

                            #region Point menu

                            #region Point menu info

                            if (MultiStillPoints.Count == 0)
                            {
                                EditorGUILayout.LabelField("Add some still points first", EditorStyles.centeredGreyMiniLabel);
                            }
                            else
                            {
                                if (_SelectedStillPoint == null)
                                {
                                    EditorGUILayout.LabelField("Select some still point to display settings!", EditorStyles.centeredGreyMiniLabel);
                                }
                                else
                                #endregion
                                {

                                    RefreshMultiPointsTiming();

                                    GUILayout.BeginHorizontal();
                                    _SelectedStillPoint.time = ADFields.Slider("Point time: ", _SelectedStillPoint.time, 0f, 1f);
                                    if (GUILayout.Button(ADGUIResources.GUIC_Remove, ADGUIResources.ButtonStyle, GUILayout.Width(24), GUILayout.Height(19))) { MultiStillPoints.Remove(_SelectedStillPoint); }
                                    GUILayout.EndHorizontal();
                                    GUILayout.Space(2);
                                    _SelectedStillPoint.blendInDuration = ADFields.Slider("Fade in duration: ", _SelectedStillPoint.blendInDuration, 0f, 0.4f);
                                    _SelectedStillPoint.blendOutDuration = ADFields.Slider("Fade out duration: ", _SelectedStillPoint.blendOutDuration, 0f, 0.4f);
                                    GUILayout.Space(4);
                                    _SelectedStillPoint.keepFor = ADFields.Slider("Keep for: ", _SelectedStillPoint.keepFor, 0f, 1f);
                                    GUILayout.Space(8);
                                    GUILayout.BeginHorizontal();
                                    _SelectedStillPoint.pos = ADFields.Vector3Field("IK Position: ", _SelectedStillPoint.pos);
                                    GUILayout.Space(3);
                                    if (GUILayout.Button(ADGUIResources.Tex_Refresh, EditorStyles.label, GUILayout.Width(24), GUILayout.Height(16)))
                                    {
                                        _SelectedStillPoint.pos = GatherStillPosition(limb.LastBone.T);
                                        _SelectedStillPoint.rot = GatherStillRotation(limb.LastBone.T);
                                    }

                                    if (_MultiStillDrawExtra) GUI.backgroundColor = new Color(0.5f, 1f, 0.5f, 1f);

                                    if (GUILayout.Button(ADGUIResources.Tex_Tweaks, ADGUIResources.ButtonStyle, GUILayout.Width(24), GUILayout.Height(17))) { _MultiStillDrawExtra = !_MultiStillDrawExtra; }
                                    GUILayout.Space(1);
                                    GUILayout.EndHorizontal();

                                    if (_MultiStillDrawExtra) EditorGUILayout.BeginVertical(ADGUIResources.HeaderBoxStyle);
                                    else
                                        _SelectedStillPoint.rot = ADFields.Vector3Field("IK Rotation: ", _SelectedStillPoint.rot);

                                    if (_MultiStillDrawExtra)
                                    {
                                        _SelectedStillPoint.positionBlend = ADFields.Slider("Position Blend: ", _SelectedStillPoint.positionBlend, 0f, 1f);
                                        GUILayout.Space(4);
                                    }

                                    if (_MultiStillDrawExtra)
                                        _SelectedStillPoint.rotationBlend = ADFields.Slider("Rotation Blend: ", _SelectedStillPoint.rotationBlend, 0f, 1f);


                                    if (_MultiStillDrawExtra)
                                    {
                                        GUILayout.Space(4);

                                        if (IKType == EIKType.FootIK)
                                        {
                                            float previousLabelWidth = EditorGUIUtility.labelWidth;

                                            EditorGUIUtility.labelWidth = 108f;
                                            _SelectedStillPoint.FullBodyStabilizeStrength = ADFields.Slider(new GUIContent("Full Body Stabilize:", "Lift the moving foot and shift the body's weight toward the supporting side during this point's fade in and fade out. Set to 0 to disable."), _SelectedStillPoint.FullBodyStabilizeStrength, 0f, StillPoint.MaxStabilizeStrength);
                                            EditorGUIUtility.labelWidth = previousLabelWidth;

                                            GUILayout.Space(4);
                                        }

                                        EditorGUIUtility.labelWidth = 220;
                                        _SelectedStillPoint.TransitionSettingsDraw = (StillPoint.ETransitionSettings)EditorGUILayout.EnumPopup("Draw Extra Transition Settings:", _SelectedStillPoint.TransitionSettingsDraw);
                                        EditorGUIUtility.labelWidth = 0;


                                        if (_SelectedStillPoint.TransitionSettingsDraw == StillPoint.ETransitionSettings.PositionOffset)
                                        {
                                            GUILayout.Space(5);
                                            _SelectedStillPoint.FootTransitionOffset = ADFields.Vector3Field("Transition Pos Offset:", _SelectedStillPoint.FootTransitionOffset);

                                            DrawTransitionCurve(ref _SelectedStillPoint.FootTransitionInOffsetCurve, nameof(StillPoint.FootTransitionInOffsetCurve), "In:", animProgr, 0f);
                                            DrawTransitionCurve(ref _SelectedStillPoint.FootTransitionOutOffsetCurve, nameof(StillPoint.FootTransitionOutOffsetCurve), "Out:", animProgr, 0f);

                                            EditorGUILayout.LabelField("Curve which defines for example IK foot elevate on transition", EditorStyles.centeredGreyMiniLabel);
                                            GUILayout.Space(3);
                                        }
                                        else if (_SelectedStillPoint.TransitionSettingsDraw == StillPoint.ETransitionSettings.RotationOffset)
                                        {
                                            GUILayout.Space(5);
                                            _SelectedStillPoint.FootTransitionRotationOffset = ADFields.Vector3Field("Transition Angles Offset:", _SelectedStillPoint.FootTransitionRotationOffset);

                                            DrawTransitionCurve(ref _SelectedStillPoint.FootRotTransitionInOffsetCurve, nameof(StillPoint.FootRotTransitionInOffsetCurve), "In:", animProgr, -1f);
                                            DrawTransitionCurve(ref _SelectedStillPoint.FootRotTransitionOutOffsetCurve, nameof(StillPoint.FootRotTransitionOutOffsetCurve), "Out:", animProgr, -1f);

                                            EditorGUILayout.LabelField("Curve which defines extra IK rotation motion on transition", EditorStyles.centeredGreyMiniLabel);
                                            GUILayout.Space(3);
                                        }
                                        else if (_SelectedStillPoint.TransitionSettingsDraw == StillPoint.ETransitionSettings.PelvisOffset)
                                        {
                                            GUILayout.Space(5);

                                            if (_SelectedStillPoint.HipsOffsetMode != StillPoint.EOffsetMode.OutOffset)
                                                _SelectedStillPoint.HipsTransitionPositionOffset = ADFields.Vector3Field("Transition Hips Offset:", _SelectedStillPoint.HipsTransitionPositionOffset);
                                            else
                                                _SelectedStillPoint.HipsTransitionOutPositionOffset = ADFields.Vector3Field("Out Hips Offset:", _SelectedStillPoint.HipsTransitionOutPositionOffset);

                                            DrawTransitionCurve(ref _SelectedStillPoint.HipsTransitionInOffsetCurve, nameof(StillPoint.HipsTransitionInOffsetCurve), "In:", animProgr, -1f);
                                            DrawTransitionCurve(ref _SelectedStillPoint.HipsTransitionOutOffsetCurve, nameof(StillPoint.HipsTransitionOutOffsetCurve), "Out:", animProgr, -1f);
                                            _SelectedStillPoint.HipsOffsetMode = (StillPoint.EOffsetMode)EditorGUILayout.EnumPopup(_SelectedStillPoint.HipsOffsetMode);

                                            EditorGUILayout.LabelField("Curve which defines extra hips motion on transition", EditorStyles.centeredGreyMiniLabel);
                                            GUILayout.Space(3);
                                        }


                                        if (/*_SelectedStillPoint.TransitionSettingsDraw == StillPoint.ETransitionSettings.PositionOffset || */_SelectedStillPoint.TransitionSettingsDraw == StillPoint.ETransitionSettings.None)
                                        {
                                            GUILayout.Space(5);
                                            DrawTransitionCurve(ref _SelectedStillPoint.FootTransitionInProgressCurve, nameof(StillPoint.FootTransitionInProgressCurve), "Progress In:", animProgr, 0f);
                                            DrawTransitionCurve(ref _SelectedStillPoint.FootTransitionOutProgressCurve, nameof(StillPoint.FootTransitionOutProgressCurve), "Progress Out:", animProgr, 0f);

                                            EditorGUILayout.LabelField("Curve which defines IK transition to target position", EditorStyles.centeredGreyMiniLabel);
                                            GUILayout.Space(3);
                                        }

                                    }

                                    if (_MultiStillDrawExtra)
                                    {
                                        EditorGUILayout.EndVertical();
                                        GUI.backgroundColor = preBC;
                                    }

                                }
                            }

                            #endregion

                            #endregion

                            GUILayout.Space(4);
                        }


                        ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 15, 0.975f);
                        //EditorGUILayout.BeginHorizontal();
                        //GUI.color = new Color(1f, 1f, 1f, 0.7f);

                        if (AlignTo != null)
                        {
                            //EditorGUILayout.BeginVertical();
                            AlignTo.DrawGUI();
                            //EditorGUILayout.EndVertical();
                        }

                        //alignTo = (Transform)EditorGUILayout.ObjectField(new GUIContent("Align IK With:", "You can assign some custom transform reference to for ik target to follow. Can be useful for carrying animation - then you can put here counter arm bone and adjust positioning with ik position offset parameter above."), alignTo, typeof(Transform), true);
                        GUI.color = preC;
                        //GUILayout.Space(6);

                        //if (ADSearchable.IsSetted)
                        //    if (selectorHelperId != "")
                        //        if (selectorHelperId == "algn" + GetIndex)
                        //        {
                        //            object g = ADSearchable.Get();
                        //            if (g != null) if (g is Transform)
                        //                    AlignTo.DefineNewBoneArmatureRelation(g as Transform);

                        //            selectorHelperId = "";
                        //        }


                        //if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(18)))
                        //{
                        //    selectorHelperId = "algn" + GetIndex;
                        //    AnimationDesignerWindow.ShowBonesSelector("Choose Your Character Model Bone", save.GetAllArmatureBonesList, save.EditorOwnerMenuDropdownRect(), true);
                        //}

                        //EditorGUILayout.EndHorizontal();

                        if (AlignTo.IsSet)
                        {
                            if (AlignToEvaluate == null || AlignToEvaluate.length == 0) AlignToEvaluate = AnimationCurve.Constant(0f, 1f, 1f);

                            DrawParameterCurve(ref AlignToBlend, ref AlignToEvaluate, nameof(AlignToEvaluate), new GUIContent("Align To Blend:"), animProgr, percentage: true);
                            if (IKPosStillMul > 0.6f) if (AlignToBlend > 0.1f)
                                {
                                    EditorGUILayout.HelpBox("IK Still Position Blend is overriding 'Aling To' feature!", MessageType.None);
                                }
                        }

                        if (AlignTo.IsSet)
                            AnimationDesignerWindow.GUIDrawFloatPercentage(ref AlignRotationToBlend, new GUIContent("Align Rotation Blend:"));

                        GUILayout.Space(3);

                        if (IKType == EIKType.ArmIK)
                        {
                            if (refToMainSet != null)
                                if (refToMainSet.OffsetHandsIKBlend < 0.5f) { EditorGUILayout.HelpBox("Offset Y Pos With Pelvis is multiplied by Offset Hands Blend in the bottom tab of this IK settings!", MessageType.None); }
                            AnimationDesignerWindow.GUIDrawFloatPercentage(ref OffsetWithPelvisBlend, new GUIContent("Offset Y Pos With Pelvis", "Offsetting hand ik position with additional pelvis motion applied under 'Main & Hips IK Settings for a Current Clip' tab.\n\n!!! This value is multiplied by 'Offset Hands Blend' value in the mentioned tab."));
                            GUILayout.Space(3);
                        }

                        AlignOffset = ADFields.Vector3Field("Align Offset:", AlignOffset);
                    }

                    EditorGUILayout.EndVertical();

                    GUILayout.Space(8);

                    if (IKType != EIKType.ChainIK)
                    {

                        save.EditorOwner.DrawIKModifyHeader(ref ikRotsFoldout, true, ikSets, this, limb);

                        if (ikRotsFoldout)
                        {
                            GUILayout.Space(4);

                            DrawIkBasicRotationOffsetsGUI(animProgr, save);

                            EditorGUILayout.BeginHorizontal();
                            IKStillRotation = ADFields.Vector3Field(new GUIContent("  IK Still Rotation:", ADGUIResources.Tex_Anchor), IKStillRotation);
                            if (IKRotStillMul < 0.1f) { if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Refresh, "Copy current animation wrist rotation and paste into still rotation"), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(17))) { IKStillRotation = GatherStillRotation(limb.LastBone.T); IKRotStillMul = 1f; } }

                            GUILayout.Space(6);
                            EditorGUIUtility.labelWidth = 22;
                            IKStillWorldRot = EditorGUILayout.Toggle(new GUIContent(ADGUIResources.Tex_Website, "Enable IK align to world rotation. Still targets follow the character's initial orientation and keep their facing during root motion."), IKStillWorldRot, GUILayout.Width(38));
                            EditorGUIUtility.labelWidth = 0;


                            EditorGUILayout.EndHorizontal();
                            GUILayout.Space(6);
                            DrawParameterCurve(ref IKRotStillMul, ref IKRotStillEvaluate, nameof(IKRotStillEvaluate), new GUIContent("Still Blend:"), animProgr, percentage: true, curveWidth: 70);



                            GUILayout.Space(8);

                            if (IKType != EIKType.ChainIK)
                                AnimationDesignerWindow.GUIDrawFloatPercentage(ref IKRotationBlend, new GUIContent("Overall IK Rotation Blend", "Blend IK Foot/Hand rotation to choosed target rotation %"));
                            GUILayout.Space(4);
                        }

                        EditorGUILayout.EndVertical();

                    }


                    #endregion


                }


                GUILayout.Space(3);
                GUI.enabled = true;

            }


            /// <summary> Resolve still points against the scene placement used by root motion preview </summary>
            internal Matrix4x4 GetStillPositionSpace(Transform root, out Quaternion rotation)
            {
                if (!IKStillWorldPos)
                {
                    rotation = root.rotation;

                    return root.localToWorldMatrix;
                }

                GetStillOrigin(root, out Vector3 origin, out Quaternion orientation);

                Transform parent = root.parent;
                rotation = parent ? parent.rotation * orientation : orientation;
                Matrix4x4 placement = Matrix4x4.TRS(origin, orientation, Vector3.one);

                return parent ? parent.localToWorldMatrix * placement : placement;
            }

            public Vector3 GatherStillPosition(Transform lastBone)
            {
                Matrix4x4 space = GetStillPositionSpace(refToMainSet.LatestAnimator, out _);

                return space.inverse.MultiplyPoint3x4(lastBone.position);
            }

            void GetStillOrigin(Transform root, out Vector3 position, out Quaternion rotation)
            {
                AnimationDesignerWindow window = OwnerSave ? OwnerSave.EditorOwner : null;

                if (window)
                {
                    window.GetPoseRootOrigin(root, out position, out rotation);

                    return;
                }

                position = Vector3.zero;
                rotation = Quaternion.identity;
            }

            internal Quaternion GetStillRotationSpace(Transform root)
            {
                if (!IKStillWorldRot) return root.rotation;

                GetStillOrigin(root, out _, out Quaternion orientation);

                return root.parent ? root.parent.rotation * orientation : orientation;
            }

            Quaternion CaptureStillRotation(Transform lastBone)
            {
                Quaternion space = GetStillRotationSpace(refToMainSet.LatestAnimator);

                return Quaternion.Inverse(space) * lastBone.rotation;
            }

            public Vector3 GatherStillRotation(Transform lastBone) => CaptureStillRotation(lastBone).eulerAngles;


            #region Additional GUI Panels


            public static void DrawGroundingAddParamsButton(IKSet set)
            {
                AnimationDesignerSave save = set.OwnerSave;

                if (!save) return;
                if (save.EditorOwner)
                {
                    if (save.EditorOwner.GetMecanim)
                    {
                        UnityEditor.Animations.AnimatorController contr = save.EditorOwner.SessionMecanimController;
                        if (contr == null) contr = (UnityEditor.Animations.AnimatorController)save.EditorOwner.GetMecanim.runtimeAnimatorController;

                        if (contr != null)
                            if (AnimationDesignerWindow.AnimatorHasParam(contr, set.GetName + "-H") == false)
                                if (GUILayout.Button(new GUIContent("Add '" + set.GetName + "-H' Parameter to the Animator", EditorGUIUtility.IconContent("AnimatorController Icon").image), GUILayout.Height(18)))
                                {
                                    contr.AddParameter(new AnimatorControllerParameter() { defaultFloat = 0f, name = set.GetName + "-H", type = AnimatorControllerParameterType.Float });
                                    EditorUtility.SetDirty(save.EditorOwner.GetMecanim);
                                }
                    }
                }
            }

            /// <summary> Offer to enable Foot IK when a pelvis offset has been set and no leg IK is active </summary>
            private static bool DrawEnableFootIKsForHips(ADClipSettings_Main main, AnimationDesignerSave save, UnityEngine.Object undoTarget)
            {
                bool hasOffset = main.PelvisConstantYOffset != 0f || main.PelvisYOffset != 0f || main.PelvisXOffset != 0f || main.PelvisZOffset != 0f;

                if (!hasOffset) return false;

                ADClipSettings_IK ik = save.GetSetupForClip(save.IKSetupsForClips, main.SettingsForClip, main.SetIDHash);
                bool hasLegs = false;

                foreach (ADArmatureLimb limb in save.Limbs)
                {
                    if (!ik.TryGetFootIKLimb(limb, out IKSet settings)) continue;
                    if (settings != null && settings.Enabled) return false;

                    hasLegs = true;
                }

                if (!hasLegs) return false;
                if (!GUILayout.Button("Turn On Foot IKs for Hips Physics")) return false;

                if (undoTarget) Undo.RecordObject(undoTarget, "Turn On Foot IKs for Hips Physics");

                ik.EnableFootIKs(save);

                return true;
            }

            public static void DrawIKHipsParameters(float progr, ADClipSettings_Main clipMain, AnimationDesignerSave save)
            {
                Color preguiC = GUI.color;

                string ff = ADGUIResources.GetFoldSimbol(mainSetFoldout, false);

                GUIStyle headerStyle = ADGUIResources.HeaderStyle;
                GUIContent foldSymbol = new GUIContent(ff);
                GUIContent title = new GUIContent(" Pelvis IK Settings for a Current Clip  " + ff);
                Rect header = GUILayoutUtility.GetRect(0f, 22f, headerStyle, GUILayout.ExpandWidth(true));

                if (GUI.Button(header, GUIContent.none, headerStyle)) mainSetFoldout = !mainSetFoldout;

                const float iconSize = 18f;
                const float gap = 3f;
                float symbolWidth = headerStyle.CalcSize(foldSymbol).x;
                float titleWidth = headerStyle.CalcSize(title).x;
                float left = header.center.x - (symbolWidth + gap + iconSize + gap + titleWidth) * 0.5f;

                GUI.Label(new Rect(left-2, header.y, symbolWidth, header.height), foldSymbol, headerStyle);
                left += symbolWidth + gap;
                GUI.DrawTexture(new Rect(left, header.center.y - iconSize * 0.5f, iconSize, iconSize), AnimationDesignerWindow.Tex_Hips, ScaleMode.ScaleToFit);
                left += iconSize + gap;
                GUI.Label(new Rect(left, header.y, titleWidth, header.height), title, headerStyle);

                if (mainSetFoldout)
                {
                    int displays = clipMain.GUI_OnDisplay(true, 0, save);

                    GUILayout.Space(8);
                    EditorGUILayout.HelpBox("Settings below are affecting all Foot IK limbs with Grounding mode", MessageType.None);
                    GUILayout.Space(9);

                    if (displays < 3) GUI.color = new Color(1f, 1f, 0.7f, 1f);
                    clipMain.Pelvis = (Transform)EditorGUILayout.ObjectField("Pelvis Transform:", clipMain.GetPelvis(save, save.ReferencePelvis.parent), typeof(Transform), true);

                    GUI.color = preguiC;

                    GUILayout.Space(6);


                    #region Axis curves for Pelvis

                    EditorGUILayout.BeginVertical(ADGUIResources.ViewBoxStyle);
                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxBlankStyle);

                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref clipMain.PelvisOffsetsBlend, new GUIContent("Pelvis Offsets Blend:"));
                    GUILayout.Space(4);

                    EditorGUIUtility.labelWidth = 180;
                    EditorGUILayout.BeginHorizontal();
                    clipMain.PelvisConstantYOffset = ADFields.FloatField("Pelvis Constant Y Offset:", clipMain.PelvisConstantYOffset);

                    if (clipMain.PelvisCurves01Mode) GUI.backgroundColor = Color.green;
                    if (GUILayout.Button("Curve 0-1", GUILayout.Width(70))) clipMain.PelvisCurves01Mode = !clipMain.PelvisCurves01Mode;
                    if (clipMain.PelvisCurves01Mode) GUI.backgroundColor = Color.white;

                    float minVal = clipMain.PelvisCurves01Mode ? 0f : -1f;

                    EditorGUILayout.EndHorizontal();

                    if (clipMain.pelvisYOffsetCurveEditor == null) clipMain.pelvisYOffsetCurveEditor = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };
                    if (clipMain.pelvisXOffsetCurveEditor == null) clipMain.pelvisXOffsetCurveEditor = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };
                    if (clipMain.pelvisZOffsetCurveEditor == null) clipMain.pelvisZOffsetCurveEditor = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };

                    AnimationDesignerWindow offsetsOwner = save.EditorOwner;
                    UnityEngine.Object offsetsUndoTarget = offsetsOwner && offsetsOwner.EnableUndo ? save : null;
                    Rect offsetsRange = new Rect(0f, minVal, 1f, 1f - minVal);

                    bool offsetsChanged = ADInlineCurveEditor.DrawFloatField(ref clipMain.PelvisYOffset, ref clipMain.PelvisOffsetYEvaluate, clipMain.pelvisYOffsetCurveEditor, new GUIContent("Pelvis Y Offset:"), offsetsRange, progr, offsetsUndoTarget, offsetsOwner);
                    offsetsChanged |= ADInlineCurveEditor.DrawFloatField(ref clipMain.PelvisXOffset, ref clipMain.PelvisOffsetXEvaluate, clipMain.pelvisXOffsetCurveEditor, new GUIContent("Pelvis Sides (x) Offset:"), offsetsRange, progr, offsetsUndoTarget, offsetsOwner);
                    offsetsChanged |= ADInlineCurveEditor.DrawFloatField(ref clipMain.PelvisZOffset, ref clipMain.PelvisOffsetZEvaluate, clipMain.pelvisZOffsetCurveEditor, new GUIContent("Pelvis Forward (z) Offset:"), offsetsRange, progr, offsetsUndoTarget, offsetsOwner);

                    offsetsChanged |= DrawEnableFootIKsForHips(clipMain, save, offsetsUndoTarget);

                    if (offsetsChanged)
                    {
                        save._SetDirty();

                        if (offsetsOwner)
                        {
                            offsetsOwner.SampleCurrentAnimation();
                            offsetsOwner.Repaint();
                        }

                        SceneView.RepaintAll();
                    }


                    EditorGUILayout.EndVertical();

                    if (save.EditorOwner)
                    {
                        EditorGUILayout.BeginHorizontal();
                        save.EditorOwner.DrawPlaybackButton();
                        GUILayout.Space(5);
                        save.EditorOwner.DrawPlaybackTimeSlider();
                        EditorGUILayout.EndHorizontal();
                    }

                    EditorGUILayout.EndVertical();

                    #endregion


                    GUILayout.Space(6);

                    EditorGUILayout.BeginHorizontal();

                    //???
                    EditorGUILayout.BeginVertical(GUILayout.Width(18)); GUILayout.Space(4);
                    if (GUILayout.Button(ADGUIResources.GetFoldSimbol(ikMainGroundFoldout, true), EditorStyles.label, GUILayout.Width(18))) ikMainGroundFoldout = !ikMainGroundFoldout;
                    EditorGUILayout.EndVertical();

                    clipMain.IKGroundLevel = ADFields.FloatField("Floor Y Height Level:", clipMain.IKGroundLevel);
                    EditorGUILayout.EndHorizontal();

                    if (ikMainGroundFoldout)
                    {
                        EditorGUI.indentLevel++;
                        clipMain.IKGroundNormal = ADFields.Vector3Field("Ground Plane Normal:", clipMain.IKGroundNormal).normalized;
                        EditorGUI.indentLevel--;
                    }

                    GUILayout.Space(6);
                    clipMain.OffsetHandsIKBlend = ADFields.Slider(new GUIContent("Offset Hand IKs Blend", "Add pelvis position offset to hand ik"), clipMain.OffsetHandsIKBlend, 0f, 1f);


                    GUILayout.Space(7);
                    EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                    {
                        clipMain.ElasticnesSettings.Enabled = EditorGUILayout.Toggle("Use Hips Elasticity", clipMain.ElasticnesSettings.Enabled);

                        if (clipMain.ElasticnesSettings.Enabled)
                        {
                            GUILayout.Space(4);
                            if (clipMain.pelvisElasticityCurveEditor == null) clipMain.pelvisElasticityCurveEditor = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };

                            AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;
                            float snap = owner && owner.KeyframeMode ? owner.NormalizedKeyframeInterval : 0f;
                            UnityEngine.Object undoTarget = owner && owner.EnableUndo ? save : null;

                            if (ADInlineCurveEditor.DrawField(ref clipMain.PelvisElasticityEvaluate, clipMain.pelvisElasticityCurveEditor, new GUIContent("Hips Elasticity Blend"), new Rect(0f, 0f, 1f, 1f), progr, snap, false, undoTarget, owner, owner ? (Action<float>)owner.PreviewAnimationProgress : null, labelWidth: 150f))
                            {
                                if (save) save._SetDirty();

                                if (owner)
                                {
                                    owner.SampleCurrentAnimation();
                                    owner.Repaint();
                                }

                                SceneView.RepaintAll();
                            }
                            GUILayout.Space(4);

                            if (clipMain.SettingsForClip)
                            {
                                if (clipMain.SettingsForClip.hasRootCurves)
                                {
                                    bool drawRt = true;
                                    if (clipMain.LatestAnimator)
                                    {
                                        Animator anim = clipMain.LatestAnimator.GetAnimator();
                                        if (anim) if (anim.applyRootMotion) drawRt = false;

                                        if (drawRt)
                                        {
                                            bool rootOrig = false;

                                            if (clipMain != null) if (clipMain.SettingsForClip != null)
                                                {
                                                    rootOrig = ADRootMotionBakeHelper.ClipContainsAnyRootCurves(clipMain.SettingsForClip);
                                                }

                                            if (rootOrig)
                                            {
                                                if (anim) EditorGUILayout.BeginHorizontal();
                                                EditorGUILayout.HelpBox("To avoid Elasticity loop-bounce, enable on your animator 'Apply Root Motion' (but it will move your model to zero scene position) and remember to set 'Motion Influence' to ZERO!", MessageType.Warning);
                                                if (anim)
                                                {
                                                    if (GUILayout.Button("Apply\nRoot Motion", GUILayout.Height(40)))
                                                    {
                                                        anim.applyRootMotion = true;
                                                        if (clipMain.ElasticnesSettings != null) clipMain.ElasticnesSettings.MotionInfluence = 0f;
                                                        EditorUtility.SetDirty(anim);
                                                    }
                                                    EditorGUILayout.EndHorizontal();
                                                }
                                            }
                                        }
                                    }
                                }
                            }

                            GUILayout.Space(6);
                            clipMain.ElasticnesSettings.DrawParamsGUI(clipMain.PelvisElasticityEvaluate.EvaluateWithTimeOffset(progr), false, true, false);
                        }

                        GUILayout.Space(3);

                    }

                    EditorGUILayout.EndVertical();



                    GUILayout.Space(-4);
                }
                else
                {
                    clipMain.GUI_OnDisplay(false);
                }


                GUILayout.Space(10);
            }


            [NonSerialized] Dictionary<string, ADInlineCurveEditor.FieldState> parameterCurveEditors;

            ADInlineCurveEditor.FieldState GetParameterCurveEditor(string name)
            {
                if (parameterCurveEditors == null) parameterCurveEditors = new Dictionary<string, ADInlineCurveEditor.FieldState>();

                if (!parameterCurveEditors.TryGetValue(name, out var state))
                {
                    state = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };
                    parameterCurveEditors.Add(name, state);
                }

                return state;
            }

            void DrawParameterCurve(ref float value, ref AnimationCurve curve, string name, GUIContent label, float progress, bool percentage = false, float sliderMin = float.NaN, float sliderMax = 1f, int curveWidth = 50)
            {
                AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;
                UnityEngine.Object undoTarget = owner && owner.EnableUndo ? owner.S : null;

                if (ADInlineCurveEditor.DrawFloatField(ref value, ref curve, GetParameterCurveEditor(name), label, new Rect(0f, 0f, 1f, 1f), progress, undoTarget, owner, percentage, sliderMin, sliderMax, curveWidth)) RefreshCurvePreview(owner);
            }

            void DrawTransitionCurve(ref AnimationCurve curve, string name, string label, float progress, float minimum)
            {
                AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;
                UnityEngine.Object undoTarget = owner && owner.EnableUndo ? owner.S : null;
                float snap = owner && owner.KeyframeMode ? owner.NormalizedKeyframeInterval : 0f;

                if (ADInlineCurveEditor.DrawField(ref curve, GetParameterCurveEditor(name), new GUIContent(label), new Rect(0f, minimum, 1f, 1f - minimum), progress, snap, undoTarget: undoTarget, owner: owner, onScrub: owner ? (Action<float>)owner.PreviewAnimationProgress : null)) RefreshCurvePreview(owner);
            }

            void RefreshCurvePreview(AnimationDesignerWindow owner)
            {
                GUI.changed = true;

                if (owner)
                {
                    if (owner.S) owner.S._SetDirty();

                    owner.SampleCurrentAnimation();
                    owner.Repaint();
                }

                SceneView.RepaintAll();
            }

            void DrawIkBasicPositionOffsetsGUI(float progr, ref Vector3 IKPositionOffset, ref float IKPosOffMul, ref AnimationCurve IKPosOffEvaluate, string hintName = "Elbow", float xOff = 0f)
            {
                GUILayout.Space(4);
                EditorGUI.BeginChangeCheck();

                IKPositionOffset = ADFields.Vector3Field(new GUIContent("  IK Position Offset:", ADGUIResources.FindIcon("ADPackage/AD_Axes")), IKPositionOffset);
                GUILayout.Space(4);

                DrawParameterCurve(ref IKPosOffMul, ref IKPosOffEvaluate, nameof(IKPosOffEvaluate), new GUIContent("Offset Blend:"), progr, percentage: true, curveWidth: 70);


                if (hintName != "")
                {
                    GUILayout.Space(12);
                    IKHintOffset = ADFields.Vector3Field(new GUIContent("   " + hintName + " Hint Offset:", ADGUIResources.TexTargetingIcon, "Hint offset which drives 'knee'/'elbow' positioning for ik.\n\nIf correction required, for elbow in most cases you will set Z value to negative + some X offsets depending if it's right or left limb. For knees you will set Z value positive + some X axis offsets."), IKHintOffset);
                }

                if (EditorGUI.EndChangeCheck()) LatelyAdjusted = EWasAdjusted.Offset;
            }


            void DrawIkBasicRotationOffsetsGUI(float progr, AnimationDesignerSave save)
            {
                GUILayout.Space(4);

                EditorGUILayout.BeginHorizontal();
                IKRotationOffset = ADFields.Vector3Field(new GUIContent("  IK Rotation Offset:", ADGUIResources.Tex_Rotation), IKRotationOffset);

                Color previousBackground = GUI.backgroundColor;

                if (FixedAxisRotation) GUI.backgroundColor = Color.green;
                bool fixedAxisClicked = GUILayout.Button(new GUIContent(ADGUIResources.Tex_Rotation, "FixedAxisRotation\nApply the rotation offset in the character's axes."), GUILayout.Width(24), GUILayout.Height(19));
                GUI.backgroundColor = previousBackground;

                EditorGUILayout.EndHorizontal();

                if (fixedAxisClicked)
                {
                    FixedAxisRotation = !FixedAxisRotation;

                    save._SetDirty();
                }

                GUILayout.Space(6);

                DrawParameterCurve(ref IKRotOffMul, ref IKRotOffEvaluate, nameof(IKRotOffEvaluate), new GUIContent("Offset Blend:"), progr, percentage: true, curveWidth: 70);


                GUILayout.Space(12);
            }


            void SyncFootIKToggle(AnimationDesignerSave save, ADArmatureLimb limb, ADClipSettings_IK ikSets)
            {
                float previousLabelWidth = EditorGUIUtility.labelWidth;
                Color previousColor = GUI.color;
                EditorGUIUtility.labelWidth = 198;

                if (syncGrLegIKSettingsToOtherLegs) GUI.color = new Color(0.5f, 1f, 0.2f, 1f);
                bool sync = EditorGUILayout.Toggle("Sync other legs settings with this", syncGrLegIKSettingsToOtherLegs);
                GUI.color = previousColor;
                EditorGUIUtility.labelWidth = previousLabelWidth;

                if (sync == syncGrLegIKSettingsToOtherLegs) return;

                if (save.EditorOwner && save.EditorOwner.EnableUndo) Undo.RecordObject(save, "Toggle Leg Settings Sync");

                syncGrLegIKSettingsToOtherLegs = sync;
                SyncSettingsIfSwitched(save, limb, ikSets, true);
            }


            #endregion



            #endregion


            public float OffsetWithPelvisBlend = 1f;

            internal Vector3 GetHintPosition(Vector3 defHintPos, Transform root, float progr)
            {

                if (refToMainSet != null)
                {
                    if (IKType == EIKType.ArmIK)
                        defHintPos += refToMainSet.LatestAnimator.transform.TransformVector(refToMainSet.GetHipsOffset(progr, false) * (refToMainSet.OffsetHandsIKBlend * OffsetWithPelvisBlend));

                    if (IKType != EIKType.ChainIK)
                        if (AutoHintMode == EIKAutoHintMode.FollowHipsRotation)
                        {
                            if (refToMainSet.Pelvis)
                                return defHintPos + refToMainSet.Pelvis.TransformVector(IKHintOffset);
                        }
                }

                return defHintPos + root.TransformVector(IKHintOffset);
            }


            bool ComputeGroundedIn(float animationProgress)
            {
                bool grounded = FootDataAnalyze.GroundedIn(animationProgress);

                #region Backup

                //if (LegGrounding == ELegGroundingView.Processing)
                //{
                //    if (!grounded) // if not yet grounded
                //    {
                //        if (GroundLater < 0f) // if we want to ground sooner
                //        {
                //            grounded = FootDataAnalyze.GroundedIn(animationProgress - (GroundLater));
                //        }

                //        if (UnGroundLater > 0f) // Keep grounded a bit longer
                //        {
                //            grounded = FootDataAnalyze.GroundedIn(animationProgress - (UnGroundLater));
                //        }
                //    }
                //    else // if grounded
                //    {
                //        if (GroundLater > 0f) // if we want to ground later
                //        {
                //            grounded = FootDataAnalyze.GroundedIn(animationProgress - (GroundLater));
                //        }

                //        if (UnGroundLater > 0f) // Unground sooner
                //        {
                //            grounded = FootDataAnalyze.GroundedIn(animationProgress - (UnGroundLater));
                //        }
                //    }
                //}
                #endregion

                return grounded;
            }

            /// <summary> Smooth the body correction in clip time so scrubbing and baking do not depend on playback history </summary>
            internal float GetSmoothedBodyGrounding(float progress, float currentHeight, Vector3 normal, ADArmatureLimb limb)
            {
                float duration = Mathf.Max(0.12f, FootGroundBlendDuration);
                float radius = SecToProgr(duration);
                Vector3 currentSole = FootDataAnalyze.GetFootLocalPosition(progress);
                float correction = 0f;
                float totalWeight = 0f;
                const int steps = 8;

                for (int i = -steps; i <= steps; i++)
                {
                    float offset = (float)i / steps;
                    float sampleProgress = progress + offset * radius;

                    if (FootDataAnalyze.targetClip != null && !FootDataAnalyze.targetClip.isLooping) sampleProgress = Mathf.Clamp01(sampleProgress);

                    float weight = 1f - offset * offset;
                    weight *= weight;

                    Vector3 delta = FootDataAnalyze.GetFootLocalPosition(sampleProgress) - currentSole;
                    float height = currentHeight + delta.y + (normal.x * delta.x + normal.z * delta.z) / normal.y;
                    float support = ComputeGroundedBlend(sampleProgress) * Mathf.Clamp01(limb.GetIKBlending(this, sampleProgress, 1f));
                    if (FootDataAnalyze._latestAnalyzeMode == ADLegAnimationClipMotion.EAnalyzeMode.FeetFlatPriority) support *= FootDataAnalyze.GetFlatGroundingWeight(sampleProgress);
                    correction += Mathf.Max(0f, height) * support * weight;
                    totalWeight += weight;
                }

                return correction / totalWeight;
            }

            internal float ComputeGroundedBlend(float animationProgress)
            {
                if (ComputeGroundedIn(animationProgress)) return 1f;

                float duration = SecToProgr(FootGroundBlendDuration);

                if (duration <= 0f) return 0f;

                float before = 0f;
                float after = 0f;

                if (FindContactBoundary(animationProgress, -1, true, out float previous)) before = Mathf.Clamp01(1f - (animationProgress - previous) / duration);
                if (FindContactBoundary(animationProgress, 1, true, out float next)) after = Mathf.Clamp01(1f - (next - animationProgress) / duration);

                return 1f - (1f - before) * (1f - after);
            }


            //Vector2? _memoGroundSnapMargins = null;
            /// <summary> Smoothly recognize heel lift relative to the ground, independently of bone axes and character scale </summary>
            internal static float GetToesStepBlend(Vector3 footForward, Vector3 planeNormal)
            {
                if (footForward.sqrMagnitude < 0.000001f) return 0f;

                float heelLift = -Vector3.Dot(footForward.normalized, planeNormal.normalized);
                float blend = Mathf.InverseLerp(Mathf.Sin(3f * Mathf.Deg2Rad), Mathf.Sin(15f * Mathf.Deg2Rad), heelLift);

                return Mathf.SmoothStep(0f, 1f, blend);
            }

            /// <summary> Preserve the sampled foot rotation around its toe support, rather than rotating around the ankle </summary>
            internal static void PreserveToesContact(ref Vector3 position, ref Quaternion rotation, Quaternion sourceRotation, Vector3 toeOffset, Vector3 planeOrigin, Vector3 planeNormal, Vector3 up, float blend)
            {
                float projection = Vector3.Dot(up, planeNormal);

                if (Mathf.Abs(projection) < 0.0001f) return;

                blend = Mathf.Clamp01(blend);
                Vector3 toe = position + rotation * toeOffset;
                Vector3 groundedToe = toe - up * (Vector3.Dot(toe - planeOrigin, planeNormal) / projection);
                rotation = Quaternion.Slerp(rotation, sourceRotation, blend);
                position = Vector3.Lerp(toe, groundedToe, blend) - rotation * toeOffset;
            }

            void DrawGroundingCurveGUI(AnimationDesignerSave save, float animProgr)
            {
                if (groundingCurveEditor == null) groundingCurveEditor = new ADInlineCurveEditor.FieldState();

                GUIContent curveLabel = new GUIContent("Ground Contact Curve", "Drag keys to edit foot contacts. Double-click to add a key, Delete to remove it, Escape to cancel a drag. Click or drag empty space to scrub playback. Right-click for curve options. Keyframe Mode enables time snapping.");
                AnimationDesignerWindow owner = save.EditorOwner;
                float snap = owner && owner.KeyframeMode ? owner.NormalizedKeyframeInterval : 0f;
                UnityEngine.Object undoTarget = owner && owner.EnableUndo ? save : null;

                if (ADInlineCurveEditor.DrawField(ref FootDataAnalyze.GroundingCurve, groundingCurveEditor, curveLabel, new Rect(0f, 0f, 1f, 1f), animProgr, snap, true, undoTarget, owner, owner ? (System.Action<float>)owner.PreviewAnimationProgress : null, labelWidth: 150f))
                {
                    save._SetDirty();

                    if (owner)
                    {
                        owner.SampleCurrentAnimation();
                        owner.Repaint();
                    }

                    SceneView.RepaintAll();
                }
            }

            void DrawGroundContactLockGUI(float progress)
            {
                DrawParameterCurve(ref FootSnapToLatestGrounded, ref FootSnapToLatestGroundedEvaluation, nameof(FootSnapToLatestGroundedEvaluation), new GUIContent("Lock To Ground", "Keep the contact support fixed on the ground. Overrides Linear Z Movement at full strength. Re-analyze older data to include root rotation and toe support."), progress, percentage: true, curveWidth: 50);

                if (FootSnapToLatestGrounded <= 0f) return;

                if (FootDataAnalyze != null && !FootDataAnalyze.HasGroundContactFrames)
                    EditorGUILayout.HelpBox("This analysis predates Lock To Ground contact data. Re-analyze the clip before using root motion locking.", MessageType.Warning);

                float previousLabelWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 180f;
                DrawParameterCurve(ref FootSnapToGrFrameOffset, ref FootSnapToGrFrameOffsetEvaluation, nameof(FootSnapToGrFrameOffsetEvaluation), new GUIContent("Contact Anchor", "Choose the support position from the contact: start (0), middle (0.5), or end (1). The curve is evaluated at touchdown so the anchor stays fixed throughout the contact."), progress, sliderMin: 0f, sliderMax: 1f, curveWidth: 50);
                EditorGUIUtility.labelWidth = previousLabelWidth;
            }

            internal void ComputeFootIKGrounding(ref Vector3 newIKPos, ref Quaternion newIKRot, Transform root, float progr, AD_TwoBoneIK processor, ADClipSettings_Main main)
            {
                if (LegGrounding == ELegGroundingView.Analyze) return;

                Matrix4x4 rootMx = Matrix4x4.TRS(root.position + main.LatestInternalRootMotionOffset, root.rotation, root.lossyScale);
                Matrix4x4 rootMxInv = rootMx.inverse;

                float groundingFloorOffset = FootDataAnalyze._latestAnalyzeMode == ADLegAnimationClipMotion.EAnalyzeMode.FeetFlatPriority ? FloorGroundedOffset : 0f;
                float groundingBlendIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(ComputeGroundedBlend(progr)));
                //UnityEngine.Debug.Log("blendin = " + groundingBlendIn);

                Vector3 ikMotionEdit = newIKPos;

                float raise = FootRaiseMultiply * FootSwingsMultiply;

                if (raise != 0f || FootMildMotionZ * FootSwingsMultiply != 0f || FootMildMotionX * FootSwingsMultiply != 0f)
                {
                    Vector3 motionEditLocal = rootMxInv.MultiplyPoint(ikMotionEdit);

                    if (raise < 0f) motionEditLocal.y = Mathf.LerpUnclamped(motionEditLocal.y, FootDataAnalyze._groundToFootHeight, -raise * 0.5f);
                    else if (raise > 0f) motionEditLocal.y = Mathf.LerpUnclamped(FootDataAnalyze._groundToFootHeight, motionEditLocal.y, 1f + raise * 0.5f);

                    motionEditLocal.z = Mathf.LerpUnclamped(motionEditLocal.z, 0f, FootMildMotionZ * FootSwingsMultiply);
                    motionEditLocal.x = Mathf.LerpUnclamped(motionEditLocal.x, 0f, FootMildMotionX * FootSwingsMultiply);

                    ikMotionEdit = rootMx.MultiplyPoint(motionEditLocal);
                }

                Vector3 constOff = root.TransformVector(IKPositionOffset) * IKPosOffMul * IKPosOffEvaluate.EvaluateWithTimeOffset(progr);

                if (IKWhenUngroundedPosOffMul > 0f) ikMotionEdit = Vector3.LerpUnclamped(ikMotionEdit, ikMotionEdit + root.TransformVector(IKWhenUngroundedPositionOffset), IKWhenUngroundedPosOffMul * IKWhenUngroundedPosOffEvaluate.EvaluateWithTimeOffset(progr) * (1f - groundingBlendIn));

                newIKPos = ikMotionEdit;

                if (groundingBlendIn <= 0f) newIKPos += constOff;

                #region Leg stretching limiting when ungrounded

                float maxStr = MaxLegStretch * MaxLegStretchEvaluation.EvaluateWithTimeOffset(progr);

                if (!FeetIKAvailable && maxStr < 1.1f) newIKPos = processor.GetLimitedTargetPosition(newIKPos, maxStr);

                #endregion


                if (groundingBlendIn > 0f)
                {
                    Vector3 groundIKPos = newIKPos;


                    #region Foot Analyze - from Local to World

                    Vector3 localPos = rootMxInv.MultiplyPoint(groundIKPos);

                    float staticX = FootDataAnalyze.approximateFootLocalXPosDuringPush;
                    if (LegGrounding != ELegGroundingView.Analyze) localPos.x = Mathf.LerpUnclamped(localPos.x, staticX, HoldXPosWhenGrounded);

                    float staticZ = FootDataAnalyze.approximateFootLocalZPosDuringPush;
                    if (LegGrounding != ELegGroundingView.Analyze) localPos.z = Mathf.LerpUnclamped(localPos.z, staticZ, HoldZPosWhenGrounded);

                    groundIKPos = rootMx.MultiplyPoint(localPos);

                    #endregion


                    #region Foot on ground plane

                    Vector3 localGroundPlanePos = rootMxInv.MultiplyPoint(groundIKPos);
                    Vector3 groundNormal = refToMainSet.IKGroundNormal.normalized;

                    if (Mathf.Abs(groundNormal.y) > 0.0001f)
                        localGroundPlanePos.y = refToMainSet.IKGroundLevel + groundingFloorOffset + FootDataAnalyze._groundToFootHeight - (groundNormal.x * localGroundPlanePos.x + groundNormal.z * localGroundPlanePos.z) / groundNormal.y;

                    groundIKPos = rootMx.MultiplyPoint(localGroundPlanePos);

                    #endregion


                    #region Foot Linearinze

                    if (FootLinearize > 0f && TryGetContactInterval(progr, out float contactStart, out float contactEnd))
                    {
                        Vector3 start = FootDataAnalyze.GetAnkleLocalPosition(contactStart);
                        Vector3 end = FootDataAnalyze.GetAnkleLocalPosition(contactEnd);
                        float contactProgress = Mathf.InverseLerp(contactStart, contactEnd, progr);
                        Vector3 linearPosition = rootMxInv.MultiplyPoint(groundIKPos);

                        // Scale travel from touchdown, not the absolute position relative to the character origin
                        linearPosition.z = start.z + (end.z - start.z) * contactProgress * FootLinearizeSpeedMul;
                        if (Mathf.Abs(groundNormal.y) > 0.0001f)
                            linearPosition.y -= groundNormal.z * (linearPosition.z - localGroundPlanePos.z) / groundNormal.y;

                        linearPosition += Vector3.Lerp(FootLinearStartAdjust, FootLinearEndAdjust, contactProgress);
                        groundIKPos = Vector3.Lerp(groundIKPos, rootMx.MultiplyPoint(linearPosition), FootLinearize);
                    }

                    #endregion


                    #region Foot Rotation

                    Quaternion footRot;

                    if (UseFootRotationMapping)
                    {
                        //Quaternion footRot = FootDataAnalyze._initFootRot;
                        Vector3 projectedPlaneNormal = root.TransformDirection(refToMainSet.IKGroundNormal);
                        footRot = Quaternion.LookRotation(Vector3.ProjectOnPlane(root.forward, projectedPlaneNormal), projectedPlaneNormal) * FootDataAnalyze._footRotMapping;
                    }
                    else
                    {
                        footRot = processor.IKTargetRotation;
                    }


                    if (IKRotOffMul > 0f) footRot = ApplyIKRotationOffset(footRot, root, progr);

                    float toesStepBlend = 0f;
                    Transform ankle = processor.EndIKBone.transform;
                    Vector3 scaledFootForward = Vector3.Scale(FootDataAnalyze._footToToesForw, ankle.lossyScale);
                    Vector3 planeNormal = root.TransformDirection(groundNormal).normalized;

                    if (UseFeet && FeetIKAvailable && MaintainToesStep > 0f)
                        toesStepBlend = GetToesStepBlend(newIKRot * scaledFootForward, planeNormal) * Mathf.Clamp01(MaintainToesStep);


                    #region Grounding feet rotations 

                    if (UseGroundedFeet)
                    {
                        if (groundingBlendIn > 0f)
                            if (processor != null)
                                if (processor.EndIKBone != null)
                                    if (processor.EndIKBone.transform != null)
                                    {
                                        Transform foot = processor.EndIKBone.transform;

                                        #region Reset list of feet child bones

                                        if (feetBones == null || feetBones.Count == 0 || feetBones[0] == null || feetBones[0].TempTransform == null)
                                        {
                                            feetBones = new List<ADBoneKeyPose>();
                                            var bones = OwnerSave.TPose.BonesCoords;
                                            if (bones != null)
                                                foreach (Transform item in foot.GetComponentsInChildren<Transform>())
                                                {
                                                    if (item == foot) continue;
                                                    for (int i = 0; i < bones.Count; i++)
                                                    {
                                                        if (bones[i].BoneName == item.name) { bones[i].TempTransform = item; feetBones.Add(bones[i]); break; }
                                                    }
                                                }
                                        }

                                        #endregion

                                        if (feetBones != null)
                                            if (feetBones.Count > 0)
                                            {
                                                for (int f = 0; f < feetBones.Count; f++)
                                                {
                                                    var bn = feetBones[f];
                                                    bn.TempTransform.localRotation = Quaternion.Lerp(bn.TempTransform.localRotation, bn.LocalRotation, groundingBlendIn * (1f - toesStepBlend));
                                                }
                                            }
                                    }
                    }

                    #endregion


                    #endregion






                    // Multiply offsets
                    if (toesStepBlend > 0f)
                    {
                        Vector3 toeOffset = Vector3.Scale(FootDataAnalyze._footLocalToGround + FootDataAnalyze._footToToesForw, ankle.lossyScale);
                        Vector3 planeOrigin = rootMx.MultiplyPoint(new Vector3(0f, main.IKGroundLevel + groundingFloorOffset, 0f));
                        Quaternion sourceRotation = newIKRot;

                        if (IKRotOffMul > 0f) sourceRotation = ApplyIKRotationOffset(sourceRotation, root, progr);

                        PreserveToesContact(ref groundIKPos, ref footRot, sourceRotation, toeOffset, planeOrigin, planeNormal, root.up, toesStepBlend);
                    }

                    #region Snap to latest grounded

                    if (FootSnapToLatestGroundedEvaluation == null) FootSnapToLatestGroundedEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
                    if (FootSnapToGrFrameOffsetEvaluation == null) FootSnapToGrFrameOffsetEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);

                    float footSnapToLatestGroundedBlend = FootSnapToLatestGroundedEvaluation.EvaluateWithTimeOffset(progr) * FootSnapToLatestGrounded;

                    if (footSnapToLatestGroundedBlend > 0f && TryGetContactInterval(progr, out float snapStart, out float snapEnd))
                    {
                        float support = UseFeet && FeetIKAvailable ? Mathf.Clamp01(MaintainToesStep) : 0f;
                        Vector3 sampledPosition = GetBlendedLockContactPosition(progr, snapStart, snapEnd, support);

                        if (FootDataAnalyze.HasGroundContactFrames)
                        {
                            Matrix4x4 contactFrame = root.localToWorldMatrix * FootDataAnalyze.GetGroundContactFrame(progr).inverse;
                            Vector3 supportOffset = Vector3.Scale(FootDataAnalyze._footLocalToGround + FootDataAnalyze._footToToesForw * support, ankle.lossyScale);
                            sampledPosition = contactFrame.MultiplyPoint(sampledPosition) - footRot * supportOffset;
                        }
                        else
                        {
                            sampledPosition = root.TransformPoint(sampledPosition);
                        }

                        sampledPosition = rootMxInv.MultiplyPoint(sampledPosition);
                        Vector3 currentGroundLocal = rootMxInv.MultiplyPoint(groundIKPos);
                        sampledPosition.y = currentGroundLocal.y;

                        if (Mathf.Abs(groundNormal.y) > 0.0001f)
                            sampledPosition.y -= (groundNormal.x * (sampledPosition.x - currentGroundLocal.x) + groundNormal.z * (sampledPosition.z - currentGroundLocal.z)) / groundNormal.y;

                        Vector3 targetGlueSnapPos = rootMx.MultiplyPoint(sampledPosition);
                        groundIKPos = Vector3.Lerp(groundIKPos, targetGlueSnapPos, footSnapToLatestGroundedBlend);
                    }

                    #endregion

                    if (IKWhenGroundedPosOffMul > 0f) groundIKPos = Vector3.LerpUnclamped(groundIKPos, groundIKPos + root.TransformVector(IKWhenGroundedPositionOffset), IKWhenGroundedPosOffMul * IKWhenGroundedPosOffEvaluate.EvaluateWithTimeOffset(progr));


                    // Stretch when grounded:


                    if (!FeetIKAvailable && maxStr < 1.1f) groundIKPos = processor.GetLimitedTargetPosition(groundIKPos, maxStr);


                    newIKPos = Vector3.Lerp(newIKPos, groundIKPos, groundingBlendIn) + constOff;
                    newIKRot = Quaternion.Slerp(newIKRot, footRot, groundingBlendIn);
                }
                // Grounding blend in end

            }


            /// <summary> Blend contact anchors across short airborne gaps without moving the anchor during contact </summary>
            Vector3 GetBlendedLockContactPosition(float progress, float start, float end, float support)
            {
                Vector3 position = GetLockContactPosition(start, end, support);

                if (ComputeGroundedIn(progress)) return position;
                if (FootGroundBlendDuration <= 0f) return position;
                if (!FindContactBoundary(progress, -1, true, out float previous)) return position;
                if (!FindContactBoundary(progress, 1, true, out float next)) return position;
                if (next - previous >= SecToProgr(FootGroundBlendDuration) * 2f) return position;
                if (!TryGetContactInterval(previous - 0.00001f, out float previousStart, out float previousEnd)) return position;
                if (!TryGetContactInterval(next + 0.00001f, out float nextStart, out float nextEnd)) return position;

                Vector3 previousPosition = GetLockContactPosition(previousStart, previousEnd, support);
                Vector3 nextPosition = GetLockContactPosition(nextStart, nextEnd, support);
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(previous, next, progress));

                return Vector3.Lerp(previousPosition, nextPosition, blend);
            }

            /// <summary> Sample a fixed support anchor in the analysis contact space </summary>
            Vector3 GetLockContactPosition(float start, float end, float support)
            {
                float anchor = Mathf.Clamp01(FootSnapToGrFrameOffsetEvaluation.EvaluateWithTimeOffset(Mathf.Repeat(start, 1f)) * FootSnapToGrFrameOffset);
                float sample = Mathf.Lerp(start, end, anchor);
                float radius = Mathf.Min(SecToProgr(0.05f), (end - start) * 0.25f);
                float before = Mathf.Clamp(sample - radius, start, end);
                float after = Mathf.Clamp(sample + radius, start, end);
                Vector3 position;

                if (FootDataAnalyze.HasGroundContactFrames)
                {
                    position = FootDataAnalyze.GetGroundContactPosition(sample, support);
                    position += FootDataAnalyze.GetGroundContactPosition(before, support);
                    position += FootDataAnalyze.GetGroundContactPosition(after, support);
                }
                else
                {
                    position = FootDataAnalyze.GetAnkleRootPosition(sample);
                    position += FootDataAnalyze.GetAnkleRootPosition(before);
                    position += FootDataAnalyze.GetAnkleRootPosition(after);
                }

                return position / 3f;
            }

            /// <summary> Find an unwrapped contact boundary with bounded sampling and sub-sample refinement </summary>
            bool FindContactBoundary(float from, int direction, bool wantedGrounded, out float boundary)
            {
                bool looping = FootDataAnalyze.targetClip != null && FootDataAnalyze.targetClip.isLooping;
                int count = Mathf.Max(128, FootDataAnalyze.sampledData.Count * 4);
                float previous = from;
                boundary = from;

                for (int i = 1; i <= count; i++)
                {
                    float candidate = from + direction * (float)i / count;

                    if (!looping) candidate = Mathf.Clamp01(candidate);

                    if (ComputeGroundedIn(candidate) == wantedGrounded)
                    {
                        float opposite = previous;

                        for (int refine = 0; refine < 10; refine++)
                        {
                            float midpoint = (opposite + candidate) * 0.5f;

                            if (ComputeGroundedIn(midpoint) == wantedGrounded) candidate = midpoint;
                            else opposite = midpoint;
                        }

                        boundary = (opposite + candidate) * 0.5f;

                        return true;
                    }

                    if (!looping && (candidate == 0f || candidate == 1f))
                    {
                        boundary = candidate;

                        return !wantedGrounded;
                    }

                    previous = candidate;
                }

                return false;
            }

            bool TryGetContactInterval(float progress, out float start, out float end)
            {
                start = progress;
                end = progress;
                float inside = progress;

                if (!ComputeGroundedIn(progress))
                {
                    bool before = FindContactBoundary(progress, -1, true, out float previous);
                    bool after = FindContactBoundary(progress, 1, true, out float next);

                    if (!before && !after) return false;

                    bool usePrevious = before && (!after || progress - previous < next - progress);
                    inside = usePrevious ? previous - 0.00001f : next + 0.00001f;
                }

                if (!FindContactBoundary(inside, -1, false, out start)) return false;
                if (!FindContactBoundary(inside, 1, false, out end)) return false;

                return end > start;
            }

            Vector3 GetAlignedIKPosition(Vector3 position, float progress)
            {
                if (AlignTo == null || !AlignTo.IsSet || AlignToBlend <= 0f) return position;

                float blend = AlignToBlend;
                if (AlignToEvaluate != null && AlignToEvaluate.length > 0) blend *= AlignToEvaluate.EvaluateWithTimeOffset(progress);

                return Vector3.LerpUnclamped(position, AlignTo.Position + AlignTo.TransformDirection(AlignOffset), blend);
            }

            public Vector3 LastTargetIKPosition { get; private set; }
            internal Vector3 GetTargetIKPosition(Vector3 newIKPos, Transform root, float progr, AD_ArmIK armIK, AD_TwoBoneIK footIK)
            {

                Vector3 initIk = newIKPos;

                newIKPos = GetAlignedIKPosition(newIKPos, progr);

                if (IKPosStillMul > 0f)
                {

                    if (UseMultiStillPoints == false)
                    {
                        Vector3 stillPos = GetStillPositionSpace(root, out _).MultiplyPoint3x4(IKStillPosition);

                        newIKPos = Vector3.LerpUnclamped(newIKPos, stillPos, IKPosStillMul * IKPosStillEvaluate.EvaluateWithTimeOffset(progr));
                    }
                    else
                    {
                        newIKPos = ComputeMultiStillPosition(newIKPos, root, progr);
                    }

                }

                if (IKPosOffMul > 0f) newIKPos = Vector3.LerpUnclamped(newIKPos, newIKPos + root.TransformVector(IKPositionOffset), IKPosOffMul * IKPosOffEvaluate.EvaluateWithTimeOffset(progr));
                if (IKPosYOriginal > 0f) newIKPos.y = Mathf.LerpUnclamped(newIKPos.y, initIk.y + IKPositionOffset.y * IKPosOffMul * IKPosOffEvaluate.EvaluateWithTimeOffset(progr), IKPosYOriginal);



                if (IKType == EIKType.ArmIK)
                {
                    LastUsedProcessor = armIK;

                    if (refToMainSet != null)
                    {
                        newIKPos += refToMainSet.LatestAnimator.transform.TransformVector(refToMainSet.GetHipsOffset(progr) * (refToMainSet.OffsetHandsIKBlend * OffsetWithPelvisBlend));
                    }


                    // Arm reach is limited by AD_ArmIK.Update after ComputeShoulder moves the upper arm

                }


                if (IKType == EIKType.FootIK)
                {
                    LastUsedProcessor = footIK;
                }
                else if (IKType == EIKType.ArmIK)
                {
                    LastUsedProcessor = armIK;
                }

                if (IKType == EIKType.FootIK && LegMode == ELegMode.BasicIK)
                    if (footIK != null)
                    {
                        LastUsedProcessor = footIK;

                        #region Leg stretching limiting when ungrounded

                        float maxStr = MaxLegStretch * MaxLegStretchEvaluation.EvaluateWithTimeOffset(progr);

                        if (!FeetIKAvailable && maxStr < 1.1f) newIKPos = footIK.GetLimitedTargetPosition(newIKPos, maxStr);

                        #endregion
                    }


                LastTargetIKPosition = newIKPos;
                return newIKPos;
            }

            internal Quaternion GetTargetIKRotation(Quaternion newIKRot, Transform root, float progr)
            {
                Quaternion initIk = newIKRot;
                if (AlignTo != null && AlignTo.IsSet && AlignRotationToBlend > 0f) newIKRot = Quaternion.SlerpUnclamped(newIKRot, AlignTo.Rotation, AlignRotationToBlend);


                if (UseMultiStillPoints)
                {
                    newIKRot = ComputeMultiStillRotation(newIKRot, root, progr);
                }

                if (IKRotStillMul > 0f)
                {

                    Quaternion stillRot = GetStillRotationSpace(root) * Quaternion.Euler(IKStillRotation);

                    newIKRot = Quaternion.SlerpUnclamped(newIKRot, stillRot, IKRotStillMul * IKRotStillEvaluate.EvaluateWithTimeOffset(progr));
                    //newIKRot = Quaternion.SlerpUnclamped(newIKRot, root.rotation * Quaternion.Euler(IKStillRotation), IKRotStillMul * IKRotStillEvaluate.EvaluateWithTimeOffset(progr));
                }

                if (IKRotOffMul > 0f) newIKRot = ApplyIKRotationOffset(newIKRot, root, progr);

                return newIKRot;
            }

            Quaternion ApplyIKRotationOffset(Quaternion rotation, Transform root, float progr)
            {
                float blend = IKRotOffMul * IKRotOffEvaluate.EvaluateWithTimeOffset(progr);

                if (!FixedAxisRotation) return Quaternion.SlerpUnclamped(rotation, rotation * Quaternion.Euler(IKRotationOffset), blend);

                Vector3 angles = IKRotationOffset * blend;

                if (angles == Vector3.zero) return rotation;

                Quaternion rootRotation = root.rotation;
                Quaternion offset = Quaternion.Euler(angles);

                return rootRotation * offset * Quaternion.Inverse(rootRotation) * rotation;
            }


            #region Multi still points algorithms

            internal struct StillPointStep
            {
                public float Lift;
                public float Load;
                public float ForwardLoad;
                public float NormalizationWeight;

                public void Fade(float remaining)
                {
                    Lift *= remaining;
                    Load *= remaining;
                    ForwardLoad *= remaining;
                    NormalizationWeight *= remaining;
                }

                public void Add(Vector3 travel, Transform root, float legLength, float phase, float progressBlend, float weight, float strength)
                {
                    Vector3 up = root.up;
                    Vector3 stride = Vector3.ProjectOnPlane(travel, up);
                    float distance = stride.magnitude;

                    if (distance <= 0.00001f || legLength <= 0.00001f) return;

                    // Keep both ends flat, even for a custom blend curve with nonzero endpoint slopes
                    float t = Mathf.Clamp01(progressBlend);
                    float pulse = 4f * Mathf.Min(phase * (1f - phase), t * (1f - t));
                    pulse *= pulse * (weight * strength);

                    float clearance = Mathf.Min(distance * 0.18f, legLength * 0.065f);
                    float existingClearance = Mathf.Max(0f, -Vector3.Dot(travel, up)) * (1f - t);
                    Lift += Mathf.Max(0f, clearance - existingClearance) * pulse;

                    // Transfer weight slightly ahead of the foot apex and scale the response by stride length
                    float load = Mathf.Min(distance / (legLength * 0.4f), 1f) * pulse * (1.5f - phase);
                    Load += load;
                    ForwardLoad += load * Vector3.Dot(stride, root.forward) / distance;
                    NormalizationWeight += load / Mathf.Max(1f, strength);
                }
            }

            public Vector3 ComputeMultiStillPosition(Vector3 newIKPos, Transform root, float progr) => EvaluateMultiStillPosition(newIKPos, root, progr, true, out _);

            /// <summary> Read the same transition step that will drive this foot, before solving any limb </summary>
            internal bool TryGetStillPointStep(ADArmatureLimb limb, Transform root, float progress, out StillPointStep step)
            {
                step = default;

                if (!Enabled || IKType != EIKType.FootIK || IsLegGroundingMode) return false;
                if (!UseMultiStillPoints || MultiStillPoints == null || IKPosStillMul <= 0f) return false;
                if (limb.IKLegProcessor == null) return false;

                foreach (StillPoint point in MultiStillPoints)
                {
                    if (point == null || point.FullBodyStabilizeStrength <= 0f) continue;
                    float release = point.time + point.keepFor;
                    bool entering = progress > point.time - point.blendInDuration && progress < point.time;
                    bool leaving = progress > release && progress < release + point.blendOutDuration;
                    if (!entering && !leaving) continue;

                    Vector3 source = GetAlignedIKPosition(limb.IKLegProcessor.IKTargetPosition, progress);
                    EvaluateMultiStillPosition(source, root, progress, false, out step);

                    return step.Load > 0f;
                }

                return false;
            }

            float GetStillPointLegLength()
            {
                if (IKType != EIKType.FootIK || IsLegGroundingMode) return 0f;
                if (!OwnerSave || Index < 0 || Index >= OwnerSave.Limbs.Count) return 0f;

                ADArmatureLimb limb = OwnerSave.Limbs[Index];

                if (limb == null || limb.Bones.Count != 3) return 0f;
                if (limb.FirstBone == null || !limb.FirstBone.T) return 0f;

                return limb.GetCurrentLimbLength();
            }

            Vector3 EvaluateMultiStillPosition(Vector3 position, Transform root, float progress, bool applyPelvisOffsets, out StillPointStep step)
            {
                step = default;

                if (!UseMultiStillPoints || MultiStillPoints == null) return position;

                foreach (StillPoint point in MultiStillPoints)
                {
                    if (point == null) continue;

                    float start = point.time - point.blendInDuration;
                    float release = point.time + point.keepFor;

                    if (progress <= start || progress >= release + point.blendOutDuration) continue;

                    point.RefreshCurves();

                    bool entering = progress < point.time;
                    float phase = 1f;
                    float travelBlend = 1f;
                    float footOffset = 0f;
                    float pelvisOffset = 0f;
                    Vector3 pelvisDirection = point.HipsTransitionPositionOffset;

                    if (entering)
                    {
                        phase = Mathf.InverseLerp(start, point.time, progress);
                        travelBlend = point.FootTransitionInProgressCurve.length < 2 ? phase : point.FootTransitionInProgressCurve.EvaluateWithTimeOffset(phase);
                        footOffset = point.FootTransitionInOffsetCurve.EvaluateWithTimeOffset(phase);
                        pelvisOffset = point.HipsTransitionInOffsetCurve.EvaluateWithTimeOffset(phase);
                    }
                    else if (progress >= release)
                    {
                        phase = 1f - Mathf.InverseLerp(release, release + point.blendOutDuration, progress);
                        travelBlend = point.FootTransitionOutProgressCurve.length < 2 ? phase : point.FootTransitionOutProgressCurve.EvaluateWithTimeOffset(phase);
                        footOffset = point.FootTransitionOutOffsetCurve.EvaluateWithTimeOffset(1f - phase);
                        pelvisOffset = point.HipsTransitionOutOffsetCurve.EvaluateWithTimeOffset(1f - phase);

                        if (point.HipsOffsetMode == StillPoint.EOffsetMode.OutOffset) pelvisDirection = point.HipsTransitionOutPositionOffset;
                    }

                    if (applyPelvisOffsets && pelvisOffset != 0f) refToMainSet.ApplyHipsOffset(pelvisOffset * pelvisDirection);

                    Matrix4x4 space = GetStillPositionSpace(root, out Quaternion orientation);
                    Vector3 target = space.MultiplyPoint3x4(point.pos);
                    float weight = IKPosStillMul * IKPosStillEvaluate.EvaluateWithTimeOffset(progress) * point.pointBlend * point.positionBlend;
                    float blend = weight * travelBlend;

                    // A later point can partially or completely cover an earlier point's step
                    if (step.Load > 0f) step.Fade(1f - Mathf.Clamp01(blend));

                    if ((entering || progress > release) && point.FullBodyStabilizeStrength > 0f && weight > 0f)
                    {
                        float strength = Mathf.Clamp(point.FullBodyStabilizeStrength, 0f, StillPoint.MaxStabilizeStrength);

                        Vector3 travel = entering ? target - position : position - target;
                        float stepPhase = entering ? phase : 1f - phase;
                        float stepBlend = entering ? travelBlend : 1f - travelBlend;
                        step.Add(travel, root, GetStillPointLegLength(), stepPhase, stepBlend, Mathf.Clamp01(weight), strength);
                    }

                    if (footOffset > 0.0001f) target += orientation * (point.FootTransitionOffset * footOffset);

                    position = Vector3.LerpUnclamped(position, target, blend);
                }

                if (step.Lift > 0f) position += root.up * step.Lift;

                return position;
            }


            public Quaternion ComputeMultiStillRotation(Quaternion newIKRot, Transform root, float progr)
            {
                if (!UseMultiStillPoints || MultiStillPoints == null) return newIKRot;

                StillPoint targetPoint = null;

                for (int p = 0; p < MultiStillPoints.Count; p++)
                {
                    var point = MultiStillPoints[p];

                    if (progr > point.time - point.blendInDuration) // clip time is above left margin
                    {
                        if (progr < point.time + point.keepFor + point.blendOutDuration) // clip time is below right margin
                        {
                            // Point in time range
                            targetPoint = point;
                            int blending = 0;

                            Quaternion transitionOffset = Quaternion.identity;
                            bool transitionRotIsZero = targetPoint.FootTransitionOffset == Vector3.zero;

                            if (targetPoint != null)
                            {
                                blending = -1;
                                float blendMul = IKPosStillMul * IKPosStillEvaluate.EvaluateWithTimeOffset(progr) * targetPoint.pointBlend * targetPoint.rotationBlend;
                                float timeBlend = 0f;

                                if (progr < targetPoint.time)
                                {
                                    // Blending In
                                    timeBlend = Mathf.InverseLerp(targetPoint.time - targetPoint.blendInDuration, targetPoint.time, progr);

                                    if (!transitionRotIsZero)
                                    {
                                        float transitionAmount = targetPoint.FootRotTransitionInOffsetCurve.EvaluateWithTimeOffset(timeBlend);
                                        if (transitionAmount != 0f) transitionOffset = Quaternion.Euler(targetPoint.FootTransitionRotationOffset * transitionAmount);
                                    }
                                }
                                else
                                {
                                    if (progr < targetPoint.time + targetPoint.keepFor)
                                    { timeBlend = 1f; }
                                    else // Blending Out
                                    {
                                        blending = 1;
                                        timeBlend = 1f - Mathf.InverseLerp(targetPoint.time + targetPoint.keepFor, targetPoint.time + targetPoint.keepFor + targetPoint.blendOutDuration, progr);

                                        if (!transitionRotIsZero)
                                        {
                                            float transitionAmount = targetPoint.FootRotTransitionOutOffsetCurve.EvaluateWithTimeOffset(1f - timeBlend);
                                            if (transitionAmount != 0f) transitionOffset = Quaternion.Euler(targetPoint.FootTransitionRotationOffset * transitionAmount);
                                        }
                                    }
                                }

                                Quaternion stillRot = GetStillRotationSpace(root) * Quaternion.Euler(targetPoint.rot);

                                float progressBlend;

                                if (blending == 0 || targetPoint.FootTransitionInProgressCurve == null || targetPoint.FootTransitionInProgressCurve.keys.Length < 2)
                                { progressBlend = timeBlend * blendMul; }
                                else if (blending == -1)
                                { progressBlend = targetPoint.FootTransitionInProgressCurve.EvaluateWithTimeOffset(timeBlend) * blendMul; }
                                else //if (blending == 1)
                                { progressBlend = targetPoint.FootTransitionOutProgressCurve.EvaluateWithTimeOffset(timeBlend) * blendMul; }

                                newIKRot = Quaternion.SlerpUnclamped(newIKRot, stillRot * transitionOffset, progressBlend);
                            }



                            //break;
                        }
                    }
                }



                return newIKRot;
            }

            #endregion


            #region Foot Grounding Analyze


            [NonSerialized] public Vector3[] _b_ground = new Vector3[2];
            [NonSerialized] public Vector3[] _b_groundX = new Vector3[2];
            [NonSerialized] public Vector3[] _b_foot = new Vector3[4];

            //[NonSerialized] public Vector3[] _b_hf_detect = new Vector3[5];
            //[NonSerialized] public Vector3[] _b_heel = new Vector3[2];
            //[NonSerialized] public Vector3[] _b_hold = new Vector3[2];

            public void RefreshGizmosBuffers()
            {
                if (_b_foot == null) _b_foot = new Vector3[4];
                if (_b_ground == null) _b_ground = new Vector3[2];
                if (_b_groundX == null) _b_groundX = new Vector3[2];
                //if (_b_hf_detect == null) _b_hf_detect = new Vector3[5];
                //if (_b_heel == null) _b_heel = new Vector3[2];
                //if (_b_hold == null) _b_hold = new Vector3[2];
            }


            public ADLegAnimationClipMotion FootDataAnalyze = null;

            /// <summary> Synchronize only the processing controls highlighted green in the GUI </summary>
            private void SyncGroundingValuesTo(IKSet to)
            {
                to.FootGroundBlendDuration = FootGroundBlendDuration;
                to.FlatFeetBodyAlignment = FlatFeetBodyAlignment;
                to.GroundedBodyAlignment = GroundedBodyAlignment;
                to.FlatFeetBodyAlignmentEvaluation = AnimationDesignerWindow.CopyCurve(FlatFeetBodyAlignmentEvaluation);
                to.MaxLegStretch = MaxLegStretch;
                to.MaxLegStretchEvaluation = AnimationDesignerWindow.CopyCurve(MaxLegStretchEvaluation);
                to.MaintainToesStep = MaintainToesStep;

                to.HoldXPosWhenGrounded = HoldXPosWhenGrounded;
                to.HoldZPosWhenGrounded = HoldZPosWhenGrounded;
                to.FootLinearize = FootLinearize;
                to.FootLinearizeSpeedMul = FootLinearizeSpeedMul;
                to.FootLinearStartAdjust = FootLinearStartAdjust;
                to.FootLinearEndAdjust = FootLinearEndAdjust;

                to.FootSwingsMultiply = FootSwingsMultiply;
                to.FootRaiseMultiply = FootRaiseMultiply;
                to.FootMildMotionX = FootMildMotionX;
                to.FootMildMotionZ = FootMildMotionZ;
            }

            private void SyncSettingsIfSwitched(AnimationDesignerSave save, ADArmatureLimb limb, ADClipSettings_IK ikSets, bool syncToggle = false)
            {
                if (!syncGrLegIKSettingsToOtherLegs && !syncToggle) return;

                foreach (var otherLimb in save.Limbs)
                {
                    if (otherLimb == limb) continue;

                    var set = ikSets.GetIKSettingsForLimb(otherLimb, save);

                    if (set == null) continue;
                    if (set.IKType != EIKType.FootIK) continue;

                    set.syncGrLegIKSettingsToOtherLegs = syncGrLegIKSettingsToOtherLegs;

                    if (!syncGrLegIKSettingsToOtherLegs) continue;

                    SyncGroundingValuesTo(set);
                }

                save._SetDirty();
            }

            private void GenerateFootAnalyzeData(AnimationDesignerSave save, ADArmatureLimb limb, AnimationClip clip, ADClipSettings_IK ikSets, ADClipSettings_Main main, float footTreshold, float toesTreshold, float holdOnGround, bool removeRootMotion)
            {
                long started = System.Diagnostics.Stopwatch.GetTimestamp();

                SyncSettingsIfSwitched(save, limb, ikSets);

                GetClipFootAnalyze(save, limb, clip, main, footTreshold, toesTreshold, holdOnGround, removeRootMotion);

                if (syncGrLegIKSettingsToOtherLegs)
                {
                    for (int i = 0; i < save.Limbs.Count; i++)
                    {
                        if (save.Limbs[i] == limb) continue;
                        var set = ikSets.GetIKSettingsForLimb(save.Limbs[i], save);
                        if (set == null) continue;
                        if (set.IsLegGroundingMode == false) continue;
                        set.GetClipFootAnalyze(save, save.Limbs[i], clip, main, footTreshold, toesTreshold, holdOnGround, removeRootMotion);
                    }
                }

                double seconds = (System.Diagnostics.Stopwatch.GetTimestamp() - started) / (double)System.Diagnostics.Stopwatch.Frequency;

                UpdateGroundingRefreshTiming(clip, seconds);
            }

            /// <summary> Use hysteresis to avoid switching refresh modes around a single timing threshold </summary>
            private void UpdateGroundingRefreshTiming(AnimationClip clip, double seconds)
            {
                if (groundingRefreshTimedClip != clip) groundingRefreshImmediate = false;

                groundingRefreshTimedClip = clip;

                if (seconds <= 0.001d) groundingRefreshImmediate = true;
                else if (seconds >= 0.002d) groundingRefreshImmediate = false;
            }

            /// <summary> Analyze from the saved T-pose and restore the preview pose and animator state afterwards </summary>
            internal void GetClipFootAnalyze(AnimationDesignerSave save, ADArmatureLimb limb, AnimationClip clip, ADClipSettings_Main main, float heelTreshold, float toesTreshold, float holdOnGround, bool removeRootMotion)
            {
                ADLegAnimationClipMotion analysis = AnalyzeFootClip(save, limb, clip, main, heelTreshold, toesTreshold, holdOnGround, removeRootMotion, true);

                if (analysis != null) FootDataAnalyze = analysis;
            }

            /// <summary> Sample contacts without replacing the IK limb's saved grounding data </summary>
            internal ADLegAnimationClipMotion AnalyzeFootClip(AnimationDesignerSave save, ADArmatureLimb limb, AnimationClip clip, ADClipSettings_Main main, float heelTreshold, float toesTreshold, float holdOnGround, bool removeRootMotion, bool useClipTrim)
            {
                if (clip == null) return null;
                if (limb.Bones.Count < 3) return null;
                if (limb.Bones[0].T == null) return null;
                if (limb.Bones[1].T == null) return null;
                if (limb.Bones[2].T == null) return null;
                if (save.LatestAnimator == null) return null;
                if (save.ReferencePelvis == null) return null;
                if (save.TPose == null) return null;

                Transform[] transforms = save.LatestAnimator.GetComponentsInChildren<Transform>(true);
                List<ADBoneKeyPose> backup = new List<ADBoneKeyPose>(transforms.Length);

                foreach (Transform bone in transforms) backup.Add(new ADBoneKeyPose(bone));

                Animator animator = save.LatestAnimator.GetComponent<Animator>();
                ADPlayablePreview sampler = null;
                bool previousEnabled = animator != null && animator.enabled;
                bool previousRootMotion = animator != null && animator.applyRootMotion;
                AnimatorCullingMode previousCulling = animator != null ? animator.cullingMode : AnimatorCullingMode.AlwaysAnimate;
                ADLegAnimationClipMotion analysis = new ADLegAnimationClipMotion(clip);

                try
                {
                    save.RestoreTPose();
                    Vector3 animatorOrigin = save.LatestAnimator.localPosition;
                    Quaternion animatorOrientation = save.LatestAnimator.localRotation;

                    if (animator != null && animator.isHuman && animator.avatar != null && animator.avatar.isValid)
                    {
                        animator.enabled = true;
                        if (!animator.applyRootMotion) animator.applyRootMotion = true;

                        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        if (save.GroundingPoseCache == null) save.GroundingPoseCache = new ADGroundingPoseCache();

                        ADGroundingPoseCache poseCache = save.GroundingPoseCache;
                        poseCache.Prepare(animator, clip, transforms);
                        analysis.SampleAnimation = time =>
                        {
                            if (poseCache.TryApply(time)) return;

                            if (sampler == null)
                            {
                                sampler = new ADPlayablePreview(animator);
                                sampler.SetAnimationClipToPreview(clip);
                            }

                            save.LatestAnimator.localPosition = animatorOrigin;
                            save.LatestAnimator.localRotation = animatorOrientation;
                            sampler.SetTime(time, true);
                            poseCache.Capture(time);
                        };
                    }

                    if (removeRootMotion || (analysis.SampleAnimation != null && !previousRootMotion)) analysis.AfterAnimationSample = () => save.ResetSampledRootPosition(animatorOrigin, animatorOrientation);

                    Transform toes = limb.Bones.Count > 3 ? limb.Bones[3].T : null;

                    if (toes == null && animator != null && animator.isHuman)
                    {
                        if (limb.Bones[2].T == animator.GetBoneTransform(HumanBodyBones.LeftFoot)) toes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                        else if (limb.Bones[2].T == animator.GetBoneTransform(HumanBodyBones.RightFoot)) toes = animator.GetBoneTransform(HumanBodyBones.RightToes);
                    }

                    const int density = 2;
                    int cutFirstFrames = useClipTrim ? Mathf.RoundToInt(main.GetStartFrame(false)) * density : 0;
                    int cutLastFrames = useClipTrim ? Mathf.Max(0, Mathf.RoundToInt(main.GetClipFramesCount(false) - main.GetEndFrame(false))) * density : 0;

                    analysis.AnalyzeClip(save.LatestAnimator, save.ReferencePelvis.transform, limb.Bones[0].T, limb.Bones[1].T, limb.Bones[2].T, toes,
                        save.LatestAnimator, Mathf.Max(2, Mathf.RoundToInt(clip.frameRate * clip.length)) * density,
                        heelTreshold, toesTreshold, holdOnGround, true, false, FloorGroundedOffset, FloorGroundingAnalyzeMode,
                        cutFirstFrames, cutLastFrames, FlatFeetPriority);
                }
                finally
                {
                    analysis.SampleAnimation = null;
                    analysis.AfterAnimationSample = null;

                    if (sampler != null) sampler.Dispose();
                    if (animator != null)
                    {
                        if (animator.applyRootMotion != previousRootMotion) animator.applyRootMotion = previousRootMotion;

                        animator.enabled = previousEnabled;
                        animator.cullingMode = previousCulling;
                    }

                    foreach (ADBoneKeyPose pose in backup) pose.ApplyCoords();

                    EditorUtility.ClearProgressBar();
                }

                return analysis;
            }


            public Vector3 GetAnalysisTreshHeelPoint(Transform foot, float heelTresh)
            {
                return FootDataAnalyze.GetSamplingHeelPoint(foot, heelTresh);
            }

            public Vector3 GetAnalysisTreshToesPoint(Transform foot, float toesTresh)
            {
                return FootDataAnalyze.GetSamplingToesPoint(foot, toesTresh);
            }

            public Vector3 GetAnalysisHeelPoint(Transform foot)
            {
                return foot.position + foot.TransformVector(FootDataAnalyze._footLocalToGround);
            }

            public Vector3 GetAnalysisToesPoint(Transform foot, Vector3 heelPoint)
            {
                return heelPoint + foot.TransformVector(FootDataAnalyze._footToToesForw);
            }



            internal void DrawFootGroundingAnalyzeGizmos(float animationProgress, ADArmatureLimb limb, float alphaMul = 1f)
            {
                RefreshGizmosBuffers();

                bool grounded = ComputeGroundedIn(animationProgress);

                if (grounded)
                    Handles.color = new Color(0.1f, 1f, 0.1f, alphaMul);
                else
                    Handles.color = new Color(1f, 0.7f, 0.1f, 0.4f * alphaMul);

                Vector3 footP = GetAnalysisHeelPoint(limb.LastBone.T);
                _b_foot[0] = limb.LastBone.pos;
                _b_foot[1] = footP;
                _b_foot[2] = GetAnalysisToesPoint(limb.LastBone.T, footP);
                _b_foot[3] = limb.LastBone.pos;

                Handles.DrawAAPolyLine(grounded ? 5f : 2.5f, _b_foot);

                if (refToMainSet != null)
                    if (refToMainSet.LatestAnimator != null)
                        if (LegGrounding == ELegGroundingView.Processing)
                        {
                            Vector3 floorOff = Vector3.up * refToMainSet.IKGroundLevel;
                            Vector3 cross = Vector3.Cross(refToMainSet.LatestAnimator.transform.forward, refToMainSet.IKGroundNormal).normalized;
                            Vector3 cross2 = Vector3.Cross(refToMainSet.LatestAnimator.transform.right, refToMainSet.IKGroundNormal).normalized;

                            _b_ground[0] = floorOff + (-cross);
                            _b_ground[1] = floorOff + (cross);

                            _b_groundX[0] = floorOff + (-cross2);
                            _b_groundX[1] = floorOff + (cross2);

                            Handles.matrix = refToMainSet.LatestAnimator.transform.localToWorldMatrix;
                            Handles.color = new Color(0.7f, 0.4f, 0.1f, alphaMul);
                            Handles.DrawAAPolyLine(3f, _b_ground);
                            Handles.DrawAAPolyLine(3f, _b_groundX);
                            Handles.matrix = Matrix4x4.identity;
                        }

            }

            internal void PrepareFor(ADArmatureLimb selectedLimb)
            {
                if (selectedLimb == null) return;

                if (selectedLimb.LimbType == ADArmatureLimb.ELimbType.Arm)
                {
                    if (selectedLimb.Bones.Count == 4) IKType = EIKType.ArmIK;
                }
                else if (selectedLimb.LimbType == ADArmatureLimb.ELimbType.Leg)
                {
                    if (selectedLimb.Bones.Count == 3) IKType = EIKType.FootIK;
                }
                else if (selectedLimb.LimbType == ADArmatureLimb.ELimbType.Spine)
                {
                    IKType = EIKType.ChainIK;
                }
                else if (selectedLimb.Bones.Count == 3) IKType = EIKType.FootIK;
                else if (selectedLimb.Bones.Count == 4) IKType = EIKType.ArmIK;
                else IKType = EIKType.ChainIK;
            }


            #endregion



            #region Animation Clip Additional Data Generating



            internal void GenerateGroundingEventsFor(AnimationClip newGeneratedClip, List<AnimationEvent> aEvents)
            {
                if (string.IsNullOrEmpty(GenerateFootStepEvents)) return;
                if (newGeneratedClip.frameRate < 2) return;
                if (newGeneratedClip.length < 0.01f) return;
                if (FootDataAnalyze == null) return;

                int iters = 0;
                float elapsed = 0f;
                bool? wasGrounded = null;
                while (elapsed < newGeneratedClip.length)
                {
                    elapsed += 0.01f; // 0.01sec 

                    float progr = elapsed / newGeneratedClip.length;
                    bool isGrounded = ComputeGroundedIn(progr);

                    if (wasGrounded == false)
                    {
                        if (isGrounded)
                        {
                            wasGrounded = true;
                            float eventTime = elapsed + GeneratedStepEventsTimeOffset;
                            if (eventTime < 0f) eventTime = 0f;
                            if (eventTime >= newGeneratedClip.length) eventTime = newGeneratedClip.length - 0.001f;

                            AnimationEvent ev = new AnimationEvent();
                            ev.functionName = !string.IsNullOrEmpty(GenerateRightFootStepEvents) && FootDataAnalyze.ReferenceFootLocalX > 0f ? GenerateRightFootStepEvents : GenerateFootStepEvents;
                            ev.floatParameter = FootDataAnalyze.GetStepHeightStrength(progr);
                            ev.time = eventTime;
                            aEvents.Add(ev);
                        }
                    }
                    else
                    {
                        if (isGrounded == false) wasGrounded = false;
                    }

                    iters += 1;
                    if (iters > 10000) break;
                }


            }

            #endregion


        }


        #endregion

    }

}
