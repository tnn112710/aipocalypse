#include_with_pragmas "Packages/space.distantlands.cozyweather.core/Runtime/Rendering/Shaders/Data/Includes/CozyFogVariables.hlsl"
#include_with_pragmas "Packages/space.distantlands.cozyweather.core/Runtime/Rendering/Shaders/Data/Includes/CozyBaseVariables.hlsl"

TEXTURE2D_X(_BlitTex);
TEXTURE2D_X(_BeforeCloudsTex);
TEXTURE2D_X(_AfterCloudsTex);
TEXTURE2D_X(_SkyTex);
TEXTURE2D_X(_FogTex);
TEXTURE2D_X(_CloudTex);
TEXTURE2D_X(_SunshaftsTex);
TEXTURE2D_X(_VolumetricCloudTex);
TEXTURE2D_X(_VolumetricCloudDepthTex);
SamplerState linear_clamp_sampler;
float4 _CozyCompositeCloudSize;

static const float DEPTH_DISTANCE = 50000.0;

void AccumulateVolumetricCloud(float2 uv, float weight, inout float4 color, inout float depth, inout float totalWeight)
{
    float sampleDepth = SAMPLE_TEXTURE2D_X(_VolumetricCloudDepthTex, sampler_PointClamp, uv).r;
    if (sampleDepth > 0.0)
    {
        color += SAMPLE_TEXTURE2D_X(_VolumetricCloudTex, sampler_PointClamp, uv) * weight;
        depth += sampleDepth * weight;
        totalWeight += weight;
    }
}

void SampleVolumetricCloud(float2 uv, out float4 color, out float depth)
{
    color = 0.0;
    depth = 1.0;
    if (_CozyCompositeCloudSize.z < 0.5)
    {
        color = SAMPLE_TEXTURE2D_X(_VolumetricCloudTex, linear_clamp_sampler, uv);
        depth = SAMPLE_TEXTURE2D_X(_VolumetricCloudDepthTex, linear_clamp_sampler, uv).r;
        return;
    }

    float2 size = _CozyCompositeCloudSize.xy;
    float2 pixel = uv * size - 0.5;
    float2 fraction = frac(pixel);
    float2 uv00 = (floor(pixel) + 0.5) / size;
    float2 texel = rcp(size);
    float totalWeight = 0.0;
    color = 0.0;
    depth = 0.0;

    AccumulateVolumetricCloud(uv00, (1.0 - fraction.x) * (1.0 - fraction.y), color, depth, totalWeight);
    AccumulateVolumetricCloud(uv00 + float2(texel.x, 0), fraction.x * (1.0 - fraction.y), color, depth, totalWeight);
    AccumulateVolumetricCloud(uv00 + float2(0, texel.y), (1.0 - fraction.x) * fraction.y, color, depth, totalWeight);
    AccumulateVolumetricCloud(uv00 + texel, fraction.x * fraction.y, color, depth, totalWeight);

    if (totalWeight > 0.0)
    {
        color /= totalWeight;
        depth /= totalWeight;
    }
    else
        depth = 1.0;
}


void CompositeSky_float(float2 uv, out float4 output) {
    
    float4 sceneColor = SAMPLE_TEXTURE2D_X(_BlitTex, linear_clamp_sampler, uv);
    float4 fogColor = SAMPLE_TEXTURE2D_X(_FogTex, linear_clamp_sampler, uv);
    float4 beforeClouds = SAMPLE_TEXTURE2D_X(_BeforeCloudsTex, linear_clamp_sampler, uv);
    float4 afterClouds = SAMPLE_TEXTURE2D_X(_AfterCloudsTex, linear_clamp_sampler, uv);
    float4 skyColor = SAMPLE_TEXTURE2D_X(_SkyTex, linear_clamp_sampler, uv);
    float4 cloudColor = SAMPLE_TEXTURE2D_X(_CloudTex, linear_clamp_sampler, uv);
    float4 sunshaftsColor = SAMPLE_TEXTURE2D_X(_SunshaftsTex, linear_clamp_sampler, uv);
    float4 volumetricCloudColor;
    float cloudDepth;
    SampleVolumetricCloud(uv, volumetricCloudColor, cloudDepth);

    float rawDepth = SampleSceneDepth(uv);
    float depth01 = Linear01Depth(rawDepth, _ZBufferParams);
    #if !UNITY_REVERSED_Z
    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
    #endif
    float3 scenePosition = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
    float sceneDistance = unity_OrthoParams.w > 0.5 ? depth01 * _ProjectionParams.z : distance(_WorldSpaceCameraPos, scenePosition);

    float3 sceneWithFog = lerp(sceneColor.rgb, fogColor.rgb, fogColor.a);
    float3 skyWithFog = lerp(skyColor.rgb, fogColor.rgb, fogColor.a * CZY_Fog_Layers_SkyFogAmount);
    float3 cloudsWithFog = lerp(cloudColor.rgb, fogColor.rgb, fogColor.a * CZY_Fog_Layers_CloudsFogAmount);
    float3 volumetricCloudsWithFog = lerp(volumetricCloudColor.rgb, fogColor.rgb, (fogColor.a * saturate(cloudDepth * 10 * CZY_Fog_Base_DensityMultiplier * CZY_Base_Weather_FogCoverage)) * CZY_Fog_Layers_CloudsFogAmount);

    skyWithFog = lerp(skyWithFog, beforeClouds.rgb, beforeClouds.a);
    skyWithFog = lerp(skyWithFog, cloudsWithFog, cloudColor.a); 
    skyWithFog = lerp(skyWithFog, afterClouds.rgb, afterClouds.a);

    float3 combinedSkyAndFog = lerp(sceneWithFog, skyWithFog, step(1.0, depth01 * max(skyColor.a, cloudColor.a)));

    // Volumetric Cloud Depth Blending & Occlusion

    float cloudFadeRange = 250.0;
    float depthMix = smoothstep(sceneDistance - cloudFadeRange, sceneDistance, cloudDepth * DEPTH_DISTANCE);

    if (depth01 >= 1.0 && volumetricCloudColor.a > 0.0) {
        depthMix = lerp(depthMix, 0, volumetricCloudColor.a);
    }
    
    // Combine depth occlusion with the cloud's intrinsic alpha channel
    float finalCloudAlpha = volumetricCloudColor.a * (1-depthMix);
    float3 finalColor = lerp(combinedSkyAndFog, volumetricCloudsWithFog.rgb, finalCloudAlpha);

    finalColor.rgb += sunshaftsColor.rgb;


    output = float4(finalColor.rgb, 1.0);
}