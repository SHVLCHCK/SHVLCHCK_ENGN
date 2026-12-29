// The patterns of materials, worked out from formulas. Each one gives the same average color whether it is seen from near or far: what gets
// smaller than a pixel goes over into its average, and its bumps make the surface rougher.
// One unit here is the size of the pattern. "Footprint" is how much of the pattern one pixel covers.

// In the patterns below, "far" is the average of "near" over a large piece, which was measured on a picture. Measure it again after a change.

// These are the values of MaterialPattern.cs.
static const int PatternWood = 1;
static const int PatternScratches = 2;
static const int PatternBrushed = 3;
static const int PatternStone = 4;
static const int PatternCracks = 5;
static const int PatternGravel = 6;
static const int PatternGrass = 7;
static const int PatternPaving = 8;
static const int PatternSoil = 9;
static const int PatternLava = 10;

struct PatternPoint
{
    float Height;
    float Blend; // How much of the second color is there, from 0 to 1.
    float Shade; // How bright both colors are.
    float BlendOfShade; // The two multiplied. Averages need it, because dark places often have another color too.
    float Rougher;
    float Low; // 1 in the low places, where water gathers and little light gets in.
    float Puddle; // 1 in the wide hollows of the ground, where water stands above the pattern.
    float Glow; // The hottest part of a crack.
    float Ember; // The part around it, which glows in a deeper color.
    float Lost; // Bumps that are too small for a pixel, as the average of the squared slope.
};

PatternPoint CreatePoint(float height, float blend, float shade)
{
    PatternPoint result;
    result.Height = height;
    result.Blend = blend;
    result.Shade = shade;
    result.BlendOfShade = blend * shade;
    result.Rougher = 0.0;
    result.Low = 0.0;
    result.Puddle = 0.0;
    result.Glow = 0.0;
    result.Ember = 0.0;
    result.Lost = 0.0;
    return result;
}

PatternPoint MixPoints(PatternPoint from, PatternPoint to, float share)
{
    from.Height = lerp(from.Height, to.Height, share);
    from.Blend = lerp(from.Blend, to.Blend, share);
    from.Shade = lerp(from.Shade, to.Shade, share);
    from.BlendOfShade = lerp(from.BlendOfShade, to.BlendOfShade, share);
    from.Rougher = lerp(from.Rougher, to.Rougher, share);
    from.Low = lerp(from.Low, to.Low, share);
    from.Puddle = lerp(from.Puddle, to.Puddle, share);
    from.Glow = lerp(from.Glow, to.Glow, share);
    from.Ember = lerp(from.Ember, to.Ember, share);
    from.Lost = lerp(from.Lost, to.Lost, share);
    return from;
}

// Makes both colors brighter or darker, by a factor that is 1 on average.
void ShadeBoth(inout PatternPoint result, float factor)
{
    result.Shade *= factor;
    result.BlendOfShade *= factor;
}

uint FindBits(int3 cell)
{
    uint bits = (uint(cell.x) * 1597334677u) ^ (uint(cell.y) * 3812015801u) ^ (uint(cell.z) * 2798796415u);
    bits = (bits ^ (bits >> 15)) * 2246822519u;
    bits = (bits ^ (bits >> 13)) * 3266489917u;
    return bits ^ (bits >> 16);
}

// Gives three numbers by chance from 0 to 1. The same cell always gives the same ones.
float3 FindChances(int3 cell)
{
    uint bits = FindBits(cell);
    return float3(bits & 1023u, (bits >> 10) & 1023u, (bits >> 20) & 1023u) / 1023.0;
}

// Gives soft waves without a direction, about one in each unit, from about -0.7 to 0.7 and 0 on average.
float FindWaves(float3 place)
{
    float3 start = floor(place);
    int3 cell = int3(start);
    float3 inside = place - start;
    float3 share = inside * inside * inside * ((inside * ((inside * 6.0) - 15.0)) + 10.0);
    float sum = 0.0;

    [unroll]
    for (int corner = 0; corner < 8; corner++)
    {
        int3 step = int3(corner & 1, (corner >> 1) & 1, corner >> 2);
        float3 slope = (FindChances(cell + step) * 2.0) - 1.0;
        float3 weight = lerp(1.0 - share, share, float3(step));
        sum += weight.x * weight.y * weight.z * dot(slope, inside - float3(step));
    }

    return sum;
}

// Gives how much is left of details that come about once in a length of 1, when a pixel covers so much of them.
float FindKept(float footprint)
{
    return 1.0 - smoothstep(0.3, 0.8, footprint);
}

// The same for things that make a clear pattern together. They fade more slowly, so that nobody sees where the pattern ends.
float FindKeptOfPattern(float footprint)
{
    return 1.0 - smoothstep(-3.2, 0.2, log2(max(footprint, 0.0001)));
}

// Gives waves that go away when they get too small for a pixel.
float FindVisibleWaves(float3 place, float footprint)
{
    float kept = FindKept(footprint);
    return kept > 0.0 ? FindWaves(place) * kept : 0.0;
}

