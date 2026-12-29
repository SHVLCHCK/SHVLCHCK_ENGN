// The formulas for everything that Painting.frag.hlsl paints. To add one: write a function that gives a PaintedPixel, add its number
// here and in PaintingPattern.cs, call it in Paint, and convert the shaders. docs/dev/DEVELOPMENT.md has all steps.

static const int Cloud = 0; // These are the numbers of PaintingPattern.cs.
static const int Glow = 1;
static const int Ring = 2;
static const int Star = 3;
static const int Band = 4;
static const int Blade = 5;
static const int Scorch = 6;
static const int Crack = 7;
static const int Hole = 8;
static const int Circle = 9;
static const int Slice = 10;
static const int Strip = 11;
static const int Lines = 12;

static const float FullTurn = 6.28318530718;

// How much of the picture with lumps a cloud shows from its middle to its edge. The picture has 6 lumps from side to side.
static const float LumpsInCloud = 0.17;

struct PaintingPlace
{
    float2 Point; // From -1 to 1 in both directions, as PaintingCorner.Place.
    int2 Block; // Which pixel of the art it is in, for patterns that alternate from one to the next.
};

struct PaintedPixel
{
    float3 Color; // What takes the light of the world, as in a file.
    float3 OwnColor; // What it gives off by itself, as in a file.
    float OwnShare; // How much of it is its own light, from 0 to 1.
    float Brightness; // How bright its own light is, compared with the brightest place of the pattern.
    float3 Normal; // Which way its surface looks: right, up and toward the viewer.
    float HasShape; // 1 when it has light and shade without a light of the world.
    float Alpha;
};

bool HasBlocks(PaintingCorner input)
{
    return input.Blocks.z > 0.0;
}

bool HasHardEdges(PaintingCorner input)
{
    return input.Shine.z > 0.5;
}

// Moves a value up or down by less than a step, in a pattern of 4 by 4 pixels of the art. So two colors of pixel art mix.
float FindMixing(int2 block)
{
    uint x = (uint(block.x) ^ uint(block.y)) & 3;
    uint y = uint(block.y) & 3;
    uint order = ((x & 1) << 3) | ((y & 1) << 2) | (x & 2) | (y >> 1);
    return ((order + 0.5) / 16.0) - 0.5;
}

// Cuts a value from 0 to 1 into the few colors of a style. Realistic art keeps every value.
float StepAlong(float value, PaintingCorner input, int2 block)
{
    float steps = input.Blocks.w;

    if (steps < 1.0)
    {
        return value;
    }

    float mixed = value + (HasBlocks(input) ? FindMixing(block) * 0.5 / steps : 0.0);
    return saturate(floor(mixed * (steps + 1.0)) / steps);
}

float StepLight(float value, PaintingCorner input)
{
    float steps = input.Blocks.w;
    return steps < 1.0 ? value : (floor(value * steps * 0.999) + 0.5) / steps;
}

// Gives how much of a pixel is inside of something whose edge is where a value is 0.
float FindInside(float value, float softness, PaintingCorner input)
{
    if (HasBlocks(input))
    {
        return value > 0.0 ? 1.0 : 0.0;
    }

    return HasHardEdges(input) ? saturate((value / max(fwidth(value), 0.00001)) + 0.5) : smoothstep(0.0, softness, value);
}

float2 Turn(float2 place, float angle)
{
    float sine;
    float cosine;
    sincos(angle, sine, cosine);
    return float2((place.x * cosine) - (place.y * sine), (place.x * sine) + (place.y * cosine));
}

float4 FindLumps(float2 place)
{
    return Lumps.SampleLevel(LumpsSampler, place, 0.0);
}

PaintedPixel StartPixel(PaintingCorner input)
{
    PaintedPixel pixel;
    pixel.Color = input.Color.rgb;
    pixel.OwnColor = input.Color.rgb;
    pixel.OwnShare = saturate(input.Look.x);
    pixel.Brightness = 1.0;
    pixel.Normal = float3(0.0, 0.0, 1.0);
    pixel.HasShape = 0.0;
    pixel.Alpha = 0.0;
    return pixel;
}

