// Finds where one drop, ball of ice or flake is, from nothing but its number and the time. No processor and no memory keeps track of it.
// SDL's rules for Direct3D 12: the textures and samplers of a vertex shader are in space0, and its uniform buffers in space1.

#include "WeatherNumbers.hlsli"
#include "FallingCorner.hlsli"
#include "LampLight.hlsli"

Texture2D<float> RoofPicture : register(t0, space0);
SamplerState RoofSampler : register(s0, space0);

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

struct FallingBox
{
    float3 Moved; // How far everything in it has moved, from 0 to 1 for the whole box.
    float Width;
    float Height;
    float Speed;
    float2 Unused;
};

cbuffer Falling : register(b1, space1)
{
    // These come from FallingUniforms.cs, in the same order.
    WeatherNow Weather;
    float3 Eye;
    float PixelSize; // How much of the world one pixel covers, for each unit of the distance.
    float3 Right;
    float Kind;
    float3 Up;
    float Radius;
    float3 ToMiddle;
    float Sway;
    float3 Velocity;
    float Glow;
    float3 Color;
    float Alpha;
    float Chance;
    float HasLight;
    float IsBright;
    float UnusedByFalling;
    FallingBox Boxes[4];
};

cbuffer Lighting : register(b2, space1)
{
    // These come from LampLightUniforms.cs, in the same order.
    float4x4 WorldToShadow;
    float3 TowardLight;
    float ShadowPixelSize;
    float3 DirectLight;
    float Unused1;
    float3 AmbientLight;
    float Unused2;
    float LampCount;
    float3 Unused3;
    LampLight Lamps[32];
};

// These are the values of FallingKind.cs.
static const int KindRain = 0;
static const int KindHail = 1;
static const int KindSnow = 2;
static const int KindAsh = 3;

// A streak is as long as a drop falls while an eye or a camera sees one picture.
static const float SecondsOfStreak = 0.034;

// How long one sees something where it landed.
static const float SecondsOfSplash = 0.24;
static const float SecondsOfHail = 0.9;
static const float SecondsOfFlake = 0.7;

static const float Turn = 6.2831853;

// The time begins again after so many seconds, so whatever goes to and fro does that a whole number of times until then.
static const float Round = 256.0;

float3 FindChancesOf(uint number)
{
    uint bits = (number * 1597334677u) ^ (uint(Chance) * 3812015801u);
    bits = (bits ^ (bits >> 15)) * 2246822519u;
    bits = (bits ^ (bits >> 13)) * 3266489917u;
    bits ^= bits >> 16;
    uint more = (bits ^ (bits >> 14)) * 2654435761u;
    more ^= more >> 15;
    return float3(bits & 0xFFFFu, bits >> 16, more & 0xFFFFu) / 65536.0;
}

float FindGround(float2 place)
{
    return FindRoof(RoofPicture, RoofSampler, Weather, place);
}

float3 FindLightAt(float3 position)
{
    if (HasLight == 0.0)
    {
        return 1.0;
    }

    // Light goes through a drop from all sides, so there is no side without light.
    float3 sum = AmbientLight + (DirectLight * 0.35);

    for (int index = 0; index < int(LampCount); index++)
    {
        sum += FindArrivingLight(Lamps[index], position).Light * 0.6;
    }

    return sum;
}

float2 FindSway(float3 chances, float amount)
{
    float turns = Weather.Seconds / Round * Turn;
    float slow = floor(60.0 + (50.0 * chances.x));
    float fast = floor(150.0 + (90.0 * chances.y));
    float start = chances.z * Turn;
    float2 slowWay = float2(sin((turns * slow) + start), cos((turns * floor(slow * 0.83)) + (start * 3.0)));
    float2 fastWay = float2(cos((turns * fast) + (start * 5.0)), sin((turns * floor(fast * 0.91)) + (start * 2.0)));
    return ((slowWay * 0.75) + (fastWay * 0.25)) * amount;
}

// Puts all corners at one place that nobody sees.
FallingCorner Hide()
{
    FallingCorner output;
    output.Place = 0.0;
    output.WorldPosition = 0.0;
    output.Light = 0.0;
    output.Shape = 0.0;
    output.Position = float4(0.0, 0.0, -1.0, 1.0);
    return output;
}

