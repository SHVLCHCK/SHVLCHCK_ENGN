// Draws fog in a flat view, or the snow that lies on a ledge.
// SDL's rules for Direct3D 12: the uniform buffers of a fragment shader are in space3.

#include "ColorScale.hlsli"
#include "PictureNoise.hlsli"
#include "FlatStyle.hlsli"

cbuffer Bank : register(b2, space3)
{
    // These come from BankUniforms in FlatUniforms.cs, in the same order.
    float4 Area; // Left, bottom, right and top.
    float4 Color;
    float4 Lumps; // How large they are, how many holes there are, how soft the top is, and what makes it different from others.
    float4 Movement; // How far it was carried, 1 for snow, and how deep the snow is. For snow, the first is the height of the ledge.
    float4 Style;
};

float4 MakeColor(float3 color, float alpha)
{
#ifdef HAS_BRIGHT_LIGHT
    return float4(ToLinear(color) * alpha, alpha);
#else
    return float4(color * alpha, alpha);
#endif
}

float4 FindFog(float2 place)
{
    float2 at = (place - Movement.xy) / Lumps.x;
    float time = Style.w * 0.05;
    int chance = int(Lumps.w * 1000.0);
    float2 slow = float2(at.x * 0.7, at.y * 1.5);
    float lumps = (FindSoftLumps(slow + float2(time, time * 0.6), chance) * 0.6) + (FindSoftLumps((slow * 2.3) - float2(time * 1.7, 0.0), chance + 1) * 0.28);
    lumps += Style.z > 0.0 ? 0.06 : FindSoftLumps((slow * 5.1) + (time * 2.3), chance + 2) * 0.12;
    float up = saturate((place.y - Area.y) / max(Area.w - Area.y, 0.0001));

    // The lumps reach up to different heights, so the top is never a straight line. The bottom ends softly over the ground.
    float height = Lumps.z > 0.0 ? (1.0 - smoothstep(1.0 - Lumps.z, 1.0, up + ((0.5 - lumps) * 0.7 * Lumps.y))) * smoothstep(0.0, 0.3, up) : 1.0;
    float thick = lerp(1.0, smoothstep(0.25, 0.72, lumps), Lumps.y) * height;

    // A drawn bank is one clear shape with a lighter rim. The usual one has no edge anywhere.
    if (Style.z > 0.0)
    {
        thick = Style.x > 0.0 ? StepShare(thick, place, Style) : (CutAt(thick, 0.18, 0.0, Style) * 0.5) + (CutAt(thick, 0.5, 0.0, Style) * 0.5);
    }

    return MakeColor(saturate(Color.rgb), Color.a * thick);
}

float4 FindSnow(float2 place)
{
    float ground = Movement.x;
    float deep = Movement.w;
    float fromEnd = min(place.x - Area.x, Area.z - place.x);
    float round = sqrt(saturate(fromEnd / max(deep * 1.2, 0.0001)));
    float hills = FindSoftLumps(float2(place.x * 0.9, 0.5), 5) + (0.5 * FindSoftLumps(float2(place.x * 2.7, 0.5), 6));
    float top = deep * (0.65 + (0.6 * hills)) * lerp(0.35, 1.0, round);
    float hangs = deep * 0.45 * smoothstep(0.35, 0.8, FindSoftLumps(float2(place.x * 3.1, 0.5), 7));

    if (Style.x > 0.0)
    {
        // With little snow, some pixels are white and others are not yet.
        float layers = top / Style.x;
        top = floor(layers + FindChanceAt(int3(int(floor(place.x / Style.x)), 0, 9))) * Style.x;
        hangs = floor((hangs / Style.x) + 0.5) * Style.x;
    }

    float up = place.y - ground;
    float shown = CutAt(top - up, 0.0, 0.03, Style) * CutAt(up + hangs, 0.0, 0.02, Style) * step(0.0001, top);
    float fromTop = saturate((top - up) / max(deep * 1.4, 0.0001));
    float shade = Style.z > 0.0 ? CutAt(fromTop, 0.6, 0.0, Style) * 0.22 : fromTop * 0.28;
    return MakeColor(Color.rgb * (1.0 - (shade * float3(1.0, 0.72, 0.35))), shown);
}

float4 main(float2 world : TEXCOORD0) : SV_Target0
{
    float2 place = FindBlock(world, Style.x);
    return Movement.z > 0.5 ? FindSnow(place) : FindFog(place);
}