// A soft ball of smoke or fire with lumps that roll. It gets holes while it wears off. Young fire is hottest on its lumps. When it cools
// down, the soot is outside and the last fire glows in the folds.
PaintedPixel PaintCloud(PaintingPlace place, PaintingCorner input)
{
    float2 spot = place.Point;
    float seconds = input.Numbers.y;
    float chance = input.Numbers.z;
    float heat = input.Look.x;
    float worn = input.Look.y;
    float ragged = input.Look.z;
    float squaredWay = dot(spot, spot);

    float angle = (chance * FullTurn) + (seconds * (frac(chance * 7.0) < 0.5 ? 0.35 : -0.35));
    float2 start = frac(float2(chance * 17.31, chance * 9.17));
    float2 onLumps = (Turn(spot, angle) * LumpsInCloud) + start;
    float4 large = FindLumps(onLumps + float2(0.0, seconds * 0.05));
    float4 small = FindLumps((onLumps * 2.3) + 0.37 - float2(seconds * 0.07, 0.0) + ((large.gb - 0.5) * 0.1));
    float lumps = (large.r * 0.66) + (small.r * 0.34);
    float2 slope = Turn(((large.gb - 0.5) * 1.3) + ((small.gb - 0.5) * (input.Blocks.w < 1.0 ? 0.7 : 0.0)), -angle);

    float body = 1.0 - squaredWay;
    float valley = 1.0 - lumps;
    float inside = body - (valley * ragged) - (worn * (0.75 + (0.75 * valley)));

    PaintedPixel pixel = StartPixel(input);
    pixel.Alpha = FindInside(inside, 0.55, input);
    pixel.Normal = normalize(float3((spot * 0.9) - (slope * 1.1), sqrt(max(body, 0.06))));
    pixel.HasShape = 1.0;

    float hotPlace = lerp(valley, lumps, smoothstep(0.35, 0.8, heat));
    float field = (heat * 1.5) + ((hotPlace - 0.55) * 1.5 * saturate(heat * 6.0)) - (squaredWay * 0.6);
    float steps = input.Blocks.w;

    if (steps < 1.0)
    {
        float hottest = smoothstep(0.6, 1.5, field);
        pixel.OwnShare = smoothstep(0.08, 0.5, field);
        pixel.OwnColor = lerp(input.GlowColor.rgb * lerp(0.45, 1.0, pixel.OwnShare), input.HotColor.rgb, hottest);
        pixel.Brightness = lerp(0.3, 1.0, hottest);
        return pixel;
    }

    // Few colors: the hot one, the one that glows, the same a little darker, and then smoke.
    field += HasBlocks(input) ? FindMixing(place.Block) * 0.22 : 0.0;
    pixel.OwnShare = field > 0.2 ? 1.0 : 0.0;
    pixel.OwnColor = field > 0.95 ? input.HotColor.rgb : input.GlowColor.rgb * (field > 0.5 ? 1.0 : 0.62);
    pixel.Brightness = field > 0.95 ? 1.0 : 0.4;

    // A dark line at the edge, as if somebody had drawn it. It belongs to the cloud and not to the fire.
    float outline = input.Look.w;
    float onLine = outline > 0.0 ? 1.0 - FindInside(inside - outline, 1.0, input) : 0.0;
    pixel.Color *= lerp(1.0, 0.55, onLine);
    pixel.OwnColor *= lerp(1.0, 0.6, onLine);
    return pixel;
}

// Light that gets weaker toward its edge.
PaintedPixel PaintGlow(PaintingPlace place, PaintingCorner input)
{
    float rest = saturate(1.0 - length(place.Point));
    float light = StepAlong(rest * rest * (3.0 - (2.0 * rest)), input, place.Block);

    PaintedPixel pixel = StartPixel(input);
    pixel.Alpha = light;
    pixel.Color = lerp(input.Color.rgb, input.HotColor.rgb, light * light);
    pixel.OwnColor = pixel.Color;
    pixel.Brightness = lerp(0.35, 1.0, light);
    return pixel;
}

