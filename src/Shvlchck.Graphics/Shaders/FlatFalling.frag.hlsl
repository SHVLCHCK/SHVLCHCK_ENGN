// Colors one pixel of a drop, a flake or a splash in a flat view: soft, with a dark rim as in a cartoon, or in whole pixels of the art.
// SDL's rules for Direct3D 12: the uniform buffers of a fragment shader are in space3.

#include "ColorScale.hlsli"
#include "FlatStyle.hlsli"
#include "FlatFallingCorner.hlsli"

cbuffer Drops : register(b2, space3)
{
    // These come from FlatDropUniforms in FlatUniforms.cs, in the same order.
    float4 Style;
    float4 Depth;
};

// Small drops jump out of where a drop landed, and fall back. Gives how near the closest one is, in units of the world.
float FindSplash(float2 way, float size, float age, float chance)
{
    int count = Style.x > 0.0 ? 2 : 5;
    float nearest = 1000.0;

    for (int index = 0; index < count; index++)
    {
        float part = ((index + 0.5) / count * 2.0) - 1.0;
        float own = frac((chance * 17.0) + (index * 0.618));
        float2 drop = float2(part * (0.2 + (0.8 * age)), (lerp(1.4, 2.8, own) * age) - (2.8 * age * age)) * size;
        float2 at = way - (Style.x > 0.0 ? FindBlock(drop, Style.x) : drop);
        nearest = min(nearest, max(abs(at.x), abs(at.y)) * (Style.x > 0.0 ? 1.0 : 0.0) + (length(at) * (Style.x > 0.0 ? 0.0 : 1.0)));
    }

    return nearest;
}

float FindShownInPixels(FlatFallingCorner input, int shape)
{
    float block = Style.x;
    float2 way = FindBlock(input.Place, block) - FindBlock(input.Drop.xy, block);
    float2 direction = input.Way.xy;

    if (shape == ShapeStreak)
    {
        // One pixel wide in each row, whatever way it goes.
        float slant = direction.x / (abs(direction.y) > 0.05 ? direction.y : 0.05);
        float aside = way.x - RoundToBlock(way.y * slant, block);
        float reach = max(input.Drop.w * abs(direction.y), block);
        float wide = input.Drop.z > block * 0.6 ? block * 1.1 : block * 0.5;
        return step(aside, wide) * step(-block * 0.5, aside) * step(abs(way.y), reach);
    }

    if (shape == ShapeSplash)
    {
        return step(FindSplash(way, input.Drop.z, input.Way.w, input.Own.x), block * 0.5) * step(-block * 0.1, way.y);
    }

    // A small flake is one pixel, and a larger one is round as far as its pixels allow. A fast one is a short line.
    float reachAlong = max(input.Drop.w - input.Drop.z, 0.0);
    float2 fromLine = way - (direction * clamp(dot(way, direction), -reachAlong, reachAlong));
    return step(length(fromLine), max(input.Drop.z, block * 0.55));
}

float FindShown(FlatFallingCorner input, int shape, out float rim)
{
    float2 way = input.Place - input.Drop.xy;
    float2 along = input.Way.xy;
    float2 part = float2(dot(way, float2(along.y, -along.x)), dot(way, along)) / input.Drop.zw;
    float pixel = Depth.y / max(input.Drop.z, 0.00001);
    bool isDrawn = Style.z > 0.0;
    rim = 0.0;

    if (shape == ShapeStreak)
    {
        // A drawn drop is round below and pointed above. A usual one is only a streak of light.
        float narrow = isDrawn ? sqrt(saturate((1.0 + part.y) * 0.5)) * sqrt(saturate((1.0 - part.y) * 6.0)) : 1.0;
        float ends = isDrawn ? step(abs(part.y), 1.0) : smoothstep(-1.0, 0.6, part.y) * smoothstep(1.0, 0.8, part.y);
        float side = abs(part.x);
        return ends * (isDrawn ? 1.0 - smoothstep(narrow - pixel, narrow, side) : saturate(1.0 - (side * side)));
    }

    if (shape == ShapeSplash)
    {
        float near = FindSplash(way, input.Drop.z, input.Way.w, input.Own.x);
        float size = isDrawn ? 0.045 : 0.022;
        return (1.0 - smoothstep(size - (isDrawn ? Depth.y : size), size, near)) * (1.0 - (input.Way.w * input.Way.w));
    }

    float radius = length(part);

    if (isDrawn)
    {
        // Flakes have only a hint of an outline. With a dark one, they would look like bubbles.
        rim = smoothstep(0.72 - pixel, 0.72, radius) * (shape == ShapeFlake ? 0.4 : 1.0);
        return 1.0 - smoothstep(1.0 - pixel, 1.0, radius);
    }

    float soft = shape == ShapeBall ? max(input.Own.y, pixel) : max(input.Own.y * 1.1, pixel);
    return 1.0 - smoothstep(1.0 - soft, 1.0, radius);
}

float4 main(FlatFallingCorner input) : SV_Target0
{
    int shape = int(input.Way.z);
    float rim = 0.0;
    float shown = Style.x > 0.0 ? FindShownInPixels(input, shape) : FindShown(input, shape, rim) * input.Own.z;
    float alpha = input.Color.a * shown;
    float3 color = lerp(input.Color.rgb, input.Color.rgb * float3(0.45, 0.58, 0.75), rim);
#ifdef HAS_BRIGHT_LIGHT
    return float4(ToLinear(color) * alpha, alpha);
#else
    return float4(color * alpha, alpha);
#endif
}
