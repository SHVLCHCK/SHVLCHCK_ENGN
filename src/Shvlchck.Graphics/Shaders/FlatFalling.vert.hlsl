// Places one drop or flake of a flat view.
// SDL's rules for Direct3D 12: the uniform buffers of a vertex shader are in space1.

#include "FlatFallingCorner.hlsli"

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

cbuffer Drops : register(b1, space1)
{
    // These come from FlatDropUniforms in FlatUniforms.cs, in the same order.
    float4 Style;
    float4 Depth; // How near they are, and how large a pixel of the picture is.
};

struct FlatDrop
{
    float2 Place : TEXCOORD0;
    float2 HalfSize : TEXCOORD1;
    float2 Direction : TEXCOORD2;
    float2 KindAndAge : TEXCOORD3;
    float2 ChanceAndBlur : TEXCOORD4;
    float4 Color : TEXCOORD5;
};

FlatFallingCorner main(FlatDrop drop, uint cornerNumber : SV_VertexID)
{
    // Narrower than a pixel, a drop gets fainter in place of narrower.
    float2 wide = Style.x > 0.0 ? drop.HalfSize : max(drop.HalfSize, Depth.y * 0.6);
    float2 seen = drop.HalfSize / max(wide, 0.00001);
    float2 corner = (float2(cornerNumber & 1, cornerNumber >> 1) * 2.0) - 1.0;
    float2 across = float2(drop.Direction.y, -drop.Direction.x);
    // A whole pixel of the art has to fit, also with its corners and when the drop goes askew.
    float2 room = wide + max(Style.x * 1.5, Depth.y);

    FlatFallingCorner output;
    output.Place = drop.Place + (across * (corner.x * room.x)) + (drop.Direction * (corner.y * room.y));
    output.Drop = float4(drop.Place, wide);
    output.Way = float4(drop.Direction, drop.KindAndAge);
    output.Own = float3(drop.ChanceAndBlur, saturate(seen.x * seen.y));
    output.Color = drop.Color;
    output.Position = mul(WorldToClip, float4(output.Place, Depth.x, 1.0));
    return output;
}
