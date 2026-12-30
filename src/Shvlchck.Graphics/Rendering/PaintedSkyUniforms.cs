// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Everything on a painted sky for PaintedSky.frag.hlsl. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PaintedSkyUniforms
{
    /// <summary>The shader has room for this many shooting stars at once.</summary>
    public const int MostShootingStars = 4;

    /// <summary>After this many seconds the stars have all twinkled a whole number of times, so the time can start again.</summary>
    private const float TwinkleRound = 1000f;

    /// <summary>How far clouds move in a second on their level, which is one unit above the viewer.</summary>
    private const float CloudSpeed = 0.012f;

    /// <summary>A wind of this speed carries clouds as fast as they are without one.</summary>
    private const float LightWind = 4f;

    private const float RadiansPerDegree = MathF.PI / 180f;

    public SkyUniforms Colors;
    public Vector3 TowardSun;
    public float SunRadius;
    public Vector3 SunLight;
    public float SunGlow;
    public Vector3 SunColor;
    public float RainbowStrength;
    public Vector3 TowardMoon;
    public float MoonRadius;
    public Vector3 MoonLight;
    public float MoonTurn;
    public Quaternion StarsRotation;
    public float StarBrightness;
    public float StarAmount;
    public float Twinkle;
    public float MilkyWay;
    public float TwinkleTurns;
    public float CloudCover;
    public float CloudSoftness;
    public float CloudThickness;
    public Vector3 CloudColor;
    public float CloudsPerUnit;
    public Vector3 CloudShade;
    public float CloudGlow;
    public Vector2 CloudOffset;
    public Vector2 CloudDetailOffset;
    public Vector3 TowardCloudLight;
    public float ShootingStarCount;
    public Vector3 LowCurtainColor;
    public float CurtainSeconds;
    public Vector3 HighCurtainColor;
    public float CurtainStrength;
    public Vector2 TowardCurtains;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public Vector2 Unused;
    public FourVectors ShootingStarHeads;
    public FourVectors ShootingStarTails;
    public Vector3 TowardFlash;

    /// <summary>How fast the light of a flash gets weaker, for each radian.</summary>
    public float FlashNarrowness;
    public Vector3 FlashLight;
    public float UnusedByFlash;

    /// <summary>Gives everything that a sky has besides its colors, or null when it has nothing else.</summary>
    /// <param name="sky">The sky.</param>
    /// <param name="blend">How far the picture is between the last two steps, for clouds in a wind.</param>
    public static PaintedSkyUniforms? From(Sky sky, float blend)
    {
        bool isPainted = sky.Sun is not null || sky.Moon is not null || sky.Stars is not null || sky.Clouds is not null
            || sky.NorthernLights is not null || sky.ShootingStars is not null;

        if (!isPainted)
        {
            return null;
        }

        PaintedSkyUniforms uniforms = new() { TowardSun = Vector3.UnitY, TowardMoon = Vector3.UnitY, StarsRotation = Quaternion.Identity };
        uniforms.AddSun(sky.Sun, sky.Rainbow);
        uniforms.AddMoon(sky.Moon);
        uniforms.AddStars(sky.Stars, sky.Seconds);
        uniforms.AddClouds(sky.Clouds, sky.Seconds, blend, sky.Sun, sky.Moon);
        uniforms.AddNorthernLights(sky.NorthernLights, sky.Seconds);
        uniforms.AddShootingStars(sky.ShootingStars, sky.Seconds);
        uniforms.AddFlash(sky.Flash);
        return uniforms;
    }

    /// <summary>Adds the sun that a bright light gives to a sky without one.</summary>
    public void AddSunOfBrightLight(in BrightLightPose bright, in LightPose light)
    {
        TowardSun = -light.Direction;
        SunRadius = bright.SunDegrees / 2f * RadiansPerDegree;
        SunLight = light.DirectColor * bright.SunBrightness;
    }

    private static Vector2 FindLevelDirection(float degrees)
    {
        // Z points toward the viewer, so 90 degrees are away from them.
        (float sine, float cosine) = MathF.SinCos(degrees * RadiansPerDegree);
        return new Vector2(cosine, -sine);
    }

    private void AddSun(SkySun? sun, SkyRainbow? rainbow)
    {
        if (sun is null)
        {
            return;
        }

        TowardSun = -sun.Direction;
        SunRadius = sun.Degrees / 2f * RadiansPerDegree;
        SunColor = ColorScale.ToLinear(sun.Color);
        SunLight = SunColor * sun.Brightness;
        SunGlow = sun.Glow;
        RainbowStrength = rainbow?.Strength ?? 0f;
    }

    private void AddMoon(SkyMoon? moon)
    {
        if (moon is null || moon.Brightness <= 0f)
        {
            return;
        }

        TowardMoon = -moon.Direction;
        MoonRadius = moon.Degrees / 2f * RadiansPerDegree;
        MoonLight = ColorScale.ToLinear(moon.Color) * moon.Brightness;
        MoonTurn = moon.Phase * MathF.Tau;
    }

    private void AddStars(SkyStars? stars, float seconds)
    {
        if (stars is null)
        {
            return;
        }

        StarsRotation = Quaternion.Conjugate(stars.Rotation);
        StarBrightness = stars.Brightness;
        StarAmount = stars.Amount;
        Twinkle = stars.Twinkle;
        MilkyWay = stars.MilkyWay;
        TwinkleTurns = seconds % TwinkleRound / TwinkleRound;
    }

    private void AddClouds(SkyClouds? clouds, float seconds, float blend, SkySun? sun, SkyMoon? moon)
    {
        if (clouds is null)
        {
            return;
        }

        Vector2 moved = FindLevelDirection(clouds.WindDegrees) * (seconds * clouds.Speed * CloudSpeed);

        if (clouds.Wind is not null)
        {
            moved = clouds.Wind.GetPose(blend).Carried * (clouds.Speed * CloudSpeed / LightWind);
        }

        CloudCover = clouds.Cover;
        CloudSoftness = clouds.Softness;
        CloudThickness = clouds.Thickness;
        CloudColor = ColorScale.ToLinear(clouds.Color);
        CloudShade = ColorScale.ToLinear(clouds.ShadeColor);
        CloudsPerUnit = 0.9f / clouds.Size;
        CloudOffset = -moved * CloudsPerUnit;

        // The small parts are a little slower than the large ones, so that the clouds change their shape.
        CloudDetailOffset = moved * (CloudsPerUnit * 0.15f);
        TowardCloudLight = Vector3.UnitY;

        if (sun is not null && (moon is null || sun.Direction.Y < 0f))
        {
            TowardCloudLight = -sun.Direction;
            CloudGlow = 0.5f * MathF.Min(sun.Glow, 2f);
        }
        else if (moon is not null)
        {
            TowardCloudLight = -moon.Direction;
        }
    }

    private void AddFlash(SkyFlash? flash)
    {
        if (flash is null || flash.Strength <= 0f)
        {
            return;
        }

        TowardFlash = flash.Toward;
        FlashNarrowness = 1f / (flash.Degrees * RadiansPerDegree);
        FlashLight = ColorScale.ToLinear(flash.Color) * flash.Strength;
    }

    private void AddNorthernLights(SkyNorthernLights? lights, float seconds)
    {
        if (lights is null)
        {
            return;
        }

        LowCurtainColor = ColorScale.ToLinear(lights.LowColor);
        HighCurtainColor = ColorScale.ToLinear(lights.HighColor);
        CurtainStrength = lights.Strength;
        CurtainSeconds = seconds;
        TowardCurtains = FindLevelDirection(lights.TowardDegrees);
    }

    private void AddShootingStars(SkyShootingStars? stars, float seconds)
    {
        if (stars is null || stars.PerMinute <= 0f || stars.Brightness <= 0f)
        {
            return;
        }

        Span<ShootingStar> found = stackalloc ShootingStar[MostShootingStars];
        int count = ShootingStar.FindAll(stars, seconds, found);
        ShootingStarCount = count;

        for (int index = 0; index < count; index++)
        {
            ShootingStarHeads[index] = new Vector4(found[index].Head, found[index].Brightness);
            ShootingStarTails[index] = new Vector4(found[index].Tail, 0f);
        }
    }
}
