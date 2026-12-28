// The light on the things of the world: the sun with its shadows, the light from everywhere, and the lamps.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float> ShadowMap : register(t1, space2);
SamplerComparisonState ShadowSampler : register(s1, space2);

#ifdef HAS_LAMPS
#include "LampLight.hlsli"
#endif

cbuffer Lighting : register(b0, space3)
{
    // These come from LightUniforms.cs, in the same order.
    float4x4 WorldToShadow;
    float3 TowardLight;
    float ShadowPixelSize; // In world units.
    float3 DirectLight;
    float Unused1;
    float3 AmbientLight;
    float Unused2;
#ifdef HAS_LAMPS
    // These come from LampLightUniforms.cs, in the same order.
    float LampCount;
    float3 Unused3;
    LampLight Lamps[32];
#endif
};

// Shadows start to fade at this part of their distance.
static const float FadeStart = 0.9;

// Gives how much of the light with a direction arrives: 0 in a shadow and 1 outside.
float FindLightThatArrives(float3 worldPosition, float3 normal, float facing)
{
    // One pixel of the shadow map covers a piece of the surface, whose far side would otherwise be in its own shadow. Looking
    // from a point a little above the surface prevents that. The more the light grazes the surface, the higher it must be.
    float grazing = sqrt(saturate(1.0 - (facing * facing)));
    float3 position = worldPosition + (normal * ShadowPixelSize * (0.5 + (3.0 * grazing)));
    float3 inShadowMap = mul(WorldToShadow, float4(position, 1.0)).xyz;

    // Y points up in the map's space and down in its texture.
    float2 center = float2(0.5 + (inShadowMap.x * 0.5), 0.5 - (inShadowMap.y * 0.5));
    float2 mapSize;
    ShadowMap.GetDimensions(mapSize.x, mapSize.y);

    float sum = 0.0;

    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            sum += ShadowMap.SampleCmpLevelZero(ShadowSampler, center + (float2(x, y) / mapSize), inShadowMap.z);
        }
    }

    // The map covers a ball around the camera's target, which has a radius of 1 here.
    float distanceFromTarget = length(float3(inShadowMap.xy, (inShadowMap.z * 2.0) - 1.0));
    float fade = saturate((distanceFromTarget - FadeStart) / (1.0 - FadeStart));
    return lerp(sum / 9.0, 1.0, fade);
}

#ifdef HAS_LAMPS

// Adds up the light of all lamps on a surface.
float3 AddUpLamps(float3 worldPosition, float3 normal, float softness)
{
    float3 sum = 0.0;

    for (int index = 0; index < int(LampCount); index++)
    {
        ArrivingLight arriving = FindArrivingLight(Lamps[index], worldPosition);
        sum += arriving.Light * FindShareOfFacing(dot(normal, arriving.Toward), softness);
    }

    return sum;
}

#endif
