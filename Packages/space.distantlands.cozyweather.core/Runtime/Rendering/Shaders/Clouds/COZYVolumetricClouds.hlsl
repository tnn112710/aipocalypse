#include_with_pragmas "Packages/space.distantlands.cozyweather.core/Runtime/Rendering/Shaders/Data/Includes/CozyBaseVariables.hlsl"
#include_with_pragmas "Packages/space.distantlands.cozyweather.core/Runtime/Rendering/Shaders/Data/Includes/CozyCloudsVariables.hlsl"
#include_with_pragmas "Packages/space.distantlands.cozyweather.core/Runtime/Rendering/Shaders/Data/Includes/CozyFogVariables.hlsl"
#include "Packages/space.distantlands.cozyweather.core/Runtime/Rendering/Shaders/Data/Includes/CozyUtilities.hlsl"

#include "Packages/space.distantlands.cozyweather.core/Runtime/Rendering/Shaders/Clouds/CloudVolumes.hlsl"

TEXTURE2D_X(_FogTex); SAMPLER(sampler_FogTex);
TEXTURE2D_X(_SkyTex); SAMPLER(sampler_SkyTex);
TEXTURE2D_X(_HistoryTex); SAMPLER(sampler_HistoryTex);
TEXTURE2D_X(_DepthHistoryTex); SAMPLER(sampler_DepthHistoryTex);
TEXTURE2D_X_FLOAT(_CozySceneDepthHistoryTex);
float4x4 _CozyPrevViewProjMatrix[2];
float4x4 _CozyPrevInvViewProjMatrix[2];
float4 _CozyPrevViewPositions[2];
float4 _CozyCloudHistorySize;
float _HistoryWeight;
float _CozyCloudDepthCulling;

static const float DEPTH_DISTANCE = 50000.0;

#ifndef CZY_MAX_POINT_LIGHTS
#define CZY_MAX_POINT_LIGHTS 8
#endif

#ifndef CZY_POINT_LIGHT_STRENGTH
#define CZY_POINT_LIGHT_STRENGTH 1.0
#endif

#ifndef CZY_POINT_LIGHT_ANISOTROPY
#define CZY_POINT_LIGHT_ANISOTROPY 0.55
#endif

int CZY_CloudAdditionalLightCount;
float4 CZY_CloudAdditionalLightPositions[CZY_MAX_POINT_LIGHTS];
float4 CZY_CloudAdditionalLightColors[CZY_MAX_POINT_LIGHTS];

#ifndef CZY_CLOUD_DOME_RADIUS
#define CZY_CLOUD_DOME_RADIUS 30000.0
#endif

float CloudAltitude(float3 p)
{
    const float R = CZY_CLOUD_DOME_RADIUS;
    float2 h = p.xz - _WorldSpaceCameraPos.xz;
    float h2 = dot(h, h);
    float len = sqrt(h2 + (p.y + R) * (p.y + R));
    return (h2 + p.y * (p.y + 2.0 * R)) / (len + R);
}

float3 CloudFlatten(float3 p)
{
    return float3(p.x, CloudAltitude(p), p.z);
}

float3 CloudUnflatten(float3 p)
{
    const float R = CZY_CLOUD_DOME_RADIUS;
    float2 h = p.xz - _WorldSpaceCameraPos.xz;
    float radius = R + p.y;
    float y = -R + sqrt(max(radius * radius - dot(h, h), 0.0));
    return float3(p.x, y, p.z);
}

bool CloudRaySphere(float camAlt, float3 rd, float shellAlt, out float t0, out float t1)
{
    const float R = CZY_CLOUD_DOME_RADIUS;
    float b = (R + camAlt) * rd.y;
    float c = (camAlt - shellAlt) * (2.0 * R + camAlt + shellAlt);
    float disc = b * b - c;
    t0 = 0;
    t1 = 0;
    if (disc < 0.0)
        return false;
    float s = sqrt(disc);
    t0 = -b - s;
    t1 = -b + s;
    return true;
}

