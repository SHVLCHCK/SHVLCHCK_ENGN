// Places one corner of the surface of water in the world.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

cbuffer Placement : register(b1, space1)
{
    // This is the start of MeshUniforms.cs.
    float4x4 MeshToWorld;
};

struct WaterCorner
{
    float3 WorldPosition : TEXCOORD0;
    float4 Position : SV_Position;
};

WaterCorner main(float3 position : TEXCOORD0)
{
    float4 worldPosition = mul(MeshToWorld, float4(position, 1.0));

    WaterCorner output;
    output.WorldPosition = worldPosition.xyz;
    output.Position = mul(WorldToClip, worldPosition);
    return output;
}
