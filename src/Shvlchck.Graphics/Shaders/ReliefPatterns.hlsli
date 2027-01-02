// What can be cut into something with a raised edge. ReliefPattern in ReliefLook.cs has the same numbers.
// Each pattern gives how deep it is cut at a place, from 0 to 1.

static const uint HasCracks = 1;
static const uint HasScales = 2;
static const uint HasWaves = 3;
static const uint HasRays = 4;
static const uint HasCells = 5;
static const uint HasLines = 6;
static const uint HasVeins = 7;

// Two numbers from 0 to 1 that seem random, but are always the same for a place.
float2 FindChances(float2 cell)
{
    float3 mixed = frac(float3(cell.xyx) * float3(0.1031, 0.1030, 0.0973));
    mixed += dot(mixed, mixed.yzx + 33.33);
    return frac((mixed.xx + mixed.yz) * mixed.zy);
}

// Soft hills, from 0 to 1.
float FindHills(float2 place)
{
    float2 cell = floor(place);
    float2 inside = place - cell;
    float2 soft = inside * inside * (3.0 - (2.0 * inside));
    float lower = lerp(FindChances(cell).x, FindChances(cell + float2(1.0, 0.0)).x, soft.x);
    float upper = lerp(FindChances(cell + float2(0.0, 1.0)).x, FindChances(cell + 1.0).x, soft.x);
    return lerp(lower, upper, soft.y);
}

float FindRoughHills(float2 place)
{
    return (FindHills(place) * 0.55) + (FindHills((place * 2.1) + 17.0) * 0.3) + (FindHills((place * 4.3) + 41.0) * 0.15);
}

float FindCracks(float2 place)
{
    float2 cell = floor(place);
    float nearest = 8.0;
    float second = 8.0;

    for (int row = -1; row <= 1; row++)
    {
        for (int column = -1; column <= 1; column++)
        {
            float2 neighbor = cell + float2(column, row);
            float2 way = neighbor + 0.1 + (FindChances(neighbor) * 0.8) - place;
            float away = dot(way, way);
            second = min(second, max(away, nearest));
            nearest = min(nearest, away);
        }
    }

    return 1.0 - smoothstep(0.02, 0.14, sqrt(second) - sqrt(nearest));
}

float FindScales(float2 place)
{
    // Each row covers a part of the one below it, and lies half a scale further.
    float row = floor(place.y * 2.0);

    for (int rowStep = 0; rowStep <= 1; rowStep++)
    {
        float scaleRow = row + rowStep;
        float2 middle = float2(0.5 * frac(scaleRow * 0.5) * 2.0, (scaleRow * 0.5) + 0.5);
        float2 way = float2(frac(place.x - middle.x + 0.5) - 0.5, place.y - middle.y);
        float away = length(way);

        if (away < 0.56)
        {
            return smoothstep(0.42, 0.56, away);
        }
    }

    return 0.0;
}

float FindCells(float2 place)
{
    float2 size = float2(1.0, 1.7320508);
    float2 first = (frac(place / size) - 0.5) * size;
    float2 second = (frac((place / size) + 0.5) - 0.5) * size;
    float2 way = abs(dot(first, first) < dot(second, second) ? first : second);
    float toEdge = 0.5 - max(way.x, dot(way, float2(0.5, 0.8660254)));
    return 1.0 - smoothstep(0.03, 0.10, toEdge);
}

// The distance to the edge is below 0.
float FindPattern(float2 place, float toEdge, uint pattern, float size, float chance)
{
    float2 at = (place / size) + (chance * 61.0);

    if (pattern == HasCracks)
    {
        return FindCracks(at + (FindHills(at * 2.0) * 0.35));
    }

    if (pattern == HasScales)
    {
        return FindScales(at);
    }

    if (pattern == HasWaves)
    {
        float swing = sin(at.x * 3.1415927) * 0.18;
        return smoothstep(0.55, 1.0, abs((frac(at.y + swing) * 2.0) - 1.0));
    }

    if (pattern == HasRays)
    {
        float turn = atan2(place.y, place.x) * 24.0 / 6.2831853;
        return smoothstep(0.3, 1.0, abs((frac(turn) * 2.0) - 1.0)) * saturate(length(place) / size);
    }

    if (pattern == HasCells)
    {
        return FindCells(at);
    }

    if (pattern == HasLines)
    {
        return smoothstep(0.62, 0.9, abs((frac(toEdge / size) * 2.0) - 1.0));
    }

    if (pattern == HasVeins)
    {
        float2 bent = at + (float2(FindHills(at * 0.9), FindHills((at * 0.9) + 29.0)) * 2.4);
        float first = abs(FindHills(float2(bent.x * 1.6, bent.y * 0.7)) - 0.5);
        float second = abs(FindHills((bent * 1.9) + 11.0) - 0.5);
        return max(1.0 - smoothstep(0.015, 0.075, first), 0.6 * (1.0 - smoothstep(0.01, 0.05, second)));
    }

    return 0.0;
}
