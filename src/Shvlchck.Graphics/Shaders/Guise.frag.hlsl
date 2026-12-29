// Colors one pixel of a sprite or a mesh in a guise, such as one that is burning away. Guise.cs explains what the guises are.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#include "Guise.hlsli"

#ifdef ON_MESH
// Inside a hollow thing, it is darker.
static const float ShareOfLightInside = 0.45;
#endif

#ifndef FINDS_WHAT_SHINES

#define HAS_LAMPS
#include "LightOnSprite.hlsli"
#include "Haze.hlsli"

// Gives the light of the world on the thing, as it is without a guise.
float3 FindLightOnThing(float3 worldPosition, float3 normal)
{
#ifdef ON_MESH
    float facing = saturate(dot(normal, TowardLight));
    float arriving = FindLightThatArrives(worldPosition, normal, facing);
    return AmbientLight + (DirectLight * facing * arriving) + AddUpLamps(worldPosition, normal, 0.0);
#else
    return FindLightOnSprite(worldPosition, normal, MiddleOfFigure.w);
#endif
}

#else

struct ThingLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

#endif

// Bright light shows what glows brighter than white, so that it gets a glare.
static const float BrightnessOfShine = 2.0;

#ifdef ON_MESH
#define THING SilhouetteCorner input, bool isFront : SV_IsFrontFace
#else
#define THING SilhouetteCorner input
#endif

#ifdef FINDS_WHAT_SHINES
ThingLight main(THING)
#else
float4 main(THING) : SV_Target0
#endif
{
    Guised guised = FindGuise(input);
    float4 color = guised.Color;
    float share = guised.Share;

    if (Extra.w > 0.5)
    {
        // Something solid is either there or not.
        clip((share * color.a) - 0.5);
        color.rgb /= color.a;
        color.a = 1.0;
        share = 1.0;
    }

    clip((color.a * share) - 0.002);
    float3 normal = normalize(input.Normal);
#ifdef ON_MESH
    normal = isFront ? normal : -normal;
    color.rgb *= isFront ? 1.0 : ShareOfLightInside;
#endif

#ifdef FINDS_WHAT_SHINES

    float shining = guised.ShareOfShine * HotColor.a;
#ifdef HAS_BRIGHT_LIGHT
    float3 own = ToLight(color).rgb * OwnLight.x * (1.0 - guised.ShareOfShine);
    float3 shine = ToLinear(guised.Shine) * (BrightnessOfShine * shining * color.a);
#else
    float3 own = color.rgb * OwnLight.x * (1.0 - guised.ShareOfShine);
    float3 shine = guised.Shine * (shining * color.a);
#endif
    ThingLight output;
    output.OwnColor = float4(own + shine, color.a) * share;
    float3 halo = (ToLight(color).rgb * max(OwnLight.x, 1.0) * OwnLight.y) + (ToLinear(guised.Shine) * (shining * color.a * Border.z));
    output.Halo = float4(halo, color.a) * share;
    return output;

#else

    float3 light = 1.0;

    [branch]
    if (OwnLight.z > 0.5)
    {
        light = FindLightOnThing(input.WorldPosition, normal);
    }

    // The color must not be scaled by its alpha while the light changes it. The small number prevents a division by 0.
    float3 surface = ToLinear(color.rgb / max(color.a, 0.0001));

    // What does not glow by itself gets the light of the world.
    float3 lightOnShine = lerp(light, 1.0, HotColor.a);
#ifdef HAS_BRIGHT_LIGHT
    float3 seen = OwnLight.z > 0.5 ? surface * (light + OwnLight.x) : surface * max(OwnLight.x, 1.0);
    float3 shine = ToLinear(guised.Shine) * lightOnShine * lerp(1.0, BrightnessOfShine, HotColor.a);
    seen = lerp(seen, shine, guised.ShareOfShine) * color.a;
    seen = lerp(seen, HazeColor * color.a, FindHazeShare(input.WorldPosition) * OwnLight.w);
#else
    float3 seen = OwnLight.z > 0.5
        ? max(FromLinear(saturate(surface * light)) * color.a, color.rgb * OwnLight.x)
        : color.rgb;
    float3 shine = FromLinear(saturate(ToLinear(guised.Shine) * lightOnShine)) * color.a;
    seen = lerp(seen, shine, guised.ShareOfShine);
    seen = OwnLight.w > 0.5 ? AddHaze(seen, color.a, input.WorldPosition) : seen;
#endif
    return float4(seen, color.a) * share;

#endif
}
