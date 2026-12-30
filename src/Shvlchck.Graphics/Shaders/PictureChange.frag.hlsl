// Goes from one picture to the next. At 0 only the old one is seen, and at 1 only the new one.

#include "PictureNoise.hlsli"
#include "PictureChangeNumbers.hlsli"

Texture2D<float4> OldPicture : register(t0, space2);
SamplerState OldPictureSampler : register(s0, space2);
Texture2D<float4> NewPicture : register(t1, space2);
SamplerState NewPictureSampler : register(s1, space2);

static const int Fade = 0; // These are the numbers of ChangeForm.cs.
static const int Circle = 1;
static const int Wipe = 2;
static const int BigPixels = 3;
static const int Melting = 4;
static const int Blinds = 5;
static const int Slash = 6;
static const int Burning = 7;
static const int Shattering = 8;
static const int TvOff = 9;

float3 ReadOld(float2 at)
{
    return OldPicture.SampleLevel(OldPictureSampler, at, 0.0).rgb;
}

float3 ReadNew(float2 at)
{
    return NewPicture.SampleLevel(NewPictureSampler, at, 0.0).rgb;
}

float2 ToMiddle(float2 at)
{
    return (at - 0.5) * float2(Moment.x, 1.0);
}

float Ease(float share)
{
    share = saturate(share);
    return share * share * (3.0 - (2.0 * share));
}

bool IsOnPicture(float2 at)
{
    return all(at >= 0.0) && all(at <= 1.0);
}

// Gives when a place changes, from 0 for first to 1 for last.
float FindOrder(float2 at, int form)
{
    float2 place = ToMiddle(at);

    if (form == Circle)
    {
        float2 point_ = ToMiddle(Place.xy);
        float2 farthest = abs(point_) + float2(Moment.x * 0.5, 0.5);
        return length(place - point_) / length(farthest);
    }

    float2 side = Place.zw;
    float reach = (abs(side.x) * Moment.x * 0.5) + (abs(side.y) * 0.5);
    float along = saturate(0.5 - (dot(place, side) / (2.0 * reach)));

    if (form == Blinds)
    {
        return (frac(along * Form.y * 0.9999) * 0.72) + (along * 0.28);
    }

    return along;
}

// Changes one place after the other. With a color between, everything first gets that color.
float3 ShowInOrder(float2 at, int form)
{
    float width = Form.z * 0.15;
    float order = FindOrder(at, form);
    float pixel = max(fwidth(order), 0.00001);
    bool hasBetween = Form.w > 0.5;
    float share = Moment.y;

    // The slats of a blind jump from last to first at their borders, and a line would be seen there.
    pixel = form == Blinds ? 0.004 : pixel;

    if (!hasBetween)
    {
        float front = (share * (1.0 + width + (2.0 * pixel))) - order - pixel;
        float border = Form.z > 0.0 ? saturate(1.0 - (abs(front) / max(width, pixel))) * saturate(share * 20.0) * saturate((1.0 - share) * 20.0) : 0.0;
        float3 color = lerp(ReadOld(at), ReadNew(at), saturate((front / pixel) + 0.5));
        float3 light = lerp(EdgeColor.rgb, HotColor.rgb, smoothstep(0.45, 1.0, border));
        return lerp(color, light, smoothstep(0.0, 0.6, border) * EdgeColor.a);
    }

    // A circle closes around the point and opens again there.
    bool isClosing = share < 0.5;
    float part = Ease(isClosing ? share * 2.0 : (share * 2.0) - 1.0);
    float when = isClosing && form == Circle ? 1.0 - order : order;
    float covered = saturate((((part * (1.0 + (2.0 * pixel))) - when - pixel) / pixel) + 0.5);
    return isClosing ? lerp(ReadOld(at), Between.rgb, covered) : lerp(Between.rgb, ReadNew(at), covered);
}

