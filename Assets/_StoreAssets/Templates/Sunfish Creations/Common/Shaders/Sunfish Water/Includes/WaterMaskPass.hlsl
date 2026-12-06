// Sunfish Water - water mask pass of SunfishWater.shader (which side of the water each pixel sees). Drawn only by the URP
// underwater effect while the camera is near the surface; Built-in works out the waterline in the underwater pass instead.
#ifndef SUNFISH_WATER_MASK_PASS_INCLUDED
#define SUNFISH_WATER_MASK_PASS_INCLUDED

#include "WaterInput.hlsl"
#include "WaterWaves.hlsl"
#include "WaterDepth.hlsl"

static const half MASK_TOP_SIDE = 1.0;
static const half MASK_UNDERSIDE = 0.5;
static const float MASK_DEPTH_BIAS = 0.01; // Metres; keeps water lying right on the ground from flickering.

struct MaskAttributes
{
    float4 positionOS : POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct MaskVaryings
{
    float4 positionCS : SV_POSITION;
    float4 screenPos  : TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
};

MaskVaryings WaterMaskVertex(MaskAttributes input)
{
    MaskVaryings output = (MaskVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    WaveResult waves = ApplyWaves(TransformObjectToWorld(input.positionOS.xyz));
    output.positionCS = TransformWorldToHClip(waves.positionWS);
    output.screenPos = ComputeScreenPos(output.positionCS);
    return output;
}

half4 WaterMaskFragment(MaskVaryings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    // Hidden behind opaque geometry: no water seen at this pixel.
    float2 screenUV = input.screenPos.xy / input.screenPos.w;
    clip(GetSceneEyeDepth(screenUV) + MASK_DEPTH_BIAS - input.screenPos.w);
    return isFrontFace ? MASK_TOP_SIDE : MASK_UNDERSIDE;
}

#endif // SUNFISH_WATER_MASK_PASS_INCLUDED