// Gives where water would stand on the ground. Things that are higher rise out of it.
float FindPuddle(float2 place, float height, float footprint)
{
    float hollows = FindWaves(float3(place * 0.11, 6.5)) + (0.35 * FindVisibleWaves(float3(place * 0.37, 2.5), footprint * 0.37));
    return smoothstep(0.02, 0.16, hollows - (0.35 * height));
}

// One of the pieces that a plane or space is divided into. Each piece is what is nearest to one middle.
struct PatternCell
{
    int3 Number;
    float3 Place; // Where it was searched.
    float3 ToNearest; // The way from there to the middle of the piece.
    float3 ToSecond; // The way to the middle of the next piece.
    float FromMiddle;
    float FromBorder; // How far the border to the next piece is.
};

// A pattern has at most three kinds of cells. How steep it is needs the same ones again at a place close by, where a search would find nothing new.
static const int MostKindsOfCells = 3;
static PatternCell KnownCells[MostKindsOfCells];
static bool KnowsCells = false;

void Measure(inout PatternCell cell, float3 place)
{
    float3 moved = place - cell.Place;
    float3 toNearest = cell.ToNearest - moved;
    float3 toSecond = cell.ToSecond - moved;
    cell.FromMiddle = length(toNearest);
    cell.FromBorder = dot((toNearest + toSecond) * 0.5, normalize(toSecond - toNearest));
}

PatternCell StartSearch(float3 place)
{
    PatternCell cell;
    cell.Number = 0;
    cell.Place = place;
    cell.ToNearest = 0.0;
    cell.ToSecond = 0.0;
    cell.FromMiddle = 0.0;
    cell.FromBorder = 0.0;
    return cell;
}

PatternCell SearchFlatCell(float2 place, int kind)
{
    int2 start = int2(floor(place)) - 1;
    float2 inside = place - float2(start);
    float nearest = 10.0;
    float second = 10.0;
    PatternCell result = StartSearch(float3(place, 0.0));

    [unroll]
    for (int index = 0; index < 9; index++)
    {
        int2 step = int2(index % 3, index / 3);
        int3 number = int3(start + step, 21 + kind);
        float3 way = float3(float2(step) + 0.12 + (FindChances(number).xy * 0.76) - inside, 0.0);
        float squared = dot(way, way);

        if (squared < nearest)
        {
            second = nearest;
            result.ToSecond = result.ToNearest;
            nearest = squared;
            result.ToNearest = way;
            result.Number = number;
        }
        else if (squared < second)
        {
            second = squared;
            result.ToSecond = way;
        }
    }

    return result;
}

PatternCell SearchCell(float3 place, float turn)
{
    int3 start = int3(floor(place)) - 1;
    float3 inside = place - float3(start);
    float nearest = 10.0;
    float second = 10.0;
    PatternCell result = StartSearch(place);

    [unroll]
    for (int index = 0; index < 27; index++)
    {
        int3 step = int3(index % 3, (index / 3) % 3, index / 9);
        int3 number = start + step;
        float3 chances = FindChances(number);
        float3 way = float3(step) + 0.5 + (0.36 * sin((chances * 6.2832) + (turn * (0.6 + chances.yzx)))) - inside;
        float squared = dot(way, way);

        if (squared < nearest)
        {
            second = nearest;
            result.ToSecond = result.ToNearest;
            nearest = squared;
            result.ToNearest = way;
            result.Number = number;
        }
        else if (squared < second)
        {
            second = squared;
            result.ToSecond = way;
        }
    }

    return result;
}

// Divides a plane into cells of different shapes, about one in each unit.
PatternCell FindFlatCell(float2 place, int kind)
{
    if (!KnowsCells)
    {
        KnownCells[kind] = SearchFlatCell(place, kind);
    }

    PatternCell cell = KnownCells[kind];
    Measure(cell, float3(place, 0.0));
    return cell;
}

// The same in space, for things that can have any shape. The middles of the cells can move around slowly.
PatternCell FindCell(float3 place, float turn, int kind)
{
    if (!KnowsCells)
    {
        KnownCells[kind] = SearchCell(place, turn);
    }

    PatternCell cell = KnownCells[kind];
    Measure(cell, place);
    return cell;
}

// A trunk that lies along X. Each year has light wood that slowly gets darker, and then ends at once.
PatternPoint FindWood(float3 place, float footprint)
{
    float2 across = place.yz + float2(5.7, 11.3);
    across += 1.3 * float2(FindWaves(float3(place.x * 0.09, place.yz * 0.11)), FindWaves(float3(place.x * 0.08, place.yz * 0.13) + 17.3));
    float rings = length(across) + (0.5 * FindWaves(float3(place.x * 0.12, place.yz * 0.45) + 5.1));
    float year = floor(rings);
    float inYear = rings - year;
    float3 chances = FindChances(int3(int(year), 3, 11));
    float soft = clamp(footprint, 0.05, 0.5);
    float late = smoothstep(0.25, 0.95 - soft, inYear) * (1.0 - smoothstep(1.0 - soft, 1.0, inYear));
    late = lerp(0.329, late, FindKept(footprint * 1.8));

    float fibers = FindVisibleWaves(float3(place.x * 0.3, place.yz * 7.0), footprint * 7.5);
    float fineFibers = FindVisibleWaves(float3(place.x * 0.9, place.yz * 19.0) + 3.7, footprint * 20.0);
    float poresKept = FindKept(footprint * 10.0);
    float pores = poresKept > 0.0 ? smoothstep(0.22, 0.4, FindWaves(float3(place.x * 0.55, place.yz * 12.0) + 9.4)) * poresKept : 0.0;
    pores += 0.09 * (1.0 - poresKept);

    float blend = 0.1 + (late * (0.4 + (0.55 * chances.x))) + (0.22 * fibers) + (0.12 * fineFibers) + (0.35 * pores);
    float shade = 1.0 + (0.16 * FindWaves(float3(place.x * 0.05, place.yz * 0.3) + 2.9));
    PatternPoint result = CreatePoint((0.02 * fibers) + (0.006 * fineFibers) - (0.03 * pores), blend, shade);
    result.Rougher = (0.12 * pores) - (0.1 * late);
    result.Low = pores;
    result.Lost = 0.006 * (1.0 - FindKept(footprint * 10.0));
    return result;
}

