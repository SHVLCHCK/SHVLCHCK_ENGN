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

#ifdef ON_SURFACE

// Where the pixel is in the pattern, and the two directions of the surface. MoveToSurface finds them first of all.
static float2 PlaceOnSurface;
static float3 RightOnSurface;
static float3 UpOnSurface;

#endif

float2 GetPlace(PaintingCorner input)
{
#ifdef ON_SURFACE
    return PlaceOnSurface;
#else
    return input.Place;
#endif
}

// Gives the place in the pattern to look at. In pixel art, everything in one pixel of the art looks at its middle.
PaintingPlace FindPlace(PaintingCorner input)
{
    float2 halfSize = input.Blocks.xy;
    float blockSize = input.Blocks.z;

    PaintingPlace place;
    place.Point = GetPlace(input);
    place.Block = 0;

    if (blockSize > 0.0)
    {
        float2 block = floor(((place.Point * halfSize) - input.BlockStart.xy) / blockSize);
        place.Point = (((block + 0.5) * blockSize) + input.BlockStart.xy) / halfSize;
        place.Block = int2(block + input.BlockStart.zw);
    }

    if (input.Turned != 0.0)
    {
        place.Point = Turn(place.Point * halfSize, -input.Turned) / halfSize;
    }

    return place;
}

#ifdef ON_SURFACE

// Gives the way to the right and up on a surface, in the same way as a painting that lies on the ground or stands upright.
void FindDirectionsOnSurface(float3 normal, out float3 right, out float3 up)
{
    right = normalize(cross(abs(normal.y) < 0.9 ? float3(0.0, 1.0, 0.0) : float3(0.0, 0.0, -1.0), normal));
    up = cross(normal, right);
}

// Gives the solid place behind a pixel near this one. A painting on a surface has all its corners equally far away, so one pixel more is
// always the same step on it.
float3 FindSolidPlace(PaintingCorner input, float2 pixelsAside)
{
    float2 pictureSize;
    Distances.GetDimensions(pictureSize.x, pictureSize.y);
    float away = Distances.SampleLevel(DistancesSampler, (input.Position.xy + pixelsAside) / pictureSize, 0.0);
    float3 onPainting = input.WorldPosition + (ddx(input.WorldPosition) * pixelsAside.x) + (ddy(input.WorldPosition) * pixelsAside.y);
    return input.Eye + ((onPainting - input.Eye) * (away / input.DistanceFromCamera));
}

// Gives the step to the next pixel along a surface. At the edge of something, only one of the two neighbors lies on it.
float3 FindStep(PaintingCorner input, float3 place, float2 pixelsAside)
{
    float3 after = FindSolidPlace(input, pixelsAside) - place;
    float3 before = place - FindSolidPlace(input, -pixelsAside);
    return dot(after, after) < dot(before, before) ? after : before;
}

// Moves the pixel from the painting to the solid place behind it. Gives how much of the mark is there: nothing where that place is too far
// above or below the surface, or looks another way. So a mark never hangs over an edge.
float MoveToSurface(inout PaintingCorner input)
{
    float3 place = FindSolidPlace(input, float2(0.0, 0.0));
    float3 fromCenter = place - input.BlockStart.xyz;
    float3 normal = input.Surface.xyz;
    float away = abs(dot(fromCenter, normal)) / input.Numbers.w;

    float3 looks = cross(FindStep(input, place, float2(1.0, 0.0)), FindStep(input, place, float2(0.0, 1.0)));
    looks = normalize(looks) * (dot(looks, input.Eye - place) < 0.0 ? -1.0 : 1.0);

    float3 right;
    float3 up;
    FindDirectionsOnSurface(normal, right, up);
    PlaceOnSurface = Turn(float2(dot(fromCenter, right), dot(fromCenter, up)), -input.Surface.w) / input.Blocks.xy;
    input.WorldPosition = place;
    input.BlockStart = 0.0;
    RightOnSurface = right;
    UpOnSurface = up;

    bool isInside = all(abs(PlaceOnSurface) < 1.0);
    return isInside ? (1.0 - smoothstep(0.7, 1.0, away)) * smoothstep(0.45, 0.65, dot(looks, normal)) : 0.0;
}

#endif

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
#ifdef ON_SURFACE
    float3 right = RightOnSurface;
    float3 up = UpOnSurface;
#else
    float3 right = input.Right;
    float3 up = input.Up;
#endif
    float3 toward = cross(right, up);
    float3 normal = (right * pixel.Normal.x) + (up * pixel.Normal.y) + (toward * pixel.Normal.z);
#ifdef ON_SURFACE
    // It is a part of the surface, so it gets the same light.
    float straight = saturate(dot(normal, TowardLight));
    float shadow = FindLightThatArrives(input.WorldPosition, normal, straight);
    return AmbientLight + (DirectLight * straight * shadow) + AddUpLamps(input.WorldPosition, normal, 0.0);
#else
    float facing = StepLight(saturate((dot(normal, TowardLight) * 0.55) + 0.45), input);
    float arriving = FindLightThatArrives(input.WorldPosition, TowardLight, 1.0);
    float3 everywhere = AmbientLight * (0.85 + (0.3 * normal.y));
    return everywhere + (DirectLight * facing * arriving) + input.LampLight;
#endif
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
#ifdef ON_SURFACE
    float share = MoveToSurface(input);
    clip(share - 0.002);
#else
    float share = FindSoftness(input);
#endif

    PaintedPixel pixel = Paint(FindPlace(input), input);
    pixel.Normal.xy = Turn(pixel.Normal.xy, input.Turned);
    float alpha = pixel.Alpha * share;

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
