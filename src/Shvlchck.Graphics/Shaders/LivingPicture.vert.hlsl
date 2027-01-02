// Places one corner of a picture that moves a little by itself.
// SDL's rules for Direct3D 12: the uniform buffers of a vertex shader are in space1.

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

cbuffer Placement : register(b1, space1)
{
    // These come from LivingPicturePlacement in LivingPictureUniforms.cs, in the same order.
    float4 Center;
    float4 Right;
    float4 Up;
};

struct PictureCorner
{
    float2 Place : TEXCOORD0; // From the left and from the top, from 0 to 1.
    float4 Position : SV_Position;
};

PictureCorner main(uint cornerNumber : SV_VertexID)
{
    // The four corners in the order of a triangle strip: bottom left, bottom right, top left, top right.
    float2 corner = float2(cornerNumber & 1, cornerNumber >> 1);
    float3 position = Center.xyz + (Right.xyz * (corner.x - 0.5)) + (Up.xyz * (corner.y - 0.5));

    PictureCorner output;
    output.Place = float2(corner.x, 1.0 - corner.y);
    output.Position = mul(WorldToClip, float4(position, 1.0));
    return output;
}
