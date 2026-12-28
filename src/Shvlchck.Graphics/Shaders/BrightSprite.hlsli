// How Sprite.frag.hlsl draws a sprite in bright light: on the linear scale, where a color can be brighter than white.
// Such a shader always has haze and glow. Without a haze, its share is 0.

#include "ColorScale.hlsli"

#ifdef FINDS_WHAT_SHINES

// Draws only what a sprite gives off by itself. BrightEffects.frag.hlsl takes it away from the world again before the light falls on it.
struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(SpriteCorner input)
{
    float4 light = ToLight(FindColor(input));
    float3 seen = light.rgb * (1.0 - FindHazeShare(input.WorldPosition));

    OwnLight output;
    output.OwnColor = float4(seen * input.Glow.x, light.a);
    output.Halo = float4(seen * max(input.Glow.x, 1.0) * input.Glow.y, light.a);
    return output;
}

#else

float4 main(SpriteCorner input) : SV_Target0
{
    float4 light = ToLight(FindColor(input));
    light.rgb = lerp(light.rgb * max(input.Glow.x, 1.0), HazeColor * light.a, FindHazeShare(input.WorldPosition));
    return light;
}

#endif
