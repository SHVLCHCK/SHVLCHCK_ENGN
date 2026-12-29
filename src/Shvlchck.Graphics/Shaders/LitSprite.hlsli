// How Sprite.frag.hlsl draws a sprite that takes the light of the world: the sun with its shadows, the light from everywhere and lamps.

#include "ColorScale.hlsli"
#include "LightOnSprite.hlsli"

float4 main(SpriteCorner input) : SV_Target0
{
    float4 color = FindColor(input);
    float3 light = FindLightOnSprite(input.WorldPosition, input.NormalAndHalfWidth.xyz, input.NormalAndHalfWidth.w);

    // The color must not be scaled by its alpha while the light changes it. The small number prevents a division by 0.
    float3 surface = ToLinear(color.rgb / max(color.a, 0.0001));

#ifdef HAS_BRIGHT_LIGHT
    // Nothing is cut off at white here. The last pass does that.
    float3 brightColor = surface * (light + input.Glow.x) * color.a;
    return float4(lerp(brightColor, HazeColor * color.a, FindHazeShare(input.WorldPosition)), color.a);
#else
    // What shines by itself never gets darker than that.
    float3 litColor = max(FromLinear(saturate(surface * light)) * color.a, color.rgb * input.Glow.x);

#ifdef HAS_HAZE
    litColor = AddHaze(litColor, color.a, input.WorldPosition);
#endif

    return float4(litColor, color.a);
#endif
}
