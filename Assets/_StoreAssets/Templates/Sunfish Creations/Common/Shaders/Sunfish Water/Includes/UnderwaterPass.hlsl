// Sunfish Water - shading of the full-screen underwater pass (SunfishUnderwater.shader), shared by its URP and
// Built-in SubShaders. The including pass defines, before including this file:
//   half3 SampleUnderwaterSource(float2 uv) - camera color before the effect.
//   half  LoadUnderwaterMask(float2 uv)     - SunfishWaterMask value: 1 = top side, 0.5 = underside, 0 = no water.
#ifndef SUNFISH_UNDERWATER_PASS_INCLUDED
#define SUNFISH_UNDERWATER_PASS_INCLUDED

#include "UnderwaterInput.hlsl"
#include "WaterWaves.hlsl"
#include "WaterCaustics.hlsl"

static const int   WATERLINE_SOLVE_ITERATIONS = 2;    // Same idea as SunfishWaterSurface.TrySample: undo the sideways Gerstner shift.
static const half  MASK_TOP_SIDE_THRESHOLD = 0.75;    // Water mask: 1 = top side, 0.5 = underside, 0 = no water.
static const half  MASK_UNDERSIDE_THRESHOLD = 0.25;
static const float FOG_DENSITY_AT_VISIBILITY = 2.0;   // Squared fog: ~86% fogged at the visibility distance, near objects stay clear.
static const float FOG_MAX_AMOUNT = 0.92;             // Far geometry keeps a faint silhouette instead of vanishing.
static const float FOG_SHALLOW_TO_DEEP_BASE = 0.45;   // Fog color starts this far from the shallow toward the deep color.
static const float FOG_LOOK_DOWN_DARKEN = 0.7;        // Fog brightness looking straight down...
static const float FOG_LOOK_UP_BRIGHTEN = 1.25;       // ...and straight up toward the light.
static const float FOG_MIN_LIGHT = 0.25;              // Fog never goes darker than this with a dim main light.
static const float FOG_DEPTH_DARKEN_RATE = 0.08;      // Per metre below the surface.
static const float ABSORPTION_TINT_STRENGTH = 0.45;   // How much the shallow color tints nearby underwater objects.
static const float CAUSTICS_UNDERWATER_STRENGTH = 0.8;
static const float DISTORTION_MAX_UV = 0.006;         // Screen wobble at Distortion Strength 1.
static const float DISTORTION_FREQUENCY = 18.0;
static const float DISTORTION_SECOND_AXIS_SCALE = 0.8;
static const float DISTORTION_SECOND_AXIS_SPEED = 1.3;
static const float DISTORTION_SPEED = 1.6;
static const float SKY_DEPTH_EPSILON = 1e-6;

// Height of the displaced water surface right above or below a world XZ position.
float GetWaterHeightAt(float2 positionXZ)
{
    float2 sourceXZ = positionXZ;
    [unroll]
    for (int i = 0; i < WATERLINE_SOLVE_ITERATIONS; i++)
    {
        WaveResult solve = ApplyWaves(float3(sourceXZ.x, _SunfishUnderwater_SurfaceHeight, sourceXZ.y));
        sourceXZ = positionXZ - (solve.positionWS.xz - sourceXZ);
    }

    return ApplyWaves(float3(sourceXZ.x, _SunfishUnderwater_SurfaceHeight, sourceXZ.y)).positionWS.y;
}

// World position of the opaque scene at a screen UV, plus whether that pixel shows the sky.
float3 GetScenePosition(float2 uv, out bool isSky)
{
    float rawDepth = SampleSceneDepth(uv);
    #if UNITY_REVERSED_Z
        isSky = rawDepth <= SKY_DEPTH_EPSILON;
    #else
        isSky = rawDepth >= 1.0 - SKY_DEPTH_EPSILON;
    #endif
    return SunfishDepthToWorldPosition(uv, rawDepth);
}

// Stylized underwater fog color: the water's own shallow/deep colors, darker with depth, brighter looking up.
half3 GetFogColor(float cameraDepthBelowSurface, float viewDirectionY)
{
    float depthBlend = saturate(cameraDepthBelowSurface / max(_DepthDistance, WATER_EPSILON));
    half3 baseColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, lerp(FOG_SHALLOW_TO_DEEP_BASE, 1.0, depthBlend));
    baseColor = lerp(baseColor, _SunfishUnderwater_FogColorOverride.rgb, _SunfishUnderwater_FogColorOverride.a);

    float lookBrightness = lerp(FOG_LOOK_DOWN_DARKEN, FOG_LOOK_UP_BRIGHTEN, viewDirectionY * 0.5 + 0.5);
    float lightAmount = lerp(FOG_MIN_LIGHT, 1.0, saturate(Luminance(SunfishMainLightColor())));
    float depthDarken = exp(-cameraDepthBelowSurface * FOG_DEPTH_DARKEN_RATE);
    return baseColor * lookBrightness * lightAmount * depthDarken;
}