// Single thin lines in several layers, each in its own cell, so that no line has to be looked for next door.
PatternPoint FindScratches(float2 place, float footprint)
{
    static const int LayerCount = 9;
    static const float LengthOfCell = 2.6;
    static const float WidthOfCell = 0.5;
    float lines = 0.0;
    float depth = 0.0;
    float lost = 0.0;

    for (int layer = 0; layer < LayerCount; layer++)
    {
        float turn = (layer * 2.39996) + 0.4;
        float scale = 0.7 + (layer * 0.32);
        float2 along = float2(cos(turn), sin(turn));
        float2 turned = float2(dot(place, along), dot(place, float2(-along.y, along.x))) * scale + (layer * 3.71);
        float2 cell = floor(turned / float2(LengthOfCell, WidthOfCell));
        float2 inside = turned - ((cell + 0.5) * float2(LengthOfCell, WidthOfCell));
        float3 chances = FindChances(int3(int2(cell), 71 + layer));

        // A slightly bent line that begins and ends softly.
        float slope = ((chances.x * 2.0) - 1.0) * 0.13;
        float bend = ((chances.y * 2.0) - 1.0) * 0.03;
        float halfLength = 0.15 + (1.1 * chances.z * chances.z);
        float away = abs(inside.y - (slope * inside.x) - (bend * ((inside.x * inside.x) - 0.4)));
        float width = (0.002 + (0.009 * chances.y * chances.y * chances.y)) * scale;
        float soft = max(width, footprint * scale);
        float covered = width / soft;
        float inLine = saturate(1.0 - (away / soft)) * saturate((halfLength - abs(inside.x)) * 4.0) * covered * (0.35 + (0.65 * chances.x));
        lines += inLine;
        depth += inLine * width / scale;
        lost += 0.004 * (1.0 - covered);
    }

    PatternPoint result = CreatePoint(-depth * 1.1, min(lines, 1.0), 1.0);
    result.Rougher = 0.25 * min(lines, 1.0);
    result.Low = min(lines, 1.0);
    result.Lost = lost;
    return result;
}

PatternPoint FindBrushed(float3 place, float footprint)
{
    float wide = FindVisibleWaves(float3(place.x * 0.02, place.yz * 1.0), footprint * 0.8);
    float middle = FindVisibleWaves(float3(place.x * 0.05, place.yz * 2.7) + 4.4, footprint * 2.2);
    float fine = FindVisibleWaves(float3(place.x * 0.11, place.yz * 7.1) + 8.8, footprint * 6.0);
    float sum = (0.5 * wide) + (0.7 * middle) + (0.7 * fine);
    PatternPoint result = CreatePoint((0.05 * wide) + (0.04 * middle) + (0.02 * fine), 0.5 + (0.6 * sum), 1.0 + (0.3 * sum));
    result.Rougher = 0.12 * sum;
    result.Lost = 0.02 * (1.0 - FindKept(footprint * 2.2));
    return result;
}

PatternPoint FindStone(float3 place, float footprint)
{
    float3 turned = float3((0.8 * place.x) + (0.6 * place.z), place.y, (0.8 * place.z) - (0.6 * place.x));
    float spots = FindVisibleWaves(place * 0.55, footprint * 0.55);
    float lumps = FindVisibleWaves((turned * 1.3) + 3.1, footprint * 1.3);
    float smallLumps = FindVisibleWaves((place * 2.9) + 7.7, footprint * 2.9);
    float grains = FindVisibleWaves((turned * 6.3) + 1.9, footprint * 6.3);
    float fineGrains = FindVisibleWaves((place * 14.0) + 5.3, footprint * 14.0);

    // Raw rock breaks along edges, so some of the waves have a ridge where they would go through 0.
    float ridgesKept = FindKept(footprint * 1.9);
    float ridges = ridgesKept > 0.0 ? lerp(0.19, abs(FindWaves((turned * 1.7) + 9.2) + (0.35 * smallLumps) + (0.25 * grains)), ridgesKept) : 0.19;
    float colors = (0.75 * spots) + (0.5 * lumps) + (0.35 * smallLumps) + (0.4 * grains) + (0.35 * fineGrains);
    float shade = 1.0 + (0.35 * (0.19 - ridges)) + (0.45 * grains) + (0.5 * fineGrains) + (0.25 * smallLumps);
    PatternPoint result = CreatePoint(
        (0.22 * lumps) + (0.1 * smallLumps) + (0.035 * grains) + (0.012 * fineGrains) - (0.22 * ridges), 0.5 + (0.85 * colors), shade);
    result.Rougher = 0.15 * grains;
    result.Low = lerp(0.35, smoothstep(0.1, -0.12, (0.6 * lumps) + (0.4 * smallLumps)), FindKept(footprint * 2.0));
    result.Lost = (0.012 * (1.0 - FindKept(footprint * 14.0))) + (0.02 * (1.0 - FindKept(footprint * 6.3))) + (0.045 * (1.0 - FindKept(footprint * 2.0)));
    return result;
}

