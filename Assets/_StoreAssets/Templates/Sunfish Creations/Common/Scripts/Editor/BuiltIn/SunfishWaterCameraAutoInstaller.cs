using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfishCreations.Common.Editor
{
    /// <summary>
    /// Adds the Sunfish Water Camera to the main camera the first time each scene with Sunfish Water is opened in the
    /// Built-in Render Pipeline (for example right after importing the package). Each scene is handled once, so removing
    /// the component on purpose later is respected; the Water Surface inspector still offers the manual button.
    /// </summary>
    [InitializeOnLoad]
    public static class SunfishWaterCameraAutoInstaller
    {
        private const string HandledPrefKeyPrefix = "SunfishCreations.WaterCameraAutoInstall.Handled.";

        static SunfishWaterCameraAutoInstaller()
        {
            // Unsubscribe first so a script reload never leaves a duplicate handler behind.
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;

            // sceneOpened does not fire for the scenes that are already open when the Editor starts.
            EditorApplication.delayCall -= CheckOpenScenes;
            EditorApplication.delayCall += CheckOpenScenes;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            TryInstall(scene);
        }

        private static void CheckOpenScenes()
        {
            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                TryInstall(SceneManager.GetSceneAt(index));
            }
        }

        private static void TryInstall(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded
                || string.IsNullOrEmpty(scene.path) || !ContainsWater(scene))
            {
                return;
            }

            // Keyed by scene asset so each scene is handled once, even though EditorPrefs is shared between projects.
            string handledKey = HandledPrefKeyPrefix + AssetDatabase.AssetPathToGUID(scene.path);
            if (EditorPrefs.GetBool(handledKey, false))
            {
                return;
            }

            if (!SunfishWaterCameraInstaller.IsInstalledEverywhere())
            {
                SunfishWaterCameraInstaller.AddToMainCameras();
                EditorSceneManager.MarkSceneDirty(scene);
            }

            EditorPrefs.SetBool(handledKey, true);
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