// A ring that is sharp outside and soft inside, such as the front of a blast. It breaks into pieces while it wears off.
PaintedPixel PaintRing(PaintingPlace place, PaintingCorner input)
{
    float way = length(place.Point);
    float width = max(input.Look.z, 0.001);
    float across = (1.0 - way) / width;
    float2 around = way > 0.0001 ? place.Point / way : float2(1.0, 0.0);
    float uneven = FindLumps((around * 0.21) + frac(input.Numbers.z * 5.3)).r;
    float inside = min(across * 3.0, 1.0 - across) - (input.Look.y * (0.5 + (1.4 * (1.0 - uneven))));

    PaintedPixel pixel = StartPixel(input);
    pixel.Alpha = across < 0.0 ? 0.0 : FindInside(inside, 0.9, input);
    float hot = StepAlong(saturate(inside * 1.2), input, place.Block);
    pixel.Color = lerp(input.Color.rgb, input.HotColor.rgb, hot * hot);
    pixel.OwnColor = pixel.Color;
    pixel.Brightness = lerp(0.4, 1.0, hot);
    return pixel;
}

// A star whose rays get thin toward their tips.
PaintedPixel PaintStar(PaintingPlace place, PaintingCorner input)
{
    float way = length(place.Point);
    float points = max(round(input.Look.z), 2.0);
    float direction = way > 0.0001 ? atan2(place.Point.x, place.Point.y) : 0.0;
    float fromRay = abs(sin(direction * points * 0.5));

    // Every second ray is a little shorter when there are many, so that it does not look like a wheel.
    float ray = pow(max(1.0 - fromRay, 0.0), 3.0);
    float number = round(direction * points / FullTurn);
    float longest = points > 5.0 && frac(abs(number) * 0.5) > 0.25 ? 0.68 : 1.0;
    float reach = lerp(0.16, longest, ray) * (1.0 - input.Look.y);
    float inside = reach > 0.0001 ? 1.0 - (way / reach) : -1.0;

    PaintedPixel pixel = StartPixel(input);
    pixel.Alpha = FindInside(inside, 0.8, input);
    float hot = StepAlong(saturate(1.0 - (way * 2.2)), input, place.Block);
    pixel.Color = lerp(input.Color.rgb, input.HotColor.rgb, hot);
    pixel.OwnColor = pixel.Color;
    pixel.Brightness = lerp(0.5, 1.0, hot);
    return pixel;
}

// A piece of the band behind something. Its colors go from one end to the other, and its middle is hot.
PaintedPixel PaintBand(PaintingPlace place, PaintingCorner input)
{
    float share = saturate(place.Point.x);
    float4 color = lerp(input.Color, input.GlowColor, share);
    float inside = 1.0 - abs(place.Point.y);

    PaintedPixel pixel = StartPixel(input);
    float hot = StepAlong(smoothstep(0.35, 1.0, inside) * color.a * input.HotColor.a, input, 0);
    pixel.Alpha = HasHardEdges(input) ? 1.0 : smoothstep(0.0, 0.8, inside);
    pixel.Alpha *= color.a;
    pixel.Color = lerp(color.rgb, input.HotColor.rgb, hot);
    pixel.OwnColor = pixel.Color;
    pixel.Brightness = lerp(0.4, 1.0, hot);
    return pixel;
}