float3 ShowBigPixels(float2 at)
{
    // The pixels grow until the middle and get smaller again. Each size stays for a moment.
    float half_ = 1.0 - abs((Moment.y * 2.0) - 1.0);
    float level = floor(half_ * 7.0);
    float cells = Form.y * exp2(6.0 - level);
    float2 onGrid = at;

    if (level >= 1.0 && cells < Moment.w)
    {
        float2 count = float2(max(round(cells * Moment.x), 1.0), cells);
        onGrid = (floor(at * count) + 0.5) / count;
    }

    float3 old = 0.0;
    float3 new_ = 0.0;
    float2 cell = level >= 1.0 && cells < Moment.w ? 0.25 / float2(cells * Moment.x, cells) : 0.0;

    for (int tap = 0; tap < 4; tap++)
    {
        float2 there = onGrid + (float2((tap & 1) * 2 - 1, (tap >> 1) * 2 - 1) * cell);
        old += ReadOld(there) * 0.25;
        new_ += ReadNew(there) * 0.25;
    }

    return lerp(old, new_, smoothstep(0.42, 0.58, Moment.y));
}

float3 ShowMelting(float2 at)
{
    int chance = int(Moment.z * 977.0);
    float columns = Form.y * Moment.x;
    float onGrid = at.x * columns;
    float late = FindSoftLumps(float2(onGrid * 0.35, 0.5), chance) * 0.6;
    late += FindSoftLumps(float2(onGrid, 3.5), chance + 1) * 0.4;
    float down = max((Moment.y * 1.75) - (late * 0.75), 0.0);
    float drop = down * down * 1.35;

    // What runs down is stretched, and its lower end is round and dark.
    float2 from = at - float2(0.0, drop);
    from.y = at.y - (drop * (0.75 + (0.25 * at.y)));

    if (from.y < 0.0)
    {
        float shade = drop > 0.0 ? smoothstep(-0.05, 0.0, from.y) * 0.45 * saturate((1.0 - Moment.y) * 6.0) : 0.0;
        return ReadNew(at) * (1.0 - shade);
    }

    float wet = saturate(drop * 6.0) * smoothstep(0.035, 0.0, from.y);
    return ReadOld(from) * (1.0 + (wet * 0.35));
}

float3 ShowSlash(float2 at)
{
    static const float Cutting = 0.28;
    float2 way = float2(-Place.w, Place.z);
    float2 place = ToMiddle(at) - ToMiddle(Place.xy);
    float side = dot(place, Place.zw);
    float along = dot(place, way);
    float reach = length(float2(Moment.x, 1.0));
    float cut = saturate(Moment.y / Cutting);
    float apart = Ease((Moment.y - (Cutting * 0.7)) / (1.0 - (Cutting * 0.7)));
    apart = apart * reach * 1.1;
    float half_ = side >= 0.0 ? 1.0 : -1.0;

    // Both halves slide along the cut, and a little away from it.
    float2 slide = (way * half_ * apart) + (Place.zw * half_ * apart * 0.22);
    float2 from = at - (slide / float2(Moment.x, 1.0));
    float2 fromPlace = ToMiddle(from) - ToMiddle(Place.xy);
    bool isOld = IsOnPicture(from) && (dot(fromPlace, Place.zw) * half_) >= 0.0;
    float3 color = isOld ? ReadOld(from) : ReadNew(at);
    float edge = abs(dot(fromPlace, Place.zw));

    if (!isOld)
    {
        color *= 1.0 - (0.35 * exp(-edge * 26.0) * saturate((1.0 - Moment.y) * 5.0));
    }

    // The line of light runs across and gets thinner in the end.
    float front = (cut * 1.25 * reach) - (reach * 0.55);
    float thick = 0.012 * (0.4 + Form.z) * smoothstep(0.0, 0.25, front - along) * saturate((1.0 - Moment.y) * 1.6);
    float line_ = isOld || apart <= 0.0 ? saturate(1.0 - (edge / max(thick, 0.0001))) * step(along, front) * step(0.0001, Moment.y) : 0.0;
    float shine = exp(-edge * 34.0) * smoothstep(-0.02, 0.1, front - along) * saturate(1.0 - (apart * 4.0)) * step(0.0001, Moment.y);
    color = saturate(color + (EdgeColor.rgb * shine * 0.5 * EdgeColor.a));
    return lerp(color, HotColor.rgb, line_ * EdgeColor.a);
}

