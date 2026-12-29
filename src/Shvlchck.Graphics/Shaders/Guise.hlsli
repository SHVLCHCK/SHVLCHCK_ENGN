// How a thing looks in a guise, for all shaders that draw one. Guise.cs explains what the guises are.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#define HAS_GUISE

#include "ColorScale.hlsli"

Texture2D<float4> ShapeTexture : register(t0, space2);
SamplerState ShapeSampler : register(s0, space2);

struct SilhouetteCorner
{
    // Some of these shaders do not read the last ones. Direct3D allows that only at the end.
#ifdef ON_MESH
    centroid float2 TextureCoordinates : TEXCOORD0;
    centroid float4 Color : TEXCOORD1;
    centroid float3 PlaceOnMesh : TEXCOORD2;
    centroid float3 WorldPosition : TEXCOORD3;
    centroid float3 Normal : TEXCOORD4;
#else
    float2 TextureCoordinates : TEXCOORD0;
    float4 Color : TEXCOORD1;
    nointerpolation float4 TextureArea : TEXCOORD2;
    float3 WorldPosition : TEXCOORD3;
    float3 Normal : TEXCOORD4;
#endif
};

#include "SilhouettePattern.hlsli"

static const int IsDissolved = 0; // GuiseForm.cs
static const int IsHologram = 1;
static const int IsBrokenSignal = 2;
static const int IsInLight = 3;
static const int IsScanned = 4;
static const int IsPiece = 6; // GuiseInstance.cs

static const int GoesFromSide = 1; // GuiseWay
static const int GoesFromPoint = 2;

// A place on the thing. In pixel art, it is the middle of a pixel of the art.
struct GuisePlace
{
    PatternPlace Pattern;
    float3 At; // From the middle of the thing, in units of the world. It turns with the thing.
    float3 OnFigure; // The same from the middle of the whole figure, and as a part of its reach.
};

GuisePlace FindGuisePlace(SilhouetteCorner input)
{
    float reach = Shape.w;
    GuisePlace place;
    place.Pattern = (PatternPlace)0;
    place.Pattern.Seconds = Choices.w;
    place.Pattern.Chance = Repeats.z;
    place.Pattern.HasHardEdges = Repeats.w > 0.5;
    place.Pattern.HasPixels = Start.z > 0.0;
    PlaceOnShape(input, reach, place.Pattern);
#ifdef ON_MESH
    place.At = place.Pattern.Solid * reach;
#else
    place.At = (place.Pattern.Solid * reach) - float3(Start.xy, 0.0);
#endif
    place.OnFigure = (place.At - MiddleOfFigure.xyz) / reach;
    return place;
}

// Gives the color of the thing at a place of its texture, scaled by its alpha. A sprite never picks up a neighbor on the same sheet.
float4 FindOwnColor(SilhouetteCorner input, float2 coordinates)
{
#ifdef ON_MESH
    return ShapeTexture.Sample(ShapeSampler, coordinates) * input.Color;
#else
    float2 sheetSize;
    ShapeTexture.GetDimensions(sheetSize.x, sheetSize.y);
    float2 halfPixel = 0.5 / sheetSize;
    float4 area = input.TextureArea;

    // At a smooth edge, the middle of a pixel can lie a little beside the sprite. Pixel art has no such edges while it is broken.
    float2 beside = fwidth(input.TextureCoordinates) * (Start.z > 0.0 && Look.z > 0.0 ? 0.0 : 1.0);
    float2 lowest = min(area.xy, area.zw) - beside;
    float2 highest = max(area.xy, area.zw) + beside;
    float4 color = ShapeTexture.Sample(ShapeSampler, clamp(coordinates, area.xy + halfPixel, area.zw - halfPixel)) * input.Color;

    // Only a broken signal has room beside its picture.
    return int(Look.x + 0.5) != IsBrokenSignal || (all(coordinates >= lowest) && all(coordinates <= highest)) ? color : 0.0;
#endif
}

// Gives when a place goes, from 0 for first to 1 for last.
float FindWhenItGoes(GuisePlace place)
{
    int way = int(Look.y + 0.5);
    float lumps = FindManyLumps(place.Pattern.Solid * 3.0, place.Pattern);
    float height = saturate(FindMixedHeight(place.Pattern, FindNumbers(Shape.w)).Height);

    // Many patterns are thin lines with nothing between them, which would all go at once.
    height = saturate((height * 0.75) + ((lumps - 0.3) * 0.6));

    if (way != GoesFromSide && way != GoesFromPoint)
    {
        return height;
    }

    float straight = way == GoesFromSide
        ? 0.5 - (0.5 * dot(Way.xyz, place.OnFigure))
        : length(place.At - Source.xyz) / (2.0 * Shape.w);
    return saturate((saturate(straight) * (1.0 - Border.x)) + (height * Border.x));
}