bool CloudShellEntry(float3 rd, float bottomAlt, float topAlt, out float tEnter)
{
    tEnter = 0;
    float camAlt = _WorldSpaceCameraPos.y;
    float t0, t1;

    if (camAlt > topAlt)
    {
        if (! CloudRaySphere(camAlt, rd, topAlt, t0, t1) || t0 <= 0.0)
            return false;
        tEnter = t0;
        return true;
    }

    if (camAlt < bottomAlt)
    {
        if (rd.y <= 0.01)
            return false;
        CloudRaySphere(camAlt, rd, bottomAlt, t0, t1);
        tEnter = t1;
        return true;
    }

    return true;
}

bool CheckDepthAtUV(float2 uv, float maxDistance)
{
    float rawDepth = SampleSceneDepth(uv);
    if (Linear01Depth(rawDepth, _ZBufferParams) >= 0.99999)
        return false;

    #if !UNITY_REVERSED_Z
    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
    #endif

    // Reconstruct ray from camera through uv without full inverse-VP per tap
    float3 worldPos = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
    float3 delta = worldPos - _WorldSpaceCameraPos;
    return dot(delta, delta) < maxDistance * maxDistance;
}

bool CloudFootprintOccluded(float2 screenUV, float3 viewDir)
{
    if (_CozyCloudDepthCulling < 0.5 || unity_OrthoParams.w > 0.5)
        return false;

    float shellEntry;
    float halfHeight = CZY_Clouds_Volumetric_Height;
    float bottom = CZY_Clouds_Volumetric_PlacementHeight - halfHeight;
    float top = CZY_Clouds_Volumetric_PlacementHeight + halfHeight;
    if (!CloudShellEntry(viewDir, bottom, top, shellEntry) || shellEntry <= 250.0)
        return false;

    float2 screenSize = GetScaledScreenParams().xy;
    float2 texelSize = rcp(screenSize);
    float2 halfTexel = texelSize * 0.5;
    float2 radius = rcp(_CozyCloudHistorySize.xy);

    float2 minUV = clamp(screenUV - radius + halfTexel, halfTexel, 1.0 - halfTexel);
    float2 maxUV = clamp(screenUV + radius - halfTexel, halfTexel, 1.0 - halfTexel);
    float2 centerUV = clamp(screenUV, halfTexel, 1.0 - halfTexel);
    float maxDistance = shellEntry - 250.0;

    if (!CheckDepthAtUV(centerUV, maxDistance)) return false;
    if (!CheckDepthAtUV(maxUV, maxDistance)) return false;
    if (!CheckDepthAtUV(float2(minUV.x, maxUV.y), maxDistance)) return false;
    if (!CheckDepthAtUV(float2(maxUV.x, minUV.y), maxDistance)) return false;
    if (!CheckDepthAtUV(minUV, maxDistance)) return false;

    return true;
}

bool CloudHistoryFootprintValid(float2 uv)
{
    if (_CozyCloudDepthCulling < 0.5)
        return true;

    float2 size = _CozyCloudHistorySize.xy;
    float2 basePixel = floor(uv * size - 0.5);
    float2 uv00 = (basePixel + 0.5) / size;
    float2 texel = rcp(size);
    return SAMPLE_TEXTURE2D_X(_DepthHistoryTex, sampler_PointClamp, uv00).r > 0.0 &&
        SAMPLE_TEXTURE2D_X(_DepthHistoryTex, sampler_PointClamp, uv00 + float2(0, texel.y)).r > 0.0 &&
        SAMPLE_TEXTURE2D_X(_DepthHistoryTex, sampler_PointClamp, uv00 + float2(texel.x, 0)).r > 0.0 &&
        SAMPLE_TEXTURE2D_X(_DepthHistoryTex, sampler_PointClamp, uv00 + texel).r > 0.0;
}