FallingCorner main(uint cornerNumber : SV_VertexID, uint number : SV_InstanceID)
{
    float3 chances = FindChancesOf(number);
    float3 more = FindChancesOf(number + 7919u * 101u);
    FallingBox box = Boxes[number & 3u];
    float3 size = float3(box.Width, box.Height, box.Width);
    float3 middle = Eye + (ToMiddle * box.Width);
    float3 inBox = frac(chances + box.Moved - frac(middle / size) + 0.5) - 0.5;
    float3 position = middle + (inBox * size);
    float3 velocity = Velocity * float3(1.0, box.Speed, 1.0);
    int kind = int(Kind);

    // A flake stops swaying where it lands.
    float ground = FindGround(position.xz);
    position.xz += FindSway(more, Sway * saturate((position.y - ground) * 0.8));
    ground = FindGround(position.xz);

    float2 corner = (float2(cornerNumber & 1u, cornerNumber >> 1u) * 2.0) - 1.0;
    float below = ground - position.y;
    float seconds = below / -velocity.y;
    float radius = Radius * lerp(0.7, 1.35, more.x);
    float3 toRight = Right;
    float3 toUp = Up;
    float shown = 1.0;
    float age = 0.0;
    int shape = ShapeStreak;

    if (seconds <= 0.0)
    {
        shown = 1.0 - smoothstep(0.38, 0.5, abs(inBox.y));
    }

    if (kind == KindRain)
    {
        float3 streak = velocity * (SecondsOfStreak * 0.5);
        toUp = -streak;
        toRight = normalize(cross(streak, position - Eye) + 0.000001);

        if (seconds > 0.0)
        {
            float3 hit = position - (velocity * seconds);

            // Beside a step, a drop would have landed at another height.
            if (seconds > SecondsOfSplash || abs(FindGround(hit.xz) - ground) > 0.06)
            {
                return Hide();
            }

            age = seconds / SecondsOfSplash;
            bool lies = more.y < 0.55;
            float wide = lies ? 0.075 : 0.06;
            shape = lies ? ShapeRing : ShapeSplash;
            position = float3(hit.x, ground + (lies ? 0.012 : 0.045), hit.z);
            toRight = (lies ? float3(1.0, 0.0, 0.0) : Right) * wide;
            toUp = lies ? float3(0.0, 0.0, -wide) : float3(0.0, 0.05, 0.0);
            shown = 1.0 - smoothstep(9.0, 20.0, distance(position, Eye));
        }
        else
        {
            position += streak * -1.0;
        }
    }
    else if (seconds > 0.0)
    {
        float most = kind == KindHail ? SecondsOfHail : SecondsOfFlake;

        if (seconds > most)
        {
            return Hide();
        }

        position.y = ground + (radius * 0.6);
        shown = 1.0 - smoothstep(most * 0.55, most, seconds);

        if (kind == KindHail)
        {
            // It bounces once, not very high, and rolls to a stop.
            float jump = lerp(0.8, 2.1, more.y);
            float side = more.z * Turn;
            position.y += max((jump * seconds) - (4.9 * seconds * seconds), 0.0);
            position.xz += float2(cos(side), sin(side)) * (0.45 * min(seconds, jump / 4.9));
        }
    }

    float3 toEye = position - Eye;
    float away = max(length(toEye), 0.001);
    float pixel = PixelSize * away;
    shown *= smoothstep(kind == KindRain ? 0.35 : 0.7, kind == KindRain ? 1.1 : 2.2, away);
    shown *= 1.0 - smoothstep(0.38, 0.5, max(abs(inBox.x), abs(inBox.z)));
    float3 light = Color * FindLightAt(position);

    if (kind == KindRain && shape == ShapeStreak)
    {
        // Narrower than a pixel, a streak gets fainter in place of narrower.
        float wide = max(radius, pixel * 0.55);
        shown *= radius / wide;
        toRight *= wide;
    }
    else if (kind != KindRain)
    {
        float wide = max(radius, pixel * 0.75);
        shown *= saturate((radius / wide) * (radius / wide) * 1.6);
        toRight *= wide;
        toUp *= wide;
        shape = kind == KindHail ? ShapeBall : kind == KindSnow ? ShapeFlake : ShapeAsh;

        if (kind == KindHail && seconds <= 0.0)
        {
            toUp = -velocity * 0.0022;
        }

        if (kind == KindAsh)
        {
            // A flat flake turns, so it is narrow now and then.
            float turning = (Weather.Seconds / Round * Turn * floor(70.0 + (110.0 * more.y))) + (more.z * Turn);
            float side = more.x * Turn;
            float3 along = (toRight * cos(side)) + (toUp * sin(side));
            float3 across = (toUp * cos(side)) - (toRight * sin(side));
            toRight = along;
            toUp = across * max(abs(cos(turning)), 0.3);

            if (more.z < Glow * 0.35)
            {
                float flicker = 0.7 + (0.3 * sin((Weather.Seconds / Round * Turn * floor(120.0 + (60.0 * more.x))) + (more.y * Turn)));
                light = float3(1.0, 0.3, 0.05) * (flicker * (IsBright > 0.0 ? 7.0 : 1.0));
                shown = saturate(shown * 1.6);
            }
        }
    }

    if (shown <= 0.004)
    {
        return Hide();
    }

    FallingCorner output;
    output.Place = corner;
    output.WorldPosition = position + (toRight * corner.x) + (toUp * corner.y);
    output.Light = float4(light, Alpha * shown);
    output.Shape = float3(shape, age, more.y);
    output.Position = mul(WorldToClip, float4(output.WorldPosition, 1.0));
    return output;
}
