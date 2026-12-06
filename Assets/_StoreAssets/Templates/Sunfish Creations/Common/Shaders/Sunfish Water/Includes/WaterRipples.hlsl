// Sunfish Water - interactive ripple rings (_WATER_RIPPLES).
// SunfishWaterRipples.cs keeps a small pool of expanding rings (bobber landing, nibbles, wading character, ...) and
// uploads it every frame as global arrays. Each ring is a short sine train under a Gaussian envelope that travels
// outward and fades over its lifetime. It perturbs the normal, so lighting, Fresnel, glints and refraction all ripple,
// and adds a thin foam line on the crests. Analytic, so it needs no render texture or extra camera.
// MAX_RIPPLES must match SunfishWaterRipples.MaxRipples.
#ifndef SUNFISH_WATER_RIPPLES_INCLUDED
#define SUNFISH_WATER_RIPPLES_INCLUDED

#include "WaterInput.hlsl"

#define MAX_RIPPLES 32

static const float RIPPLE_ENVELOPE_CUTOFF = 3.0;      // Rings are skipped beyond this many ring widths from their crest.
static const float RIPPLE_HEIGHT_FADE_DISTANCE = 1.0; // Metres between ring and surface height at which a ring vanishes.
static const float RIPPLE_FOAM_SHARPNESS = 4.0;       // Higher values give thinner foam lines on the crests.
static const float RIPPLE_MIN_DISTANCE = 1e-3;        // Guards the radial direction at the ring centre.

// Globals set by SunfishWaterRipples.cs, outside UnityPerMaterial so the SRP Batcher stays happy.
float4 _SunfishRipplePositions[MAX_RIPPLES]; // xyz = world position of the ring centre on the surface, w = strength.
float4 _SunfishRippleParams[MAX_RIPPLES];    // x = age (s), y = lifetime (s), z = speed (m/s), w = ring width (m).
float  _SunfishRippleCount;

// Summed surface slope (world XZ) of every active ring, plus their crest foam (0-1).
// positionWS: displaced water surface position of the fragment.
float2 GetRippleSlope(float3 positionWS, out float rippleFoam)
{
    float waveNumber = TWO_PI / max(_RippleWavelength, MIN_WAVELENGTH);
    float2 slope = 0;
    rippleFoam = 0;

    int rippleCount = min((int)_SunfishRippleCount, MAX_RIPPLES);
    [loop]
    for (int i = 0; i < rippleCount; i++)
    {
        float4 ripplePosition = _SunfishRipplePositions[i];
        float4 rippleParams = _SunfishRippleParams[i];
        float ringWidth = max(rippleParams.w, WATER_EPSILON);

        float2 toFragment = positionWS.xz - ripplePosition.xz;
        float centreDistance = length(toFragment);
        float crestOffset = centreDistance - rippleParams.z * rippleParams.x;
        if (abs(crestOffset) > ringWidth * RIPPLE_ENVELOPE_CUTOFF)
        {
            continue;
        }

        float lifeFade = 1.0 - saturate(rippleParams.x / max(rippleParams.y, WATER_EPSILON));
        float heightFade = 1.0 - saturate(abs(positionWS.y - ripplePosition.y) / RIPPLE_HEIGHT_FADE_DISTANCE);
        float amplitude = ripplePosition.w * lifeFade * lifeFade * heightFade;

        float normalizedOffset = crestOffset / ringWidth;
        float envelope = exp(-normalizedOffset * normalizedOffset);
        float sinPhase, cosPhase;
        sincos(crestOffset * waveNumber, sinPhase, cosPhase);

        // Derivative of sin(k * offset) * envelope along the radius, divided by k so it reads as a 0-1 slope.
        float envelopeSlope = -2.0 * crestOffset / (ringWidth * ringWidth * waveNumber);
        float radialSlope = (cosPhase + sinPhase * envelopeSlope) * envelope * amplitude;
        slope += radialSlope * toFragment / max(centreDistance, RIPPLE_MIN_DISTANCE);

        rippleFoam += pow(saturate(sinPhase * envelope), RIPPLE_FOAM_SHARPNESS) * amplitude;
    }

    rippleFoam = saturate(rippleFoam * _RippleFoamStrength) * _FoamColor.a;
    return slope * _RippleNormalStrength;
}

// Tilts an upward-facing world normal by a ripple slope from GetRippleSlope.
float3 ApplyRippleSlope(float3 normalWS, float2 rippleSlope)
{
    return normalize(normalWS - float3(rippleSlope.x, 0.0, rippleSlope.y));
}

#endif // SUNFISH_WATER_RIPPLES_INCLUDED
