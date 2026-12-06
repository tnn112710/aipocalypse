// Sunfish Water - screen-space refraction of the scene behind the water (keyword _WATER_REFRACTION).
// Requires the camera Opaque Texture ("Opaque Texture" on the URP asset; a GrabPass in Built-in). The scene color is blended with the depth color
// inside the shader, so the shallows show a distorted, tinted lakebed and deep water stays opaque.
#ifndef SUNFISH_WATER_REFRACTION_INCLUDED
#define SUNFISH_WATER_REFRACTION_INCLUDED

#include "WaterInput.hlsl"
#include "WaterDepth.hlsl"

static const float REFRACTION_FULL_STRENGTH_DEPTH = 1.0; // Metres of water behind the surface before distortion reaches full strength.

// Screen UV to sample the scene behind the water, offset by the surface normal.
// Falls back to the undistorted UV when the offset lands on something in front of the water (no smearing of the shore).
float2 GetRefractedScreenUV(float2 screenUV, float surfaceEyeDepth, float3 normalWS)
{
    float depthDifference = GetWaterDepthDifference(screenUV, surfaceEyeDepth);
    float distortionFade = saturate(depthDifference / REFRACTION_FULL_STRENGTH_DEPTH);
    float2 refractedUV = screenUV + normalWS.xz * _RefractionStrength * distortionFade;

    float refractedSceneDepth = GetSceneEyeDepth(refractedUV);
    return refractedSceneDepth < surfaceEyeDepth ? screenUV : refractedUV;
}

// Color of the opaque scene seen through the water at the given screen UV.
half3 GetRefractedSceneColor(float2 refractedUV)
{
    return SampleSceneColor(refractedUV);
}

#endif // SUNFISH_WATER_REFRACTION_INCLUDED
