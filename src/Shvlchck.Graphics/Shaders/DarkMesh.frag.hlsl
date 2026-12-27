// Draws a mesh on the pictures of what shines. It does not shine, so it only covers what is behind it.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

Texture2D<float4> MeshTexture : register(t0, space2);
SamplerState MeshSampler : register(s0, space2);

struct MeshCorner
{
    // Mesh.vert.hlsl explains why these are centroids.
    centroid float2 TextureCoordinates : TEXCOORD0;
    centroid float4 Color : TEXCOORD1;
};

struct NoLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

NoLight main(MeshCorner input)
{
    float4 cover = float4(0.0, 0.0, 0.0, MeshTexture.Sample(MeshSampler, input.TextureCoordinates).a * input.Color.a);

    NoLight output;
    output.OwnColor = cover;
    output.Halo = cover;
    return output;
}
