using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Controller.Editor
{
    /// <summary>
    /// Turns on Read/Write for the head meshes of a character, which <see cref="FirstPersonHeadHider"/> needs to build
    /// the headless meshes it draws in first person.
    /// </summary>
    public static class HeadMeshImportUtility
    {
        /// <summary>Lists the model assets whose head meshes have Read/Write disabled.</summary>
        /// <param name="animator">Humanoid Animator of the character. Works on scene objects and on assets.</param>
        /// <returns>Project-relative paths of the models to fix. Empty when every head mesh is ready.</returns>
        public static List<string> FindModelsNeedingReadWrite(Animator animator)
        {
            var modelPaths = new List<string>();
            foreach (Mesh mesh in FirstPersonHeadHider.FindUnreadableHeadMeshes(animator))
            {
                string modelPath = AssetDatabase.GetAssetPath(mesh);
                if (!string.IsNullOrEmpty(modelPath)
                    && AssetImporter.GetAtPath(modelPath) is ModelImporter
                    && !modelPaths.Contains(modelPath))
                {
                    modelPaths.Add(modelPath);
                }
            }

            return modelPaths;
        }

        /// <summary>Enables Read/Write on every model whose head meshes need it and reimports them.</summary>
        /// <param name="animator">Humanoid Animator of the character. Works on scene objects and on assets.</param>
        /// <returns>Project-relative paths of the models that were changed.</returns>
        public static List<string> EnableReadWrite(Animator animator)
        {
            List<string> modelPaths = FindModelsNeedingReadWrite(animator);
            foreach (string modelPath in modelPaths)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            return modelPaths;
        }
    }
}
