// Colors one pixel of the surface of water from three things: the ground that is seen through it, the world in its mirror, and the glitter
// of the lights. All of it is worked out on the linear scale.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

// Everything that was drawn before the water.
Texture2D<float4> PictureBehind : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

#define HAS_LAMPS
#include "WorldLighting.hlsli"
#include "Haze.hlsli"
#include "ColorScale.hlsli"
#include "PictureNoise.hlsli"

// The world as the water mirrors it, with left and right swapped. Without that, it is the upper half of a painted sky, see SkyMap.cs.
Texture2D<float4> Mirror : register(t2, space2);
SamplerState MirrorSampler : register(s2, space2);

// How steep the rings are, along X and along Z.
Texture2D<float2> RingSlopes : register(t3, space2);
SamplerState RingSampler : register(s3, space2);

// How far away the solid things are, straight along the view.
Texture2D<float> Distances : register(t4, space2);
SamplerState DistancesSampler : register(s4, space2);

#include "MovingWater.hlsli"
#include "Wind.hlsli"
#include "RainRings.hlsli"

static const int RippleCount = 24;

cbuffer Water : register(b2, space3)
{
    // These come from WaterUniforms.cs, in the same order.
    float3 Viewer;
    float Height; // The Y of the surface.
    float3 Forward;
    float HasLight;
    float3 ToRightEdge; // What the way of the view gains from the middle to the right edge of the picture.
    float MirrorStrength;
    float3 ToTopEdge;
    float HasMirror; // 1 for a mirror of the world. Otherwise the water mirrors only the sky: 0 for its plain colors, and 2 for a painted one.
    float3 DeepLight; // The color of deep water on the linear scale.
    float Bending;
    float3 LightHalvings; // How often each unit of the way through the water halves red, green and blue.
    float ShoreDepth;
    float3 SkyTop;
    float HalvingsPerDegree;
    float3 SkyHorizon;
    float Glitter;
    float2 PictureSize;
    float2 GustStart;
    float GustsPerUnit;
    float GustStrength;
    float HasRings;
    float RingCellSize;
    float2 RingsCorner;
    float2 RingsPerUnit;

    // For each wave: its direction with how many radians a unit has, where it starts, and how steep it is.
    float4 Ripples[RippleCount];
    WindNow LandWind;
    float Rain; // How strong the rain on it is, from 0 to 1.
    float RainSeconds;
    float2 UnusedByRain;
};

// How fast a wind is that gives the ripples the strength of their look, and how much stronger they get at most.
static const float FreshWind = 8.0;
static const float StrongestRipples = 1.6;

// What light does when it goes from air into water.
static const float AirInWater = 0.75;
static const float LeastMirrored = 0.02;

// Narrower than this, the glitter of the sun would be a hard dot that jumps from pixel to pixel.
static const float LeastSpread = 0.018;

// Brighter light would only make one pixel jump out of the glare.
static const float BrightestGlitter = 60.0;

// How far behind the water things in its mirror are at least and at most, as parts of the way to the viewer.
static const float LeastMirroredWay = 0.05;
static const float MostMirroredWay = 3.0;

#ifdef HAS_MOVING_SURFACE
// The surface has another height at each place. These two belong to the pixel that is worked out.
static float HeightHere;
static float DistanceHere; // Straight along the view.
#else
#define HeightHere Height
#endif

struct Surface
{
    float2 Slope; // How steep the water is, along X and along Z.
    float Lost; // What is too small for a pixel, as the average of the squared steepness.
};

