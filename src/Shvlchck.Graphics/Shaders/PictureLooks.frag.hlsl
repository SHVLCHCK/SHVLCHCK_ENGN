// Changes the finished picture: rain drops and frost on the lens, a fisheye, color fringes, big pixels, night vision, danger at the edges, an
// old film, a broken signal and an old TV. Any number of them work at once, always in this order.
// To find out what a pixel shows, this goes the other way: from the TV, which the player looks at, back to the lens in front of the world.
// PictureLooks.cs explains the numbers. A look with a strength of 0 changes nothing.

#include "PictureNoise.hlsli"

Texture2D<float4> Picture : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

cbuffer Looks : register(b0, space3)
{
    float4 Moment; // The width of the picture for a height of 1, the seconds, a number for chance, and the height in pixels.
    float4 Rain; // The strength, the size of the drops, how fast they run, and how much the picture blurs between them.
    float4 Frost; // How much of the picture it covers, how clear its needles are, and how much it hides.
    float4 FrostColor;
    float4 Lens; // The strength of the fisheye, the width of the color fringes, and how much of that is also in the middle.
    float4 Pixels; // How many of them are above each other, or 0 for none, and how many steps each color has, or 0 for all.
    float4 Night; // The color of the light, and the strength.
    float4 NightMore; // The grain, how much brighter everything gets, and how much of the round edge of the glasses is seen.
    float4 Danger; // The color, and the strength.
    float4 DangerMore; // How far it reaches into the picture, how ragged it is, how far its beat is now, and how strong the beat is.
    float4 Film; // The color of the film, and the strength.
    float4 FilmMore; // The grain, the scratches, how unsteady it is, and how dark its edge is.
    float4 Signal; // The strength, how far rows slip, how far colors come apart, and how many blocks are wrong.
    float4 Tv; // The strength, how curved the screen is, how dark the lines are, and how many there are.
    float4 TvMore; // How soft the picture is, how strong the stripes of color are, how dark its edge is, and how strong a slow band is.
};

static const int TapCount = 8;
static const float ChangesInOneSecond = 6.0; // Two changes make a flash, and more than three of those in one second are bad for some people.
// A broken signal over many small lights is restless enough with fewer.
static const float SignalChangesInOneSecond = 4.0;
static const float FilmPicturesInOneSecond = 12.0;

// What the way back from the screen to the lens has found out so far.
struct Way
{
    float2 At; // The place on the picture, from 0 to 1.
    float2 Apart; // How far red and blue are away from green.
    float Spread; // How blurred the picture is, for a height of 1.
    float3 Light; // What is added at the end of the lens.
    float Cover; // How much of the picture the frost hides.
};

int FindChanceNumber()
{
    return int(Moment.z * 977.0);
}

float2 ToMiddle(float2 at)
{
    return (at - 0.5) * float2(Moment.x, 1.0);
}

float2 FromMiddle(float2 place)
{
    return (place / float2(Moment.x, 1.0)) + 0.5;
}

// The screen of an old TV bulges, so its picture ends before its corners do. Gives how much of the picture is seen there.
float BendScreen(inout float2 at)
{
    float2 place = (at - 0.5) * 2.0;
    place *= 1.0 + (Tv.y * Tv.x * 0.16 * place.yx * place.yx);
    at = (place * 0.5) + 0.5;
    float2 inside = (1.0 - abs(place)) * float2(Moment.x, 1.0);
    float corner = 0.09 * Tv.y * Tv.x;
    float2 fromCorner = max(corner - inside, 0.0);
    float edge = all(inside < corner) ? corner - length(fromCorner) : min(inside.x, inside.y);

    // The dark edge comes softly too.
    return lerp(1.0, saturate(edge * Moment.w * 0.5), saturate(Tv.y * Tv.x * 8.0));
}

// What a broken signal does to the place where it reads.
struct Break
{
    float Slip;
    float3 Dice;
    float IsWrong;
};

