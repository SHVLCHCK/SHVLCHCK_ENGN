// What PatternPainting.vert.hlsl gives to PatternPainting.frag.hlsl for each corner of something with a mixed pattern.

struct PatternCorner
{
    float2 Place : TEXCOORD0; // How far it is from the center, along the sides of the rectangle. For a band, it is the place in the pattern.
    float3 WorldPosition : TEXCOORD1;
    float DistanceFromCamera : TEXCOORD2; // Straight along the view, or 1 for a flat one.
    float4 Color : TEXCOORD3; // Its color can change along a band.

    // These are the same for all corners. PatternInstance.cs explains them.
    nointerpolation float4 HotColor : TEXCOORD4;
    nointerpolation float4 Choices : TEXCOORD5; // The two forms, the packed choices, and the seconds.
    nointerpolation float4 ToPattern : TEXCOORD6;
    nointerpolation float4 Blocks : TEXCOORD7;
    nointerpolation float4 Repeats : TEXCOORD8;
    nointerpolation float4 Motion : TEXCOORD9;
    nointerpolation float4 Shape : TEXCOORD10;
    nointerpolation float4 Shine : TEXCOORD11;
    nointerpolation float4 Surroundings : TEXCOORD12;
    nointerpolation uint4 FirstHits : TEXCOORD13;
    nointerpolation uint4 LastHits : TEXCOORD14;
    nointerpolation float3 Center : TEXCOORD15;
    nointerpolation float3 Right : TEXCOORD16; // The two sides of the rectangle in the world.
    nointerpolation float3 Up : TEXCOORD17;
    nointerpolation float4 Viewer : TEXCOORD18; // Where the viewer is, and 1 for a perspective view or 0 for a flat one.
    nointerpolation float4 Forward : TEXCOORD19; // Gives how far a place of the world is away, straight along the view.
    float4 Position : SV_Position;
};