// A piece of the light behind something long that swings, such as a sword. Up is its tip, where it is bright and sharp, and down is its
// handle, toward which it fades.
PaintedPixel PaintBlade(PaintingPlace place, PaintingCorner input)
{
    float2 spot = place.Point;
    float4 color = lerp(input.Color, input.GlowColor, saturate(spot.x));
    float across = (spot.y + 1.0) * 0.5;
    bool isDrawn = HasHardEdges(input);

    PaintedPixel pixel = StartPixel(input);
    float hot = smoothstep(0.62, 0.95, across) * color.a;
    float body = smoothstep(0.0, 0.85, across) * color.a;
    float tip = saturate((1.0 - across) / max(fwidth(across), 0.00001));

    // With few colors, the fading side is cut off, and what is left of it gets narrower instead of thinner.
    pixel.Alpha = (isDrawn ? (across > 1.0 - (0.95 * color.a) ? saturate(color.a * 2.0) : 0.0) : body) * tip;
    hot = isDrawn ? (hot > 0.35 ? 1.0 : 0.0) : hot;
    pixel.Color = lerp(color.rgb * (isDrawn && across < 0.5 ? 0.8 : 1.0), input.HotColor.rgb, hot * input.HotColor.a);
    pixel.OwnColor = pixel.Color;
    pixel.Brightness = lerp(0.4, 1.0, hot);
    return pixel;
}

// Gives a number from 0 to 1 that is always the same for two others.
float FindChance(float2 numbers)
{
    return frac(sin(dot(numbers, float2(12.9898, 78.233))) * 43758.5453);
}

// Burned ground: dark in its middle, with a ragged edge that runs out into streaks. The middle can still glow.
PaintedPixel PaintScorch(PaintingPlace place, PaintingCorner input)
{
    float2 spot = place.Point;
    float way = length(spot);
    float chance = input.Numbers.z;
    float2 around = way > 0.0001 ? spot / way : float2(1.0, 0.0);
    float streaks = FindLumps((around * 0.3) + frac(chance * 5.3)).r;
    float lumps = FindLumps((spot * 0.21) + frac(chance * 9.1)).r;
    float ragged = input.Look.z;
    float inside = 1.0 - way - (ragged * ((streaks * 0.7) + ((1.0 - lumps) * 0.35))) - (input.Look.y * 1.1);

    PaintedPixel pixel = StartPixel(input);
    pixel.Alpha = FindInside(inside, 0.5, input);
    float deep = StepAlong(saturate((inside * 1.6) + ((lumps - 0.5) * 0.4)), input, place.Block);
    pixel.Color = lerp(input.Color.rgb, input.HotColor.rgb, deep);

    // What still glows is in the folds, and goes out from the edge.
    float ember = saturate((input.Look.x * 1.6) - way - (lumps * 0.7));
    pixel.OwnShare = HasHardEdges(input) ? step(0.12, ember) : smoothstep(0.0, 0.35, ember);
    pixel.OwnColor = input.GlowColor.rgb;
    return pixel;
}

// Gives how far inside of a crack a place is, for a crack that runs to the right and is 1 long. It is below 0 outside.
float FindInsideCrack(float2 spot, float chance, float width)
{
    if (spot.x < 0.0 || spot.x > 1.0)
    {
        return -1.0;
    }

    // The way of the crack has a corner after each piece, and lies between two chosen sides there.
    float piece = spot.x * 5.0;
    float side = lerp(FindChance(float2(floor(piece), chance)), FindChance(float2(floor(piece) + 1.0, chance)), frac(piece)) - 0.5;
    return (width * (1.0 - spot.x)) - abs(spot.y - (side * 0.34 * min(spot.x * 3.0, 1.0)));
}

float FindInsideCracks(float2 spot, float chance, float count, float width, float reach)
{
    float inside = -1.0;

    for (float number = 0.0; number < count; number++)
    {
        float own = FindChance(float2(number, chance + 0.31));
        float angle = ((number + (own * 0.6)) / count) * FullTurn;
        float size = lerp(0.6, 1.0, FindChance(float2(number, chance + 0.77))) * reach;
        float2 along = Turn(spot, -angle) / size;
        inside = max(inside, FindInsideCrack(along, chance + number, width));

        // A smaller one leaves it to one of its sides.
        float2 branch = Turn(along - float2(0.42, 0.0), own < 0.5 ? 0.8 : -0.8) / 0.5;
        inside = max(inside, FindInsideCrack(branch, chance + number + 0.5, width * 0.7) * 0.5);
    }

    return inside;
}