Break FindBreak(float2 at)
{
    Break found = (Break)0;

    if (Signal.x <= 0.0)
    {
        return found;
    }

    int chance = FindChanceNumber();
    int moment = int(floor(Moment.y * SignalChangesInOneSecond));

    // The signal is bad for a moment and then better again, so that the eyes can rest.
    float bad = Signal.x * lerp(0.3, 1.0, smoothstep(0.45, 0.8, FindChanceAt(int3(moment / 3, chance, 3))));
    float wave = FindSoftLumps(float2(Moment.y * 0.8, 0.5), chance);
    int row = int(floor((at.y + (wave * 0.4)) * 13.0));
    int thinRow = int(floor(at.y * 74.0));
    float3 dice = FindThreeChancesAt(int3(row, moment, chance));
    float3 thinDice = FindThreeChancesAt(int3(thinRow, moment, chance + 7));
    found.Slip = (dice.x > 1.0 - (0.34 * bad) ? dice.y - 0.5 : 0.0) * 0.22;
    found.Slip += (thinDice.x > 1.0 - (0.09 * bad) ? thinDice.y - 0.5 : 0.0) * 0.09;
    found.Slip *= bad * Signal.y;

    int2 block = int2(floor(float2(at.x * Moment.x * 6.0, at.y * 15.0)));
    found.Dice = FindThreeChancesAt(int3(block, (moment * 5) + chance + 11));
    found.IsWrong = found.Dice.x < bad * Signal.w * 0.07 ? 1.0 : 0.0;
    return found;
}

// A fisheye shows the middle larger and squeezes the edge. The corners stay where they are, so nothing outside of the picture is seen.
float2 LookThroughFisheye(float2 at)
{
    float2 place = ToMiddle(at);
    float far = dot(place, place) / (0.25 * ((Moment.x * Moment.x) + 1.0));
    return FromMiddle(place * lerp(1.0 - (0.62 * Lens.x), 1.0, saturate(far)));
}

// Gives the way to the edge of a drop, from 0 in its middle to 1, and how much of a drop is here.
float3 FindDrop(float2 place, float2 center, float radius, float height)
{
    float2 away = (place - center) / float2(radius, radius * height);
    float far = length(away);
    return float3(away, 1.0 - smoothstep(0.82, 1.0, far));
}

float3 ChooseLarger(float3 first, float3 second)
{
    return second.z > first.z ? second : first;
}

// Drops that sit on the lens, get smaller and come back at another place.
float3 FindStandingDrop(float2 place, float size, int chance)
{
    float2 onGrid = place / size;
    int2 cell = int2(floor(onGrid));
    float3 dice = FindThreeChancesAt(int3(cell, chance));
    float turn = (Moment.y * 0.12 * (0.5 + dice.z)) + dice.x;
    float3 now = FindThreeChancesAt(int3(cell, chance + 17 + (int(floor(turn)) * 31)));
    float life = frac(turn);
    float radius = 0.3 * now.z * smoothstep(0.0, 0.04, life) * (1.0 - (life * life)) * step(1.0 - (0.75 * Rain.x), now.x);
    float2 center = 0.5 + ((float2(now.y, dice.y) - 0.5) * 0.4);
    return FindDrop(onGrid - float2(cell), center, max(radius, 0.0001), 1.1) * float3(1.0, 1.0, step(0.02, radius));
}

