using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfishCreations.Common.Editor
{
    /// <summary>
    /// Installs the underwater camera effect automatically the first time a scene with Sunfish Water is opened in a
    /// project whose URP renderers are missing it (for example right after importing the package). It runs once per
    /// project, so removing the effect on purpose later is respected; the Water Surface inspector still offers the
    /// manual button.
    /// </summary>
    [InitializeOnLoad]
    public static class SunfishUnderwaterAutoInstaller
    {
        private const string HandledPrefKeyPrefix = "SunfishCreations.UnderwaterAutoInstall.Handled.";

        static SunfishUnderwaterAutoInstaller()
        {
            // Unsubscribe first so a script reload never leaves a duplicate handler behind.
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;

            // sceneOpened does not fire for the scene that is already open when the Editor starts.
            EditorApplication.delayCall -= CheckOpenScenes;
            EditorApplication.delayCall += CheckOpenScenes;
        }

        // Keyed by project path so each project is handled once, even though EditorPrefs is shared between projects.
        private static string HandledPrefKey => HandledPrefKeyPrefix + Application.dataPath;

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            TryInstall(scene);
        }

        private static void CheckOpenScenes()
        {
            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                if (TryInstall(SceneManager.GetSceneAt(index)))
                {
                    return;
                }
            }
        }

        // Returns true once this project has been handled, so callers can stop checking.
        private static bool TryInstall(Scene scene)
        {
            if (EditorPrefs.GetBool(HandledPrefKey, false))
            {
                return true;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded || !ContainsWater(scene))
            {
                return false;
            }

            if (!SunfishUnderwaterFeatureInstaller.IsInstalledEverywhere())
            {
                SunfishUnderwaterFeatureInstaller.AddToAllRenderers();
            }

            EditorPrefs.SetBool(HandledPrefKey, true);
            return true;
        }

        private static bool ContainsWater(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<SunfishWaterSurface>(true) != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
