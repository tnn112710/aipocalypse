using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_RetargetOffsets : ADCustomModuleBase
    {
        public override string ModuleTitleName { get { return "Utilities/Retargeting Offsets"; } }
        public override bool GUIFoldable { get { return false; } }
        public override bool SupportBlending { get { return true; } }

        public override EScriptableInstanceType InstanceType => EScriptableInstanceType.Preset;

        public GameObject SourceModel;
        public GameObject RetargetedModel;

        [System.Serializable]
        public class BindPoseCorrectionData
        {
            // Store the opt-out so previously captured data also defaults to enabled.
            public bool correctionDisabled;
            [Range(0f, 1f)] public float blend = 1f;
            public bool Calibrate = true;
            public string boneName;
            public string bonePath;
            public Vector3 targetDefaultLocalPosition;
            public Quaternion targetDefaultLocalRotation = Quaternion.identity;
            [SerializeField, HideInInspector] public bool targetDefaultLocalPoseCaptured;
            public Vector3 targetBindPosition;
            public Quaternion targetBindRotation = Quaternion.identity;
            [SerializeField, HideInInspector] public bool targetBindRotationCaptured;
            public Vector3 positionCorrection;
            public Quaternion rotationCorrection = Quaternion.identity;
        }

        public List<BindPoseCorrectionData> correctionData = new List<BindPoseCorrectionData>();
        [SerializeField, HideInInspector] private string captureReport;
        [SerializeField, HideInInspector] private bool captureHasWarnings;

        private class BoneCorrection
        {
            public Transform bone;
            public BindPoseCorrectionData correction;
            public Vector3 positionMask;
            public bool rotationAnimated;
            public Quaternion targetBindRotation;
            public bool hasTargetBindRotation;

            public Vector3 bindPoseLocalPos;
            public Quaternion bindPoseLocalRot;
        }

        [System.NonSerialized] private Transform boundRoot;
        [System.NonSerialized] private AnimationClip boundClip;
        [System.NonSerialized] private List<BoneCorrection> boundCorrections;
        [System.NonSerialized] private bool showBoneSelection = true;
        [System.NonSerialized] private Vector2 boneSelectionScroll;

        ADClipSettings_Modificators.ModificatorSet.EOrder _updateOrder = ADClipSettings_Modificators.ModificatorSet.EOrder.AffectIK;

        public override void InspectorGUI_ModuleBody(float clipProgress, ADClipSettings_Main _anim_MainSet, AnimationDesignerSave s, ADClipSettings_CustomModules cModule, ADClipSettings_CustomModules.CustomModuleSet set)
        {
            EditorGUILayout.HelpBox("Capture source and target mesh bind poses, then apply their local position and rotation differences before IK. Use this for clips containing source-rig Transform curves.", MessageType.Info);

            GUILayout.Space(4);
            EditorGUILayout.HelpBox("Corrections are stored in this module asset! Use a separate module instance for a different source/target pair. Bone paths or unique bone names must match.", MessageType.None);
            GUILayout.Space(4);

            EditorGUI.BeginChangeCheck();

            GameObject source = EditorGUILayout.ObjectField("Animation Source Model:", SourceModel, typeof(GameObject), true) as GameObject;
            GameObject target = EditorGUILayout.ObjectField("Current Model:", RetargetedModel, typeof(GameObject), true) as GameObject;

            if (EditorGUI.EndChangeCheck())
            {
                #region Undo Support
                Undo.RecordObject(this, "Change retarget models");
                #endregion
                SourceModel = source;
                RetargetedModel = target;
                correctionData.Clear();
                captureReport = "Models changed. Capture the bind pose corrections again.";
                captureHasWarnings = false;
                InvalidateBindings();
                EditorUtility.SetDirty(this);
            }

            GameObject editedModel = s != null && s.LatestAnimator != null ? s.LatestAnimator.gameObject : null;
            GameObject captureTarget = RetargetedModel != null ? RetargetedModel : editedModel;

            bool preGUIEnabled = GUI.enabled;
            GUI.enabled = preGUIEnabled && SourceModel != null && captureTarget != null;


            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Capture bind pose corrections")) CaptureBindPoseCorrections(captureTarget);
            
            if (GUILayout.Button(new GUIContent("Capture (_ to space)", "Match target bone names and hierarchy paths with underscores treated as spaces (some 3d modelling programs tend to replace spaces into underscores, then generating bone naming conflicts). Bone names are not changed.")))
                CaptureBindPoseCorrections(captureTarget, true);

            EditorGUILayout.EndHorizontal();


            GUI.enabled = preGUIEnabled;

            EditorGUILayout.LabelField("Correction data count: " + correctionData.Count);
            DrawBoneSelection();

            if (!string.IsNullOrEmpty(captureReport))
            {
                EditorGUILayout.HelpBox(captureReport, captureHasWarnings ? MessageType.Warning : MessageType.Info);
            }

            GUILayout.Space(4);

            var updateOrder = GetVariable("Update Order:", set, (int)ADClipSettings_Modificators.ModificatorSet.EOrder.AffectIK);
            updateOrder.HideFlag = true;
            ADClipSettings_Modificators.ModificatorSet.EOrder order = (ADClipSettings_Modificators.ModificatorSet.EOrder)updateOrder.GetIntValue();
            order = (ADClipSettings_Modificators.ModificatorSet.EOrder)EditorGUILayout.EnumPopup("Update Order: ", order);
            updateOrder.SetValue((int)order);
            _updateOrder = order;
        }

        private void DrawBoneSelection()
        {
            if (correctionData.Count == 0) return;

            showBoneSelection = EditorGUILayout.Foldout(showBoneSelection, "Bones to correct", true);
            if (!showBoneSelection) return;

            EditorGUILayout.LabelField("Bone blend is multiplied by the module blend.:", EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select all")) SetAllCorrectionsEnabled(true);
            if (GUILayout.Button("Select none")) SetAllCorrectionsEnabled(false);
            EditorGUILayout.EndHorizontal();

            boneSelectionScroll = EditorGUILayout.BeginScrollView(boneSelectionScroll,
                GUILayout.Height(Mathf.Min(250f, correctionData.Count * (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) + 8f)));

            foreach (BindPoseCorrectionData data in correctionData)
            {
                if (data == null) continue;

                bool enabled;
                float blend;
                bool calibrate;

                EditorGUILayout.BeginHorizontal();
                enabled = EditorGUILayout.ToggleLeft(new GUIContent(data.boneName + ":", data.bonePath), !data.correctionDisabled, GUILayout.MinWidth(100f));
                blend = ADFields.Slider(data.blend, 0f, 1f, GUILayout.MinWidth(100f));

                calibrate = GUILayout.Toggle(data.Calibrate, new GUIContent("Calibrate", "Set this bone toward the target bind position and rotation instead of adding the source-to-target correction."), GUILayout.Width(78f));

                EditorGUILayout.EndHorizontal();
                if (enabled == !data.correctionDisabled && blend == data.blend && calibrate == data.Calibrate) continue;

                #region Undo Support
                Undo.RecordObject(this, "Change bone correction settings");
                #endregion
                data.correctionDisabled = !enabled;
                data.blend = blend;
                data.Calibrate = calibrate;
                InvalidateBindings();

                EditorUtility.SetDirty(this);
            }

            EditorGUILayout.EndScrollView();
        }

        private void SetAllCorrectionsEnabled(bool enabled)
        {
            #region Undo Support
            Undo.RecordObject(this, "Change all bone correction selections");
            #endregion

            foreach (BindPoseCorrectionData data in correctionData)
                if (data != null) data.correctionDisabled = !enabled;

            InvalidateBindings();

            EditorUtility.SetDirty(this);
        }

        /// <summary> Reads mesh bind matrices without posing either model or modifying their meshes. </summary>
        public bool CaptureBindPoseCorrections(GameObject targetModel, bool targetUnderscoresAsSpaces = false)
        {
            #region Undo Support
            Undo.RecordObject(this, "Capture retarget bind poses");
            #endregion
            correctionData.Clear();
            InvalidateBindings();

            List<string> warnings = new List<string>();

            if (SourceModel == null || targetModel == null)
            {
                warnings.Add("Provide a source model and an edited or explicit target model.");
                return FinishCapture(warnings);
            }

            Dictionary<Transform, Matrix4x4> sourcePoses = ReadLocalBindPoses(SourceModel.transform, warnings);
            Dictionary<Transform, Matrix4x4> targetPoses = ReadLocalBindPoses(targetModel.transform, warnings);
            Dictionary<string, Transform> sourcePaths = new Dictionary<string, Transform>();
            Dictionary<string, Transform> sourceNames = new Dictionary<string, Transform>();
            Dictionary<string, Transform> targetNames = new Dictionary<string, Transform>();

            foreach (Transform bone in sourcePoses.Keys)
            {
                AddUnique(sourcePaths, AnimationUtility.CalculateTransformPath(bone, SourceModel.transform), bone);
                AddUnique(sourceNames, bone.name, bone);
            }

            foreach (Transform bone in targetPoses.Keys)
            {
                AddUnique(targetNames, targetUnderscoresAsSpaces ? bone.name.Replace('_', ' ') : bone.name, bone);
            }

            foreach (KeyValuePair<Transform, Matrix4x4> target in targetPoses)
            {
                string path = AnimationUtility.CalculateTransformPath(target.Key, targetModel.transform);
                string matchPath = targetUnderscoresAsSpaces ? path.Replace('_', ' ') : path;
                string matchName = targetUnderscoresAsSpaces ? target.Key.name.Replace('_', ' ') : target.Key.name;

                Transform sourceBone;

                if (!sourcePaths.TryGetValue(matchPath, out sourceBone) || sourceBone == null)
                {
                    if (targetNames[matchName] == null || !sourceNames.TryGetValue(matchName, out sourceBone) || sourceBone == null)
                    {
                        warnings.Add("No unique source match for " + path + ".");
                        continue;
                    }
                }

                Matrix4x4 sourcePose = sourcePoses[sourceBone];
                Transform targetDefaultBone = GetDefaultTransform(target.Key);

                correctionData.Add(new BindPoseCorrectionData
                {
                    boneName = target.Key.name,
                    bonePath = path,
                    targetDefaultLocalPosition = targetDefaultBone.localPosition,
                    targetDefaultLocalRotation = targetDefaultBone.localRotation,
                    targetDefaultLocalPoseCaptured = true,
                    targetBindPosition = target.Value.GetColumn(3),
                    targetBindRotation = target.Value.rotation,
                    targetBindRotationCaptured = true,
                    positionCorrection = (Vector3)target.Value.GetColumn(3) - (Vector3)sourcePose.GetColumn(3),
                    rotationCorrection = target.Value.rotation * Quaternion.Inverse(sourcePose.rotation)
                });

            }

            return FinishCapture(warnings);
        }

        private bool FinishCapture(List<string> warnings)
        {
            captureHasWarnings = warnings.Count > 0 || correctionData.Count == 0;
            captureReport = "Captured " + correctionData.Count + " bone corrections.";

            for (int i = 0; i < Mathf.Min(warnings.Count, 6); i++) captureReport += "\n" + warnings[i];
            if (warnings.Count > 6) captureReport += "\nSee the Console for all " + warnings.Count + " warnings.";
            if (warnings.Count > 0) Debug.LogWarning("Retarget bind pose capture:\n" + string.Join("\n", warnings.ToArray()), this);
            
            EditorUtility.SetDirty(this);
            
            return correctionData.Count > 0;
        }

        private static void AddUnique(Dictionary<string, Transform> map, string key, Transform bone)
        {
            Transform existing;
            if (map.TryGetValue(key, out existing)) { if (existing != bone) map[key] = null; }
            else map.Add(key, bone);
        }

        private static Dictionary<Transform, Matrix4x4> ReadLocalBindPoses(Transform root, List<string> warnings)
        {
            Dictionary<Transform, Matrix4x4> modelPoses = new Dictionary<Transform, Matrix4x4>();

            HashSet<Transform> invalid = new HashSet<Transform>();
            HashSet<Transform> fallbackTransforms = new HashSet<Transform>();

            List<SkinnedMeshRenderer> skins = new List<SkinnedMeshRenderer>(root.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            skins.Sort((a, b) => b.bones.Length.CompareTo(a.bones.Length));

            foreach (SkinnedMeshRenderer skin in skins)
            {
                if (skin.sharedMesh == null) continue;

                Transform[] bones = skin.bones;
                Matrix4x4[] bindPoses = skin.sharedMesh.bindposes;

                if (bones.Length != bindPoses.Length)
                {
                    warnings.Add(root.name + "/" + skin.name + ": bone and bind pose counts differ; mesh skipped.");
                    continue;
                }

                Matrix4x4 rendererPose = ReferencePoseInModel(skin.transform, root, null, fallbackTransforms);

                for (int i = 0; i < bones.Length; i++)
                {
                    Transform bone = bones[i];

                    if (bone == null || bone == root || !bone.IsChildOf(root)) continue;

                    // Prefer the first usable bind pose from the meshes with the most bones.
                    // A smaller mesh must not invalidate a pose already supplied by another mesh.
                    if (modelPoses.ContainsKey(bone)) continue;

                    if (!bindPoses[i].ValidTRS() || bindPoses[i].determinant == 0f)
                    {
                        invalid.Add(bone);
                        continue;
                    }

                    Matrix4x4 pose = rendererPose * bindPoses[i].inverse;
                    if (!pose.ValidTRS() || pose.determinant == 0f)
                    {
                        invalid.Add(bone);
                        continue;
                    }

                    modelPoses.Add(bone, pose);
                    invalid.Remove(bone);
                }
            }

            Dictionary<Transform, Matrix4x4> localPoses = new Dictionary<Transform, Matrix4x4>();

            foreach (KeyValuePair<Transform, Matrix4x4> bone in modelPoses)
            {
                if (HasInvalidAncestor(bone.Key, root, invalid))
                {
                    warnings.Add(root.name + "/" + bone.Key.name + ": no valid mesh bind pose for this bone or an ancestor after checking all skinned meshes; bone skipped.");
                    continue;
                }

                Matrix4x4 parentPose = ReferencePoseInModel(bone.Key.parent, root, modelPoses, fallbackTransforms);
                Matrix4x4 localPose = parentPose.inverse * bone.Value;

                if (!localPose.ValidTRS() || localPose.determinant <= 0f)
                {
                    warnings.Add(root.name + "/" + bone.Key.name + ": unsupported singular, mirrored or sheared local bind pose; bone skipped.");
                    continue;
                }

                localPoses.Add(bone.Key, localPose);
            }

            if (localPoses.Count == 0) warnings.Add(root.name + ": no usable skinned bone bind poses found.");

            if (fallbackTransforms.Count > 0)
                warnings.Add(root.name + ": used scene transforms for " + fallbackTransforms.Count + " renderer/helper transforms without mesh bind data or prefab defaults. Keep these transforms in their rest pose when capturing.");

            return localPoses;
        }

        private static Transform GetDefaultTransform(Transform bone)
        {
            Transform prefabBone = PrefabUtility.GetCorrespondingObjectFromSource(bone);
            return prefabBone != null ? prefabBone : bone;
        }

        private static bool HasInvalidAncestor(Transform bone, Transform root, HashSet<Transform> invalid)
        {
            for (Transform current = bone; current != null && current != root; current = current.parent)
                if (invalid.Contains(current)) return true;

            return false;
        }

        private static Matrix4x4 ReferencePoseInModel(Transform bone, Transform root, Dictionary<Transform, Matrix4x4> poses, HashSet<Transform> fallbacks)
        {
            if (bone == null || bone == root) return Matrix4x4.identity;

            Matrix4x4 pose;

            if (poses != null && poses.TryGetValue(bone, out pose)) return pose;

            Transform reference = PrefabUtility.GetCorrespondingObjectFromSource(bone);

            if (reference == null)
            {
                reference = bone;
                if (!EditorUtility.IsPersistent(bone)) fallbacks.Add(bone);
            }

            return ReferencePoseInModel(bone.parent, root, poses, fallbacks) * Matrix4x4.TRS(reference.localPosition, reference.localRotation, reference.localScale);
        }

        private void InvalidateBindings()
        {
            boundRoot = null;
            boundClip = null;
            boundCorrections = null;
        }

        private void OnValidate() { InvalidateBindings(); }

        public override void OnResetState(ADClipSettings_CustomModules.CustomModuleSet customModuleSet)
        {
            base.OnResetState(customModuleSet);

            var updateOrder = GetVariable("Update Order:", customModuleSet, (int)ADClipSettings_Modificators.ModificatorSet.EOrder.AffectIK);
            _updateOrder = (ADClipSettings_Modificators.ModificatorSet.EOrder)updateOrder.GetIntValue();

            InvalidateBindings();
        }

        private void BindCorrections(Transform root, AnimationClip clip)
        {
            boundRoot = root;
            boundClip = clip;

            boundCorrections = new List<BoneCorrection>();
            Dictionary<string, Transform> names = new Dictionary<string, Transform>();
            Dictionary<string, Transform> paths = new Dictionary<string, Transform>();
            Dictionary<string, Transform> normalizedNames = new Dictionary<string, Transform>();
            Dictionary<string, Transform> normalizedPaths = new Dictionary<string, Transform>();
            BuildBoneLookups(root, names, paths, normalizedNames, normalizedPaths);

            Dictionary<string, Transform> defaultNames = null;
            Dictionary<string, Transform> defaultPaths = null;
            Dictionary<string, Transform> normalizedDefaultNames = null;
            Dictionary<string, Transform> normalizedDefaultPaths = null;

            if (RetargetedModel != null)
            {
                defaultNames = new Dictionary<string, Transform>();
                defaultPaths = new Dictionary<string, Transform>();
                normalizedDefaultNames = new Dictionary<string, Transform>();
                normalizedDefaultPaths = new Dictionary<string, Transform>();
                BuildBoneLookups(RetargetedModel.transform, defaultNames, defaultPaths, normalizedDefaultNames, normalizedDefaultPaths);
            }

            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
            HashSet<Transform> used = new HashSet<Transform>();
            int missing = 0;

            // Data captured before calibration was added has no stored target rotation.
            // Resolve it once from the edited model's mesh bind pose so old captures work too.
            Dictionary<Transform, Matrix4x4> targetBindPoses = null;
            for (int i = 0; i < correctionData.Count; i++)
            {
                BindPoseCorrectionData data = correctionData[i];
                if (data != null && data.Calibrate && !data.targetBindRotationCaptured)
                {
                    targetBindPoses = ReadLocalBindPoses(root, new List<string>());
                    break;
                }
            }

            foreach (BindPoseCorrectionData data in correctionData)
            {
                if (data == null) continue;

                Transform bone = ResolveBone(data, names, paths, normalizedNames, normalizedPaths);

                if (bone == null || bone == root || !used.Add(bone)) { missing++; continue; }

                Vector3 defaultLocalPosition = data.targetDefaultLocalPosition;
                Quaternion defaultLocalRotation = data.targetDefaultLocalRotation;

                if (!data.targetDefaultLocalPoseCaptured)
                {
                    Transform defaultBone = defaultNames == null ? null :
                        ResolveBone(data, defaultNames, defaultPaths, normalizedDefaultNames, normalizedDefaultPaths);

                    if (defaultBone == null) defaultBone = bone;
                    defaultBone = GetDefaultTransform(defaultBone);

                    defaultLocalPosition = defaultBone.localPosition;
                    defaultLocalRotation = defaultBone.localRotation;
                }

                BoneCorrection bound = new BoneCorrection
                {
                    bone = bone,
                    correction = data,
                    targetBindRotation = data.targetBindRotation,
                    hasTargetBindRotation = data.targetBindRotationCaptured,
                    bindPoseLocalPos = defaultLocalPosition,
                    bindPoseLocalRot = defaultLocalRotation
                };

                Matrix4x4 targetBindPose;
                if (!bound.hasTargetBindRotation && targetBindPoses != null && targetBindPoses.TryGetValue(bone, out targetBindPose))
                {
                    bound.targetBindRotation = targetBindPose.rotation;
                    bound.hasTargetBindRotation = true;
                }

                string path = AnimationUtility.CalculateTransformPath(bone, root);

                foreach (EditorCurveBinding binding in bindings)
                {
                    if (binding.type != typeof(Transform) || binding.path != path) continue;
                    if (binding.propertyName == "m_LocalPosition.x") bound.positionMask.x = 1f;
                    else if (binding.propertyName == "m_LocalPosition.y") bound.positionMask.y = 1f;
                    else if (binding.propertyName == "m_LocalPosition.z") bound.positionMask.z = 1f;
                    else if (binding.propertyName.StartsWith("m_LocalRotation.") || binding.propertyName.StartsWith("localEulerAngles")) bound.rotationAnimated = true;
                }

                boundCorrections.Add(bound);
            }

            if (missing > 0)
                Debug.LogWarning("Retarget offsets: " + missing + " captured bones could not be uniquely resolved on the edited model.", this);
        }

        private static void BuildBoneLookups(Transform root, Dictionary<string, Transform> names, Dictionary<string, Transform> paths, Dictionary<string, Transform> normalizedNames, Dictionary<string, Transform> normalizedPaths)
        {
            foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
            {
                AddUnique(names, bone.name, bone);
                string path = AnimationUtility.CalculateTransformPath(bone, root);
                AddUnique(paths, path, bone);
                AddUnique(normalizedNames, bone.name.Replace('_', ' '), bone);
                AddUnique(normalizedPaths, path.Replace('_', ' '), bone);
            }
        }

        private static Transform ResolveBone(BindPoseCorrectionData data, Dictionary<string, Transform> names, Dictionary<string, Transform> paths, Dictionary<string, Transform> normalizedNames, Dictionary<string, Transform> normalizedPaths)
        {
            Transform bone = null;

            if (!string.IsNullOrEmpty(data.bonePath)) 
                paths.TryGetValue(data.bonePath, out bone);

            if (bone == null && !string.IsNullOrEmpty(data.bonePath))
                normalizedPaths.TryGetValue(data.bonePath.Replace('_', ' '), out bone);

            if (bone == null && !string.IsNullOrEmpty(data.boneName)) 
                names.TryGetValue(data.boneName, out bone);

            if (bone == null && !string.IsNullOrEmpty(data.boneName))
                normalizedNames.TryGetValue(data.boneName.Replace('_', ' '), out bone);

            return bone;
        }

        public override void OnPreUpdateSampling(AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules.CustomModuleSet set, ref float animProgress, ref float animationProgressClipTime)
        {
            base.OnPreUpdateSampling(s, anim_MainSet, set, ref animProgress, ref animationProgressClipTime);

            if (s == null || s.LatestAnimator == null || anim_MainSet == null || anim_MainSet.settingsForClip == null || correctionData.Count == 0) return;

            if (boundCorrections == null || boundRoot != s.LatestAnimator || boundClip != anim_MainSet.settingsForClip)
                BindCorrections(s.LatestAnimator, anim_MainSet.settingsForClip);

            float moduleBlend = GetEvaluatedBlend(set, animProgress);

            foreach (BoneCorrection bound in boundCorrections)
            {
                if (bound.bone == null || bound.correction.correctionDisabled) continue;
                if (bound.correction.Calibrate == false) continue;

                bound.bone.localPosition = bound.bindPoseLocalPos;
                bound.bone.localRotation = bound.bindPoseLocalRot;
            }
        }

        public override void OnBeforeIKUpdate(float animationProgress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, ADClipSettings_CustomModules.CustomModuleSet set)
        {
            base.OnBeforeIKUpdate(animationProgress, deltaTime, s, anim_MainSet, customModules, set);
            if (_updateOrder != ADClipSettings_Modificators.ModificatorSet.EOrder.BeforeEverything) return;
            UpdateRetargetOffsets(animationProgress, s, anim_MainSet, set);
        }

        public override void OnInheritElasticnessUpdate(float animationProgress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, ADClipSettings_CustomModules.CustomModuleSet set)
        {
            base.OnInheritElasticnessUpdate(animationProgress, deltaTime, s, anim_MainSet, customModules, set);
            if (_updateOrder != ADClipSettings_Modificators.ModificatorSet.EOrder.InheritElasticity) return;
            UpdateRetargetOffsets(animationProgress, s, anim_MainSet, set);
        }

        public override void OnInfluenceIKUpdate(float animationProgress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, ADClipSettings_CustomModules.CustomModuleSet set)
        {
            base.OnInfluenceIKUpdate(animationProgress, deltaTime, s, anim_MainSet, customModules, set);
            if (_updateOrder != ADClipSettings_Modificators.ModificatorSet.EOrder.AffectIK) return;
            UpdateRetargetOffsets(animationProgress, s, anim_MainSet, set);
        }

        public override void OnLastUpdate(float animationProgress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, ADClipSettings_CustomModules.CustomModuleSet set)
        {
            base.OnLastUpdate(animationProgress, deltaTime, s, anim_MainSet, customModules, set);
            if (_updateOrder != ADClipSettings_Modificators.ModificatorSet.EOrder.Last_Override) return;
            UpdateRetargetOffsets(animationProgress, s, anim_MainSet, set);
        }

        private void UpdateRetargetOffsets(float animationProgress, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules.CustomModuleSet set)
        {

            if (s == null || s.LatestAnimator == null || anim_MainSet == null || anim_MainSet.settingsForClip == null || correctionData.Count == 0) return;

            float moduleBlend = GetEvaluatedBlend(set, animationProgress);
            if (moduleBlend <= 0f) return;

            if (boundCorrections == null || boundRoot != s.LatestAnimator || boundClip != anim_MainSet.settingsForClip)
                BindCorrections(s.LatestAnimator, anim_MainSet.settingsForClip);

            foreach (BoneCorrection bound in boundCorrections)
            {
                if (bound.bone == null || bound.correction.correctionDisabled) continue;

                float blend = Mathf.Clamp01(moduleBlend * bound.correction.blend);
                if (blend <= 0f) continue;

                // A wholly unkeyed position already uses the target rig.
                // Unity can zero missing axes of a partially keyed vector, so restore those axes explicitly from the target bind pose.
                if (bound.positionMask != Vector3.zero)
                {
                    Vector3 position = bound.correction.targetBindPosition;

                    position = bound.bone.localPosition + bound.correction.positionCorrection;

                    for (int axis = 0; axis < 3; axis++)
                        if (bound.positionMask[axis] == 0f) position[axis] = bound.correction.targetBindPosition[axis];

                    bound.bone.localPosition = Vector3.LerpUnclamped(bound.bone.localPosition, position, blend);
                }

                if (bound.rotationAnimated)
                {
                    bound.bone.localRotation = Quaternion.SlerpUnclamped(Quaternion.identity, bound.correction.rotationCorrection, blend) * bound.bone.localRotation;
                }
            }
        }
    }

}
