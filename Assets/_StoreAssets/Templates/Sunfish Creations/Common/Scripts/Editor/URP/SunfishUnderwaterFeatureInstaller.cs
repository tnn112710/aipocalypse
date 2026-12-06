using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SunfishCreations.Common.Editor
{
    /// <summary>
    /// Adds the <see cref="SunfishUnderwaterFeature"/> to every URP renderer the project uses (the default pipeline asset
    /// and each quality level's), so the camera looks underwater when it dips below Sunfish Water. Renderers that
    /// already have it are left as they are.
    /// </summary>
    [InitializeOnLoad]
    public static class SunfishUnderwaterFeatureInstaller
    {
        // Lets the shared Water Surface inspector reach this installer without referencing URP.
        private sealed class RegisteredInstaller : IUnderwaterEffectInstaller
        {
            public bool IsInstalledEverywhere() => SunfishUnderwaterFeatureInstaller.IsInstalledEverywhere();

            public void Install() => AddToAllRenderers();
        }

        static SunfishUnderwaterFeatureInstaller()
        {
            UnderwaterEffectInstallers.Register(new RegisteredInstaller());
        }

        private const string LogPrefix = "[Sunfish Water]";
        private const string FeatureName = "Sunfish Underwater";
        private const string RendererDataListProperty = "m_RendererDataList";
        private const string RendererFeaturesProperty = "m_RendererFeatures";
        private const string RendererFeatureMapProperty = "m_RendererFeatureMap";
        private const string NoUrpMessage = LogPrefix + " No Universal Render Pipeline asset is assigned in Graphics or Quality settings.";
        private const string AddedFormat = LogPrefix + " Added the underwater effect to '{0}'.";
        private const string AlreadyInstalledMessage = LogPrefix + " Every URP renderer already has the underwater effect.";

        /// <summary>Adds the underwater feature to each URP renderer that does not have it yet.</summary>
        public static void AddToAllRenderers()
        {
            List<ScriptableRendererData> renderers = FindProjectRenderers();
            if (renderers.Count == 0)
            {
                Debug.LogWarning(NoUrpMessage);
                return;
            }

            int added = 0;
            foreach (ScriptableRendererData rendererData in renderers)
            {
                if (HasUnderwaterFeature(rendererData))
                {
                    continue;
                }

                AddFeature(rendererData);
                Debug.Log(string.Format(AddedFormat, rendererData.name), rendererData);
                added++;
            }

            if (added == 0)
            {
                Debug.Log(AlreadyInstalledMessage);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>Whether every URP renderer the project uses already has the underwater feature.</summary>
        /// <returns>True when nothing is left to install, or when the project does not use URP.</returns>
        public static bool IsInstalledEverywhere()
        {
            foreach (ScriptableRendererData rendererData in FindProjectRenderers())
            {
                if (!HasUnderwaterFeature(rendererData))
                {
                    return false;
                }
            }

            return true;
        }

        private static List<ScriptableRendererData> FindProjectRenderers()
        {
            var pipelines = new HashSet<UniversalRenderPipelineAsset>();
            AddPipeline(GraphicsSettings.defaultRenderPipeline, pipelines);
            for (int level = 0; level < QualitySettings.names.Length; level++)
            {
                AddPipeline(QualitySettings.GetRenderPipelineAssetAt(level), pipelines);
            }

            var renderers = new List<ScriptableRendererData>();
            foreach (UniversalRenderPipelineAsset pipeline in pipelines)
            {
                SerializedProperty list = new SerializedObject(pipeline).FindProperty(RendererDataListProperty);
                for (int index = 0; list != null && index < list.arraySize; index++)
                {
                    if (list.GetArrayElementAtIndex(index).objectReferenceValue is ScriptableRendererData rendererData && !renderers.Contains(rendererData))
                    {
                        renderers.Add(rendererData);
                    }
                }
            }

            return renderers;
        }

        private static void AddPipeline(RenderPipelineAsset asset, HashSet<UniversalRenderPipelineAsset> pipelines)
        {
            if (asset is UniversalRenderPipelineAsset universal)
            {
                pipelines.Add(universal);
            }
        }

        private static bool HasUnderwaterFeature(ScriptableRendererData rendererData)
        {
            foreach (ScriptableRendererFeature feature in rendererData.rendererFeatures)
            {
                if (feature is SunfishUnderwaterFeature)
                {
                    return true;
                }
            }

            return false;
        }

        // Same bookkeeping as the renderer's own "Add Renderer Feature" button: a sub-asset, the feature list and the
        // local file id map URP uses to keep them in sync.
        private static void AddFeature(ScriptableRendererData rendererData)
        {
            var feature = ScriptableObject.CreateInstance<SunfishUnderwaterFeature>();
            feature.name = FeatureName;
            Undo.RegisterCreatedObjectUndo(feature, FeatureName);
            AssetDatabase.AddObjectToAsset(feature, rendererData);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);

            var serializedRenderer = new SerializedObject(rendererData);
            SerializedProperty features = serializedRenderer.FindProperty(RendererFeaturesProperty);
            SerializedProperty featureMap = serializedRenderer.FindProperty(RendererFeatureMapProperty);
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            featureMap.arraySize++;
            featureMap.GetArrayElementAtIndex(featureMap.arraySize - 1).longValue = localId;
            serializedRenderer.ApplyModifiedProperties();
            EditorUtility.SetDirty(rendererData);
        }
    }
}
