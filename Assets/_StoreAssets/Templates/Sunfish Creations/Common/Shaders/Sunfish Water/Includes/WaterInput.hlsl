// Sunfish Water - material properties.
// Every material property lives in the UnityPerMaterial CBUFFER so the shader stays SRP Batcher compatible.
// When adding a feature, add its properties here and in the Properties block of SunfishWater.shader.
// UnderwaterInput.hlsl declares the subset the underwater pass needs as globals: keep names in sync.
#ifndef SUNFISH_WATER_INPUT_INCLUDED
#define SUNFISH_WATER_INPUT_INCLUDED

#include "WaterCommon.hlsl"

// ---------------------------------------------------------------------------------------------
// Material properties
// ---------------------------------------------------------------------------------------------
TEXTURE2D(_FoamTexture);
SAMPLER(sampler_FoamTexture);
TEXTURE2D(_NormalMap);
SAMPLER(sampler_NormalMap);
TEXTURE2D(_SurfacePatternTexture);
SAMPLER(sampler_SurfacePatternTexture);

CBUFFER_START(UnityPerMaterial)
    // Depth color
    half4  _ShoreColor;
    half4  _ShallowColor;
    half4  _DeepColor;
    float  _ShallowDistance;
    float  _DepthDistance;
    float  _EdgeFadeDistance;

    // Horizon
    half4  _HorizonColor;
    float  _HorizonStartDistance;
    float  _HorizonEndDistance;

    // Refraction
    float  _RefractionStrength;

    // Caustics
    half4  _CausticsColor;
    float  _CausticsTileSize;
    float  _CausticsSpeed;
    float  _CausticsSharpness;
    float  _CausticsMaxDepth;

    // Shore foam
    half4  _FoamColor;
    float  _FoamDistance;
    float  _FoamSoftness;
    float  _FoamBreakup;
    float  _FoamNoiseScale;
    float4 _FoamScrollSpeed;
    float4 _FoamTexture_ST;
    float  _FoamBandCount;
    float  _FoamBandSpeed;
    float  _FoamBandDistance;
    float  _FoamBandStrength;

    // Crest foam and scatter
    float  _CrestFoamStrength;
    float  _CrestFoamThreshold;
    float  _CrestFoamSoftness;
    half4  _ScatterColor;
    float  _ScatterStrength;

    // Normal map
    float  _NormalStrength;
    float  _NormalTileSizeA;
    float4 _NormalScrollA;
    float  _NormalTileSizeB;
    float4 _NormalScrollB;
    float  _NormalFadeStart;
    float  _NormalFadeEnd;

    // Surface pattern
    half4  _SurfacePatternColor;
    float  _SurfacePatternCutoff;
    float  _SurfacePatternSoftness;
    float  _SurfacePatternTileSizeA;
    float4 _SurfacePatternScrollA;
    float  _SurfacePatternTileSizeB;
    float4 _SurfacePatternScrollB;

    // Fresnel
    half4  _ReflectionColor;
    float  _FresnelPower;
    float  _FresnelStrength;
    float  _EnvironmentReflection;
    float  _ReflectionRoughness;

    // Lighting
    half4  _SpecularColor;
    float  _Glossiness;
    float  _ShadowStrength;
    half4  _GlintColor;
    float  _GlintTileSize;
    float  _GlintThreshold;

    // Ripples
    float  _RippleNormalStrength;
    float  _RippleFoamStrength;
    float  _RippleWavelength;

    // Waves
    float  _WaveSteepness;
    float  _Wave1Amplitude;
    float  _Wave1Wavelength;
    float  _Wave1Speed;
    float  _Wave1Direction;
    float  _Wave2Amplitude;
    float  _Wave2Wavelength;
    float  _Wave2Speed;
    float  _Wave2Direction;
    float  _Wave3Amplitude;
    float  _Wave3Wavelength;
    float  _Wave3Speed;
    float  _Wave3Direction;
CBUFFER_END

#endif // SUNFISH_WATER_INPUT_INCLUDED