bool CloudSceneDepthHistoryValid(float2 historyUV, float currentRawDepth, float3 currentWorldPos, uint eyeIndex)
{
    float previousRawDepth = SAMPLE_TEXTURE2D_X(_CozySceneDepthHistoryTex, sampler_PointClamp, historyUV).r;
    #if UNITY_REVERSED_Z
    bool currentSky = currentRawDepth <= 0.000001;
    bool previousSky = previousRawDepth <= 0.000001;
    #else
    bool currentSky = currentRawDepth >= 0.999999;
    bool previousSky = previousRawDepth >= 0.999999;
    #endif

    if (currentSky || previousSky)
        return currentSky && previousSky;

    #if !UNITY_REVERSED_Z
    previousRawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, previousRawDepth);
    #endif
    float3 previousWorldPos = ComputeWorldSpacePosition(historyUV, previousRawDepth, _CozyPrevInvViewProjMatrix[eyeIndex]);
    float currentDistance = distance(_WorldSpaceCameraPos.xyz, currentWorldPos);
    float previousDistance = distance(_WorldSpaceCameraPos.xyz, previousWorldPos);
    return abs(currentDistance - previousDistance) <= max(5.0, 0.02 * min(currentDistance, previousDistance));
}

float Jitter(float2 uv) {
    return max(SAMPLE_TEXTURE2D(CZY_Clouds_Volumetric_BlueNoise, samplerCZY_Clouds_Volumetric_BlueNoise, uv + frac(_Time.y * 10)).r, 0.01);
}

float CloudCoverageCurve()
{
    float oneMinus = RemapValue(CZY_Base_Weather_CumulusCoverage, 0, 1, -0.2, 1) - 1;
    return min(1.2 - oneMinus * oneMinus, 0.99);
}

float CloudPlacementField(float3 samplePos, float heightValue, float coverage)
{
    float c = CZY_Clouds_Volumetric_Cohesion;
    float3 cameraPos = GetCameraPositionWS();

    #if CZY_USE_CLOUDSVOLUMETRIC3DPLACEMENT

    float3 pHigh = samplePos * 0.001 * 0.1 * CZY_Clouds_Volumetric_PlacementScale1;
    float3 pLow = samplePos * 0.0002 * 0.15 * CZY_Clouds_Volumetric_PlacementScale2;
    float highN = SAMPLE_TEXTURE3D_LOD(CZY_Clouds_Volumetric_NoiseTexture, samplerCZY_Clouds_Volumetric_NoiseTexture, pHigh, 0).g;
    float lowN = SAMPLE_TEXTURE3D_LOD(CZY_Clouds_Volumetric_NoiseTexture, samplerCZY_Clouds_Volumetric_NoiseTexture, pLow, 0).g;
    
    #else

    float2 pHigh = samplePos.xz * 0.001 * 0.05 * CZY_Clouds_Volumetric_PlacementScale1.xz;
    float2 pLow = samplePos.xz * 0.0002 * 0.05 * CZY_Clouds_Volumetric_PlacementScale2.xz;
    float highN = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Volumetric_MainTexture, samplerCZY_Clouds_Volumetric_MainTexture, pHigh, 0).r;
    float lowN = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Volumetric_MainTexture, samplerCZY_Clouds_Volumetric_MainTexture, pLow, 0).g;
    
    #endif

    float n = lerp((highN + lowN) * 0.5, lowN * 0.85 + highN * 0.15, c);
    float gain = lerp(10.0, 18.0, c);

    return (n - (1.0 - coverage * heightValue)) * gain;
}

float CloudPointLightPhase(float cosTheta)
{
    float g = CZY_POINT_LIGHT_ANISOTROPY;
    float g2 = g * g;
    float hg = (1.0 - g2) / pow(max(1.0 + g2 - 2.0 * g * cosTheta, 0.0001), 1.5);
    return hg;
}

float3 ComputeCloudPointLights(float3 worldPos, float3 viewDir)
{
    float3 result = 0;

    int count = min(CZY_CloudAdditionalLightCount, CZY_MAX_POINT_LIGHTS);
    for (int li = 0; li < count; li++)
    {
        float4 lp = CZY_CloudAdditionalLightPositions[li];
        float3 toLight = lp.xyz - worldPos;
        float dist2 = dot(toLight, toLight);
        float range = max(lp.w, 0.001);
        float range2 = range * range;

        if (dist2 >= range2)
            continue;

        float dist = sqrt(dist2);
        float3 lightDir = toLight / max(dist, 0.0001);

        float window = saturate(1.0 - (dist2 / range2) * (dist2 / range2));
        window *= window;
        float atten = window / max(dist2, 1.0);

        float phase = CloudPointLightPhase(dot(viewDir, -lightDir));
        result += CZY_CloudAdditionalLightColors[li].rgb * atten * phase;
    }

    return result * CZY_POINT_LIGHT_STRENGTH;
}

