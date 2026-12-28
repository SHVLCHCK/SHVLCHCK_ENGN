// Colors one pixel of something that is painted by a formula: a cloud, a glow, a ring, a star or a band.
// PaintingPatterns.hlsli has the formulas. This file cuts them into the blocks of pixel art, and adds light, haze and soft edges.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> Lumps : register(t0, space2);
SamplerState LumpsSampler : register(s0, space2);

// How far away the solid things are.
Texture2D<float> Distances : register(t2, space2);
SamplerState DistancesSampler : register(s2, space2);

#ifdef HAS_LIGHT
#include "WorldLighting.hlsli"
#endif

#include "Haze.hlsli"
#include "ColorScale.hlsli"
#include "PaintingCorner.hlsli"
#include "PaintingPatterns.hlsli"

// In a world without light, the sun stands here for everything that has a shape: a little to the right, high up and in front.
static const float3 UsualLight = float3(0.35, 0.8, 0.49);

// How bright the dark side of a cloud is without a light of the world.
static const float UsualShade = 0.62;

// Something that nearly touches the camera would fill the whole picture, so it goes away before.
static const float FadeAtCamera = 0.7;

// Gives the place in the pattern to look at. In pixel art, everything in one pixel of the art looks at its middle.
PaintingPlace FindPlace(PaintingCorner input)
{
    float2 halfSize = input.Blocks.xy;
    float blockSize = input.Blocks.z;

    PaintingPlace place;
    place.Point = input.Place;
    place.Block = 0;

    if (blockSize > 0.0)
    {
        float2 block = floor(((input.Place * halfSize) - input.BlockStart.xy) / blockSize);
        place.Point = (((block + 0.5) * blockSize) + input.BlockStart.xy) / halfSize;
        place.Block = int2(block + input.BlockStart.zw);
    }

    if (input.Turned != 0.0)
    {
        place.Point = Turn(place.Point * halfSize, -input.Turned) / halfSize;
    }

    return place;
}

// Gives how much of it is left where it meets something solid, and close to the camera.
float FindSoftness(PaintingCorner input)
{
    float softness = input.Numbers.w;

    if (softness <= 0.0)
    {
        return 1.0;
    }

    // Reading it with a sampler keeps its place on a Mac, where a texture without one would get the first free place.
    float2 pictureSize;
    Distances.GetDimensions(pictureSize.x, pictureSize.y);
    float behind = Distances.SampleLevel(DistancesSampler, input.Position.xy / pictureSize, 0.0) - input.DistanceFromCamera;
    return saturate(behind / softness) * saturate(input.DistanceFromCamera / (softness + FadeAtCamera));
}

#ifdef HAS_LIGHT

// Gives the light on a cloud, on the linear scale.
float3 FindLight(PaintingCorner input, PaintedPixel pixel)
{
    float3 toward = cross(input.Right, input.Up);
    float3 normal = (input.Right * pixel.Normal.x) + (input.Up * pixel.Normal.y) + (toward * pixel.Normal.z);
    float facing = StepLight(saturate((dot(normal, TowardLight) * 0.55) + 0.45), input);
    float arriving = FindLightThatArrives(input.WorldPosition, TowardLight, 1.0);
    float3 everywhere = AmbientLight * (0.85 + (0.3 * normal.y));
    return everywhere + (DirectLight * facing * arriving) + input.LampLight;
}

#endif

#ifdef FINDS_WHAT_SHINES
struct PaintedLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};
#endif

#ifdef FINDS_WHAT_SHINES
PaintedLight main(PaintingCorner input)
#else
float4 main(PaintingCorner input) : SV_Target0
#endif
{
    PaintedPixel pixel = Paint(FindPlace(input), input);
    pixel.Normal.xy = Turn(pixel.Normal.xy, input.Turned);
    float alpha = pixel.Alpha * FindSoftness(input);

    // Most of a rectangle around something round is empty.
    clip(alpha - 0.002);

    float brightness = max(input.Shine.x, 1.0) * pixel.Brightness;

    // What gives light hides less of what is behind it.
    float cover = alpha * lerp(1.0, input.Shine.w, pixel.OwnShare);

#ifdef HAS_BRIGHT_LIGHT
    float3 ownColor = ToLinear(pixel.OwnColor) * brightness;
#else
    float3 ownColor = pixel.OwnColor;
#endif

#ifdef FINDS_WHAT_SHINES
#ifdef HAS_BRIGHT_LIGHT
    float hazeShare = FindHazeShare(input.WorldPosition);
#else
    float hazeShare = 0.0;
    ownColor = AddHaze(ownColor, 1.0, input.WorldPosition);
#endif
    float3 own = ownColor * (pixel.OwnShare * alpha * (1.0 - hazeShare));
    PaintedLight output;
    output.OwnColor = float4(own, cover);
    output.Halo = float4(own * input.Shine.y, cover);
    return output;
#else

    float3 surface = pixel.Color;
#ifdef HAS_LIGHT
    float3 light = FindLight(input, pixel);
#ifdef HAS_BRIGHT_LIGHT
    surface = ToLinear(surface) * light;
#else
    surface = FromLinear(saturate(ToLinear(surface) * light));
#endif
#else
    float shade = lerp(UsualShade, 1.0, StepLight(saturate((dot(pixel.Normal, UsualLight) * 0.6) + 0.4), input));
    surface *= lerp(1.0, shade, pixel.HasShape);
#ifdef HAS_BRIGHT_LIGHT
    surface = ToLinear(surface);
#endif
#endif

    float3 color = lerp(surface, ownColor, pixel.OwnShare) * alpha;

#ifdef HAS_BRIGHT_LIGHT
    color = lerp(color, HazeColor * cover, FindHazeShare(input.WorldPosition));
#else
    color = AddHaze(color, cover, input.WorldPosition);
#endif
    return float4(color, cover);
#endif
}
