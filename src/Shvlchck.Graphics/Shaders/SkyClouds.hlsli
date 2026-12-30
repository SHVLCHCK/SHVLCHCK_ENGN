// The clouds of a painted sky. PaintedSky.frag.hlsl includes this and says what each number means.

static const int CloudParts = 6;

// Gives how much cloud is above a place, from 0 to 1. Parts that are smaller than a pixel only count with their average.
float FindCloud(float2 place, float inPixel, int parts)
{
    float sum = 0.0;
    float left = 1.0;
    float strength = 0.5;
    float2 offset = 0.0;

    // Large lumps push the smaller ones aside, which takes away the squares that this noise has.
    place += (float2(FindSoftLumps((place * 0.7) + 3.1, 61), FindSoftLumps((place * 0.7) + 17.7, 62)) - 0.5) * 0.9;

    for (int part = 0; part < parts; part++)
    {
        float lumps = FindSoftLumps(place + offset, 63 + part);

        // Heaps are round above and have narrow gaps. Veils are soft everywhere.
        float heaps = part == 0 ? lumps : 1.0 - abs((2.0 * lumps) - 1.0);
        float kept = 1.0 - smoothstep(0.35, 1.0, inPixel);
        sum += strength * lerp(0.5, lerp(heaps, lumps, CloudSoftness), kept);
        left -= strength;
        strength *= 0.5;
        inPixel *= 2.03;
        offset += CloudDetailOffset;
        place = float2((place.x * 1.62) + (place.y * 1.22), (place.y * 1.62) - (place.x * 1.22)) + 5.7;
    }

    return sum + (left * 0.5);
}

// Gives the color of the clouds and how much of the sky they hide.
float4 FindClouds(float3 direction, float pixel)
{
    // The clouds are on a level that bends down to the horizon.
    float flat = direction.y + 0.14;
    float2 onLevel = direction.xz / flat;
    float2 stretch = float2(1.0, lerp(1.0, 0.42, CloudSoftness));
    float2 place = (onLevel * CloudsPerUnit * stretch) + CloudOffset;
    float inPixel = pixel * CloudsPerUnit / (flat * flat);

    float cloud = FindCloud(place, inPixel, CloudParts);
    float edge = lerp(0.82, 0.16, CloudCover);
    float soft = lerp(0.07, 0.36, CloudSoftness);
    float dense = smoothstep(edge, edge + soft, cloud);
    float deep = saturate((cloud - edge) / 0.34);
    float alpha = dense * lerp(lerp(0.55, 0.35, CloudSoftness), 1.0, saturate((CloudThickness * 1.3) + (deep * 0.4)));

    // A place has light when there is less cloud between it and the light. Five large parts are enough to see that.
    float2 towardLight = (TowardCloudLight.xz / (max(TowardCloudLight.y, 0.0) + 0.14)) - onLevel;
    float2 step = towardLight / max(length(towardLight), 0.4) * stretch * 0.16;
    float inWay = FindCloud(place + step, inPixel, CloudParts - 1);
    float lit = saturate(0.62 + ((cloud - inWay) * 3.4) - (deep * CloudThickness * 0.55));

    float angle = FindAngle(direction, TowardCloudLight);
    float through = exp(-angle * 3.5) * (1.0 - (deep * CloudThickness * 0.8));
    float3 color = lerp(CloudShade, CloudColor, lit) + (SunColor * (CloudGlow * through));

    // Lightning is inside of the clouds, so their thin parts let more of it through.
    if (FlashLight.b > 0.0)
    {
        float inside = exp(-FindAngle(direction, TowardFlash) * FlashNarrowness);
        color += FlashLight * (inside * lerp(1.0, 0.3, saturate((deep * CloudThickness) + ((cloud - inWay) * 1.5))));
    }

    // Far away, there is much air in front of them.
    float near = smoothstep(0.0, 0.26, direction.y);
    color = lerp(ToLinear(HorizonColor.rgb), color, lerp(0.35, 1.0, near));
    return float4(color, alpha * smoothstep(0.0, 0.09, direction.y));
}