PatternPoint FindNearCracks(float3 place, float footprint)
{
    float3 bent = place + (0.35 * float3(FindWaves(place * 1.7), FindWaves((place * 1.7) + 13.1), FindWaves((place * 1.7) + 29.7)));
    PatternCell cell = FindCell(bent, 0.0, 0);
    float3 chances = FindChances(cell.Number + 57);
    float width = 0.045 * (1.0 + (1.2 * FindWaves(place * 0.8)));
    float soft = max(0.02, footprint * 0.7);
    float crack = 1.0 - smoothstep(width - (soft * 0.5), width + soft, cell.FromBorder);
    float ember = exp(-max(cell.FromBorder - width, 0.0) * 20.0);
    float edge = smoothstep(0.0, 0.16, cell.FromBorder);
    float grains = FindVisibleWaves(place * 5.0, footprint * 5.0);
    float fineGrains = FindVisibleWaves((place * 13.0) + 3.3, footprint * 13.0);

    PatternPoint near = CreatePoint((0.1 * edge) + (0.03 * grains) + (0.01 * fineGrains), chances.x * 0.7, (0.75 + (0.5 * chances.y)) * (1.0 - (0.9 * crack)));
    near.Low = 1.0 - edge;
    near.Glow = crack;
    near.Ember = ember * 0.15;
    ShadeBoth(near, 1.0 + (0.5 * grains) + (0.4 * fineGrains));
    return near;
}

PatternPoint FindCracks(float3 place, float footprint)
{
    PatternPoint far = CreatePoint(0.065, 0.35, 0.786);
    far.BlendOfShade = 0.275;
    far.Low = 0.351;
    far.Glow = 0.237;
    far.Ember = 0.059;
    far.Lost = 0.08;

    float kept = FindKeptOfPattern(footprint);
    PatternPoint result = far;

    if (kept > 0.0)
    {
        result = MixPoints(far, FindNearCracks(place, footprint), kept);
    }

    return result;
}

// The crust is broken twice: into plates that swim, and each of them into smaller ones that are nearly closed.
PatternPoint FindNearLava(float3 place, float footprint)
{
    float slow = PatternSeconds * 0.12;
    float3 swimming = place + (0.4 * float3(
        FindWaves((place * 1.2) + float3(0.0, slow, 0.0)),
        FindWaves((place * 1.2) + float3(13.1, 0.0, slow)),
        FindWaves((place * 1.2) + float3(slow, 29.7, 0.0))));
    PatternCell plate = FindCell(swimming, slow * 2.0, 0);
    PatternCell piece = FindCell((swimming * 2.6) + 7.0, slow, 1);
    float3 chances = FindChances(plate.Number + 91);
    float heat = 0.5 + (0.9 * FindWaves((place * 0.7) + float3(slow, 0.0, 5.0)));
    float width = 0.008 + (0.055 * saturate(heat) * saturate(heat));
    float soft = max(0.03, footprint * 0.7);
    float crack = 1.0 - smoothstep(width - (soft * 0.5), width + soft, plate.FromBorder);
    float smallCrack = (1.0 - smoothstep(0.0, 0.09 + footprint, piece.FromBorder)) * saturate((heat * 1.8) - 0.75);
    float edge = smoothstep(0.0, 0.22, plate.FromBorder);
    float ropes = FindVisibleWaves(float3(place.x * 2.0, place.y * 5.0, place.z * 5.0) + (2.0 * swimming.yzx), footprint * 5.0);
    float grains = FindVisibleWaves((place * 11.0) + 3.3, footprint * 11.0);

    PatternPoint near = CreatePoint((0.16 * edge) + (0.05 * smoothstep(0.0, 0.12, piece.FromBorder)) + (0.05 * ropes) + (0.012 * grains), chances.x, 0.7 + (0.6 * chances.y));
    near.Low = 1.0 - edge;
    near.Glow = max(crack, smallCrack * 0.12);
    near.Ember = (exp(-max(plate.FromBorder - width, 0.0) * 22.0) * 0.12) + (smallCrack * 0.1);
    ShadeBoth(near, 1.0 + (0.7 * ropes) + (0.5 * grains));
    return near;
}

