using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Editor-only identity for components that keep editor data across Play Mode, such as saved transforms.
    /// Each scene object gets its own identity, while prefab assets get none, so instances and variants of a
    /// prefab never inherit a shared one.
    /// </summary>
    public static class EditorObjectIdentity
    {
        private const string InvalidGlobalObjectId = "GlobalObjectId_V1-0-00000000000000000000000000000000-0-0";
        private const string ScenePathSeparator = "|";
        private const string HierarchySeparator = "/";

        /// <summary>
        /// Returns the identity of the component's GameObject: its GlobalObjectId, or its scene and hierarchy path when
        /// it has none yet (unsaved scene). Returns an empty string for prefab assets and objects open in Prefab Mode.
        /// </summary>
        /// <param name="component">Component whose GameObject is identified.</param>
        public static string GetOwnIdentity(Component component)
        {
            if (component == null || IsPrefabAsset(component))
            {
                return string.Empty;
            }

            return GetGlobalObjectId(component.gameObject) ?? GetScenePath(component.transform);
        }

        /// <summary>True for a component on a prefab asset or on an object open in Prefab Mode.</summary>
        /// <param name="component">Component to check.</param>
        public static bool IsPrefabAsset(Component component)
        {
            return EditorUtility.IsPersistent(component) || PrefabStageUtility.GetPrefabStage(component.gameObject) != null;
        }

        /// <summary>Returns the GlobalObjectId of the GameObject as a string, or null when it has none (for example objects created at runtime).</summary>
        /// <param name="gameObject">GameObject to identify.</param>
        public static string GetGlobalObjectId(GameObject gameObject)
        {
            string globalObjectId = GlobalObjectId.GetGlobalObjectIdSlow(gameObject).ToString();
            return globalObjectId.Equals(InvalidGlobalObjectId, System.StringComparison.Ordinal) ? null : globalObjectId;
        }

        /// <summary>Returns the scene path and hierarchy path of the transform, for example "Assets/Main.unity|Player/Hand".</summary>
        /// <param name="transform">Transform to describe.</param>
        public static string GetScenePath(Transform transform)
        {
            return transform.gameObject.scene.path + ScenePathSeparator + GetHierarchyPath(transform);
        }

        private static string GetHierarchyPath(Transform transform)
        {
            return transform.parent == null ? transform.name : GetHierarchyPath(transform.parent) + HierarchySeparator + transform.name;
        }
    }
}
