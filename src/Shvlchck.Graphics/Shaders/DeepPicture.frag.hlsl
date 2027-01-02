// Colors one pixel of a painting with depth. DeepPictureUniforms.cs works out all that changes with time. The corners come from LivingPicture.vert.hlsl.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#include "ColorScale.hlsli"
#include "PictureNoise.hlsli"

Texture2D<float4> PictureTexture : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

Texture2D<float4> GuideTexture : register(t1, space2); // Red says how near a place is, green how much clouds drift, and blue where water falls.
SamplerState GuideSampler : register(s1, space2);

cbuffer DeepNumbers : register(b2, space3)
{
    // These come from DeepPictureUniforms.cs, in the same order.
    float4 Inside;
    float4 Shift; // How far the nearest things are moved, the depth that stands still, and the width for a height of 1.
    float4 Numbers; // From which depth, up to which depth fog lies, how bright the lights are, and how strong their halo is.
    float4 Tint;
    float4 Clouds; // The way of one round, how far the round is, and how much they whirl.
    float4 Falls; // The way of one round, how far the round is, how far the streaks came, and how strong they are.
    float4 FallColor;
    float4 Counts; // How many fogs, lights and floats there are.
    float4 FogPlaces[4]; // The depth, the middle, how far it reaches, and how strong it is.
    float4 FogColors[4]; // And how many swathes are in the height of the painting.
    float4 FogMovements[4];
    float4 LightPlaces[8]; // And one divided by how far it reaches aside and up.
    float4 LightColors[8]; // And how strong it is now.
    float4 LightTurns[8]; // The cosine, the sine, and how much of it is in the air.
    float4 FloatPlaces[16];
    float4 FloatWays[16];
};

static const int StepsToDepth = 5;
static const float SoftEdge = 0.05; // How many depths the edge between near and far is wide.

float3 ReadGuide(float2 at)
{
    return GuideTexture.SampleLevel(GuideSampler, saturate(at), 0.0).rgb;
}

// Finds which place of the painting shows at a place of the picture. Near things are moved farther, so this goes toward the answer in steps.
float2 FindSource(float2 place)
{
    // Beginning with the nearest lets a tower cover what is behind it, and not the other way around.
    float2 at = place - (Shift.xy * (1.0 - Shift.z));

    for (int count = 0; count < StepsToDepth; count++)
    {
        at = place - (Shift.xy * (ReadGuide(at).r - Shift.z));
    }

    // Beside an edge there can be no answer, and the steps go back and forth between near and far. What is farther belongs there.
    float depth = ReadGuide(at).r;
    float2 other = place - (Shift.xy * (depth - Shift.z));
    return ReadGuide(other).r < depth ? other : at;
}

// Gives how far what floats is from its place here. It fades out around the thing, so that nothing tears.
float2 FindFloating(float2 at)
{
    float2 way = 0.0;

    for (int index = 0; index < int(Counts.z); index++)
    {
        float4 thing = FloatPlaces[index];
        float away = length((at - thing.xy) * float2(Shift.w, 1.0)) / thing.z;
        way += FloatWays[index].xy * smoothstep(2.0, 1.0, away);
    }

    return way;
}

float3 ReadPicture(float2 at, float2 alongX, float2 alongY)
{
    float4 color = PictureTexture.SampleGrad(PictureSampler, clamp(at, Inside.xy, Inside.zw), alongX, alongY);
    return color.rgb / max(color.a, 0.0001);
}

// Mixes the same picture at two moments of its way, so that one never sees the moment in which it begins anew. What does not move itself, such as a
// tower before the clouds, is never carried along.
float3 ReadMoving(float3 still, float2 at, float2 way, float share, float3 channel, float2 alongX, float2 alongY)
{
    float2 first = at - (way * (share - 0.5));
    float2 second = at - (way * (frac(share + 0.5) - 0.5));
    float here = dot(ReadGuide(at), channel);
    float2 moves = saturate(float2(dot(ReadGuide(first), channel), dot(ReadGuide(second), channel)) / here);
    float mix = abs((share * 2.0) - 1.0);
    float2 parts = moves * float2(1.0 - mix, mix);
    return (ReadPicture(first, alongX, alongY) * parts.x) + (ReadPicture(second, alongX, alongY) * parts.y) + (still * (1.0 - parts.x - parts.y));
}

// Gives the clouds a way that differs a little from place to place.
float2 FindWayOfClouds(float2 at)
{
    float2 place = at * float2(Shift.w, 1.0) * 3.5;
    float turn = (FindSoftLumps(place, 41) - 0.5) * 6.0 * Clouds.w;
    float sine, cosine;
    sincos(turn, sine, cosine);
    float2 way = Clouds.xy * float2(Shift.w, 1.0);
    return float2((way.x * cosine) - (way.y * sine), (way.x * sine) + (way.y * cosine)) * (0.6 + FindSoftLumps(place * 1.7, 42)) / float2(Shift.w, 1.0);
}

struct DeepLook
{
    float3 Seen; // Scaled by its alpha.
    float3 Shining; // What the lights add, scaled too.
    float Alpha;
};

