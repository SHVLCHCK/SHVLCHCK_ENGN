// Shows water from the side: the picture behind it, bent and colored, with a mirror picture of what is above the surface.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#include "ColorScale.hlsli"
#include "PictureNoise.hlsli"
#include "FlatStyle.hlsli"

Texture2D<float4> PictureBehind : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

// The second picture of a pass that draws on two of them, such as the one for what shines.
Texture2D<float4> SecondPictureBehind : register(t1, space2);
SamplerState SecondPictureSampler : register(s1, space2);

cbuffer Water : register(b2, space3)
{
    // These come from SideWaterUniforms in FlatUniforms.cs, in the same order.
    float4 DeepColor; // And how deep one sees.
    float4 LineColor; // And how wide the line is.
    float4 FoamColor; // And how much foam there is.
    float4 Columns; // Where the first is, how far it is to the next, how many there are, and how high the water is at rest.
    float4 Mirror; // How much mirrors, how far down, how much of the surface is seen from above, and how much color it has at the surface.
    float4 Ripples; // How strong, how large, how far they have changed, and how far the water has flowed.
    float4 Light; // The beams, the net of light, the bending, and how much time went by.
    float4 Style;
    float4 ToPictureX; // And how fast the water flows.
    float4 ToPictureY;
    float4 Ends; // Where the water begins and ends.
    float4 Heights[256]; // Each has two columns, with the height above the rest and the foam.
};

static const float BlockSize = Style.x;

// Gives how high the water is above its rest, and how much foam there is.
float2 FindColumn(float x)
{
    float along = clamp((x - Columns.x) / Columns.y, 0.0, Columns.z - 1.001);
    int index = int(along);
    float4 first = Heights[index >> 1];
    float4 second = Heights[(index + 1) >> 1];
    float2 before = (index & 1) == 0 ? first.xy : first.zw;
    float2 after = ((index + 1) & 1) == 0 ? second.xy : second.zw;
    return lerp(before, after, along - index);
}

float FindSurface(float x)
{
    return RoundToBlock(Columns.w + FindColumn(x).x, BlockSize);
}

float2 FindPictureSize()
{
    float2 size;
    PictureBehind.GetDimensions(size.x, size.y);
    return size;
}

float2 FindPixel(float2 place)
{
    float3 whole = float3(place, 1.0);
    return float2(dot(ToPictureX.xyz, whole), dot(ToPictureY.xyz, whole));
}

// Reads the picture at a place in the world. In pixel art, that is one pixel in the middle of a pixel of the art, so nothing is ever blurred.
void ReadBehind(float2 place, out float4 first, out float4 second)
{
    float2 size = FindPictureSize();
    float2 pixel = clamp(FindPixel(place), 0.5, size - 0.5);

    if (BlockSize > 0.0)
    {
        int3 whole = int3(pixel + 0.25, 0);
        whole.xy = min(whole.xy, int2(size) - 1);
        first = PictureBehind.Load(whole);
#ifdef HAS_SECOND_PICTURE
        second = SecondPictureBehind.Load(whole);
#else
        second = 0.0;
#endif
        return;
    }

    first = PictureBehind.SampleLevel(PictureSampler, pixel / size, 0.0);
#ifdef HAS_SECOND_PICTURE
    second = SecondPictureBehind.SampleLevel(SecondPictureSampler, pixel / size, 0.0);
#else
    second = 0.0;
#endif
}

// Everything in the water sways slowly, more to the sides than up and down.
float2 FindSway(float2 place, float depth)
{
    float time = Light.w;
    float flowed = Ripples.w;
    float swing = sin((place.y * 2.3) + (time * 1.1) + ((place.x - flowed) * 0.7)) + (0.5 * sin((place.y * 5.1) - (time * 1.7) + ((place.x - flowed) * 1.9)));
    float2 way = float2(swing, 0.35 * sin(((place.x - flowed) * 1.6) + (time * 1.3))) * (Light.z * 0.11 * saturate(depth * 2.0));
    return float2(RoundToBlock(way.x, BlockSize), RoundToBlock(way.y, BlockSize));
}

// Ripples are long and flat, because one looks along the water.
float2 FindRipple(float x, float down)
{
    float2 at = float2((x - Ripples.w) / Ripples.y, down / (Ripples.y * 0.28));
    float2 slow = float2(Ripples.z * 0.5, Ripples.z * 0.9);
    float first = FindSoftLumps(at + slow, 3) - 0.5;
    float second = FindSoftLumps((at * float2(2.3, 1.9)) + float2(-slow.x * 1.4, slow.y * 1.3), 8) - 0.5;
    return float2(first + (0.6 * second), first - second);
}