void ComputeVolumetricLights(float3 position, out float lighting)
{
    float3 worldPos = position;
    lighting = 1;

    for (int i = 0; i < 4; i++)
    {
        worldPos -= normalize(CZY_Base_Orientation_SunDirection - float3(0, 0.3, 0)) * CZY_Clouds_Volumetric_HighlightStepSize;
        float3 pos = CloudFlatten(worldPos) + CZY_Base_Weather_CloudWorldOffset;
        float3 windOffset = float3(CZY_Base_Weather_CloudWindOffset.x, 0, CZY_Base_Weather_CloudWindOffset.z) * 150 * CZY_Clouds_Volumetric_WindStrength;

        float halfHeight = CZY_Clouds_Volumetric_Height;
        float cloudTop = CZY_Clouds_Volumetric_PlacementHeight + halfHeight;
        float cloudBottom = CZY_Clouds_Volumetric_PlacementHeight - halfHeight;

        float2 heightInCloud = float2(saturate((pos.y - cloudBottom) / (cloudTop - cloudBottom)), 0);
        float cloudCoverage = CloudCoverageCurve();

        float cumulusRamp = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Volumetric_Ramp, samplerCZY_Clouds_Volumetric_Ramp, heightInCloud, 0.0).r;

        #if defined(CZY_USE_CLOUDSCUMULONIMBUS)
        float2 heightRamp = (pos.y - cloudBottom) / (cloudTop - cloudBottom);
        float2 baseUV = float2(pos.x, pos.z) * 0.000005 + float2(0.64, 0.25) * 0.005 * (1 - sin(heightRamp * 3.1415)) * 0.1;
        float2 uv4 = baseUV * 1 * CZY_Clouds_Volumetric_PlacementScale2 + windOffset * 0.001;

        float nimbusRamp = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Cumulonimbus_Ramp, samplerCZY_Clouds_Cumulonimbus_Ramp, heightInCloud, 0.0).r;
        float nimbusPlacement = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Volumetric_MainTexture, samplerCZY_Clouds_Volumetric_MainTexture, (uv4), 3.0).r;

        cumulusRamp = lerp(cumulusRamp, nimbusRamp, saturate( -nimbusPlacement + 3 * CZY_Base_Weather_CumulonimbusCoverage));
        #endif
        float heightValue = cumulusRamp;

        float placement = CloudPlacementField(pos + windOffset, heightValue, cloudCoverage);
        
        #if CZY_USE_CLOUDSVOLUMETRICVOLUMES
        placement = ApplyCloudVolumes(pos, placement);
        #endif

        lighting -= saturate(placement) * 0.33;

        if (lighting <= 0.002) {
            lighting = 0;
            return;
        }
    }
}

