// Colors one pixel of a drop, a splash, a ball of ice or a flake.
// SDL's rules for Direct3D 12: the uniform buffers of a fragment shader are in space3.

#include "ColorScale.hlsli"
#include "Haze.hlsli"
#include "FallingCorner.hlsli"

// Small drops jump out of a splash and fall back.
float FindSplash(float2 place, float age, float chance)
{
    static const int Drops = 5;
    float2 at = float2(place.x, (place.y * 0.5) + 0.5);
    float sum = 0.0;

    for (int index = 0; index < Drops; index++)
    {
        float part = ((index + 0.5) / Drops * 2.0) - 1.0;
        float own = frac((chance * 17.0) + (index * 0.618));
        float2 drop = float2(part * (0.25 + (0.6 * age)), (lerp(2.2, 3.6, own) * age) - (3.4 * age * age));
        float2 way = (at - drop) * float2(1.0, 0.8);
        sum += saturate(1.4 - (dot(way, way) * 130.0));
    }

    return saturate(sum) * (1.0 - (age * age));
}

float FindShown(int shape, float2 place, float age, float chance)
{
    float fromMiddle = length(place);

    if (shape == ShapeStreak)
    {
        return (1.0 - (place.x * place.x)) * smoothstep(1.0, 0.2, abs(place.y));
    }

    if (shape == ShapeRing)
    {
        float radius = 0.15 + (0.75 * sqrt(age));
        return smoothstep(0.2, 0.0, abs(fromMiddle - radius)) * (1.0 - age) * step(fromMiddle, 1.0) * 0.8;
    }

    if (shape == ShapeSplash)
    {
        return FindSplash(place, age, chance);
    }

    if (shape == ShapeBall)
    {
        return smoothstep(1.0, 0.75, fromMiddle);
    }

    float angle = atan2(place.y, place.x);
    float edge = shape == ShapeFlake
        ? 0.85 + (0.15 * cos(6.0 * angle))
        : 0.72 + (0.16 * sin((3.0 * angle) + (chance * 20.0))) + (0.1 * sin((7.0 * angle) + (chance * 50.0)));
    return smoothstep(edge, edge * (shape == ShapeFlake ? 0.25 : 0.7), fromMiddle);
}

float4 main(FallingCorner input) : SV_Target0
{
    int shape = int(input.Shape.x);
    float alpha = input.Light.a * FindShown(shape, input.Place, input.Shape.y, input.Shape.z);
    float3 color = input.Light.rgb;

    // The lower side of a ball of ice gets less light.
    color *= shape == ShapeBall ? 0.75 + (0.35 * input.Place.y) : 1.0;

#ifdef HAS_BRIGHT_LIGHT
    return float4(lerp(color, HazeColor, FindHazeShare(input.WorldPosition)) * alpha, alpha);
#else
    return float4(AddHaze(FromLinear(saturate(color)) * alpha, alpha, input.WorldPosition), alpha);
#endif
}