PatternPoint FindLava(float3 place, float footprint)
{
    PatternPoint far = CreatePoint(0.122, 0.502, 0.999);
    far.BlendOfShade = 0.501;
    far.Low = 0.451;
    far.Glow = 0.156;
    far.Ember = 0.041;
    far.Lost = 0.2;

    float kept = FindKeptOfPattern(footprint * 1.2);
    PatternPoint result = far;

    if (kept > 0.0)
    {
        result = MixPoints(far, FindNearLava(place, footprint), kept);
    }

    return result;
}

// Gives one layer of round stones: a height from 0 at the border to 1, and what is different on each stone.
float FindPebble(float2 place, int kind, float softness, out float3 chances)
{
    PatternCell cell = FindFlatCell(place, kind);
    chances = FindChances(cell.Number + int3(0, 0, 500));

    // The border alone would give stones with corners. The way to the middle rounds them off.
    float fromBorder = cell.FromBorder - 0.02;
    float fromEdge = (0.42 + (0.2 * chances.y)) - cell.FromMiddle;
    float nearer = saturate(0.5 + ((fromEdge - fromBorder) * 2.5));
    float inside = lerp(fromEdge, fromBorder, nearer) - (0.2 * nearer * (1.0 - nearer));
    float round = saturate(inside / (0.3 + softness));
    return sqrt(saturate(1.0 - ((1.0 - round) * (1.0 - round))));
}

PatternPoint FindNearGravel(float2 place, float footprint)
{
    float2 bent = place + (0.16 * float2(FindWaves(float3(place * 1.9, 0.5)), FindWaves(float3(place * 1.9, 7.5))));
    float3 large;
    float3 small;
    float3 tiny;
    float largeHeight = FindPebble(bent * 0.8, 0, footprint * 0.8, large);
    float smallHeight = FindPebble((bent * 1.9) + 4.7, 1, footprint * 1.9, small);
    float tinyHeight = FindPebble((bent * 4.1) + 1.3, 2, footprint * 4.1, tiny);

    // Only some of the cells have a large stone. The others show the smaller ones below.
    float lies = step(0.45, large.z);
    float heights[3];
    heights[0] = lies * largeHeight * (0.55 + (0.25 * large.x));
    heights[1] = smallHeight * (0.22 + (0.2 * small.z));
    heights[2] = tinyHeight * 0.14;
    bool isLarge = heights[0] > max(heights[1], heights[2]);
    bool isSmall = !isLarge && heights[1] > heights[2];
    float height = isLarge ? heights[0] : isSmall ? heights[1] : heights[2];
    float3 chances = isLarge ? large : isSmall ? small : tiny;
    float round = isLarge ? largeHeight : isSmall ? smallHeight : tinyHeight;
    float grains = FindVisibleWaves(float3(place * 7.0, chances.x * 9.0), footprint * 7.0);

    PatternPoint near = CreatePoint(height * 0.55, chances.x, (0.62 + (0.6 * chances.y)) * lerp(0.22, 1.08, round) * lerp(0.72, 1.0, saturate(height * 2.2)));
    near.Low = saturate(1.0 - (height * 2.6));
    ShadeBoth(near, 1.0 + (0.35 * grains));
    return near;
}

PatternPoint FindGravel(float2 place, float footprint)
{
    PatternPoint far = CreatePoint(0.159, 0.502, 0.697);
    far.BlendOfShade = 0.35;
    far.Low = 0.382;
    far.Lost = 0.2;

    float kept = FindKeptOfPattern(footprint);
    PatternPoint result = far;

    if (kept > 0.0)
    {
        result = MixPoints(far, FindNearGravel(place, footprint), kept);
    }

    float patches = (0.3 * FindVisibleWaves(float3(place * 0.09, 3.0), footprint * 0.09)) + (0.2 * FindVisibleWaves(float3(place * 0.31, 8.0), footprint * 0.31));
    ShadeBoth(result, 1.0 + patches);
    result.Puddle = FindPuddle(place * 0.4, result.Height, footprint * 0.4);
    return result;
}

// Blades that lie on top of each other in many layers. The lowest are the darkest, because less light gets there.
PatternPoint FindNearGrass(float2 place, float footprint)
{
    static const int LayerCount = 11;
    float height = 0.0;
    float blend = 0.35;
    float shade = 0.16;

    [loop]
    for (int layer = 0; layer < LayerCount; layer++)
    {
        float turn = layer * 2.39996;
        float2 turned = float2((place.x * cos(turn)) + (place.y * sin(turn)), (place.y * cos(turn)) - (place.x * sin(turn))) * 1.25 + (layer * 5.37);
        float2 cell = floor(turned);
        float3 chances = FindChances(int3(int2(cell), 131 + layer));
        float2 inside = turned - cell - 0.5;
        float angle = (chances.x * 1.8) - 0.9;
        float2 along = float2(cos(angle), sin(angle));
        float onBlade = dot(inside, along);
        float tip = saturate((onBlade + 0.45) / 0.9);
        float away = dot(inside, float2(-along.y, along.x)) - (((chances.y * 2.0) - 1.0) * 0.5 * ((onBlade * onBlade) - 0.1));
        float width = 0.075 * (1.0 - (tip * tip * 0.85)) + 0.004;
        float soft = max(footprint * 1.25, 0.012);
        float covers = saturate((width - abs(away)) / soft + 0.5) * saturate((0.45 - abs(onBlade)) / soft + 0.5);
        float level = (layer + 1.0) / LayerCount;
        float bladeShade = (0.3 + (0.75 * level)) * (0.55 + (0.75 * tip)) * (0.8 + (0.4 * chances.z));

        // One half of a blade is turned to the light and the other one away from it.
        float bladeHeight = (0.45 * level) + (0.3 * tip) + (0.25 * ((chances.y * 2.0) - 1.0) * away / width);
        height = lerp(height, bladeHeight, covers);
        blend = lerp(blend, (0.25 * chances.y) + (0.5 * tip * chances.z), covers);
        shade = lerp(shade, bladeShade, covers);
    }

    PatternPoint near = CreatePoint(height * 0.3, blend, shade);
    near.Low = saturate(1.0 - (height * 1.6));
    return near;
}