DeepLook FindLook(float2 place)
{
    float2 alongX = ddx(place);
    float2 alongY = ddy(place);
    float2 at = FindSource(place);
    at -= FindFloating(at);
    float3 guide = ReadGuide(at);
    float3 seen = ReadPicture(at, alongX, alongY);

    if (guide.g > 0.004 && Clouds.z + abs(Clouds.x) + abs(Clouds.y) > 0.0)
    {
        seen = ReadMoving(seen, at, FindWayOfClouds(at) * guide.g, Clouds.z, float3(0.0, 1.0, 0.0), alongX, alongY);
    }

    if (guide.b > 0.004 && Falls.x > 0.0)
    {
        float3 falling = ReadMoving(seen, at, float2(0.0, Falls.x * guide.b), Falls.y, float3(0.0, 0.0, 1.0), alongX, alongY);
        seen = lerp(seen, falling, guide.b);

        // Long streaks run down, and finer ones a little faster.
        float across = at.x * Shift.w;
        float streaks = FindSoftLumps(float2(across * 260.0, ((at.y - Falls.z) * 22.0)), 51);
        streaks *= FindSoftLumps(float2(across * 610.0, ((at.y - (Falls.z * 1.25)) * 48.0)), 52);
        seen += FallColor.rgb * (smoothstep(0.25, 0.75, streaks) * guide.b * Falls.w) * (1.0 - seen);
    }

    float3 shining = 0.0;
    float brightest = max(seen.r, max(seen.g, seen.b));
    float bright = smoothstep(0.22, 0.9, brightest);

    for (int lightIndex = 0; lightIndex < int(Counts.y); lightIndex++)
    {
        float4 light = LightPlaces[lightIndex];
        float3 turn = LightTurns[lightIndex].xyz;
        float2 way = (at - light.xy) * float2(Shift.w, -1.0);
        way = float2((way.x * turn.x) + (way.y * turn.y), (way.y * turn.x) - (way.x * turn.y)) * light.zw;
        float near = saturate(1.0 - dot(way, way));
        shining += LightColors[lightIndex].rgb * (LightColors[lightIndex].w * near * near * ((bright * (1.0 - turn.z)) + turn.z));
    }

    // A light shows the painting that it falls on, and does not cover it.
    shining *= 0.35 + (0.65 * seen);
    DeepLook look;
    look.Alpha = Numbers.x <= 0.0 ? 1.0 : smoothstep(Numbers.x - SoftEdge, Numbers.x + SoftEdge, guide.r);
    look.Seen = seen * look.Alpha;
    look.Shining = shining * look.Alpha;

    for (int fogIndex = 0; fogIndex < int(Counts.x); fogIndex++)
    {
        float4 fog = FogPlaces[fogIndex];

        if (fog.x < Numbers.x || (fog.x >= Numbers.y && Numbers.y < 1.0))
        {
            continue;
        }

        float2 inFog = place - (Shift.xy * (fog.x - Shift.z));
        float height = saturate(1.0 - (abs(inFog.y - fog.y) / fog.z));
        float inFront = smoothstep(-SoftEdge, SoftEdge, fog.x - guide.r + 0.02);

        if (height * inFront > 0.0)
        {
            float3 movement = FogMovements[fogIndex].xyz;
            float2 swathe = float2(inFog.x * Shift.w, inFog.y * 2.2) * FogColors[fogIndex].w;
            float lumps = FindRoughLumps(float2(swathe.x - movement.x, swathe.y + movement.z), 61 + fogIndex);
            lumps = lerp(lumps, FindRoughLumps(float2((swathe.x * 0.7) - (movement.x * 0.55) + 31.0, (swathe.y * 0.8) + movement.y), 71 + fogIndex), 0.5);
            float cover = smoothstep(0.30, 0.72, lumps) * height * height * (3.0 - (2.0 * height)) * fog.w * inFront;
            look.Seen = lerp(look.Seen, FogColors[fogIndex].rgb, cover);
            look.Shining *= 1.0 - cover;
            look.Alpha = lerp(look.Alpha, 1.0, cover);
        }
    }

    look.Seen *= Tint.rgb * Tint.a;
    look.Shining = look.Shining * Tint.rgb * Tint.a;
    look.Alpha *= Tint.a;
    return look;
}

#ifdef FINDS_WHAT_SHINES

struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(float2 place : TEXCOORD0)
{
    DeepLook look = FindLook(place);
    float3 light = ToLinear(saturate(look.Shining));
    OwnLight output;
#ifdef HAS_BRIGHT_LIGHT
    output.OwnColor = float4(light * Numbers.z, look.Alpha);
    output.Halo = float4(light * (max(Numbers.z, 1.0) * Numbers.w), look.Alpha);
#else
    float strongest = saturate(max(look.Shining.r, max(look.Shining.g, look.Shining.b)));
    output.OwnColor = float4(saturate(look.Seen + look.Shining) * (strongest * min(Numbers.z, 1.0)), look.Alpha);
    output.Halo = float4(light * Numbers.w, look.Alpha);
#endif
    return output;
}

#else

float4 main(float2 place : TEXCOORD0) : SV_Target0
{
    DeepLook look = FindLook(place);
#ifdef HAS_BRIGHT_LIGHT
    float3 seen = ToLinear(look.Seen / max(look.Alpha, 0.0001)) * look.Alpha;
    return float4(seen + (ToLinear(look.Shining) * max(Numbers.z, 1.0)), look.Alpha);
#else
    return float4(min(look.Seen + look.Shining, look.Alpha), look.Alpha);
#endif
}

#endif
