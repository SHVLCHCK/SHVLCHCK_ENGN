// Makes one corner of one blade of grass. A blade is a narrow strip that gets thinner to its tip and bends like a rod.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

#include "Wind.hlsli"
#include "Swaying.hlsli"
#include "FoliageCorner.hlsli"

#ifdef HAS_MEMORY
#include "GroundMemoryNumbers.hlsli"

// SDL's rules for Direct3D 12: the textures and samplers of a vertex shader are in space0. It says where the grass lies to, along X and Z.
Texture2D<float2> TroddenGrass : register(t0, space0);
SamplerState TroddenSampler : register(s0, space0);
#endif

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

cbuffer Grass : register(b1, space1)
{
    // These come from GrassUniforms.cs, in the same order.
    WindNow Wind;
    float3 Eye;
    float PixelSize; // How much of the world one pixel covers, for each unit of the distance. 0 for a flat view.
    float3 Right; // To the right on the picture.
    float FullDistance;
    float3 RootColor;
    float Reach;
    float3 TipColor;
    float Amount;
    float3 DryColor;
    float Dryness;
    float Height;
    float HeightDifference;
    float HalfWidth;
    float Softness;
    float Lean;
    float Shine;
    float PushCount;
    float Segments; // How many pieces a blade has. Its corners lie on the same curve with any number.
    float3 GroundColor; // What the grass looks like from far away.
    float Unused;
    float4 Pushes[8]; // Places, and how far each one reaches.
    float4 PushStrengths[2];
#ifdef HAS_MEMORY
    MemoryNow Memory;
#endif
};

struct BladeInput
{
    // These come from GrassBlade.cs, in the same order.
    float3 Root : TEXCOORD0;
    float4 Chances : TEXCOORD1; // Where it leans to, how short it is, how far it leans, and how soon it is dry.
    float4 GroundAndOrder : TEXCOORD2;
};

// The farthest that a blade can bend, in radians. It is a little more than flat on the ground.
static const float MostBend = 1.75;

// Blades that are about to go get narrower over this part of those that stay. FoliageRenderer.cs has the same number.
static const float FadingPart = 0.15;

// Narrower than this many pixels, blades would flicker.
static const float LeastPixels = 0.7;

// Gives how much the things that go through the grass bend a blade, as a direction with a length from 0 to 1.
float2 FindPush(float3 root, float height, float2 ownDirection)
{
    float2 sum = 0.0;

    for (int index = 0; index < int(PushCount); index++)
    {
        float3 way = root - Pushes[index].xyz;
        float reach = Pushes[index].w;

        // Something round is narrower near the ground than in its middle, and pushes nothing when it is above the grass.
        float above = -way.y - reach;
        float touches = saturate(1.0 - (above / height));
        float distance = length(way.xz);
        float near = 1.0 - smoothstep(reach * 0.55, reach + (height * 0.5), distance);
        float2 away = distance > 0.001 ? way.xz / distance : ownDirection;

        // Right below, there is no way out, so each blade falls to its own side.
        away = normalize(lerp(ownDirection, away, saturate(distance / (reach * 0.5))) + 0.0001);
        sum += away * (near * touches * PushStrengths[uint(index) / 4u][uint(index) % 4u]);
    }

    float most = length(sum);
    return most > 1.0 ? sum / most : sum;
}

