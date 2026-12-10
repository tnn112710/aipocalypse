using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SunfishCreations.Common.Editor
{
    /// <summary>Helpers to find pose clips on a character's animator, used by the edit-mode hold previews.</summary>
    public static class GripPoseClipUtility
    {
        /// <summary>
        /// Clip played by the default state of the animator's first layer. For a blend tree (for example idle, walk, run)
        /// the clip with the lowest threshold is returned. Override controllers return their replacement clip.
        /// </summary>
        /// <param name="animator">Animator of the character.</param>
        public static AnimationClip FindDefaultStateClip(Animator animator)
        {
            AnimatorController controller = GetController(animator, out AnimatorOverrideController overrides);
            if (controller == null || controller.layers.Length == 0)
            {
                return null;
            }

            AnimatorState defaultState = controller.layers[0].stateMachine.defaultState;
            return defaultState != null ? ApplyOverride(FirstClip(defaultState.motion), overrides) : null;
        }

        /// <summary>
        /// Finds a clip used by the animator by its exact name. Override controllers return their replacement clip. Clips
        /// the character plays outside its controller are found through every <see cref="IPoseClipSource"/>.
        /// </summary>
        /// <param name="animator">Animator of the character.</param>
        /// <param name="clipName">Clip name to look for.</param>
        public static AnimationClip FindClipByName(Animator animator, string clipName)
        {
            AnimatorController controller = GetController(animator, out AnimatorOverrideController overrides);
            if (controller != null)
            {
                foreach (AnimationClip clip in controller.animationClips)
                {
                    if (clip != null && clip.name == clipName)
                    {
                        return ApplyOverride(clip, overrides);
                    }
                }
            }

            return animator != null ? FindClipInSources(animator, clipName) : null;
        }

        private static AnimationClip FindClipInSources(Animator animator, string clipName)
        {
            foreach (Type sourceType in TypeCache.GetTypesDerivedFrom<IPoseClipSource>())
            {
                if (sourceType.IsAbstract || sourceType.GetConstructor(Type.EmptyTypes) == null)
                {
                    continue;
                }

                var source = (IPoseClipSource)Activator.CreateInstance(sourceType);
                foreach (AnimationClip clip in source.GetClips(animator))
                {
                    if (clip != null && clip.name == clipName)
                    {
                        return clip;
                    }
                }
            }

            return null;
        }

        private static AnimatorController GetController(Animator animator, out AnimatorOverrideController overrides)
        {
            RuntimeAnimatorController runtimeController = animator != null ? animator.runtimeAnimatorController : null;
            overrides = runtimeController as AnimatorOverrideController;
            return overrides != null ? overrides.runtimeAnimatorController as AnimatorController : runtimeController as AnimatorController;
        }

        private static AnimationClip ApplyOverride(AnimationClip clip, AnimatorOverrideController overrides)
        {
            if (clip == null || overrides == null)
            {
                return clip;
            }

            AnimationClip replacement = overrides[clip];
            return replacement != null ? replacement : clip;
        }

        private static AnimationClip FirstClip(Motion motion)
        {
            if (motion is AnimationClip clip)
            {
                return clip;
            }

            if (!(motion is BlendTree blendTree) || blendTree.children.Length == 0)
            {
                return null;
            }

            var children = new List<ChildMotion>(blendTree.children);
            children.Sort((first, second) => first.threshold.CompareTo(second.threshold));
            foreach (ChildMotion child in children)
            {
                AnimationClip childClip = FirstClip(child.motion);
                if (childClip != null)
                {
                    return childClip;
                }
            }

            return null;
        }
    }
}
