// Colors one pixel of a copied mesh, a blade of grass or a flag. All of them are solid.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#ifdef HAS_WEATHER
#include "WeatherNumbers.hlsli"
#endif

Texture2D<float4> FoliageTexture : register(t0, space2);
SamplerState FoliageSampler : register(s0, space2);

#define HAS_LAMPS
#include "WorldLighting.hlsli"
#include "ColorScale.hlsli"
#include "Haze.hlsli"
#include "FoliageCorner.hlsli"

cbuffer FoliageLight : register(b2, space3)
{
    // These come from FoliageLightUniforms.cs, in the same order.
    float HasLight;
    float LightFromBehind; // How much light comes through, from 0 to 1.
    float ShowsBothSides; // 1 for cloth, whose normal belongs to the side that is seen from the front.
    float Unused;
#ifdef HAS_WEATHER
    WeatherNow Weather;
#endif
};

#ifdef HAS_WEATHER

Texture2D<float> RoofPicture : register(t2, space2);
SamplerState RoofSampler : register(s2, space2);

#include "OpenSky.hlsli"
#include "SoftWaves.hlsli"

// Leaves keep more of their color than stone when they are wet.
static const float ColorOfWetLeaves = 0.62;

float3 AddWeather(float3 surface, float3 position, float3 normal)
{
    float open = FindOpenSky(Weather, position, float3(0.0, 1.0, 0.0), 3);
    surface *= lerp(1.0, ColorOfWetLeaves, Weather.Wetness * open);
    float footprint = max(length(ddx(position)), length(ddy(position)));
    float waves = FindVisibleWaves(position * 0.8, footprint * 0.8);
    float needed = 0.32 + (saturate(1.0 - normal.y) * 1.1) + (0.35 * waves);
    float snow = smoothstep(needed - 0.18, needed + 0.18, Weather.Cover * 1.3) * saturate(Weather.Cover * 6.0) * open;
    return lerp(surface, Weather.SnowColor * (0.93 + (0.09 * waves)), snow);
}

#endif

float4 main(FoliageCorner input, bool isFront : SV_IsFrontFace) : SV_Target0
{
    float3 color = FoliageTexture.Sample(FoliageSampler, input.TextureCoordinates).rgb * input.Color;
    float3 surface = ToLinear(color);
    float3 light = 1.0;
#ifdef HAS_WEATHER
    surface = AddWeather(surface, input.WorldPosition, normalize(input.Normal));
#endif

    if (HasLight > 0.0)
    {
        float3 normal = normalize(input.Normal);
        normal = ShowsBothSides > 0.0 && !isFront ? -normal : normal;
        float facing = dot(normal, TowardLight);

        // Light that comes through begins on the other side, so the shadow is looked up there.
        float arriving = FindLightThatArrives(input.WorldPosition, facing < 0.0 ? -normal : normal, abs(facing));
        light = AmbientLight + (DirectLight * (arriving * (saturate(facing) + (LightFromBehind * saturate(-facing)))));
        light += AddUpLamps(input.WorldPosition, normal, LightFromBehind * 0.5);
    }

#ifdef HAS_BRIGHT_LIGHT
    return float4(lerp(surface * light, HazeColor, FindHazeShare(input.WorldPosition)), 1.0);
#else
    return float4(AddHaze(FromLinear(saturate(surface * light)), 1.0, input.WorldPosition), 1.0);
#endif
}
