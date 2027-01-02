// Colors one pixel of a sprite that is turned in any direction or has sharp edges, such as a letter on a card.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

#include "ColorScale.hlsli"

Texture2D<float4> SheetTexture : register(t0, space2);
SamplerState SheetSampler : register(s0, space2);

struct FreeSpriteCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    nointerpolation float4 TextureArea : TEXCOORD1;
    nointerpolation float4 Tint : TEXCOORD2; // Scaled by its alpha.
    nointerpolation float4 Outline : TEXCOORD3; // Scaled by its alpha.
    nointerpolation float2 Edge : TEXCOORD4; // How far the distances reach, and how wide the outline is, in pixels of the texture.
    nointerpolation float2 Glow : TEXCOORD5; // How bright the sprite is by itself, and how strong its halo is.
};

float4 FindColor(FreeSpriteCorner input)
{
    float2 sheetSize;
    SheetTexture.GetDimensions(sheetSize.x, sheetSize.y);
    float2 halfPixel = 0.5 / sheetSize;
    float2 coordinates = clamp(input.TextureCoordinates, input.TextureArea.xy + halfPixel, input.TextureArea.zw - halfPixel);
    float4 color = SheetTexture.Sample(SheetSampler, coordinates);

    if (input.Edge.x <= 0.0)
    {
        return color * input.Tint;
    }

    // One pixel of the screen covers this many pixels of the texture. Their distances say how much of it is inside the shape.
    float2 aside = ddx(input.TextureCoordinates * sheetSize);
    float2 down = ddy(input.TextureCoordinates * sheetSize);
    float covered = max(sqrt(abs((aside.x * down.y) - (aside.y * down.x))), 0.0001);
    float inside = (color.a - 0.5) * 2.0 * input.Edge.x;
    float shape = saturate((inside / covered) + 0.5);
    float whole = input.Edge.y > 0.0 ? saturate(((inside + input.Edge.y) / covered) + 0.5) : shape;
    return (input.Tint * shape) + (input.Outline * (whole - shape));
}

#ifdef FINDS_WHAT_SHINES

struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(FreeSpriteCorner input)
{
    float4 color = FindColor(input);
    float4 light = ToLight(color);
    OwnLight output;
#ifdef HAS_BRIGHT_LIGHT
    output.OwnColor = float4(light.rgb * input.Glow.x, light.a);
    output.Halo = float4(light.rgb * (max(input.Glow.x, 1.0) * input.Glow.y), light.a);
#else
    output.OwnColor = float4(color.rgb * input.Glow.x, color.a);
    output.Halo = float4(light.rgb * input.Glow.y, color.a);
#endif
    return output;
}

#else

float4 main(FreeSpriteCorner input) : SV_Target0
{
    float4 color = FindColor(input);
#ifdef HAS_BRIGHT_LIGHT
    float4 light = ToLight(color);
    return float4(light.rgb * max(input.Glow.x, 1.0), light.a);
#else
    return color;
#endif
}

#endif
