// Sunfish Water - Fresnel reflection tint, environment reflection, horizon color and main-light shading
// (wrapped diffuse, received shadows, specular highlight, sun glints and light scattering through wave crests).
// Later features (planar reflections) belong here.
#ifndef SUNFISH_WATER_LIGHTING_INCLUDED
#define SUNFISH_WATER_LIGHTING_INCLUDED

#include "WaterInput.hlsl"

static const half REFLECTION_OCCLUSION = 1.0;
static const float GLINT_SPECULAR_POWER = 96.0;     // Width of the sun-reflection path the glints sparkle in.
static const float GLINT_EDGE_SOFTNESS = 0.04;      // Softness of each glint, in noise units above the threshold.
static const float GLINT_SECOND_LAYER_SCALE = 1.73;
static const float GLINT_SCROLL_SPEED = 0.35;       // Metres per second the sparkle layers drift, in opposite directions.
static const float SCATTER_VIEW_POWER = 4.0;        // How tightly scattering concentrates when looking toward the sun.

// Fresnel factor (0-1): 0 when looking straight down at the water, rising toward grazing angles.
float GetFresnel(float3 normalWS, float3 viewDirectionWS)
{
    float facing = saturate(dot(normalWS, viewDirectionWS));
    return saturate(pow(1.0 - facing, _FresnelPower) * _FresnelStrength);
}

// Blends the water color toward the flat reflection/horizon color, and makes it more opaque, at grazing angles.
half4 ApplyFresnel(half4 waterColor, float fresnel)
{
    half4 result;
    result.rgb = lerp(waterColor.rgb, _ReflectionColor.rgb, fresnel);
    result.a = lerp(waterColor.a, _ReflectionColor.a, fresnel);
    return result;
}

// Blends far water toward the horizon color so it melts into the sky and fog. Alpha of the color = blend strength.
half3 ApplyHorizonColor(half3 waterColor, float3 positionWS)
{
    float cameraDistance = distance(positionWS, GetCameraPositionWS());
    float horizonRange = max(_HorizonEndDistance - _HorizonStartDistance, WATER_EPSILON);
    float horizonBlend = smoothstep(0.0, 1.0, saturate((cameraDistance - _HorizonStartDistance) / horizonRange));
    return lerp(waterColor, _HorizonColor.rgb, horizonBlend * _HorizonColor.a);
}

// Main light with its shadow attenuation at a world position.
Light GetWaterMainLight(float3 positionWS)
{
    return GetMainLight(TransformWorldToShadowCoord(positionWS));
}

// Sparkle mask (0-1): two drifting layers of high-frequency noise, kept only where both peak above the threshold.
float GetGlintMask(float2 positionXZ)
{
    float2 drift = float2(GLINT_SCROLL_SPEED, -GLINT_SCROLL_SPEED) * _Time.y;
    float2 glintPosition = positionXZ / max(_GlintTileSize, WATER_EPSILON);
    float noise = ValueNoise(glintPosition + drift) * ValueNoise(glintPosition * GLINT_SECOND_LAYER_SCALE - drift);
    return smoothstep(_GlintThreshold, _GlintThreshold + GLINT_EDGE_SOFTNESS, noise);
}

// Received main-light shadow (1 = fully lit), softened by Shadow Strength.
float GetWaterShadow(Light mainLight)
{
    return lerp(1.0, mainLight.shadowAttenuation, _ShadowStrength);
}

// Wrapped diffuse from the main light plus spherical-harmonics ambient. normalWS: smooth wave normal.
half3 ShadeWaterDiffuse(half3 albedo, float3 normalWS, float3 positionWS)
{
    Light mainLight = GetWaterMainLight(positionWS);
    float wrappedDiffuse = saturate((dot(normalWS, mainLight.direction) + DIFFUSE_WRAP) / (1.0 + DIFFUSE_WRAP));
    half3 ambient = SampleSH(normalWS);
    return albedo * (mainLight.color * wrappedDiffuse * GetWaterShadow(mainLight) + ambient);
}

// Blinn-Phong highlight plus HDR sun glints, both removed where the surface is in shadow.
// normalWS: wave normal with the detail normal map applied.
// glintFade: 1 near the camera, 0 far away, so the sparkles don't turn into noise at the horizon.
half3 GetWaterSpecular(float3 normalWS, float3 viewDirectionWS, float3 positionWS, float glintFade)
{
    Light mainLight = GetWaterMainLight(positionWS);
    float3 halfVector = SafeNormalize(mainLight.direction + viewDirectionWS);
    float specularFacing = saturate(dot(normalWS, halfVector));
    float specularPower = exp2(_Glossiness * log2(GLOSS_TO_SPECULAR_POWER));
    half3 highlight = _SpecularColor.rgb * pow(specularFacing, specularPower);

    float glint = GetGlintMask(positionWS.xz) * pow(specularFacing, GLINT_SPECULAR_POWER) * glintFade;
    half3 glints = _GlintColor.rgb * _GlintColor.a * glint;

    return (highlight + glints) * mainLight.color * GetWaterShadow(mainLight);
}

// Sunlight shining through the thin top of the waves, seen when looking toward the sun.
// normalizedWaveHeight: -1 (trough) to 1 (crest).
half3 GetCrestScatter(float3 viewDirectionWS, float3 positionWS, float normalizedWaveHeight)
{
    Light mainLight = GetWaterMainLight(positionWS);
    float towardSun = pow(saturate(dot(-viewDirectionWS, mainLight.direction)), SCATTER_VIEW_POWER);
    float crest = saturate(normalizedWaveHeight);
    return _ScatterColor.rgb * mainLight.color * mainLight.shadowAttenuation * towardSun * crest * _ScatterStrength;
}

// Blends the lit color toward the sky / reflection probes at grazing angles, scaled by Environment Reflection.
// reflectionMask: where reflections are allowed (1 = water, 0 = foam).
half3 ApplyEnvironmentReflection(half3 litColor, float3 normalWS, float3 viewDirectionWS, float3 positionWS,
                                 float2 screenUV, float fresnel, float reflectionMask)
{
    float3 reflectVectorWS = reflect(-viewDirectionWS, normalWS);
    half3 environment = GlossyEnvironmentReflection(reflectVectorWS, positionWS, _ReflectionRoughness,
                                                    REFLECTION_OCCLUSION, screenUV);
    return lerp(litColor, environment, fresnel * _EnvironmentReflection * reflectionMask);
}

#endif // SUNFISH_WATER_LIGHTING_INCLUDED
