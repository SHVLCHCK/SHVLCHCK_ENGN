// Colors one pixel of glass: the bent picture behind it in the color of the glass, and what the surface mirrors on top of that. All of it is
// worked out on the linear scale.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> MeshTexture : register(t0, space2);
SamplerState MeshSampler : register(s0, space2);

#define HAS_LAMPS
#include "WorldLighting.hlsli"
#include "ColorScale.hlsli"
#include "Haze.hlsli"
#include "BrightMeshCorner.hlsli"
#include "MaterialNumbers.hlsli"
#include "MaterialPatterns.hlsli"
#include "MirroredSurroundings.hlsli"
#include "MaterialLight.hlsli"
#include "MaterialSurface.hlsli"

// Everything that was drawn before the glass.
Texture2D<float4> PictureBehind : register(t3, space2);
SamplerState PictureSampler : register(s3, space2);

// How far away the solid things are, straight along the view.
Texture2D<float> Distances : register(t4, space2);
SamplerState DistancesSampler : register(s4, space2);

// Light is mirrored where it goes into the glass and where it comes out again, which is nearly twice as much.
static const float MirroredByGlass = 0.077;

struct WayThroughGlass
{
    float3 End; // Where the light comes out on the far side.
    float3 Direction; // Where it goes from there.
    float Length;
};

float2 FindPictureSize()
{
    return float2(PictureWidth, PictureHeight);
}

float2 FindPixel(float3 position)
{
    float3 way = position - Viewer;
    float distance = max(dot(way, Forward), 0.0001);
    float2 place = float2(
        dot(way, ToRightEdge) / dot(ToRightEdge, ToRightEdge),
        -dot(way, ToTopEdge) / dot(ToTopEdge, ToTopEdge)) / distance;
    return (place + 1.0) * 0.5 * FindPictureSize();
}

float FindSolidDistance(float2 pixel)
{
    int2 place = clamp(int2(pixel), int2(0, 0), int2(FindPictureSize()) - 1);
    return Distances.Load(int3(place, 0));
}

float3 ReadPictureBehind(float2 pixel)
{
    float3 color = PictureBehind.SampleLevel(PictureSampler, pixel / FindPictureSize(), 0.0).rgb;
#ifdef HAS_BRIGHT_LIGHT
    return color;
#else
    return ToLinear(color);
#endif
}

// Gives how much the surface curves there, in turns per unit. A ball has one divided by its radius, and a pane has 0.
float FindCurving(float3 position, float3 normal)
{
    float3 turnX = ddx(normal);
    float3 turnY = ddy(normal);
    float3 stepX = ddx(position);
    float3 stepY = ddy(position);
    return sqrt((dot(turnX, turnX) + dot(turnY, turnY)) / max(dot(stepX, stepX) + dot(stepY, stepY), 0.0000000001));
}

// Follows the light through the glass. Only the front is known, so the far side is guessed: a thing that curves as much as a ball of its
// thickness is a ball, and anything else is a pane whose two sides are parallel.
WayThroughGlass FollowThroughGlass(Surface surface, float3 position)
{
    float3 view = -surface.ToViewer;
    float3 inside = refract(view, surface.Normal, 1.0 / Slowing);
    float curving = FindCurving(position, surface.Smooth);
    float straight = max(dot(-inside, surface.Smooth), 0.1);
    float likeBall = smoothstep(0.6, 1.6, curving * Thickness);
    float lengthInPane = Thickness / max(straight, 0.35);
    float lengthInBall = 2.0 * straight / max(curving, 0.0001);

    WayThroughGlass result;
    result.Length = lerp(lengthInPane, min(lengthInBall, Thickness * 1.5), likeBall);
    result.End = position + (inside * result.Length);
    float3 farSide = normalize(lerp(-surface.Smooth, normalize(surface.Smooth + (inside * (lengthInBall * curving))), likeBall));
    float3 outside = refract(inside, -farSide, Slowing);
    result.Direction = dot(outside, outside) > 0.0 ? normalize(outside) : inside;
    return result;
}

// Gives how far a place on the way of the light is behind what the picture shows there. It is below 0 in front of that.
float FindDepthBehind(WayThroughGlass way, float walked)
{
    float3 place = way.End + (way.Direction * walked);
    return dot(place - Viewer, Forward) - FindSolidDistance(FindPixel(place));
}

// Walks along the light in ever longer steps, until it goes into something that the picture shows. Gives how far that is.
float FindWayToThingBehind(WayThroughGlass way, float distanceOfGlass)
{
    static const int Steps = 20;
    static const int StepsBack = 6;
    static const float FarAway = 100000.0;
    float straight = dot(way.Direction, Forward);
    float before = 0.0;
    float walked = max(Thickness * 0.25, 0.02);

    if (straight <= 0.02)
    {
        return FarAway;
    }

    // The glass is only guessed, so its far side can be inside of what it stands on. Then that is seen.
    float solidDistance = FindSolidDistance(FindPixel(way.End));

    if (solidDistance > distanceOfGlass && solidDistance < dot(way.End - Viewer, Forward))
    {
        return 0.0;
    }

    for (int index = 0; index < Steps; index++)
    {
        float2 pixel = FindPixel(way.End + (way.Direction * walked));

        if (any(pixel < 0.0) || any(pixel >= FindPictureSize()))
        {
            return walked;
        }

        float depth = FindDepthBehind(way, walked);

        // When it is much too far behind, the light went past the back of a thing and did not hit it.
        if (depth > 0.0 && depth < ((walked - before) * straight * 1.5) + 0.05)
        {
            for (int back = 0; back < StepsBack; back++)
            {
                float middle = (before + walked) * 0.5;
                bool isBehind = FindDepthBehind(way, middle) > 0.0;
                walked = isBehind ? middle : walked;
                before = isBehind ? before : middle;
            }

            return walked;
        }

        before = walked;
        walked *= 1.4;
    }

    return FarAway;
}