PatternPoint FindGrass(float2 place, float footprint)
{
    PatternPoint far = CreatePoint(0.087, 0.266, 0.517);
    far.BlendOfShade = 0.135;
    far.Low = 0.544;
    far.Lost = 0.2;

    float kept = FindKeptOfPattern(footprint * 2.4);
    PatternPoint result = far;

    if (kept > 0.0)
    {
        result = MixPoints(far, FindNearGrass(place, footprint), kept);
    }

    float patches = FindVisibleWaves(float3(place * 0.035, 3.0), footprint * 0.035) + (0.6 * FindVisibleWaves(float3(place * 0.13, 8.0), footprint * 0.13));
    float tufts = FindVisibleWaves(float3(place * 0.6, 5.0), footprint * 0.6);
    result.Blend += 0.45 * patches;
    result.BlendOfShade += 0.45 * patches * result.Shade;
    ShadeBoth(result, 1.0 + (0.35 * tufts));
    return result;
}

// Gives where the joint before a stone is. They are not all equally wide.
float FindJoint(float number, float row)
{
    return number + ((FindChances(int3(int(number), int(row), 211)).x - 0.5) * 0.5);
}

PatternPoint FindNearPaving(float2 place, float footprint)
{
    static const float LengthOfStone = 1.55;
    float2 bent = place + (0.035 * float2(FindWaves(float3(place * 1.4, 0.5)), FindWaves(float3(place * 1.4, 7.5))));
    float row = floor(bent.y);
    float along = (bent.x / LengthOfStone) + (FindChances(int3(int(row), 5, 77)).x * 7.0);
    float number = floor(along);
    number += along < FindJoint(number, row) ? -1.0 : along >= FindJoint(number + 1.0, row) ? 1.0 : 0.0;
    float2 toJoint = float2(
        min(along - FindJoint(number, row), FindJoint(number + 1.0, row) - along) * LengthOfStone,
        min(bent.y - row, 1.0 - (bent.y - row)));

    // The corners of a stone are round.
    static const float CornerRadius = 0.16;
    float fromJoint = CornerRadius - length(max(CornerRadius - toJoint, 0.0));
    float chips = 0.02 * FindVisibleWaves(float3(place * 4.3, 2.0), footprint * 4.3);
    float3 chances = FindChances(int3(int(number), int(row), 307));
    float2 tilt = (FindChances(int3(int(number), int(row), 409)).xy - 0.5) * 0.05;
    float soft = max(0.02, footprint * 0.7);
    float stone = smoothstep(0.045 - soft, 0.045 + soft, fromJoint + chips);
    float round = smoothstep(0.03, 0.155, fromJoint + chips);
    float middleOfStone = (bent.x / LengthOfStone) - (along - number) + 0.5;
    float leaning = ((bent.x - (middleOfStone * LengthOfStone)) * tilt.x) + ((bent.y - row - 0.5) * tilt.y);
    float grains = FindVisibleWaves(float3(place * 6.0, 1.0), footprint * 6.0);
    float fineGrains = FindVisibleWaves(float3(place * 17.0, 4.0), footprint * 17.0);
    float spots = FindVisibleWaves(float3(place * 1.6, chances.z * 20.0), footprint * 1.6);

    PatternPoint near = CreatePoint(
        (0.1 * round) + (stone * (leaning + (0.05 * chances.z))) + (0.02 * grains) + (0.006 * fineGrains),
        1.0 - stone,
        lerp(0.55, 0.72 + (0.56 * chances.x), stone) * lerp(0.75, 1.0, round));
    near.Low = 1.0 - round;
    ShadeBoth(near, 1.0 + (0.35 * grains) + (0.4 * fineGrains) + (0.35 * spots));
    near.Lost = (0.012 * (1.0 - FindKept(footprint * 6.0))) + (0.008 * (1.0 - FindKept(footprint * 17.0)));
    return near;
}

