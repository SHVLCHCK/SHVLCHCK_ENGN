// Colors one pixel of the shape of a sprite or a mesh, or of the edge around a sprite. It shines by itself, so that it is seen at night too.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

#include "ColorScale.hlsli"

Texture2D<float4> ShapeTexture : register(t0, space2);
SamplerState ShapeSampler : register(s0, space2);

#ifndef HAS_PATTERN
static const float FullTurn = 6.28318530718;
#endif
static const int Directions = 16;

struct SilhouetteCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    nointerpolation float4 TextureArea : TEXCOORD1; // The part of the texture that a sprite shows, or 0 for a mesh.
    nointerpolation float2 Step : TEXCOORD2; // The width of the edge in the texture, or 0 for the inside.
    float4 Color : TEXCOORD3;
#ifdef ON_MESH
    float3 PlaceOnMesh : TEXCOORD4;
    float3 WorldPosition : TEXCOORD5;
#endif
};

#ifdef HAS_PATTERN
#include "SilhouettePattern.hlsli"
#endif

// Gives how solid the sprite is at a place of its texture. There is nothing outside of its region.
float FindSolidness(float2 place, float4 area, float2 halfPixel)
{
    float alpha = ShapeTexture.SampleLevel(ShapeSampler, clamp(place, area.xy + halfPixel, area.zw - halfPixel), 0.0).a;
    bool isInside = all(place >= area.xy) && all(place <= area.zw);
    return isInside ? alpha : 0.0;
}

float FindSpriteAlpha(SilhouetteCorner input)
{
    float2 sheetSize;
    ShapeTexture.GetDimensions(sheetSize.x, sheetSize.y);
    float2 halfPixel = 0.5 / sheetSize;
    float own = FindSolidness(input.TextureCoordinates, input.TextureArea, halfPixel);

    if (!any(input.Step))
    {
        return own;
    }

    // The edge is wherever the sprite is near but not here. Looking half as far too keeps thin things such as a sword in one piece.
    float around = 0.0;

    for (int index = 0; index < Directions; index++)
    {
        float2 way;
        sincos(float(index) * FullTurn / float(Directions), way.y, way.x);
        around = max(around, FindSolidness(input.TextureCoordinates + (way * input.Step), input.TextureArea, halfPixel));
        around = max(around, FindSolidness(input.TextureCoordinates + (way * input.Step * 0.5), input.TextureArea, halfPixel));
    }

    return around * (1.0 - own);
}

#ifdef FINDS_WHAT_SHINES
struct ShapeLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

ShapeLight main(SilhouetteCorner input)
#else
float4 main(SilhouetteCorner input) : SV_Target0
#endif
{
    bool isSprite = any(input.TextureArea);
    float alpha = isSprite ? FindSpriteAlpha(input) : ShapeTexture.SampleLevel(ShapeSampler, input.TextureCoordinates, 0.0).a;
    alpha *= input.Color.a;
#ifdef HAS_PATTERN
    float4 pattern = FindPatternColor(input);
    alpha *= pattern.a;
    float3 plain = pattern.rgb;
#else
    float3 plain = input.Color.rgb;
#endif
    clip(alpha - 0.002);

#ifdef HAS_BRIGHT_LIGHT
    float4 color = float4(ToLinear(plain) * alpha, alpha);
#else
    float4 color = float4(plain * alpha, alpha);
#endif

#ifdef FINDS_WHAT_SHINES
    ShapeLight output;
#ifdef HAS_PATTERN
    output.OwnColor = float4(color.rgb * HotColor.a, color.a);
#else
    output.OwnColor = color;
#endif
    output.Halo = float4(0.0, 0.0, 0.0, alpha);
    return output;
#else
    return color;
#endif
}
