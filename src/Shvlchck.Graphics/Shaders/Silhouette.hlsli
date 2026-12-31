// What Silhouette.cs asks for, for the shaders that draw the shape of a sprite or a mesh in one color.
// SDL's rules for Direct3D 12: the uniform buffers of a vertex shader are in space1.

cbuffer Scene : register(b0, space1)
{
    // These come from SceneUniforms.cs, in the same order.
    float4x4 WorldToClip;
    float4 RightOf[3];
    float4 UpOf[3];
    float4 RightOfViewer;
};

cbuffer Placement : register(b1, space1)
{
    // These come from SilhouetteUniforms.cs, in the same order.
    float4x4 MeshToWorld;
    float4 Color; // Red, green, blue and alpha, as in a file.
    float Width; // Of the edge, in units of the world, or 0 for the inside.
    float Closer; // How far to move it toward the viewer before the graphics card compares how far away things are.
    float NearestDistance; // For a perspective view, and 0 for a flat one.
    float DepthPerUnit; // For a flat view.
    float4 TextureArea;
    float3 Center;
    float Rotation;
    float2 Size;
    float Facing;
    float ExtraHeight; // The last numbers are for a part of a figure, and 0 for a whole thing.
    float2 ToFigure;
    float LastTurn;
    float Unused;
};

static const float FullTurn = 6.28318530718;

// The edge is made of copies of the shape, each moved into another direction.
static const uint Directions = 16;

// Places something, and lets it count as a little nearer than it is. CameraPose.cs explains the depth.
float4 PlaceCloser(float3 position)
{
    float4 place = mul(WorldToClip, float4(position, 1.0));
    place.z = NearestDistance > 0.0
        ? NearestDistance * place.w / max(place.w - Closer, NearestDistance)
        : place.z + (Closer * DepthPerUnit);
    return place;
}