void ComputeVolumetricSelfShadow(float3 position, out float lighting)
{
    // Flattened space: stepping "up" the dome's local normal is simply +y here
    float3 pos = CloudFlatten(position) + CZY_Base_Weather_CloudWorldOffset;
    float3 volumePos = CloudFlatten(position);
    lighting = 1;

    for (int i = 0; i < 6; i++)
    {
        float stepHeight = 0.1 * CZY_Clouds_Volumetric_Height;
        pos += float3(0, stepHeight, 0);
        volumePos += float3(0, stepHeight, 0);
        float3 windOffset = float3(CZY_Base_Weather_CloudWindOffset.x, 0, CZY_Base_Weather_CloudWindOffset.z) * 150 * CZY_Clouds_Volumetric_WindStrength;

        float halfHeight = CZY_Clouds_Volumetric_Height;
        float cloudTop = CZY_Clouds_Volumetric_PlacementHeight + halfHeight;
        float cloudBottom = CZY_Clouds_Volumetric_PlacementHeight - halfHeight;

        float2 heightRamp = (pos.y - cloudBottom) / (cloudTop - cloudBottom);

        if (heightRamp.x > 1)
        {
            lighting = saturate(lighting);
            return;
        }

        float2 heightInCloud = float2(saturate((pos.y - cloudBottom) / (cloudTop - cloudBottom)), 0);
        float cloudCoverage = CloudCoverageCurve();

        float cumulusRamp = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Volumetric_Ramp, samplerCZY_Clouds_Volumetric_Ramp, heightInCloud, 0.0).r;

        #if defined(CZY_USE_CLOUDSCUMULONIMBUS)
        float2 baseUV = float2(pos.x, pos.z) * 0.000005 + float2(0.64, 0.25) * 0.005 * (1 - sin(heightRamp * 3.1415)) * 0.1;
        float2 uv4 = baseUV * 1 * CZY_Clouds_Volumetric_PlacementScale2 + windOffset * 0.001;

        float nimbusRamp = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Cumulonimbus_Ramp, samplerCZY_Clouds_Cumulonimbus_Ramp, heightInCloud, 0.0).r;
        float nimbusPlacement = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Volumetric_MainTexture, samplerCZY_Clouds_Volumetric_MainTexture, (uv4), 3.0).r;

        cumulusRamp = lerp(cumulusRamp, nimbusRamp, saturate( -nimbusPlacement + 2 * CZY_Base_Weather_CumulonimbusCoverage));
        #endif
        float heightValue = cumulusRamp;

        float placement = CloudPlacementField(pos + windOffset, heightValue, cloudCoverage);
        
        #if CZY_USE_CLOUDSVOLUMETRICVOLUMES
        placement = ApplyCloudVolumes(pos, placement);
        #endif

        lighting -= saturate(placement) * 0.2;
        
        if (lighting <= 0.002) {
            lighting = 0;
            return;
        }
    }

    lighting = saturate(lighting);
}

float GetVolumetricDensity(float3 pos, float3 viewDir, out float lightingRatio, out float shadowRatio, out float highlightRatio, out float3 pointLightColor) {
    lightingRatio = 0;
    highlightRatio = 0;
    shadowRatio = 1;
    pointLightColor = 0;

    float3 windOffset = float3(CZY_Base_Weather_CloudWindOffset.x, 0, CZY_Base_Weather_CloudWindOffset.z) * 150 * CZY_Clouds_Volumetric_WindStrength;

    float halfHeight = CZY_Clouds_Volumetric_Height;
    float cloudTop = CZY_Clouds_Volumetric_PlacementHeight + halfHeight;
    float cloudBottom = CZY_Clouds_Volumetric_PlacementHeight - halfHeight;

    // Flattened position: height ramp + noise follow the dome's curvature
    float3 flatPos = CloudFlatten(pos);

    float2 heightRamp = (flatPos.y - cloudBottom) / (cloudTop - cloudBottom);

    float2 heightInCloud = float2(saturate((flatPos.y - cloudBottom) / (cloudTop - cloudBottom)), 0);
    float3 samplePos = flatPos + CZY_Base_Weather_CloudWorldOffset;
    float3 remappedPosition = samplePos * 0.0002;

    float cloudCoverage = CloudCoverageCurve();

    float cumulusRamp = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Volumetric_Ramp, samplerCZY_Clouds_Volumetric_Ramp, heightInCloud, 0).r;

    #if defined(CZY_USE_CLOUDSCUMULONIMBUS)
    float2 baseUV = samplePos.xz * 0.000005 + float2(0.64, 0.25) * 0.005 * (1 - sin(heightRamp * 3.1415)) * 0.1;
    float2 uv4 = baseUV * 1 * CZY_Clouds_Volumetric_PlacementScale2 + windOffset * 0.001;

    float nimbusRamp = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Cumulonimbus_Ramp, samplerCZY_Clouds_Cumulonimbus_Ramp, heightInCloud, 0).r;
    float nimbusPlacement = SAMPLE_TEXTURE2D_LOD(CZY_Clouds_Cumulonimbus_MainTexture, samplerCZY_Clouds_Cumulonimbus_MainTexture, (uv4), 2.0).r;

    cumulusRamp = lerp(cumulusRamp, nimbusRamp, saturate( -nimbusPlacement + 2 * CZY_Base_Weather_CumulonimbusCoverage));
    #endif
    float heightValue = cumulusRamp;

    float cloudPlacement = CloudPlacementField(samplePos + windOffset, heightValue, cloudCoverage);
    
    #if CZY_USE_CLOUDSVOLUMETRICVOLUMES
    cloudPlacement = ApplyCloudVolumes(pos, cloudPlacement);
    #endif

    if (cloudPlacement <= 0.001) {
        lightingRatio = 0;
        return 0;
    }

    float noise3D = (1 - SAMPLE_TEXTURE3D_LOD(CZY_Clouds_Volumetric_NoiseTexture, samplerCZY_Clouds_Volumetric_NoiseTexture, (remappedPosition * CZY_Clouds_Volumetric_NoiseScale + float3(CZY_Base_Weather_CloudNoiseTime * 0.02, CZY_Base_Weather_CloudNoiseTime * 0.01, 0)), 0).g) * CZY_Clouds_Volumetric_NoiseAmount;

    float edgeWeight = lerp(1.0, saturate(1.0 - cloudPlacement * 0.1), CZY_Clouds_Volumetric_Cohesion);
    float density = saturate(cloudPlacement - noise3D * edgeWeight) * CZY_Clouds_Volumetric_Density * 0.01;

    lightingRatio = ((0.5 - (heightRamp.x)) * CZY_Clouds_Volumetric_DarkeningIntensity) + 0.5;
    
    if (density > 0)
    {
        #if CZY_USE_CLOUDSVOLUMETRICHIGHLIGHTS
        ComputeVolumetricLights(pos, highlightRatio);
        #endif

        #if CZY_USE_CLOUDSVOLUMETRICSELFSHADOWING
        ComputeVolumetricSelfShadow(pos, shadowRatio);
        #endif

    #if CZY_USE_CLOUDSVOLUMETRICPOINTLIGHTS
        pointLightColor = ComputeCloudPointLights(pos, viewDir);
    #endif
    }

    return density;
}

