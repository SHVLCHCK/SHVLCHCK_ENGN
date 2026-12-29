// Soft waves without a direction, for the patterns of materials and for snow and puddles. The same place always has the same ones.

uint FindBits(int3 cell)
{
    uint bits = (uint(cell.x) * 1597334677u) ^ (uint(cell.y) * 3812015801u) ^ (uint(cell.z) * 2798796415u);
    bits = (bits ^ (bits >> 15)) * 2246822519u;
    bits = (bits ^ (bits >> 13)) * 3266489917u;
    return bits ^ (bits >> 16);
}

// Gives three numbers by chance from 0 to 1. The same cell always gives the same ones.
float3 FindChances(int3 cell)
{
    uint bits = FindBits(cell);
    return float3(bits & 1023u, (bits >> 10) & 1023u, (bits >> 20) & 1023u) / 1023.0;
}

// Gives soft waves without a direction, about one in each unit, from about -0.7 to 0.7 and 0 on average.
float FindWaves(float3 place)
{
    float3 start = floor(place);
    int3 cell = int3(start);
    float3 inside = place - start;
    float3 share = inside * inside * inside * ((inside * ((inside * 6.0) - 15.0)) + 10.0);
    float sum = 0.0;

    [unroll]
    for (int corner = 0; corner < 8; corner++)
    {
        int3 step = int3(corner & 1, (corner >> 1) & 1, corner >> 2);
        float3 slope = (FindChances(cell + step) * 2.0) - 1.0;
        float3 weight = lerp(1.0 - share, share, float3(step));
        sum += weight.x * weight.y * weight.z * dot(slope, inside - float3(step));
    }

    return sum;
}

// Gives how much is left of details that come about once in a length of 1, when a pixel covers so much of them.
float FindKept(float footprint)
{
    return 1.0 - smoothstep(0.3, 0.8, footprint);
}

// Gives waves that go away when they get too small for a pixel.
float FindVisibleWaves(float3 place, float footprint)
{
    float kept = FindKept(footprint);
    return kept > 0.0 ? FindWaves(place) * kept : 0.0;
}
