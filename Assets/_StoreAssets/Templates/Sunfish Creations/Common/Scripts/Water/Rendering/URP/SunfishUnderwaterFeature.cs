using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SunfishCreations.Common
{
    /// <summary>
    /// URP renderer feature that makes the camera look underwater whenever it dips below a Sunfish Water surface.
    /// Add it once to the URP Renderer asset; no scene setup is needed. The effect reads its colors and waves from the
    /// water material under the camera, so it always matches the water, and costs nothing while the camera is above water.
    /// </summary>
    public class SunfishUnderwaterFeature : ScriptableRendererFeature
    {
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

        private Material underwaterMaterial;
        private UnderwaterPass underwaterPass;

        /// <summary>Creates the render pass. Called by URP when the renderer is built or the feature changes.</summary>
        public override void Create()
        {
            if (underwaterShader == null)
            {
                underwaterShader = Shader.Find(SunfishUnderwaterState.ShaderName);
            }

            underwaterPass = new UnderwaterPass
            {
                renderPassEvent = RenderPassEvent.AfterRenderingTransparents,
            };
        }

        /// <summary>Queues the underwater pass for cameras that are at or below a water surface.</summary>
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            CameraType cameraType = renderingData.cameraData.cameraType;
            if (cameraType == CameraType.Preview || cameraType == CameraType.Reflection)
            {
                return;
            }

            if (!SunfishUnderwaterState.TryFindUnderwaterSurface(renderingData.cameraData.camera, out SunfishWaterSurface surface)
                || !TryGetMaterial(out Material material))
            {
                return;
            }

            underwaterPass.Setup(material, surface, visibilityDistance, distortionStrength, advanced);
            underwaterPass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(underwaterPass);
        }

        /// <summary>Releases the underwater material.</summary>
        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(underwaterMaterial);
            underwaterMaterial = null;
        }

        private bool TryGetMaterial(out Material material)
        {
            if (underwaterMaterial == null && underwaterShader != null)
            {
                underwaterMaterial = CoreUtils.CreateEngineMaterial(underwaterShader);
            }

            material = underwaterMaterial;
            return material != null;
        }

        /// <summary>Full-screen pass that copies the water state into shader globals and draws the underwater shader.</summary>
        private class UnderwaterPass : ScriptableRenderPass
        {
            private const string PassName = "Sunfish Underwater";
            private const string MaskPassName = "Sunfish Underwater Water Mask";
            private const string DestinationTextureName = "_SunfishUnderwaterColor";
            private const string MaskTextureName = "_SunfishUnderwaterWaterMask";
            private const string MaskLightMode = "SunfishWaterMask";
            private const int ShaderPassIndex = 0;
            private static readonly Vector4 FullScreenScaleBias = new Vector4(1f, 1f, 0f, 0f);

            private static readonly ShaderTagId MaskShaderTagId = new ShaderTagId(MaskLightMode);
            private static readonly int MaskTextureId = Shader.PropertyToID(MaskTextureName);

            private readonly SunfishUnderwaterState state = new SunfishUnderwaterState();
            private Material underwaterMaterial;

            private class MaskPassData
            {
                public RendererListHandle WaterRenderers;
            }

            private class PassData
            {
                public TextureHandle Source;
                public Material Material;
                public readonly SunfishUnderwaterState State = new SunfishUnderwaterState();
            }

            /// <summary>Stores what this frame's pass needs. Called right before the pass is enqueued.</summary>
            public void Setup(Material underwater, SunfishWaterSurface surface, float visibilityDistance, float distortionStrength,
                              SunfishUnderwaterAdvancedSettings advanced)
            {
                underwaterMaterial = underwater;
                state.Capture(surface, visibilityDistance, distortionStrength, advanced);
            }

            /// <summary>Records the full-screen underwater draw into the render graph.</summary>
            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
                if (resourceData.isActiveTargetBackBuffer || underwaterMaterial == null)
                {
                    return;
                }

                UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
                RenderTextureDescriptor descriptor = cameraData.cameraTargetDescriptor;
                descriptor.depthStencilFormat = GraphicsFormat.None;
                descriptor.msaaSamples = 1;
                RecordWaterMask(renderGraph, frameData, resourceData, cameraData, descriptor);

                TextureHandle source = resourceData.activeColorTexture;
                TextureHandle destination = UniversalRenderer.CreateRenderGraphTexture(renderGraph, descriptor,
                                                                                       DestinationTextureName, false);

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass(PassName, out PassData passData))
                {
                    passData.Source = source;
                    passData.Material = underwaterMaterial;
                    state.CopyTo(passData.State);

                    builder.UseTexture(source, AccessFlags.Read);
                    if (resourceData.cameraDepthTexture.IsValid())
                    {
                        builder.UseTexture(resourceData.cameraDepthTexture, AccessFlags.Read);
                    }

                    builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
                    // Main light shadow map (for caustics) and the depth texture are read as globals.
                    builder.UseAllGlobalTextures(true);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc((PassData data, RasterGraphContext context) => ExecutePass(data, context));
                }

                resourceData.cameraColor = destination;
            }

            // Draws the SunfishWaterMask pass of every water renderer: which side of the water each pixel sees.
            // It uses the same displaced mesh as the visible water, so the waterline also matches where the near plane clips it.
            private static void RecordWaterMask(RenderGraph renderGraph, ContextContainer frameData, UniversalResourceData resourceData,
                                                UniversalCameraData cameraData, RenderTextureDescriptor colorDescriptor)
            {
                UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
                UniversalLightData lightData = frameData.Get<UniversalLightData>();

                RenderTextureDescriptor maskDescriptor = colorDescriptor;
                maskDescriptor.graphicsFormat = GraphicsFormat.R8_UNorm;
                TextureHandle mask = UniversalRenderer.CreateRenderGraphTexture(renderGraph, maskDescriptor, MaskTextureName, true);

                DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(MaskShaderTagId, renderingData, cameraData,
                                                                                       lightData, SortingCriteria.None);
                FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.all);
                RendererListParams rendererListParams = new RendererListParams(renderingData.cullResults, drawingSettings, filteringSettings);

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass(MaskPassName, out MaskPassData passData))
                {
                    passData.WaterRenderers = renderGraph.CreateRendererList(rendererListParams);
                    builder.UseRendererList(passData.WaterRenderers);
                    if (resourceData.cameraDepthTexture.IsValid())
                    {
                        builder.UseTexture(resourceData.cameraDepthTexture, AccessFlags.Read);
                    }

                    builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                    builder.SetGlobalTextureAfterPass(mask, MaskTextureId);
                    builder.SetRenderFunc((MaskPassData data, RasterGraphContext context) => context.cmd.DrawRendererList(data.WaterRenderers));
                }
            }

            // Globals are set from the command buffer so every camera draws with its own water state.
            private static void ExecutePass(PassData data, RasterGraphContext context)
            {
                var globals = new RasterGlobalSetter { Cmd = context.cmd };
                data.State.Apply(ref globals);
                Blitter.BlitTexture(context.cmd, data.Source, FullScreenScaleBias, data.Material, ShaderPassIndex);
            }

            private struct RasterGlobalSetter : SunfishUnderwaterState.IGlobalSetter
            {
                public RasterCommandBuffer Cmd;

                public void SetFloat(int propertyId, float value) => Cmd.SetGlobalFloat(propertyId, value);

                public void SetColor(int propertyId, Color value) => Cmd.SetGlobalColor(propertyId, value);
            }
        }
    }
}
