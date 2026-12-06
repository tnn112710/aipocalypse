using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine.Rendering;

namespace SunfishCreations.Fishing
{
    /// <summary>Render pipelines Arcade Fishing ships materials and demo scenes for.</summary>
    public enum RenderPipelineKind
    {
        /// <summary>A custom pipeline, or assets set up for a pipeline that could not be recognised.</summary>
        Unknown,
        /// <summary>Universal Render Pipeline.</summary>
        Universal,
        /// <summary>Built-in Render Pipeline.</summary>
        BuiltIn,
        /// <summary>High Definition Render Pipeline.</summary>
        HighDefinition,
    }

    /// <summary>
    /// Tells which render pipeline the project renders with and which one Arcade Fishing's materials are set up for.
    /// Works by type and shader names only, so this editor code needs no URP or HDRP reference.
    /// </summary>
    public static class RenderPipelineDetection
    {
        private const string UniversalAssetTypeName = "UniversalRenderPipelineAsset";
        private const string HighDefinitionAssetTypeName = "HDRenderPipelineAsset";

        // Fish_Carp_Mat: a material that every support package replaces, so its shader tells which one is installed.
        private const string ReferenceMaterialGuid = "9c5f2f53072644e49b00a5d2651cfb2a";

        // Shader references of the reference material in each pipeline's version.
        private const string UniversalLitShaderGuid = "933532a4fcc9baf4fa0491de14d08ed7";
        private const string HighDefinitionLitShaderGuid = "6e4ae4064600d784cac1e41a9e6f2e59";
        private const string BuiltInResourcesGuid = "0000000000000000f000000000000000";
        private const string BuiltInStandardShaderFileId = "46";

        // Read from the file, not from Material.shader: a material whose pipeline is missing only reports the error shader.
        private static readonly Regex ShaderReferencePattern =
            new Regex(@"m_Shader:\s*\{fileID:\s*(-?\d+),\s*guid:\s*([0-9a-f]+)", RegexOptions.Compiled);

        /// <summary>The render pipeline the project currently renders with.</summary>
        /// <returns>The active pipeline, or <see cref="RenderPipelineKind.Unknown"/> for a custom one.</returns>
        public static RenderPipelineKind GetActivePipeline()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline == null)
            {
                return RenderPipelineKind.BuiltIn;
            }

            string typeName = pipeline.GetType().Name;
            if (typeName == UniversalAssetTypeName)
            {
                return RenderPipelineKind.Universal;
            }

            return typeName == HighDefinitionAssetTypeName ? RenderPipelineKind.HighDefinition : RenderPipelineKind.Unknown;
        }

        /// <summary>The render pipeline Arcade Fishing's materials and demo scenes are currently set up for.</summary>
        /// <returns>The installed pipeline, or <see cref="RenderPipelineKind.Unknown"/> when it cannot be told.</returns>
        public static RenderPipelineKind GetInstalledPipeline()
        {
            string path = AssetDatabase.GUIDToAssetPath(ReferenceMaterialGuid);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return RenderPipelineKind.Unknown;
            }

            Match match = ShaderReferencePattern.Match(File.ReadAllText(path));
            if (!match.Success)
            {
                return RenderPipelineKind.Unknown;
            }

            string fileId = match.Groups[1].Value;
            string guid = match.Groups[2].Value;
            switch (guid)
            {
                case UniversalLitShaderGuid:
                    return RenderPipelineKind.Universal;
                case HighDefinitionLitShaderGuid:
                    return RenderPipelineKind.HighDefinition;
                case BuiltInResourcesGuid when fileId == BuiltInStandardShaderFileId:
                    return RenderPipelineKind.BuiltIn;
                default:
                    return RenderPipelineKind.Unknown;
            }
        }

        /// <summary>Short display name of a pipeline, such as "URP".</summary>
        /// <param name="pipeline">Pipeline to name.</param>
        /// <returns>The name shown in the editor.</returns>
        public static string GetDisplayName(RenderPipelineKind pipeline)
        {
            switch (pipeline)
            {
                case RenderPipelineKind.Universal:
                    return "URP";
                case RenderPipelineKind.BuiltIn:
                    return "Built-in";
                case RenderPipelineKind.HighDefinition:
                    return "HDRP";
                default:
                    return "Unknown";
            }
        }
    }
}