// Tint that water absorption gives nearby objects: the shallow color normalized to full brightness.
half3 GetAbsorptionTint()
{
    half3 shallow = _ShallowColor.rgb;
    half brightest = max(max(shallow.r, shallow.g), max(shallow.b, WATER_EPSILON));
    return lerp(half3(1, 1, 1), shallow / brightest, ABSORPTION_TINT_STRENGTH);
}

half4 ShadeUnderwater(float2 uv)
{
    half3 sourceColor = SampleUnderwaterSource(uv);

    float3 cameraWS = GetCameraPositionWS();
    // Measured against the wavy surface right above the camera: near the surface the camera often sits
    // above the undisplaced height but inside a wave, which would otherwise read as zero depth.
    float surfaceAboveCamera = GetWaterHeightAt(cameraWS.xz);
    float cameraDepthBelowSurface = max(surfaceAboveCamera - cameraWS.y, 0.0);

    // Waterline: looking at the underside means underwater. Seeing no water at all while the scene behind is
    // below the surface means the near plane clipped the surface away, so the lens is underwater too.
    half waterSide = LoadUnderwaterMask(uv);
    bool seesTopSide = waterSide > MASK_TOP_SIDE_THRESHOLD;
    bool seesUnderside = !seesTopSide && waterSide > MASK_UNDERSIDE_THRESHOLD;
    bool pixelIsSky;
    float3 pixelSceneWS = GetScenePosition(uv, pixelIsSky);
    bool sceneIsUnderwater = !pixelIsSky && pixelSceneWS.y < GetWaterHeightAt(pixelSceneWS.xz);
    if (!seesUnderside && (seesTopSide || !sceneIsUnderwater))
    {
        return half4(sourceColor, 1.0);
    }

    // Wobble
    float wobbleTime = _Time.y * DISTORTION_SPEED;
    float2 wobble = float2(sin(uv.y * DISTORTION_FREQUENCY + wobbleTime),
                           cos(uv.x * DISTORTION_FREQUENCY * DISTORTION_SECOND_AXIS_SCALE
                               + wobbleTime * DISTORTION_SECOND_AXIS_SPEED));
    float2 sceneUV = uv + wobble * DISTORTION_MAX_UV * _SunfishUnderwater_DistortionStrength;
    half3 sceneColor = SampleUnderwaterSource(sceneUV);

    // How far the view ray travels through water: up to the scene, or, when the scene is above the water
    // (sky, shore), only up to the surface it leaves through. Underwater geometry is fogged over its full distance.
    bool isSky;
    float3 sceneWS = GetScenePosition(sceneUV, isSky);
    float3 rayVector = sceneWS - cameraWS;
    float sceneDistance = length(rayVector);
    float3 rayDirection = rayVector / max(sceneDistance, WATER_EPSILON);
    float waterDistance = sceneDistance;
    bool rayLeavesWater = isSky || sceneWS.y > surfaceAboveCamera;
    if (rayLeavesWater && rayDirection.y > WATER_EPSILON)
    {
        waterDistance = min(waterDistance, cameraDepthBelowSurface / rayDirection.y);
    }

    // Light shimmer on underwater geometry
    if (_SunfishUnderwater_CausticsEnabled > 0.5 && !isSky && sceneWS.y < _SunfishUnderwater_SurfaceHeight)
    {
        float sceneDepthBelowSurface = _SunfishUnderwater_SurfaceHeight - sceneWS.y;
        sceneColor += GetCaustics(sceneWS, sceneDepthBelowSurface) * CAUSTICS_UNDERWATER_STRENGTH;
    }

    // Absorption tint and distance fog
    half3 fogColor = GetFogColor(cameraDepthBelowSurface, rayDirection.y);
    float relativeDistance = waterDistance / max(_SunfishUnderwater_VisibilityDistance, WATER_EPSILON);
    float fogAmount = (1.0 - exp(-relativeDistance * relativeDistance * FOG_DENSITY_AT_VISIBILITY)) * FOG_MAX_AMOUNT;
    half3 underwaterColor = lerp(sceneColor * GetAbsorptionTint(), fogColor, fogAmount);

    return half4(underwaterColor, 1.0);
}

#endif // SUNFISH_UNDERWATER_PASS_INCLUDED