PatternPoint FindPaving(float2 place, float footprint)
{
    PatternPoint far = CreatePoint(0.093, 0.15, 0.878);
    far.BlendOfShade = 0.067;
    far.Low = 0.283;
    far.Lost = 0.09;

    float kept = FindKeptOfPattern(footprint * 0.8);
    PatternPoint result = far;

    if (kept > 0.0)
    {
        result = MixPoints(far, FindNearPaving(place, footprint), kept);
    }

    float patches = 0.35 * FindVisibleWaves(float3(place * 0.12, 3.0), footprint * 0.12);
    ShadeBoth(result, 1.0 + patches);
    result.Puddle = FindPuddle(place * 1.3, result.Height, footprint * 1.3);
    return result;
}

PatternPoint FindNearSoil(float2 place, float footprint)
{
    float2 bent = place + (0.3 * float2(FindWaves(float3(place * 1.3, 0.5)), FindWaves(float3(place * 1.3, 7.5))));
    float3 crumb;
    float3 stone;
    float lumpHeight = saturate(0.5 + (0.9 * FindWaves(float3(bent * 0.8, 4.0))) + (0.5 * FindWaves(float3(place * 1.9, 9.0))));
    float crumbHeight = FindPebble((bent * 2.3) + 2.1, 0, 0.15 + (footprint * 2.3), crumb);
    float stoneHeight = FindPebble((bent * 1.1) + 8.3, 1, footprint, stone);
    float lies = step(0.965, stone.z) * smoothstep(0.1, 0.3, stoneHeight);
    float grains = FindVisibleWaves(float3(place * 6.0, 2.0), footprint * 6.0);
    float fineGrains = FindVisibleWaves(float3(place * 15.0, 5.0), footprint * 15.0);
    float height = (0.3 * lumpHeight) + (0.13 * crumbHeight * (0.3 + (0.7 * crumb.x)));
    height = lerp(height, 0.34 + (0.2 * stoneHeight), lies);

    PatternPoint near = CreatePoint(
        height,
        lerp(0.12 + (0.35 * crumb.y), 1.0, lies),
        lerp((0.65 + (0.4 * crumb.z)) * lerp(0.45, 1.15, crumbHeight) * lerp(0.7, 1.08, lumpHeight), 1.15 * lerp(0.5, 1.0, stoneHeight), lies));
    near.Low = saturate(1.0 - (height * 3.0));
    near.Height += (0.03 * grains) + (0.012 * fineGrains);
    near.Lost = (0.02 * (1.0 - FindKept(footprint * 6.0))) + (0.02 * (1.0 - FindKept(footprint * 15.0)));
    ShadeBoth(near, 1.0 + (0.6 * grains) + (0.6 * fineGrains));
    return near;
}

PatternPoint FindSoil(float2 place, float footprint)
{
    PatternPoint far = CreatePoint(0.191, 0.31, 0.566);
    far.BlendOfShade = 0.186;
    far.Low = 0.437;
    far.Lost = 0.12;

    float kept = FindKeptOfPattern(footprint * 1.2);
    PatternPoint result = far;

    if (kept > 0.0)
    {
        result = MixPoints(far, FindNearSoil(place, footprint), kept);
    }

    float hills = FindVisibleWaves(float3(place * 0.5, 2.0), footprint * 0.5);
    float patches = (0.45 * FindVisibleWaves(float3(place * 0.07, 3.0), footprint * 0.07)) + (0.35 * hills);
    result.Height += 0.12 * hills;
    ShadeBoth(result, 1.0 + patches);
    result.Puddle = FindPuddle(place, result.Height, footprint);
    return result;
}

// One color with soft bumps, such as hammered metal.
PatternPoint FindPlain(float3 place, float footprint)
{
    PatternPoint result = CreatePoint(0.0, 0.0, 1.0);

    if (Bumps > 0.0)
    {
        result.Height = 0.3 * (FindVisibleWaves(place, footprint) + (0.3 * FindVisibleWaves((place * 2.3) + 3.7, footprint * 2.3)));
        result.Lost = 0.05 * (1.0 - FindKept(footprint));
        result.Low = lerp(0.3, smoothstep(0.05, -0.1, result.Height), FindKept(footprint));
    }

    return result;
}

// Whether the pattern lies in a plane. It is then laid on each side of a thing on its own.
bool IsFlatPattern()
{
    int pattern = int(PatternNumber);
    return pattern == PatternScratches || (pattern >= PatternGravel && pattern <= PatternSoil);
}

PatternPoint FindPatternPoint(float3 place, int axis, float footprint)
{
    float2 onPlane = axis == 0 ? float2(place.z + 31.7, place.y) : axis == 1 ? place.xz : float2(place.x + 17.3, place.y);

    [branch]
    switch (int(PatternNumber))
    {
        case PatternWood:
            return FindWood(place, footprint);
        case PatternScratches:
            return FindScratches(onPlane, footprint);
        case PatternBrushed:
            return FindBrushed(axis == 0 ? place.zyx : place, footprint);
        case PatternStone:
            return FindStone(place, footprint);
        case PatternCracks:
            return FindCracks(place, footprint);
        case PatternGravel:
            return FindGravel(onPlane, footprint);
        case PatternGrass:
            return FindGrass(onPlane, footprint);
        case PatternPaving:
            return FindPaving(onPlane, footprint);
        case PatternSoil:
            return FindSoil(onPlane, footprint);
        case PatternLava:
            return FindLava(place, footprint);
        default:
            return FindPlain(place, footprint);
    }
}

