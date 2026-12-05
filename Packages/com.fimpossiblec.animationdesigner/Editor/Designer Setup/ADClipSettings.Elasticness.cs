using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;


namespace FimpossibleC.AnimationDesigner
{
    [System.Serializable]
    public class ADClipSettings_Elasticness : IADSettings
    {

        public AnimationClip settingsForClip;
        public ElasticnessSet Main;
        public List<ElasticnessSet> LimbsSets = new List<ElasticnessSet>();

        public ADClipSettings_Elasticness() { }

        /// <summary> Used for identifying different variants when modifying the same AnimationClip multiple times </summary>
        [SerializeField, HideInInspector] private string setId = "";
        [SerializeField, HideInInspector] private int setIdHash = 0;
        public void AssignID(string name) { setId = name; setIdHash = setId.GetHashCode(); }
        public string SetID { get { return setId; } }
        public int SetIDHash { get { return setIdHash; } }
        public AnimationClip SettingsForClip { get { return settingsForClip; } }
        public void OnConstructed(AnimationClip clip, int hash) { settingsForClip = clip; setIdHash = hash; Main = new ElasticnessSet(); }

        public ADClipSettings_Elasticness Copy(ADClipSettings_Elasticness to, bool noCopy)
        {
            ADClipSettings_Elasticness cpy = to;
            if (noCopy == false) cpy = (ADClipSettings_Elasticness)MemberwiseClone();

            cpy.LimbsSets = new List<ElasticnessSet>();
            for (int i = 0; i < LimbsSets.Count; i++)
            {
                ElasticnessSet nSet = LimbsSets[i].Copy();
                cpy.LimbsSets.Add(nSet);
            }
            
            cpy.setId = to.setId;
            cpy.setIdHash = to.setIdHash;
            PasteValuesTo(this, cpy);

            return cpy;
        }


        public void RefreshSetsWith(AnimationDesignerSave save)
        {
            for (int l = 0; l < save.Limbs.Count; l++)
            {
                var limb = save.Limbs[l];

                bool already = false;
                for (int i = 0; i < LimbsSets.Count; i++)
                {
                    if (LimbsSets[i].ID == limb.GetName && LimbsSets[i].Index == limb.GetIndex)
                    {
                        already = true;
                        break;
                    }
                }

                if (!already)
                {
                    ElasticnessSet nSet = new ElasticnessSet(false, limb.GetName, limb.GetIndex);
                    if (SettingsForClip) if (SettingsForClip.hasGenericRootTransform || SettingsForClip.hasRootCurves) nSet.MotionInfluence = 0f;
                    LimbsSets.Add(nSet);
                    save._SetDirty();
                }
            }
        }


        internal static void PasteValuesTo(ADClipSettings_Elasticness from, ADClipSettings_Elasticness to)
        {

            for (int i = 0; i < from.LimbsSets.Count; i++)
            {
                if (!to.LimbsSets.ContainsIndex(i, true)) return;

                if (from.LimbsSets[i].Index == to.LimbsSets[i].Index)
                {
                    ElasticnessSet.PasteValuesTo(from.LimbsSets[i], to.LimbsSets[i]);
                }
            }
        }


        public ElasticnessSet GetElasticnessSettingsForLimb(ADArmatureLimb selectedLimb, AnimationDesignerSave setup)
        {
            for (int i = 0; i < LimbsSets.Count; i++)
            {
                var ls = LimbsSets[i];

                if (ls.Index == selectedLimb.GetIndex)
                {
                    return ls;
                }
            }

            ElasticnessSet set = new ElasticnessSet(false, selectedLimb.GetName, selectedLimb.GetIndex);
            LimbsSets.Add(set);

            if (setup != null) setup._SetDirty();

            return set;
        }


#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
        [System.Serializable]
        public class ElasticnessSet
        {
            public int Index;
            public string ID;

            public bool Enabled = false;
            public float Blend = 1f;
            public AnimationCurve BlendEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);

            public bool OverrideBoneBlending = false;
            public List<float> BoneBlendOverrides = new List<float>();
            [SerializeField] private List<string> boneBlendOverrideKeys = new List<string>();

            public bool RotationsElasticness = true;
            public float RotationsBlend = 0.7f;
            public float RotationsRapidity = 0.7f;
            public float RotationsDamping = 0.25f;
            public float RotationsSwinginess = 0.6f;
            public float RotationInfluence = 1f;
            public bool EulerMode = false;

            public bool OnMovementElasticness = false;
            public float OnMoveBlend = 0f;
            public float MoveRapidity = 0.6f;
            public float MoveDamping = 0.3f;
            public float MoveSmoothing = 0.6f;
            public float MoveMildRotate = 0f;
            public float MoveStretch = 0f;

            public float MotionInfluence = 1f;
            [NonSerialized] public Vector3 TempInfluenceOffset = Vector3.zero;
            [NonSerialized] public Quaternion TempRotInfluenceOffset = Quaternion.identity;

            public static ElasticnessSet CopyingFromRef = null;
            public static ElasticnessSet CopyingFrom = null;

