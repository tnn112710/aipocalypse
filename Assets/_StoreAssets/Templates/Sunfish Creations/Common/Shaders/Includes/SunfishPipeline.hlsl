// Sunfish shader pipeline layer. Sunfish shaders are written against the URP shader library API; their Built-in
// SubShaders define SUNFISH_BUILTIN before including their code, and this file then provides the same functions and
// macros on top of UnityCG. HDRP SubShaders define SUNFISH_HDRP and get the same API on top of the HDRP shader library.
// Add a function here the first time a shared shader needs it.
#ifndef SUNFISH_PIPELINE_INCLUDED
#define SUNFISH_PIPELINE_INCLUDED

#if defined(SUNFISH_HDRP)

// ---------------------------------------------------------------------------------------------
// High Definition Render Pipeline
// HDRP renders camera-relative: its world-space functions work on positions relative to the camera. The shared Sunfish
// code needs real world positions (waves, foam, caustics and ripples are anchored to the world), so this layer keeps
// positionWS absolute and converts back to camera-relative only to reach clip space. The macros at the end of this
// section point the shared code at those absolute-space versions; every HDRP header is included before them.
// HDRP lights in physical units with exposure: Sunfish lit passes shade in un-exposed units and multiply the final color
// by SunfishExposure(); unlit overlays keep their authored colors, as HDRP's own Unlit shader does.
// ---------------------------------------------------------------------------------------------
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SphericalHarmonics.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/AtmosphericScattering/AtmosphericScattering.hlsl"

struct VertexPositionInputs
{
    float3 positionWS; // Absolute world position.
    float3 positionVS;
    float4 positionCS;
};

float3 SunfishObjectToWorld(float3 positionOS)
{
    return GetAbsolutePositionWS(TransformObjectToWorld(positionOS));
}

float4 SunfishWorldToHClip(float3 positionWS)
{
    return TransformWorldToHClip(GetCameraRelativePositionWS(positionWS));
}

float3 SunfishCameraPositionWS()
{
    return _WorldSpaceCameraPos;
}

float3 SunfishWorldSpaceViewDir(float3 positionWS)
{
    return _WorldSpaceCameraPos - positionWS;
}

VertexPositionInputs GetVertexPositionInputs(float3 positionOS)
{
    float3 positionRWS = TransformObjectToWorld(positionOS);
    VertexPositionInputs inputs;
    inputs.positionWS = GetAbsolutePositionWS(positionRWS);
    inputs.positionVS = TransformWorldToView(positionRWS);
    inputs.positionCS = TransformWorldToHClip(positionRWS);
    return inputs;
}

// Same as URP's ComputeScreenPos: xy / w is the screen UV, with HDRP's top-left origin on flipped-Y platforms.
float4 ComputeScreenPos(float4 positionCS)
{
    float4 screenPos = positionCS * 0.5;
    #if UNITY_UV_STARTS_AT_TOP
        screenPos.y = -screenPos.y;
    #endif
    screenPos.xy += screenPos.w;
    screenPos.zw = positionCS.zw;
    return screenPos;
}

float3 NormalizeNormalPerPixel(float3 normalWS)
{
    return normalize(normalWS);
}

// HDRP fog is applied per pixel by SunfishApplyFog, so the URP-style vertex fog factor is unused.
float ComputeFogFactor(float clipZ)
{
    return 1.0;
}

half3 MixFog(half3 color, float fogFactor)
{
    return color;
}

// Multiplier from un-exposed light units to the exposed color HDRP renders.
float SunfishExposure()
{
    return GetCurrentExposureMultiplier();
}

// HDRP fog (Fog volume override) over an exposed color. positionCS is the fragment's SV_Position, positionWS absolute.
// premultipliedAlpha: pass the output alpha for premultiplied passes so the fog adds only where the pass covers.
half3 SunfishApplyFog(half3 color, float4 positionCS, float3 positionWS, half premultipliedAlpha)
{
    float3 positionRWS = GetCameraRelativePositionWS(positionWS);
    PositionInputs positionInput = GetPositionInput(positionCS.xy, _ScreenSize.zw, positionCS.z,
                                                    LinearEyeDepth(positionCS.z, _ZBufferParams), positionRWS);
    float3 fogColor;
    float3 fogOpacity;
    if (EvaluateAtmosphericScattering(positionInput, GetWorldSpaceNormalizeViewDir(positionRWS), fogColor, fogOpacity))
    {
        color = color * (1.0 - fogOpacity) + fogColor * premultipliedAlpha;
    }

    return color;
}

