using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// One render pipeline support package shipped under Render Pipelines/ (URP, Built-in, HDRP): finds it, imports it
    /// and cleans up after it. Each package holds the materials, demo scenes and camera prefab made for its pipeline, with
    /// the same GUIDs, so every reference keeps working after a switch.
    /// </summary>
    public sealed class RenderPipelineSupportPackage
    {
        private const string PackageExtension = ".unitypackage";
        private const string LogPrefix = "[Arcade Fishing]";

        // HDRP-only particle shader added by the HDRP package. Useless (and pink) in the other pipelines.
        private const string HighDefinitionParticleShaderGuid = "18fb45d55d5e920438c59d3ffd94e982";

        // URP Volume Profiles of the demos. Built-in has no use for them, and without URP they only hold missing scripts.
        private const string LakeVolumeProfileGuid = "309ff44de1b846f4db5974d51806ae79";
        private const string PrototypeVolumeProfileGuid = "38ab5906c1d2d14469eb41205f5866f5";

        /// <summary>The URP, Built-in and HDRP support packages, in the order the wizard shows them.</summary>
        public static readonly RenderPipelineSupportPackage[] All =
        {
            new RenderPipelineSupportPackage(RenderPipelineKind.Universal, "Arcade Fishing - URP Support",
                "Universal Render Pipeline. The default setup of Arcade Fishing.",
                new[] { HighDefinitionParticleShaderGuid }),
            new RenderPipelineSupportPackage(RenderPipelineKind.BuiltIn, "Arcade Fishing - Built-in Support",
                "Built-in Render Pipeline. Simpler water and effects.",
                new[] { LakeVolumeProfileGuid, PrototypeVolumeProfileGuid, HighDefinitionParticleShaderGuid }),
            new RenderPipelineSupportPackage(RenderPipelineKind.HighDefinition, "Arcade Fishing - HDRP Support",
                "High Definition Render Pipeline. HDRP materials and demo Volume Profiles.",
                Array.Empty<string>()),
        };

        private readonly string packageName;
        private readonly string[] assetGuidsToDeleteAfterImport;

        private RenderPipelineSupportPackage(RenderPipelineKind pipeline, string packageName, string description, string[] assetGuidsToDeleteAfterImport)
        {
            Pipeline = pipeline;
            Description = description;
            this.packageName = packageName;
            this.assetGuidsToDeleteAfterImport = assetGuidsToDeleteAfterImport;
        }

        /// <summary>Raised after any support package finished importing and cleaning up.</summary>
        public static event Action Installed;

        /// <summary>Pipeline this package sets Arcade Fishing up for.</summary>
        public RenderPipelineKind Pipeline { get; }

        /// <summary>One line describing the pipeline, shown in the wizard.</summary>
        public string Description { get; }

        /// <summary>Whether the package file is in the project.</summary>
        public bool IsAvailable => FindPackagePath() != null;

        /// <summary>Imports the package now, without asking. Callers confirm with the user first.</summary>
        public void Install()
        {
            string packagePath = FindPackagePath();
            if (packagePath == null)
            {
                Debug.LogError($"{LogPrefix} {packageName} package not found. Reimport Arcade Fishing from the Package Manager.");
                return;
            }

            AssetDatabase.importPackageCompleted -= OnPackageImported;
            AssetDatabase.importPackageCompleted += OnPackageImported;
            AssetDatabase.ImportPackage(packagePath, false);
        }

        private void OnPackageImported(string importedPackageName)
        {
            if (importedPackageName != packageName)
            {
                return;
            }

            AssetDatabase.importPackageCompleted -= OnPackageImported;
            foreach (string guid in assetGuidsToDeleteAfterImport)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.LoadMainAssetAtPath(path) != null)
                {
                    AssetDatabase.DeleteAsset(path);
                    DeleteFolderIfEmpty(Path.GetDirectoryName(path).Replace('\\', '/'));
                }
            }

            Debug.Log($"{LogPrefix} {packageName} installed.");
            Installed?.Invoke();
        }

        // Removes a folder a pipeline-only asset was alone in, such as Common/Shaders/HDRP.
        private static void DeleteFolderIfEmpty(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder) && AssetDatabase.FindAssets(string.Empty, new[] { folder }).Length == 0)
            {
                AssetDatabase.DeleteAsset(folder);
            }
        }

        // Found by name so it still works after the package folder is moved.
        private string FindPackagePath()
        {
            foreach (string guid in AssetDatabase.FindAssets(packageName))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(PackageExtension))
                {
                    return path;
                }
            }

            return null;
        }
    }
}