            public ElasticnessSet Copy()
            {
                ElasticnessSet cpy = (ElasticnessSet)MemberwiseClone();
                cpy.blendCurveEditor = null;
                cpy.BoneBlendOverrides = BoneBlendOverrides == null ? new List<float>() : new List<float>(BoneBlendOverrides);
                cpy.boneBlendOverrideKeys = boneBlendOverrideKeys == null ? new List<string>() : new List<string>(boneBlendOverrideKeys);

                return cpy;
            }

            public static void PasteValuesTo(ElasticnessSet from, ElasticnessSet to)
            {
                to.BlendEvaluation = AnimationDesignerWindow.CopyCurve(from.BlendEvaluation);
                to.Blend = from.Blend;
                to.Enabled = from.Enabled;
                to.EulerMode = from.EulerMode;

                to.OverrideBoneBlending = from.OverrideBoneBlending;
                to.BoneBlendOverrides = from.BoneBlendOverrides == null ? new List<float>() : new List<float>(from.BoneBlendOverrides);
                to.boneBlendOverrideKeys = new List<string>();

                to.RotationsElasticness = from.RotationsElasticness;
                to.MotionInfluence = from.MotionInfluence;
                to.RotationsBlend = from.RotationsBlend;
                to.RotationsRapidity = from.RotationsRapidity;
                to.RotationsDamping = from.RotationsDamping;
                to.RotationsSwinginess = from.RotationsSwinginess;

                to.OnMovementElasticness = from.OnMovementElasticness;
                to.OnMoveBlend = from.OnMoveBlend;
                to.MoveRapidity = from.MoveRapidity;
                to.MoveDamping = from.MoveDamping;
                to.MoveSmoothing = from.MoveSmoothing;
                to.MoveMildRotate = from.MoveMildRotate;
            }

            public ElasticnessSet(bool enabled = false, string id = "", int index = -1, float blend = 1f)
            {
                Enabled = enabled;
                Index = index;
                ID = id;
                Blend = blend;
                //BlendEvaluation = AnimationDesignerWindow.GetExampleCurve(0f, 1f, 0.4f, 1f, 0.4f);
            }

            /// <summary> Keep weights attached to existing bones and initialize added bones from their global blend </summary>
            internal void EnsureBoneBlendOverrides(List<ADBoneID> bones, bool useBoneOrder = false)
            {
                if (bones == null) return;
                if (BoneBlendOverrides == null) BoneBlendOverrides = new List<float>();
                if (boneBlendOverrideKeys == null) boneBlendOverrideKeys = new List<string>();

                if (useBoneOrder) boneBlendOverrideKeys.Clear();

                // Pasted settings bind by bone order, allowing values to be transferred between different limbs
                if (boneBlendOverrideKeys.Count == 0 || boneBlendOverrideKeys.Count != BoneBlendOverrides.Count)
                {
                    for (int i = BoneBlendOverrides.Count; i < bones.Count; i++) BoneBlendOverrides.Add(bones[i].ElasticnessBlend);

                    if (BoneBlendOverrides.Count > bones.Count) BoneBlendOverrides.RemoveRange(bones.Count, BoneBlendOverrides.Count - bones.Count);

                    boneBlendOverrideKeys.Clear();

                    for (int i = 0; i < bones.Count; i++) boneBlendOverrideKeys.Add(GetBoneBlendKey(bones[i]));

                    return;
                }

                bool matchingBones = boneBlendOverrideKeys.Count == bones.Count;

                for (int i = 0; matchingBones && i < bones.Count; i++) matchingBones = boneBlendOverrideKeys[i] == GetBoneBlendKey(bones[i]);

                if (matchingBones) return;

                List<float> updatedBlends = new List<float>(bones.Count);
                List<string> updatedKeys = new List<string>(bones.Count);

                for (int i = 0; i < bones.Count; i++)
                {
                    string key = GetBoneBlendKey(bones[i]);
                    int previousIndex = boneBlendOverrideKeys.IndexOf(key);
                    float blend = previousIndex >= 0 ? BoneBlendOverrides[previousIndex] : bones[i].ElasticnessBlend;

                    updatedBlends.Add(blend);
                    updatedKeys.Add(key);
                }

                BoneBlendOverrides = updatedBlends;
                boneBlendOverrideKeys = updatedKeys;
            }

            private static string GetBoneBlendKey(ADBoneID bone) => string.IsNullOrEmpty(bone.BonePath) ? bone.BoneName : bone.BonePath;

            internal float GetBoneBlend(int index, ADBoneID bone)
            {
                if (!OverrideBoneBlending) return bone.ElasticnessBlend;
                if (BoneBlendOverrides == null) return bone.ElasticnessBlend;
                if (index < 0 || index >= BoneBlendOverrides.Count) return bone.ElasticnessBlend;

                return BoneBlendOverrides[index];
            }

            [NonSerialized] private ADInlineCurveEditor.FieldState blendCurveEditor;

