// Places one corner of a mesh whose shape is drawn in one color. For an edge, the mesh is drawn once for each direction.

#include "Silhouette.hlsli"

struct MeshInput
{
    // These come from GpuMeshVertex.cs, in the same order.
    float3 Position : TEXCOORD0;
    float2 TextureCoordinates : TEXCOORD1;
    float4 Color : TEXCOORD2;
    uint Copy : SV_InstanceID;
};

struct SilhouetteCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    nointerpolation float4 TextureArea : TEXCOORD1;
    nointerpolation float2 Step : TEXCOORD2;
    float4 Color : TEXCOORD3;
#ifdef HAS_PATTERN
    float3 PlaceOnMesh : TEXCOORD4; // In units of the world, but it turns with the mesh.
    float3 WorldPosition : TEXCOORD5;
#endif
    float4 Position : SV_Position;
};

SilhouetteCorner main(MeshInput input)
{
    float sine;
    float cosine;
    sincos(float(input.Copy) * FullTurn / float(Directions), sine, cosine);

    // The second place of these lists is for what faces the camera, so this moves it straight across the picture.
    float3 aside = ((RightOf[1].xyz * cosine) + (UpOf[1].xyz * sine)) * Width;

    SilhouetteCorner output;
    output.Position = PlaceCloser(mul(MeshToWorld, float4(input.Position, 1.0)).xyz + aside);
    output.TextureCoordinates = input.TextureCoordinates;
    output.TextureArea = float4(0.0, 0.0, 0.0, 0.0);
    output.Step = float2(0.0, 0.0);
    output.Color = float4(Color.rgb, Color.a * input.Color.a);
#ifdef HAS_PATTERN
    float3 size = float3(length(MeshToWorld._m00_m10_m20), length(MeshToWorld._m01_m11_m21), length(MeshToWorld._m02_m12_m22));
    output.PlaceOnMesh = input.Position * size;
    output.WorldPosition = mul(MeshToWorld, float4(input.Position, 1.0)).xyz;
#endif
    return output;
}
