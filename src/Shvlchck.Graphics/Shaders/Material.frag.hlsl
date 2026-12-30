// Colors one pixel of a mesh that has a material. All of it is worked out on the linear scale.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#ifdef HAS_WEATHER
#include "WeatherNumbers.hlsli"
#endif

Texture2D<float4> MeshTexture : register(t0, space2);
SamplerState MeshSampler : register(s0, space2);

#define HAS_LAMPS
#include "WorldLighting.hlsli"
#include "ColorScale.hlsli"
#include "Haze.hlsli"
#include "BrightMeshCorner.hlsli"
#include "MaterialNumbers.hlsli"
#include "MaterialPatterns.hlsli"
#include "MirroredSurroundings.hlsli"
#ifdef HAS_WEATHER
#include "WeatheredGround.hlsli"
#endif
#ifdef HAS_MARKS
#include "GroundMarks.hlsli"
#endif
#include "MaterialLight.hlsli"
#include "MaterialSurface.hlsli"
#ifdef HAS_WEATHER
#include "SnowOnSurface.hlsli"
#endif

float4 main(BrightMeshCorner input) : SV_Target0
{
    float4 texel = MeshTexture.Sample(MeshSampler, input.TextureCoordinates) * input.Color;

    // The color must not be scaled by its alpha while the light changes it. The small number prevents a division by 0.
    float3 textureColor = ToLinear(texel.rgb / max(texel.a, 0.0001));
    float3 normal = normalize(input.Normal);
    Covering covering = FindCovering(input.WorldPosition, normal);
#ifdef HAS_MARKS
    MarkHere = FindMark(input.WorldPosition, normal, FindWayToViewer(input.WorldPosition));
#endif
#ifdef HAS_WEATHER
    PixelHere = input.Position.xy;
    Weathered weathered = FindWeathered(input.WorldPosition, normal, covering.Average.Low);
#ifdef HAS_MARKS
    MarkHere = WeakenMark(MarkHere, lerp(1.0, weathered.Snow, Memory.IsOnlyInSnow));
    weathered = PressSnow(weathered, MarkHere);
#endif
    WetnessHere = max(Wetness, weathered.Wet);
    PuddleHere = weathered.Puddle;
    RingsHere = weathered.Rings;
    LostRingsHere = weathered.LostRings;
#endif
    Surface surface = CreateSurface(covering, textureColor, input.WorldPosition, normal);
#ifdef HAS_WEATHER
    CoverWithSnow(surface, weathered, normal);
#endif
    float3 color = FindLightOfSurface(surface, input.WorldPosition) + FindPatternGlow(covering.Average);
#ifdef HAS_WEATHER
    color -= FindPatternGlow(covering.Average) * weathered.Snow;
#endif

#ifdef HAS_BRIGHT_LIGHT
    // Nothing is cut off at white here. The last pass does that.
    color = (color + ((surface.Dull + (surface.Mirrored * Metalness)) * input.OwnLight.x)) * texel.a;
    return float4(lerp(color, HazeColor * texel.a, FindHazeShare(input.WorldPosition) * input.OwnLight.y), texel.a);
#else
    float3 shown = FromLinear(saturate(color)) * texel.a;
    return float4(lerp(shown, AddHaze(shown, texel.a, input.WorldPosition), input.OwnLight.y), texel.a);
#endif
}