            internal void DrawTopGUI(string title = "", float ghostMultiplier = float.NaN)
            {
                bool previousEnabled = GUI.enabled;

                EditorGUILayout.BeginHorizontal();

                Enabled = EditorGUILayout.Toggle(Enabled, GUILayout.Width(24));

                if (!string.IsNullOrEmpty(title))
                {
                    EditorGUILayout.LabelField(title + " : Limb Elasticity Settings", ADGUIResources.HeaderStyle);
                }

                EditorGUILayout.EndHorizontal();

                GUILayout.Space(5);

                GUI.enabled = previousEnabled && Enabled;

                Blend = ADFields.Slider("Full Blend:", Blend, 0f, 1f);

                if (!float.IsNaN(ghostMultiplier))
                {
                    Rect sliderRect = GUILayoutUtility.GetLastRect();
                    sliderRect.xMin += EditorGUIUtility.labelWidth;
                    sliderRect.width -= EditorGUIUtility.fieldWidth + 5f;

                    // Unity hides the slider when less than 50 pixels remain beside the number field
                    if (sliderRect.width >= 50f) AnimationDesignerWindow.DrawSliderProgress(Blend * ghostMultiplier, 0f, 0f, sliderRect);
                }

                if (blendCurveEditor == null) blendCurveEditor = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };

                AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;
                UnityEngine.Object undoTarget = owner && owner.EnableUndo ? owner.S : null;
                float progress = owner ? owner.LastAnimationProgress : 0f;
                float snap = owner && owner.KeyframeMode ? owner.NormalizedKeyframeInterval : 0f;

                if (ADInlineCurveEditor.DrawField(ref BlendEvaluation, blendCurveEditor, new GUIContent("Blend Along Clip Time"), new Rect(0f, 0f, 1f, 1f), progress, snap, undoTarget: undoTarget, owner: owner, onScrub: owner ? (Action<float>)owner.PreviewAnimationProgress : null, labelWidth: 150f))
                {
                    if (owner && owner.S) owner.S._SetDirty();

                    if (owner)
                    {
                        owner.SampleCurrentAnimation();
                        owner.Repaint();
                    }

                    SceneView.RepaintAll();
                }


                GUI.enabled = previousEnabled;
            }

            internal void DrawParamsGUI(float optionalBlendGhost, bool drawRotation = true, bool drawMovement = true, bool drawStretch = true)
            {
                bool previousEnabled = GUI.enabled;
                GUI.enabled = previousEnabled && Enabled;
                Color preC = GUI.color;

                if (drawRotation)
                {
                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref RotationsBlend, new GUIContent("  Rotation Based Elasticity", ADGUIResources.Tex_Rotation), ghostMultiplier: optionalBlendGhost);



                    if (RotationsBlend > 0f)
                    {
                        GUILayout.Space(6);
                        EditorGUI.indentLevel++;

                        EulerMode = EditorGUILayout.Toggle("Euler Mode", EulerMode);
                        RotationsRapidity = ADFields.Slider(new GUIContent("Rapidity", "When increased: muscle reaction will become more sudden"), RotationsRapidity, 0f, 1f);
                        RotationsDamping = ADFields.Slider(new GUIContent("Damping", "When small, motion will be more bouncy, when increased it will be calm"), RotationsDamping, 0f, 1f);
                        RotationsSwinginess = ADFields.Slider(new GUIContent( "Swinginess", "When increased it will be more smooth + a bit more subtle"), RotationsSwinginess, 0f, 1f);

                        EditorGUI.indentLevel--;

                        //GUILayout.Space(6);
                        //AnimationDesignerWindow.GUIDrawFloatPercentage(ref RotationInfluence, new GUIContent("Rotation Influence", "If your model rotates on scene with root motion, you can change this value lower to remove object rotation influence on the algorithm"));
                    }


                    ADInspectorGUI.DrawUILine(0.5f, 0.3f, 1, 18, 0.975f);
                }

                if (drawMovement)
                {
                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref OnMoveBlend, new GUIContent("  Position Based Elasticity", ADGUIResources.Tex_Movement), ghostMultiplier: optionalBlendGhost);



                    if (OnMoveBlend > 0f)
                    {
                        GUILayout.Space(6);
                        EditorGUI.indentLevel++;

                        MoveRapidity = ADFields.Slider("Rapidity", MoveRapidity, 0f, 1f);
                        MoveDamping = ADFields.Slider("Damping", MoveDamping, 0f, 1f);
                        MoveSmoothing = ADFields.Slider("Smoothing", MoveSmoothing, 0f, 1f);
                        MoveMildRotate = ADFields.Slider("Milding", MoveMildRotate, 0f, 1f);
                        if (drawStretch) MoveStretch = ADFields.Slider("Stretching", MoveStretch, 0f, 2f);
                        if (MoveStretch > 0f) EditorGUILayout.HelpBox("stretching is changing bone positions, remember to change position baking on this bones", MessageType.None);

                        EditorGUI.indentLevel--;

                        GUILayout.Space(6);
                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref MotionInfluence, new GUIContent("Motion Influence", "If your model moves on scene with root motion, you can change this value lower to remove object movement influence on the algorithm"));

                    }
                }

                GUI.enabled = previousEnabled;
            }
        }
    }

}