void ComputeVolumetricCloudLayer(float3 viewDir, float2 screenUV, float sceneDepth, float worldDepth, out float depth, out float4 output) {

    float noiseOffset = Jitter(screenUV);
    depth = DEPTH_DISTANCE;
    output = float4(0, 0, 0, 0);

    float distance = 0;
    float3 position = _WorldSpaceCameraPos;
    float farClip = DEPTH_DISTANCE;

    float halfHeight = CZY_Clouds_Volumetric_Height;
    float cloudTop = CZY_Clouds_Volumetric_PlacementHeight + halfHeight;
    float cloudBottom = CZY_Clouds_Volumetric_PlacementHeight - halfHeight;

    // Find where the ray enters the spherical shell (replaces the flat-plane
    // top/bottom intersection and its early-outs)
    float tEnter;
    if (!CloudShellEntry(viewDir, cloudBottom, cloudTop, tEnter)) {
        depth = DEPTH_DISTANCE;
        return;
    }

    float t = tEnter + 0.5;
    float3 offset = viewDir * t;

    position += offset;
    distance += t;
    float currentStepSize = CZY_Clouds_Volumetric_StepSize;

    float density = 0;
    float3 finalColor = 0;
    float accumulatedDepth = 0;

    [loop]
    for (int j = 0; j < CZY_Clouds_Volumetric_LODSteps; j++)
    {
        [loop]
        for (int i = 0; i < CZY_Clouds_Volumetric_Steps; i++)
        {
            if (distance > farClip || density >= 1)
                break;

            float sampleDistance = distance + noiseOffset * currentStepSize;
            float3 samplePosition = position + viewDir * noiseOffset * currentStepSize;
            if (sampleDistance > farClip || abs(CloudAltitude(samplePosition) - CZY_Clouds_Volumetric_PlacementHeight) > CZY_Clouds_Volumetric_Height)
                break;

            float lightRatio, highlightRatio, selfShadow;
            float3 pointLight;
            float sampleDensity = GetVolumetricDensity(samplePosition, viewDir, lightRatio, selfShadow, highlightRatio, pointLight);

            if (sampleDensity > 0) {
                float weight = sampleDensity * currentStepSize;
                density += weight;
                accumulatedDepth += sampleDistance * weight;

                float3 stepColor = lerp(CZY_Clouds_Volumetric_ShadeColor.rgb * CZY_Clouds_Volumetric_LitColor.rgb, CZY_Clouds_Volumetric_LitColor.rgb, saturate(1 - lightRatio));
                stepColor += CZY_Clouds_Volumetric_HighlightBrightness * CZY_Base_Lighting_SunColor * CZY_Clouds_Volumetric_LitColor * CZY_Base_Weather_SunFilter * highlightRatio * saturate(length(CZY_Base_Lighting_SunColor));
                stepColor *= lerp(0.5, 1, selfShadow);

                // Point lights are added after the sun shading so they are not
                // dimmed by the sun's self-shadowing, and are tinted by the cloud's lit color
                stepColor += pointLight * CZY_Clouds_Volumetric_LitColor.rgb;

                finalColor += stepColor * weight;
            }

            position += viewDir * currentStepSize;
            distance += currentStepSize;
        }

        if (distance > farClip || density >= 1 || abs(CloudAltitude(position) - CZY_Clouds_Volumetric_PlacementHeight) > CZY_Clouds_Volumetric_Height)
            break;

        currentStepSize *= CZY_Clouds_Volumetric_LODCoefficient;
    }

    depth = (density > 0.001) ? (accumulatedDepth / (density + 0.0000001)) : DEPTH_DISTANCE;

    finalColor = finalColor / (density + 0.0000001);
    density = saturate(density);

    output = float4(finalColor, density);
    output *= float4(CZY_Base_Weather_CloudFilter.xyz, 1);
}

