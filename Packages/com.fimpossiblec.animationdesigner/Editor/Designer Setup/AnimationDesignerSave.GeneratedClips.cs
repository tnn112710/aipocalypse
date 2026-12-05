using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerSave
    {
        [Serializable]
        public class EmptyClip
        {
            public string Guid;
            public AnimationClip Clip;
            public float Duration = 2f;
        }

        public List<EmptyClip> EmptyClips = new List<EmptyClip>();

        private void OnEnable()
        {
            EditorApplication.delayCall += HideSavedEmptyClips;
        }

        private void HideSavedEmptyClips()
        {
            if (!this) return;
            if (EmptyClips == null) return;

            string savePath = AssetDatabase.GetAssetPath(this);

            if (string.IsNullOrEmpty(savePath)) return;

            foreach (EmptyClip entry in EmptyClips)
            {
                if (entry == null) continue;
                if (!entry.Clip) continue;
                if ((entry.Clip.hideFlags & HideFlags.HideInHierarchy) != 0) continue;
                if (!AssetDatabase.IsSubAsset(entry.Clip)) continue;
                if (AssetDatabase.GetAssetPath(entry.Clip) != savePath) continue;

                entry.Clip.hideFlags |= HideFlags.HideInHierarchy;
                EditorUtility.SetDirty(entry.Clip);
            }
        }


        /// <summary> Samples the same saved armature pose as Check Model T-Pose </summary>
        internal bool TrySampleEmptyClip(AnimationClip clip)
        {
            if (!clip) return false;
            if (Armature == null) return false;
            if (TPose == null) return false;

            EmptyClip entry = EmptyClips.Find(item => item.Clip == clip);
            if (entry == null) return false;

            RestoreTPose();

            return true;
        }

        public AnimationClip CreateEmptyClip(string clipName) => CreateEmptyClip(clipName, 2f);

        internal AnimationClip CreateEmptyClip(string clipName, float duration)
        {
            if (!AssetDatabase.Contains(this)) throw new InvalidOperationException("Save the Animation Designer setup as an asset first.");
            if (!LatestAnimator || TPose == null) throw new InvalidOperationException("Prepare the armature and capture its T-pose first.");

            EmptyClip entry = new EmptyClip
            {
                Guid = System.Guid.NewGuid().ToString("N"),
                Clip = new AnimationClip { name = clipName, frameRate = 30f, hideFlags = HideFlags.HideInHierarchy },
                Duration = duration
            };

            BuildEmptyClip(entry);

            AssetDatabase.AddObjectToAsset(entry.Clip, this);
            EmptyClips.Add(entry);
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();

            return entry.Clip;
        }

        /// <summary> Checks whether this save contains the generated animation itself </summary>
        internal bool OwnsEmptyClip(AnimationClip clip)
        {
            if (!clip) return false;
            if (EmptyClips == null) return false;

            string savePath = AssetDatabase.GetAssetPath(this);

            if (string.IsNullOrEmpty(savePath)) return false;
            if (AssetDatabase.GetAssetPath(clip) != savePath) return false;
            if (AssetDatabase.LoadMainAssetAtPath(savePath) != this) return false;

            return EmptyClips.Exists(entry => entry != null && entry.Clip == clip);
        }

        /// <summary> Remove generated clip metadata and destroy only a sub-asset owned by this save </summary>
        private void RemoveEmptyClip(AnimationClip clip)
        {
            if (EmptyClips == null) return;

            bool ownsClip = OwnsEmptyClip(clip);
            EmptyClips.RemoveAll(entry => entry != null && entry.Clip == clip);

            if (!ownsClip) return;

            // Clear references in remaining morphs and modules before destroying the owned clip
            using (SerializedObject serializedSave = new SerializedObject(this))
            {
                SerializedProperty property = serializedSave.GetIterator();

                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (property.objectReferenceValue != clip) continue;

                    property.objectReferenceValue = null;
                }

                serializedSave.ApplyModifiedPropertiesWithoutUndo();
            }

            Undo.DestroyObjectImmediate(clip);
        }

        private const string LegacyGeneratedModuleClipPrefix = "AI Motion ";
        private const string GeneratedModuleClipIdPrefix = " [AI ";
        private const int GeneratedModuleClipIdLength = 12;

        internal static string CreateGeneratedModuleClipName(string displayName)
        {
            string id = Guid.NewGuid().ToString("N").Substring(0, GeneratedModuleClipIdLength);

            return displayName + GeneratedModuleClipIdPrefix + id + "]";
        }

        internal static bool IsGeneratedModuleClip(AnimationClip clip)
        {
            if (!clip) return false;

            string name = clip.name;

            if (name.StartsWith(LegacyGeneratedModuleClipPrefix, StringComparison.Ordinal))
            {
                string legacyId = name.Substring(LegacyGeneratedModuleClipPrefix.Length);

                if (Guid.TryParseExact(legacyId, "N", out _)) return true;
            }

            if (!name.EndsWith("]", StringComparison.Ordinal)) return false;

            int idStart = name.Length - GeneratedModuleClipIdLength - 1;
            int markerStart = idStart - GeneratedModuleClipIdPrefix.Length;

            if (markerStart <= 0) return false;
            if (name.IndexOf(GeneratedModuleClipIdPrefix, markerStart, StringComparison.Ordinal) != markerStart) return false;

            string id = name.Substring(idStart, GeneratedModuleClipIdLength);

            return ulong.TryParse(id, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);
        }

        /// <summary> Destroy module results after the last reference has been removed from the designer saves </summary>
        internal void RemoveUnusedModuleClips(HashSet<AnimationClip> clips)
        {
            if (clips.Count == 0) return;
            if (!AssetDatabase.Contains(this)) return;

            var owners = new Dictionary<AnimationClip, AnimationDesignerSave>();
            var ownerPaths = new HashSet<string>();

            foreach (AnimationClip clip in clips)
            {
                if (!IsGeneratedModuleClip(clip)) continue;

                string path = AssetDatabase.GetAssetPath(clip);

                if (string.IsNullOrEmpty(path)) continue;
                if (!(AssetDatabase.LoadMainAssetAtPath(path) is AnimationDesignerSave owner)) continue;

                owners.Add(clip, owner);
                ownerPaths.Add(path);
            }

            if (owners.Count == 0) return;

            RemoveReferencedClips(this, owners);

            if (owners.Count == 0) return;

            var checkedPaths = new HashSet<string> { AssetDatabase.GetAssetPath(this) };

            // Include loaded saves because their unsaved references may not appear in the asset dependency database
            foreach (var save in Resources.FindObjectsOfTypeAll<AnimationDesignerSave>())
            {
                if (save == this) continue;
                if (!AssetDatabase.Contains(save)) continue;

                checkedPaths.Add(AssetDatabase.GetAssetPath(save));
                RemoveReferencedClips(save, owners);

                if (owners.Count == 0) return;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:AnimationDesignerSave"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (checkedPaths.Contains(path)) continue;
                if (!ownerPaths.Overlaps(AssetDatabase.GetDependencies(path, false))) continue;

                var save = AssetDatabase.LoadAssetAtPath<AnimationDesignerSave>(path);

                if (!save) continue;

                RemoveReferencedClips(save, owners);

                if (owners.Count == 0) return;
            }

            foreach (var entry in owners)
            {
                Undo.DestroyObjectImmediate(entry.Key);
                EditorUtility.SetDirty(entry.Value);
            }
        }

        internal void RemoveModuleSetups(Predicate<ADClipSettings_CustomModules> matches, string undoName = null, AnimationClip removedClip = null)
        {
            HashSet<AnimationClip> clips = null;

            for (int i = CustomModuleSetupsForClips.Count - 1; i >= 0; i--)
            {
                ADClipSettings_CustomModules setup = CustomModuleSetupsForClips[i];

                if (!matches(setup)) continue;

                if (clips == null)
                {
                    clips = new HashSet<AnimationClip>();

                    if (undoName != null) Undo.RegisterCompleteObjectUndo(this, undoName);
                }

                CustomModuleSetupsForClips.RemoveAt(i);

                if (setup != null) setup.ReleaseModules(clips);
            }

            if (IsGeneratedModuleClip(removedClip))
            {
                if (clips == null) clips = new HashSet<AnimationClip>();

                clips.Add(removedClip);
            }

            if (clips == null) return;

            RemoveUnusedModuleClips(clips);
            _SetDirty();
        }

        private static void RemoveReferencedClips(AnimationDesignerSave save, Dictionary<AnimationClip, AnimationDesignerSave> candidates)
        {
            using (var serializedSave = new SerializedObject(save))
            {
                SerializedProperty property = serializedSave.GetIterator();

                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (!(property.objectReferenceValue is AnimationClip clip)) continue;

                    candidates.Remove(clip);

                    if (candidates.Count == 0) return;
                }
            }
        }

        public void SetEmptyClipDuration(EmptyClip entry, float duration)
        {
            if (float.IsNaN(duration) || float.IsInfinity(duration)) return;

            Undo.RecordObject(this, "Change empty clip duration");
            Undo.RecordObject(entry.Clip, "Change empty clip duration");
            entry.Duration = Mathf.Clamp(duration, 0.1f, 120f);

            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(entry.Clip))
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(entry.Clip, binding);
                AnimationUtility.SetEditorCurve(entry.Clip, binding, AnimationCurve.Constant(0f, entry.Duration, curve.Evaluate(0f)));
            }

            EditorUtility.SetDirty(entry.Clip);
            EditorUtility.SetDirty(this);
        }

        private void BuildEmptyClip(EmptyClip entry)
        {
            Transform[] bones = LatestAnimator.GetComponentsInChildren<Transform>();
            Vector3[] positions = new Vector3[bones.Length];
            Quaternion[] rotations = new Quaternion[bones.Length];

            for (int i = 0; i < bones.Length; i++) { positions[i] = bones[i].localPosition; rotations[i] = bones[i].localRotation; }

            try
            {
                RestoreTPose();
                Animator animator = LatestAnimator.GetComponent<Animator>();

                if (animator && animator.isHuman)
                {
                    using (HumanPoseHandler handler = new HumanPoseHandler(animator.avatar, LatestAnimator))
                    {
                        HumanPose pose = new HumanPose();
                        handler.GetHumanPose(ref pose);

                        for (int i = 0; i < HumanTrait.MuscleCount; i++)
                        {
                            string property = HumanTrait.MuscleName[i];
                            var match = System.Text.RegularExpressions.Regex.Match(property, @"^(Left|Right) (Thumb|Index|Middle|Ring|Little) (.+)$");
                            if (match.Success) property = match.Groups[1].Value + "Hand." + match.Groups[2].Value + "." + match.Groups[3].Value;
                            AnimationUtility.SetEditorCurve(entry.Clip, EditorCurveBinding.FloatCurve("", typeof(Animator), property), AnimationCurve.Constant(0, entry.Duration, pose.muscles[i]));
                        }

                        Vector3 body = Quaternion.Inverse(LatestAnimator.rotation) * (pose.bodyPosition - LatestAnimator.position / animator.humanScale);
                        Quaternion rotation = Quaternion.Inverse(LatestAnimator.rotation) * pose.bodyRotation;

                        for (int i = 0; i < 3; i++) AnimationUtility.SetEditorCurve(entry.Clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT." + "xyz"[i]), AnimationCurve.Constant(0, entry.Duration, body[i]));
                        for (int i = 0; i < 4; i++) AnimationUtility.SetEditorCurve(entry.Clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootQ." + "xyzw"[i]), AnimationCurve.Constant(0, entry.Duration, rotation[i]));
                    }
                }
                else
                {
                    foreach (Transform bone in bones)
                    {
                        if (bone == LatestAnimator) continue;

                        string path = AnimationUtility.CalculateTransformPath(bone, LatestAnimator);
                        for (int i = 0; i < 3; i++) entry.Clip.SetCurve(path, typeof(Transform), "m_LocalPosition." + "xyz"[i], AnimationCurve.Constant(0, entry.Duration, bone.localPosition[i]));
                        for (int i = 0; i < 4; i++) entry.Clip.SetCurve(path, typeof(Transform), "m_LocalRotation." + "xyzw"[i], AnimationCurve.Constant(0, entry.Duration, bone.localRotation[i]));
                    }
                }
            }
            finally
            {
                for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = positions[i]; bones[i].localRotation = rotations[i]; }
            }
        }
    }

}
