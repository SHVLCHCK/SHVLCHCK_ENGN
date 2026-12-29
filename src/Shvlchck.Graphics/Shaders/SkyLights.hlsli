// What shines in a painted sky: the glow of the sun, the moon, the stars, shooting stars, northern lights and the rainbow.
// PaintedSky.frag.hlsl includes this and says what each number means.

float3 FindSunGlow(float3 direction)
{
    if (SunGlow <= 0.0)
    {
        return 0.0;
    }

    float angle = FindAngle(direction, TowardSun);

    // A narrow bright glow, a wide soft one, and one that a low sun spreads along the horizon.
    float narrow = 0.55 * exp(-angle * 9.0);
    float wide = 0.16 * exp(-angle * 2.2);
    float low = saturate(1.0 - (abs(TowardSun.y) * 3.0));
    float along = 0.35 * low * exp(-abs(direction.y) * 7.0) * exp(-angle * 1.3);

    // Below the horizon there is ground, which has less of it.
    float ground = direction.y < 0.0 ? exp(direction.y * 12.0) : 1.0;
    return SunColor * (SunGlow * (narrow + wide + along) * ground);
}

float3 FindMoon(float3 direction, float disk, float aboveHorizon)
{
    float angle = FindAngle(direction, TowardMoon);
    float full = 0.5 - (0.5 * cos(MoonTurn));
    float3 light = MoonLight * float3(0.78, 0.9, 1.05) * (full * aboveHorizon * ((0.09 * exp(-max(angle - MoonRadius, 0.0) * 16.0)) + (0.014 * exp(-angle * 3.0))));

    if (disk <= 0.0)
    {
        return light;
    }

    // The place on the disk, from -1 to 1 to the right and up, and how far that place of the ball is toward the viewer.
    float3 right = normalize(cross(TowardMoon, abs(TowardMoon.y) < 0.99 ? float3(0.0, 1.0, 0.0) : float3(0.0, 0.0, 1.0)));
    float3 up = cross(right, TowardMoon);
    float2 place = float2(dot(direction, right), dot(direction, up)) / sin(MoonRadius);
    float near = sqrt(saturate(1.0 - dot(place, place)));

    // The light goes around the moon once from one new moon to the next.
    float facing = (place.x * sin(MoonTurn)) - (near * cos(MoonTurn));
    float lit = smoothstep(-0.02, 0.22, facing);
    float seas = smoothstep(0.42, 0.62, FindRoughLumps((place * 1.5) + 11.4, 21));
    float craters = FindSoftLumps((place * 9.0) + 3.0, 25);
    float surface = lerp(1.0, 0.62, seas) * lerp(0.9, 1.05, craters);

    // The dark part has the light around the moon too, and a little more, because the earth shines on it.
    return light + (MoonLight * (disk * ((lit * surface) + 0.006)));
}

// Turns a direction by a rotation of unit length.
float3 Rotate(float3 direction, float4 rotation)
{
    float3 aside = 2.0 * cross(rotation.xyz, direction);
    return direction + (rotation.w * aside) + cross(rotation.xyz, aside);
}

// Gives the light of the stars of one size. Each cell on the six sides of a cube around the viewer has at most one.
float3 FindStarsOfSize(float3 direction, float pixel, float cells, float amount, float radius, int chance)
{
    float3 size = abs(direction);
    int side = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
    float3 turned = side == 0 ? direction.yzx : side == 1 ? direction.zxy : direction;
    side = (side * 2) + (turned.z < 0.0 ? 1 : 0);
    float2 place = ((turned.xy / abs(turned.z)) * 0.5 + 0.5) * cells;
    int3 cell = int3(int2(floor(place)), (side * 7) + chance);

    if (FindChanceAt(cell) >= amount)
    {
        return 0.0;
    }

    float3 chances = FindThreeChancesAt(cell + int3(0, 0, 100));
    float2 star = float2(cell.xy) + 0.25 + (chances.xy * 0.5);

    // From cells to radians, which is a little less toward the corners of a side.
    float angle = length(place - star) * 2.0 / cells * abs(turned.z);

    // A star that is smaller than a pixel would come and go. It is drawn larger and darker instead.
    float drawnRadius = max(radius, pixel * 0.8);
    float share = radius / drawnRadius;
    float light = exp(-(angle * angle) / (drawnRadius * drawnRadius)) * max(share * share, 0.12);

    // Each star has its own speed, always a whole number of turns until the time starts again.
    float turns = frac((TwinkleTurns * floor(180.0 + (chances.z * 900.0))) + chances.x);
    float twinkling = 1.0 - (Twinkle * (0.5 + (0.5 * sin(turns * Turn))) * 0.75);
    float brightness = lerp(0.18, 1.0, chances.z * chances.z * chances.z);
    float3 tone = lerp(float3(1.0, 0.82, 0.66), float3(0.72, 0.84, 1.0), chances.y);
    return tone * (light * brightness * twinkling);
}