// Gives 1 where a value is above 0, with an edge as wide as a pixel. In pixel art, it is hard.
float FindShareAbove(float value, bool hasPixels)
{
    return hasPixels ? step(0.0000001, value) : saturate((value / max(fwidth(value), 0.00001)) + 0.5);
}

// What is seen of a place.
struct Guised
{
    float4 Color; // Of the thing, scaled by its alpha.
    float Share; // How much of the place is seen.
    float3 Shine; // The color of the light that covers the thing.
    float ShareOfShine;
};

// Gives a border that burns: hot at the outside, and then its color.
void AddBorder(float border, bool hasHardEdges, inout Guised guised)
{
    float hot = hasHardEdges ? step(0.55, border) : smoothstep(0.35, 1.0, border);
    guised.Shine = lerp(EdgeColor.rgb, HotColor.rgb, hot);
    guised.ShareOfShine = hasHardEdges ? step(0.02, border) : smoothstep(0.0, 0.45, border);
}

void Dissolve(GuisePlace place, inout Guised guised)
{
    float width = max(EdgeColor.a, 0.0001);
    float gone = 1.0 - Look.w;

    if (gone <= 0.0)
    {
        return;
    }

    float left = FindWhenItGoes(place) + width - (gone * (1.001 + width));

    // The last thin lines go softly, so that nothing is left at the end.
    float last = place.Pattern.HasPixels ? step(0.0001, Look.w) : saturate(Look.w * 30.0);
    guised.Share = FindShareAbove(left, place.Pattern.HasPixels) * last;

    // The border and the char are not there at once, so that nothing jumps when it begins.
    float begun = saturate(gone * 12.0);
    AddBorder(saturate(1.0 - (left / width)) * begun, place.Pattern.HasHardEdges, guised);
    guised.ShareOfShine *= EdgeColor.a > 0.0 ? 1.0 : 0.0;
    float char_ = saturate(1.0 - ((left - width) / (2.5 * width))) * begun;
    char_ = place.Pattern.HasHardEdges ? round(char_ * 2.0) * 0.5 : char_;
    guised.Color.rgb *= 1.0 - (Border.y * char_);
}

// How often a broken signal changes in one second. Two changes make a flash, and more than three of those are bad for some people.
static const float ChangesInOneSecond = 6.0;

// Gives how far a row of the picture slips to the side, in units of the world.
float FindSlip(GuisePlace place, float strength)
{
    float reach = Shape.w;
    float moment = floor(Choices.w * ChangesInOneSecond);
    int chance = int(Repeats.z * 977.0);
    float row = floor(((place.OnFigure.y + 4.0) * 9.0) + (moment * 0.37));
    float thinRow = floor((place.OnFigure.y + 4.0) * 31.0);
    float3 dice = FindChancesOf(int3(row, moment, chance));
    float3 thinDice = FindChancesOf(int3(thinRow, moment, chance + 7));
    float slip = dice.x > 1.0 - (0.5 * strength) ? dice.y - 0.5 : 0.0;
    slip += thinDice.x > 1.0 - (0.3 * strength) ? (thinDice.y - 0.5) * 0.5 : 0.0;
    slip *= strength * reach * 0.7;
    return Start.z > 0.0 ? round(slip / Start.z) * Start.z : slip;
}

// Gives the place of the texture that lies a little to the right on the thing.
float2 MoveOnTexture(SilhouetteCorner input, float2 coordinates, float way)
{
#ifdef ON_MESH
    return coordinates + (ddx(input.TextureCoordinates) * (way * Extra.z));
#else
    return coordinates + float2(way / SpriteSize.x * (input.TextureArea.z - input.TextureArea.x), 0.0);
#endif
}

