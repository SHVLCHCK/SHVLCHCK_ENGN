// Colors one pixel of something with a mixed pattern: something flat, a ball or a band.
// MixedPatterns.hlsli has the formulas. This file finds the place on the pattern, and adds the mask, hits, the glow at the ground and haze.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> Lumps : register(t0, space2);
SamplerState LumpsSampler : register(s0, space2);

// How far away the solid things are. Only a picture with depth has them.
Texture2D<float> Distances : register(t2, space2);
SamplerState DistancesSampler : register(s2, space2);

#include "Haze.hlsli"
#include "ColorScale.hlsli"
#include "PatternCorner.hlsli"
#include "MixedPatterns.hlsli"
#include "PatternColor.hlsli"

static const int DiskMask = 0; // PatternMask.cs
static const int WholeMask = 1;
static const int RingMask = 2;
static const int EdgeMask = 3;
static const int FadesUpMask = 4;
static const int CrystalMask = 5;
static const int GapMask = 6;
static const int BandMask = 7; // PatternInstance.cs

static const int NumbersPerPlace = 16;
static const float LowestGround = -100000000.0;

// How much of the back of a ball is seen through its front. In pixel art, there is no room for two patterns over each other.
static const float ShareOfBack = 0.4;

// What one place of the painting is like before it gets its color.
struct PaintedPlace
{
    float Height; // The pattern: 0.5 is the edge in a style with hard edges.
    float Cover; // How much of it is seen at all.
    float Shade; // How dark a side of a crystal is.
    float Glow; // What is always bright: hits, borders and the glow at the ground.
    float Fill;
};

PatternNumbers FindNumbers(PatternCorner input)
{
    int choices = int(input.Choices.z + 0.5);
    PatternNumbers numbers;
    numbers.Form = int(input.Choices.x + 0.5);
    numbers.Second = int(input.Choices.y + 0.5);
    numbers.Mix = choices % NumbersPerPlace;
    numbers.Growth = choices / (NumbersPerPlace * NumbersPerPlace);
    numbers.Repeat = input.Repeats.x;
    numbers.SecondRepeat = input.Repeats.y;
    numbers.Flow = input.Motion.xy;
    numbers.Spin = input.Motion.z;
    numbers.Stretch = input.Motion.w;
    numbers.Wobble = input.Shape.x;
    numbers.Grown = input.Shape.y;
    numbers.Seconds = input.Choices.w;
    numbers.Chance = input.Repeats.z;
    numbers.HasHardEdges = input.Shape.w > 0.5;
    numbers.HasPixels = input.Blocks.z > 0.0;
    return numbers;
}

// Gives 1 for less than the edge and 0 for more, soft or hard.
float FindInside(float value, float edge, float softness, bool hasHardEdges)
{
    return hasHardEdges ? step(value, edge) : 1.0 - smoothstep(edge - softness, edge, value);
}

float3 UnpackHit(uint hit, bool isOnBall)
{
    float2 place = (float2((hit >> 13) & 511, (hit >> 22) & 511) / 511.0 * 2.0) - 1.0;

    if (!isOnBall)
    {
        return float3(place, 0.0);
    }

    float3 direction = float3(place, 1.0 - abs(place.x) - abs(place.y));

    if (direction.z < 0.0)
    {
        direction.xy = (1.0 - abs(direction.yx)) * float2(direction.x < 0.0 ? -1.0 : 1.0, direction.y < 0.0 ? -1.0 : 1.0);
    }

    return normalize(direction);
}

// Gives the light of one ripple: a flash where it was hit, and a ring that spreads and fades.
float FindRipple(uint hit, float3 place, bool isOnBall, float pixel, bool hasHardEdges)
{
    static const float Reach = 1.35;

    if ((hit & 0x80000000) == 0)
    {
        return 0.0;
    }

    float age = float(hit & 8191) / 8191.0;
    float3 middle = UnpackHit(hit, isOnBall);
    float away = isOnBall ? acos(clamp(dot(place, middle), -1.0, 1.0)) : distance(place, middle);
    float spread = 1.0 - ((1.0 - age) * (1.0 - age));
    float width = max(0.13 * (1.0 - (age * 0.6)), pixel);
    float ring = saturate(1.0 - (abs(away - (spread * Reach)) / width));
    float second = saturate(1.0 - (abs(away - (spread * Reach * 0.62)) / width)) * 0.6;
    float flash = saturate(1.0 - (away / 0.3)) * saturate(1.0 - (age * 3.0)) * 1.6;
    float left = 1.0 - age;
    float light = max(max(ring, second) * (hasHardEdges ? step(age, 0.85) : left), flash);
    return saturate(light);
}