// Gives how much stronger or weaker the ripples are, because the wind comes in gusts.
float FindGust(float2 place, float2 perPixelX, float2 perPixelY)
{
    if (LandWind.IsThere > 0.0)
    {
        float gustsInPixel = max(length(perPixelX), length(perPixelY)) * LandWind.GustsPerUnit;
        float speed = lerp(FindWindSpeed(LandWind, place), length(LandWind.Velocity), smoothstep(0.2, 0.8, gustsInPixel));
        return min(speed / FreshWind, StrongestRipples);
    }

    float2 onGusts = (place * GustsPerUnit) + GustStart;
    float lumps = (FindSoftLumps(onGusts, 3) * 0.65) + (FindSoftLumps((onGusts * 2.7) + 4.1, 4) * 0.35);

    // Far away, many gusts are in one pixel.
    float inPixel = max(length(perPixelX), length(perPixelY)) * GustsPerUnit;
    float gust = lerp(0.1, 1.5, smoothstep(0.25, 0.75, lumps));
    return lerp(1.0, lerp(gust, 0.8, smoothstep(0.2, 0.8, inPixel)), GustStrength);
}

// Adds up the ripples. A wave that turns too much from one pixel to the next would flicker. It goes over into what is lost.
Surface FindRipples(float2 place, float2 perPixelX, float2 perPixelY)
{
    float gust = FindGust(place, perPixelX, perPixelY);
    Surface surface;
    surface.Slope = 0.0;
    surface.Lost = 0.0;

    for (int index = 0; index < RippleCount; index++)
    {
        float2 direction = Ripples[index].xy;
        float turn = max(abs(dot(direction, perPixelX)), abs(dot(direction, perPixelY)));
        float kept = 1.0 - smoothstep(0.7, 2.4, turn);
        float steepness = Ripples[index].w * gust;
        surface.Slope += normalize(direction) * (steepness * kept * cos(dot(direction, place) + Ripples[index].z));

        // Also a wave that is kept has several slopes in one pixel.
        float inPixel = min(turn * turn / 12.0, 1.0);
        surface.Lost += 0.5 * steepness * steepness * (1.0 - (kept * kept * (1.0 - inPixel)));
    }

    return surface;
}

void AddRings(inout Surface surface, float2 place, float2 perPixelX, float2 perPixelY)
{
    float2 onRings = (place - RingsCorner) * RingsPerUnit;

    if (HasRings > 0.0 && all(onRings > 0.0) && all(onRings < 1.0))
    {
        float2 slope = RingSlopes.SampleLevel(RingSampler, onRings, 0.0);

        // A ring is about eight cells wide.
        float turn = max(length(perPixelX), length(perPixelY)) * 6.2832 / (8.0 * RingCellSize);
        float kept = 1.0 - smoothstep(0.7, 2.4, turn);
        surface.Slope += slope * kept;
        surface.Lost += dot(slope, slope) * (1.0 - (kept * kept));
    }
}

// Gives the way from the viewer to a place on the picture, which goes one unit straight ahead.
float3 FindWay(float2 pixel)
{
    float2 place = (pixel / PictureSize * 2.0) - 1.0;
    return Forward + (ToRightEdge * place.x) - (ToTopEdge * place.y);
}

float2 FindPixel(float3 position)
{
    float3 way = position - Viewer;
    float distance = max(dot(way, Forward), 0.0001);
    float2 place = float2(
        dot(way, ToRightEdge) / dot(ToRightEdge, ToRightEdge),
        -dot(way, ToTopEdge) / dot(ToTopEdge, ToTopEdge)) / distance;
    return (place + 1.0) * 0.5 * PictureSize;
}

// Shortens a way on the picture, so that nothing from beyond its edge is needed. Bend.frag.hlsl explains it.
float2 KeepInside(float2 way, float2 pixel)
{
    float2 most = lerp(pixel, PictureSize - pixel, step(0.0, way)) * 0.5;
    float2 share = way / max(most, 0.0001);
    float2 square = share * share;
    return way / sqrt(sqrt(1.0 + (square * square)));
}

float FindSolidDistance(float2 pixel)
{
    int2 place = clamp(int2(pixel), int2(0, 0), int2(PictureSize) - 1);
    return Distances.Load(int3(place, 0));
}