void BreakSignal(SilhouetteCorner input, GuisePlace place, inout Guised guised)
{
    float strength = Look.z;
    float2 coordinates = MoveOnTexture(input, input.TextureCoordinates, -FindSlip(place, strength));
    float apart = strength * Shape.w * 0.07;
    apart = Start.z > 0.0 ? max(round(apart / Start.z), strength > 0.0 ? 1.0 : 0.0) * Start.z : apart;
    float4 middle = FindOwnColor(input, coordinates);
    float4 left = FindOwnColor(input, MoveOnTexture(input, coordinates, -apart));
    float4 right = FindOwnColor(input, MoveOnTexture(input, coordinates, apart));
    guised.Color = float4(left.r, middle.g, right.b, max(middle.a, max(left.a, right.a) * 0.75));

    float moment = floor(Choices.w * ChangesInOneSecond);
    int2 block = int2(floor((place.OnFigure.xy + 4.0) * float2(5.0, 11.0)));
    float3 dice = FindChancesOf(int3(block, moment + (Repeats.z * 311.0)));
    guised.Share = dice.x < strength * 0.13 ? 0.0 : 1.0;

    // Every second line is a little darker, as on an old screen, and some blocks are only light.
    float line_ = Start.z > 0.0 ? step(0.5, frac(place.At.y / Start.z * 0.5)) : step(0.5, frac(place.OnFigure.y * 22.0));
    guised.Color.rgb *= 1.0 - (0.22 * strength * line_);
    guised.Shine = dice.z > 0.5 ? EdgeColor.rgb : HotColor.rgb;
    guised.ShareOfShine = dice.y < strength * 0.09 ? 0.75 : 0.0;
}

float3 FindWayToViewer(float3 worldPosition)
{
    return normalize(Viewer.w > 0.5 ? Viewer.xyz - worldPosition : Viewer.xyz);
}

void TurnIntoLight(SilhouetteCorner input, GuisePlace place, inout Guised guised)
{
    float strength = Look.z;
    float slip = FindSlip(place, 0.22) * strength;
    guised.Color = FindOwnColor(input, MoveOnTexture(input, input.TextureCoordinates, -slip));
    float3 plain = guised.Color.rgb / max(guised.Color.a, 0.0001);
    float brightness = dot(plain, float3(0.3, 0.59, 0.11));
    float seconds = Choices.w;

    // The lines move up slowly, and a brighter band passes from time to time.
    float line_ = Start.z > 0.0
        ? step(0.4, frac(((place.At.y / Start.z) / 3.0) - floor(seconds * 4.0) / 3.0))
        : 0.5 + (0.5 * sin((place.OnFigure.y * 82.0) - (seconds * 7.0)));
    float band = frac((place.OnFigure.y * 0.32) - (seconds * 0.42));
    band = place.Pattern.HasHardEdges ? step(0.93, band) : smoothstep(0.82, 0.97, band) * (1.0 - smoothstep(0.97, 1.0, band));
    float rim = 0.0;
#ifdef ON_MESH
    rim = pow(1.0 - saturate(abs(dot(normalize(input.Normal), FindWayToViewer(input.WorldPosition)))), 2.0);
    rim = place.Pattern.HasHardEdges ? step(0.45, rim) : rim;
#endif
    float unsteady = 0.92 + (0.08 * FindChanceOf(int3(floor(seconds * ChangesInOneSecond), Repeats.z * 311.0, 5)));
    float height = saturate((0.25 + (brightness * 0.95) + (rim * 0.6)) * (0.62 + (0.38 * line_)) * unsteady);
    guised.Shine = lerp(EdgeColor.rgb * (0.35 + (0.65 * height)), HotColor.rgb, saturate((band * 0.7) + max((height - 0.72) * 1.8, 0.0)));
    guised.ShareOfShine = strength;
    guised.Share = lerp(1.0, saturate(0.34 + (height * 0.5) + (band * 0.3) + (rim * 0.3)), strength);
}

void ShowInLight(GuisePlace place, inout Guised guised)
{
    float3 way = place.At - Source.xyz;
    way.y /= Extra.y;
    float far = length(way) / Source.w;
    float inCone = saturate((dot(Way.xyz, normalize(way + float3(0.0, 0.0, 0.00001))) * Way.w) + Extra.x);
    float uneven = (FindManyLumps(place.Pattern.Solid * 3.0, place.Pattern) - 0.5) * 0.35 * Border.x;
    float light = min(1.0 - far, inCone) + uneven;
    float width = max(EdgeColor.a, 0.001);
    float seen = place.Pattern.HasHardEdges ? FindShareAbove(light, place.Pattern.HasPixels) : smoothstep(0.0, width * 2.0, light);

    // Where the light ends, what appears there glows a little.
    float border = saturate(1.0 - (light / (width * 2.0))) * step(0.0, light);
    guised.Shine = EdgeColor.rgb;
    guised.ShareOfShine = (place.Pattern.HasHardEdges ? step(0.4, border) * 0.7 : border * 0.8) * Look.z;
    guised.Share = lerp(1.0, seen, Look.z);
}