float FindRipples(PatternCorner input, float3 place, bool isOnBall, float pixel, bool hasHardEdges)
{
    float light = 0.0;

    [branch]
    if (any(input.FirstHits != 0) || any(input.LastHits != 0))
    {
        for (int index = 0; index < 4; index++)
        {
            light = max(light, FindRipple(input.FirstHits[index], place, isOnBall, pixel, hasHardEdges));
            light = max(light, FindRipple(input.LastHits[index], place, isOnBall, pixel, hasHardEdges));
        }
    }

    return light;
}

// Gives how far something solid is behind a place, or a large number in a flat picture.
float FindGap(PatternCorner input, float awayFromCamera)
{
    if (input.Viewer.w < 0.5)
    {
        return 1000000.0;
    }

    float2 pictureSize;
    Distances.GetDimensions(pictureSize.x, pictureSize.y);
    return Distances.SampleLevel(DistancesSampler, input.Position.xy / pictureSize, 0.0) - awayFromCamera;
}

// Gives how bright the edge is where it meets the ground.
float FindGlowAtGround(PatternCorner input, float gap, float height, bool hasHardEdges)
{
    float reach = input.Surroundings.y;

    if (reach <= 0.0)
    {
        return 0.0;
    }

    float away = input.Viewer.w > 0.5 ? gap : input.Surroundings.z > LowestGround ? height - input.Surroundings.z : 1000000.0;
    float near = saturate(1.0 - (away / reach));
    return hasHardEdges ? (near > 0.55 ? 1.0 : near > 0.15 ? 0.6 : 0.0) : near * near;
}

// A line that goes to one side and back again and again, from 0 to 1.
float FindZigzag(float along)
{
    return abs((frac(along) * 2.0) - 1.0);
}

// How far a place is from the middle of a ragged gap that is pointed at both ends. 1 is its edge.
float FindWayInGap(float2 place, float chance)
{
    float open = 1.0 - (place.y * place.y);
    float start = chance * 17.0;
    float middle = (FindZigzag((place.y * 1.3) + start) - 0.5) * 0.35 * open;
    float along = (place.y * (place.x < middle ? 1.15 : 0.95)) + (place.x < middle ? start + 0.37 : start * 1.7);
    float side = open * (0.36 + (0.42 * FindZigzag(along)) + (0.12 * FindZigzag((along * 3.3) + 0.2)));
    return abs(place.x - middle) / max(side, 0.0001);
}

// How far a place is from the middle of light that rises. It gets narrower on its way up, and where the pattern is dark.
float FindWayInRisingLight(float2 place, float height)
{
    float up = saturate((place.y * 0.5) + 0.5);
    float side = lerp(0.74, 0.94, smoothstep(0.0, 0.2, up)) - (0.5 * up * up) + ((height - 0.5) * 0.3);
    // Its foot is round, as if it stood in a circle on the ground.
    float foot = max(1.0 - ((place.y + 1.0) * 4.0), 0.0);
    return length(float2(place.x / max(side, 0.0001), foot));
}

// The two sides of a crystal, and where its tip and its sides end.
float FindCrystalShade(float2 place, float pixel, out float inside)
{
    float width = place.y < 0.25 ? lerp(0.72, 1.0, saturate((place.y + 1.0) / 1.25)) : saturate((1.0 - place.y) / 0.75);
    inside = abs(place.x) <= max(width, place.y < 1.0 ? pixel * 0.7 : 0.0) && abs(place.y) <= 1.0 ? 1.0 : 0.0;
    float fold = width * 0.18;
    float edge = width * -0.55;
    return place.x < edge ? 0.85 : place.x < fold ? 1.12 : 0.62;
}

