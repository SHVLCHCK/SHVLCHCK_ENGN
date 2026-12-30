// The rings that rain makes on water and puddles. Drops hit places by chance, so no drop and its ring know of each other, and nobody sees that.

struct RainRings
{
    float2 Slope; // How steep the water is, along X and along Z.
    float Lost; // What is too small for a pixel, as the average of the squared steepness.
};

// In each cell of a layer, one drop lands in each round, somewhere else each time.
static const float RingCell = 0.32;
static const int RingLayers = 3;

// How far a ring gets in its round, as a part of its cell. A drop lands so far from the edges that its ring stays inside.
static const float RingReach = 0.36;
static const float RingSteepness = 0.42;

float3 FindRingChances(int2 cell, int hit, int layer)
{
    uint bits = (uint(cell.x) * 1597334677u) ^ (uint(cell.y) * 3812015801u) ^ (uint((hit * 7) + layer) * 2798796415u);
    bits = (bits ^ (bits >> 15)) * 2246822519u;
    bits = (bits ^ (bits >> 13)) * 3266489917u;
    bits ^= bits >> 16;
    return float3(bits & 1023u, (bits >> 10) & 1023u, (bits >> 20) & 1023u) / 1023.0;
}

RainRings FindRainRings(float2 place, float strength, float seconds, float perPixel)
{
    RainRings result;
    result.Slope = 0.0;
    result.Lost = 0.0;

    // A ring is about a twelfth of a cell wide.
    float kept = 1.0 - smoothstep(0.35, 1.3, perPixel * 12.0 / RingCell);
    float density = saturate(strength * 1.15);
    result.Lost = density * 0.012 * (1.0 - (kept * kept));

    if (kept <= 0.0)
    {
        return result;
    }

    [unroll]
    for (int layer = 0; layer < RingLayers; layer++)
    {
        float2 onCells = (place / RingCell) + (float2(0.37, 0.71) * layer);
        float2 start = floor(onCells);
        int2 cell = int2(start);
        float rounds = (seconds * 2.0) + FindRingChances(cell, 1000, layer).x;

        // The time begins again after 256 seconds, and so do the hits.
        int hit = int(floor(rounds)) & 511;
        float age = frac(rounds);
        float3 chances = FindRingChances(cell, hit, layer);

        if (chances.z > density)
        {
            continue;
        }

        float2 middle = lerp(RingReach + 0.04, 0.96 - RingReach, chances.xy);
        float2 way = onCells - start - middle;
        float distance = length(way);
        float radius = age * RingReach;
        float width = 0.035 + (0.03 * age);
        float onRing = (distance - radius) / width;
        float wave = -onRing * exp(1.0 - (onRing * onRing)) * (1.0 - age) * (1.0 - age);
        result.Slope += way / max(distance, 0.0001) * (wave * RingSteepness * kept);
    }

    return result;
}
