// Draws slime: the drops are added up like hills, and everything above one height is one shape with one edge.
// SDL's rules for Direct3D 12: the uniform buffers of a fragment shader are in space3.

#include "ColorScale.hlsli"
#include "PictureNoise.hlsli"
#include "FlatStyle.hlsli"

cbuffer SlimeNumbers : register(b2, space3)
{
    // These come from SlimeUniforms in FlatUniforms.cs, in the same order.
    float4 Color;
    float4 EdgeColor; // And how wide the edge is.
    float4 ShineColor; // And how strong the light on it is.
    float4 Heat; // How hot it is, how bright, how strong its halo is, and how many drops there are.
    float4 Limits; // How high the ground and the ceiling are.
    float4 Style;
    float4 Drops[48];
};

// The hill of a drop ends at this many times its radius.
static const float ReachForRadius = 2.2;

struct Field
{
    float Height; // 1 at the edge of the slime, and more inside.
    float2 Slope;
};

Field FindField(float2 place)
{
    // With this, the edge of a drop that is alone is exactly at its radius.
    static const float AtRadius = 0.49947;
    Field field;
    field.Height = 0.0;
    field.Slope = 0.0;

    for (int index = 0; index < int(Heat.w); index++)
    {
        float2 way = place - Drops[index].xy;
        float reach = max(Drops[index].z * ReachForRadius, 0.0001);
        float inside = saturate(1.0 - (dot(way, way) / (reach * reach)));
        field.Height += inside * inside * inside / AtRadius;
        field.Slope -= way * (6.0 * inside * inside / (reach * reach * AtRadius));
    }

    return field;
}

float FindHotPlaces(float2 place)
{
    float2 at = float2(place.x * 1.7, (place.y * 1.7) + (Style.w * 0.12));
    float2 bent = at + ((FindSoftLumps((at * 0.9) + (Style.w * 0.07), 51) - 0.5) * 1.3);
    float veins = 1.0 - abs((FindSoftLumps(bent * 1.4, 52) * 2.0) - 1.0);
    float small = 1.0 - abs((FindSoftLumps(bent * 3.3, 53) * 2.0) - 1.0);
    float hot = (veins * 0.75) + (small * 0.25);
    return smoothstep(1.05 - (Heat.x * 0.75), 1.25 - (Heat.x * 0.6), hot);
}

struct SlimeLook
{
    float3 Seen;
    float Hot;
    float Alpha;
};

SlimeLook FindLook(float2 world)
{
    float2 place = FindBlock(world, Style.x);
    Field field = FindField(place);
    float steep = max(length(field.Slope), 0.0001);

    // How far it is to the edge. Far inside, the hills are flat, and the number only has to be large.
    float inside = (field.Height - 1.0) / steep;
    float shown = Style.x > 0.0 ? step(0.0, inside) : saturate((inside / max(fwidth(world.x), 0.00001)) + 0.5);
    shown *= step(Limits.x, place.y) * step(place.y, Limits.y);

    float wide = EdgeColor.w > 0.0 && Style.x > 0.0 ? max(EdgeColor.w, Style.x) : EdgeColor.w;
    float edge = wide > 0.0 ? 1.0 - CutAt(inside, wide, wide, Style) : 0.0;

    // It is round: near the edge its surface looks to the side, and in the middle to the viewer.
    float2 outward = -field.Slope / steep;
    float slope = 1.0 - saturate(inside / 0.45);
    slope *= slope;
    float2 toLight = normalize(float2(-0.55, 0.83));
    float facing = dot(outward, toLight) * slope;
    float light = StepShare(saturate(0.5 + (facing * 0.6)), place, Style);
    float3 color = Color.rgb * lerp(0.55, 1.3, light);

    // Light shines through where it is thin, on the side away from the lamp.
    color += Color.rgb * (saturate(-facing) * 0.35 * (1.0 - (Color.a * 0.5)));

    float spot = Style.z > 0.0
        ? CutAt(facing, 0.3, 0.1, Style) * (1.0 - CutAt(facing, 0.62, 0.1, Style))
        : pow(saturate(1.0 - (abs(facing - 0.42) * 3.2)), 3.0);
    color = lerp(color, ShineColor.rgb, saturate(spot * ShineColor.w));

    SlimeLook look;
    look.Hot = Heat.x > 0.0 ? StepShare(FindHotPlaces(place) * (1.0 - (edge * 0.6)), place, Style) : 0.0;
    float3 hotColor = lerp(ShineColor.rgb * float3(1.0, 0.45, 0.25), ShineColor.rgb, look.Hot);
    color = lerp(color, EdgeColor.rgb, edge);
    look.Seen = saturate(lerp(color, hotColor, look.Hot));

    // One sees less through it where one looks along its surface.
    look.Alpha = shown * lerp(lerp(Color.a, 1.0, max(slope * 0.45, saturate(spot * ShineColor.w))), 1.0, max(edge, look.Hot));
    return look;
}

#ifdef FINDS_WHAT_SHINES

struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(float2 world : TEXCOORD0)
{
    SlimeLook look = FindLook(world);
    float3 light = ToLinear(look.Seen) * (look.Alpha * look.Hot);
    OwnLight output;
#ifdef HAS_BRIGHT_LIGHT
    output.OwnColor = float4(light * Heat.y, look.Alpha);
    output.Halo = float4(light * (max(Heat.y, 1.0) * Heat.z), look.Alpha);
#else
    output.OwnColor = float4(look.Seen * (look.Alpha * look.Hot * min(Heat.y, 1.0)), look.Alpha);
    output.Halo = float4(light * Heat.z, look.Alpha);
#endif
    return output;
}

#else

float4 main(float2 world : TEXCOORD0) : SV_Target0
{
    SlimeLook look = FindLook(world);
#ifdef HAS_BRIGHT_LIGHT
    return float4(ToLinear(look.Seen) * (look.Alpha * lerp(1.0, max(Heat.y, 1.0), look.Hot)), look.Alpha);
#else
    return float4(look.Seen * look.Alpha, look.Alpha);
#endif
}

#endif