PaintedPlace PaintFlat(PatternCorner input, PatternNumbers numbers, float2 flat_, float pixel, int mask)
{
    PatternPlace place;
    place.Flat = flat_;

    // A row of signs runs along the middle of a band. Between two rows, only halves of them would be seen.
    bool isRowOfSigns = mask == BandMask && numbers.Form >= Bubbles && numbers.Form <= Runes;
    place.Flat.y += isRowOfSigns ? 0.5 / max(numbers.Repeat, 0.0001) : 0.0;
    place.Solid = float3(flat_, 0.0);
    place.Looks = float3(0.0, 0.0, 1.0);
    place.OnFigure = flat_;
    place.IsOnBall = false;
    place.IsSolid = false;
    place.Lift = 0.0;
    place.Pixel = pixel;
    place.Seconds = numbers.Seconds;
    place.Chance = numbers.Chance;
    place.HasHardEdges = numbers.HasHardEdges;
    place.HasPixels = numbers.HasPixels;

    MixedHeight mixed = FindMixedHeight(place, numbers);
    float away = length(flat_);
    float ringWidth = input.Repeats.w;
    bool isHard = numbers.HasHardEdges;
    PaintedPlace found;
    found.Height = mixed.Height;
    found.Shade = 1.0;

    // What grows around is drawn by a hand like that of a clock, which must not reach into the corners.
    found.Glow = mixed.Rim * (numbers.Growth == GrowsAround ? step(away, 1.0) : 1.0);
    found.Fill = input.Shape.z;
    found.Cover = 1.0;

    switch (mask)
    {
        case WholeMask:
            found.Cover = step(max(abs(flat_.x), abs(flat_.y)), 1.0);
            break;
        case RingMask:
            found.Cover = FindInside(abs(away - (1.0 - (ringWidth * 0.5))), ringWidth * 0.5, ringWidth * 0.3, isHard);
            break;
        case EdgeMask:
            found.Cover = FindInside(away, 1.0, 0.06, isHard);
            found.Height *= smoothstep(0.25, 0.9, away);
            found.Height = max(found.Height, smoothstep(1.0 - max(ringWidth * 0.5, pixel * 1.5), 1.0, away + (pixel * 0.5)));
            break;
        case FadesUpMask:
            found.Cover = FindInside(FindWayInRisingLight(flat_, found.Height), 1.0, 0.45, isHard) * step(max(abs(flat_.x), abs(flat_.y)), 1.0);
            found.Cover *= isHard ? step((flat_.y * 0.5) + 0.5, found.Height + 0.25) : saturate(0.5 - (flat_.y * 0.5));
            break;
        case CrystalMask:
            found.Shade = FindCrystalShade(flat_, pixel, found.Cover);
            break;
        case GapMask:
            found.Cover = FindInside(FindWayInGap(flat_, numbers.Chance), 1.0, 0.2, isHard) * step(max(abs(flat_.x), abs(flat_.y)), 1.0);
            break;
        case BandMask:
        {
            float across = abs(flat_.y);
            float core = isHard ? step(across, ringWidth) : 1.0 - smoothstep(ringWidth * 0.5, ringWidth * 1.3, across);
            float fall = isHard ? 1.0 : 1.0 - smoothstep(ringWidth * 0.7, 1.0, across);
            found.Height = max(core, found.Height * (isHard ? lerp(1.15, 0.75, across) : fall));
            found.Fill *= fall;
            found.Cover = step(across, 1.0);
            break;
        }
        default:
            found.Cover = FindInside(away, 1.0, 0.22, isHard);
            break;
    }

    found.Cover *= mixed.Share;
    found.Glow = max(found.Glow, FindRipples(input, float3(flat_, 0.0), false, pixel, isHard));
    return found;
}