void COZYVolumetricClouds_float(float2 screenUV, out float4 output, out float depth) {
    depth = 0;
    output = float4(0, 0, 0, 0);

    #if defined(CZY_USE_CLOUDSVOLUMETRIC)
    float rawDepth = SampleSceneDepth(screenUV);
    float sceneRawDepth = rawDepth;
    float depth01 = Linear01Depth(rawDepth, _ZBufferParams);
    #if !UNITY_REVERSED_Z
    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
    #endif
    float3 worldPos = ComputeWorldSpacePosition(screenUV, rawDepth, UNITY_MATRIX_I_VP);
    float worldDepth = distance(_WorldSpaceCameraPos, worldPos);


    float3 viewDir = normalize(worldPos.xyz - _WorldSpaceCameraPos.xyz);
    float radialToPlanarLinear = depth01 / (worldDepth + 0.00001);

    float4 fogColor = SAMPLE_TEXTURE2D_X(_FogTex, sampler_FogTex, screenUV);
    float4 skyColor = SAMPLE_TEXTURE2D_X(_SkyTex, sampler_SkyTex, screenUV);
    output = float4(skyColor.rgb, 0);

    if (depth01 < 0.99999 && CloudFootprintOccluded(screenUV, viewDir))
    {
        depth = 0;
        return;
    }

    // float4 altoVolumetricColor;
    // float altoVolumetricDepth;
    // ComputeAltoVolumetricCloudLayer(viewDir, screenUV, depth01, worldDepth, altoVolumetricDepth, altoVolumetricColor);
    // altoVolumetricColor = float4(lerp(altoVolumetricColor.rgb, fogColor.rgb, ComputeFogDensity(altoVolumetricDepth / 100) * CZY_Fog_Layers_CloudsFogAmount), altoVolumetricColor.a);

    // output.rgb = (altoVolumetricColor.rgb * altoVolumetricColor.a) + output.rgb * (1.0 - altoVolumetricColor.a);
    // output.a = altoVolumetricColor.a;

    float4 volumetricColor;
    float volumetricDepth;
    ComputeVolumetricCloudLayer(viewDir, screenUV, depth01, worldDepth, volumetricDepth, volumetricColor);
    // volumetricColor = float4(lerp(volumetricColor.rgb, fogColor.rgb, ComputeFogDensity(volumetricDepth)), volumetricColor.a);

    output.rgb = (volumetricColor.rgb * volumetricColor.a) + output.rgb * (1.0 - volumetricColor.a);
    float volumetricLinear01 = saturate(volumetricDepth * radialToPlanarLinear);
    depth = saturate(volumetricDepth / DEPTH_DISTANCE);
    output.a = volumetricColor.a + output.a * (1.0 - volumetricColor.a);

    // output = float4(AdjustHSV(output.rgb, CZY_Base_Weather_SaturationFilter, 0), output.a);

    if (_HistoryWeight > 0.0)
    {
        bool currentCloud = output.a > 0.001 && volumetricDepth < DEPTH_DISTANCE;
        float reprojectionDepth = volumetricDepth;
        if (!currentCloud)
        {
            float shellEntry, t0, t1;
            float cloudBottom = CZY_Clouds_Volumetric_PlacementHeight - CZY_Clouds_Volumetric_Height;
            float cloudTop = CZY_Clouds_Volumetric_PlacementHeight + CZY_Clouds_Volumetric_Height;
            if (CloudShellEntry(viewDir, cloudBottom, cloudTop, shellEntry) && shellEntry < DEPTH_DISTANCE)
            {
                reprojectionDepth = shellEntry + 0.5;
                if (CloudRaySphere(_WorldSpaceCameraPos.y, viewDir, CZY_Clouds_Volumetric_PlacementHeight, t0, t1))
                {
                    float midpointDistance = t0 > 0.0 ? t0 : t1;
                    if (midpointDistance >= shellEntry && midpointDistance < DEPTH_DISTANCE)
                        reprojectionDepth = midpointDistance;
                }
            }
        }

        float3 cloudWorldPosition = _WorldSpaceCameraPos.xyz + viewDir * reprojectionDepth;
        uint eyeIndex = 0;
        #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
        eyeIndex = unity_StereoEyeIndex;
        #endif

        float4 previousClipPosition = mul(_CozyPrevViewProjMatrix[eyeIndex], float4(cloudWorldPosition, 1.0));
        if (reprojectionDepth < DEPTH_DISTANCE && previousClipPosition.w > 0.0)
        {
            float2 historyUV = previousClipPosition.xy / previousClipPosition.w * 0.5 + 0.5;
            #if UNITY_UV_STARTS_AT_TOP
            historyUV.y = 1.0 - historyUV.y;
            #endif

            if (all(historyUV >= 0.0) && all(historyUV <= 1.0) &&
                CloudHistoryFootprintValid(historyUV) &&
                CloudSceneDepthHistoryValid(historyUV, sceneRawDepth, worldPos, eyeIndex))
            {
                float4 historyColor = SAMPLE_TEXTURE2D_X(_HistoryTex, sampler_HistoryTex, historyUV);
                // Linear depth filtering would mix cloud depths with the empty-sky sentinel.
                float historyDepth = SAMPLE_TEXTURE2D_X(_DepthHistoryTex, sampler_PointClamp, historyUV).r;
                bool historyCloud = historyColor.a > 0.001;
                if (historyCloud && historyDepth > 0.0 && historyDepth < 1.0)
                {
                    float3 previousCameraPosition = _CozyPrevViewPositions[eyeIndex].xyz;
                    float3 previousViewDir = normalize(cloudWorldPosition - previousCameraPosition);
                    float3 historyWorldPosition = previousCameraPosition + previousViewDir * (historyDepth * DEPTH_DISTANCE);
                    float historyCurrentDepth = dot(historyWorldPosition - _WorldSpaceCameraPos.xyz, viewDir) / DEPTH_DISTANCE;
                    float4 currentClipPosition = mul(UNITY_MATRIX_VP, float4(historyWorldPosition, 1.0));
                    if (historyCurrentDepth > 0.0 && historyCurrentDepth < 1.0 && currentClipPosition.w > 0.0)
                    {
                        float2 currentHistoryUV = currentClipPosition.xy / currentClipPosition.w * 0.5 + 0.5;
                        #if UNITY_UV_STARTS_AT_TOP
                        currentHistoryUV.y = 1.0 - currentHistoryUV.y;
                        #endif
                        float2 pixelOffset = (currentHistoryUV - screenUV) * _CozyCloudHistorySize.xy;
                        if (all(abs(pixelOffset) <= 1.5))
                        {
                            output = lerp(output, historyColor, _HistoryWeight);
                            depth = currentCloud ? lerp(depth, historyCurrentDepth, _HistoryWeight) : historyCurrentDepth;
                        }
                    }
                }
                else if (currentCloud)
                    output = lerp(output, historyColor, _HistoryWeight);
            }
        }
    }
    #endif
}
