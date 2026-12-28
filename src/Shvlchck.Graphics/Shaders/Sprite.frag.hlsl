// Colors one pixel of a sprite. Textures and tints are premultiplied, which means the color is already scaled by alpha.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

Texture2D<float4> SheetTexture : register(t0, space2);
SamplerState SheetSampler : register(s0, space2);

#ifdef HAS_HAZE
#include "Haze.hlsli"
#endif

struct SpriteCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    nointerpolation float4 TextureArea : TEXCOORD1;
    float4 Tint : TEXCOORD2;
#if defined(HAS_HAZE) || defined(HAS_LIGHT)
    float3 WorldPosition : TEXCOORD3;
#endif
#ifdef HAS_GLOW
    nointerpolation float2 Glow : TEXCOORD4; // How bright the sprite is by itself, and how strong its halo is.
#endif
#ifdef HAS_LIGHT
    nointerpolation float4 NormalAndHalfWidth : TEXCOORD5; // Which way the visible side looks.
#endif
};

float4 FindColor(SpriteCorner input)
{
    // Stays half a pixel inside the region, so that smoothing never picks up a neighbor on the same sheet.
    float2 sheetSize;
    SheetTexture.GetDimensions(sheetSize.x, sheetSize.y);
    float2 halfPixel = 0.5 / sheetSize;
    float2 coordinates = clamp(
        input.TextureCoordinates,
        input.TextureArea.xy + halfPixel,
        input.TextureArea.zw - halfPixel);

    float4 color = SheetTexture.Sample(SheetSampler, coordinates) * input.Tint;

#if defined(HAS_HAZE) && !defined(HAS_BRIGHT_LIGHT) && !defined(HAS_LIGHT)
    color.rgb = AddHaze(color.rgb, color.a, input.WorldPosition);
#endif

    return color;
}

#if defined(HAS_LIGHT)

#include "LitSprite.hlsli"

#elif defined(HAS_BRIGHT_LIGHT)

#include "BrightSprite.hlsli"

#elif defined(HAS_GLOW)

#include "ColorScale.hlsli"

// What does not shine still covers what is behind it, because the alpha stays the same.
struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(SpriteCorner input)
{
    float4 color = FindColor(input);

    // The color must not be scaled by its alpha while it moves to the linear scale. The small number prevents a division by 0.
    float3 light = ToLinear(color.rgb / max(color.a, 0.0001)) * color.a;

    OwnLight output;
    output.OwnColor = float4(color.rgb * input.Glow.x, color.a);
    output.Halo = float4(light * input.Glow.y, color.a);
    return output;
}

#else

float4 main(SpriteCorner input) : SV_Target0
{
    return FindColor(input);
}

#endif
