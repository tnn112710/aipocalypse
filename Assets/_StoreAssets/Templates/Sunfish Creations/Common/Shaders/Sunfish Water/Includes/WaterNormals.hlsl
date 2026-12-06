// Sunfish Water - optional detail normal mapping on top of the wave normals.
// Two scrolling layers of the same normal map are sampled in world XZ, so the detail covers the whole water
// surface seamlessly, independent of the mesh UVs. The result is applied in the tangent frame of the displaced waves
// and fades out with camera distance. Off by default (Normal Strength 0) to keep the clean stylized look.
// The detail normal only drives specular, Fresnel and reflections; diffuse lighting keeps the smooth wave normal.
#ifndef SUNFISH_WATER_NORMALS_INCLUDED
#define SUNFISH_WATER_NORMALS_INCLUDED

#include "WaterInput.hlsl"

static const float NORMAL_LAYER_WEIGHT = 0.5;

// Samples one scrolling normal map layer. tileSize: world metres covered by one texture repeat.
float3 SampleNormalLayer(float2 positionXZ, float tileSize, float2 scrollSpeed)
{
    float2 uv = GetScrollingWorldUV(positionXZ, tileSize, scrollSpeed);
    float4 packedNormal = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv);
    return UnpackNormalScale(packedNormal, _NormalStrength);
}

// Averages both detail layers into one tangent-space normal, so two layers are no stronger than one.
float3 GetDetailNormalTS(float2 positionXZ)
{
    float3 layerA = SampleNormalLayer(positionXZ, _NormalTileSizeA, _NormalScrollA.xy);
    float3 layerB = SampleNormalLayer(positionXZ, _NormalTileSizeB, _NormalScrollB.xy);
    return normalize(lerp(layerA, layerB, NORMAL_LAYER_WEIGHT));
}

// 1 near the camera, 0 beyond the fade end distance, so small ripples don't turn into noise at the horizon.
float GetDetailNormalFade(float3 positionWS)
{
    float cameraDistance = distance(positionWS, GetCameraPositionWS());
    float fadeRange = max(_NormalFadeEnd - _NormalFadeStart, WATER_EPSILON);
    return 1.0 - saturate((cameraDistance - _NormalFadeStart) / fadeRange);
}

// Perturbs the wave normal with the detail normal map.
// tangentWS follows world +X along the waves (the texture U axis); the bitangent follows world +Z (texture V).
float3 ApplyDetailNormal(float3 waveNormalWS, float3 waveTangentWS, float3 positionWS)
{
    float3 normalWS = normalize(waveNormalWS);
    float3 tangentWS = normalize(waveTangentWS - normalWS * dot(waveTangentWS, normalWS));
    float3 bitangentWS = cross(tangentWS, normalWS);
    float3 detailNormalTS = GetDetailNormalTS(positionWS.xz);
    float3 detailNormalWS = tangentWS * detailNormalTS.x + bitangentWS * detailNormalTS.y + normalWS * detailNormalTS.z;
    return normalize(lerp(normalWS, detailNormalWS, GetDetailNormalFade(positionWS)));
}

#endif // SUNFISH_WATER_NORMALS_INCLUDED