FoliageCorner main(BladeInput input, uint corner : SV_VertexID)
{
    float3 ground = normalize((input.GroundAndOrder.xyz * 2.0) - 1.0);
    float distanceToEye = distance(input.Root, Eye);

    // In the distance there are fewer blades. Those that stay are wider in turn, and at the end they sink into the ground.
    float share = min(FullDistance / max(distanceToEye, 0.001), 1.0);
    float kept = Amount * share;
    float staying = saturate(((kept * (1.0 + FadingPart)) - input.GroundAndOrder.w) / max(FadingPart * kept, 0.0001));
    float sinking = saturate((Reach - distanceToEye) / (Reach * 0.35));
    float height = Height * (1.0 - (HeightDifference * input.Chances.y)) * sinking * sqrt(staying);

    float angle = input.Chances.x * 6.2831853;
    float2 ownDirection = float2(cos(angle), sin(angle));

    // The wind bends it, and it swings a little around that.
    float speed = FindWindSpeed(Wind, input.Root.xz);
    float leaning = FindLeaning(speed);
    float phase = (input.Chances.z * 5.0) + dot(input.Root.xz, float2(0.9, 1.3));
    float swinging = 0.85 + (0.2 * sin((5.0 * Wind.Flutter) + phase));
    float2 windDirection = FindWindDirection(Wind);
    float2 bend = ownDirection * (Lean * (0.25 + input.Chances.z));
    float windBend = Softness * leaning * 1.7;
    bend = (bend * (1.0 - (0.5 * leaning))) + (windDirection * (windBend * swinging));
    bend += float2(-windDirection.y, windDirection.x) * (windBend * 0.12 * sin((3.0 * Wind.Flutter) + (phase * 1.7)));

    float2 push = FindPush(input.Root, Height, ownDirection);
#ifdef HAS_MEMORY
    // No blade falls exactly as its neighbors do.
    float2 trodden = TroddenGrass.SampleLevel(TroddenSampler, input.Root.xz * Memory.PicturesPerUnit, 0.0);
    trodden *= FindShareOfMemory(Memory, input.Root.xz) * (0.82 + (0.18 * input.Chances.y));
    trodden += ownDirection * (length(trodden) * 0.35);
    push += trodden * (1.0 - (0.7 * length(push)));
    push /= max(length(push), 1.0);
#endif
    bend = (bend * (1.0 - length(push))) + (push * 1.5);
    float bendLength = length(bend);
    float2 bendDirection = bendLength > 0.0001 ? bend / bendLength : ownDirection;
    bendLength = min(bendLength, MostBend);

    // Each two corners are at one height, and the last one is the tip.
    float up = min(float(corner / 2u) / Segments, 1.0);
    float side = up >= 1.0 ? 0.0 : (corner % 2u == 0u ? -1.0 : 1.0);
    Bent bent = FindBent(up * height, bendLength / max(height, 0.0001));
#ifdef HAS_MEMORY
    // What was trodden down is broken near its root, so it lies on the ground instead of making a bow.
    float lying = min(length(trodden), 1.0) * 0.85;
    bent.Along = lerp(bent.Along, up * height * 0.97, lying);
    bent.Up = lerp(bent.Up, up * height * (0.1 + (0.14 * input.Chances.w)), lying);
#endif

    // Far away, all blades show their broad side, because a narrow one would come and go.
    float2 broad = float2(-ownDirection.y, ownDirection.x);
    float2 toRight = normalize(Right.xz + 0.00001);
    broad = dot(broad, toRight) < 0.0 ? -broad : broad;
    broad = normalize(lerp(broad, toRight, 0.35 + (0.5 * saturate(distanceToEye / (FullDistance * 2.0)))));
    float halfWidth = max(HalfWidth / max(share, 0.02), PixelSize * distanceToEye * LeastPixels * 0.5) * staying;
    halfWidth *= 1.0 - (up * up);

    // The bend begins straight up, whatever the slope of the ground is, as real grass does.
    float3 worldPosition = input.Root + float3(bendDirection.x * bent.Along, bent.Up, bendDirection.y * bent.Along);
    worldPosition.xz += broad * (halfWidth * side);

    // The upper side of a bent blade faces up, and that of an upright one to the side.
    float sine;
    float cosine;
    sincos(bent.Turn, sine, cosine);
    float3 upperSide = float3(-bendDirection.x * cosine, sine, -bendDirection.y * cosine);

    float dry = saturate((((Dryness * 1.2) - input.Chances.w) * 6.0) + 0.5) * step(0.001, Dryness);
    float3 color = lerp(RootColor, lerp(TipColor, DryColor, dry), up);
    color *= 0.88 + (0.24 * input.Chances.y);

    // Far away, light tips and dark roots would only be single specks, so the blades get the color that all of them have together.
    color = lerp(color, GroundColor, 0.85 * smoothstep(FullDistance, max(Reach * 0.7, FullDistance * 1.01), distanceToEye));
    color *= 1.0 + (Shine * 1.4 * up * (saturate(windBend * swinging) - 0.35) * (1.0 - length(push)));

    return CreateCorner(WorldToClip, worldPosition, float2(0.5, 0.5), color, normalize(ground + (upperSide * 0.35)));
}
