// Places one corner of the surface of a river in the world.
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

struct RiverCorner
{
    float3 WorldPosition : TEXCOORD0;
    float3 Moving : TEXCOORD1; // How fast the water flows along X and Z, and how much foam is on it.
    float4 Position : SV_Position;
};

RiverCorner main(float3 position : TEXCOORD0, float2 flow : TEXCOORD1, float4 color : TEXCOORD2)
{
    float4 worldPosition = mul(MeshToWorld, float4(position, 1.0));

    RiverCorner output;
    output.WorldPosition = worldPosition.xyz;
    output.Moving = float3(flow, color.r);
    output.Position = mul(WorldToClip, worldPosition);
    return output;
}
