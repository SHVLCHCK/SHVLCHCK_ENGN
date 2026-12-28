// Places one corner of a mesh in the world, for a pass that needs neither its texture nor its color.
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

float4 main(float3 position : TEXCOORD0) : SV_Position
{
    return mul(WorldToClip, mul(MeshToWorld, float4(position, 1.0)));
}
