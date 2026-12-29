// What everything in a flat view needs to be drawn smoothly, with hard edges, or in the pixels of the art.
// A style has four numbers: the size of a pixel of the art, the steps of color, 1 for hard edges, and how much time went by.

// Gives the middle of the pixel of the art at a place, or the place itself without pixel art.
float2 FindBlock(float2 place, float blockSize)
{
    return blockSize > 0.0 ? (floor((place / blockSize) + 0.0005) + 0.5) * blockSize : place;
}

float RoundToBlock(float value, float blockSize)
{
    return blockSize > 0.0 ? floor((value / blockSize) + 0.5) * blockSize : value;
}

// Mixes two colors as pixel artists do, with a pattern of four by four pixels. Gives a number from 0 to 1.
float FindMixingAt(float2 place, float blockSize)
{
    static const float Pattern[16] = { 0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0 };
    int2 block = int2(floor(place / blockSize)) & 3;
    return (Pattern[(block.y * 4) + block.x] + 0.5) / 16.0;
}

// Leaves only some steps between 0 and 1. In pixel art, neighbors take turns where one step goes over into the next.
float StepShare(float share, float2 place, float4 style)
{
    if (style.y < 1.0)
    {
        return share;
    }

    float mixing = style.x > 0.0 ? lerp(0.5, FindMixingAt(place, style.x), 0.4) : 0.5;
    return saturate(floor((share * style.y) + mixing) / style.y);
}

// Gives 1 above a limit and 0 below it, with an edge as soft as the style wants. A hard edge is still smooth inside one pixel of the picture.
float CutAt(float value, float limit, float softness, float4 style)
{
    if (style.x > 0.0)
    {
        return step(limit, value);
    }

    float wide = style.z > 0.0 ? max(fwidth(value), 0.00001) : max(softness, 0.00001);
    return smoothstep(limit - (wide * 0.5), limit + (wide * 0.5), value);
}