// Drops that run down and wipe a way behind them. The last number says how clear the lens is there.
float4 FindRunningDrop(float2 place, float size, int chance)
{
    float width = size * 1.7;
    int column = int(floor(place.x / width));
    float3 dice = FindThreeChancesAt(int3(column, chance, 41));
    float turn = (Moment.y * Rain.z * (0.16 + (0.14 * dice.x))) + dice.y;
    int round_ = int(floor(turn));
    float3 now = FindThreeChancesAt(int3(column, round_, chance + 5));

    if (now.x > 0.2 + (0.7 * Rain.x))
    {
        return 0.0;
    }

    // It stops and goes on, and never goes back up.
    float part = frac(turn);
    float y = -0.62 + (1.35 * (part + (0.045 * sin(part * 20.0))));
    float down = -place.y;
    float middle = (float(column) + 0.5 + ((now.y - 0.5) * 0.4)) * width;
    float x = middle + (0.12 * width * sin((down * 9.0) + (now.z * 6.0)));
    float radius = size * (0.2 + (0.12 * now.z));
    float3 drop = FindDrop(float2(place.x, down), float2(x, y), radius, 1.35);
    float above = y - down;
    float tail = saturate(1.0 - (above / 0.45)) * step(0.0, above);
    float clear_ = tail * (1.0 - smoothstep(0.55, 1.0, abs(place.x - x) / (radius * (0.35 + (0.65 * tail)))));

    // Small beads are left behind.
    float bead = floor(down / (size * 0.42));
    float beadChance = FindChanceAt(int3(column, bead, round_ + chance));
    float2 beadPlace = float2(x + ((beadChance - 0.5) * radius * 0.5), (bead + 0.5) * size * 0.42);
    float3 beads = FindDrop(float2(place.x, down), beadPlace, max(radius * 0.38 * tail * step(0.35, beadChance), 0.00001), 1.0);
    beads.z *= step(0.05, tail) * step(0.35, beadChance);
    return float4(ChooseLarger(drop, beads), clear_);
}

void LookThroughRain(inout Way way)
{
    if (Rain.x <= 0.0)
    {
        return;
    }

    float2 place = ToMiddle(way.At);
    int chance = FindChanceNumber();
    float size = 0.16 * Rain.y;
    float4 running = FindRunningDrop(place, size, chance);
    float4 second = FindRunningDrop(place + float2(0.37 * size, 0.0), size * 0.62, chance + 90);
    float3 standing = ChooseLarger(FindStandingDrop(place, size * 0.42, chance), FindStandingDrop(place + 0.31, size * 0.2, chance + 60));
    float wiped = max(running.w, second.w);
    standing.z *= 1.0 - wiped;
    float3 drop = ChooseLarger(ChooseLarger(running.xyz, second.xyz), standing);

    // Each drop is a small lens, which shows the picture upside down. The rest of the glass is a little misty.
    float far = saturate(length(drop.xy));
    way.At += drop.z * drop.xy * (0.35 + (0.65 * far * far)) * float2(-0.09 / Moment.x, -0.12) * sqrt(Rain.y);
    way.Spread += (1.0 - drop.z) * (1.0 - wiped) * Rain.w * Rain.x * 0.012;
    float shade = drop.z * smoothstep(0.55, 1.0, far) * saturate((-drop.y * 0.7) + 0.4);
    float shine = drop.z * smoothstep(0.32, 0.0, length(drop.xy - float2(-0.35, -0.42)));
    way.Light += (shine * 0.4) - (shade * 0.22);
}

// Gives thin needles that branch, from 0 to 1.
float FindNeedles(float2 place, int chance)
{
    float2 bent = place + ((float2(FindSoftLumps(place * 1.3, chance), FindSoftLumps((place * 1.3) + 7.7, chance + 3)) - 0.5) * 0.3);
    float needles = 0.0;

    // Ice grows in three directions. Large needles have smaller ones between them.
    for (int number = 0; number < 6; number++)
    {
        int way = number % 3;
        float fine = number < 3 ? 1.0 : 2.4;
        float angle = (way * 1.0472) + 0.35;
        float2 along = float2(cos(angle), sin(angle));
        float2 turned = float2(dot(bent, along), dot(bent, float2(-along.y, along.x)));
        float rows = turned.y * 4.6 * fine;
        int row = int(floor(rows));
        float3 dice = FindThreeChancesAt(int3(row, number, chance));
        float away = abs(frac(rows) - 0.2 - (0.6 * dice.x));

        // Along its row, a needle comes and goes, and it gets thin to its ends.
        float length_ = FindSoftLumps(float2((turned.x * 2.4 * fine) + (dice.y * 40.0), row * 3.7), chance + 20 + number);
        float thick = 0.04 + (0.36 * saturate((length_ - 0.35) * 1.8));
        float needle = saturate(1.0 - (away / thick)) * smoothstep(0.35, 0.5, length_);
        needles = max(needles, needle * (number < 3 ? 1.0 : 0.6));
    }

    return needles;
}

