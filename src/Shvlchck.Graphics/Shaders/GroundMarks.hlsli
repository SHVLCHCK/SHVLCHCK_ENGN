// The marks in the ground: footprints, wheel tracks and what else was pressed in. The mesh stays flat, so this follows the way of the view down
// into each mark, and then the way of the light out of it again.
// It needs MaterialNumbers.hlsli.

#ifdef HAS_WEATHER
Texture2D<float2> MarkPicture : register(t5, space2);
SamplerState MarkSampler : register(s5, space2);
#else
Texture2D<float2> MarkPicture : register(t3, space2);
SamplerState MarkSampler : register(s3, space2);
#endif

struct Mark
{
    float Share; // How much of it one sees, from 0 to 1.
    float Pressed; // How trodden the ground is.
    float Deep; // How deep the place is, as a part of the deepest one.
    float3 Slope; // How the ground rises along X and Z.
    float Sun; // How much of the sun gets into the mark.
    float Open; // How much of the surroundings the place sees.
};

// The mark that belongs to the pixel that is worked out.
static Mark MarkHere;

static const int FewestSteps = 6;
static const int MostSteps = 32;
static const int StepsToSun = 10;

// The ground beside a mark is never higher than this part of the deepest mark.
static const float HighestRim = 0.6;

Mark CreateNoMark()
{
    Mark mark;
    mark.Share = 0.0;
    mark.Pressed = 0.0;
    mark.Deep = 0.0;
    mark.Slope = 0.0;
    mark.Sun = 1.0;
    mark.Open = 1.0;
    return mark;
}

float2 ReadMark(float2 place, float level)
{
    return MarkPicture.SampleLevel(MarkSampler, place * Memory.PicturesPerUnit, level);
}

// Gives how far one goes to the side for each unit up along a way, seen from the slope on which the marks lie.
float2 FindAside(float3 way, float3 normal, float leastRise)
{
    float rise = way.y + (dot(normal.xz, way.xz) / max(normal.y, 0.2));
    return way.xz / max(rise, leastRise);
}

// Goes down along the way of the view until it meets the ground. Gives the place there, and how high it is.
float3 FindSeenPlace(float2 place, float2 aside, float level)
{
    float top = Memory.MostDepth * HighestRim;

    // With steps wider than a cell, it would go through the walls of a mark without seeing them.
    float wayAside = length(aside) * (top + Memory.MostDepth);
    int steps = int(clamp(ceil(wayAside / (Memory.CellSize * 0.8)), float(FewestSteps), float(MostSteps)));
    float stepDown = (top + Memory.MostDepth) / steps;
    float height = top;
    float above = top - ReadMark(place + (aside * top), level).x;

    [loop]
    for (int index = 0; index < steps; index++)
    {
        float next = height - stepDown;
        float nextAbove = next - ReadMark(place + (aside * next), level).x;

        if (nextAbove <= 0.0)
        {
            // Between the last two places, both the way and the ground are nearly straight.
            height -= stepDown * saturate(above / max(above - nextAbove, 0.00001));
            break;
        }

        height = next;
        above = nextAbove;
    }

    return float3(place + (aside * height), height);
}

// Gives how much of the sun arrives at a place in a mark. The farther away the edge is that hides it, the softer is its shadow.
float FindSunInMark(float2 place, float height, float2 aside, float level)
{
    float top = Memory.MostDepth * HighestRim;
    float hidden = 0.0;

    [loop]
    for (int index = 1; index <= StepsToSun; index++)
    {
        float up = (top - height) * index / StepsToSun;
        float ground = ReadMark(place + (aside * up), level).x;
        hidden = max(hidden, (ground - height - up) / (Memory.MostDepth * (0.03 + (0.12 * index / StepsToSun))));
    }

    return 1.0 - saturate(hidden);
}

