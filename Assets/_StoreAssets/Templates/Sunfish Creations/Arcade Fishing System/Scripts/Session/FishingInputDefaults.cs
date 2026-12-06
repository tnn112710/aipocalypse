using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Names of the actions in the Arcade Fishing Input Actions asset, plus an Editor lookup that fills a component's
    /// action reference when it is added, so fishing input works without any setup.
    /// </summary>
    public static class FishingInputDefaults
    {
        /// <summary>Path of the action that starts fishing inside a trigger area, or cancels aiming.</summary>
        public const string FishActionPath = "Fishing/Fish";

        /// <summary>Path of the action held to reel the fish in.</summary>
        public const string ReelActionPath = "Fishing/Reel";

        /// <summary>Path of the action that backs out of aiming or reels the bobber back in while waiting.</summary>
        public const string CancelCastActionPath = "Fishing/Cancel Cast";

        private const string AssetSearchFilter = "t:InputActionAsset Arcade Fishing Input Actions";
        private const char MapSeparator = '/';

        /// <summary>
        /// Enables the referenced action, or logs an error when the reference is missing.
        /// </summary>
        /// <param name="reference">Action reference to enable.</param>
        /// <param name="fieldName">Inspector field name, used in the error message.</param>
        /// <param name="context">Component that owns the reference, highlighted by the error.</param>
        /// <returns>True when the action was enabled.</returns>
        public static bool TryEnable(InputActionReference reference, string fieldName, Object context)
        {
            if (reference == null || reference.action == null)
            {
                Debug.LogError($"[{context.GetType().Name}] '{fieldName}' is not assigned. Assign an action from the Arcade Fishing Input Actions asset.", context);
                return false;
            }

            reference.action.Enable();
            return true;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor only. Finds the reference to an action of the Arcade Fishing Input Actions asset.
        /// </summary>
        /// <param name="actionPath">Action path in "Map/Action" form, for example <see cref="ReelActionPath"/>.</param>
        /// <returns>The action reference, or null when the asset or action is not found.</returns>
        public static InputActionReference FindDefaultReference(string actionPath)
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets(AssetSearchFilter))
            {
                string assetPath = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                foreach (Object subAsset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(assetPath))
                {
                    if (subAsset is InputActionReference reference && reference.action != null
                        && $"{reference.action.actionMap.name}{MapSeparator}{reference.action.name}" == actionPath)
                    {
                        return reference;
                    }
                }
            }

            return null;
        }
#endif
    }
}