void LookThroughFrost(inout Way way)
{
    if (Frost.x <= 0.0)
    {
        return;
    }

    float2 place = ToMiddle(way.At);
    int chance = FindChanceNumber() + 300;
    float2 toEdge = float2(Moment.x * 0.5, 0.5) - abs(place);

    // The corners freeze first.
    float near = 1.0 - (length(max(0.55 - toEdge, 0.0)) / 0.78);
    float needles = FindNeedles(place * 2.0, chance);
    float rough = FindRoughLumps(place * 7.0, chance);
    float ice = (Frost.x * 1.25) - near + ((rough - 0.5) * 0.3) + ((needles - 0.3) * 0.22 * Frost.y);
    float covered = smoothstep(0.0, 0.32, ice);
    float slope = FindNeedles((place * 2.0) + float2(0.012, 0.009), chance) - needles;
    way.At += float2(slope, -slope) * covered * 0.035;
    way.Spread += covered * 0.022;
    way.Cover = covered * saturate((0.35 + (needles * 0.65 * Frost.y) + (rough * 0.25)) * Frost.z);
    way.Light += covered * needles * Frost.y * 0.12;
}

// Reads the picture. All that blurs it or takes its colors apart happens here at once.
float3 ReadPicture(Way way)
{
    float2 cells = float2(max(round(Pixels.x * Moment.x), 1.0), Pixels.x);
    float2 cell = Pixels.x > 0.0 ? 1.0 / cells : 0.0;
    bool isPlain = way.Spread <= 0.0 && Pixels.x <= 0.0;

    if (isPlain && dot(way.Apart, way.Apart) <= 0.0)
    {
        return Picture.SampleLevel(PictureSampler, way.At, 0.0).rgb;
    }

    static const float Order[TapCount] = { -0.875, 0.375, -0.375, 0.875, 0.125, -0.625, 0.625, -0.125 };
    bool hasFringes = dot(way.Apart, way.Apart) > 0.0;
    float3 sum = 0.0;
    float3 weights = 0.0;

    for (int tap = 0; tap < TapCount; tap++)
    {
        float angle = tap * 2.39996;
        float2 onDisk = float2(cos(angle), sin(angle)) * sqrt((tap + 0.5) / TapCount);
        float2 at = way.At + (onDisk * way.Spread / float2(Moment.x, 1.0)) + (onDisk * cell * 0.45) + (way.Apart * Order[tap]);
        float3 weight = hasFringes ? float3(saturate(Order[tap]), 1.0 - abs(Order[tap]), saturate(-Order[tap])) : 1.0;
        sum += Picture.SampleLevel(PictureSampler, at, 0.0).rgb * weight;
        weights += weight;
    }

    return sum / weights;
}

float3 TakeStepsOfColor(float3 color, float2 at)
{
    if (Pixels.x <= 0.0 || Pixels.y <= 0.0)
    {
        return color;
    }

    // Every second pixel is rounded the other way, as in old games.
    int2 pixel = int2(floor(at * float2(round(Pixels.x * Moment.x), Pixels.x)));
    float other = ((pixel.x + pixel.y) & 1) == 0 ? 0.25 : -0.25;
    float steps = Pixels.y - 1.0;
    return saturate(floor((color * steps) + 0.5 + (other * 0.8)) / steps);
}

float3 SeeAtNight(float3 color, float2 at)
{
    if (Night.a <= 0.0)
    {
        return color;
    }

    float light = FindBrightness(color);
    light = pow(saturate(light), 1.0 / (1.0 + (1.5 * NightMore.y))); // Dark places get much brighter, and bright ones hardly.
    int2 pixel = int2(floor(at * Moment.w * 0.5 * float2(Moment.x, 1.0)));
    float grain = FindChanceAt(int3(pixel, int(floor(Moment.y * FilmPicturesInOneSecond)))) - 0.5;
    light = saturate(light + (grain * 0.3 * NightMore.x) + 0.03);
    light *= 0.93 + (0.07 * step(0.5, frac(at.y * 150.0)));
    float3 seen = lerp(Night.rgb * light, 1.0, smoothstep(0.75, 1.15, light) * 0.6);

    // Two round glasses beside each other.
    float2 place = ToMiddle(at);
    float glasses = length(float2(max(abs(place.x) - 0.33, 0.0), place.y));
    seen *= lerp(1.0, 1.0 - smoothstep(0.43, 0.52, glasses), NightMore.z);
    return lerp(color, seen, Night.a);
}

