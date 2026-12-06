// Sunfish Water - inputs of the full-screen underwater pass (SunfishUnderwater.shader).
// The pass reuses WaterWaves.hlsl and WaterCaustics.hlsl, which read the water material properties by name.
// Here those names are remapped to prefixed globals that SunfishUnderwaterFeature.cs copies from the water material
// under the camera every frame, so the underwater waterline and colors always match the rendered surface.
// Defining SUNFISH_WATER_INPUT_INCLUDED keeps WaterInput.hlsl (the per-material CBUFFER) out of this pass.
#ifndef SUNFISH_UNDERWATER_INPUT_INCLUDED
#define SUNFISH_UNDERWATER_INPUT_INCLUDED

#define SUNFISH_WATER_INPUT_INCLUDED
#include "WaterCommon.hlsl"

// Water material properties used by the pass. Keep in sync with SunfishUnderwaterFeature.CopiedFloatProperties/CopiedColorProperties.
#define _ShallowColor     _SunfishUnderwater_ShallowColor
#define _DeepColor        _SunfishUnderwater_DeepColor
#define _DepthDistance    _SunfishUnderwater_DepthDistance
#define _CausticsColor    _SunfishUnderwater_CausticsColor
#define _CausticsTileSize _SunfishUnderwater_CausticsTileSize
#define _CausticsSpeed    _SunfishUnderwater_CausticsSpeed
#define _CausticsSharpness _SunfishUnderwater_CausticsSharpness
#define _CausticsMaxDepth _SunfishUnderwater_CausticsMaxDepth
#define _WaveSteepness    _SunfishUnderwater_WaveSteepness
#define _Wave1Amplitude   _SunfishUnderwater_Wave1Amplitude
#define _Wave1Wavelength  _SunfishUnderwater_Wave1Wavelength
#define _Wave1Speed       _SunfishUnderwater_Wave1Speed
#define _Wave1Direction   _SunfishUnderwater_Wave1Direction
#define _Wave2Amplitude   _SunfishUnderwater_Wave2Amplitude
#define _Wave2Wavelength  _SunfishUnderwater_Wave2Wavelength
#define _Wave2Speed       _SunfishUnderwater_Wave2Speed
#define _Wave2Direction   _SunfishUnderwater_Wave2Direction
#define _Wave3Amplitude   _SunfishUnderwater_Wave3Amplitude
#define _Wave3Wavelength  _SunfishUnderwater_Wave3Wavelength
#define _Wave3Speed       _SunfishUnderwater_Wave3Speed
#define _Wave3Direction   _SunfishUnderwater_Wave3Direction

half4 _ShallowColor;
half4 _DeepColor;
float _DepthDistance;
half4 _CausticsColor;
float _CausticsTileSize;
float _CausticsSpeed;
float _CausticsSharpness;
float _CausticsMaxDepth;
float _WaveSteepness;
float _Wave1Amplitude;
float _Wave1Wavelength;
float _Wave1Speed;
float _Wave1Direction;
float _Wave2Amplitude;
float _Wave2Wavelength;
float _Wave2Speed;
float _Wave2Direction;
float _Wave3Amplitude;
float _Wave3Wavelength;
float _Wave3Speed;
float _Wave3Direction;

// Values computed by SunfishUnderwaterFeature.cs.
float  _SunfishUnderwater_SurfaceHeight;     // World height of the undisplaced water surface (the water transform Y).
float  _SunfishUnderwater_VisibilityDistance; // Metres of water after which the scene is almost fully fogged.
float  _SunfishUnderwater_DistortionStrength; // 0-1 screen wobble amount.
float  _SunfishUnderwater_CausticsEnabled;    // 1 = shimmer caustics on underwater geometry.
half4  _SunfishUnderwater_FogColorOverride;   // Alpha 1 = use this color instead of the water material colors.

#endif // SUNFISH_UNDERWATER_INPUT_INCLUDED
