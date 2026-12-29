// Colors one pixel of a sky that has a sun, a moon, stars, clouds, northern lights, shooting stars or a rainbow. What the sky does not have is
// not worked out. All of it is worked out on the linear scale.
// SDL's rules for Direct3D 12: the uniform buffers of a fragment shader are in space3.

#include "ColorScale.hlsli"
#include "PictureNoise.hlsli"

cbuffer PaintedSky : register(b0, space3)
{
    // These come from SkyUniforms.cs, in the same order.
    float4 TopColor;
    float4 HorizonColor;
    float4 GroundColor;
    float HalvingsPerDegree; // How often each degree away from the horizon halves what is left of its color.
    float3 Unused;

    // These come from PaintedSkyUniforms.cs, in the same order. Every color is on the linear scale, and every angle in radians.
    float3 TowardSun;
    float SunRadius;
    float3 SunLight; // The light of the disk, and 0 without one.
    float SunGlow;
    float3 SunColor;
    float RainbowStrength;
    float3 TowardMoon;
    float MoonRadius;
    float3 MoonLight;
    float MoonTurn; // How far the light has gone around the moon. Half of a full turn is a full moon.
    float4 StarsRotation; // From the world to the stars.
    float StarBrightness;
    float StarAmount;
    float Twinkle;
    float MilkyWay;
    float TwinkleTurns; // How often the slowest star has twinkled, from 0 to 1.
    float CloudCover;
    float CloudSoftness;
    float CloudThickness;
    float3 CloudColor;
    float CloudsPerUnit;
    float3 CloudShade;
    float CloudGlow; // How much light comes through the clouds around the sun or the moon.
    float2 CloudOffset;
    float2 CloudDetailOffset;
    float3 TowardCloudLight;
    float ShootingStarCount;
    float3 LowCurtainColor;
    float CurtainSeconds;
    float3 HighCurtainColor;
    float CurtainStrength;
    float2 TowardCurtains; // The direction along X and Z in which most of the northern lights are.
    float2 UnusedByCurtains;
    float4 ShootingStarHeads[4]; // A direction and a brightness.
    float4 ShootingStarTails[4]; // A direction and nothing.
    float3 TowardFlash;
    float FlashNarrowness;
    float3 FlashLight; // 0 without lightning in the clouds.
    float UnusedByFlash;
};

static const float Turn = 6.2831853;

float FindAngle(float3 first, float3 second)
{
    return 2.0 * asin(min(length(first - second) * 0.5, 1.0));
}

// Gives how much of a pixel is inside of an edge.
float FindInside(float wayToEdge, float pixel)
{
    return saturate((wayToEdge / pixel) + 0.5);
}

#include "SkyLights.hlsli"
#include "SkyClouds.hlsli"

float3 FindPlainSky(float3 direction)
{
    float height = degrees(asin(clamp(direction.y, -1.0, 1.0)));
    float horizonShare = exp2(-abs(height) * HalvingsPerDegree);
    return ToLinear(lerp((height >= 0.0 ? TopColor : GroundColor).rgb, HorizonColor.rgb, horizonShare));
}

float4 main(float3 way : TEXCOORD0, float4 pixelPlace : SV_Position) : SV_Target0
{
#ifdef IS_MAP_OF_SKY
    // The whole upper half of the sky is in a circle. Its middle is straight up, and its edge is the horizon.
    float3 direction = normalize(float3(2.0 * way.x, max(1.0 - dot(way.xz, way.xz), 0.0), 2.0 * way.z));
#else
    float3 direction = normalize(way);
#endif

    // How wide a pixel is. A flat camera looks the same way everywhere.
    float pixel = max(length(fwidth(direction)) * 0.7, 0.00002);
    float3 color = FindPlainSky(direction);
    float aboveHorizon = FindInside(direction.y, pixel);
    float moonDisk = MoonRadius > 0.0 ? FindInside(MoonRadius - FindAngle(direction, TowardMoon), pixel) * aboveHorizon : 0.0;

    if (aboveHorizon > 0.0)
    {
        // The dark part of the moon hides the stars behind it.
        float3 behindMoon = 0.0;

        if (StarBrightness > 0.0)
        {
            behindMoon += FindStars(direction, pixel);
        }

        if (ShootingStarCount > 0.0)
        {
            behindMoon += FindShootingStars(direction, pixel);
        }

        color += behindMoon * aboveHorizon * (1.0 - moonDisk);

        if (CurtainStrength > 0.0)
        {
            color += FindNorthernLights(direction);
        }
    }

    if (MoonRadius > 0.0)
    {
        color += FindMoon(direction, moonDisk, aboveHorizon);
    }

    color += FindSunGlow(direction);
    float3 disk = SunLight * FindInside(SunRadius - FindAngle(direction, TowardSun), pixel) * aboveHorizon;

    if (CloudCover > 0.0 && direction.y > 0.0)
    {
        float4 clouds = FindClouds(direction, pixel);

        // The disk is so bright that it would shine through every cloud, so what covers it counts twice.
        disk *= (1.0 - clouds.a) * (1.0 - clouds.a);
        color = lerp(color, clouds.rgb, clouds.a);
    }

    color += disk;

    if (RainbowStrength > 0.0)
    {
        color = AddRainbow(color, direction);
    }

#ifdef HAS_BRIGHT_LIGHT
    return float4(color, 1.0);
#else
    // Always the same grain, smaller than one step of a color, so that a dark sky has no bands.
    float grain = (FindChanceAt(int3(pixelPlace.xy, 5)) - 0.5) / 255.0;
    return float4(saturate(FromLinear(saturate(color)) + grain), 1.0);
#endif
}
