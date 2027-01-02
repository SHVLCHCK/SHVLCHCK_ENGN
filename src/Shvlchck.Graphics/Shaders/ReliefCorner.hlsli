// What Relief.vert.hlsl tells Relief.frag.hlsl.

struct ReliefCorner
{
    float4 PlaceAndBand : TEXCOORD0; // The way from the middle in units, and how far it is from the middle of the band of light, in widths.
    float3 ToViewer : TEXCOORD1;
    float3 ToLight : TEXCOORD2;
    nointerpolation float4 Form : TEXCOORD3; // Half the width and height, the corners, and how wide a frame is.
    nointerpolation float4 Edge : TEXCOORD4; // How steep the edge is, how wide it is, how far light and shadow reach, and a number from 0 to 1.
    nointerpolation float4 SignArea : TEXCOORD5;
    nointerpolation float4 Pattern : TEXCOORD6; // The size, how deep it is, how much it glows, and the time.
    nointerpolation float4 Shine : TEXCOORD7; // How polished it is, how much it shimmers, how bright its light is, and the soft light around that.
    nointerpolation float4 Color : TEXCOORD8;
    nointerpolation float4 SecondColor : TEXCOORD9;
    nointerpolation float3 GlowColor : TEXCOORD10;
    nointerpolation float4 BandColor : TEXCOORD11; // And how strong the band is.
    nointerpolation uint4 Kinds : TEXCOORD12; // The shape, the material, the pattern, and how much one sees of it.
    float4 Position : SV_Position;
};
