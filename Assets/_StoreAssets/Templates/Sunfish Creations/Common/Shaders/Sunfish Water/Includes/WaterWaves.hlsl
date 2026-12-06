// Sunfish Water - Gerstner wave vertex displacement.
// Waves are evaluated in world space so neighbouring water meshes line up seamlessly.
// To add more waves, add their properties to WaterInput.hlsl and another AddGerstnerWave call in ApplyWaves.
// SunfishWaterSurface.cs mirrors this math on the CPU for buoyancy: keep both in sync.
#ifndef SUNFISH_WATER_WAVES_INCLUDED
#define SUNFISH_WATER_WAVES_INCLUDED

#include "WaterInput.hlsl"

static const int WAVE_COUNT = 3;

struct WaveResult
{
    float3 positionWS;
    float3 normalWS;
    float3 tangentWS;   // Surface direction along world +X, used as the tangent frame for normal mapping.
    float normalizedHeight; // Wave height from -1 (deepest trough) to 1 (highest possible crest), drives crest foam.
};

// Adds one Gerstner wave to the running displacement, tangent and binormal (GPU Gems 1, chapter 1).
// amplitude: crest height in metres. wavelength: crest-to-crest distance in metres.
// speed: phase speed in metres per second. directionDegrees: travel direction around the world Y axis.
void AddGerstnerWave(float2 sampleXZ, float amplitude, float wavelength, float speed, float directionDegrees,
                     inout float3 displacement, inout float3 tangent, inout float3 binormal)
{
    float waveNumber = TWO_PI / max(wavelength, MIN_WAVELENGTH);
    float directionRadians = directionDegrees * DEGREES_TO_RADIANS;
    float2 direction = float2(sin(directionRadians), cos(directionRadians));

    // Clamp steepness so the wave never loops over itself, whatever the amplitude/wavelength combination.
    float maxSteepness = 1.0 / max(waveNumber * amplitude * WAVE_COUNT, WATER_EPSILON);
    float steepness = min(_WaveSteepness, maxSteepness);

    float phase = waveNumber * (dot(direction, sampleXZ) - speed * _Time.y);
    float sinPhase, cosPhase;
    sincos(phase, sinPhase, cosPhase);

    float horizontal = steepness * amplitude;
    displacement += float3(direction.x * horizontal * cosPhase,
                           amplitude * sinPhase,
                           direction.y * horizontal * cosPhase);

    float waveNumberAmplitude = waveNumber * amplitude;
    float steepSin = steepness * waveNumberAmplitude * sinPhase;
    tangent += float3(-direction.x * direction.x * steepSin,
                      direction.x * waveNumberAmplitude * cosPhase,
                      -direction.x * direction.y * steepSin);
    binormal += float3(-direction.x * direction.y * steepSin,
                       direction.y * waveNumberAmplitude * cosPhase,
                       -direction.y * direction.y * steepSin);
}

// Displaces a world-space position by the sum of all waves and returns the matching world-space normal and tangent.
// Assumes the water mesh is a horizontal surface (its up axis is world up).
WaveResult ApplyWaves(float3 positionWS)
{
    float3 displacement = 0;
    float3 tangent = float3(1, 0, 0);
    float3 binormal = float3(0, 0, 1);
    float2 sampleXZ = positionWS.xz;

    AddGerstnerWave(sampleXZ, _Wave1Amplitude, _Wave1Wavelength, _Wave1Speed, _Wave1Direction, displacement, tangent, binormal);
    AddGerstnerWave(sampleXZ, _Wave2Amplitude, _Wave2Wavelength, _Wave2Speed, _Wave2Direction, displacement, tangent, binormal);
    AddGerstnerWave(sampleXZ, _Wave3Amplitude, _Wave3Wavelength, _Wave3Speed, _Wave3Direction, displacement, tangent, binormal);

    WaveResult result;
    result.positionWS = positionWS + displacement;
    result.normalWS = normalize(cross(binormal, tangent));
    result.tangentWS = normalize(tangent);

    float totalAmplitude = abs(_Wave1Amplitude) + abs(_Wave2Amplitude) + abs(_Wave3Amplitude);
    result.normalizedHeight = displacement.y / max(totalAmplitude, WATER_EPSILON);
    return result;
}

#endif // SUNFISH_WATER_WAVES_INCLUDED
