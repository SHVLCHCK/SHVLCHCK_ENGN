// Makes one sprite from four corners. Every sprite in a batch is one instance, so the graphics card builds the corners.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

cbuffer Scene : register(b0, space1)
{
    // These come from SceneUniforms.cs, in the same order.
    float4x4 WorldToClip;

    // Which way the right side and the top of a sprite point, for each SpriteFacing.
    float4 RightOf[3];
    float4 UpOf[3];

    // Which way the right side of the player's picture points on the ground.
    float4 RightOfViewer;
};

#include "PartOfFigure.hlsli"

struct SpriteInput
{
    // These come from SpriteInstance.cs, in the same order.
    float3 Center : TEXCOORD0;
    float Rotation : TEXCOORD1;
    float2 Size : TEXCOORD2;
    float4 TextureArea : TEXCOORD3;
    float4 Tint : TEXCOORD4;
    uint Facing : TEXCOORD5;
    float4 Part : TEXCOORD6; // From PartOfFigure.cs, in the same order.
#ifdef HAS_GLOW
    float2 Glow : TEXCOORD7; // From Glow.cs, in the same order.
#endif
    uint CornerNumber : SV_VertexID;
};

struct SpriteCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    nointerpolation float4 TextureArea : TEXCOORD1;
    float4 Tint : TEXCOORD2;
#ifdef HAS_HAZE
    float3 WorldPosition : TEXCOORD3;
#endif
#ifdef HAS_GLOW
    nointerpolation float2 Glow : TEXCOORD4;
#endif
#ifdef HAS_LIGHT
    nointerpolation float4 NormalAndHalfWidth : TEXCOORD5;
#endif
    float4 Position : SV_Position;
};

#ifdef HAS_LIGHT
static const uint TowardCamera = 1;

// Gives which way the visible side of a sprite looks. One that faces the front can be seen from behind.
float3 FindNormal(uint facing)
{
    float3 normal = cross(RightOf[facing].xyz, UpOf[facing].xyz);
    float3 towardViewer = cross(RightOf[TowardCamera].xyz, UpOf[TowardCamera].xyz);
    return dot(normal, towardViewer) < 0.0 ? -normal : normal;
}

#endif
SpriteCorner main(SpriteInput input)
{
    // The four corners in the order of a triangle strip: bottom left, bottom right, top left, top right.
    float2 corner = float2(input.CornerNumber & 1, input.CornerNumber >> 1);
    float2 offset = (corner - 0.5) * input.Size;
    float3 position = PlaceOnFigure(input.Center, TurnOnSprite(offset, input.Rotation), input.Facing, input.Part.xy, input.Part.w);

    SpriteCorner output;
    output.Position = mul(WorldToClip, float4(position, 1.0));

    // Y points up in the world and down in a texture.
    output.TextureCoordinates = lerp(input.TextureArea.xy, input.TextureArea.zw, float2(corner.x, 1.0 - corner.y));
    output.TextureArea = input.TextureArea;
    output.Tint = float4(input.Tint.rgb * input.Tint.a, input.Tint.a);
#ifdef HAS_HAZE
    output.WorldPosition = position;
#endif
#ifdef HAS_GLOW
    output.Glow = input.Glow;
#endif
#ifdef HAS_LIGHT
    output.NormalAndHalfWidth = float4(FindNormal(input.Facing), input.Part.z > 0.0 ? input.Part.z : abs(input.Size.x) * 0.5);
#endif
    return output;
}
