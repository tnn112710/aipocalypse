// Sunfish Water - scrolling surface pattern (caustic-like blotches or surface foam) over the whole water.
// Two layers of the same grayscale texture (red channel) scroll in different directions and are averaged,
// so the pattern keeps changing shape instead of just sliding. The default black texture disables the effect.
#ifndef SUNFISH_WATER_SURFACE_PATTERN_INCLUDED
#define SUNFISH_WATER_SURFACE_PATTERN_INCLUDED

#include "WaterInput.hlsl"

static const float SURFACE_PATTERN_LAYER_WEIGHT = 0.5;

float SampleSurfacePatternLayer(float2 positionXZ, float tileSize, float2 scrollSpeed)
{
    float2 uv = GetScrollingWorldUV(positionXZ, tileSize, scrollSpeed);
    return SAMPLE_TEXTURE2D(_SurfacePatternTexture, sampler_SurfacePatternTexture, uv).r;
}

// Pattern amount (0-1) at a world position: both layers averaged, then shaped by the cutoff and softness.
float GetSurfacePattern(float2 positionXZ)
{
    float layerA = SampleSurfacePatternLayer(positionXZ, _SurfacePatternTileSizeA, _SurfacePatternScrollA.xy);
    float layerB = SampleSurfacePatternLayer(positionXZ, _SurfacePatternTileSizeB, _SurfacePatternScrollB.xy);
    float combined = lerp(layerA, layerB, SURFACE_PATTERN_LAYER_WEIGHT);

    float halfSoftness = max(_SurfacePatternSoftness, WATER_EPSILON) * 0.5;
    float pattern = smoothstep(_SurfacePatternCutoff - halfSoftness, _SurfacePatternCutoff + halfSoftness, combined);
    return pattern * _SurfacePatternColor.a;
}

// Tints the water toward the pattern color where the pattern is present.
half4 ApplySurfacePattern(half4 waterColor, float2 positionXZ)
{
    float pattern = GetSurfacePattern(positionXZ);
    waterColor.rgb = lerp(waterColor.rgb, _SurfacePatternColor.rgb, pattern);
    return waterColor;
}

#endif // SUNFISH_WATER_SURFACE_PATTERN_INCLUDED