float3 FindStars(float3 direction, float pixel)
{
    float3 turned = Rotate(direction, StarsRotation);
    float band = dot(turned, normalize(float3(0.45, 0.55, 0.7)));
    float milky = MilkyWay * exp(-band * band * 22.0);
    float3 light = 0.0;

    light += FindStarsOfSize(turned, pixel, 11.0, StarAmount * 0.5, 0.0021, 1) * 2.6;
    light += FindStarsOfSize(turned, pixel, 34.0, StarAmount * 0.55, 0.0013, 2) * 1.1;
    light += FindStarsOfSize(turned, pixel, 80.0, saturate((StarAmount * 0.5) + (milky * 0.35)), 0.0009, 3) * 0.6;

    if (milky > 0.001)
    {
        // Clouds of stars with dark dust between them.
        float2 place = float2(dot(turned, float3(0.84, -0.54, -0.12)) + (band * 0.6), dot(turned, float3(-0.31, -0.64, 0.7)) - (band * 0.8));
        float lumps = FindRoughLumps((place * 3.1) + 40.0, 31);
        float dust = smoothstep(0.42, 0.66, FindRoughLumps((place * 5.2) + 80.0, 37)) * exp(-band * band * 90.0);
        light += float3(0.62, 0.7, 1.0) * (milky * 0.075 * (0.25 + (1.5 * lumps * lumps)) * (1.0 - (0.75 * dust)));
    }

    // The air near the horizon takes most of their light.
    return light * (StarBrightness * smoothstep(0.0, 0.22, direction.y));
}

float3 FindShootingStars(float3 direction, float pixel)
{
    float3 light = 0.0;

    for (int index = 0; index < int(ShootingStarCount); index++)
    {
        float3 head = ShootingStarHeads[index].xyz;
        float3 tail = ShootingStarTails[index].xyz;
        float3 way = head - tail;
        float along = saturate(dot(direction - tail, way) / max(dot(way, way), 0.000001));
        float aside = length(direction - (tail + (way * along)));
        float radius = max(lerp(0.0004, 0.0016, along), pixel * 0.8);
        float glow = exp(-(aside * aside) / (radius * radius)) + (0.06 * exp(-aside * 90.0) * along);
        light += float3(0.85, 0.93, 1.0) * (ShootingStarHeads[index].w * along * along * glow);
    }

    return light * smoothstep(0.0, 0.15, direction.y);
}

// Gives where a curtain hangs, for each place along it. It waves slowly.
float FindCurtain(float along, float seconds, float chance)
{
    return (0.55 * sin((along * 0.8) + (seconds * 0.05) + chance)) + (0.25 * sin((along * 1.9) - (seconds * 0.083) + (chance * 2.3)))
        + (0.10 * sin((along * 4.7) + (seconds * 0.13) + (chance * 4.1)));
}

float3 FindNorthernLights(float3 direction)
{
    if (direction.y < 0.01)
    {
        return 0.0;
    }

    // Where the way of the view goes through a level that is one unit above the viewer.
    float2 perHeight = direction.xz / direction.y;
    float2 first = float2(dot(perHeight, float2(-TowardCurtains.y, TowardCurtains.x)), dot(perHeight, TowardCurtains));
    static const int Levels = 32;
    float3 light = 0.0;

    for (int level = 0; level < Levels; level++)
    {
        // More of the levels are low, where the light is brightest and one would see single ones.
        float share = (level + 0.5) / Levels;
        float up = share * sqrt(share);
        float2 place = first * (1.0 + (up * 1.3));
        float sum = 0.0;

        for (int curtain = 0; curtain < 3; curtain++)
        {
            float chance = curtain * 1.7;
            float aside = place.y - (1.5 + (curtain * 1.35)) - FindCurtain(place.x, CurtainSeconds, chance);

            // The curtain ends softly at its sides. Most places are far from it, and need nothing else.
            float width = 0.07 + (0.03 * curtain);

            if (abs(aside) > width * 2.6)
            {
                continue;
            }

            float rays = FindSoftLumps(float2((place.x * 5.0) + (chance * 9.0), CurtainSeconds * 0.22), 41 + curtain);
            float patches = FindSoftLumps(float2((place.x * 0.55) - (CurtainSeconds * 0.03), chance + (CurtainSeconds * 0.02)), 51);
            sum += exp(-(aside * aside) / (width * width)) * lerp(0.35, 1.3, rays) * smoothstep(0.2, 0.75, patches);
        }

        float fade = exp(-up * 3.4) * smoothstep(0.0, 0.07, up);
        light += lerp(LowCurtainColor, HighCurtainColor, smoothstep(0.1, 0.75, up)) * (sum * fade * 1.5 * sqrt(share));
    }

    return light * (CurtainStrength * 3.2 / Levels * smoothstep(0.02, 0.2, direction.y));
}

// Gives the color at a part of a rainbow, from 0 for its violet side to 1 for its red one.
float3 FindRainbowColor(float share)
{
    float3 color = saturate(1.0 - abs((share - float3(0.8, 0.5, 0.24)) * float3(3.0, 3.6, 3.8)));
    color.r += saturate(1.0 - abs((share - 0.06) * 9.0)) * 0.35;
    return color * color * (3.0 - (2.0 * color));
}

float3 AddRainbow(float3 color, float3 direction)
{
    // A bow is a circle around the point opposite the sun.
    float fromMiddle = degrees(FindAngle(direction, -TowardSun));
    float3 bow = FindRainbowColor((fromMiddle - 39.6) / 3.0);
    float3 second = FindRainbowColor((54.2 - fromMiddle) / 4.4) * 0.28;
    float inside = 0.10 * smoothstep(41.0, 38.0, fromMiddle);
    float between = 0.07 * smoothstep(42.0, 43.5, fromMiddle) * smoothstep(51.0, 49.0, fromMiddle);
    float strength = RainbowStrength * smoothstep(-0.02, 0.05, direction.y);
    return (color * (1.0 - (between * strength))) + (SunColor * ((bow + second) * 0.32 + inside) * strength);
}