float FindBeams(float2 place, float depth)
{
    // The beams come from the upper left and get wider and fainter on their way down.
    float across = place.x + (depth * 0.42);
    float time = Light.w * 0.25;
    float wide = FindSoftLumps(float2(across * 0.55, time), 21);
    float narrow = FindSoftLumps(float2(across * 1.6, time * 1.7), 22);
    float beam = smoothstep(0.42, 0.85, (wide * 0.65) + (narrow * 0.35));
    return beam * exp2(-depth * 0.22) * smoothstep(0.0, 0.25, depth);
}

// A drawn beam has one clear edge, and a second one where it is brightest.
float FindDrawnBeams(float beam)
{
    return Style.z > 0.0 ? (CutAt(beam, 0.22, 0.0, Style) * 0.28) + (CutAt(beam, 0.62, 0.0, Style) * 0.27) : beam;
}

// A net of thin bright lines that never stands still.
float FindNet(float2 place, float depth)
{
    float2 at = float2(place.x - (Ripples.w * 0.5), place.y * 1.6) * 0.9;
    float time = Light.w * 0.4;
    at += (float2(FindSoftLumps((at * 0.8) + time, 31), FindSoftLumps((at * 0.8) - time, 32)) - 0.5) * 1.4;
    float first = 1.0 - abs((FindSoftLumps(at * 1.3 + float2(time, 0.0), 33) * 2.0) - 1.0);
    float second = 1.0 - abs((FindSoftLumps((at * 1.3) + float2(4.7, -time), 34) * 2.0) - 1.0);
    return pow(saturate(first * second), 5.0) * 2.2 * exp2(-depth * 0.3) * smoothstep(0.0, 0.3, depth);
}

// Foam where a wave breaks, and streaks of it on a fast stream.
float FindFoam(float2 place, float depth, float splashed)
{
    float size = Style.z > 0.0 ? 0.22 : 0.11;
    float2 at = float2(place.x - Ripples.w, place.y - (Light.w * 0.15)) / size;
    float bubbles = (FindSoftLumps(at, 41) * 0.65) + (FindSoftLumps(at * 2.3, 42) * 0.35);
    float broken = FoamColor.w * splashed;
    float thick = 0.06 + (0.42 * broken);
    float atSurface = broken > 0.02 ? broken * 1.5 * (1.0 - (depth / thick)) - (bubbles * 0.75) : -1.0;

    float speed = saturate(abs(ToPictureX.w) / 3.0) * FoamColor.w;
    float streaks = FindSoftLumps(float2((place.x - Ripples.w) / 1.1, (depth / 0.13) + (sin(place.x * 0.9) * 0.4)), 43);
    float reach = max(Mirror.z, 0.45);
    float onStream = speed > 0.01 ? streaks - 1.0 + (speed * 0.42 * saturate(1.0 - (depth / reach))) : -1.0;
    return max(atSurface, onStream);
}

float3 ToPictureScale(float3 color)
{
#ifdef HAS_BRIGHT_LIGHT
    return ToLinear(color);
#else
    return color;
#endif
}

struct WaterPictures
{
    float4 Picture : SV_Target0;
#ifdef HAS_SECOND_PICTURE
    float4 SecondPicture : SV_Target1;
#endif
};