float3 ShowDanger(float3 color, float2 at)
{
    if (Danger.a <= 0.0)
    {
        return color;
    }

    float2 place = ToMiddle(at);
    float2 toEdge = float2(Moment.x * 0.5, 0.5) - abs(place);
    float near = length(max(0.5 - toEdge, 0.0)) / 0.5;
    float2 moving = (place * 5.0) + float2(0.0, Moment.y * 0.25);
    float rough = (FindRoughLumps(moving, FindChanceNumber() + 500) - 0.5) * DangerMore.y;
    float reach = DangerMore.x * (1.0 + (DangerMore.z * DangerMore.w * 0.35));
    float there = smoothstep(1.0 - reach, 1.12 - (reach * 0.35), near + (rough * 0.75 * saturate(near * 1.6)));
    float3 covered = lerp(color * lerp(1.0, Danger.rgb, 0.8), Danger.rgb * (0.35 + (0.4 * rough)), there * 0.75);
    return lerp(color, max(covered, 0.0), saturate(there * Danger.a));
}

float3 ShowOldFilm(float3 color, float2 at)
{
    if (Film.a <= 0.0)
    {
        return color;
    }

    int chance = FindChanceNumber() + 700;
    int moment = int(floor(Moment.y * FilmPicturesInOneSecond));
    int slowMoment = int(floor(Moment.y * ChangesInOneSecond * 0.5));
    float light = FindBrightness(color);
    light = lerp(light, smoothstep(0.0, 1.0, light), 0.5);
    float3 old = lerp(Film.rgb * light, float3(1.0, 0.98, 0.92), smoothstep(0.55, 1.0, light) * 0.7);

    // It gets a little darker and lighter, but so little that it is no flash.
    old *= 1.0 - (0.06 * FilmMore.z * FindSoftLumps(float2(Moment.y * 5.0, 0.5), chance));
    int2 pixel = int2(floor(at * Moment.w * 0.45 * float2(Moment.x, 1.0)));
    old += (FindChanceAt(int3(pixel, moment + chance)) - 0.5) * 0.24 * FilmMore.x;

    for (int index = 0; index < 3; index++)
    {
        float3 dice = FindThreeChancesAt(int3(index, slowMoment, chance));
        float x = (dice.y + (0.004 * sin((at.y * 5.0) + (dice.z * 9.0))) - at.x) * Moment.x;
        float scratch = saturate(1.0 - (abs(x) * Moment.w * 0.7)) * step(dice.x, 0.6 * FilmMore.y);
        scratch *= 0.35 + (0.65 * FindSoftLumps(float2(at.y * 14.0, index), moment));
        old = lerp(old, dice.z > 0.35 ? 0.9 : 0.08, scratch * 0.55);

        // Dust is dark, and there is new dust on every picture.
        float3 dust = FindThreeChancesAt(int3(index, moment, chance + 40));
        float2 way = (at - dust.xy) * float2(Moment.x, 1.0);
        way += (float2(FindSoftLumps(at * 60.0, moment), FindSoftLumps((at * 60.0) + 3.3, moment)) - 0.5) * 0.02;
        float size = 0.003 + (0.012 * dust.z * dust.z);
        old = lerp(old, 0.1, step(length(way), size) * step(dust.z, FilmMore.y) * 0.8);
    }

    float2 place = (at - 0.5) * 2.0;
    old *= 1.0 - (FilmMore.w * smoothstep(0.35, 1.9, dot(place, place)));
    return lerp(color, saturate(old), Film.a);
}

