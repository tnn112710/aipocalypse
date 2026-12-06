// Sunfish Water - render pipeline layer. Every pipeline-specific call the water shaders make lives here, so the rest of
// the water code is shared between URP and the Built-in Render Pipeline.
// URP SubShaders include the URP shader library. Built-in SubShaders define SUNFISH_BUILTIN before including any water
// file; this file then provides the same functions on top of UnityCG.
// Built-in also needs SunfishWaterBuiltInSupport.cs, which turns on the camera depth texture and copies the main light's
// screen-space shadows into _SunfishScreenShadows for the transparent water.
// HDRP SubShaders define SUNFISH_HDRP; this file then reads HDRP's depth and color pyramids, its first directional light,
// ambient probe and sky. The water does not receive shadows in HDRP.
#ifndef SUNFISH_WATER_PLATFORM_INCLUDED
#define SUNFISH_WATER_PLATFORM_INCLUDED

#if defined(SUNFISH_HDRP)

// ---------------------------------------------------------------------------------------------
// High Definition Render Pipeline
// ---------------------------------------------------------------------------------------------
#include "../../Includes/SunfishPipeline.hlsl"

#ifndef UNITY_SPECCUBE_LOD_STEPS
    #define UNITY_SPECCUBE_LOD_STEPS 6
#endif

struct Light
{
    half3 direction;
    half3 color;
    half  distanceAttenuation;
    half  shadowAttenuation;
};

float SampleSceneDepth(float2 screenUV)
{
    return SampleCameraDepth(screenUV);
}

// The color pyramid is exposed; the water shades in un-exposed units (SunfishExposure is applied to its final color).
half3 SampleSceneColor(float2 screenUV)
{
    return SampleCameraColor(screenUV) * GetInverseCurrentExposureMultiplier();
}

// World position of the opaque scene at a screen UV, from a raw depth buffer value.
float3 SunfishDepthToWorldPosition(float2 screenUV, float rawDepth)
{
    return GetAbsolutePositionWS(ComputeWorldSpacePosition(screenUV, rawDepth, UNITY_MATRIX_I_VP));
}

// HDRP shadows are not sampled: the water's main light is never shadowed.
float4 TransformWorldToShadowCoord(float3 positionWS)
{
    return 0;
}

// HDRP's first directional light. Its color is in lux; dividing by PI gives the light a Lambert surface reflects,
// so the water matches HDRP Lit objects under the same sun.
Light GetMainLight(float4 shadowCoord)
{
    Light light;
    light.direction = float3(0.0, 1.0, 0.0);
    light.color = 0;
    light.distanceAttenuation = 1.0;
    light.shadowAttenuation = 1.0;
    if (_DirectionalLightCount > 0)
    {
        DirectionalLightData sun = _DirectionalLightDatas[0];
        light.direction = -sun.forward;
        light.color = sun.color * sun.diffuseDimmer * INV_PI;
    }

    return light;
}

half3 SunfishMainLightColor()
{
    return GetMainLight(0).color;
}

half3 SampleSH(float3 normalWS)
{
    return max(SampleSH9(_AmbientProbeData, normalWS), 0.0);
}

// Sky color along a reflection vector, blurred by roughness.
half3 GlossyEnvironmentReflection(float3 reflectVectorWS, float3 positionWS, half perceptualRoughness, half occlusion, float2 screenUV)
{
    half mip = perceptualRoughness * (1.7 - 0.7 * perceptualRoughness) * UNITY_SPECCUBE_LOD_STEPS;
    return SampleSkyTexture(reflectVectorWS, mip, 0).rgb * occlusion;
}

#elif !defined(SUNFISH_BUILTIN)

// ---------------------------------------------------------------------------------------------
// Universal Render Pipeline
// ---------------------------------------------------------------------------------------------
#include "../../Includes/SunfishPipeline.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// World position of the opaque scene at a screen UV, from a raw depth buffer value.
float3 SunfishDepthToWorldPosition(float2 screenUV, float rawDepth)
{
    #if !UNITY_REVERSED_Z
        rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
    #endif
    return ComputeWorldSpacePosition(screenUV, rawDepth, UNITY_MATRIX_I_VP);
}

// Color of the main directional light, for passes that are not lit per object (the full-screen underwater pass).
half3 SunfishMainLightColor()
{
    return _MainLightColor.rgb;
}

#else

// ---------------------------------------------------------------------------------------------
// Built-in Render Pipeline
// ---------------------------------------------------------------------------------------------
#include "../../Includes/SunfishPipeline.hlsl"
#include "UnityLightingCommon.cginc"

#ifndef UNITY_SPECCUBE_LOD_STEPS
    #define UNITY_SPECCUBE_LOD_STEPS 6 // Same as UnityStandardConfig.cginc.
#endif