// Gives how deep below the surface the solid thing is that a pixel shows. It is below 0 for what stands in front of the water or rises out
// of it, because the way to what is deeper has to go through the surface.
float FindDepth(float2 pixel)
{
    return HeightHere - (Viewer.y + (FindWay(pixel).y * FindSolidDistance(pixel)));
}

// Gives how much water is below the surface at a pixel.
float FindThickness(float2 pixel)
{
#ifdef HAS_WAVES
    // Behind the crest of a wave there can be the sky or something that is higher than the crest. Light goes only a part of that way in water.
    float straight = (FindSolidDistance(pixel) - DistanceHere) * CrestThickness;
    float depth = FindDepth(pixel);
    return depth > 0.0 ? depth : max(straight, 0.0);
#else
    return FindDepth(pixel);
#endif
}

// The colors of a pixel next to something in front already have some of it, so its neighbors count too.
bool IsAllBelow(float2 pixel)
{
    return min(
        min(FindDepth(pixel + float2(-1.0, -1.0)), FindDepth(pixel + float2(1.0, -1.0))),
        min(FindDepth(pixel + float2(-1.0, 1.0)), FindDepth(pixel + float2(1.0, 1.0)))) > 0.0;
}

// Gives the nearest pixel that shows only what is below the water, or the same one when there is none.
float2 StepAside(float2 pixel)
{
    static const float2 Ways[4] = { float2(-1.0, 0.0), float2(1.0, 0.0), float2(0.0, -1.0), float2(0.0, 1.0) };
    float2 aside = 0.0;

    for (int index = 0; index < 4; index++)
    {
        aside -= FindDepth(pixel + Ways[index]) > 0.0 ? 0.0 : Ways[index];
    }

    return FindDepth(pixel + aside) > 0.0 ? pixel + aside : pixel;
}

float3 ReadPicture(Texture2D<float4> picture, SamplerState pictureSampler, float2 coordinates)
{
    float3 color = picture.SampleLevel(pictureSampler, coordinates, 0.0).rgb;
#ifdef HAS_BRIGHT_LIGHT
    return color;
#else
    return ToLinear(color);
#endif
}

struct Ground
{
    float3 Color;
    float3 Share; // How much of its light gets through the water.
};

#ifdef HAS_LIGHT_PATTERNS
#include "LightPatterns.hlsli"
#endif

// Looks through the water at what is below it. The more water is in between and the steeper the surface is, the more it is bent.
Ground FindGround(float2 pixel, float3 view, float3 normal)
{
    float2 clearPixel = StepAside(pixel);
    float depth = max(FindDepth(clearPixel), 0.0);
    float3 bent = refract(view, normal, AirInWater);
    float3 straight = refract(view, float3(0.0, 1.0, 0.0), AirInWater);

    // Where the water is so deep that no light comes back, bending it more makes no difference.
    float bentDepth = min(depth, 6.0 / max(LightHalvings.x, max(LightHalvings.y, LightHalvings.z)));
    float2 aside = ((bent.xz / max(-bent.y, 0.2)) - (straight.xz / max(-straight.y, 0.2))) * (bentDepth * Bending);
    float3 place = Viewer + (FindWay(clearPixel) * min(FindSolidDistance(clearPixel), 100000.0));
    float2 way = KeepInside(FindPixel(place + float3(aside.x, 0.0, aside.y)) - FindPixel(place), clearPixel);

    for (int attempt = 0; attempt < 3 && !IsAllBelow(clearPixel + way); attempt++)
    {
        way *= attempt < 2 ? 0.4 : 0.0;
    }

    float2 found = clearPixel + way;
    float wayThroughWater = max(FindThickness(found), 0.0) / max(-bent.y, 0.2);

    Ground ground;
    ground.Color = ReadPicture(PictureBehind, PictureSampler, found / PictureSize);
    ground.Share = exp2(-min(wayThroughWater, 100000.0) * LightHalvings);
#ifdef HAS_LIGHT_PATTERNS
    ground.Color *= FindLightOnGround(found);
#endif
    return ground;
}

