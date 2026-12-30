// Makes a rectangle that faces the front, for what only a flat view shows.
// SDL's rules for Direct3D 12: the uniform buffers of a vertex shader are in space1.

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

cbuffer Placement : register(b1, space1)
{
    // These come from FlatPlacement in FlatUniforms.cs, in the same order.
    float4 Area; // Left, bottom, right and top.
    float4 Depth;
};

struct AreaCorner
{
    float2 Place : TEXCOORD0; // In the world.
    float4 Position : SV_Position;
};

AreaCorner main(uint cornerNumber : SV_VertexID)
{
    AreaCorner output;
    output.Place = lerp(Area.xy, Area.zw, float2(cornerNumber & 1, cornerNumber >> 1));
    output.Position = mul(WorldToClip, float4(output.Place, Depth.x, 1.0));
    return output;
}
