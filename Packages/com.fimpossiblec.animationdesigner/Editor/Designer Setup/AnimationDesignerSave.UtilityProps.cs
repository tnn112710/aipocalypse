using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerSave
    {
        [Serializable]
        internal class UtilityProp
        {
            public string Name;
            public GameObject Source;
            public string SourcePath;
            public string BonePath;
            [SerializeField] private int[] BoneSiblingIndices;
            [SerializeField] private bool ParentUnassigned;
            public HumanBodyBones HumanoidBone = HumanBodyBones.LastBone;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation = Quaternion.identity;
            public Vector3 LocalScale = Vector3.one;

            public List<AnimationClip> Clips = new List<AnimationClip>();

            internal UtilityProp CopyPlacement(string name)
            {
                var copy = (UtilityProp)MemberwiseClone();
                copy.Name = name;
                copy.Clips = new List<AnimationClip>();
                if (BoneSiblingIndices != null) copy.BoneSiblingIndices = (int[])BoneSiblingIndices.Clone();

                return copy;
            }

            internal void RememberParent(Transform parent, AnimationDesignerSave save)
            {
                ParentUnassigned = !parent;
                BoneSiblingIndices = null;
                HumanoidBone = HumanBodyBones.LastBone;
                BonePath = "";

                if (!parent) return;

                Transform rig = save.LatestAnimator;
                var bone = save.Armature.BonesSetup.Find(item => item.TempTransform == parent);
                if (bone != null && bone.HumanoidBoneDefined) HumanoidBone = bone.HumanoidBodyBone;

                BonePath = AnimationUtility.CalculateTransformPath(parent, rig);

                if (FindParent(rig) == parent) return;

                // Disambiguate generic rigs with identical paths or a slash in a joint name
                var indices = new List<int>();

                for (Transform joint = parent; joint != rig; joint = joint.parent) indices.Add(joint.GetSiblingIndex());

                indices.Reverse();
                BoneSiblingIndices = indices.ToArray();
            }

            internal Transform FindParent(Transform rig)
            {
                if (ParentUnassigned || !rig) return null;

                if (HumanoidBone != HumanBodyBones.LastBone)
                {
                    Animator animator = rig.GetComponent<Animator>();

                    if (animator && animator.isHuman)
                    {
                        Transform bone = animator.GetBoneTransform(HumanoidBone);

                        if (bone) return bone;
                    }
                }

                if (BoneSiblingIndices != null && BoneSiblingIndices.Length > 0)
                {
                    Transform joint = rig;

                    foreach (int index in BoneSiblingIndices)
                    {
                        if (index >= joint.childCount) return null;

                        joint = joint.GetChild(index);
                    }

                    if (AnimationUtility.CalculateTransformPath(joint, rig) != BonePath) return null;

                    return joint;
                }

                if (string.IsNullOrEmpty(BonePath)) return rig;

                return rig.Find(BonePath);
            }

            internal GameObject CreatePreview(Transform parent)
            {
                GameObject preview = Instantiate(Source, parent, false);
                preview.name = Name;
                ApplyPlacement(preview.transform);

                foreach (Transform child in preview.GetComponentsInChildren<Transform>(true))
                    child.gameObject.hideFlags |= HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild | HideFlags.HideInHierarchy;

                return preview;
            }

            internal void ApplyPlacement(Transform target)
            {
                target.localPosition = LocalPosition;
                target.localRotation = LocalRotation;
                target.localScale = LocalScale;
            }
        }

        [Serializable]
        internal class AdditionalUtilityProp
        {
            public AnimationClip Clip;
            public string PropName;
        }

        [SerializeField, HideInInspector] internal List<UtilityProp> UtilityProps = new List<UtilityProp>();
        [SerializeField, HideInInspector] internal List<AdditionalUtilityProp> AdditionalUtilityProps = new List<AdditionalUtilityProp>();

        internal string GetUniqueUtilityPropName(string name)
        {
            var names = new List<string> { "None" };

            foreach (UtilityProp prop in UtilityProps) names.Add(prop.Name);

            return ObjectNames.GetUniqueName(names.ToArray(), name);
        }

        internal UtilityProp FindUtilityProp(string propName)
        {
            if (string.IsNullOrEmpty(propName)) return null;

            foreach (UtilityProp prop in UtilityProps)
            {
                if (prop.Name == propName) return prop;
            }

            return null;
        }

        internal UtilityProp GetUtilityProp(AnimationClip clip)
        {
            if (!clip) return null;

            foreach (UtilityProp prop in UtilityProps)
            {
                if (prop.Clips.Contains(clip)) return prop;
            }

            return null;
        }

        internal void AssignUtilityProp(AnimationClip clip, UtilityProp selected)
        {
            foreach (UtilityProp prop in UtilityProps) prop.Clips.Remove(clip);

            if (selected != null) selected.Clips.Add(clip);

            SaveUtilityPropChanges();
        }

        internal void SaveUtilityPropChanges()
        {
            EditorUtility.SetDirty(this);

            if (!EditorUtility.IsPersistent(this)) return;

#if UNITY_2021_2_OR_NEWER
            AssetDatabase.SaveAssetIfDirty(this);
#else
            AssetDatabase.SaveAssets();
#endif
        }
    }

}
