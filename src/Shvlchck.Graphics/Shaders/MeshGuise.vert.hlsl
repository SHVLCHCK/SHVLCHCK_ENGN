// Places one corner of a mesh in a guise.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

cbuffer Placement : register(b1, space1)
{
    // These come from MeshUniforms.cs, in the same order.
    float4x4 MeshToWorld;
    float4 Tint;
    float4x4 NormalToWorld;
};

struct MeshInput
{
    // These come from GpuMeshVertex.cs, in the same order.
    float3 Position : TEXCOORD0;
    float2 TextureCoordinates : TEXCOORD1;
    float4 Color : TEXCOORD2;
    float3 Normal : TEXCOORD3;
};

struct GuiseCorner
{
    // LitMesh.vert.hlsl explains why these are centroids.
    centroid float2 TextureCoordinates : TEXCOORD0;
    centroid float4 Color : TEXCOORD1;
    centroid float3 PlaceOnMesh : TEXCOORD2; // In units of the world, but it turns with the mesh.
    centroid float3 WorldPosition : TEXCOORD3;
    centroid float3 Normal : TEXCOORD4;
    float4 Position : SV_Position;
};

GuiseCorner main(MeshInput input)
{
    float4 color = input.Color * Tint;
    float4 worldPosition = mul(MeshToWorld, float4(input.Position, 1.0));
    float3 size = float3(length(MeshToWorld._m00_m10_m20), length(MeshToWorld._m01_m11_m21), length(MeshToWorld._m02_m12_m22));

    GuiseCorner output;
    output.Position = mul(WorldToClip, worldPosition);
    output.TextureCoordinates = input.TextureCoordinates;
    output.PlaceOnMesh = input.Position * size;
    output.WorldPosition = worldPosition.xyz;
    output.Color = float4(color.rgb * color.a, color.a);
    output.Normal = mul(NormalToWorld, float4(input.Normal, 0.0)).xyz;
    return output;
}
