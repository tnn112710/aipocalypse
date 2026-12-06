using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfishCreations.Common.Editor
{
    /// <summary>
    /// Built-in Render Pipeline installer for the underwater effect: adds a <see cref="SunfishWaterCamera"/> to every
    /// main camera (tagged MainCamera) in the open scenes. Registered with <see cref="UnderwaterEffectInstallers"/>, so
    /// the Water Surface inspector offers it while a main camera is missing the component.
    /// </summary>
    [InitializeOnLoad]
    public static class SunfishWaterCameraInstaller
    {
        private const string LogPrefix = "[Sunfish Water]";
        private const string MainCameraTag = "MainCamera";
        private const string UndoName = "Add Sunfish Water Camera";
        private const string AddedFormat = LogPrefix + " Added the Sunfish Water Camera to '{0}'.";
        private const string NoCameraMessage = LogPrefix + " No camera tagged MainCamera in the open scenes. Add a Sunfish Water Camera to your game camera.";

        // Lets the shared Water Surface inspector reach this installer without knowing the render pipeline.
        private sealed class RegisteredInstaller : IUnderwaterEffectInstaller
        {
            public bool IsInstalledEverywhere() => SunfishWaterCameraInstaller.IsInstalledEverywhere();

            public void Install() => AddToMainCameras();
        }

        static SunfishWaterCameraInstaller()
        {
            UnderwaterEffectInstallers.Register(new RegisteredInstaller());

            // The Scene view camera is not a scene object, so it never gets the component; give it the depth texture
            // the water reads for its shoreline, foam and refraction.
            Camera.onPreCull -= EnableSceneViewDepth;
            Camera.onPreCull += EnableSceneViewDepth;
        }

        /// <summary>Whether every main camera in the open scenes has a Sunfish Water Camera.</summary>
        /// <returns>True when nothing is left to install, including when no scene has a main camera.</returns>
        public static bool IsInstalledEverywhere()
        {
            foreach (Camera camera in FindMainCameras())
            {
                if (camera.GetComponent<SunfishWaterCamera>() == null)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Adds a Sunfish Water Camera to each main camera in the open scenes that does not have one.</summary>
        public static void AddToMainCameras()
        {
            List<Camera> cameras = FindMainCameras();
            if (cameras.Count == 0)
            {
                Debug.LogWarning(NoCameraMessage);
                return;
            }

            foreach (Camera camera in cameras)
            {
                if (camera.GetComponent<SunfishWaterCamera>() == null)
                {
                    Undo.AddComponent<SunfishWaterCamera>(camera.gameObject);
                    Undo.SetCurrentGroupName(UndoName);
                    Debug.Log(string.Format(AddedFormat, camera.name), camera);
                }
            }
        }

        private static List<Camera> FindMainCameras()
        {
            var cameras = new List<Camera>();
            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                if (!scene.isLoaded)
                {
                    continue;
                }

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Camera camera in root.GetComponentsInChildren<Camera>(true))
                    {
                        if (camera.CompareTag(MainCameraTag))
                        {
                            cameras.Add(camera);
                        }
                    }
                }
            }

            return cameras;
        }

        private static void EnableSceneViewDepth(Camera camera)
        {
            if (camera.cameraType == CameraType.SceneView)
            {
                camera.depthTextureMode |= DepthTextureMode.Depth;
            }
        }
    }
}
