using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace SunfishCreations.Common.Editor
{
    /// <summary>
    /// HDRP installer for the underwater effect: adds a global Custom Pass Volume holding the
    /// <see cref="SunfishUnderwaterCustomPass"/> to every open scene with Sunfish Water that does not have one yet.
    /// Registered with <see cref="UnderwaterEffectInstallers"/>, so the Water Surface inspector offers it while a scene
    /// is missing the effect.
    /// </summary>
    [InitializeOnLoad]
    public static class SunfishUnderwaterVolumeInstaller
    {
        private const string VolumeObjectName = "Sunfish Underwater";
        private const string UndoName = "Add Sunfish Underwater Volume";
        private const string LogPrefix = "[Sunfish Water]";
        private const string AddedFormat = LogPrefix + " Added the Sunfish Underwater custom pass volume to scene '{0}'.";

        // Lets the shared Water Surface inspector reach this installer without knowing the render pipeline.
        private sealed class RegisteredInstaller : IUnderwaterEffectInstaller
        {
            public bool IsInstalledEverywhere() => SunfishUnderwaterVolumeInstaller.IsInstalledEverywhere();

            public void Install() => AddToOpenScenes();
        }

        static SunfishUnderwaterVolumeInstaller()
        {
            UnderwaterEffectInstallers.Register(new RegisteredInstaller());
        }

        /// <summary>Whether every open scene with Sunfish Water has the underwater custom pass.</summary>
        /// <returns>True when nothing is left to install.</returns>
        public static bool IsInstalledEverywhere()
        {
            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                if (NeedsVolume(SceneManager.GetSceneAt(index)))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Adds the underwater custom pass volume to each open scene with Sunfish Water that is missing it.</summary>
        public static void AddToOpenScenes()
        {
            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                if (NeedsVolume(scene))
                {
                    AddVolume(scene);
                }
            }
        }

        /// <summary>Whether a loaded scene has Sunfish Water but no underwater custom pass.</summary>
        /// <param name="scene">The scene to check.</param>
        /// <returns>True when the scene needs the volume.</returns>
        public static bool NeedsVolume(Scene scene)
        {
            return scene.IsValid() && scene.isLoaded && ContainsComponent<SunfishWaterSurface>(scene) && !HasUnderwaterPass(scene);
        }

        private static void AddVolume(Scene scene)
        {
            var volumeObject = new GameObject(VolumeObjectName);
            SceneManager.MoveGameObjectToScene(volumeObject, scene);
            Undo.RegisterCreatedObjectUndo(volumeObject, UndoName);

            var volume = volumeObject.AddComponent<CustomPassVolume>();
            volume.isGlobal = true;
            volume.injectionPoint = CustomPassInjectionPoint.BeforePostProcess;
            volume.AddPassOfType<SunfishUnderwaterCustomPass>().name = VolumeObjectName;
            Debug.Log(string.Format(AddedFormat, scene.name), volumeObject);
        }

        private static bool HasUnderwaterPass(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (CustomPassVolume volume in root.GetComponentsInChildren<CustomPassVolume>(true))
                {
                    foreach (CustomPass pass in volume.customPasses)
                    {
                        if (pass is SunfishUnderwaterCustomPass)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool ContainsComponent<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<T>(true) != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
