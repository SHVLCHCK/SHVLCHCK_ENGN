// Numbers by chance for what covers the whole picture. The same place always gives the same number.

float FindChanceAt(int3 place)
{
    uint number = (uint(place.x) * 374761393u) + (uint(place.y) * 668265263u) + (uint(place.z) * 2246822519u);
    number = (number ^ (number >> 13)) * 1274126177u;
    number = (number ^ (number >> 15)) * 2246822519u;
    return float((number ^ (number >> 16)) & 0xFFFFFF) / 16777215.0;
}

float3 FindThreeChancesAt(int3 place)
{
    return float3(FindChanceAt(place), FindChanceAt(place + int3(101, 7, 13)), FindChanceAt(place + int3(31, 211, 57)));
}

// Gives soft lumps from 0 to 1, about one in each unit.
float FindSoftLumps(float2 place, int chance)
{
    int2 cell = int2(floor(place));
    float2 inside = place - float2(cell);
    float2 share = inside * inside * (3.0 - (2.0 * inside));
    float below = lerp(FindChanceAt(int3(cell, chance)), FindChanceAt(int3(cell + int2(1, 0), chance)), share.x);
    float above = lerp(FindChanceAt(int3(cell + int2(0, 1), chance)), FindChanceAt(int3(cell + int2(1, 1), chance)), share.x);
    return lerp(below, above, share.y);
}

// Gives large lumps with smaller ones on them, from 0 to 1.
float FindRoughLumps(float2 place, int chance)
{
    float sum = FindSoftLumps(place, chance) * 0.5;
    sum += FindSoftLumps((place * 2.1) + 5.3, chance + 1) * 0.28;
    sum += FindSoftLumps((place * 4.3) + 1.7, chance + 2) * 0.15;
    sum += FindSoftLumps((place * 8.9) + 9.1, chance + 3) * 0.07;
    return sum;
}

float FindBrightness(float3 color)
{
    return dot(color, float3(0.299, 0.587, 0.114));
}
