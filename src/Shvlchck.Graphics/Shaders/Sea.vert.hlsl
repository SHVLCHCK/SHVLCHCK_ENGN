// Places one corner of the surface of a sea. The mesh is a round net around the viewer, which gets wider toward the horizon.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

#define IS_VERTEX_SHADER
#define HAS_WAVES
#include "MovingWater.hlsli"
#include "SeaShape.hlsli"

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

struct SeaCorner
{
    float3 WorldPosition : TEXCOORD0;
    float3 Moving : TEXCOORD1; // The X and Z where this water is on a calm sea, and how much foam is on it.
    float4 Position : SV_Position;
};

// The first texture coordinate says how far apart the corners are here.
SeaCorner main(float3 position : TEXCOORD0, float2 spacing : TEXCOORD1)
{
    float2 calm = SeaMiddle + position.xz;
    SeaPlace place = FindSeaPlace(calm, spacing.x);

    SeaCorner output;
    output.WorldPosition = place.Position;
    output.Moving = float3(calm, place.Foam);
    output.Position = mul(WorldToClip, float4(place.Position, 1.0));
    return output;
}
