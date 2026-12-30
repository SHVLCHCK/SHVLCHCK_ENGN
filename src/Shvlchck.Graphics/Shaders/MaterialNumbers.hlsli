// What a mesh is made of, and what all materials of a picture need to know. All colors but those of the sky are on the linear scale.
// SDL's rules for Direct3D 12: the uniform buffers of a fragment shader are in space3.

#ifdef HAS_MARKS
#include "GroundMemoryNumbers.hlsli"
#endif

cbuffer MaterialView : register(b2, space3)
{
    // These come from MaterialViewUniforms.cs, in the same order.
    float3 Viewer; // Where the viewer is. In a flat view, it is the way to them.
    float IsFlat;
    float3 SkyTop;
    float HalvingsPerDegree;
    float3 SkyHorizon;
    float HasLight;
    float3 SkyGround;
    float HasSurroundings; // 0 when things mirror only the sky.
    float3 PlaceOfSurroundings;
    float SoftestCopy;
    float3 RoomFrom;
    float HasRoom;
    float3 RoomTo;
    float Unused4;
    float3 Forward;
    float Unused5;
    float3 ToRightEdge; // What the way of the view gains from the middle to the right edge of the picture.
    float PictureWidth;
    float3 ToTopEdge;
    float PictureHeight;
#ifdef HAS_WEATHER
    WeatherNow Weather;
#endif
#ifdef HAS_MARKS
    MemoryNow Memory;
#endif
};

#ifndef HAS_NO_MATERIAL

cbuffer Material : register(b3, space3)
{
    // These come from MaterialUniforms.cs, in the same order.
    float3 MaterialColor;
    float Roughness;
    float3 PatternColor;
    float Metalness;
    float3 GlowLight;
    float Coat;
    float4 ToPatternX; // A place in the world times these three is one in the pattern.
    float4 ToPatternY;
    float4 ToPatternZ;
    float PatternNumber;
    float PatternStrength;
    float PatternSize;
    float Bumps;
    float Wetness;
    float PatternSeconds;
    float IsLit;
    float Unused6;
    float Clearness;
    float Thickness;
    float Slowing; // How much slower light is in glass than in air.
    float Unused7;
};

#endif