// Lines that run from the middle to all sides and break into smaller ones. They open from the middle when they are less worn.
PaintedPixel PaintCrack(PaintingPlace place, PaintingCorner input)
{
    float reach = max(1.0 - input.Look.y, 0.001);
    float count = clamp(round(input.Look.z), 2.0, 9.0);
    float width = HasBlocks(input) ? max(0.085, input.Blocks.z / input.Blocks.x) : 0.085;
    float inside = FindInsideCracks(place.Point, frac(input.Numbers.z * 7.7) * 10.0, count, width, reach * 0.95);

    PaintedPixel pixel = StartPixel(input);
    pixel.Alpha = FindInside(inside, 0.02, input);

    // One side of each gap catches the light, so that it looks deep.
    float rim = 1.0 - FindInside(inside - 0.022, 0.02, input);
    pixel.Color = lerp(input.Color.rgb, input.HotColor.rgb, rim);
    pixel.OwnShare *= 1.0 - rim;
    pixel.OwnColor = input.GlowColor.rgb;
    return pixel;
}

// The hole of a bullet: a dark middle, a pale ring where the surface broke off, and short cracks.
PaintedPixel PaintHole(PaintingPlace place, PaintingCorner input)
{
    float way = length(place.Point);
    float chance = input.Numbers.z;
    float2 around = way > 0.0001 ? place.Point / way : float2(1.0, 0.0);
    float uneven = (FindLumps((around * 0.25) + frac(chance * 3.7)).r - 0.5) * 0.3 * input.Look.z;
    float dark = 0.3 - way + (uneven * 0.5);
    float pale = 0.56 - way + uneven;
    float cracks = FindInsideCracks(place.Point, frac(chance * 5.1) * 10.0, 5.0, 0.05, 0.95);

    PaintedPixel pixel = StartPixel(input);
    float isDark = max(FindInside(dark, 0.08, input), FindInside(cracks, 0.02, input));
    float isPale = FindInside(pale, 0.12, input);
    pixel.Alpha = max(isDark, isPale * (HasHardEdges(input) ? 1.0 : 0.8)) * saturate((1.0 - input.Look.y) * 4.0);
    pixel.Color = lerp(input.HotColor.rgb, input.Color.rgb, isDark);
    return pixel;
}

// What all areas that warn of a hit share. Three things show how far it is, none of which needs a color: the area fills up, only the full
// part has stripes, and a bright line runs in front of it.
// fromEdge is 0 at the edge and above 0 inside. along goes from 0, where it begins to fill, to 1.
PaintedPixel PaintArea(PaintingPlace place, PaintingCorner input, float fromEdge, float along, float stripes)
{
    float edgeWidth = max(0.055, input.Blocks.z / min(input.Blocks.x, input.Blocks.y));
    float full = saturate(input.Look.z);
    float isInside = FindInside(fromEdge, 0.012, input);
    float isEdge = 1.0 - FindInside(fromEdge - edgeWidth, 0.02, input);
    float isFull = FindInside(full - along, 0.012, input);
    float isFront = isFull * (1.0 - FindInside(full - along - edgeWidth, 0.03, input));
    float isStripe = FindInside(abs(frac(stripes) - 0.5) - 0.25, 0.05, input);

    PaintedPixel pixel = StartPixel(input);
    float solid = lerp(0.14, lerp(0.38, 0.62, isStripe), isFull);
    float onLine = max(isEdge, isFront);
    pixel.Alpha = isInside * lerp(solid, 1.0, onLine);
    pixel.Color = lerp(input.Color.rgb, input.HotColor.rgb, onLine);
    pixel.OwnColor = pixel.Color;
    pixel.Brightness = lerp(0.4, 1.0, onLine);
    return pixel;
}