float3 FindSky(float3 direction)
{
    if (HasMirror > 1.0)
    {
        float2 onMap = direction.xz / (1.0 + max(direction.y, 0.0));
        return Mirror.SampleLevel(MirrorSampler, (onMap * 0.5) + 0.5, 0.0).rgb;
    }

    float height = degrees(asin(saturate(direction.y)));
    return ToLinear(lerp(SkyTop, SkyHorizon, exp2(-height * HalvingsPerDegree)));
}

// Gives what the water mirrors when it is so steep at a place.
float3 FindMirrored(float3 position, float2 pixel, float3 view, float2 slope, float wayToMirrored)
{
    float3 direction = reflect(view, normalize(float3(-slope.x, 1.0, -slope.y)));

    // Light that goes down from a ripple hits the next one, and goes up from there.
    direction.y = max(abs(direction.y), 0.002);

    if (HasMirror != 1.0)
    {
        return FindSky(normalize(direction));
    }

    // In the mirror, the world is upside down below the water.
    float3 seen = position + (float3(direction.x, -direction.y, direction.z) * wayToMirrored);
#ifdef HAS_MOVING_SURFACE
    // The mirror is at one height, and the river here may be at another.
    seen.y += 2.0 * (Height - position.y);
#endif
    float2 found = pixel + KeepInside(FindPixel(seen) - pixel, pixel);
    return ReadPicture(Mirror, MirrorSampler, float2(1.0 - (found.x / PictureSize.x), found.y / PictureSize.y));
}

// Gives about how far behind the water the thing is that it mirrors. It walks along the mirrored way in ever longer steps, until that is
// behind something the player sees. What is close to the water stays nearly in its place when the water moves, such as the far shore.
float FindWayToMirrored(float3 position, float3 view, float wayToViewer)
{
    static const int Steps = 9;
    float3 mirrored = float3(view.x, max(-view.y, 0.002), view.z);
    float straight = dot(mirrored, Forward);
    float walked = wayToViewer * LeastMirroredWay;
    float most = wayToViewer * MostMirroredWay;

    if (straight <= 0.05)
    {
        return wayToViewer;
    }

    for (int index = 0; index < Steps; index++)
    {
        float3 place = position + (mirrored * walked);
        float2 pixel = FindPixel(place);

        if (any(pixel < 0.0) || any(pixel >= PictureSize))
        {
            return max(walked, wayToViewer);
        }

        float distance = dot(place - Viewer, Forward);
        float solid = FindSolidDistance(pixel);

        if (solid < distance)
        {
            return clamp(walked - ((distance - solid) / straight), wayToViewer * LeastMirroredWay, most);
        }

        walked *= 1.6;
    }

    return most;
}

// Ripples that are too small to see make the mirror softer, mostly up and down.
float3 FindSoftMirror(float3 position, float2 pixel, float3 view, Surface surface, float wayToViewer)
{
    static const int Steps = 4;
    float2 along = normalize(view.xz + 0.00001);
    float spread = sqrt(surface.Lost * 0.5);
    float wayToMirrored = FindWayToMirrored(position, view, wayToViewer);
    float3 sum = FindMirrored(position, pixel, view, surface.Slope, wayToMirrored);
    float weights = 1.0;

    if (spread < 0.0005)
    {
        return sum;
    }

    for (int index = 1; index <= Steps; index++)
    {
        float part = 2.0 * index / Steps;
        float weight = exp(-0.5 * part * part);
        float2 more = along * (spread * part);
        sum += FindMirrored(position, pixel, view, surface.Slope + more, wayToMirrored) * weight;
        sum += FindMirrored(position, pixel, view, surface.Slope - more, wayToMirrored) * weight;
        weights += 2.0 * weight;
    }

    return sum / weights;
}

// Gives how much of the light water mirrors. It is little for a look straight down, and all for one along the surface.
float FindMirroredShare(float facing)
{
    float rest = 1.0 - saturate(facing);
    float square = rest * rest;
    return LeastMirrored + ((1.0 - LeastMirrored) * square * square * rest);
}