void Scan(GuisePlace place, inout Guised guised)
{
    static const float Tail = 0.42;
    float width = max(EdgeColor.a, 0.001) * 0.5;
    float age = (Look.w * (1.0 + Tail)) - FindWhenItGoes(place);
    float rest = age > 0.0 ? saturate(1.0 - (age / Tail)) : 0.0;
    bool hasHardEdges = place.Pattern.HasHardEdges;
    float seen = hasHardEdges ? step(0.35, rest) : smoothstep(0.0, 0.75, rest);
    float front = age > 0.0 ? saturate(1.0 - (age / width)) : 0.0;
    front = hasHardEdges ? step(0.1, front) : front;

    // Behind the line, a net of light shows the shape for a moment.
    float net = Start.z > 0.0 ? step(0.7, frac(place.At.y / Start.z * 0.25)) : smoothstep(0.78, 0.95, frac(place.OnFigure.y * 9.0));
    guised.Shine = lerp(EdgeColor.rgb, HotColor.rgb, front);
    guised.ShareOfShine = max(front, max(net * 0.55, 0.3) * step(0.0001, rest)) * Look.z;
    guised.Share = lerp(1.0, max(seen, front), Look.z);
}

// Leaves only one of the pieces that a figure fell into. Every place belongs to exactly one, so all of them together are the whole figure.
void TakePiece(GuisePlace place, inout Guised guised)
{
    // The pieces stay the same when a sprite of the figure, such as an arm, was turned before.
    float2 onThing = place.OnFigure.xy * Shape.w;
    float2 at = float2((onThing.x * Way.x) - (onThing.y * Way.y), (onThing.x * Way.y) + (onThing.y * Way.x));
    float3 inUnits = float3(at / Shape.w * 5.0, 0.0);
    float2 bent = at + ((float2(
        FindLumpsAt(inUnits, place.Pattern),
        FindLumpsAt(inUnits + float3(11.3, 11.3, 0.0), place.Pattern)) - 0.5) * Piece.y);
    float nearest = 1e30;
    float second = 1e30;
    int owner = 0;
    int count = int(Border.w + 0.5);

    for (int index = 0; index < count; index++)
    {
        float4 pair = Seeds[index / 2];
        float2 way = bent - ((index & 1) == 0 ? pair.xy : pair.zw);
        way.y *= Piece.z;
        float distance_ = dot(way, way);

        if (distance_ < nearest)
        {
            second = nearest;
            nearest = distance_;
            owner = index;
        }
        else
        {
            second = min(second, distance_);
        }
    }

    guised.Share = owner == int(Piece.x + 0.5) ? 1.0 : 0.0;

    // A piece that has come loose shows how thick it is.
    float toBorder = (sqrt(second) - sqrt(nearest)) / Shape.w;
    float side = place.Pattern.HasHardEdges ? step(toBorder, 0.05) : saturate(1.0 - (toBorder / 0.08));
    guised.Shine = EdgeColor.rgb;
    guised.ShareOfShine = side * Piece.w * HotColor.a;
    guised.Color.rgb = lerp(guised.Color.rgb, EdgeColor.rgb * guised.Color.a, side * Piece.w * (1.0 - HotColor.a) * 0.75);
}

Guised FindGuise(SilhouetteCorner input)
{
    GuisePlace place = FindGuisePlace(input);
    Guised guised;
    guised.Color = FindOwnColor(input, input.TextureCoordinates);
    guised.Share = 1.0;
    guised.Shine = 0.0;
    guised.ShareOfShine = 0.0;

    [branch]
    switch (int(Look.x + 0.5))
    {
        case IsDissolved:
            Dissolve(place, guised);
            break;
        case IsHologram:
            TurnIntoLight(input, place, guised);
            break;
        case IsBrokenSignal:
            BreakSignal(input, place, guised);
            break;
        case IsInLight:
            ShowInLight(place, guised);
            break;
        case IsScanned:
            Scan(place, guised);
            break;
        case IsPiece:
            TakePiece(place, guised);
            break;
    }

    return guised;
}
