// What fog and beams of light in the air need to know about the picture, for all passes that make them.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

// How far away the solid things are, straight along the view.
Texture2D<float> Distances : register(t0, space2);
SamplerState DistancesSampler : register(s0, space2);

cbuffer Air : register(b0, space3)
{
    // These come from AirUniforms.cs, in the same order.
    float4x4 WorldToShadow;
    float3 Eye;
    float FogTop;
    float3 Forward;
    float FogFadeHeight;
    float3 ToRightEdge; // What the way of the view gains from the middle to the right edge of the picture.
    float FogHalvings; // How often each unit of the way through dense fog halves a color.
    float3 ToTopEdge;
    float FogStrength;
    float3 FogColor;
    float FogLumps;
    float2 FogOffset;
    float LumpsPerUnit;
    float WaterHeight; // The Y of the water that hides the distances below it.
    float2 WaterLow; // The corners of that water along X and Z. Without water, there is nothing between them.
    float2 WaterHigh;
    float3 TowardLight;
    float BeamReach;
    float3 BeamLight; // On the linear scale, and 0 without beams.
    float BeamTowardLight;
    float2 PictureSize;
    float BeamDust;
    float DustSeconds;
    float IsLinear; // 1 when the world is on the linear scale.
    float IsOwnColors; // 1 for the picture of what shines by itself, from which fog only takes away.
    float2 UnusedByAir;
#ifdef HAS_MEMORY
    MemoryNow Memory;
#endif
};

// Farther than this, everything counts as equally far away.
static const float Farthest = 20000.0;

struct ViewWay
{
    float3 Direction;
    float Length;
};

float ReadDistance(int2 pixel)
{
    return Distances.SampleLevel(DistancesSampler, (clamp(pixel, 0, int2(PictureSize) - 1) + 0.5) / PictureSize, 0.0);
}

// Gives the way from the viewer to the first solid thing or to the water at a pixel of the whole picture.
ViewWay FindWay(int2 pixel)
{
    float2 place = ((pixel + 0.5) / PictureSize * 2.0) - 1.0;
    float3 perDistance = Forward + (ToRightEdge * place.x) - (ToTopEdge * place.y);
    float perUnit = length(perDistance);
    ViewWay way;
    way.Direction = perDistance / perUnit;
    way.Length = min(ReadDistance(pixel) * perUnit, Farthest);

    if (way.Direction.y < 0.0)
    {
        float toWater = (WaterHeight - Eye.y) / way.Direction.y;
        float2 found = Eye.xz + (way.Direction.xz * toWater);

        if (toWater > 0.0 && all(found > WaterLow) && all(found < WaterHigh))
        {
            way.Length = min(way.Length, toWater);
        }
    }

    return way;
}
