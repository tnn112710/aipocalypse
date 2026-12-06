// Sunfish Fish Shadow - shared code of the URP and Built-in SubShaders of FishShadow.shader.
#ifndef SUNFISH_FISH_SHADOW_INCLUDED
#define SUNFISH_FISH_SHADOW_INCLUDED

#include "../../../Common/Shaders/Includes/SunfishPipeline.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _ShadowColor;
    half _EdgeDarkening;
    half _EdgePower;
    half4 _EdgeLineColor;
    half _EdgeLineWidth;
    half _EdgeLineSoftness;
    half _Cutoff;
    half _Fade;
CBUFFER_END

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS   : TEXCOORD1;
    float2 uv         : TEXCOORD2;
    float  fogFactor  : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

// Shared vertex stage for every pass: world position, normal, shape UV and fog.
Varyings FishShadowVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
    output.positionCS = positionInputs.positionCS;
    output.positionWS = positionInputs.positionWS;
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
    return output;
}

// Discards pixels outside the shape texture's alpha when alpha cutout is enabled.
void ClipFishShape(float2 uv)
{
    #if defined(_ALPHATEST_ON)
        half shapeAlpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a;
        clip(shapeAlpha - _Cutoff);
    #endif
}

// Depth-only fragment; the color output is masked out.
half4 FishShadowPrepassFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ClipFishShape(input.uv);
    // A fading fish writes no depth, so a nearly invisible fish never cuts holes in the fish behind it.
    // Overlapping parts may blend twice during the fade, which is not noticeable at partial opacity.
    clip(_Fade - 0.999);
    return 0;
}

// Flat shadow color, darkened toward the silhouette edge so the body keeps a hint of volume,
// with an optional bright (HDR) line along the outline so the fish shape reads through the water.
half4 FishShadowFragment(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ClipFishShape(input.uv);

    float faceSign = isFrontFace ? 1.0 : -1.0;
    float3 normalWS = normalize(input.normalWS) * faceSign;
    float3 viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
    half fresnel = 1.0 - saturate(dot(normalWS, viewDirectionWS));
    half edgeFactor = pow(fresnel, _EdgePower);

    half3 color = _ShadowColor.rgb * (1.0 - _EdgeDarkening * edgeFactor);

    // Edge line: grazing-angle band whose inner border starts Width away from the silhouette
    half lineStart = 1.0 - _EdgeLineWidth;
    half edgeLine = smoothstep(lineStart, lineStart + _EdgeLineSoftness, fresnel);
    half edgeLineAmount = edgeLine * _EdgeLineColor.a;
    color = lerp(color, _EdgeLineColor.rgb, edgeLineAmount);
    half opacity = lerp(_ShadowColor.a, 1.0, edgeLineAmount) * saturate(_Fade);

    color = MixFog(color, input.fogFactor);
    return half4(color * opacity, opacity);
}

// Writes depth so the water's depth color, foam and refraction see the fish behind the surface.
half FishShadowDepthFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ClipFishShape(input.uv);
    return input.positionCS.z;
}

// Writes depth and world normal for depth-normal based features (SSAO and similar).
half4 FishShadowDepthNormalsFragment(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ClipFishShape(input.uv);

    float faceSign = isFrontFace ? 1.0 : -1.0;
    float3 normalWS = NormalizeNormalPerPixel(input.normalWS * faceSign);
    return half4(normalWS, 0.0);
}

#endif // SUNFISH_FISH_SHADOW_INCLUDED
