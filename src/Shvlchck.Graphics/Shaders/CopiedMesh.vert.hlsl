// Places one corner of one copy of a mesh in the world, and bends it in the wind.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

#include "Wind.hlsli"
#include "Swaying.hlsli"
#include "FoliageCorner.hlsli"

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

cbuffer Copies : register(b1, space1)
{
    // These come from CopiesUniforms.cs, in the same order.
    WindNow Wind;
    float SwayHeight; // How high a copy with a scale of 1 is, or 0 for stiff ones.
    float SwayBend; // In radians.
    float SwayFlutter;
    float Unused;
};

struct CopyInput
{
    // These come from GpuMeshVertex.cs, in the same order.
    float3 Position : TEXCOORD0;
    float2 TextureCoordinates : TEXCOORD1;
    float4 Color : TEXCOORD2;
    float3 Normal : TEXCOORD3;

    // These come from GpuMeshCopy.cs, in the same order.
    float3 Place : TEXCOORD4;
    float4 Rotation : TEXCOORD5;
    float3 Scale : TEXCOORD6;
    float4 Tint : TEXCOORD7;
};

float3 Rotate(float3 direction, float4 rotation)
{
    float3 twice = 2.0 * cross(rotation.xyz, direction);
    return direction + (rotation.w * twice) + cross(rotation.xyz, twice);
}

FoliageCorner main(CopyInput input)
{
    float3 fromRoot = Rotate(input.Position * input.Scale, input.Rotation);

    // A shape that gets wider has flatter slopes, so directions scale the other way round. MeshUniforms.cs explains this way to do it.
    float3 normal = normalize(Rotate(input.Normal * input.Scale.yzx * input.Scale.zxy, input.Rotation));

    if (SwayHeight > 0.0)
    {
        // Everything on a copy gets the wind of its root, so that a trunk and its leaves stay together.
        float speed = FindWindSpeed(Wind, input.Place.xz);
        float leaning = FindLeaning(speed);
        float phase = dot(input.Place.xz, float2(0.37, 0.53));
        float swinging = (0.75 + (0.25 * sin(Wind.Flutter + phase))) + (0.1 * sin((3.0 * Wind.Flutter) + (phase * 2.3)));

        // Leaves tremble along the way they face. Neighbors do it one after another.
        float3 place = input.Place + fromRoot;
        float trembling = sin((7.0 * Wind.Flutter) + dot(place, float3(3.1, 2.3, 2.7))) + sin((5.0 * Wind.Flutter) + dot(place, float3(-1.9, 3.7, 2.1)));
        fromRoot += normal * (SwayFlutter * leaning * trembling * 0.5 * input.Scale.y);

        float2 direction = FindWindDirection(Wind);
        float height = max(SwayHeight * input.Scale.y, 0.0001);
        Bent bent = FindBent(max(fromRoot.y, 0.0), SwayBend * leaning * swinging / height);

        // What is beside the middle turns with it, as if it were on a stiff arm.
        float sine;
        float cosine;
        sincos(bent.Turn, sine, cosine);
        float along = dot(fromRoot.xz, direction);
        fromRoot.xz += direction * (bent.Along + (along * (cosine - 1.0)));
        fromRoot.y = min(fromRoot.y, 0.0) + bent.Up - (along * sine);

        float normalAlong = dot(normal.xz, direction);
        normal.xz += direction * ((normalAlong * (cosine - 1.0)) + (normal.y * sine));
        normal.y = (normal.y * cosine) - (normalAlong * sine);
    }

    float3 worldPosition = input.Place + fromRoot;

    return CreateCorner(WorldToClip, worldPosition, input.TextureCoordinates, input.Color.rgb * input.Tint.rgb, normal);
}