WaterPictures main(float2 world : TEXCOORD0, float4 position : SV_Position)
{
    float2 place = FindBlock(world, BlockSize);
    float2 column = FindColumn(place.x);
    float surface = RoundToBlock(Columns.w + column.x, BlockSize);
    float depth = surface - place.y;
    float perPixel = max(abs(ToPictureY.y), 0.0001);
    float inside = BlockSize > 0.0 ? step(0.0, depth) : saturate((depth * perPixel) + 0.5);

    if (inside <= 0.0)
    {
        discard;
    }

    depth = max(depth, 0.0);
    float fromAbove = Mirror.z;
    float isOnTop = fromAbove > 0.0 ? CutAt(fromAbove - depth, 0.0, 0.04, Style) : 0.0;
    float below = max(depth - fromAbove, 0.0);

    // What is in the water, a little aside of where it really is.
    float2 source = place + FindSway(place, depth);
    float room = BlockSize > 0.0 ? BlockSize * 0.5 : 0.5 / perPixel;
    source.x = clamp(source.x, min(Ends.x + room, place.x), max(Ends.y - room, place.x));
    source.y = min(source.y, FindSurface(source.x) - room);
    float4 behind;
    float4 ownLight;
    ReadBehind(source, behind, ownLight);

    float hidden = 1.0 - ((1.0 - Mirror.w) * exp2(-below / DeepColor.w));
    hidden = lerp(hidden, max(hidden, 0.55), isOnTop);

    // Depth is seen all over the water, so it needs more steps than the rest.
    hidden = StepShare(hidden, place, float4(Style.x, Style.y * 2.0, Style.zw));
    float3 deep = ToPictureScale(DeepColor.rgb);
    float3 lit = ToPictureScale(LineColor.rgb);
    float3 color = lerp(behind.rgb, deep, hidden);
    float3 shining = ownLight.rgb * (1.0 - hidden);

    // The mirror picture stands on its head below the line, and ripples move its rows.
    float2 ripple = FindRipple(place.x, depth) * (Ripples.x * saturate((depth * 2.5) + 0.12));
    float2 mirrored = float2(place.x + (ripple.x * 0.75), surface + (depth * (fromAbove > 0.0 ? 1.35 : 1.0)) + (ripple.y * 0.5));
    mirrored = FindBlock(mirrored, BlockSize);
    mirrored.y = max(mirrored.y, surface + room);
    float2 mirrorPixel = FindPixel(mirrored);
    float height = FindPictureSize().y;
    float isKnown = smoothstep(0.0, height * 0.12, mirrorPixel.y);
    float fades = saturate(1.0 - (below / Mirror.y));
    float mirrors = Mirror.x * isKnown * lerp(fades * fades, 1.0, isOnTop);
    mirrors = StepShare(mirrors, place + BlockSize, Style);
    float4 above;
    float4 lightAbove;
    ReadBehind(mirrored, above, lightAbove);
    color = lerp(color, lerp(above.rgb, deep, 0.18), mirrors);
    shining = lerp(shining, lightAbove.rgb, mirrors);

    // Light from above only reaches what is under the surface.
    float underTop = 1.0 - isOnTop;
    float beams = Light.x > 0.0 ? FindDrawnBeams(FindBeams(place, below)) * Light.x * 0.5 : 0.0;
    float net = Light.y > 0.0 ? FindNet(place, below) * Light.y : 0.0;
    net = Style.z > 0.0 ? step(0.2, net) * 0.22 * Light.y : net * 0.45;
    color += lit * ((beams + net) * underTop);

    // Small bright crests move over a surface that is seen from above, and over ripples near the line.
    float crest = FindRipple(place.x + 3.1, depth * 1.4).x;
    float reach = max(fromAbove, 0.35);
    float glints = CutAt(crest, 0.42, 0.25, Style) * Ripples.x * saturate(1.0 - (depth / reach)) * saturate(depth * 8.0);
    color = lerp(color, lit, saturate(glints * 0.8));

    // The line at the surface, and a second one where the view goes under it.
    float wide = LineColor.w > 0.0 && BlockSize > 0.0 ? max(RoundToBlock(LineColor.w, BlockSize), BlockSize) : LineColor.w;
    float atLine = LineColor.w > 0.0 ? 1.0 - CutAt(depth, wide, LineColor.w, Style) : 0.0;
    float atFront = fromAbove > 0.0 && LineColor.w > 0.0 ? (1.0 - CutAt(below, wide * 0.7, LineColor.w, Style)) * underTop * 0.6 : 0.0;
    float onLine = max(atLine, atFront) * 0.85;
    color = lerp(color, lit, onLine);

    float foam = CutAt(FindFoam(place, depth, column.y), 0.0, 0.25, Style) * 0.92;
    color = lerp(color, ToPictureScale(FoamColor.rgb), foam);
    shining *= (1.0 - onLine) * (1.0 - foam);

    WaterPictures output;

    if (inside < 1.0)
    {
        float4 outside = PictureBehind.Load(int3(position.xy, 0));
        color = lerp(outside.rgb, color, inside);
    }

#ifdef HAS_SECOND_PICTURE
    // This pass keeps only what shines by itself, on both of its pictures.
    float4 secondBehind = SecondPictureBehind.Load(int3(position.xy, 0));
    float kept = (1.0 - hidden) * (1.0 - mirrors) * (1.0 - onLine) * (1.0 - foam);
    float3 own = (behind.rgb * kept) + (above.rgb * (mirrors * (1.0 - onLine) * (1.0 - foam)));
    float4 firstBehind = PictureBehind.Load(int3(position.xy, 0));
    output.Picture = float4(lerp(firstBehind.rgb, own, inside), lerp(firstBehind.a, 1.0, inside));
    output.SecondPicture = float4(lerp(secondBehind.rgb, shining, inside), lerp(secondBehind.a, 1.0, inside));
#else
    output.Picture = float4(color, 1.0);
#endif
    return output;
}
