// What a mesh in bright light passes from its corners to its pixels.
struct BrightMeshCorner
{
    // LitMesh.vert.hlsl explains why these are centroids.
    centroid float2 TextureCoordinates : TEXCOORD0;
    centroid float4 Color : TEXCOORD1;
    centroid float3 WorldPosition : TEXCOORD2;
    nointerpolation float2 OwnLight : TEXCOORD3; // How bright the mesh is by itself, and whether it has haze.

    // A mesh without a light does not read this. Direct3D allows that only for the last one.
    centroid float3 Normal : TEXCOORD4;
    float4 Position : SV_Position;
};
