// Makes a rectangle around a place that bends the picture behind it. It always faces the camera.
// SDL's rules for Direct3D 12: the uniform buffers of a vertex shader are in space1.

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;

    // Which way the right side and the top of a sprite point. The second place is for the side that faces the camera.
    float4 RightOf[3];
    float4 UpOf[3];
};

cbuffer Placement : register(b1, space1)
{
    // These come from BendPlacement.cs, in the same order.
    float3 Center;
    float Unused;
    float2 HalfSize;
    float2 UnusedToo;
};

static const uint TowardCamera = 1;

struct BendCorner
{
    float2 FromCenter : TEXCOORD0; // In units of the world, to the right and up.
    float4 Position : SV_Position;
};

BendCorner main(uint cornerNumber : SV_VertexID)
{
    float2 corner = (float2(cornerNumber & 1, cornerNumber >> 1) * 2.0) - 1.0;
    float2 offset = corner * HalfSize;
    float3 position = Center + (RightOf[TowardCamera].xyz * offset.x) + (UpOf[TowardCamera].xyz * offset.y);

    BendCorner output;
    output.FromCenter = offset;
    output.Position = mul(WorldToClip, float4(position, 1.0));
    return output;
}
