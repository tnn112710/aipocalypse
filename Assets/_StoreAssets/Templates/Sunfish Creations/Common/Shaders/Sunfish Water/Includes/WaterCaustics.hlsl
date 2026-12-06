// Sunfish Water - procedural caustics projected onto the lakebed (keyword _WATER_CAUSTICS).
// The lakebed world position is rebuilt from the depth texture, so caustics stick to the ground under the water
// instead of floating on the surface. Two layers of animated Voronoi cell edges make the shimmering light web.
#ifndef SUNFISH_WATER_CAUSTICS_INCLUDED
#define SUNFISH_WATER_CAUSTICS_INCLUDED

#include "WaterInput.hlsl"

static const float CAUSTICS_LAYER_B_SCALE = 1.37;       // Second layer tiles at a different size so the pattern never repeats visibly.
static const float2 CAUSTICS_LAYER_B_OFFSET = float2(17.3, 41.9);
static const float CAUSTICS_LAYER_B_SPEED = 1.21;
static const float CAUSTICS_FAR_DISTANCE = 8.0;          // Larger than any distance inside a 3x3 cell neighbourhood.

// Cell-edge intensity (1 on the edges between Voronoi cells, 0 in their centres) for one animated layer.
float GetCausticsLayer(float2 position, float animationTime)
{
    float2 cell = floor(position);
    float2 fraction = frac(position);
    float closestDistance = CAUSTICS_FAR_DISTANCE;
    float secondClosestDistance = CAUSTICS_FAR_DISTANCE;

    [unroll]
    for (int y = -1; y <= 1; y++)
    {
        [unroll]
        for (int x = -1; x <= 1; x++)
        {
            float2 neighbour = float2(x, y);
            float2 randomPoint = Hash22(cell + neighbour);
            float2 animatedPoint = 0.5 + 0.5 * sin(animationTime + TWO_PI * randomPoint);
            float distanceToPoint = length(neighbour + animatedPoint - fraction);

            secondClosestDistance = min(max(closestDistance, distanceToPoint), secondClosestDistance);
            closestDistance = min(closestDistance, distanceToPoint);
        }
    }

    float edgeDistance = secondClosestDistance - closestDistance;
    return 1.0 - smoothstep(0.0, max(_CausticsSharpness, WATER_EPSILON), edgeDistance);
}

// Caustics light (already tinted and scaled) falling on a lakebed position.
// verticalDepth: water depth above that position; caustics fade out by _CausticsMaxDepth.
half3 GetCaustics(float3 lakebedPositionWS, float verticalDepth)
{
    float depthFade = 1.0 - saturate(verticalDepth / max(_CausticsMaxDepth, WATER_EPSILON));
    if (depthFade <= 0.0)
    {
        return 0;
    }

    float animationTime = _Time.y * _CausticsSpeed;
    float2 layerPosition = lakebedPositionWS.xz / max(_CausticsTileSize, WATER_EPSILON);
    float layerA = GetCausticsLayer(layerPosition, animationTime);
    float layerB = GetCausticsLayer(layerPosition * CAUSTICS_LAYER_B_SCALE + CAUSTICS_LAYER_B_OFFSET,
                                    animationTime * CAUSTICS_LAYER_B_SPEED);
    float caustics = min(layerA, layerB);

    // Lit by the sun only where the lakebed itself is not in shadow.
    Light mainLight = GetMainLight(TransformWorldToShadowCoord(lakebedPositionWS));
    return caustics * depthFade * _CausticsColor.rgb * _CausticsColor.a * mainLight.color * mainLight.shadowAttenuation;
}

#endif // SUNFISH_WATER_CAUSTICS_INCLUDED
