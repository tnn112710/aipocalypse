// Sunfish Water - the visible water surface pass, shared by the URP and Built-in SubShaders of SunfishWater.shader.
// The including pass declares the pragmas (and SUNFISH_BUILTIN for Built-in) before including this file.
#ifndef SUNFISH_WATER_FORWARD_PASS_INCLUDED
#define SUNFISH_WATER_FORWARD_PASS_INCLUDED

#include "WaterInput.hlsl"
#include "WaterWaves.hlsl"
#include "WaterNormals.hlsl"
#include "WaterDepth.hlsl"
#include "WaterRefraction.hlsl"
#include "WaterCaustics.hlsl"
#include "WaterSurfacePattern.hlsl"
#include "WaterRipples.hlsl"
#include "WaterLighting.hlsl"
#include "WaterUnderside.hlsl"

// Lowest water opacity used when compensating additive light for hardware alpha blending.
static const float MIN_BLEND_ALPHA = 0.05;

struct Attributes
{
    float4 positionOS : POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS   : TEXCOORD1;
    float3 tangentWS  : TEXCOORD2;
    float4 screenPos  : TEXCOORD3;
    float  fogFactor  : TEXCOORD4;
    float  waveHeight : TEXCOORD5;
    UNITY_VERTEX_OUTPUT_STEREO
};

// ---------------------------------------------------------------------------------
// Vertex: wave displacement
// ---------------------------------------------------------------------------------
Varyings WaterVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    WaveResult waves = ApplyWaves(positionWS);

    output.positionWS = waves.positionWS;
    output.normalWS = waves.normalWS;
    output.tangentWS = waves.tangentWS;
    output.waveHeight = waves.normalizedHeight;
    output.positionCS = TransformWorldToHClip(waves.positionWS);
    output.screenPos = ComputeScreenPos(output.positionCS);
    output.fogFactor = ComputeFogFactor(output.positionCS.z);
    return output;
}

// ---------------------------------------------------------------------------------
// Fragment: normals + ripples -> depth color -> surface pattern -> Fresnel -> foam -> lighting
//           -> refraction + caustics -> environment reflection -> horizon -> edge fade -> fog
// ---------------------------------------------------------------------------------
half4 WaterFragment(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    // Normals: the smooth wave normal drives diffuse; the detail normal drives specular, Fresnel and reflections.
    // Ripple rings tilt both, so they show in every lighting term.
    float faceSign = isFrontFace ? 1.0 : -1.0;
    float3 waveNormalWS = normalize(input.normalWS);
    float3 normalWS = ApplyDetailNormal(input.normalWS, input.tangentWS, input.positionWS);
    float rippleFoam = 0;
    #if defined(_WATER_RIPPLES)
        float2 rippleSlope = GetRippleSlope(input.positionWS, rippleFoam);
        waveNormalWS = ApplyRippleSlope(waveNormalWS, rippleSlope);
        normalWS = ApplyRippleSlope(normalWS, rippleSlope);
    #endif
    waveNormalWS *= faceSign;
    normalWS *= faceSign;
    float3 viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
    float2 positionXZ = input.positionWS.xz;
    float2 screenUV = input.screenPos.xy / input.screenPos.w;

    // Seen from below: no shoreline, foam or depth color, the underwater pass adds the fog
    if (!isFrontFace)
    {
        return ShadeWaterUnderside(input.positionWS, -normalWS, viewDirectionWS, screenUV);
    }

    // Scene behind the water: the shoreline uses the real depth, the seen-through lakebed the refracted one
    float surfaceEyeDepth = input.screenPos.w;
    float shoreDepth = GetVerticalWaterDepth(input.positionWS, GetSceneWorldPosition(screenUV));
    #if defined(_WATER_REFRACTION)
        float2 sceneUV = GetRefractedScreenUV(screenUV, surfaceEyeDepth, normalWS);
        float3 lakebedPositionWS = GetSceneWorldPosition(sceneUV);
        float lakebedDepth = GetVerticalWaterDepth(input.positionWS, lakebedPositionWS);
    #else
        float3 lakebedPositionWS = GetSceneWorldPosition(screenUV);
        float lakebedDepth = shoreDepth;
    #endif

    // Water body: depth color, surface pattern (before Fresnel so it fades toward the horizon), Fresnel tint
    half4 bodyColor = GetDepthColor(lakebedDepth);
    bodyColor = ApplySurfacePattern(bodyColor, positionXZ);
    float fresnel = GetFresnel(normalWS, viewDirectionWS);
    bodyColor = ApplyFresnel(bodyColor, fresnel);

    // Foam: shoreline intersection, rolling shore bands, wave crests and ripple crests
    float foam = max(GetShoreFoam(shoreDepth, positionXZ), GetCrestFoam(input.waveHeight, positionXZ));
    foam = max(foam, rippleFoam);
    bodyColor.rgb = lerp(bodyColor.rgb, _FoamColor.rgb, foam);
    bodyColor.a = lerp(bodyColor.a, 1.0, foam);

    // Lighting: diffuse on the body, surface light (highlight, glints, crest scatter) on top, kept off the foam
    half3 litBody = ShadeWaterDiffuse(bodyColor.rgb, waveNormalWS, input.positionWS);
    float glintFade = GetDetailNormalFade(input.positionWS);
    half3 surfaceLight = (GetWaterSpecular(normalWS, viewDirectionWS, input.positionWS, glintFade)
                          + GetCrestScatter(viewDirectionWS, input.positionWS, input.waveHeight)) * (1.0 - foam);

    // Light reaching the lakebed
    #if defined(_WATER_CAUSTICS)
        half3 caustics = GetCaustics(lakebedPositionWS, lakebedDepth);
    #else
        half3 caustics = 0;
    #endif

    // Compose with the scene behind: blended in the shader with refraction, by the hardware without it
    #if defined(_WATER_REFRACTION)
        half3 underwaterColor = GetRefractedSceneColor(sceneUV) + caustics;
        half3 color = lerp(underwaterColor, litBody, bodyColor.a) + surfaceLight;
        float alpha = 1.0;
    #else
        float blendAlpha = max(bodyColor.a, MIN_BLEND_ALPHA);
        half3 color = litBody + (caustics * (1.0 - bodyColor.a) + surfaceLight) / blendAlpha;
        float alpha = bodyColor.a;
    #endif

    // Environment reflection (sky / reflection probes) and horizon color, kept off the foam
    color = ApplyEnvironmentReflection(color, normalWS, viewDirectionWS, input.positionWS,
                                       screenUV, fresnel, 1.0 - foam);
    color = ApplyHorizonColor(color, input.positionWS);

    // Soft shoreline edge and fog
    alpha *= GetEdgeFade(shoreDepth);
    color = MixFog(color, input.fogFactor);
    return half4(color, alpha);
}

#endif // SUNFISH_WATER_FORWARD_PASS_INCLUDED
