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
    public partial class AnimationDesignerSave : ScriptableObject
    {
        [System.NonSerialized] internal ADGroundingPoseCache GroundingPoseCache;

        public Transform LatestAnimator { get; internal set; }
        public Avatar TargetAvatar;

        public ADArmatureSetup Armature;
        public ADArmaturePose TPose;
        public bool CalibratePelvis = true;

        [HideInInspector] public int _Tips_RootAndHipsMakeSureCounter = 0;


        #region Settings Variables

        // Export Settings
        public bool Export_SetAllOriginalBake = true;
        public bool Export_CopyEvents = true;
        public bool Export_CopyCurves = false;
        public float Export_HipsAndLegsPrecisionBoost = 0.1f;
        public float Export_OptimizeCurves = 0.005f;
        //public float Export_AdaptBakeFramerate = 1f;
        public bool Export_IncludeRootMotionInKeyAnimation = false;
        public bool Export_BakeRootIndividually = false;
        internal AnimationCurve Export_DebugCurve;

        [SerializeField, HideInInspector] private string ExportDirectory = "";

        [SerializeField, HideInInspector] int backCompabilityVersionID = 0;

        [Tooltip("Fundamental project asset for the fbx export. FBX exporter will generate copy of this file but with injected animation clip.")]
        public UnityEngine.GameObject FBXExportReference = null;

        /// <summary> Just for generic rigs </summary>
        [NonSerialized] public Vector3 _Bake_CurrentRootMotionPos = Vector3.zero;
        /// <summary> Just for generic rigs </summary>
        [NonSerialized] public Quaternion _Bake_CurrentRootMotionRot = Quaternion.identity;

        /// <summary> Just for generic rigs </summary>
        internal void ResetRootMotionMods()
        {
            _Bake_CurrentRootMotionPos = Vector3.zero;
            _Bake_CurrentRootMotionRot = Quaternion.identity;
        }

        /// <summary> Just for generic rigs </summary>
        internal void CheckRootMotionMods(Transform t)
        {

        }

        private void Reset()
        {
            // Update to current compability version
            backCompabilityVersionID = 2;
        }

        public void OnOpened()
        {
            EnsureCurveTimeOffsets();
            RefreshCompabilityVersion();
            GetExportDirectory();
        }

        internal string GetExportDirectory()
        {
            if (string.IsNullOrEmpty(ExportDirectory)) return "";
            if (IsValidExportDirectory(ExportDirectory)) return ExportDirectory;

            SetExportDirectory("");

            return "";
        }

        internal void RememberExportDirectory(string directory)
        {
            if (!IsValidExportDirectory(directory)) return;

            SetExportDirectory(directory);
        }

        internal static bool TryResolveExportDirectory(string selected, out string directory)
        {
            directory = "";
            if (string.IsNullOrEmpty(selected)) return false;

            string assets = System.IO.Path.GetFullPath(Application.dataPath).Replace('\\', '/').TrimEnd('/');
            string folder = System.IO.Path.GetFullPath(selected).Replace('\\', '/').TrimEnd('/');
            StringComparison comparison = Application.platform == RuntimePlatform.WindowsEditor ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

            if (!folder.Equals(assets, comparison) && !folder.StartsWith(assets + "/", comparison)) return false;
            if (!System.IO.Directory.Exists(folder)) return false;

            directory = "Assets" + folder.Substring(assets.Length);

            // A folder created in the native picker can exist before Unity imports it
            if (!AssetDatabase.IsValidFolder(directory)) AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            return AssetDatabase.IsValidFolder(directory);
        }

        internal static bool IsValidExportDirectory(string directory)
        {
            if (string.IsNullOrEmpty(directory)) return false;
            if (directory != "Assets" && !directory.StartsWith("Assets/", StringComparison.Ordinal)) return false;
            if (!AssetDatabase.IsValidFolder(directory)) return false;

            return System.IO.Directory.Exists(Application.dataPath + directory.Substring("Assets".Length));
        }

        private void SetExportDirectory(string directory)
        {
            if (ExportDirectory == directory) return;

            ExportDirectory = directory;

            _SetDirty();

            if (!EditorUtility.IsPersistent(this)) return;

#if UNITY_2021_2_OR_NEWER
            AssetDatabase.SaveAssetIfDirty(this);
#else
            AssetDatabase.SaveAssets();
#endif
        }

        void RefreshCompabilityVersion()
        {
            if ( backCompabilityVersionID < 1)
            {
                foreach (var clipset in MainSetupsForClips)
                {
                    if (clipset.Additional_UseHumanoidMecanimIK) clipset.Additional_AnimationSampling = ADClipSettings_Main.EAnimationSamplingMode.Mecanim;
                    else clipset.Additional_AnimationSampling = ADClipSettings_Main.EAnimationSamplingMode.SampleAnimationClip;
                }

                backCompabilityVersionID = 1;

                _SetDirty();
            }

            if (backCompabilityVersionID < 2)
            {
                CalibratePelvis = true;
                backCompabilityVersionID = 2;
                _SetDirty();
            }
        }

        #endregion

        #region Effects Settings Containers Handling


        public T GetSetupForClip<T>(List<T> list, AnimationClip clip, int hash) where T : IADSettings, new()
        {

            CheckForNulls(list);

            bool wasFirst = false;
            T first = default;
            for (int i = 0; i < list.Count; i++)
                if (list[i].SettingsForClip == clip) { first = list[i]; wasFirst = true; break; }


            #region Multiple Animation Design Sets Support

            if (wasFirst)
            {
                if (hash == 0) return first;
                else
                {
                    for (int i = 0; i < list.Count; i++)
                        if (list[i].SettingsForClip == clip)
                            if (list[i].SetIDHash == hash) { return list[i]; }
                }
            }

            #endregion


            T newSet = new T();
            if (list.Count == 0) hash = 0; // Initial preset is zero hash
            newSet.OnConstructed(clip, hash);
            list.Add(newSet);

            return newSet;
        }


        void CheckForNulls<T>(List<T> list) where T : IADSettings
        {
            if (ReferenceEquals(list, CustomModuleSetupsForClips))
            {
                RemoveModuleSetups(set => set == null || !set.SettingsForClip, "Remove Missing Clip Modules");

                return;
            }

            for (int i = list.Count - 1; i >= 0; i--) if (list[i].SettingsForClip == null) list.RemoveAt(i);
        }


        [System.Serializable]
        internal class DesignedClipFolder
        {
            public string Name;
            public bool Collapsed;
            public List<AnimationClip> Clips = new List<AnimationClip>();
        }

        [SerializeField] internal List<DesignedClipFolder> DesignedClipFolders = new List<DesignedClipFolder>();

        /// <summary> Different settings setups for different animation clips </summary>
        public List<ADClipSettings_Main> MainSetupsForClips = new List<ADClipSettings_Main>();

        /// <summary> Gets alternated execution order list for ik limbs </summary>
        internal List<ADArmatureLimb> GetLimbsExecutionList(List<ADClipSettings_IK.IKSet> ikSet)
        {
            for (int l = 0; l < Limbs.Count; l++) Limbs[l].AlternateExecutionIndex = -2;
            bool isAlt = false;

            foreach (var settings in ikSet)
            {
                if (settings == null || !settings.UseAlternateExecutionIndex) continue;

                int index = settings.Index;
                if (index < 0 || index >= Limbs.Count) continue;

                Limbs[index].AlternateExecutionIndex = settings.AlternateExecutionIndex;
                isAlt = true;
            }

            if (!isAlt) return Limbs;

            _AltExecutionOrderLimbs.Clear();
            _AltExecutionOrderLimbs.AddRange(Limbs);
            _AltExecutionOrderLimbs.Sort((a, b) =>
            {
                int order = a.GetExucutionIndex.CompareTo(b.GetExucutionIndex);
                if (order != 0) return order;

                // An explicit slot runs before its default occupant
                bool aMoved = a.AlternateExecutionIndex > -2;
                bool bMoved = b.AlternateExecutionIndex > -2;
                if (aMoved != bMoved) return aMoved ? -1 : 1;

                return a.GetIndex.CompareTo(b.GetIndex);
            });

            return _AltExecutionOrderLimbs;
        }

        /// <summary> Different settings setups for different animation clips </summary>
        public List<ADClipSettings_Elasticness> ElasticnessSetupsForClips = new List<ADClipSettings_Elasticness>();

        /// <summary> Different settings setups for different animation clips </summary>
        public List<ADClipSettings_Modificators> ModificatorsSetupsForClips = new List<ADClipSettings_Modificators>();

        /// <summary> Different settings setups for different animation clips </summary>
        public List<ADClipSettings_IK> IKSetupsForClips = new List<ADClipSettings_IK>();

        /// <summary> Different settings setups for different animation clips </summary>
        public List<ADClipSettings_CustomModules> CustomModuleSetupsForClips = new List<ADClipSettings_CustomModules>();


        //public List<ADClipSettings_Springs> SpringSetupsForClips = new List<ADClipSettings_Springs>();

        /// <summary> Different settings setups for different animation clips </summary>
        public List<ADClipSettings_Morphing> MorphingSetupsForClips = new List<ADClipSettings_Morphing>();



        internal void RemoveSaveDataForClip(AnimationClip toRemove)
        {
            if (!toRemove) return;

            Undo.RegisterCompleteObjectUndo(this, "Remove Clip Design");

            foreach (var folder in DesignedClipFolders) folder.Clips.Remove(toRemove);
            foreach (UtilityProp prop in UtilityProps) prop.Clips.Remove(toRemove);
            AdditionalUtilityProps.RemoveAll(slot => slot.Clip == toRemove);

            RemoveSetupOfClip(MainSetupsForClips, toRemove);
            RemoveSetupOfClip(ElasticnessSetupsForClips, toRemove);
            RemoveSetupOfClip(ModificatorsSetupsForClips, toRemove);
            RemoveSetupOfClip(IKSetupsForClips, toRemove);
            RemoveSetupOfClip(MorphingSetupsForClips, toRemove);

            if (LatestCorrect == toRemove) LatestCorrect = null;

            RemoveModuleSetups(set => set == null || !set.SettingsForClip || set.SettingsForClip == toRemove, removedClip: toRemove);
            RemoveEmptyClip(toRemove);

            _SetDirty();

            if (!EditorUtility.IsPersistent(this)) return;

#if UNITY_2021_2_OR_NEWER
            AssetDatabase.SaveAssetIfDirty(this);
#else
            AssetDatabase.SaveAssets();
#endif
        }


        public void RemoveSetupOfClip<T>(List<T> list, AnimationClip clip) where T : IADSettings, new()
        {
            if (list == null) return;

            if (ReferenceEquals(list, CustomModuleSetupsForClips))
            {
                RemoveModuleSetups(set => set == null || !set.SettingsForClip || set.SettingsForClip == clip, "Remove Clip Modules");

                return;
            }

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] == null)
                {
                    list.RemoveAt(i);

                    continue;
                }

                AnimationClip settingsClip = list[i].SettingsForClip;

                if (settingsClip == null || settingsClip == clip) list.RemoveAt(i);
            }
        }


        #endregion


        #region Additional Designer Sets



        internal int GetCountOfDesignerSetsFor(AnimationClip targetClip)
        {
            int count = 0;

            for (int i = 0; i < MainSetupsForClips.Count; i++)
            {
                if (MainSetupsForClips[i].SettingsForClip == targetClip) count++;
            }

            return 0;
        }


        internal List<ADClipSettings_Main> GetAllDesignerSetsFor(AnimationClip targetClip)
        {
            List<ADClipSettings_Main> mains = new List<ADClipSettings_Main>();
            ADClipSettings_Main rootset = null;

            for (int i = 0; i < MainSetupsForClips.Count; i++)
            {
                if (MainSetupsForClips[i].SettingsForClip == targetClip)
                {
                    if (MainSetupsForClips[i].SetIDHash == 0) rootset = MainSetupsForClips[i];
                    mains.Add(MainSetupsForClips[i]);
                }
            }

            if (rootset != null)
            {
                mains.Remove(rootset);
                mains.Insert(0, rootset);
            }

            return mains;
        }

        #endregion


        #region Main Utilities


        public float ScaleRef { get; private set; }
        public Transform SkelRootBone { get { if (Armature == null) return null; if (Armature.RootBoneReference == null) return null; return Armature.RootBoneReference.TempTransform; } }
        public Transform ReferencePelvis { get { if (Armature == null) return null; if (Armature.PelvisBoneReference == null) return null; return Armature.PelvisBoneReference.TempTransform; } }
        [HideInInspector] public AnimationClip LatestCorrect;
        [NonSerialized] public bool _detectedAvatarHierarchyIssue = false;

        public void UpdateReferences()
        {
            ScaleRef = 0.5f;

            if (Armature != null)
                if (Armature.RootBoneReference != null)
                    if (SkelRootBone && ReferencePelvis) ScaleRef = Vector3.Distance(SkelRootBone.position, ReferencePelvis.position);
        }

        public Vector3 ToLocal(Vector3 p)
        {
            return LatestAnimator.transform.InverseTransformPoint(p);
        }

        public Vector3 ToWorld(Vector3 loc)
        {
            return LatestAnimator.transform.TransformPoint(loc);
        }

        public Transform T { get { return LatestAnimator.transform; } }
        public Transform An { get { return LatestAnimator; } }

        internal void GetArmature(bool askForOverwrite = false)
        {
            if (LatestAnimator == null) return;
            if (SkelRootBone == null) return;

            if (Armature != null)
            {
                if (askForOverwrite)
                {
                    if (!EditorUtility.DisplayDialog("Re-create Aramature?", "Do you want to erase current armature setup (limbs) and generate it again?", "Yes", "No"))
                    {
                        return;
                    }
                }
            }

            if (EditorOwner) EditorOwner.ReleaseUtilityPropPreview();

            Armature = new ADArmatureSetup();

            RefreshSkeleton(LatestAnimator);
            Armature.Prepare(LatestAnimator);

            if (TPose.BonesCoords.Count != Armature.BonesSetup.Count) CaptureTPose();

        }

        internal void GatherBones()
        {
            DampSessionSkeletonReferences(false);
            Armature.GatherBones(LatestAnimator);
            Armature.RefreshBonesSpecifics(LatestAnimator);
            RefreshLimbsReferences(Armature);
            if (EditorOwner) EditorOwner.QueueEditorEvent(() => { foreach (var limb in Limbs) limb.CheckComponentsBlendingInitialization(true); });
            OnAfterRefreshSkeleton();
            CheckForAvatarMismatch();
        }

        void CheckForAvatarMismatch()
        {
            _detectedAvatarHierarchyIssue = false;

            if (LatestAnimator == null) return;
            if (LatestAnimator.IsHuman() == false) return;
            if (Armature == null) return;

            Avatar avatar = LatestAnimator.GetAvatar();
            if (avatar == null) return;

            // With the Animator transform used as HumanPoseHandler's root, the configured first skeleton bone must stay directly below it. An extra wrapper here can make humanoid export resolve no animated bones and produce an all T-Pose clip.
            if (Armature.UseRootBoneForAvatar == false)
                if (Armature.RootBoneReference != null)
                    if (Armature.RootBoneReference.TempTransform != null)
                        if (Armature.RootBoneReference.TempTransform != LatestAnimator)
                            if (Armature.RootBoneReference.TempTransform.parent != LatestAnimator)
                            {
                                _detectedAvatarHierarchyIssue = true;
                                return;
                            }

            // The Avatar's HumanDescription stores the bind pose, but not bone parent links.
            // Use the model asset which owns the Avatar as the authoritative hierarchy.
            string avatarAssetPath = AssetDatabase.GetAssetPath(avatar);
            if (string.IsNullOrEmpty(avatarAssetPath)) return;

            GameObject avatarModel = AssetDatabase.LoadAssetAtPath<GameObject>(avatarAssetPath);
            if (avatarModel == null) return;

            Transform[] avatarBones = avatarModel.GetComponentsInChildren<Transform>(true);
            if (avatarBones == null || avatarBones.Length == 0) return;

            // HumanPoseHandler uses this transform as the root during humanoid export.
            Transform avatarRoot = LatestAnimator;
            Transform targetHierarchyRoot = avatarModel.transform;
            if (Armature.UseRootBoneForAvatar)
                if (Armature.RootBoneReference != null)
                    if (Armature.RootBoneReference.TempTransform != null)
                    {
                        avatarRoot = Armature.RootBoneReference.TempTransform;

                        for (int i = 0; i < avatarBones.Length; i++)
                            if (avatarBones[i].name == avatarRoot.name)
                            {
                                targetHierarchyRoot = avatarBones[i];
                                break;
                            }
                    }

            List<Transform> usedBones = new List<Transform>();

            if (Armature.RootBoneReference != null)
                if (Armature.RootBoneReference.TempTransform != null)
                    usedBones.Add(Armature.RootBoneReference.TempTransform);

            if (Armature.PelvisBoneReference != null)
                if (Armature.PelvisBoneReference.TempTransform != null)
                    if (usedBones.Contains(Armature.PelvisBoneReference.TempTransform) == false)
                        usedBones.Add(Armature.PelvisBoneReference.TempTransform);

            for (int i = 0; i < Armature.BonesSetup.Count; i++)
            {
                ADBoneReference boneReference = Armature.BonesSetup[i];
                if (boneReference == null || boneReference.TempTransform == null) continue;
                if (usedBones.Contains(boneReference.TempTransform)) continue;
                usedBones.Add(boneReference.TempTransform);
            }

            for (int i = 0; i < usedBones.Count; i++)
            {
                Transform sceneBone = usedBones[i];
                bool boneExistsInAvatar = false;
                bool correctParentFound = false;

                // Check all matching entries. Accepting any matching entry avoids a false warning if an unusual imported hierarchy contains duplicate transform names.
                for (int s = 0; s < avatarBones.Length; s++)
                {
                    Transform avatarBone = avatarBones[s];
                    if (avatarBone != targetHierarchyRoot && avatarBone.IsChildOf(targetHierarchyRoot) == false) continue;
                    if (avatarBone.name != sceneBone.name) continue;

                    boneExistsInAvatar = true;

                    if (avatarBone == targetHierarchyRoot)
                    {
                        // The model root can be renamed after it is instantiated in a scene.
                        if (sceneBone == avatarRoot) correctParentFound = true;
                    }
                    else if (sceneBone.parent != null)
                    {
                        if (avatarBone.parent != null && sceneBone.parent.name == avatarBone.parent.name)
                        {
                            correctParentFound = true;
                        }
                        else if (avatarBone.parent == targetHierarchyRoot && sceneBone.parent == avatarRoot)
                        {
                            // Treat the scene/export root as an alias for the Avatar's imported root name, since renaming the model GameObject is harmless.
                            correctParentFound = true;
                        }
                    }

                    if (correctParentFound) break;
                }

                // Custom armature entries not present in the Avatar do not affect its humanoid hierarchy. An Avatar bone with a different direct parent does.
                if (boneExistsInAvatar && correctParentFound == false)
                {
                    _detectedAvatarHierarchyIssue = true;
                    return;
                }
            }
        }

        public Bounds InitialBounds { get; private set; }

        void OnAfterRefreshSkeleton()
        {
            if (Armature == null) return;
            if (Armature.LatestAnimator == null) return;

            Vector3 prePos = Armature.LatestAnimator.position;
            Armature.LatestAnimator.position = Vector3.zero;

            if (TPose != null) TPose.RestoreOn(Armature);
            InitialBounds = Armature.CalculateBounds();

            Armature.LatestAnimator.position = prePos;
        }


        internal void CaptureTPose()
        {
            TPose = new ADArmaturePose();
            TPose.CopyWith(Armature);
        }

        internal void RestoreTPose()
        {
            TPose.RestoreOn(Armature);
        }

        internal void CalibratePelvisBeforeAnimationSampling()
        {
            if (!CalibratePelvis || TPose == null || Armature == null) return;

            ADBoneReference pelvisReference = Armature.PelvisBoneReference;
            if (pelvisReference == null || pelvisReference.TempTransform == null) return;

            int pelvisDepth;
            
            if ( LatestAnimator == null)
            {
                pelvisDepth = pelvisReference.Depth;
            }
            else
            {
                pelvisDepth = ADBoneReference.GetDepth( pelvisReference.TempTransform, LatestAnimator, -1 );
            }

            for (int i = 0; i < TPose.BonesCoords.Count; i++)
            {
                ADBoneKeyPose pose = TPose.BonesCoords[i];

                if (pose == null) continue;
                if (pose.BoneName != pelvisReference.BoneName) continue;

                bool sameId = (pelvisReference.ID >= 0 && pose.ID == pelvisReference.ID);
                bool sameDepth = (pelvisDepth >= 0 && pose.BoneDepth == pelvisDepth);

                if (!sameId && !sameDepth) continue;

                pelvisReference.TempTransform.localPosition = pose.LocalPosition;
                pelvisReference.TempTransform.localRotation = pose.LocalRotation;

                return;
            }
        }

        /// <summary> Remove horizontal sampled translation while preserving height, rotation and reference skeleton offsets </summary>
        internal void ResetSampledRootPosition(Vector3 animatorOrigin, Quaternion animatorOrientation)
        {
            if (!LatestAnimator) return;

            Vector3 rootOffset = Quaternion.Inverse(animatorOrientation) * (LatestAnimator.localPosition - animatorOrigin);
            rootOffset.x = 0f;
            rootOffset.z = 0f;

            LatestAnimator.localPosition = animatorOrigin + animatorOrientation * rootOffset;

            Transform pelvis = ReferencePelvis;

            if (!pelvis) return;
            if (pelvis == LatestAnimator) return;
            if (!pelvis.IsChildOf(LatestAnimator)) return;

            Transform root = SkelRootBone;

            if (root && root != LatestAnimator && root != pelvis && root.IsChildOf(LatestAnimator) && pelvis.IsChildOf(root))
            {
                Vector3 rootReference = GetRootResetBoneReference(root);
                Vector3 rootPosition = LatestAnimator.InverseTransformPoint(root.position);
                Vector3 skeletonOffset = rootReference - rootPosition;
                skeletonOffset.y = 0f;

                root.position += LatestAnimator.TransformVector(skeletonOffset);
            }

            Vector3 referencePosition = GetRootResetBoneReference(pelvis);
            Vector3 pelvisPosition = LatestAnimator.InverseTransformPoint(pelvis.position);
            Vector3 offset = referencePosition - pelvisPosition;
            offset.y = 0f;

            pelvis.position += LatestAnimator.TransformVector(offset);
        }

        /// <summary> Reconstruct a bone reference in Animator space without changing the sampled pose </summary>
        Vector3 GetRootResetBoneReference(Transform referenceBone)
        {
            if (TPose == null) return Vector3.zero;

            Vector3 position = Vector3.zero;
            Transform bone = referenceBone;

            while (bone && bone != LatestAnimator)
            {
                Vector3 localPosition = bone.localPosition;
                Quaternion localRotation = bone.localRotation;
                Vector3 localScale = bone.localScale;
                int depth = ADBoneReference.GetDepth(bone, LatestAnimator);

                for (int i = 0; i < TPose.BonesCoords.Count; i++)
                {
                    ADBoneKeyPose pose = TPose.BonesCoords[i];

                    if (pose == null) continue;
                    if (pose.BoneName != bone.name) continue;
                    if (pose.BoneDepth != depth) continue;

                    localPosition = pose.LocalPosition;
                    localRotation = pose.LocalRotation;
                    localScale = pose.LocalScale;

                    break;
                }

                position = localPosition + localRotation * Vector3.Scale(localScale, position);
                bone = bone.parent;
            }

            return position;
        }

        internal void _SetDirty()
        {
            EnsureCurveTimeOffsets();
            CurveTimeStructureDirty = true;
            UnityEditor.EditorUtility.SetDirty(this);
        }

        internal Transform GetBoneByName(string alignToBoneName)
        {
            var bones = Armature?.BonesSetup;

            if (bones != null)
            {
                for (int i = 0; i < bones.Count; i++)
                {
                    Transform bone = bones[i]?.TempTransform;

                    if (bone != null && bone.name == alignToBoneName) return bone;
                }
            }

            if (LatestAnimator == null) return null;
            foreach (Transform t in LatestAnimator.GetComponentsInChildren<Transform>())
            {
                if (t.name == alignToBoneName) return t;
            }

            return null;
        }

        internal bool TrySettingPoseFromObject(GameObject tPosePF)
        {
            if (tPosePF == null) return false;
            if (Armature == null) return false;

            Transform tempAnimatorTr = null;
            Animator tempAnimator = ADTransformMethods.FindComponentInAllChildren<Animator>(tPosePF.transform);

            if (tempAnimator == null)
            {
                if (Armature.RootBoneReference != null)
                    if (Armature.Root)
                    {
                        Transform r = ADTransformMethods.FindChildByNameInDepth(Armature.Root.name, tPosePF.transform);
                        if (r) if (r.parent) tempAnimatorTr = r.parent;
                        if (tempAnimatorTr) if (tempAnimatorTr.parent) tempAnimatorTr = tempAnimatorTr.parent;
                    }
            }
            else
                tempAnimatorTr = tempAnimator.transform;

            if (tempAnimatorTr == null) return false;

            if (Armature.RootBoneReference.TempTransform == null) return false;
            if (Armature.PelvisBoneReference.TempTransform == null) return false;

            ADArmatureSetup tempArmature = new ADArmatureSetup();

            string name = Armature.RootBoneReference.TempTransform.name;
            Transform findRoot = ADTransformMethods.FindChildByNameInDepth(name, tempAnimatorTr.transform);
            if (findRoot == null) return false;
            tempArmature.SetRootBoneRef(findRoot);

            name = Armature.PelvisBoneReference.TempTransform.name;
            Transform findPelv = ADTransformMethods.FindChildByNameInDepth(name, tempAnimatorTr.transform);
            if (findPelv == null) return false;
            tempArmature.SetPelvisRef(findPelv);

            tempArmature.Prepare(tempAnimatorTr.transform);
            tempArmature.GatherBones(tempAnimatorTr.transform);
            tempArmature.RefreshBonesSpecifics(tempAnimatorTr.transform);

            if (tempArmature.BonesSetup.Count != Armature.BonesSetup.Count)
            {
                UnityEngine.Debug.Log("[Animator Designer] Wrong Bones Count! " + tPosePF.name + " Contains " + tempArmature.BonesSetup.Count + " bones instead of " + Armature.BonesSetup.Count + " !");
                return false;
            }

            ADArmaturePose tempTPose = new ADArmaturePose();
            tempTPose.CopyWith(tempArmature);
            tempTPose.RestoreOn(Armature);

            return true;
        }


        internal void DampSessionSkeletonReferences(bool dampLatestAnimator = true)
        {
            for (int i = 0; i < IKSetupsForClips.Count; i++)
            {
                var settings = IKSetupsForClips[i].LimbIKSetups;

                for (int l = 0; l < settings.Count; l++)
                {
                    if (settings[l].AlignTo != null) settings[l].AlignTo.DampReferences();
                }
            }

            if (dampLatestAnimator)
                LatestAnimator = null;

            for (int i = 0; i < Limbs.Count; i++)
            {
                Limbs[i].DampSessionReferences();
            }

            for (int i = 0; i < MainSetupsForClips.Count; i++)
            {
                MainSetupsForClips[i].DampSessionReferences();
            }

            if (Armature != null) Armature.DampSessionReferences(dampLatestAnimator);

            for (int i = 0; i < Modificators.Count; i++)
            {
                Modificators[i].DampReferences();
            }

            for (int i = 0; i < ModificatorsSetupsForClips.Count; i++)
            {
                ModificatorsSetupsForClips[i].DampReferences();
            }

        }





        internal void RefreshSkeleton(Transform anim)
        {
            if (SkelRootBone != null) return;
            if (anim == null) return;

            Transform searchForBone = null;
            LatestAnimator = anim;


            if (LatestAnimator.IsHuman())
            {
                Animator a = LatestAnimator.GetComponent<Animator>();
                Armature.SetPelvisRef(LatestAnimator.GetAnimator().GetBoneTransform(HumanBodyBones.Hips)); _SetDirty();
                if (ReferencePelvis != null) searchForBone = ReferencePelvis.parent;
            }

            bool pelvSet = false;

            if (searchForBone == null)
            {
                searchForBone = GetLowestRootBoneOfSkinnedMeshesIn(anim);

                if (searchForBone)
                    if (ReferencePelvis == null)
                    {
                        if (ADSkeletonRecognize.NameContains(searchForBone.name, ADSkeletonRecognize.PelvisNames))
                        {
                            Armature.SetPelvisRef(searchForBone); _SetDirty();
                            pelvSet = true;
                        }
                    }
            }

            if (searchForBone != null)
            {
                bool rootDefined = false;



                if (Armature.RootBoneReference != null)
                    if (Armature.RootBoneReference.TempTransform) rootDefined = true;
                    else
                    {
                        Armature.RootBoneReference.GatherTempTransform(anim, null);
                        if (Armature.RootBoneReference.TempTransform) rootDefined = true;
                    }

                if (!rootDefined)
                {
                    if (pelvSet)
                    {
                        Armature.SetRootBoneRef(Armature.PelvisBoneReference.TempTransform.parent);
                    }
                    else
                        Armature.SetRootBoneRef(searchForBone);
                }


                if (Armature.PelvisBoneReference != null)
                    if (Armature.PelvisBoneReference.TempTransform == null)
                    {
                        Armature.PelvisBoneReference.GatherTempTransform(anim, null);
                    }

                if (ReferencePelvis == null) { Armature.SetPelvisRef(searchForBone.GetChild(0)); _SetDirty(); }


                if (ReferencePelvis != null)
                {
                    if (ReferencePelvis.transform != null)
                    {
                        Transform nRoot = ReferencePelvis.transform.parent;
                        bool setotherRoot = false;

                        if (nRoot != null)
                        {
                            if (nRoot.parent != null)
                            {
                                if (nRoot.parent != anim)
                                {
                                    if (ADSkeletonRecognize.NameContains(nRoot.parent.name, ADSkeletonRecognize.RootNames))
                                    {
                                        nRoot = nRoot.parent;
                                        setotherRoot = true;
                                    }
                                }
                            }
                        }

                        if (ReferencePelvis.transform == SkelRootBone.transform || setotherRoot)
                        {
                            Armature.SetRootBoneRef(nRoot);
                        }
                    }
                }

            }
        }




        /// <summary> Duplicate every serialized settings category and its curve offsets under a new variant ID </summary>
        internal int DuplicateDesignerSet(AnimationClip clip, int sourceHash)
        {
            RefreshCurveTimeOffsets();

            int number = GetAllDesignerSetsFor(clip).Count + 1;
            int hash;

            do
            {
                hash = ("Duplicate " + number++).GetHashCode();
            }
            while (hash == 0 || MainSetupsForClips.Exists(set => set.SettingsForClip == clip && set.SetIDHash == hash));

            DuplicateSettingsCategory(MainSetupsForClips, clip, sourceHash, hash);
            DuplicateSettingsCategory(ElasticnessSetupsForClips, clip, sourceHash, hash);
            DuplicateSettingsCategory(ModificatorsSetupsForClips, clip, sourceHash, hash);
            DuplicateSettingsCategory(IKSetupsForClips, clip, sourceHash, hash);
            DuplicateSettingsCategory(MorphingSetupsForClips, clip, sourceHash, hash);
            DuplicateSettingsCategory(CustomModuleSetupsForClips, clip, sourceHash, hash);
            _SetDirty();

            return hash;
        }

        /// <summary> Deep-copy serialized data while preserving asset references and independent curve offsets </summary>
        void DuplicateSettingsCategory<T>(List<T> list, AnimationClip clip, int sourceHash, int targetHash) where T : class, IADSettings, new()
        {
            T source = GetSetupForClip(list, clip, sourceHash);
            T copy = CloneSettingsWithCurveOffsets(source);
            JsonUtility.FromJsonOverwrite("{\"setIdHash\":" + targetHash + "}", copy);
            list.Add(copy);
        }

        internal T CloneSettingsWithCurveOffsets<T>(T source) where T : class
        {
            T copy = JsonUtility.FromJson<T>(JsonUtility.ToJson(source));

            var sourceCurves = new Dictionary<string, CurveSlot>();
            var copiedCurves = new Dictionary<string, CurveSlot>();
            CollectCurveSlots(source, "", sourceCurves, new HashSet<object>(curveOwnerComparer) { this });
            CollectCurveSlots(copy, "", copiedCurves, new HashSet<object>(curveOwnerComparer) { this });

            foreach (var pair in sourceCurves)
            {
                if (copiedCurves.TryGetValue(pair.Key, out CurveSlot target)) ADCurveTime.Copy(pair.Value.Curve, target.Curve);
            }

            return copy;
        }

        internal void CopySettingsFromTo(AnimationClip fromClip, int from, int to, AnimationDesignerSave toSave, AnimationClip toClip)
        {
            ADClipSettings_Main myMain = GetSetupForClip(MainSetupsForClips, fromClip, from);
            if (toClip == null) toClip = fromClip;

            Undo.RegisterCompleteObjectUndo(toSave, "Copy Clip Settings");

            for( int i = 0; i < toSave.MainSetupsForClips.Count; i++ )
                if( toSave.MainSetupsForClips[i].SetIDHash == to && MainSetupsForClips[i].SettingsForClip == toClip ) { toSave.MainSetupsForClips[i].ApplySettingsOf( myMain ); break; }
            //if (toSave.MainSetupsForClips[i].SetIDHash == to && MainSetupsForClips[i].SettingsForClip == toClip) { myMain.Copy(toSave.MainSetupsForClips[i], true); break; }


            ADClipSettings_IK myIK = GetSetupForClip(IKSetupsForClips, fromClip, from);
            for (int i = 0; i < toSave.IKSetupsForClips.Count; i++)
                if (toSave.IKSetupsForClips[i].SetIDHash == to && IKSetupsForClips[i].SettingsForClip == toClip) { toSave.IKSetupsForClips[i] = myIK.Copy(IKSetupsForClips[i], true); break; }

            ADClipSettings_Elasticness myElast = GetSetupForClip(ElasticnessSetupsForClips, fromClip, from);
            for (int i = 0; i < toSave.ElasticnessSetupsForClips.Count; i++)
                if (toSave.ElasticnessSetupsForClips[i].SetIDHash == to && toSave.ElasticnessSetupsForClips[i].SettingsForClip == toClip)
                {
                    toSave.ElasticnessSetupsForClips[i] = myElast.Copy(toSave.ElasticnessSetupsForClips[i], true);

                    break;
                }

            ADClipSettings_Modificators myMods = GetSetupForClip(ModificatorsSetupsForClips, fromClip, from);
            for (int i = 0; i < toSave.ModificatorsSetupsForClips.Count; i++)
                if (toSave.ModificatorsSetupsForClips[i].SetIDHash == to && ModificatorsSetupsForClips[i].SettingsForClip == toClip) { toSave.ModificatorsSetupsForClips[i] = myMods.Copy(ModificatorsSetupsForClips[i], toSave, true); break; }

            ADClipSettings_Morphing myMorphs = GetSetupForClip(MorphingSetupsForClips, fromClip, from);
            for (int i = 0; i < toSave.MorphingSetupsForClips.Count; i++)
                if (toSave.MorphingSetupsForClips[i].SetIDHash == to && MorphingSetupsForClips[i].SettingsForClip == toClip) { toSave.MorphingSetupsForClips[i] = myMorphs.Copy(MorphingSetupsForClips[i], toSave, true); break; }

            ADClipSettings_CustomModules myModules = GetSetupForClip(CustomModuleSetupsForClips, fromClip, from);
            ADClipSettings_CustomModules destination = toSave.CustomModuleSetupsForClips.Find(set => set != null && set.SetIDHash == to && set.SettingsForClip == toClip);

            if (destination != null && destination != myModules)
            {
                var clips = new HashSet<AnimationClip>();

                destination.ReleaseModules(clips);
                myModules.Copy(destination, toSave, true);

                toSave.RemoveUnusedModuleClips(clips);
            }

            //_anim_modSet = S.GetSetupForClip(S.ModificatorsSetupsForClips, TargetClip, _toSet_SetSwitchToHash); //_anim_modSet = S.GetModificatorsSetupForClip(TargetClip);
            //_anim_modSet.CheckInitialization(S, reInitialize, _anim_MainSet);

            if (EditorOwner)
            {
                EditorOwner.ResetComponentsStates(true);
            }

        }


        internal List<AnimationClip> GetWorkClips()
        {
            var clips = new List<AnimationClip>();

            foreach (var setup in MainSetupsForClips)
            {
                AnimationClip clip = setup?.SettingsForClip;

                if (clip && !clips.Contains(clip)) clips.Add(clip);
            }

            foreach (var entry in EmptyClips)
            {
                AnimationClip clip = entry?.Clip;

                if (clip && !clips.Contains(clip)) clips.Add(clip);
            }

            return clips;
        }

        internal bool IsHiddenClipFromAnotherSave(AnimationClip clip)
        {
            if (!clip) return false;
            if ((clip.hideFlags & HideFlags.HideInHierarchy) == 0) return false;

            string path = AssetDatabase.GetAssetPath(clip);

            if (string.IsNullOrEmpty(path)) return false;

            var owner = AssetDatabase.LoadMainAssetAtPath(path) as AnimationDesignerSave;

            return owner && owner != this;
        }

        internal AnimationClip GetWorkClipOnOpen(AnimationClip current)
        {
            if (IsHiddenClipFromAnotherSave(current)) return null;

            var clips = GetWorkClips();

            if (clips.Contains(current)) return current;

            clips.RemoveAll(IsHiddenClipFromAnotherSave);

            if (clips.Count == 0) return current;

            foreach (var folder in DesignedClipFolders)
            {
                if (folder?.Clips == null) continue;

                foreach (var clip in folder.Clips)
                {
                    if (clip && clips.Contains(clip)) return clip;
                }
            }

            return clips[0];
        }


        public Transform GetLowestRootBoneOfSkinnedMeshesIn(Transform animatorTr)
        {
            Transform rootB = null;
            List<SkinnedMeshRenderer> skins = ADTransformMethods.FindComponentsInAllChildren<SkinnedMeshRenderer>(animatorTr, true);

            if (skins.Count == 0)
            {
                UnityEngine.Debug.Log("[Animation Designer] No skinned mesh renderers found in " + animatorTr.name + "!");
            }
            else
            {
                #region Lowest root bone

                int lowest = int.MaxValue;

                for (int i = 0; i < skins.Count; i++)
                {
                    Transform rt = skins[i].rootBone;
                    int depth = ADBoneReference.GetDepth(rt, animatorTr, -1);
                    if (depth != -1)
                    {
                        if (depth < lowest)
                        {
                            lowest = depth;
                            rootB = rt;
                        }
                    }
                }

                #endregion
            }

            #region Bottom most chain

            if (rootB == null)
            {
                // Trying to find parent of longest transforms chain
                Transform bottom = ADSkeletonRecognize.GetBottomMostChildTransform(animatorTr);
                if (bottom)
                {
                    Transform rt = bottom;

                    if (rt)
                        if (rt.parent)
                        {
                            while (rt != null)
                            {
                                if (rt.parent == animatorTr) break;
                                rt = rt.parent;
                            }

                            rootB = rt.parent;
                        }
                }
            }

            #endregion

            if (rootB == null) UnityEngine.Debug.Log("[Animation Designer] Root bone not found! Your bones hierarchy seems to not exist!");

            return rootB;
        }


        public Transform SearchForBoneInAllAnimatorChildren(string s_ArmatureParentName)
        {
            if (LatestAnimator == null) return null;
            return ADTransformMethods.FindChildByNameInDepth(s_ArmatureParentName, LatestAnimator);
        }


        #endregion

    }
}
