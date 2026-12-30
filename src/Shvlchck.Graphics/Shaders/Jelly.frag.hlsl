// Draws a sprite that is stretched, leans and bends, while its foot stays where it is.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#include "ColorScale.hlsli"

Texture2D<float4> SheetTexture : register(t0, space2);
SamplerState SheetSampler : register(s0, space2);

cbuffer JellyNumbers : register(b2, space3)
{
    // These come from JellyUniforms in FlatUniforms.cs, in the same order.
    float4 TextureArea;
    float4 Tint;
    float4 Foot; // The middle of the foot, the width and the height. Below 0, they mirror the sprite.
    float4 Wobble; // The stretch, the lean and the bend, and 1 for whole pixels.
    float4 PixelsAndGlow; // The size of a pixel of the art, how bright it is by itself, and how strong its halo is.
};

static const float Pi = 3.14159265;

// Gives where on the sprite a place in the world is, from its lower left corner to its upper right one, or a number outside 0 to 1.
float2 FindOnSprite(float2 world)
{
    float2 size = abs(Foot.zw);
    float2 pixel = PixelsAndGlow.xy;
    bool isWhole = Wobble.w > 0.5;
    float2 corner = float2(Foot.x - (size.x * 0.5), Foot.y);
    float2 from = world - corner;

    // The pixels of the art begin at the corner of the sprite, so at rest each of them is exactly where the sprite has it.
    from = isWhole ? (floor((from / pixel) + 0.0005) + 0.5) * pixel : from;
    float tall = size.y * (1.0 + Wobble.x);
    tall = isWhole ? max(round(tall / pixel.y), 1.0) * pixel.y : tall;
    float up = from.y / tall;

    if (up < 0.0 || up >= 1.0)
    {
        return -1.0;
    }

    // What gets lower gets wider, most of all near its foot, so it keeps about the same amount of jelly.
    float wider = lerp(1.0 / (1.0 + Wobble.x), 1.0, 0.25 * up);
    wider = isWhole ? max(round(size.x * wider / pixel.x), 1.0) * pixel.x / size.x : wider;
    float aside = size.y * ((Wobble.y * up * sqrt(up)) + (Wobble.z * sin(up * Pi) * up));
    aside = isWhole ? round(aside / pixel.x) * pixel.x : aside;

    // An odd difference of pixels has no middle, so the left side gets the one more.
    float left = size.x * (1.0 - wider) * 0.5;
    left = isWhole ? floor((left / pixel.x) + 0.001) * pixel.x : left;
    float2 onSprite = float2((from.x - aside - left) / (size.x * wider), up);
    return onSprite.x < 0.0 || onSprite.x >= 1.0 ? -1.0 : onSprite;
}

float4 FindColor(float2 world)
{
    float2 onSprite = FindOnSprite(world);
    float2 sheetSize;
    SheetTexture.GetDimensions(sheetSize.x, sheetSize.y);

    if (Wobble.w > 0.5)
    {
        // The middle of a whole pixel of the art, so that none is ever cut or mixed.
        float2 count = max(round(abs(TextureArea.zw - TextureArea.xy) * sheetSize), 1.0);
        onSprite = onSprite.x < 0.0 ? onSprite : (floor(onSprite * count) + 0.5) / count;
    }

    float2 part = float2(Foot.z < 0.0 ? 1.0 - onSprite.x : onSprite.x, Foot.w < 0.0 ? onSprite.y : 1.0 - onSprite.y);
    float2 halfPixel = 0.5 / sheetSize;
    float2 coordinates = clamp(lerp(TextureArea.xy, TextureArea.zw, part), TextureArea.xy + halfPixel, TextureArea.zw - halfPixel);
    float4 color = SheetTexture.SampleLevel(SheetSampler, coordinates, 0.0) * Tint;
    return onSprite.x < 0.0 ? 0.0 : color;
}

#ifdef FINDS_WHAT_SHINES

struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(float2 world : TEXCOORD0)
{
    float4 color = FindColor(world);
    float4 light = ToLight(color);
    OwnLight output;
#ifdef HAS_BRIGHT_LIGHT
    output.OwnColor = float4(light.rgb * PixelsAndGlow.z, light.a);
    output.Halo = float4(light.rgb * (max(PixelsAndGlow.z, 1.0) * PixelsAndGlow.w), light.a);
#else
    output.OwnColor = float4(color.rgb * PixelsAndGlow.z, color.a);
    output.Halo = float4(light.rgb * PixelsAndGlow.w, color.a);
#endif
    return output;
}

#else

float4 main(float2 world : TEXCOORD0) : SV_Target0
{
    float4 color = FindColor(world);
#ifdef HAS_BRIGHT_LIGHT
    float4 light = ToLight(color);
    return float4(light.rgb * max(PixelsAndGlow.z, 1.0), light.a);
#else
    return color;
#endif
}

#endif
