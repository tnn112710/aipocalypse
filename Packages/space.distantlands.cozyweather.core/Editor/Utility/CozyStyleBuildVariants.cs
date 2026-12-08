//  Distant Lands 2026
//  COZY: Stylized Weather 4
//  All code included in this file is protected under the Unity Asset Store Eula

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DistantLands.Cozy.EditorScripts
{
    public class CozyStyleBuildVariants : IPreprocessBuildWithReport
    {
        private const string Folder = "Assets/Resources/COZY 4/Generated Style Variants";
        private const string Label = "CozyGeneratedStyleVariant";
        private const string CollectionPath = Folder + "/COZY Styles.shadervariants";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            Generate();
        }

        public static void Generate()
        {
            var preferences = CozyPreferences.Instance;
            if (preferences == null)
                throw new BuildFailedException("COZY cannot generate shader variants without COZY Settings.");

            var styles = CozyPreferences.Styles;
            if (styles == null || styles.Length == 0 || styles.Any(style => style == null))
                throw new BuildFailedException("COZY Settings must contain at least one valid style to generate shader variants.");

            Material[] sources =
            {
                CozyMaterialProvider.SkyMaterial, CozyMaterialProvider.FogMaterial,
                CozyMaterialProvider.CloudsMaterial, CozyMaterialProvider.VolumetricCloudsMaterial,
                CozyMaterialProvider.SunshaftsMaterial
            };
            if (sources.Any(material => material == null || material.shader == null))
                throw new BuildFailedException("COZY cannot generate shader variants because a COZY material or shader is missing.");

            CozyShaderIDs.Initialize();
            var collection = new ShaderVariantCollection();
            var materials = new List<Material>();
            try
            {
                foreach (var style in styles)
                {
                    var copies = sources.Select(source => new Material(source)).ToArray();
                    materials.AddRange(copies);
                    CozyMaterialProvider.ApplyKeywords(style, copies[0], copies[1], copies[2], copies[3], copies[4]);
                    foreach (var material in copies)
                        AddForwardVariant(collection, material);
                }

                EnsureFolder("Assets/Resources");
                EnsureFolder(Folder);
                var retained = new HashSet<string> { CollectionPath };
                for (int i = 0; i < materials.Count; i++)
                {
                    string path = $"{Folder}/Style {i / sources.Length} Material {i % sources.Length}.mat";
                    retained.Add(path);
                    materials[i].name = Path.GetFileNameWithoutExtension(path);
                    SaveGeneratedAsset(materials[i], path);
                }
                SaveGeneratedAsset(collection, CollectionPath);
                collection.name = Path.GetFileNameWithoutExtension(CollectionPath);

                foreach (string guid in AssetDatabase.FindAssets("l:" + Label, new[] { Folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    bool generatedMaterial = Regex.IsMatch(path, "^" + Regex.Escape(Folder) + @"/Style \d+ Material [0-4]\.mat$");
                    if (generatedMaterial && !retained.Contains(path) && !AssetDatabase.DeleteAsset(path))
                        throw new BuildFailedException($"COZY could not remove obsolete generated asset '{path}'.");
                }

                AssetDatabase.SaveAssetIfDirty(preferences);
                foreach (var style in styles)
                    AssetDatabase.SaveAssetIfDirty(style);
            }
            finally
            {
                foreach (var material in materials)
                    Object.DestroyImmediate(material);
                Object.DestroyImmediate(collection);
            }
        }

        private static void AddForwardVariant(ShaderVariantCollection collection, Material material)
        {
            var data = ShaderUtil.GetShaderData(material.shader);
            if (data.SubshaderCount == 0 || data.GetSubshader(0).PassCount == 0)
                throw new BuildFailedException($"COZY shader '{material.shader.name}' has no render pass.");

            var pass = data.GetSubshader(0).GetPass(0);
            string lightMode = pass.FindTagValue(new ShaderTagId("LightMode")).name;
            PassType passType;
            if (string.IsNullOrEmpty(lightMode))
                passType = PassType.Normal;
            else if (string.Equals(lightMode, "SRPDefaultUnlit", StringComparison.OrdinalIgnoreCase))
                passType = PassType.ScriptableRenderPipelineDefaultUnlit;
            else if (string.Equals(lightMode, "UniversalForward", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(lightMode, "UniversalForwardOnly", StringComparison.OrdinalIgnoreCase))
                passType = PassType.ScriptableRenderPipeline;
            else
                throw new BuildFailedException($"COZY shader '{material.shader.name}' has unsupported first-pass LightMode '{lightMode}'.");

            var validKeywords = new HashSet<string>(
                ShaderUtil.GetPassKeywords(material.shader, new PassIdentifier(0, 0)).Select(keyword => keyword.name));
            string[] keywords = material.enabledKeywords.Select(keyword => keyword.name)
                .Where(validKeywords.Contains).ToArray();
            try
            {
                collection.Add(new ShaderVariantCollection.ShaderVariant(material.shader, passType, keywords));
            }
            catch (ArgumentException exception)
            {
                throw new BuildFailedException($"COZY could not record a variant for shader '{material.shader.name}': {exception.Message}");
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(separator + 1))))
                throw new BuildFailedException($"COZY could not create the generated shader variants folder '{path}'.");
        }

        private static void SaveGeneratedAsset(Object source, string path)
        {
            var existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing != null)
            {
                if (existing.GetType() != source.GetType() || !AssetDatabase.GetLabels(existing).Contains(Label))
                    throw new BuildFailedException($"COZY cannot overwrite the non-generated asset '{path}'.");
                EditorUtility.CopySerialized(source, existing);
                EditorUtility.SetDirty(existing);
            }
            else
            {
                if (File.Exists(path))
                    throw new BuildFailedException($"COZY cannot overwrite the unrecognized file '{path}'.");
                existing = Object.Instantiate(source);
                AssetDatabase.CreateAsset(existing, path);
                AssetDatabase.SetLabels(existing, new[] { Label });
            }
            AssetDatabase.SaveAssetIfDirty(existing);
        }
    }
}
