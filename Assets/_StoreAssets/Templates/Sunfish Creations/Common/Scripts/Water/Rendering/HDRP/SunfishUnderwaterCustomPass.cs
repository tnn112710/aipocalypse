using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering.RendererUtils;

namespace SunfishCreations.Common
{
    /// <summary>
    /// HDRP custom pass that makes the camera look underwater whenever it dips below a Sunfish Water surface: the HDRP
    /// counterpart of the URP Sunfish Underwater Feature. It lives on a global Custom Pass Volume (injection point
    /// Before Post Process), which the Water Surface inspector adds for you. The effect reads its colors and waves from
    /// the water material under the camera and costs nothing while the camera is above water.
    /// </summary>
    [Serializable]
    public class SunfishUnderwaterCustomPass : CustomPass
    {
        private const string MaskLightMode = "SunfishWaterMask";
        private const string SourceTextureName = "_SunfishUnderwaterSource";
        private const string MaskTextureName = "_SunfishUnderwaterWaterMask";
        private const string SourceBufferName = "Sunfish Underwater Source";
        private const string MaskBufferName = "Sunfish Underwater Water Mask";
        private const int ShaderPassIndex = 0;


        [Tooltip("How far you can see underwater, in meters. Lower values make the water murkier.")]
        [Min(SunfishUnderwaterState.MinVisibilityDistance)]
        [SerializeField] private float visibilityDistance = SunfishUnderwaterState.DefaultVisibilityDistance;

        [Tooltip("Strength of the gentle underwater wobble. 0 turns it off.")]
        [Range(0f, 1f)]
        [SerializeField] private float distortionStrength = SunfishUnderwaterState.DefaultDistortionStrength;

        [Tooltip("Rarely needed settings.")]
        [SerializeField] private SunfishUnderwaterAdvancedSettings advanced = new SunfishUnderwaterAdvancedSettings();

        // Referenced so the hidden shader is included in builds. Filled automatically.
        [HideInInspector]
        [SerializeField] private Shader underwaterShader;

        private SunfishUnderwaterState state;
        // Created in Setup: HDRP deserializes custom passes, and Unity forbids these calls during serialization.
        private ShaderTagId maskShaderTagId;
        private int sourceTextureId;
        private int maskTextureId;
        private Material underwaterMaterial;
        private RTHandle sourceBuffer;
        private RTHandle maskBuffer;

        /// <summary>Creates the underwater material and the work buffers. Called by HDRP before the first execution.</summary>
        protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
        {
            state = new SunfishUnderwaterState();
            maskShaderTagId = new ShaderTagId(MaskLightMode);
            sourceTextureId = Shader.PropertyToID(SourceTextureName);
            maskTextureId = Shader.PropertyToID(MaskTextureName);
            if (underwaterShader == null)
            {
                underwaterShader = Shader.Find(SunfishUnderwaterState.ShaderName);
            }

            if (underwaterShader != null)
            {
                underwaterMaterial = CoreUtils.CreateEngineMaterial(underwaterShader);
            }

            sourceBuffer = RTHandles.Alloc(Vector2.one, TextureXR.slices, dimension: TextureXR.dimension,
                                           colorFormat: GraphicsFormat.R16G16B16A16_SFloat, useDynamicScale: true,
                                           name: SourceBufferName);
            maskBuffer = RTHandles.Alloc(Vector2.one, TextureXR.slices, dimension: TextureXR.dimension,
                                         colorFormat: GraphicsFormat.R8_UNorm, useDynamicScale: true, name: MaskBufferName);
        }

        /// <summary>Draws the water mask and the underwater look for cameras that are at or below a water surface.</summary>
        protected override void Execute(CustomPassContext context)
        {
            Camera camera = context.hdCamera.camera;
            if (underwaterMaterial == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection
                || !SunfishUnderwaterState.TryFindUnderwaterSurface(camera, out SunfishWaterSurface surface))
            {
                return;
            }

            CommandBuffer cmd = context.cmd;
            state.Capture(surface, visibilityDistance, distortionStrength, advanced);
            state.Apply(cmd);

            DrawWaterMask(context, camera);

            CustomPassUtils.Copy(context, context.cameraColorBuffer, sourceBuffer);
            cmd.SetGlobalTexture(sourceTextureId, sourceBuffer);
            CoreUtils.SetRenderTarget(cmd, context.cameraColorBuffer);
            CoreUtils.DrawFullScreen(cmd, underwaterMaterial, shaderPassId: ShaderPassIndex);
        }

        /// <summary>Releases the material and buffers.</summary>
        protected override void Cleanup()
        {
            CoreUtils.Destroy(underwaterMaterial);
            underwaterMaterial = null;
            sourceBuffer?.Release();
            sourceBuffer = null;
            maskBuffer?.Release();
            maskBuffer = null;
        }

        // Draws the SunfishWaterMask pass of every water renderer: which side of the water each pixel sees. It uses the
        // same displaced mesh as the visible water, so the waterline also matches where the near plane clips it.
        private void DrawWaterMask(CustomPassContext context, Camera camera)
        {
            CoreUtils.SetRenderTarget(context.cmd, maskBuffer, ClearFlag.Color, Color.clear);
            var rendererListDescription = new RendererListDesc(maskShaderTagId, context.cullingResults, camera)
            {
                renderQueueRange = RenderQueueRange.all,
                sortingCriteria = SortingCriteria.None,
                rendererConfiguration = PerObjectData.None,
            };
            UnityEngine.Rendering.RendererList waterRenderers = context.renderContext.CreateRendererList(rendererListDescription);
            CoreUtils.DrawRendererList(context.renderContext, context.cmd, waterRenderers);
            context.cmd.SetGlobalTexture(maskTextureId, maskBuffer);
        }
    }
}
