using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Copies Animator Controller states, blend trees and transitions between controllers. Blend trees are sub-assets of
    /// their controller, so they are duplicated into the target controller; clips are shared.
    /// </summary>
    public static class AnimatorStateCopyUtility
    {
        /// <summary>Copies the settings, motion and behaviours of a state into another state.</summary>
        /// <param name="source">State to copy from.</param>
        /// <param name="target">State to copy into. Must already be part of <paramref name="owner"/>.</param>
        /// <param name="owner">Controller that owns <paramref name="target"/>, used to store duplicated blend trees.</param>
        public static void CopyState(AnimatorState source, AnimatorState target, AnimatorController owner)
        {
            target.motion = CloneMotion(source.motion, owner);
            target.speed = source.speed;
            target.speedParameter = source.speedParameter;
            target.speedParameterActive = source.speedParameterActive;
            target.cycleOffset = source.cycleOffset;
            target.cycleOffsetParameter = source.cycleOffsetParameter;
            target.cycleOffsetParameterActive = source.cycleOffsetParameterActive;
            target.mirror = source.mirror;
            target.mirrorParameter = source.mirrorParameter;
            target.mirrorParameterActive = source.mirrorParameterActive;
            target.timeParameter = source.timeParameter;
            target.timeParameterActive = source.timeParameterActive;
            target.iKOnFeet = source.iKOnFeet;
            target.writeDefaultValues = source.writeDefaultValues;
            target.tag = source.tag;

            foreach (StateMachineBehaviour behaviour in source.behaviours)
            {
                StateMachineBehaviour copy = target.AddStateMachineBehaviour(behaviour.GetType());
                EditorUtility.CopySerialized(behaviour, copy);
            }
        }

        /// <summary>Returns the motion to use in <paramref name="owner"/>: clips as they are, blend trees duplicated into it.</summary>
        /// <param name="motion">Motion to clone.</param>
        /// <param name="owner">Controller that stores the duplicated blend trees.</param>
        public static Motion CloneMotion(Motion motion, AnimatorController owner)
        {
            if (!(motion is BlendTree blendTree))
            {
                return motion;
            }

            BlendTree copy = Object.Instantiate(blendTree);
            copy.name = blendTree.name;
            copy.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(copy, owner);
            ChildMotion[] children = copy.children;
            for (int i = 0; i < children.Length; i++)
            {
                children[i].motion = CloneMotion(children[i].motion, owner);
            }

            copy.children = children;
            return copy;
        }

        /// <summary>Copies the timing, interruption and condition settings of a transition into another transition.</summary>
        /// <param name="source">Transition to copy from.</param>
        /// <param name="target">Transition to copy into.</param>
        public static void CopyTransition(AnimatorStateTransition source, AnimatorStateTransition target)
        {
            target.name = source.name;
            target.hasExitTime = source.hasExitTime;
            target.exitTime = source.exitTime;
            target.hasFixedDuration = source.hasFixedDuration;
            target.duration = source.duration;
            target.offset = source.offset;
            target.interruptionSource = source.interruptionSource;
            target.orderedInterruption = source.orderedInterruption;
            target.canTransitionToSelf = source.canTransitionToSelf;
            target.mute = source.mute;
            target.solo = source.solo;
            foreach (AnimatorCondition condition in source.conditions)
            {
                target.AddCondition(condition.mode, condition.threshold, condition.parameter);
            }
        }
    }
}
