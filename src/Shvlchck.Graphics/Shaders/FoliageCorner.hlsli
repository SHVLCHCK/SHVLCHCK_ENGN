// What a copied mesh, a blade of grass or a flag passes from its corners to its pixels.
// With ONLY_PLACE, it is only the place, for shadows, distances and what hides a glow. Direct3D 12 does not allow a pixel shader that
// reads only the place after a vertex shader that writes more.

struct FoliageCorner
{
#ifndef ONLY_PLACE
    // LitMesh.vert.hlsl explains why these are centroids.
    centroid float2 TextureCoordinates : TEXCOORD0;
    centroid float3 Color : TEXCOORD1;
    centroid float3 WorldPosition : TEXCOORD2;
    centroid float3 Normal : TEXCOORD3;
#endif
    float4 Position : SV_Position;
};

FoliageCorner CreateCorner(float4x4 worldToClip, float3 worldPosition, float2 textureCoordinates, float3 color, float3 normal)
{
    FoliageCorner corner;
#ifndef ONLY_PLACE
    corner.TextureCoordinates = textureCoordinates;
    corner.Color = color;
    corner.WorldPosition = worldPosition;
    corner.Normal = normal;
#endif
    corner.Position = mul(worldToClip, float4(worldPosition, 1.0));
    return corner;
}
