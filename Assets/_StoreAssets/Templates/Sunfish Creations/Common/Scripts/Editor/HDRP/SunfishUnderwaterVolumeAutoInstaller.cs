using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace SunfishCreations.Common.Editor
{
    /// <summary>
    /// Adds the Sunfish Underwater custom pass volume the first time each scene with Sunfish Water is opened in HDRP (for
    /// example right after importing the package). Each scene is handled once, so removing the volume on purpose later is
    /// respected; the Water Surface inspector still offers the manual button.
    /// </summary>
    [InitializeOnLoad]
    public static class SunfishUnderwaterVolumeAutoInstaller
    {
        private const string HandledPrefKeyPrefix = "SunfishCreations.UnderwaterVolumeAutoInstall.Handled.";

        static SunfishUnderwaterVolumeAutoInstaller()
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
            if (EditorApplication.isPlayingOrWillChangePlaymode || string.IsNullOrEmpty(scene.path))
            {
                return;
            }

            // Keyed by scene asset so each scene is handled once, even though EditorPrefs is shared between projects.
            string handledKey = HandledPrefKeyPrefix + AssetDatabase.AssetPathToGUID(scene.path);
            if (EditorPrefs.GetBool(handledKey, false) || !SunfishUnderwaterVolumeInstaller.NeedsVolume(scene))
            {
                return;
            }

            SunfishUnderwaterVolumeInstaller.AddToOpenScenes();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorPrefs.SetBool(handledKey, true);
        }
    }
}
