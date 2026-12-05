#ifndef COZYSimpleParticleLighting
#define COZYSimpleParticleLighting

#ifndef SHADERGRAPH_PREVIEW
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#endif

#define COZY_HAS_ADDITIONAL_LIGHTS 1

void SimpleParticleLighting_float(
    float3 worldPos,
    float3 worldNormal,
    float normalWeight,
    float pointLightStrength,
    float ambientAmount,
    out float3 lighting)
{
    float w = saturate(normalWeight);

    #if defined(SHADERGRAPH_PREVIEW)
    float3 previewDir = normalize(float3(0.5, 0.8, 0.3));
    float previewNdl = lerp(1.0, saturate(dot(normalize(worldNormal), previewDir)), w);
    lighting = float3(1, 1, 1) * lerp(0.2, 1.0, previewNdl);
    #else
    const float3 N = SafeNormalize(worldNormal);
    const float3 ambientN = SafeNormalize(lerp(float3(0, 1, 0), N, w));

    float3 result = float3(0, 0, 0);

    result += SampleSH(ambientN) * ambientAmount;

    float4 shadowCoord = TransformWorldToShadowCoord(worldPos);
    half4 shadowMask = half4(1, 1, 1, 1);
    Light mainLight = GetMainLight(shadowCoord, worldPos, shadowMask);

    float mainNdl = lerp(1.0, saturate(dot(N, mainLight.direction)), w);
    result += mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation * mainNdl);

    #if COZY_HAS_ADDITIONAL_LIGHTS

    uint pixelLightCount = GetAdditionalLightsCount();

    #if USE_FORWARD_PLUS || USE_CLUSTER_LIGHT_LOOP
    InputData inputData = (InputData)0;
    inputData.positionWS = worldPos;
    inputData.normalizedScreenSpaceUV = ComputeNormalizedDeviceCoordinates(worldPos, GetWorldToHClipMatrix());

    for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
    {
        Light dirLight = GetAdditionalLight(dirIndex, worldPos);
        float dirNdl = lerp(1.0, saturate(dot(N, dirLight.direction)), w);
        result += dirLight.color * (dirLight.distanceAttenuation * dirNdl * pointLightStrength);
    }
    #endif

    LIGHT_LOOP_BEGIN(pixelLightCount)
    Light light = GetAdditionalLight(lightIndex, worldPos);
    float ndl = lerp(1.0, saturate(dot(N, light.direction)), w);
    float attenuation = light.distanceAttenuation * 8.0;
    float remappedAttenuation = attenuation / (1.0 + attenuation);
    result += light.color * (remappedAttenuation * ndl * pointLightStrength);
    LIGHT_LOOP_END

    #endif

    lighting = result;
    #endif
}

void SimpleParticleLighting_half(
    half3 worldPos,
    half3 worldNormal,
    half normalWeight,
    half pointLightStrength,
    half ambientAmount,
    out half3 lighting)
{
    float3 l;
    SimpleParticleLighting_float(worldPos, worldNormal, normalWeight, pointLightStrength, ambientAmount, l);
    lighting = (half3)l;
}

#endif