// Sunfish Underwater (full-screen pass).
// Drawn after transparents by SunfishUnderwaterFeature (URP), SunfishUnderwaterCustomPass (HDRP) or SunfishWaterCamera (Built-in), only while the camera is near or below a Sunfish Water surface.
// Per pixel it decides whether the camera looks through water: it sees the water's underside, or it sees underwater
// geometry with no water surface in front (the camera near plane clipped it away). The water mask written by the water
// shader's SunfishWaterMask pass tells which side of the water each pixel sees, so the waterline always matches the
// rendered surface. Underwater pixels are wobbled, tinted, given lakebed caustics and fogged toward the water colors;
// above-water pixels pass through untouched.
Shader "Hidden/Sunfish/Underwater"
{
    Properties
    {
        // Built-in: the camera image Graphics.Blit hands over. Declared so the blit can bind it (URP uses _BlitTexture).
        [HideInInspector] _MainTex ("Source", 2D) = "white" {}
    }

    SubShader
    {
        // Skipped when URP is not installed, so the project still imports cleanly under other pipelines.
        PackageRequirements
        {
            "com.unity.render-pipelines.universal": "17.0.0"
        }

        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        Pass
        {
            Name "Underwater"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment UnderwaterFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Includes/UnderwaterInput.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D_X(_SunfishUnderwaterWaterMask);

            half3 SampleUnderwaterSource(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
            }

            half LoadUnderwaterMask(float2 uv)
            {
                return LOAD_TEXTURE2D_X(_SunfishUnderwaterWaterMask, uv * _ScreenSize.xy).r;
            }

            #include "Includes/UnderwaterPass.hlsl"

            half4 UnderwaterFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return ShadeUnderwater(input.texcoord);
            }
            ENDHLSL
        }
    }

    // High Definition Render Pipeline: drawn by SunfishUnderwaterCustomPass before post-processing. The camera color is
    // exposed, so the source is un-exposed for the shading and the result exposed again.
    SubShader
    {
        PackageRequirements
        {
            "com.unity.render-pipelines.high-definition": "17.0.0"
        }

        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "Opaque" }

        Pass
        {
            Name "Underwater"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex UnderwaterVertex
            #pragma fragment UnderwaterFragment

            #define SUNFISH_HDRP
            #include "Includes/UnderwaterInput.hlsl"

            TEXTURE2D_X(_SunfishUnderwaterSource);
            TEXTURE2D_X(_SunfishUnderwaterWaterMask);

            struct UnderwaterVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            half3 SampleUnderwaterSource(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_SunfishUnderwaterSource, s_linear_clamp_sampler,
                                              ClampAndScaleUVForBilinear(uv), 0).rgb * GetInverseCurrentExposureMultiplier();
            }

            half LoadUnderwaterMask(float2 uv)
            {
                return LOAD_TEXTURE2D_X(_SunfishUnderwaterWaterMask, uv * _ScreenSize.xy).r;
            }

            #include "Includes/UnderwaterPass.hlsl"

            UnderwaterVaryings UnderwaterVertex(uint vertexID : SV_VertexID)
            {
                UnderwaterVaryings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(vertexID, UNITY_RAW_FAR_CLIP_VALUE);
                output.uv = GetFullScreenTriangleTexCoord(vertexID);
                return output;
            }

            half4 UnderwaterFragment(UnderwaterVaryings input) : SV_Target
            {
                return half4(ShadeUnderwater(input.uv).rgb * SunfishExposure(), 1.0);
            }
            ENDHLSL
        }
    }

    // Built-in Render Pipeline: drawn by SunfishWaterCamera from OnRenderImage.
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            Name "Underwater"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex UnderwaterVertex
            #pragma fragment UnderwaterFragment

            #define SUNFISH_BUILTIN
            #define SUNFISH_BUILTIN_FULLSCREEN
            #include "Includes/UnderwaterInput.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct UnderwaterAttributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct UnderwaterVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            half3 SampleUnderwaterSource(float2 uv)
            {
                return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb;
            }

            float GetWaterHeightAt(float2 positionXZ); // UnderwaterPass.hlsl

            // Built-in has no water mask: the lens itself decides. Where the camera's near plane is under the wavy
            // surface the view starts underwater (it sees the underside or underwater geometry), elsewhere above it.
            // This is the waterline across the lens that the URP mask pass provides.
            half LoadUnderwaterMask(float2 uv)
            {
                float3 lensWS = SunfishNearPlaneWorldPosition(uv);
                return lensWS.y < GetWaterHeightAt(lensWS.xz) ? 0.5 : 1.0;
            }

            #include "Includes/UnderwaterPass.hlsl"

            UnderwaterVaryings UnderwaterVertex(UnderwaterAttributes input)
            {
                UnderwaterVaryings output;
                output.positionCS = UnityObjectToClipPos(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 UnderwaterFragment(UnderwaterVaryings input) : SV_Target
            {
                return ShadeUnderwater(input.uv);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
