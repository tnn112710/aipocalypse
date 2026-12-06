using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunfishCreations.Common
{
    /// <summary>Rarely needed settings of the underwater effect, kept out of the main view. Shared by every pipeline.</summary>
    [Serializable]
    public class SunfishUnderwaterAdvancedSettings
    {
        [Tooltip("Use a custom fog color instead of the shallow and deep colors of the water material.")]
        public bool overrideFogColor;

        [Tooltip("Custom underwater fog color, used when Override Fog Color is on.")]
        public Color fogColor = SunfishUnderwaterState.DefaultOverrideFogColor;

        [Tooltip("Shimmering light patterns on underwater ground and objects. Follows the water material's caustics toggle.")]
        public bool lakebedShimmer = true;
    }

    /// <summary>
    /// The water state the underwater shader (Hidden/Sunfish/Underwater) reads: values copied from the water material
    /// under the camera into shader globals. Shared by the underwater effect of every render pipeline, so the URP feature,
    /// the HDRP custom pass and the Built-in water camera always agree. Keep in sync with UnderwaterInput.hlsl.
    /// </summary>
    public class SunfishUnderwaterState
    {
        /// <summary>Name of the full-screen underwater shader.</summary>
        public const string ShaderName = "Hidden/Sunfish/Underwater";

        /// <summary>Default underwater visibility, in meters.</summary>
        public const float DefaultVisibilityDistance = 20f;

        /// <summary>Lowest underwater visibility, in meters.</summary>
        public const float MinVisibilityDistance = 0.5f;

        /// <summary>Default strength of the underwater wobble.</summary>
        public const float DefaultDistortionStrength = 0.5f;

        /// <summary>Default custom fog color.</summary>
        public static readonly Color DefaultOverrideFogColor = new Color(0.08f, 0.32f, 0.45f, 1f);

        private const string CausticsKeyword = "_WATER_CAUSTICS";
        private const string GlobalPrefix = "_SunfishUnderwater";

        // Water material properties mirrored into the underwater pass.
        private static readonly string[] CopiedFloatProperties =
        {
            "_DepthDistance",
            "_CausticsTileSize", "_CausticsSpeed", "_CausticsSharpness", "_CausticsMaxDepth",
            "_WaveSteepness",
            "_Wave1Amplitude", "_Wave1Wavelength", "_Wave1Speed", "_Wave1Direction",
            "_Wave2Amplitude", "_Wave2Wavelength", "_Wave2Speed", "_Wave2Direction",
            "_Wave3Amplitude", "_Wave3Wavelength", "_Wave3Speed", "_Wave3Direction",
        };
        private static readonly string[] CopiedColorProperties = { "_ShallowColor", "_DeepColor", "_CausticsColor" };
        private static readonly string[] AmplitudeProperties = { "_Wave1Amplitude", "_Wave2Amplitude", "_Wave3Amplitude" };

        private static readonly int[] MaterialFloatIds = ToIds(CopiedFloatProperties, string.Empty);
        private static readonly int[] GlobalFloatIds = ToIds(CopiedFloatProperties, GlobalPrefix);
        private static readonly int[] MaterialColorIds = ToIds(CopiedColorProperties, string.Empty);
        private static readonly int[] GlobalColorIds = ToIds(CopiedColorProperties, GlobalPrefix);
        private static readonly int[] AmplitudeIds = ToIds(AmplitudeProperties, string.Empty);

        private static readonly int SurfaceHeightId = Shader.PropertyToID(GlobalPrefix + "_SurfaceHeight");
        private static readonly int VisibilityDistanceId = Shader.PropertyToID(GlobalPrefix + "_VisibilityDistance");
        private static readonly int DistortionStrengthId = Shader.PropertyToID(GlobalPrefix + "_DistortionStrength");
        private static readonly int CausticsEnabledId = Shader.PropertyToID(GlobalPrefix + "_CausticsEnabled");
        private static readonly int FogColorOverrideId = Shader.PropertyToID(GlobalPrefix + "_FogColorOverride");

        private readonly float[] floats = new float[CopiedFloatProperties.Length];
        private readonly Color[] colors = new Color[CopiedColorProperties.Length];
        private float surfaceHeight;
        private float visibilityDistance;
        private float distortionStrength;
        private bool causticsEnabled;
        private Color fogColorOverride;

        /// <summary>
        /// Finds the water surface the camera is at or below. False when the camera is above every crest, so the
        /// underwater effect can skip the frame entirely.
        /// </summary>
        /// <param name="camera">The rendering camera.</param>
        /// <param name="surface">The water surface under the camera.</param>
        /// <returns>True when the camera's near plane can be under the water.</returns>
        public static bool TryFindUnderwaterSurface(Camera camera, out SunfishWaterSurface surface)
        {
            if (!SunfishWaterSurface.TryFindSurface(camera.transform.position, out surface))
            {
                return false;
            }

            Material waterMaterial = surface.WaterMaterial;
            return waterMaterial != null && IsNearPlaneBelowCrests(camera, surface.BaseHeight, waterMaterial);
        }

        /// <summary>Sum of the absolute wave amplitudes of a water material: the highest a crest can rise.</summary>
        /// <param name="material">A Sunfish Water material.</param>
        /// <returns>The total amplitude in meters.</returns>
        public static float GetTotalWaveAmplitude(Material material)
        {
            float total = 0f;
            foreach (int amplitudeId in AmplitudeIds)
            {
                if (material.HasProperty(amplitudeId))
                {
                    total += Mathf.Abs(material.GetFloat(amplitudeId));
                }
            }

            return total;
        }

        /// <summary>Reads this frame's values from the water surface and the effect settings.</summary>
        /// <param name="surface">The water surface under the camera.</param>
        /// <param name="visibility">How far the camera sees underwater, in meters.</param>
        /// <param name="distortion">Strength of the underwater wobble, 0 to 1.</param>
        /// <param name="advanced">The effect's advanced settings.</param>
        public void Capture(SunfishWaterSurface surface, float visibility, float distortion, SunfishUnderwaterAdvancedSettings advanced)
        {
            Material waterMaterial = surface.WaterMaterial;
            for (int i = 0; i < MaterialFloatIds.Length; i++)
            {
                floats[i] = waterMaterial.HasProperty(MaterialFloatIds[i]) ? waterMaterial.GetFloat(MaterialFloatIds[i]) : 0f;
            }

            for (int i = 0; i < MaterialColorIds.Length; i++)
            {
                colors[i] = waterMaterial.HasProperty(MaterialColorIds[i]) ? waterMaterial.GetColor(MaterialColorIds[i]) : Color.clear;
            }

            surfaceHeight = surface.BaseHeight;
            visibilityDistance = Mathf.Max(visibility, MinVisibilityDistance);
            distortionStrength = distortion;
            causticsEnabled = advanced.lakebedShimmer && waterMaterial.IsKeywordEnabled(CausticsKeyword);
            fogColorOverride = advanced.overrideFogColor ? advanced.fogColor : Color.clear;
        }

        /// <summary>Copies the captured values into a copy that a render pass reads later in the frame.</summary>
        /// <param name="destination">The state to overwrite.</param>
        public void CopyTo(SunfishUnderwaterState destination)
        {
            Array.Copy(floats, destination.floats, floats.Length);
            Array.Copy(colors, destination.colors, colors.Length);
            destination.surfaceHeight = surfaceHeight;
            destination.visibilityDistance = visibilityDistance;
            destination.distortionStrength = distortionStrength;
            destination.causticsEnabled = causticsEnabled;
            destination.fogColorOverride = fogColorOverride;
        }

        /// <summary>Receives the underwater shader globals, so any kind of command buffer can set them.</summary>
        public interface IGlobalSetter
        {
            /// <summary>Sets a global float.</summary>
            void SetFloat(int propertyId, float value);

            /// <summary>Sets a global color.</summary>
            void SetColor(int propertyId, Color value);
        }

        /// <summary>Hands every underwater shader global to a setter (a struct, so nothing is allocated per frame).</summary>
        /// <param name="setter">Sets the globals, for example on the pipeline's command buffer.</param>
        public void Apply<TSetter>(ref TSetter setter) where TSetter : struct, IGlobalSetter
        {
            for (int i = 0; i < GlobalFloatIds.Length; i++)
            {
                setter.SetFloat(GlobalFloatIds[i], floats[i]);
            }

            for (int i = 0; i < GlobalColorIds.Length; i++)
            {
                setter.SetColor(GlobalColorIds[i], colors[i]);
            }

            setter.SetFloat(SurfaceHeightId, surfaceHeight);
            setter.SetFloat(VisibilityDistanceId, visibilityDistance);
            setter.SetFloat(DistortionStrengthId, distortionStrength);
            setter.SetFloat(CausticsEnabledId, causticsEnabled ? 1f : 0f);
            setter.SetColor(FogColorOverrideId, fogColorOverride);
        }

        /// <summary>Sets the shader globals from a command buffer, so each camera draws with its own water state.</summary>
        /// <param name="cmd">The command buffer recording the underwater pass.</param>
        public void Apply(CommandBuffer cmd)
        {
            var setter = new CommandBufferSetter { Cmd = cmd };
            Apply(ref setter);
        }

        /// <summary>Sets the shader globals immediately, for pipelines that draw the effect outside a command buffer.</summary>
        public void Apply()
        {
            var setter = new ImmediateSetter();
            Apply(ref setter);
        }

        private struct CommandBufferSetter : IGlobalSetter
        {
            public CommandBuffer Cmd;

            public void SetFloat(int propertyId, float value) => Cmd.SetGlobalFloat(propertyId, value);

            public void SetColor(int propertyId, Color value) => Cmd.SetGlobalColor(propertyId, value);
        }

        private struct ImmediateSetter : IGlobalSetter
        {
            public void SetFloat(int propertyId, float value) => Shader.SetGlobalFloat(propertyId, value);

            public void SetColor(int propertyId, Color value) => Shader.SetGlobalColor(propertyId, value);
        }

        // True if any corner of the camera's near plane can be under the highest possible wave crest.
        private static bool IsNearPlaneBelowCrests(Camera camera, float surfaceBaseHeight, Material waterMaterial)
        {
            float highestCrest = surfaceBaseHeight + GetTotalWaveAmplitude(waterMaterial);
            float nearDistance = camera.nearClipPlane;

            for (int x = 0; x <= 1; x++)
            {
                for (int y = 0; y <= 1; y++)
                {
                    Vector3 corner = camera.ViewportToWorldPoint(new Vector3(x, y, nearDistance));
                    if (corner.y <= highestCrest)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static int[] ToIds(string[] propertyNames, string prefix)
        {
            int[] ids = new int[propertyNames.Length];
            for (int i = 0; i < propertyNames.Length; i++)
            {
                ids[i] = Shader.PropertyToID(prefix + propertyNames[i]);
            }

            return ids;
        }
    }
}
