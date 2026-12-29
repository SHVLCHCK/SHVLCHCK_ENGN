// Colors one pixel of a lit mesh without a material in a wet or white world. In a dry one without snow, it gives the same as LitMesh.frag.hlsl.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.
#define HAS_WEATHER
#define HAS_NO_MATERIAL
#define HAS_LAMPS

#include "WeatherNumbers.hlsli"

Texture2D<float4> MeshTexture : register(t0, space2);
SamplerState MeshSampler : register(s0, space2);

#include "WorldLighting.hlsli"
#include "ColorScale.hlsli"
#include "Haze.hlsli"
#include "BrightMeshCorner.hlsli"
#include "MaterialNumbers.hlsli"

// Only meshes that take the light come here, and nothing decides about a pattern.
static const float IsLit = 1.0;

#include "SoftWaves.hlsli"
#include "MirroredSurroundings.hlsli"
#include "WeatheredGround.hlsli"
#ifdef HAS_MARKS
#include "GroundMarks.hlsli"
#endif
#include "MaterialLight.hlsli"

// How much a thing of an unknown material keeps of its color when it is soaked.
static const float ColorOfWet = 0.5;

// Large even faces of a mesh without a material, such as mountains, would otherwise get glaring stripes.
static const float BrightestOnWetThings = 0.35;

// Adds what the water on a surface mirrors to the light from below it.
float3 AddWater(float3 below, float3 position, float3 normal, float wet, Weathered weathered)
{
    float3 toViewer = normalize(Viewer - position);
    float3 bent = normalize(normal - (weathered.Rings * weathered.Puddle));
    float spread = lerp(0.16, 0.004, weathered.Puddle) + (sqrt(weathered.LostRings) * weathered.Puddle);
    float film = saturate(wet * 1.4) * lerp(0.6, 1.0, weathered.Puddle);
    float2 everywhere = FindMirroredFromEverywhere(sqrt(spread), saturate(dot(bent, toViewer)));
    float share = film * dot(everywhere, float2(max(LeastMirroredByWater, MirroredByPuddle * weathered.Puddle), 1.0));
    float3 mirrored = FindMirroredByWater(position, FindMirroredWay(bent, toViewer, spread), bent, spread);
    float3 sum = lerp(below, mirrored, share);

    // The bright spots of the sun and the lamps.
    float3 along = normalize(cross(bent, abs(bent.y) < 0.9 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0)));
    float3 across = cross(bent, along);
    float facing = saturate(dot(bent, TowardLight));

    if (facing > 0.0)
    {
        float shine = FindShine(bent, along, across, spread, toViewer, TowardLight, facing);
        float straight = FindMirroredShare(LeastMirroredByWater, dot(toViewer, normalize(TowardLight + toViewer))).x;
        float brightest = lerp(BrightestOnWetThings, BrightestShine, weathered.Puddle);
        sum += DirectLight * (FindLightThatArrives(position, normal, facing) * facing * film * min(straight * shine, brightest));
    }

    for (int index = 0; index < int(LampCount); index++)
    {
        ArrivingLight lamp = FindArrivingLight(Lamps[index], position);
        float facingLamp = saturate(dot(bent, lamp.Toward));

        if (facingLamp > 0.0)
        {
            float shine = FindShine(bent, along, across, spread, toViewer, lamp.Toward, facingLamp);
            float straight = FindMirroredShare(LeastMirroredByWater, dot(toViewer, normalize(lamp.Toward + toViewer))).x;
            sum += lamp.Light * (facingLamp * film * min(straight * shine, BrightestShine));
        }
    }

    return sum;
}

float4 main(BrightMeshCorner input) : SV_Target0
{
    float4 color = MeshTexture.Sample(MeshSampler, input.TextureCoordinates) * input.Color;
    float3 position = input.WorldPosition;
    float3 normal = normalize(input.Normal);
    PixelHere = input.Position.xy;
    Weathered weathered = FindWeathered(position, normal, 0.0);
#ifdef HAS_MARKS
    MarkHere = FindMark(position, normal, normalize(Viewer - position));
    MarkHere = WeakenMark(MarkHere, lerp(1.0, weathered.Snow, Memory.IsOnlyInSnow));
    weathered = PressSnow(weathered, MarkHere);
#endif
    float wet = weathered.Wet * (1.0 - weathered.Snow);

#ifdef HAS_MARKS
    normal = normalize(normal - lerp(MarkHere.Slope, weathered.SnowSlope, weathered.Snow));
#else
    normal = normalize(normal - (weathered.SnowSlope * weathered.Snow));
#endif

    float facing = saturate(dot(normal, TowardLight));
    float arriving = FindLightThatArrives(position, normal, facing);
#ifdef HAS_MARKS
    arriving *= MarkHere.Sun;
    float3 light = (AmbientLight * MarkHere.Open) + (DirectLight * facing * arriving) + AddUpLamps(position, normal, 0.0);
#else
    float3 light = AmbientLight + (DirectLight * facing * arriving) + AddUpLamps(position, normal, 0.0);
#endif

    // The color must not be scaled by its alpha while the light changes it. The small number prevents a division by 0.
    float3 surface = ToLinear(color.rgb / max(color.a, 0.0001)) * lerp(1.0, ColorOfWet, wet) * lerp(1.0, ColorBelowPuddle, weathered.Puddle);
#ifdef HAS_MARKS
    surface = lerp(surface * (1.0 - (0.14 * MarkHere.Pressed)), FindSnowColor(weathered, MarkHere), weathered.Snow);
#else
    surface = lerp(surface, Weather.SnowColor * weathered.SnowShade, weathered.Snow);
#endif
#ifdef HAS_BRIGHT_LIGHT
    float3 sum = surface * (light + (input.OwnLight.x * (1.0 - weathered.Snow)));
#else
    float3 sum = surface * light;
#endif

    if (wet > 0.0)
    {
        sum = AddWater(sum, position, normal, wet, weathered);
    }

#ifdef HAS_BRIGHT_LIGHT
    return float4(lerp(sum, HazeColor, FindHazeShare(position) * input.OwnLight.y) * color.a, color.a);
#else
    float3 shown = FromLinear(saturate(sum)) * color.a;
    return float4(lerp(shown, AddHaze(shown, color.a, position), input.OwnLight.y), color.a);
#endif
}