#define TransformObjectToWorld SunfishObjectToWorld
#define TransformWorldToHClip SunfishWorldToHClip
#define GetCameraPositionWS SunfishCameraPositionWS
#define GetWorldSpaceViewDir SunfishWorldSpaceViewDir

#elif !defined(SUNFISH_BUILTIN)

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#else

#include "UnityCG.cginc"

#ifndef PI
    #define PI 3.14159265359
#endif
#ifndef TWO_PI
    #define TWO_PI 6.28318530718
#endif

#define TEXTURE2D(textureName) Texture2D textureName
#define SAMPLER(samplerName) SamplerState samplerName
#define SAMPLE_TEXTURE2D(textureName, samplerName, uv) textureName.Sample(samplerName, uv)
#define SAMPLE_TEXTURE2D_LOD(textureName, samplerName, uv, lod) textureName.SampleLevel(samplerName, uv, lod)

struct VertexPositionInputs
{
    float3 positionWS;
    float3 positionVS;
    float4 positionCS;
};

float3 TransformObjectToWorld(float3 positionOS)
{
    return mul(unity_ObjectToWorld, float4(positionOS, 1.0)).xyz;
}

float4 TransformWorldToHClip(float3 positionWS)
{
    return mul(UNITY_MATRIX_VP, float4(positionWS, 1.0));
}

float4 TransformObjectToHClip(float3 positionOS)
{
    return TransformWorldToHClip(TransformObjectToWorld(positionOS));
}

float3 TransformObjectToWorldNormal(float3 normalOS)
{
    return UnityObjectToWorldNormal(normalOS);
}

VertexPositionInputs GetVertexPositionInputs(float3 positionOS)
{
    VertexPositionInputs inputs;
    inputs.positionWS = TransformObjectToWorld(positionOS);
    inputs.positionVS = mul(UNITY_MATRIX_V, float4(inputs.positionWS, 1.0)).xyz;
    inputs.positionCS = TransformWorldToHClip(inputs.positionWS);
    return inputs;
}

float3 GetCameraPositionWS()
{
    return _WorldSpaceCameraPos;
}

float3 GetWorldSpaceViewDir(float3 positionWS)
{
    return _WorldSpaceCameraPos - positionWS;
}

float3 SafeNormalize(float3 vector3)
{
    return vector3 * rsqrt(max(dot(vector3, vector3), 1e-12));
}

float3 NormalizeNormalPerPixel(float3 normalWS)
{
    return normalize(normalWS);
}

float LinearEyeDepth(float rawDepth, float4 zBufferParams)
{
    return 1.0 / (zBufferParams.z * rawDepth + zBufferParams.w);
}

half3 UnpackNormalScale(half4 packedNormal, half scale)
{
    #if defined(UNITY_NO_DXT5nm)
        half3 normal = packedNormal.xyz * 2.0 - 1.0;
        normal.xy *= scale;
        return normal;
    #else
        packedNormal.x *= packedNormal.w;
        half3 normal;
        normal.xy = (packedNormal.xy * 2.0 - 1.0) * scale;
        normal.z = sqrt(1.0 - saturate(dot(normal.xy, normal.xy)));
        return normal;
    #endif
}

// Fog factor from clip-space depth, as Built-in's UNITY_CALC_FOG_FACTOR. 1 = no fog. Needs #pragma multi_compile_fog.
float ComputeFogFactor(float clipZ)
{
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
        UNITY_CALC_FOG_FACTOR(clipZ);
        return unityFogFactor;
    #else
        return 1.0;
    #endif
}

half3 MixFog(half3 color, float fogFactor)
{
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
        return lerp(unity_FogColor.rgb, color, saturate(fogFactor));
    #else
        return color;
    #endif
}

#endif

#endif // SUNFISH_PIPELINE_INCLUDED
