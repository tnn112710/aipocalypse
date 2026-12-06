// Sunfish Water - constants and noise helpers shared by every Sunfish water shader.
// Holds no material properties, so shaders with their own property layout (the underwater pass) can include it too.
#ifndef SUNFISH_WATER_COMMON_INCLUDED
#define SUNFISH_WATER_COMMON_INCLUDED

#include "WaterPlatform.hlsl"

// ---------------------------------------------------------------------------------------------
// Constants
// ---------------------------------------------------------------------------------------------
static const float WATER_EPSILON = 1e-4;          // Guards divisions by user-tweakable distances.
static const float DEGREES_TO_RADIANS = PI / 180.0;
static const float MIN_WAVELENGTH = 0.01;         // Avoids infinite wave numbers.
static const float DIFFUSE_WRAP = 0.5;            // Wrapped Lambert so the water never goes fully black.
static const float GLOSS_TO_SPECULAR_POWER = 256.0;

// ---------------------------------------------------------------------------------------------
// Shared helpers
// ---------------------------------------------------------------------------------------------

// World-space UV for a texture layer that covers tileSize metres per repeat and scrolls at scrollSpeed (m/s, world XZ).
float2 GetScrollingWorldUV(float2 positionXZ, float tileSize, float2 scrollSpeed)
{
    return (positionXZ + scrollSpeed * _Time.y) / max(tileSize, WATER_EPSILON);
}

float Hash21(float2 cell)
{
    cell = frac(cell * float2(123.34, 456.21));
    cell += dot(cell, cell + 45.32);
    return frac(cell.x * cell.y);
}

float2 Hash22(float2 cell)
{
    float firstHash = Hash21(cell);
    return float2(firstHash, Hash21(cell + firstHash));
}

// Smooth value noise in the 0-1 range.
float ValueNoise(float2 position)
{
    float2 cell = floor(position);
    float2 fraction = frac(position);
    float2 blend = fraction * fraction * (3.0 - 2.0 * fraction);

    float bottom = lerp(Hash21(cell), Hash21(cell + float2(1, 0)), blend.x);
    float top = lerp(Hash21(cell + float2(0, 1)), Hash21(cell + float2(1, 1)), blend.x);
    return lerp(bottom, top, blend.y);
}

#endif // SUNFISH_WATER_COMMON_INCLUDED