struct Light
{
    half3 direction;
    half3 color;
    half  distanceAttenuation;
    half  shadowAttenuation;
};

TEXTURE2D(_CameraDepthTexture);
SAMPLER(sampler_CameraDepthTexture);
TEXTURE2D(_GrabTexture);                // GrabPass of the scene behind the water.
SAMPLER(sampler_GrabTexture);
TEXTURE2D(_SunfishScreenShadows);       // Main light screen-space shadows, copied by SunfishWaterBuiltInSupport.
SAMPLER(sampler_SunfishScreenShadows);
float _SunfishScreenShadowsEnabled;     // 1 while _SunfishScreenShadows holds this camera's shadows.
half4 _SunfishMainLightColor;           // Main light color and direction for the full-screen underwater pass,
float4 _SunfishMainLightDirection;      // set by SunfishUnderwaterEffect (per-object passes use the forward light).

float SampleSceneDepth(float2 screenUV)
{
    return SAMPLE_TEXTURE2D_LOD(_CameraDepthTexture, sampler_CameraDepthTexture, screenUV, 0).r;
}

// The GrabPass texture can be stored upside down compared to screen UVs from ComputeScreenPos (Direct3D-like platforms).
half3 SampleSceneColor(float2 screenUV)
{
    #if UNITY_UV_STARTS_AT_TOP
        if (_ProjectionParams.x > 0)
        {
            screenUV.y = 1.0 - screenUV.y;
        }
    #endif
    return SAMPLE_TEXTURE2D_LOD(_GrabTexture, sampler_GrabTexture, screenUV, 0).rgb;
}

// World position at a screen UV and eye depth (perspective cameras).
float3 SunfishEyeDepthToWorldPosition(float2 screenUV, float eyeDepth)
{
    float2 ndc = screenUV * 2.0 - 1.0;
    float3 positionCamera;
    positionCamera.x = (ndc.x + unity_CameraProjection._m02) * eyeDepth / unity_CameraProjection._m00;
    positionCamera.y = (ndc.y + unity_CameraProjection._m12) * eyeDepth / unity_CameraProjection._m11;
    positionCamera.z = eyeDepth;
    return mul(unity_CameraToWorld, float4(positionCamera, 1.0)).xyz;
}

// World position of the opaque scene at a screen UV, from a raw depth buffer value (perspective cameras).
float3 SunfishDepthToWorldPosition(float2 screenUV, float rawDepth)
{
    return SunfishEyeDepthToWorldPosition(screenUV, LinearEyeDepth(rawDepth, _ZBufferParams));
}

// World position of the camera lens (near plane) at a screen UV.
float3 SunfishNearPlaneWorldPosition(float2 screenUV)
{
    return SunfishEyeDepthToWorldPosition(screenUV, _ProjectionParams.y);
}

// Screen position of a world point, used to look up the screen-space shadows.
float4 TransformWorldToShadowCoord(float3 positionWS)
{
    return ComputeScreenPos(TransformWorldToHClip(positionWS));
}

// Main directional light with its shadow at a screen position from TransformWorldToShadowCoord.
Light GetMainLight(float4 shadowCoord)
{
    Light light;
    #if defined(SUNFISH_BUILTIN_FULLSCREEN)
        light.direction = normalize(_SunfishMainLightDirection.xyz);
        light.color = _SunfishMainLightColor.rgb;
    #else
        light.direction = normalize(_WorldSpaceLightPos0.xyz);
        light.color = _LightColor0.rgb;
    #endif
    light.distanceAttenuation = 1.0;
    light.shadowAttenuation = 1.0;
    if (_SunfishScreenShadowsEnabled > 0.5)
    {
        float2 shadowUV = saturate(shadowCoord.xy / max(shadowCoord.w, 1e-5));
        light.shadowAttenuation = SAMPLE_TEXTURE2D_LOD(_SunfishScreenShadows, sampler_SunfishScreenShadows, shadowUV, 0).r;
    }
    return light;
}

half3 SunfishMainLightColor()
{
    return GetMainLight(float4(0, 0, 0, 1)).color;
}

half3 SampleSH(float3 normalWS)
{
    return max(ShadeSH9(float4(normalWS, 1.0)), 0.0);
}

// Sky / reflection probe color along a reflection vector, blurred by roughness.
half3 GlossyEnvironmentReflection(float3 reflectVectorWS, float3 positionWS, half perceptualRoughness, half occlusion, float2 screenUV)
{
    half mip = perceptualRoughness * (1.7 - 0.7 * perceptualRoughness) * UNITY_SPECCUBE_LOD_STEPS;
    half4 encoded = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflectVectorWS, mip);
    return DecodeHDR(encoded, unity_SpecCube0_HDR) * occlusion;
}

#endif

#endif // SUNFISH_WATER_PLATFORM_INCLUDED
