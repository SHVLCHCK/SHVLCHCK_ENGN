// What a weather does to a mesh: how wet and how white a place is, and what the puddles there mirror.
// It needs MaterialNumbers.hlsli and MirroredSurroundings.hlsli, and FindVisibleWaves from MaterialPatterns.hlsli.

Texture2D<float> RoofPicture : register(t3, space2);
SamplerState RoofSampler : register(s3, space2);

// The world as puddles mirror it, with left and right swapped.
Texture2D<float4> PuddleMirror : register(t4, space2);
SamplerState PuddleMirrorSampler : register(s4, space2);

#include "OpenSky.hlsli"
#include "RainRings.hlsli"

// Real water mirrors less from straight above, and nobody would see that something stands there.
static const float ColorBelowPuddle = 0.6;
static const float MirroredByPuddle = 0.07;

// On ground steeper than about five degrees, water runs away.
static const float LeastFlat = 0.994;

// These belong to the pixel that is worked out.
static float2 PixelHere = 0.0;
static float WetnessHere = 0.0;
static float PuddleHere = 0.0;
static float LostRingsHere = 0.0;
static float3 RingsHere = 0.0;

struct Weathered
{
    float Wet;
    float Snow;
    float Puddle;
    float3 Rings; // How steep the water in puddles is.
    float LostRings;
    float SnowShade; // Snow is not equally bright everywhere.
    float3 SnowSlope; // How steep it is.
};

// Gives where water stands on flat ground. It begins in the lowest places, which get larger.
float FindPuddleOf(float2 place, float wet, float low, float footprint)
{
    float hollows = FindVisibleWaves(float3(place * 0.31, 6.5), footprint * 0.31) + (0.4 * FindVisibleWaves(float3(place * 1.1, 2.5), footprint * 1.1));
    float full = lerp(0.42, -0.36, Weather.Puddles);
    float edge = lerp(0.8, full, smoothstep(0.35, 1.0, wet)) - (0.05 * low);
    return smoothstep(edge, edge + 0.09, hollows) * step(0.0001, Weather.Puddles);
}

// Gives how much snow lies at a place. It covers what faces up, and begins in patches.
float FindSnowOf(float3 position, float up, float low, float footprint, out float shade, out float3 slope)
{
    float waves = FindVisibleWaves(position * 0.8, footprint * 0.8) + (0.5 * FindVisibleWaves(position * 2.9, footprint * 2.9));
    float needed = 0.55 + (saturate(1.0 - up) * 1.4) + (0.75 * waves) - (0.22 * low);
    float softness = 0.12 + (0.1 * saturate(footprint * 2.0));
    shade = 0.93 + (0.09 * waves);

    // The wind makes low and soft hills. The neighbors of the pixel say how steep they are.
    float3 alongX = ddx(position);
    float3 alongY = ddy(position);
    slope = ((alongX * ddx(waves) / max(dot(alongX, alongX), 0.0000001)) + (alongY * ddy(waves) / max(dot(alongY, alongY), 0.0000001))) * 0.1;
    slope /= 1.0 + length(slope);
    return smoothstep(needed - softness, needed + softness, Weather.Cover * 1.5) * saturate(Weather.Cover * 6.0);
}

Weathered FindWeathered(float3 position, float3 normal, float low)
{
    float footprint = max(length(ddx(position)), length(ddy(position)));
#ifdef HAS_MARKS
    // A world without a weather has no picture of its roofs.
    float open = Weather.Wetness > 0.0 || Weather.Cover > 0.0 ? FindOpenSky(Weather, position, normal, LooksUp) : 0.0;
#else
    float open = FindOpenSky(Weather, position, normal, LooksUp);
#endif
    float up = normal.y;

    Weathered result;
    result.SnowShade = 1.0;
    result.SnowSlope = 0.0;
    result.Snow = 0.0;
    result.Puddle = 0.0;
    result.Rings = 0.0;
    result.LostRings = 0.0;

    // Rain runs down a wall, and nothing gets to what faces down.
    result.Wet = Weather.Wetness * open * lerp(0.35, 1.0, saturate((up * 1.6) + 0.35)) * saturate((up * 4.0) + 1.6);

    if (Weather.Cover > 0.0)
    {
        result.Snow = FindSnowOf(position, up, low, footprint, result.SnowShade, result.SnowSlope) * open;
    }

    if (Weather.Wetness > 0.0 && up > LeastFlat)
    {
        result.Puddle = FindPuddleOf(position.xz, result.Wet, low, footprint) * smoothstep(LeastFlat, 0.998, up) * (1.0 - result.Snow);
    }

    if (Weather.Rain > 0.0 && result.Puddle > 0.0)
    {
        RainRings rings = FindRainRings(position.xz, Weather.Rain * open, Weather.Seconds, footprint);
        result.Rings = float3(rings.Slope.x, 0.0, rings.Slope.y);
        result.LostRings = rings.Lost;
    }

    return result;
}

float3 ReadPuddleMirror(float2 place)
{
    float3 color = PuddleMirror.SampleLevel(PuddleMirrorSampler, saturate(place), 0.0).rgb;
#ifdef HAS_BRIGHT_LIGHT
    return color;
#else
    return ToLinear(color);
#endif
}

// Gives what water on the ground mirrors: the world itself in the area of the mirror, and otherwise the surroundings.
float3 FindMirroredByWater(float3 position, float3 way, float3 normal, float spread)
{
    bool isInArea = Weather.HasMirror > 0.0 && abs(position.y - Weather.MirrorHeight) < 0.02
        && all(position.xz > Weather.MirrorArea.xy) && all(position.xz < Weather.MirrorArea.zw);

    if (!isInArea)
    {
        return FindSurroundings(position, way, sqrt(spread));
    }

    // Small bumps move what is mirrored mostly up and down, and pull bright things into long stripes.
    static const int Steps = 6;
    float2 place = float2(1.0 - (PixelHere.x / PictureWidth), PixelHere.y / PictureHeight);
    float2 aside = float2(dot(normal, normalize(ToRightEdge)) * -0.35, dot(normal.xz, normalize(Forward.xz + 0.00001)) * 0.5);
    float reach = min(sqrt(spread) * 0.42, 0.22);
    float chance = frac(sin(dot(floor(PixelHere), float2(12.9898, 78.233))) * 43758.5453) - 0.5;
    float3 sum = 0.0;
    float weights = 0.0;

    for (int index = -Steps; index <= Steps; index++)
    {
        float part = (index + (reach > 0.02 ? chance : 0.0)) / Steps;
        float weight = exp(-3.0 * part * part);
        sum += ReadPuddleMirror(place + aside + float2(0.0, part * reach)) * weight;
        weights += weight;
    }

    return sum / weights;
}
