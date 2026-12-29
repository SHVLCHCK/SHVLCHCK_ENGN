// What Painting.vert.hlsl gives to Painting.frag.hlsl for each corner of something that is painted by a formula.

struct PaintingCorner
{
#ifndef ON_SURFACE
    // Inside the pattern: from -1 to 1 to the right and up. A band goes from 0 to 1 along its way instead. On a surface, each pixel finds it.
    float2 Place : TEXCOORD0;
#endif
    float3 WorldPosition : TEXCOORD1;
    float DistanceFromCamera : TEXCOORD2; // Straight along the view, or 0 for a flat one.

    // These are the same for all corners. PaintingInstance.cs explains them.
    nointerpolation float4 Numbers : TEXCOORD3; // The pattern, the seconds, the number for chance and the softness.
    nointerpolation float4 Blocks : TEXCOORD4; // Half the size, the size of a pixel of the art, and the number of color steps.
    nointerpolation float4 BlockStart : TEXCOORD5; // Where the blocks begin, seen from the center, and the number of the first one.
    nointerpolation float4 Look : TEXCOORD6; // The heat, how worn it is, the detail, and the width of the outline.
    nointerpolation float4 Shine : TEXCOORD7; // The brightness, the halo, whether edges are hard, and how much it hides what is behind.
    nointerpolation float4 Color : TEXCOORD8;
    nointerpolation float4 GlowColor : TEXCOORD9;
    nointerpolation float4 HotColor : TEXCOORD10;
    nointerpolation float Turned : TEXCOORD11; // How far the pattern is turned, in radians.
#ifdef ON_SURFACE
    nointerpolation float3 Eye : TEXCOORD12; // Where the viewer is.
    nointerpolation float4 Surface : TEXCOORD13; // Which way the surface looks, and how far the mark is turned on it.
#elif defined(HAS_LIGHT)
    float3 LampLight : TEXCOORD12;
    nointerpolation float3 Right : TEXCOORD13;
    nointerpolation float3 Up : TEXCOORD14;
#endif
    float4 Position : SV_Position;
};
