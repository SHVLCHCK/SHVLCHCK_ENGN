// Draws how far away the solid parts of a sprite are. Sprite.vert.hlsl places its corners.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

#include "Distance.hlsli"

Texture2D<float4> SheetTexture : register(t0, space2);
SamplerState SheetSampler : register(s0, space2);

struct SpriteCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    nointerpolation float4 TextureArea : TEXCOORD1;
    float4 Tint : TEXCOORD2;
    float4 Position : SV_Position;
};

float main(SpriteCorner input) : SV_Target0
{
    // Stays half a pixel inside the region, as in Sprite.frag.hlsl.
    float2 sheetSize;
    SheetTexture.GetDimensions(sheetSize.x, sheetSize.y);
    float2 halfPixel = 0.5 / sheetSize;
    float2 coordinates = clamp(
        input.TextureCoordinates,
        input.TextureArea.xy + halfPixel,
        input.TextureArea.zw - halfPixel);

    // A pixel has one distance, so it belongs either to the sprite or to what is behind it.
    clip((SheetTexture.Sample(SheetSampler, coordinates).a * input.Tint.a) - 0.5);
    return FindDistance(input.Position.z);
}