// Paints one side of the ball. The direction goes from its middle to the place.
PaintedPlace PaintOnBall(PatternCorner input, PatternNumbers numbers, float3 direction, float facing, float pixel, int mask)
{
    // Turning the ball turns its pattern. A hit stays where it was.
    float3 turned = direction;
    turned.xz = TurnPlace(turned.xz, input.ToPattern.x);

    PatternPlace place;
    place.Solid = turned;
    place.Flat = float2(frac((atan2(-turned.z, turned.x) / FullTurn) + 1.0), turned.y);
    place.Looks = turned;
    place.OnFigure = float2(length(turned.xz), turned.y);
    place.IsOnBall = true;
    place.IsSolid = true;
    place.Lift = 0.0;
    place.Pixel = pixel;
    place.Seconds = numbers.Seconds;
    place.Chance = numbers.Chance;
    place.HasHardEdges = numbers.HasHardEdges;
    place.HasPixels = numbers.HasPixels;

    MixedHeight mixed = FindMixedHeight(place, numbers);
    float ringWidth = input.Repeats.w;
    bool isHard = numbers.HasHardEdges;
    float edge = 1.0 - facing;
    PaintedPlace found;
    found.Height = mixed.Height;
    found.Shade = 1.0;
    found.Glow = mixed.Rim;
    found.Fill = input.Shape.z;
    found.Cover = 1.0;

    // A thin shell is thickest at its edge. A pixel of the art there is as wide as everywhere else.
    float rim = isHard ? step(sqrt(saturate(1.0 - (facing * facing))), 2.0) * step(1.0 - max(0.035, pixel * 1.1), sqrt(saturate(1.0 - (facing * facing))))
        : edge * edge * edge * 0.85;

    if (mask == RingMask)
    {
        found.Cover = FindInside(abs(direction.y), ringWidth, ringWidth * 0.3, isHard);
    }
    else
    {
        found.Glow = max(found.Glow, rim);
        found.Height *= mask == EdgeMask ? smoothstep(0.1, 0.75, edge) : 1.0;
        found.Cover = mask == FadesUpMask ? saturate(0.65 - (direction.y * 0.65)) : 1.0;
    }

    found.Cover *= mixed.Share;
    found.Glow = max(found.Glow, FindRipples(input, direction, true, pixel, isHard));
    return found;
}

struct PaintedColor
{
    float3 Color;
    float Alpha;
};

// Turns the height into a color.
PaintedColor FindColor(PatternCorner input, PaintedPlace found, bool isHard, float smoothing)
{
    float height = max(found.Height, found.Glow * 1.05);
    float2 steps = FindSteps(height, isHard, smoothing);
    PaintedColor painted;
    painted.Color = lerp(input.Color.rgb, input.HotColor.rgb, steps.y) * found.Shade;
    painted.Alpha = max(steps.x, found.Fill) * found.Cover;
    return painted;
}

// Lays the front of a ball over its back.
PaintedColor PutOver(PaintedColor front, PaintedColor back)
{
    float behind = back.Alpha * (1.0 - front.Alpha);
    PaintedColor both;
    both.Alpha = front.Alpha + behind;
    both.Color = ((front.Color * front.Alpha) + (back.Color * behind)) / max(both.Alpha, 0.0001);
    return both;
}

PaintedColor PaintBall(PatternCorner input, PatternNumbers numbers, int mask, float2 snapped, float pixel, out float3 world)
{
    float radius = input.Surroundings.x;
    float3 onSquare = input.WorldPosition + (input.Right * (snapped.x - input.Place.x)) + (input.Up * (snapped.y - input.Place.y));
    bool isInSpace = input.Viewer.w > 0.5;
    float3 ray = isInSpace ? normalize(onSquare - input.Viewer.xyz) : cross(input.Up, input.Right);
    float3 from = isInSpace ? input.Viewer.xyz - input.Center : onSquare - input.Center;
    from -= isInSpace ? float3(0.0, 0.0, 0.0) : ray * dot(from, ray);
    float toMiddle = -dot(from, ray);
    float3 nearest = from + (ray * toMiddle);
    float half_ = (radius * radius) - dot(nearest, nearest);
    world = input.WorldPosition;
    PaintedColor none;
    none.Color = 0.0;
    none.Alpha = 0.0;

    // A pixel that is not on the ball still does all the work, because its neighbors need to know how steep the pattern is.
    bool isOnBall = half_ > 0.0;
    float deep = sqrt(max(half_, 0.0));
    float3 frontPlace = nearest - (ray * deep);
    float3 backPlace = nearest + (ray * deep);
    float facing = saturate(deep / radius);
    float3 sides[2] = { frontPlace, backPlace };
    PaintedColor painted[2] = { none, none };

    for (int side = 0; side < 2; side++)
    {
        float3 placeInWorld = input.Center + sides[side];
        PaintedPlace found = PaintOnBall(input, numbers, normalize(sides[side] + float3(0.000001, 0.0, 0.0)), facing, pixel, mask);
        float awayFromCamera = isInSpace ? dot(input.Forward, float4(placeInWorld, 1.0)) : 1.0;
        float gap = FindGap(input, awayFromCamera);
        found.Glow = max(found.Glow, FindGlowAtGround(input, gap, placeInWorld.y, numbers.HasHardEdges));
        float smoothing = FindSmoothing(max(found.Height, found.Glow), input.Blocks.z > 0.0);
        painted[side] = FindColor(input, found, numbers.HasHardEdges, smoothing);
        float softness = max(input.Surroundings.w, 0.0001);
        bool isSeen = isOnBall && (!isInSpace || awayFromCamera > 0.02) && placeInWorld.y >= input.Surroundings.z;
        painted[side].Alpha *= isSeen ? saturate(gap / softness) : 0.0;
        painted[side].Alpha *= side == 0 ? 1.0 : numbers.HasPixels ? 0.0 : ShareOfBack;
    }

    world = input.Center + (painted[0].Alpha > 0.0 ? frontPlace : backPlace);
    return PutOver(painted[0], painted[1]);
}