Mark FindMark(float3 position, float3 normal, float3 toViewer)
{
    float2 perPixelX = ddx(position.xz);
    float2 perPixelY = ddy(position.xz);
    Mark mark = CreateNoMark();
    float share = FindShareOfMemory(Memory, position.xz) * saturate((normal.y - 0.4) * 4.0);

    // A small copy of the picture tells whether there is anything near. Most of the ground has no marks.
    if (share <= 0.0 || ReadMark(position.xz, 5.0).y <= 0.0)
    {
        return mark;
    }

    float broad = max(length(perPixelX), length(perPixelY));
    float narrow = max(min(length(perPixelX), length(perPixelY)), broad * 0.125);
    float level = max(log2(narrow / Memory.CellSize), 0.0);

    // Far away, a mark is smaller than a pixel, and nobody sees its walls.
    float near = (1.0 - smoothstep(1.0, 3.0, narrow / Memory.CellSize)) * (1.0 - smoothstep(1.5, 5.0, broad / Memory.CellSize));
    float3 seen = float3(position.xz, ReadMark(position.xz, level).x);

    if (near > 0.0)
    {
        seen = lerp(seen, FindSeenPlace(position.xz, FindAside(toViewer, normal, 0.3), level), near);
    }

    // The neighbors say how steep the ground is. Each of them is the average of the piece of ground that the pixel covers.
    float apart = max(Memory.CellSize, narrow);
    float2 center = seen.xy * Memory.PicturesPerUnit;
    float offset = apart * Memory.PicturesPerUnit;
    float2 alongX = perPixelX * Memory.PicturesPerUnit;
    float2 alongY = perPixelY * Memory.PicturesPerUnit;
    float left = MarkPicture.SampleGrad(MarkSampler, center - float2(offset, 0.0), alongX, alongY).x;
    float right = MarkPicture.SampleGrad(MarkSampler, center + float2(offset, 0.0), alongX, alongY).x;
    float back = MarkPicture.SampleGrad(MarkSampler, center - float2(0.0, offset), alongX, alongY).x;
    float front = MarkPicture.SampleGrad(MarkSampler, center + float2(0.0, offset), alongX, alongY).x;
    float2 here = MarkPicture.SampleGrad(MarkSampler, center, alongX, alongY);
    float around = ReadMark(seen.xy, max(level, 3.0)).x;

    mark.Share = share;
    mark.Pressed = here.y * share;
    mark.Deep = saturate(-here.x / Memory.MostDepth) * share;
    mark.Slope = float3(right - left, 0.0, front - back) * (share / (2.0 * apart));
    mark.Open = lerp(1.0, clamp(1.0 - ((around - here.x) / (Memory.MostDepth * 0.9)), 0.35, 1.08), share);

    if (near > 0.0 && TowardLight.y > 0.02)
    {
        float sun = FindSunInMark(seen.xy, seen.z, FindAside(TowardLight, normal, 0.12), level);
        mark.Sun = lerp(1.0, sun, near * share);
    }

    return mark;
}

// Takes a part of a mark away, where the ground itself is too hard for it.
Mark WeakenMark(Mark mark, float share)
{
    Mark weak;
    weak.Share = mark.Share * share;
    weak.Pressed = mark.Pressed * share;
    weak.Deep = mark.Deep * share;
    weak.Slope = mark.Slope * share;
    weak.Sun = lerp(1.0, mark.Sun, share);
    weak.Open = lerp(1.0, mark.Open, share);
    return weak;
}

#ifdef HAS_WEATHER

// Presses the snow together. A thin layer goes away below a foot, and in a deep one the light gets a little blue.
Weathered PressSnow(Weathered weathered, Mark mark)
{
    float thin = saturate(1.35 - (Weather.Cover * 1.5));
    Weathered pressed = weathered;
    pressed.Snow *= 1.0 - (mark.Pressed * thin);
    pressed.SnowSlope = (weathered.SnowSlope * (1.0 - (0.7 * mark.Pressed))) + mark.Slope;
    pressed.SnowShade *= 1.0 - (0.06 * mark.Pressed);
    return pressed;
}

float3 FindSnowColor(Weathered weathered, Mark mark)
{
    return Weather.SnowColor * (weathered.SnowShade * lerp(1.0, float3(0.8, 0.9, 1.02), mark.Deep));
}

#endif
