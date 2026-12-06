// Sunfish Water - scene depth sampling, depth color, soft shoreline edge, shoreline foam and wave crest foam.
// Requires the camera depth texture ("Depth Texture" on the URP asset; turned on automatically in Built-in).
// Without it the water reads as infinitely deep: full deep color and no foam.
#ifndef SUNFISH_WATER_DEPTH_INCLUDED
#define SUNFISH_WATER_DEPTH_INCLUDED

#include "WaterInput.hlsl"

static const float FOAM_NOISE_OCTAVE_SCALE = 2.0;
static const float FOAM_NOISE_OCTAVE_WEIGHT = 0.5;
static const float FOAM_NOISE_MIDPOINT = 0.5;       // Centres the 0-1 foam noise so it pushes crest heights both up and down.
static const float FOAM_BAND_EDGE_SOFTNESS = 0.15;  // Width of each band's soft edge, in band phase units.
static const float FOAM_BAND_NOISE_WARP = 0.35;     // How much the noise bends the bands, in band phase units.
static const float FOAM_BAND_WIDTH_AT_SHORE = 0.6;  // Band thickness next to the shore (fraction of the band spacing).
static const float FOAM_BAND_WIDTH_AT_END = 0.1;    // Band thickness at the band distance.

// Eye depth (metres along the view axis) of the opaque scene at a screen position.
float GetSceneEyeDepth(float2 screenUV)
{
    return LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
}

// Distance in eye space between the water surface and the opaque scene behind it.
// screenUV: normalized screen position. surfaceEyeDepth: eye depth of the water fragment (clip-space w).
float GetWaterDepthDifference(float2 screenUV, float surfaceEyeDepth)
{
    return max(GetSceneEyeDepth(screenUV) - surfaceEyeDepth, 0.0);
}

// World position of the opaque scene (lakebed, shore, submerged objects) seen at a screen position.
float3 GetSceneWorldPosition(float2 screenUV)
{
    return SunfishDepthToWorldPosition(screenUV, SampleSceneDepth(screenUV));
}

// Vertical water depth in metres between the surface and the scene below it. Stable at grazing angles,
// so shore color, foam bands and caustics keep the same width whatever the camera angle.
float GetVerticalWaterDepth(float3 surfacePositionWS, float3 scenePositionWS)
{
    return max(surfacePositionWS.y - scenePositionWS.y, 0.0);
}

// Three-step depth ramp (shore -> shallow -> deep), including alpha, which acts as the water opacity at that depth.
half4 GetDepthColor(float verticalDepth)
{
    float shallowBlend = saturate(verticalDepth / max(_ShallowDistance, WATER_EPSILON));
    float deepRange = max(_DepthDistance - _ShallowDistance, WATER_EPSILON);
    float deepBlend = saturate((verticalDepth - _ShallowDistance) / deepRange);
    half4 shoreToShallow = lerp(_ShoreColor, _ShallowColor, shallowBlend);
    return lerp(shoreToShallow, _DeepColor, deepBlend);
}

// 0 where the water touches the shore, 1 once it is deeper than the edge fade distance. Removes the hard intersection line.
float GetEdgeFade(float verticalDepth)
{
    return saturate(verticalDepth / max(_EdgeFadeDistance, WATER_EPSILON));
}

// Foam breakup pattern: two octaves of procedural noise multiplied by the optional foam texture (white = no effect).
float GetFoamNoise(float2 positionXZ)
{
    float2 scrolledPosition = positionXZ + _FoamScrollSpeed.xy * _Time.y;
    float2 noisePosition = scrolledPosition * _FoamNoiseScale;

    float noise = ValueNoise(noisePosition);
    noise = lerp(noise, ValueNoise(noisePosition * FOAM_NOISE_OCTAVE_SCALE), FOAM_NOISE_OCTAVE_WEIGHT);

    float2 textureUV = TRANSFORM_TEX(scrolledPosition, _FoamTexture);
    float textureMask = SAMPLE_TEXTURE2D(_FoamTexture, sampler_FoamTexture, textureUV).r;
    return noise * textureMask;
}

// Intersection foam hugging the shoreline and any object that pierces the water, broken up by noise.
float GetIntersectionFoam(float verticalDepth, float foamNoise)
{
    float shoreEdge = 1.0 - saturate(verticalDepth / max(_FoamDistance, WATER_EPSILON));
    float cutoff = foamNoise * _FoamBreakup;
    return smoothstep(cutoff, cutoff + max(_FoamSoftness, WATER_EPSILON), shoreEdge);
}

// Soft foam lines that roll in toward the shore, thinning out and fading with distance from it.
float GetShoreFoamBands(float verticalDepth, float foamNoise)
{
    float shoreDistance = saturate(verticalDepth / max(_FoamBandDistance, WATER_EPSILON));
    float bandPhase = shoreDistance * _FoamBandCount + _Time.y * _FoamBandSpeed + foamNoise * FOAM_BAND_NOISE_WARP;
    float bandWave = abs(frac(bandPhase) * 2.0 - 1.0);

    // Bands get thinner the farther they are from the shore, then vanish at the band distance.
    float bandWidth = lerp(FOAM_BAND_WIDTH_AT_SHORE, FOAM_BAND_WIDTH_AT_END, shoreDistance) * foamNoise;
    float band = smoothstep(1.0 - bandWidth - FOAM_BAND_EDGE_SOFTNESS, 1.0 - bandWidth, bandWave);
    return band * (1.0 - shoreDistance) * _FoamBandStrength;
}

// Total shoreline foam amount (0-1): intersection foam plus the rolling bands, scaled by the foam color alpha.
float GetShoreFoam(float verticalDepth, float2 positionXZ)
{
    float foamNoise = GetFoamNoise(positionXZ);
    float foam = max(GetIntersectionFoam(verticalDepth, foamNoise), GetShoreFoamBands(verticalDepth, foamNoise));
    return saturate(foam) * _FoamColor.a;
}

// Foam caps on the highest wave crests (0-1), broken up by the same noise as the shore foam.
// normalizedWaveHeight: -1 (trough) to 1 (crest).
float GetCrestFoam(float normalizedWaveHeight, float2 positionXZ)
{
    float noisyHeight = normalizedWaveHeight + (GetFoamNoise(positionXZ) - FOAM_NOISE_MIDPOINT) * _FoamBreakup;
    float crest = smoothstep(_CrestFoamThreshold, _CrestFoamThreshold + max(_CrestFoamSoftness, WATER_EPSILON), noisyHeight);
    return crest * _CrestFoamStrength * _FoamColor.a;
}

#endif // SUNFISH_WATER_DEPTH_INCLUDED