#ifdef FINDS_WHAT_SHINES
struct PaintedLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};
#endif

#ifdef FINDS_WHAT_SHINES
PaintedLight main(PatternCorner input)
#else
float4 main(PatternCorner input) : SV_Target0
#endif
{
    PatternNumbers numbers = FindNumbers(input);
    int mask = (int(input.Choices.z + 0.5) / NumbersPerPlace) % NumbersPerPlace;
    float blockSize = input.Blocks.z;
    float2 toNextPixel = fwidth(input.Place);
    float2 snapped = input.Place;

    // In pixel art, everything in one pixel of the art looks at its middle.
    if (blockSize > 0.0)
    {
        snapped = ((floor((snapped - input.Blocks.xy) / blockSize) + 0.5) * blockSize) + input.Blocks.xy;
    }

    float pixel = max(blockSize, max(toNextPixel.x, toNextPixel.y));
    float3 world = input.WorldPosition;
    PaintedColor painted;

    if (input.Surroundings.x > 0.0)
    {
        painted = PaintBall(input, numbers, mask, snapped, pixel / input.Surroundings.x, world);
    }
    else
    {
        float2 flat_ = float2(dot(input.ToPattern.xy, snapped), dot(input.ToPattern.zw, snapped));
        float scale = sqrt(abs((input.ToPattern.x * input.ToPattern.w) - (input.ToPattern.y * input.ToPattern.z)));
        PaintedPlace found = PaintFlat(input, numbers, flat_, pixel * scale, mask);
        float gap = FindGap(input, input.DistanceFromCamera);
        float height = input.WorldPosition.y + ((snapped.y - input.Place.y) * input.Up.y);
        found.Glow = max(found.Glow, mask == BandMask ? 0.0 : FindGlowAtGround(input, gap, height, numbers.HasHardEdges));
        painted = FindColor(input, found, numbers.HasHardEdges, FindSmoothing(max(found.Height, found.Glow), blockSize > 0.0));
        painted.Alpha *= input.Surroundings.w > 0.0 ? saturate(gap / input.Surroundings.w) : 1.0;
        painted.Alpha *= height >= input.Surroundings.z ? 1.0 : 0.0;
    }

    float alpha = painted.Alpha * input.Color.a;
    clip(alpha - 0.002);

    float ownShare = input.Shine.z;
    float brightness = max(input.Shine.x, 1.0);

    // What gives light hides less of what is behind it.
    float cover = alpha * lerp(1.0, input.Shine.w, ownShare);

#ifdef HAS_BRIGHT_LIGHT
    float3 surface = ToLinear(painted.Color);
    float3 ownColor = surface * brightness;
#else
    float3 surface = painted.Color;
    float3 ownColor = surface;
#endif

#ifdef FINDS_WHAT_SHINES
#ifdef HAS_BRIGHT_LIGHT
    float hazeShare = FindHazeShare(world);
#else
    float hazeShare = 0.0;
    ownColor = AddHaze(ownColor, 1.0, world);
#endif
    float3 own = ownColor * (ownShare * alpha * (1.0 - hazeShare));
    PaintedLight output;
    output.OwnColor = float4(own, cover);
    output.Halo = float4(own * input.Shine.y, cover);
    return output;
#else
    float3 color = lerp(surface, ownColor, ownShare) * alpha;

#ifdef HAS_BRIGHT_LIGHT
    color = lerp(color, HazeColor * cover, FindHazeShare(world));
#else
    color = AddHaze(color, cover, world);
#endif
    return float4(color, cover);
#endif
}
