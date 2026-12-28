// The light on the things of the world: the sun with its shadows, the light from everywhere, and the lamps.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float> ShadowMap : register(t1, space2);
SamplerComparisonState ShadowSampler : register(s1, space2);

#ifdef HAS_LAMPS
// These come from LampLight.cs, in the same order.
struct LampLight
{
    float3 Position;
    float PartOfReach; // How much of its reach one unit of the world is.
    float3 Light;
    float ConeScale;
    float3 Direction;
    float ConeOffset;
};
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

// The light of one lamp at a place, whatever way the surface faces there. A shiny surface will need both parts too.
struct ArrivingLight
{
    float3 Toward; // The way to the lamp, with a length of 1.
    float3 Light;
};

ArrivingLight FindArrivingLight(LampLight lamp, float3 worldPosition)
{
    float3 way = lamp.Position - worldPosition;
    float squaredLength = dot(way, way);

    ArrivingLight result;

    // The small number prevents a division by 0 in the middle of a lamp.
    result.Toward = way / sqrt(max(squaredLength, 0.000001));

    // This is 1 at the lamp. It gets weaker as real light does, and is level where it ends, so that no edge can be seen.
    float squaredShare = squaredLength * lamp.PartOfReach * lamp.PartOfReach;
    float rest = saturate(1.0 - squaredShare);
    float strength = rest * rest / (1.0 + (8.0 * squaredShare));

    // A lamp that shines to all sides has a scale of 0 and an offset of 1.
    float inCone = saturate((dot(lamp.Direction, -result.Toward) * lamp.ConeScale) + lamp.ConeOffset);
    result.Light = lamp.Light * (strength * inCone * inCone * (3.0 - (2.0 * inCone)));
    return result;
}

// Gives how much of the light a surface takes. Facing is 1 when it looks straight at the light, and -1 when it looks away. A softness
// of 0 is right for solid things, and more lets some light reach the back too.
float FindShareOfFacing(float facing, float softness)
{
    return saturate(lerp(facing, 1.0, softness));
}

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
