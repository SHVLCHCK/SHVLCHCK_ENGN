// The wind at a place, which is the same as in WindPose.cs. A test compares the two.

struct WindNow
{
    // These come from WindUniforms in WindPose.cs, in the same order.
    float2 Velocity; // On average, along X and Z, in units for each second.
    float2 CarriedGusts; // How far the gusts have travelled, counted in gusts.
    float GustsPerUnit;
    float GustStrength;
    float Flutter; // How far things have gone to and fro, in radians. Only whole multiples of it go on without a jump.
    float IsThere; // 1 for a wind, and 0 when the game gave none.
};

float FindWindChance(int2 cell, uint row)
{
    uint number = (uint(cell.x & 255) * 374761393u) + (uint(cell.y & 255) * 668265263u) + (row * 2246822519u);
    number = (number ^ (number >> 13)) * 1274126177u;
    number = (number ^ (number >> 15)) * 2246822519u;
    return float((number ^ (number >> 16)) & 0xFFFFFF) / 16777215.0;
}

float FindWindLumps(float2 place, uint row)
{
    int2 cell = int2(floor(place));
    float2 inside = place - floor(place);
    float2 share = inside * inside * (3.0 - (2.0 * inside));
    float below = lerp(FindWindChance(cell, row), FindWindChance(cell + int2(1, 0), row), share.x);
    float above = lerp(FindWindChance(cell + int2(0, 1), row), FindWindChance(cell + int2(1, 1), row), share.x);
    return lerp(below, above, share.y);
}

// Gives how strong a gust is at a place, from 0 to 1.
float FindWindGust(WindNow wind, float2 place)
{
    float2 onGusts = (place * wind.GustsPerUnit) - wind.CarriedGusts;
    float lumps = (FindWindLumps(onGusts, 1u) * 0.7) + (FindWindLumps(onGusts * 2.0, 2u) * 0.3);
    return smoothstep(0.22, 0.78, lumps);
}

// Gives how fast the wind blows at a place, in units for each second. The place has the X and Z of the world.
float FindWindSpeed(WindNow wind, float2 place)
{
    return length(wind.Velocity) * lerp(1.0, 0.1 + (1.8 * FindWindGust(wind, place)), wind.GustStrength);
}

// Gives where the wind blows to, with a length of 1. Without any wind, it is still some direction.
float2 FindWindDirection(WindNow wind)
{
    float speed = length(wind.Velocity);
    return speed > 0.00001 ? wind.Velocity / speed : float2(1.0, 0.0);
}
