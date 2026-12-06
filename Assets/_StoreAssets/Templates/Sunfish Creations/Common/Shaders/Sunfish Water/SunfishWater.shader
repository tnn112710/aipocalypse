// Sunfish Water (URP, HDRP and Built-in).
// A hand-written, soft stylized transparent water shader meant to be extended feature by feature.
// Each feature lives in its own include under Includes/:
//   WaterInput.hlsl      - material properties (UnityPerMaterial CBUFFER), constants and shared noise helpers
//   WaterWaves.hlsl      - Gerstner wave displacement, normals and normalized wave height (vertex stage)
//   WaterNormals.hlsl    - scrolling detail normal map on top of the wave normals
//   WaterDepth.hlsl      - scene depth, shore/shallow/deep color ramp, soft shoreline edge, shore and crest foam
//   WaterRefraction.hlsl - distorted view of the scene behind the water (_WATER_REFRACTION)
//   WaterCaustics.hlsl   - animated procedural caustics projected onto the lakebed (_WATER_CAUSTICS)
//   WaterSurfacePattern.hlsl - scrolling surface pattern texture over the whole water
//   WaterRipples.hlsl    - interactive ripple rings uploaded by SunfishWaterRipples.cs (_WATER_RIPPLES)
//   WaterLighting.hlsl   - Fresnel, sky/probe reflection, horizon color, shadows, highlight, glints and crest scatter
//   WaterUnderside.hlsl  - the surface seen from below by an underwater camera (Snell's window)
// Requires the camera Depth Texture, and the Opaque Texture for refraction, on the active URP asset.
Shader "Sunfish/Water"
{
    Properties
    {
        [Header(Depth Color)]
        _ShoreColor ("Shore Color", Color) = (0.5, 0.89, 0.84, 0.15)
        _ShallowColor ("Shallow Color", Color) = (0.18, 0.71, 0.76, 0.55)
        _DeepColor ("Deep Color", Color) = (0.1, 0.35, 0.62, 0.95)
        _ShallowDistance ("Shallow Depth (m)", Float) = 0.8
        _DepthDistance ("Deep Depth (m)", Float) = 4
        _EdgeFadeDistance ("Shoreline Edge Fade (m)", Float) = 0.05

        [Header(Horizon)]
        _HorizonColor ("Horizon Color (alpha = strength)", Color) = (0.62, 0.74, 0.92, 0.6)
        _HorizonStartDistance ("Horizon Start Distance (m)", Float) = 30
        _HorizonEndDistance ("Horizon End Distance (m)", Float) = 180

        [Header(Refraction)]
        [Toggle(_WATER_REFRACTION)] _RefractionEnabled ("Enable Refraction (needs Opaque Texture)", Float) = 1
        _RefractionStrength ("Refraction Strength", Range(0, 0.15)) = 0.04

        [Header(Caustics)]
        [Toggle(_WATER_CAUSTICS)] _CausticsEnabled ("Enable Caustics", Float) = 1
        _CausticsColor ("Caustics Color (alpha = strength)", Color) = (0.85, 1, 0.95, 0.6)
        _CausticsTileSize ("Caustics Cell Size (m)", Float) = 1.4
        _CausticsSpeed ("Caustics Speed", Float) = 1.2
        _CausticsSharpness ("Caustics Line Width", Range(0.01, 1)) = 0.18
        _CausticsMaxDepth ("Caustics Max Depth (m)", Float) = 3

        [Header(Shore Foam)]
        _FoamColor ("Foam Color (alpha = strength)", Color) = (1, 0.99, 0.96, 1)
        _FoamDistance ("Intersection Foam Distance (m)", Float) = 0.15
        _FoamSoftness ("Foam Edge Softness", Range(0.001, 1)) = 0.12
        _FoamBreakup ("Foam Noise Breakup", Range(0, 1)) = 0.7
        _FoamNoiseScale ("Foam Noise Scale", Float) = 2.5
        _FoamScrollSpeed ("Foam Scroll Speed (XY = world XZ m/s)", Vector) = (0.05, 0.03, 0, 0)
        _FoamTexture ("Foam Texture (R, optional)", 2D) = "white" {}
        _FoamBandCount ("Shore Band Count", Float) = 3
        _FoamBandSpeed ("Shore Band Speed", Float) = 0.35
        _FoamBandDistance ("Shore Band Distance (m)", Float) = 1.2
        _FoamBandStrength ("Shore Band Strength", Range(0, 1)) = 0.8

        [Header(Crest Foam and Scatter)]
        _CrestFoamStrength ("Crest Foam Strength", Range(0, 1)) = 0.35
        _CrestFoamThreshold ("Crest Foam Height Threshold", Range(-1, 1)) = 0.75
        _CrestFoamSoftness ("Crest Foam Softness", Range(0.001, 1)) = 0.15
        _ScatterColor ("Crest Scatter Color", Color) = (0.3, 0.95, 0.8, 1)
        _ScatterStrength ("Crest Scatter Strength", Range(0, 2)) = 0.6

        [Header(Normal Map)]
        [Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength (0 = off)", Range(0, 1)) = 0.35
        _NormalTileSizeA ("Layer A Tile Size (m)", Float) = 6
        _NormalScrollA ("Layer A Scroll Speed (XY = world XZ m/s)", Vector) = (0.12, 0.08, 0, 0)
        _NormalTileSizeB ("Layer B Tile Size (m)", Float) = 2.5
        _NormalScrollB ("Layer B Scroll Speed (XY = world XZ m/s)", Vector) = (-0.07, 0.11, 0, 0)
        _NormalFadeStart ("Fade Start Distance (m)", Float) = 15
        _NormalFadeEnd ("Fade End Distance (m)", Float) = 60

        [Header(Surface Pattern)]
        _SurfacePatternTexture ("Pattern Texture (R, black = off)", 2D) = "black" {}
        _SurfacePatternColor ("Pattern Color (alpha = strength)", Color) = (0.85, 0.98, 1, 0.25)
        _SurfacePatternCutoff ("Pattern Cutoff", Range(0, 1)) = 0.55
        _SurfacePatternSoftness ("Pattern Edge Softness", Range(0.001, 1)) = 0.3
        _SurfacePatternTileSizeA ("Layer A Tile Size (m)", Float) = 8
        _SurfacePatternScrollA ("Layer A Scroll Speed (XY = world XZ m/s)", Vector) = (0.1, 0.05, 0, 0)
        _SurfacePatternTileSizeB ("Layer B Tile Size (m)", Float) = 5
        _SurfacePatternScrollB ("Layer B Scroll Speed (XY = world XZ m/s)", Vector) = (-0.06, 0.09, 0, 0)

        [Header(Fresnel)]
        _ReflectionColor ("Reflection Tint Color", Color) = (0.72, 0.84, 0.96, 1)
        _FresnelPower ("Fresnel Power", Range(0.1, 10)) = 4
        _FresnelStrength ("Fresnel Strength", Range(0, 1)) = 0.7
        _EnvironmentReflection ("Sky / Probe Reflection (0 = flat color only)", Range(0, 1)) = 0.5
        _ReflectionRoughness ("Reflection Blur", Range(0, 1)) = 0.15

        [Header(Lighting)]
        _SpecularColor ("Specular Color", Color) = (1, 0.97, 0.9, 1)
        _Glossiness ("Glossiness", Range(0, 1)) = 0.95
        _ShadowStrength ("Received Shadow Strength", Range(0, 1)) = 0.6
        [HDR] _GlintColor ("Sun Glint Color (alpha = strength)", Color) = (4, 3.8, 3.4, 1)
        _GlintTileSize ("Sun Glint Size (m)", Float) = 0.12
        _GlintThreshold ("Sun Glint Threshold", Range(0, 1)) = 0.55

        [Header(Ripples)]
        [Toggle(_WATER_RIPPLES)] _RipplesEnabled ("Enable Ripples (needs Sunfish Water Ripples in the scene)", Float) = 1
        _RippleNormalStrength ("Ripple Normal Strength", Range(0, 2)) = 0.6
        _RippleFoamStrength ("Ripple Foam Strength", Range(0, 1)) = 0.5
        _RippleWavelength ("Ripple Wavelength (m)", Float) = 0.18

        [Header(Waves)]
        _WaveSteepness ("Wave Steepness", Range(0, 1)) = 0.3

        [Header(Wave 1)]
        _Wave1Amplitude ("Amplitude (m)", Float) = 0.07
        _Wave1Wavelength ("Wavelength (m)", Float) = 8
        _Wave1Speed ("Speed (m/s)", Float) = 1.2
        _Wave1Direction ("Direction (degrees)", Range(0, 360)) = 0

        [Header(Wave 2)]
        _Wave2Amplitude ("Amplitude (m)", Float) = 0.045
        _Wave2Wavelength ("Wavelength (m)", Float) = 4.5
        _Wave2Speed ("Speed (m/s)", Float) = 0.9
        _Wave2Direction ("Direction (degrees)", Range(0, 360)) = 60

        [Header(Wave 3)]
        _Wave3Amplitude ("Amplitude (m)", Float) = 0.025
        _Wave3Wavelength ("Wavelength (m)", Float) = 2.3
        _Wave3Speed ("Speed (m/s)", Float) = 0.7
        _Wave3Direction ("Direction (degrees)", Range(0, 360)) = 220

        [Header(Rendering)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode (Off = visible from underwater)", Float) = 0
    }

    SubShader
    {
        // Skipped when URP is not installed, so the project still imports cleanly under other pipelines.
        PackageRequirements
        {
            "com.unity.render-pipelines.universal": "17.0.0"
        }

        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma shader_feature_local_fragment _WATER_REFRACTION
            #pragma shader_feature_local_fragment _WATER_CAUSTICS
            #pragma shader_feature_local_fragment _WATER_RIPPLES

            #include "Includes/WaterForwardPass.hlsl"
            ENDHLSL
        }

        // Which side of the water each pixel sees (1 = top, 0.5 = underside, 0 = no water), drawn only by
        // SunfishUnderwaterFeature while the camera is near the surface. Uses the exact same displaced mesh as the
        // Forward pass, so the underwater waterline matches the rendered surface even where the near plane clips it.
        Pass
        {
            Name "SunfishWaterMask"
            Tags { "LightMode" = "SunfishWaterMask" }

            ZWrite Off
            ZTest Always
            Cull Off
            Blend One One
            BlendOp Max

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex WaterMaskVertex
            #pragma fragment WaterMaskFragment
            #pragma multi_compile_instancing

            #include "Includes/WaterMaskPass.hlsl"
            ENDHLSL
        }
    }

    // High Definition Render Pipeline. Refraction reads HDRP's color pyramid, lighting its first directional light,
    // ambient probe and sky; HDRP's Fog applies on top. Placed before the Built-in SubShader, which has no pipeline tag.
    SubShader
    {
        PackageRequirements
        {
            "com.unity.render-pipelines.high-definition": "17.0.0"
        }

        Tags
        {
            "RenderPipeline" = "HDRenderPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex WaterVertex
            #pragma fragment WaterFragmentHDRP
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _WATER_REFRACTION
            #pragma shader_feature_local_fragment _WATER_CAUSTICS
            #pragma shader_feature_local_fragment _WATER_RIPPLES

            #define SUNFISH_HDRP
            #include "Includes/WaterForwardPass.hlsl"

            half4 WaterFragmentHDRP(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                half4 color = WaterFragment(input, isFrontFace);
                color.rgb = SunfishApplyFog(color.rgb * SunfishExposure(), input.positionCS, input.positionWS, 1.0);
                return color;
            }
            ENDHLSL
        }

        // Same as the URP water mask pass, drawn by SunfishUnderwaterCustomPass.
        Pass
        {
            Name "SunfishWaterMask"
            Tags { "LightMode" = "SunfishWaterMask" }

            ZWrite Off
            ZTest Always
            Cull Off
            Blend One One
            BlendOp Max

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex WaterMaskVertex
            #pragma fragment WaterMaskFragment
            #pragma multi_compile_instancing

            #define SUNFISH_HDRP
            #include "Includes/WaterMaskPass.hlsl"
            ENDHLSL
        }
    }

    // Built-in Render Pipeline. Refraction reads a GrabPass; depth and main-light shadows come from
    // SunfishWaterBuiltInSupport, which also turns on the camera depth texture.
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        // Unnamed GrabPass: grabbed per camera. A named one is grabbed once per frame and shared by every camera.
        GrabPass { }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "ForwardBase" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _WATER_REFRACTION
            #pragma shader_feature_local_fragment _WATER_CAUSTICS
            #pragma shader_feature_local_fragment _WATER_RIPPLES

            #define SUNFISH_BUILTIN
            #include "Includes/WaterForwardPass.hlsl"
            ENDHLSL
        }
    }

    FallBack Off
}
