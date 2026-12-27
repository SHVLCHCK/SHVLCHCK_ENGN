// Makes a rectangle around the light of one lamp. Every lamp is one instance.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;

    // Which way the right side and the top of a sprite point. The second place is for the side that faces the camera.
    float4 RightOf[3];
    float4 UpOf[3];
};

static const uint TowardCamera = 1;

struct LampInput
{
    // These come from LampInstance.cs, in the same order.
    float3 Center : TEXCOORD0;
    float2 Reach : TEXCOORD1;
    float3 Light : TEXCOORD2;
    uint CornerNumber : SV_VertexID;
};

struct LampCorner
{
    float2 FromCenter : TEXCOORD0; // The light ends where this has a length of 1.
    nointerpolation float3 Light : TEXCOORD1;
    float4 Position : SV_Position;
};

LampCorner main(LampInput input)
{
    float2 corner = (float2(input.CornerNumber & 1, input.CornerNumber >> 1) * 2.0) - 1.0;
    float2 offset = corner * input.Reach;
    float3 position = input.Center + (RightOf[TowardCamera].xyz * offset.x) + (UpOf[TowardCamera].xyz * offset.y);

    LampCorner output;
    output.FromCenter = corner;
    output.Light = input.Light;

    // A lamp has no depth. The middle of the depth is never cut off.
    output.Position = float4(mul(WorldToClip, float4(position, 1.0)).xy, 0.5, 1.0);
    return output;
}