// Gives how much of what is seen through the glass can come from the picture behind it. Where a lens turns the light far away from the view, the
// picture shows only the wrong sides of things. The surroundings, if there are any, know more about that.
float FindShareOfPicture(float3 view, float3 direction)
{
    return HasSurroundings > 0.0 ? smoothstep(0.8, 0.94, dot(view, direction)) : 1.0;
}

// Gives the light that comes to the far side of the glass from a direction. What the picture does not show comes from the surroundings.
float3 FindLightBehind(float3 from, float3 direction, float wayToThing, float distanceOfGlass, float roughness, float shareOfPicture)
{
    float3 place = from + (direction * wayToThing);
    float2 pixel = FindPixel(place);
    float2 fromEdge = min(pixel, FindPictureSize() - pixel) / FindPictureSize();
    float onPicture = shareOfPicture * smoothstep(0.0, 0.06, min(fromEdge.x, fromEdge.y)) * smoothstep(0.02, 0.2, dot(direction, Forward));

    // Something in front of the glass is not behind it.
    onPicture *= FindSolidDistance(pixel) > distanceOfGlass ? 1.0 : 0.0;
    float3 around = onPicture < 1.0 ? FindSurroundings(from, direction, roughness) : 0.0;
    return onPicture > 0.0 ? lerp(around, ReadPictureBehind(pixel), onPicture) : around;
}

// Rough glass shows a mix of what is around the place that clear glass would show.
float3 FindPictureThroughGlass(Surface surface, float3 position, float2 pixel, out float lengthInGlass)
{
    static const int Places = 16;
    WayThroughGlass way = FollowThroughGlass(surface, position);
    lengthInGlass = way.Length;
    float share = FindShareOfPicture(-surface.ToViewer, way.Direction);
    float distance = dot(position - Viewer, Forward);
    float wayToThing = share > 0.0 ? FindWayToThingBehind(way, distance) : 1.0;
    float roughness = sqrt(surface.SpreadAlong);

    if (surface.SpreadAlong < 0.004)
    {
        return FindLightBehind(way.End, way.Direction, wayToThing, distance, 0.0, share);
    }

    float3 other = abs(way.Direction.y) < 0.9 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
    float3 right = normalize(cross(other, way.Direction));
    float3 up = cross(way.Direction, right);
    float turn = FindChances(int3(int2(pixel), 0)).x * 6.2832;
    float3 sum = 0.0;

    for (int index = 0; index < Places; index++)
    {
        float angle = turn + (index * 2.39996);
        float away = sqrt((index + 0.5) / Places) * surface.SpreadAlong * 0.8;
        float3 direction = normalize(way.Direction + (((right * cos(angle)) + (up * sin(angle))) * away));
        sum += FindLightBehind(way.End, direction, wayToThing, distance, roughness, share);
    }

    return sum / Places;
}

float4 main(BrightMeshCorner input) : SV_Target0
{
    float4 texel = MeshTexture.Sample(MeshSampler, input.TextureCoordinates) * input.Color;
    float3 textureColor = ToLinear(texel.rgb / max(texel.a, 0.0001));
    float3 position = input.WorldPosition;
    float3 normal = normalize(input.Normal);
    Covering covering = FindCovering(position, normal);
    Surface surface = CreateSurface(covering, textureColor, position, normal);
    float3 color = surface.Dull;
    surface.Dull = color * (1.0 - Clearness);
    surface.Mirrored = max(surface.Mirrored, MirroredByGlass);

    float2 pixel = FindPixel(position);
    float lengthInGlass;
    float3 behind = FindPictureThroughGlass(surface, position, pixel, lengthInGlass);
    float getsThrough = Clearness * FindMirroredParts(surface).Dull;
    behind *= pow(max(color, 0.0001), lengthInGlass / Thickness) * getsThrough;

    // What is behind the glass has its haze already.
    float3 own = FindLightOfSurface(surface, position) + FindPatternGlow(covering.Average) + (color * input.OwnLight.x);
#ifdef HAS_BRIGHT_LIGHT
    float hazeShare = FindHazeShare(position) * input.OwnLight.y;
    float3 result = lerp(own, HazeColor * (1.0 - getsThrough), hazeShare) + behind;
    return float4(lerp(ReadPictureBehind(pixel), result, texel.a), 1.0);
#else
    float3 shown = FromLinear(saturate(own + behind));
    shown = lerp(shown, AddHaze(shown, 1.0, position), input.OwnLight.y * (1.0 - getsThrough));
    return float4(lerp(FromLinear(saturate(ReadPictureBehind(pixel))), shown, texel.a), 1.0);
#endif
}
