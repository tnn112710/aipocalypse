#ifndef CZY_CLOUD_VOLUMES_INCLUDED
#define CZY_CLOUD_VOLUMES_INCLUDED

#ifndef CZY_MAX_CLOUD_VOLUMES
#define CZY_MAX_CLOUD_VOLUMES 16
#endif

#define CZY_VOLUME_SPHERE    0
#define CZY_VOLUME_BOX       1
#define CZY_VOLUME_TEXTURE3D 2

#define CZY_OP_ADD      0
#define CZY_OP_SUBTRACT 1

int CZY_CloudVolumeCount;

float4x4 CZY_CloudVolumeTransforms[CZY_MAX_CLOUD_VOLUMES];
float4 CZY_CloudVolumeData[CZY_MAX_CLOUD_VOLUMES];
float4 CZY_CloudVolumeData2[CZY_MAX_CLOUD_VOLUMES];

TEXTURE3D(CZY_SDFTexture0);
TEXTURE3D(CZY_SDFTexture1);
TEXTURE3D(CZY_SDFTexture2);
TEXTURE3D(CZY_SDFTexture3);

float CZY_SDSphere(float3 p)
{
    return length(p) - 1;
}

float CZY_SDBox(float3 p)
{
    float3 q = abs(p) - 0.5;
    return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0);
}

float CZY_SDTexture3D(float3 p, int slot, float maxDist)
{
    float3 clamped = clamp(p, -0.5, 0.5);
    float3 uvw = clamped + 0.5;

    float raw;
    if (slot == 0)      raw = SAMPLE_TEXTURE3D_LOD(CZY_SDFTexture0, sampler_LinearClamp, uvw, 0).r;
    else if (slot == 1) raw = SAMPLE_TEXTURE3D_LOD(CZY_SDFTexture1, sampler_LinearClamp, uvw, 0).r;
    else if (slot == 2) raw = SAMPLE_TEXTURE3D_LOD(CZY_SDFTexture2, sampler_LinearClamp, uvw, 0).r;
    else if (slot == 3) raw = SAMPLE_TEXTURE3D_LOD(CZY_SDFTexture3, sampler_LinearClamp, uvw, 0).r;
    else                return 1e5;

    return raw* 10;

    float textureDistance = (raw * 2.0 - 1.0) * abs(maxDist);
    float outsideDistance = length(p - clamped);
    if (outsideDistance <= 1e-6)
        return textureDistance;

    return length(float2(outsideDistance, max(textureDistance, 0.0)));
}

float ApplyCloudVolumes(float3 worldPos, float placement)
{
    int count = min(CZY_CloudVolumeCount, CZY_MAX_CLOUD_VOLUMES);

    [loop]
    for (int i = 0; i < count; i++)
    {
        float3 p = mul(CZY_CloudVolumeTransforms[i], float4(worldPos, 1.0)).xyz;

        float4 data  = CZY_CloudVolumeData[i];
        float4 data2 = CZY_CloudVolumeData2[i];
        int type = (int)(data.x + 0.5);
        int op   = (int)(data.y + 0.5);

        float s;
        if (type == CZY_VOLUME_SPHERE)
            s = CZY_SDSphere(p);
        else if (type == CZY_VOLUME_BOX)
            s = CZY_SDBox(p);
        else
            s = CZY_SDTexture3D(p, (int)(data2.y + 0.5), data2.z);

        float depth = -s * data2.x;
        if (depth <= 0.0)
            continue;

        float blend = max(data.z, 0.0);
        if (op == CZY_OP_SUBTRACT)
        {
            float weight = blend > 0.0 ? smoothstep(0.0, blend, depth) : 1.0;
            placement = lerp(placement, min(placement, 0.0), weight);
        }
        else
        {
            const float erosionDistance = 100.0;
            float strength = erosionDistance / (erosionDistance + blend);
            float volumePlacement = saturate(depth / (erosionDistance + blend)) * strength;
            placement = max(placement, volumePlacement);
        }
    }
    return placement;
}

#endif