float3 ShowBurning(float2 at)
{
    int chance = int(Moment.z * 977.0);
    float2 place = ToMiddle(at);
    float rough = FindRoughLumps((place * Form.y) + (Moment.z * 7.0), chance);
    float along = FindOrder(at, Wipe);
    float order = saturate((along * 0.6) + (smoothstep(0.15, 0.85, rough) * 0.4));
    float width = 0.02 + (Form.z * 0.12);
    float front = (Moment.y * (1.0 + (width * 3.5))) - order;

    if (front > width)
    {
        return ReadNew(at);
    }

    float3 old = ReadOld(at);
    float begun = saturate(Moment.y * 12.0);
    float char_ = smoothstep(-width * 2.4, 0.0, front) * begun;
    old *= 1.0 - (char_ * 0.93);

    // The border glows unevenly.
    float glow = saturate(1.0 - (abs(front - (width * 0.35)) / (width * 0.65))) * begun;
    glow *= 0.65 + (0.5 * FindSoftLumps((place * 26.0) + float2(0.0, Moment.y * 14.0), chance + 9));
    float3 fire = lerp(EdgeColor.rgb, HotColor.rgb, smoothstep(0.45, 0.95, glow));
    float3 color = lerp(old, fire, smoothstep(0.0, 0.5, glow) * EdgeColor.a);
    return front > width * 0.75 ? lerp(color, ReadNew(at), saturate((front - (width * 0.75)) / (width * 0.25))) : color;
}

float3 ShowTvOff(float2 at)
{
    // The old picture becomes a line, the line becomes a point, and then the new one opens.
    static const float Line = 0.34;
    static const float Point = 0.5;
    static const float Opens = 0.62;
    float2 place = (at - 0.5) * 2.0;
    float2 size = 1.0;
    bool isOld = Moment.y < Opens;
    float heat = 0.0;

    if (Moment.y < Line)
    {
        float part = Moment.y / Line;
        size.y = max(pow(1.0 - part, 2.2), 0.006);
        heat = part * part;
    }
    else if (isOld)
    {
        size = float2(max(pow(1.0 - saturate((Moment.y - Line) / (Point - Line)), 1.6), 0.004), 0.006);
        heat = 1.0;
    }
    else
    {
        float part = (Moment.y - Opens) / (1.0 - Opens);
        size.y = max(1.0 - pow(1.0 - part, 3.0), 0.006);
        heat = pow(1.0 - part, 3.0) * 0.8;
    }

    float2 inside = place / size;
    float fades = isOld ? 1.0 - smoothstep(Point - 0.03, Opens - 0.02, Moment.y) : 1.0;
    float2 from = (inside * 0.5) + 0.5;
    float3 color = 0.0;

    if (IsOnPicture(from))
    {
        color = isOld ? ReadOld(from) : ReadNew(from);
        color = lerp(color, HotColor.rgb, heat * 0.85);
    }

    // The light of the thin line shines on the glass.
    float2 away = max(abs(place) - size, 0.0) * float2(Moment.x, 1.0);
    color += HotColor.rgb * exp(-length(away * float2(1.0, 5.0)) * 9.0) * heat * 0.35 * step(0.0001, length(away));
    return saturate(color * fades);
}

float4 main(float2 at : TEXCOORD0) : SV_Target0
{
    int form = int(Form.x + 0.5);

    if (Moment.y <= 0.0)
    {
        return float4(ReadOld(at), 1.0);
    }

    float3 color;

    if (form == Circle || form == Wipe || form == Blinds)
    {
        color = ShowInOrder(at, form);
    }
    else if (form == BigPixels)
    {
        color = ShowBigPixels(at);
    }
    else if (form == Melting)
    {
        color = ShowMelting(at);
    }
    else if (form == Slash)
    {
        color = ShowSlash(at);
    }
    else if (form == Burning)
    {
        color = ShowBurning(at);
    }
    else if (form == TvOff)
    {
        color = ShowTvOff(at);
    }
    else if (form == Shattering)
    {
        // The pieces of the old one come on top.
        color = ReadNew(at);
    }
    else if (Form.w > 0.5)
    {
        color = Moment.y < 0.5
            ? lerp(ReadOld(at), Between.rgb, Ease(Moment.y * 2.0))
            : lerp(Between.rgb, ReadNew(at), Ease((Moment.y * 2.0) - 1.0));
    }
    else
    {
        color = lerp(ReadOld(at), ReadNew(at), Ease(Moment.y));
    }

    return float4(color, 1.0);
}
