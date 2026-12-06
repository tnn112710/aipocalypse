// Sunfish Fishing Cast Preview - shared code of the URP and Built-in SubShaders of FishingCastPreview.shader.
#ifndef SUNFISH_FISHING_CAST_PREVIEW_INCLUDED
#define SUNFISH_FISHING_CAST_PREVIEW_INCLUDED

#include "../../../Common/Shaders/Includes/SunfishPipeline.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _ValidColor;
    half4 _InvalidColor;
    half _Validity;
    half _Opacity;
    half _InvalidMotionScale;
    float _ArcLength;
    float _BeadSpacing;
    half _BeadFill;
    float _FlowSpeed;
    half _GuideLineStrength;
    float _StartFadeLength;
    half _HiddenArcPortion;
    half _RevealBlend;
    half _RingRadius;
    half _RingWidth;
    float _NotchCount;
    half _NotchGap;
    float _SpinSpeed;
    half _CoreStrength;
    float _RippleSpeed;
    half _RippleWidth;
CBUFFER_END

static const float MIN_SPACING = 0.01;
static const half MIN_REVEAL_BLEND = 0.001;
static const half EDGE_SOFTNESS = 0.02;
static const half BEAD_SOFTNESS = 0.12;
static const half ARC_CORE_HALF_WIDTH = 0.35;
static const half ARC_GLOW_FALLOFF = 4.0;
static const half INNER_RING_RADIUS_FACTOR = 0.55;
static const half INNER_RING_STRENGTH = 0.35;

struct Attributes
{
    float4 positionOS : POSITION;
    float2 uv         : TEXCOORD0;
    half4 color       : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionHCS : SV_POSITION;
    float2 uv          : TEXCOORD0;
    half4 color        : COLOR;
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings Vert(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
    output.uv = input.uv;
    output.color = input.color;
    return output;
}

// Motion keeps going when the cast is invalid, only slower, so the preview never looks frozen.
float MotionTime()
{
    return _Time.y * lerp(_InvalidMotionScale, 1.0, _Validity);
}

// 1 inside a band of the given half width around the center, softly fading at its edges.
half Band(half value, half center, half halfWidth)
{
    return 1.0 - smoothstep(halfWidth, halfWidth + EDGE_SOFTNESS, abs(value - center));
}

half ArcIntensity(float2 uv)
{
    float metersAlong = uv.x * _ArcLength;
    half across = abs(uv.y - 0.5) * 2.0;

    // Beads: rounded dashes repeating every _BeadSpacing meters, flowing toward the landing point.
    float beadPhase = frac(metersAlong / max(_BeadSpacing, MIN_SPACING) - MotionTime() * _FlowSpeed);
    half alongFromCenter = abs(beadPhase - 0.5) * 2.0;
    half beadAlong = 1.0 - smoothstep(_BeadFill - BEAD_SOFTNESS, _BeadFill, alongFromCenter);
    half beadAcross = 1.0 - smoothstep(ARC_CORE_HALF_WIDTH, 1.0, across);
    half bead = beadAlong * beadAcross;

    // Faint continuous guide line so the arc reads as one path between the beads.
    half guide = exp(-across * across * ARC_GLOW_FALLOFF) * _GuideLineStrength;

    half startFade = saturate(metersAlong / max(_StartFadeLength, MIN_SPACING));

    // The first _HiddenArcPortion of the arc (from the player) is invisible, then it fades in over _RevealBlend
    // of the arc length. A blend of 0 gives a hard edge.
    half reveal = saturate((uv.x - _HiddenArcPortion) / max(_RevealBlend, MIN_REVEAL_BLEND));
    return saturate(bead + guide) * startFade * reveal;
}

half TargetIntensity(float2 uv)
{
    float2 centered = (uv - 0.5) * 2.0;
    half radius = length(centered);
    float time = MotionTime();

    half core = (1.0 - smoothstep(0.0, _RingRadius * INNER_RING_RADIUS_FACTOR, radius)) * _CoreStrength;
    half innerRing = Band(radius, _RingRadius * INNER_RING_RADIUS_FACTOR, _RingWidth * 0.25) * INNER_RING_STRENGTH;

    // Outer ring broken into rotating notches.
    float turns = atan2(centered.y, centered.x) / TWO_PI;
    half notchPhase = frac(turns * _NotchCount + time * _SpinSpeed * _NotchCount);
    half notch = smoothstep(_NotchGap * 0.5, _NotchGap * 0.5 + EDGE_SOFTNESS * 2.0, notchPhase)
        * (1.0 - smoothstep(1.0 - _NotchGap * 0.5 - EDGE_SOFTNESS * 2.0, 1.0 - _NotchGap * 0.5, notchPhase));
    half outerRing = Band(radius, _RingRadius, _RingWidth * 0.5) * notch;

    // Two ripples, half a cycle apart, growing from the center and fading as they reach the edge.
    half ripples = 0.0;
    [unroll]
    for (int i = 0; i < 2; i++)
    {
        half phase = frac(time * _RippleSpeed + i * 0.5);
        ripples += Band(radius, phase, _RippleWidth * 0.5) * (1.0 - phase) * (1.0 - phase);
    }

    half insideQuad = 1.0 - smoothstep(1.0 - EDGE_SOFTNESS * 2.0, 1.0, radius);
    return saturate(core + innerRing + outerRing + ripples) * insideQuad;
}

half4 Frag(Varyings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    #if defined(_SHAPE_TARGET)
        half intensity = TargetIntensity(input.uv);
    #else
        half intensity = ArcIntensity(input.uv);
    #endif

    half4 color = lerp(_InvalidColor, _ValidColor, _Validity) * input.color;
    half alpha = saturate(intensity * color.a * _Opacity);
    return half4(color.rgb * alpha, alpha);
}

#endif // SUNFISH_FISHING_CAST_PREVIEW_INCLUDED