float3 ShowBrokenSignal(float3 color, Break found, float2 at)
{
    if (Signal.x <= 0.0)
    {
        return color;
    }

    // A wrong block has only one or two of the colors, so it is never much brighter than before.
    float3 wrong = found.Dice.z > 0.66 ? color.grr * float3(0.3, 1.0, 1.0) : found.Dice.z > 0.33 ? color.rbr : color.bbg;
    color = lerp(color, wrong, found.IsWrong);
    float line_ = step(0.5, frac(at.y * 150.0));
    return color * (1.0 - (0.14 * Signal.x * line_));
}

float3 ShowOnTv(float3 color, float2 at, float2 pixel)
{
    if (Tv.x <= 0.0)
    {
        return color;
    }

    // The lines are darker between bright rows, as the light of a bright one is wider. They must not be thinner than the pixels allow.
    float count = min(Tv.w, Moment.w / 2.0);
    float line_ = 0.5 + (0.5 * cos(at.y * count * 6.2831853));
    float light = FindBrightness(color);
    float dark = Tv.z * (1.0 - (0.45 * light)) * (1.0 - line_);
    float3 seen = color * (1.0 - (0.62 * dark));

    // Each pixel has a red, a green and a blue stripe.
    float stripe = fmod(pixel.x, 3.0);
    float3 stripes = stripe < 1.0 ? float3(1.0, 0.72, 0.72) : stripe < 2.0 ? float3(0.72, 1.0, 0.72) : float3(0.72, 0.72, 1.0);
    seen *= lerp(1.0, stripes * 1.14, TvMore.y);

    // What the lines take away, the rest gives back.
    seen *= 1.0 + (0.3 * Tv.z) + (0.05 * TvMore.y);
    float band = frac(at.y - (Moment.y * 0.09));
    seen *= 1.0 + (TvMore.w * 0.07 * smoothstep(0.75, 0.97, band) * (1.0 - smoothstep(0.97, 1.0, band)));
    float2 place = (at - 0.5) * 2.0;
    float2 corner = 1.0 - (place * place);
    seen *= lerp(1.0, saturate(pow(max(corner.x * corner.y, 0.0) * 6.0, 0.35)), TvMore.z);
    return lerp(color, saturate(seen), Tv.x);
}

float4 main(float2 onPicture : TEXCOORD0, float4 pixel : SV_Position) : SV_Target0
{
    // The way back: from the TV to the lens.
    float2 onTv = onPicture;
    float inScreen = BendScreen(onTv);
    Break found = FindBreak(onTv);
    float2 onSignal = onTv;
    onSignal.x += found.Slip + (found.IsWrong * (found.Dice.y - 0.5) * 0.12);
    float2 onFilm = onSignal;

    if (Film.a > 0.0)
    {
        int moment = int(floor(Moment.y * FilmPicturesInOneSecond));
        onFilm.y += (FindChanceAt(int3(moment, FindChanceNumber(), 9)) - 0.5) * 0.004 * FilmMore.z * Film.a;
    }

    Way way = (Way)0;
    way.At = onFilm;

    if (Pixels.x > 0.0)
    {
        float2 cells = float2(max(round(Pixels.x * Moment.x), 1.0), Pixels.x);
        way.At = (floor(onFilm * cells) + 0.5) / cells;
    }

    float2 onPixel = way.At;
    float2 toEdge = (onPixel - 0.5) * 2.0;
    way.At = LookThroughFisheye(way.At);
    way.Apart = toEdge * lerp(dot(toEdge, toEdge) * 0.5, 1.0, Lens.z) * Lens.y * 0.02;
    way.Apart.x += Signal.x * Signal.z * 0.008;
    way.Spread = Tv.x * TvMore.x * 0.0022;
    LookThroughRain(way);
    LookThroughFrost(way);

    // And forward again, with the color.
    float3 color = ReadPicture(way);
    color = saturate(color + (way.Light * (0.35 + (0.65 * color))));
    color = lerp(color, FrostColor.rgb, way.Cover);
    color = TakeStepsOfColor(color, onFilm);
    color = SeeAtNight(color, onFilm);
    color = ShowDanger(color, onFilm);
    color = ShowOldFilm(color, onSignal);
    color = ShowBrokenSignal(color, found, onTv);
    color = ShowOnTv(color, onTv, pixel.xy);
    return float4(color * inScreen, 1.0);
}
