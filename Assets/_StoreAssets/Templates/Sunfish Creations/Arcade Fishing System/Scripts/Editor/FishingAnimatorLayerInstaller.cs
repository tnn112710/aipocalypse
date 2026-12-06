using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Installs the fishing layers from the template controller into any Animator Controller: adds the missing fishing
    /// parameters and replaces the existing Fishing Rod Hold and Fishing layers, or appends new ones. The rod hold layer
    /// poses only the right arm while a rod is held; the Fishing layer sits above it. The base layers are not touched,
    /// so the fishing states play over any character's locomotion. Running it again gives the same result.
    /// </summary>
    public static class FishingAnimatorLayerInstaller
    {
        /// <summary>GUID of the controller that holds the Fishing layer to install.</summary>
        public const string TemplateGuid = "9ca27fe77303645478d9c8216f5eb86b";

        /// <summary>Current path of the template controller, wherever the package folder was moved.</summary>
        public static string TemplatePath => AssetDatabase.GUIDToAssetPath(TemplateGuid);

        private const string AssetsMenuPath = "Assets/Sunfish Creations/Install Fishing Layer";
        private const string LogPrefix = "[Fishing Layer Installer]";
        private const float InstalledLayerWeight = 1f;

        // Layers copied from the template, bottom to top.
        private static readonly string[] InstalledLayerNames =
        {
            FishingAnimationParameters.RodHoldLayerName,
            FishingAnimationParameters.FishingLayerName
        };

        /// <summary>Installs the Fishing layer into every Animator Controller selected in the Project window.</summary>
        [MenuItem(AssetsMenuPath)]
        public static void InstallOnSelection()
        {
            foreach (AnimatorController controller in Selection.objects.OfType<AnimatorController>())
            {
                Install(controller);
            }
        }

        [MenuItem(AssetsMenuPath, true)]
        private static bool CanInstallOnSelection()
        {
            return Selection.objects.OfType<AnimatorController>().Any(controller => AssetDatabase.GetAssetPath(controller) != TemplatePath);
        }

        /// <summary>Installs or reinstalls the Fishing layer from the template into the target controller.</summary>
        /// <param name="target">Controller to install into. The template itself is refused.</param>
        /// <returns>True if the layer was installed.</returns>
        public static bool Install(AnimatorController target)
        {
            AnimatorController template = AssetDatabase.LoadAssetAtPath<AnimatorController>(TemplatePath);
            if (template == null)
            {
                Debug.LogError($"{LogPrefix} Missing template '{TemplatePath}'.");
                return false;
            }

            if (target == null || target == template)
            {
                Debug.LogError($"{LogPrefix} Pick an Animator Controller other than the template.");
                return false;
            }

            if (!template.layers.Any(layer => layer.name == FishingAnimationParameters.FishingLayerName))
            {
                Debug.LogError($"{LogPrefix} The template has no '{FishingAnimationParameters.FishingLayerName}' layer.", template);
                return false;
            }

            AddMissingParameters(template, target);

            // Remove every installed layer first, then append them in template order, so the rod hold layer always ends
            // up below the Fishing layer and casting or reeling still drive the whole body.
            foreach (string layerName in InstalledLayerNames)
            {
                int existingIndex = System.Array.FindIndex(target.layers, layer => layer.name == layerName);
                if (existingIndex >= 0)
                {
                    target.RemoveLayer(existingIndex);
                }
            }

            var installedNames = new List<string>();
            foreach (string layerName in InstalledLayerNames)
            {
                AnimatorControllerLayer templateLayer = template.layers.FirstOrDefault(layer => layer.name == layerName);
                if (templateLayer == null)
                {
                    Debug.LogWarning($"{LogPrefix} The template has no '{layerName}' layer. It was skipped.", template);
                    continue;
                }

                InstallLayer(templateLayer, target);
                installedNames.Add(layerName);
            }

            DestroyUnusedBlendTrees(target);
            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix} Installed the {string.Join(" and ", installedNames)} layers into '{AssetDatabase.GetAssetPath(target)}'.", target);
            return true;
        }

        private static void InstallLayer(AnimatorControllerLayer templateLayer, AnimatorController target)
        {
            var machine = new AnimatorStateMachine
            {
                name = templateLayer.name,
                hideFlags = HideFlags.HideInHierarchy
            };
            AssetDatabase.AddObjectToAsset(machine, target);
            CopyStateMachine(templateLayer.stateMachine, machine, target);

            target.AddLayer(new AnimatorControllerLayer
            {
                name = templateLayer.name,
                stateMachine = machine,
                blendingMode = templateLayer.blendingMode,
                avatarMask = templateLayer.avatarMask,
                iKPass = templateLayer.iKPass,
                defaultWeight = InstalledLayerWeight,
                syncedLayerIndex = -1
            });
        }

        private static void AddMissingParameters(AnimatorController source, AnimatorController target)
        {
            foreach (AnimatorControllerParameter parameter in source.parameters)
            {
                AnimatorControllerParameter existing = target.parameters.FirstOrDefault(candidate => candidate.name == parameter.name);
                if (existing != null)
                {
                    if (existing.type != parameter.type)
                    {
                        Debug.LogWarning($"{LogPrefix} '{parameter.name}' is a {existing.type} in '{target.name}' but the fishing states expect a {parameter.type}.", target);
                    }

                    continue;
                }

                target.AddParameter(new AnimatorControllerParameter
                {
                    name = parameter.name,
                    type = parameter.type,
                    defaultBool = parameter.defaultBool,
                    defaultFloat = parameter.defaultFloat,
                    defaultInt = parameter.defaultInt
                });
            }
        }

        // Removing a layer keeps the blend trees of its states as sub-assets, so a reinstall would pile them up.
        private static void DestroyUnusedBlendTrees(AnimatorController controller)
        {
            var usedTrees = new HashSet<BlendTree>();
            foreach (AnimatorControllerLayer layer in controller.layers)
            {
                CollectBlendTrees(layer.stateMachine, usedTrees);
            }

            foreach (BlendTree tree in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)).OfType<BlendTree>().ToArray())
            {
                if (!usedTrees.Contains(tree))
                {
                    Object.DestroyImmediate(tree, true);
                }
            }
        }

        private static void CollectBlendTrees(AnimatorStateMachine machine, HashSet<BlendTree> usedTrees)
        {
            foreach (ChildAnimatorState child in machine.states)
            {
                CollectBlendTrees(child.state.motion, usedTrees);
            }

            foreach (ChildAnimatorStateMachine child in machine.stateMachines)
            {
                CollectBlendTrees(child.stateMachine, usedTrees);
            }
        }

        private static void CollectBlendTrees(Motion motion, HashSet<BlendTree> usedTrees)
        {
            if (!(motion is BlendTree tree) || !usedTrees.Add(tree))
            {
                return;
            }

            foreach (ChildMotion child in tree.children)
            {
                CollectBlendTrees(child.motion, usedTrees);
            }
        }

        private static void CopyStateMachine(AnimatorStateMachine source, AnimatorStateMachine target, AnimatorController owner)
        {
            if (source.stateMachines.Length > 0)
            {
                Debug.LogWarning($"{LogPrefix} Sub-state machines in the template layer are not copied.");
            }

            target.anyStatePosition = source.anyStatePosition;
            target.entryPosition = source.entryPosition;
            target.exitPosition = source.exitPosition;

            var copies = new Dictionary<AnimatorState, AnimatorState>();
            foreach (ChildAnimatorState child in source.states)
            {
                AnimatorState copy = target.AddState(child.state.name, child.position);
                AnimatorStateCopyUtility.CopyState(child.state, copy, owner);
                copies[child.state] = copy;
            }

            if (source.defaultState != null && copies.TryGetValue(source.defaultState, out AnimatorState defaultState))
            {
                target.defaultState = defaultState;
            }

            foreach (KeyValuePair<AnimatorState, AnimatorState> pair in copies)
            {
                foreach (AnimatorStateTransition transition in pair.Key.transitions)
                {
                    if (transition.isExit)
                    {
                        AnimatorStateCopyUtility.CopyTransition(transition, pair.Value.AddExitTransition());
                    }
                    else if (transition.destinationState != null && copies.TryGetValue(transition.destinationState, out AnimatorState destination))
                    {
                        AnimatorStateCopyUtility.CopyTransition(transition, pair.Value.AddTransition(destination));
                    }
                }
            }

            foreach (AnimatorStateTransition transition in source.anyStateTransitions)
            {
                if (transition.destinationState != null && copies.TryGetValue(transition.destinationState, out AnimatorState destination))
                {
                    AnimatorStateCopyUtility.CopyTransition(transition, target.AddAnyStateTransition(destination));
                }
            }
        }
    }
}
