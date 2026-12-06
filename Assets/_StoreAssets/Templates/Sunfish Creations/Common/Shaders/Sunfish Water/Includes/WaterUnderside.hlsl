// Sunfish Water - the water surface seen from below (back faces, camera underwater).
// Looking up, light from above only gets through inside a circle of about 48.6 degrees around straight up
// ("Snell's window"); outside it the surface mirrors the water below (total internal reflection).
// The full-screen underwater pass (SunfishUnderwater.shader) fogs this surface with distance afterwards.
#ifndef SUNFISH_WATER_UNDERSIDE_INCLUDED
#define SUNFISH_WATER_UNDERSIDE_INCLUDED

#include "WaterInput.hlsl"
#include "WaterLighting.hlsl"

static const float SNELL_WINDOW_COS = 0.661;          // cos(48.6 degrees), the critical angle of water.
static const float SNELL_WINDOW_SOFTNESS = 0.08;      // Width of the window's soft edge, in cosine units.
static const float SNELL_WINDOW_BRIGHTNESS = 1.15;    // Light through the window reads a little brighter than the sky.
static const float SNELL_RIM_STRENGTH = 0.35;         // Bright ring along the window edge.
static const float UNDERSIDE_REFRACTION_SCALE = 2.0;  // Seen from below the surface bends the view more.
static const float UNDERSIDE_REFLECTION_DEEP_BLEND = 0.6; // Mirrored water is between the shallow and deep colors.
static const float UNDERSIDE_WINDOW_ALPHA = 0.1;      // Opacity inside the window when refraction is off (hardware blending).

// Color and alpha of the underside of the water.
// upNormalWS: surface normal pointing up (away from the camera). viewDirectionWS: surface to camera.
half4 ShadeWaterUnderside(float3 positionWS, float3 upNormalWS, float3 viewDirectionWS, float2 screenUV)
{
    float cosineToNormal = saturate(dot(-viewDirectionWS, upNormalWS));
    float window = smoothstep(SNELL_WINDOW_COS - SNELL_WINDOW_SOFTNESS, SNELL_WINDOW_COS + SNELL_WINDOW_SOFTNESS, cosineToNormal);
    float rim = window * (1.0 - window) * 4.0 * SNELL_RIM_STRENGTH;

    // Outside the window: the water below, mirrored and lit from above.
    half3 mirroredWater = lerp(_ShallowColor.rgb, _DeepColor.rgb, UNDERSIDE_REFLECTION_DEEP_BLEND);
    half3 reflection = ShadeWaterDiffuse(mirroredWater, -upNormalWS, positionWS);
    half3 rimLight = _ReflectionColor.rgb * rim;

    #if defined(_WATER_REFRACTION)
        float2 aboveUV = screenUV + upNormalWS.xz * _RefractionStrength * UNDERSIDE_REFRACTION_SCALE;
        half3 aboveColor = SampleSceneColor(aboveUV) * SNELL_WINDOW_BRIGHTNESS;
        return half4(lerp(reflection, aboveColor, window) + rimLight, 1.0);
    #else
        float alpha = lerp(1.0, UNDERSIDE_WINDOW_ALPHA, window);
        return half4(reflection + rimLight / max(alpha, UNDERSIDE_WINDOW_ALPHA), alpha);
    #endif
}

#endif // SUNFISH_WATER_UNDERSIDE_INCLUDED