PaintedPixel PaintCircle(PaintingPlace place, PaintingCorner input)
{
    float way = length(place.Point);
    return PaintArea(place, input, 1.0 - way, way, (place.Point.x + place.Point.y) * 3.0);
}

// A piece of a circle that points to the right. Its corner is in the middle.
PaintedPixel PaintSlice(PaintingPlace place, PaintingCorner input)
{
    const float QuarterTurn = FullTurn / 4.0;
    float way = length(place.Point);
    float fromSide = (input.Numbers.y * 0.5) - abs(way > 0.0001 ? atan2(place.Point.y, place.Point.x) : 0.0);
    float toSide = fromSide >= QuarterTurn ? way : way * sin(max(fromSide, -QuarterTurn));
    return PaintArea(place, input, min(1.0 - way, toSide), way, (place.Point.x + place.Point.y) * 3.0);
}

// A strip that fills from the left to the right. Its stripes point there too.
PaintedPixel PaintStrip(PaintingPlace place, PaintingCorner input)
{
    float2 halfSize = input.Blocks.xy;
    float smaller = min(halfSize.x, halfSize.y);
    float2 toEdge = (1.0 - abs(place.Point)) * halfSize / smaller;
    float stripes = (place.Point.x * halfSize.x / smaller) + (abs(place.Point.y) * halfSize.y / smaller * 0.6);
    return PaintArea(place, input, min(toEdge.x, toEdge.y), (place.Point.x + 1.0) * 0.5, stripes);
}

// Lines that run from all sides of a circle toward its middle and get thin there. They stand still, because lines that jump would flicker.
PaintedPixel PaintLines(PaintingPlace place, PaintingCorner input)
{
    float way = length(place.Point);
    float count = max(round(input.Look.z), 3.0);
    float around = way > 0.0001 ? ((atan2(place.Point.y, place.Point.x) / FullTurn) + 0.5) * count : 0.0;
    float number = floor(around);
    float chance = input.Numbers.z;
    float start = lerp(0.36, 0.74, FindChance(float2(number, chance + 0.13))) + (input.Look.y * 0.7);
    float width = lerp(0.14, 0.44, FindChance(float2(number, chance + 0.59)));
    float across = abs(frac(around) - 0.5);

    // On the scale of the picture, a line is as wide as its part of the circle there.
    float inside = ((width * saturate((way - start) * 1.7)) - across) * way * FullTurn / count;

    PaintedPixel pixel = StartPixel(input);
    pixel.Alpha = way > start && way < 1.0 ? FindInside(inside, 0.01, input) : 0.0;
    pixel.Color = FindChance(float2(number, chance + 0.91)) < 0.3 ? input.HotColor.rgb : input.Color.rgb;
    pixel.OwnColor = pixel.Color;
    return pixel;
}

PaintedPixel Paint(PaintingPlace place, PaintingCorner input)
{
    PaintedPixel pixel;
    int pattern = int(input.Numbers.x);

    if (pattern == Band)
    {
        return PaintBand(place, input);
    }

    if (pattern == Blade)
    {
        return PaintBlade(place, input);
    }

    [branch]
    switch (pattern)
    {
        case Glow:
            pixel = PaintGlow(place, input);
            break;

        case Ring:
            pixel = PaintRing(place, input);
            break;

        case Star:
            pixel = PaintStar(place, input);
            break;

        case Scorch:
            pixel = PaintScorch(place, input);
            break;

        case Crack:
            pixel = PaintCrack(place, input);
            break;

        case Hole:
            pixel = PaintHole(place, input);
            break;

        case Circle:
            pixel = PaintCircle(place, input);
            break;

        case Slice:
            pixel = PaintSlice(place, input);
            break;

        case Strip:
            pixel = PaintStrip(place, input);
            break;

        case Lines:
            pixel = PaintLines(place, input);
            break;

        default:
            pixel = PaintCloud(place, input);
            break;
    }

    pixel.Alpha *= input.Color.a;
    return pixel;
}