struct Covering
{
    PatternPoint Average;
    float3 Slope; // How the height grows in the world, along the surface and across it.
};

// Works out the pattern for one pixel. A pixel of a floor that is seen flat covers a long and narrow piece of it, so several places on that are
// needed. For each place, the heights beside it say how steep it is.
Covering FindCovering(float3 position, float3 normal)
{
    static const float MostPlaces = 4.0;
    float3x3 toPattern = float3x3(ToPatternX.xyz, ToPatternY.xyz, ToPatternZ.xyz);
    float3 place = mul(toPattern, position) + float3(ToPatternX.w, ToPatternY.w, ToPatternZ.w);
    float3 perPixelX = ddx(place);
    float3 perPixelY = ddy(place);
    float lengthX = length(perPixelX);
    float lengthY = length(perPixelY);
    float3 longSide = lengthX > lengthY ? perPixelX : perPixelY;
    float longest = max(lengthX, lengthY);
    float shortest = max(length(cross(perPixelX, perPixelY)) / max(longest, 0.0000001), 0.0000001);
    float placeCount = clamp(ceil(longest / (shortest * 1.5)), 1.0, MostPlaces);
    float footprint = max(shortest, longest / placeCount);
    float stepLength = max(footprint * 0.5, 0.0015);

    // The sides of a flat pattern that look the same way get it from the same direction, and those in between get a mix.
    float3 facing = abs(mul(toPattern, normal)) * PatternSize;
    float3 weights = float3(0.0, 1.0, 0.0);
    int firstAxis = 1;
    int lastAxis = 1;

    if (IsFlatPattern())
    {
        weights = saturate((facing / max(facing.x, max(facing.y, facing.z)) - 0.72) / 0.28);
        weights /= weights.x + weights.y + weights.z;
        firstAxis = 0;
        lastAxis = 2;
    }
    else if (int(PatternNumber) == PatternBrushed)
    {
        // On the ends of a thing, the marks would look out of it. They go along Z there.
        weights.x = smoothstep(0.86, 0.94, facing.x);
        weights.y = 1.0 - weights.x;
        firstAxis = 0;
    }

    // Only how the height changes along the surface matters.
    float3 facingInPattern = normalize(mul(toPattern, normal));
    float3 other = abs(facingInPattern.y) < 0.9 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
    float3 sides[2];
    sides[0] = normalize(cross(other, facingInPattern));
    sides[1] = cross(facingInPattern, sides[0]);

    Covering result;
    result.Average = CreatePoint(0.0, 0.0, 0.0);
    result.Slope = 0.0;
    float3 slope = 0.0;

    [loop]
    for (int axis = firstAxis; axis <= lastAxis; axis++)
    {
        if (weights[axis] <= 0.001)
        {
            continue;
        }

        [loop]
        for (int index = 0; index < int(placeCount); index++)
        {
            float3 middle = place + (longSide * (((index + 0.5) / placeCount) - 0.5));
            float weight = weights[axis] / placeCount;
            float height = 0.0;

            [loop]
            for (int side = 0; side < 3; side++)
            {
                float3 aside = side == 0 ? 0.0 : sides[side - 1] * stepLength;

                if (side > 0 && Bumps == 0.0)
                {
                    break;
                }

                KnowsCells = side > 0;
                PatternPoint found = FindPatternPoint(middle + aside, axis, footprint);

                if (side == 0)
                {
                    height = found.Height;
                    result.Average.Blend += found.Blend * weight;
                    result.Average.Shade += found.Shade * weight;
                    result.Average.BlendOfShade += found.BlendOfShade * weight;
                    result.Average.Rougher += found.Rougher * weight;
                    result.Average.Low += found.Low * weight;
                    result.Average.Puddle += found.Puddle * weight;
                    result.Average.Glow += found.Glow * weight;
                    result.Average.Ember += found.Ember * weight;
                    result.Average.Lost += found.Lost * weight;
                }
                else
                {
                    slope += sides[side - 1] * ((found.Height - height) / stepLength * weight);
                }
            }
        }
    }

    // The ways to the pattern are one unit of the pattern long, so they also turn the slope back into the world.
    result.Slope = mul(slope, toPattern) * PatternSize;
    return result;
}

// Gives the color of a point on the linear scale. Both colors get the same shade.
float3 FindPatternColor(PatternPoint covering)
{
    float shade = lerp(1.0, covering.Shade, PatternStrength);
    float blend = clamp(PatternStrength * lerp(covering.Blend, covering.BlendOfShade, PatternStrength), 0.0, shade);
    return max((MaterialColor * (shade - blend)) + (PatternColor * blend), 0.0);
}

// Gives the light of the thing itself. Around the hottest places, a glow has less of the colors that it has little of.
float3 FindPatternGlow(PatternPoint covering)
{
    int pattern = int(PatternNumber);

    if (pattern != PatternCracks && pattern != PatternLava)
    {
        return GlowLight;
    }

    float brightest = max(max(GlowLight.r, max(GlowLight.g, GlowLight.b)), 0.0001);
    return GlowLight * (covering.Glow + (covering.Ember * GlowLight / brightest));
}