// Gives the glitter of one light: how many of the small ripples are just so steep that they mirror it to the viewer.
float3 FindGlitter(float3 light, float3 toLight, float3 toViewer, Surface surface)
{
    float3 between = toLight + toViewer;

    if (between.y <= 0.001)
    {
        return 0.0;
    }

    float2 missing = (-between.xz / between.y) - surface.Slope;
    float squaredSpread = (surface.Lost * 0.5) + (LeastSpread * LeastSpread);
    float share = exp(-dot(missing, missing) / (2.0 * squaredSpread)) / (2.0 * squaredSpread);
    float3 middle = normalize(between);
    float squaredY = middle.y * middle.y;
    float mirrored = FindMirroredShare(dot(middle, toViewer));
    return light * (share * mirrored / (4.0 * max(toViewer.y, 0.08) * squaredY * squaredY));
}

struct ArrivingOnWater
{
    float3 Everywhere; // What makes the depth of the water shine in its color.
    float3 Glitter;
};

ArrivingOnWater FindLight(float3 position, float3 toViewer, Surface surface)
{
    ArrivingOnWater result;
    result.Everywhere = 1.0;
    result.Glitter = 0.0;

    if (HasLight == 0.0)
    {
        return result;
    }

    float3 up = float3(0.0, 1.0, 0.0);
    float facing = saturate(TowardLight.y);
    float3 direct = DirectLight * FindLightThatArrives(position, up, facing);
    result.Everywhere = AmbientLight + (direct * facing);
    result.Glitter = TowardLight.y > 0.0 ? FindGlitter(direct, TowardLight, toViewer, surface) : 0.0;

    for (int index = 0; index < int(LampCount); index++)
    {
        ArrivingLight arriving = FindArrivingLight(Lamps[index], position);
        result.Everywhere += arriving.Light * saturate(arriving.Toward.y);
        result.Glitter += arriving.Toward.y > 0.0 ? FindGlitter(arriving.Light, arriving.Toward, toViewer, surface) : 0.0;
    }

    result.Glitter = min(result.Glitter * Glitter, BrightestGlitter);
    return result;
}

float3 FindHazeLight()
{
#ifdef HAS_BRIGHT_LIGHT
    return HazeColor;
#else
    return ToLinear(HazeColor);
#endif
}

float FindHazeInFront(float wayToViewer)
{
    return min(1.0 - exp2(-max(wayToViewer - HazeStart, 0.0) * HalvingsPerUnit), MostHaze);
}

#ifdef HAS_MOVING_SURFACE
#include "Foam.hlsli"
#endif

float3 SeeFromAbove(float3 position, float2 pixel, float3 view, float wayToViewer, Surface surface)
{
    float3 normal = normalize(float3(-surface.Slope.x, 1.0, -surface.Slope.y));
    float facing = saturate(dot(-view, normal));

    // Of the ripples in a pixel, one sees mostly the sides that face the viewer.
    float mirrored = FindMirroredShare(sqrt((facing * facing) + (surface.Lost * 0.5))) * MirrorStrength;
    Ground ground = FindGround(pixel, view, normal);
    ArrivingOnWater light = FindLight(position, -view, surface);

    // The pictures behind the water and in its mirror have their haze already. Only the light from the water itself still needs it.
    float haze = FindHazeInFront(wayToViewer);
    float3 fromDepth = (1.0 - mirrored) * (1.0 - ground.Share);
    float3 own = (DeepLight * light.Everywhere * fromDepth) + light.Glitter;
    float3 color = (ground.Color * ground.Share * (1.0 - mirrored)) + (own * (1.0 - haze)) + (FindHazeLight() * fromDepth * haze);

    if (mirrored > 0.0)
    {
        color += FindSoftMirror(position, pixel, view, surface, wayToViewer) * mirrored;
    }

#ifdef HAS_WAVES
    color += FindLightThroughCrest(position, view, normal, light.Everywhere) * ((1.0 - mirrored) * (1.0 - haze));
#endif
#ifdef HAS_MOVING_SURFACE
    color = AddFoam(color, light.Everywhere, haze);
#endif
#ifdef HAS_WAVES
    color = FadeIntoHorizon(color, view, wayToViewer);
#endif

    // The shore has no line, because the water begins with nothing there.
    float shore = ShoreDepth > 0.0 ? smoothstep(0.0, ShoreDepth, FindThickness(StepAside(pixel))) : 1.0;
    return shore < 1.0 ? lerp(ReadPicture(PictureBehind, PictureSampler, pixel / PictureSize), color, shore) : color;
}

// From below, the water shows what is above it only for a steep look. For a flat one it is a mirror for the color of the depth.
float3 SeeFromBelow(float3 position, float2 pixel, float3 view, Surface surface)
{
    float3 normal = -normalize(float3(-surface.Slope.x, 1.0, -surface.Slope.y));
    float3 bent = refract(view, normal, 1.0 / AirInWater);
    float mirrored = dot(bent, bent) > 0.0 ? FindMirroredShare(dot(bent, -normal)) : 1.0;
    float2 way = KeepInside(surface.Slope * (PictureSize.y * 0.3 * Bending), pixel);
    way *= FindDepth(pixel + way) < 0.0 ? 1.0 : 0.0;
    float3 light = HasLight > 0.0 ? AmbientLight + (DirectLight * saturate(TowardLight.y)) : 1.0;
    return lerp(ReadPicture(PictureBehind, PictureSampler, (pixel + way) / PictureSize), DeepLight * light, mirrored);
}

#ifdef HAS_MOVING_SURFACE
float4 main(float3 position : TEXCOORD0, float3 moving : TEXCOORD1, float4 onPicture : SV_Position) : SV_Target0
#else
float4 main(float3 position : TEXCOORD0, float4 onPicture : SV_Position) : SV_Target0
#endif
{
    float3 toWater = position - Viewer;
    float wayToViewer = max(length(toWater), 0.0001);
    float3 view = toWater / wayToViewer;
    float2 perPixelX = ddx(position.xz);
    float2 perPixelY = ddy(position.xz);

#ifdef HAS_MOVING_SURFACE
    HeightHere = position.y;
    DistanceHere = dot(toWater, Forward);
#endif

#if defined(HAS_WAVES)
    Surface surface = FindRipples(position.xz, perPixelX, perPixelY);
    AddWaves(surface, moving.xy);
    FindFoamOfWaves(moving.xy, moving.z);
#elif defined(HAS_FLOW)
    Surface surface = FindFlowingRipples(position.xz, moving.xy, perPixelX, perPixelY);
    FindFoamOfRiver(position.xz, moving.xy, moving.z, perPixelX, perPixelY);
#else
    Surface surface = FindRipples(position.xz, perPixelX, perPixelY);
#endif
    AddRings(surface, position.xz, perPixelX, perPixelY);

    if (Rain > 0.0)
    {
        RainRings rings = FindRainRings(position.xz, Rain, RainSeconds, max(length(perPixelX), length(perPixelY)));
        surface.Slope += rings.Slope;
        surface.Lost += rings.Lost;
    }

#ifdef HAS_LIGHT_PATTERNS
    PerPixelX = perPixelX;
    PerPixelY = perPixelY;
#endif

#ifdef HAS_WAVES
    bool isAbove = IsAboveWaves > 0.0;
#else
    bool isAbove = Viewer.y >= HeightHere;
#endif

    float3 color = isAbove
        ? SeeFromAbove(position, onPicture.xy, view, wayToViewer, surface)
        : SeeFromBelow(position, onPicture.xy, view, surface);

#ifdef HAS_BRIGHT_LIGHT
    return float4(color, 1.0);
#else
    return float4(FromLinear(saturate(color)), 1.0);
#endif
}
