// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The sky over a meadow. In a strong wind, it gets full of gray clouds, and dust takes away its color.</summary>
internal sealed class MeadowSky
{
    private const float FirstStorm = 9f;
    private const float FullStorm = 20f;
    private static readonly Color StormColor = new(0.42f, 0.47f, 0.52f);
    private static readonly Color StormHorizon = new(0.66f, 0.7f, 0.72f);

    private static readonly Color CloudShade = new(0.68f, 0.73f, 0.8f);
    private static readonly Color StormShade = new(0.3f, 0.34f, 0.39f);

    private readonly Light light = new();
    private readonly SkyClouds clouds = new() { Size = 1.1f };
    private readonly SkySun sun = new();
    private readonly Sky sky;
    private readonly Haze clearAir = new() { MostHaze = 0f };
    private Haze haze;

    public MeadowSky()
    {
        sky = new Sky { Sun = sun, Clouds = clouds };
        haze = clearAir;
    }

    /// <summary>The light, the sky and the haze of the last picture. A weather changes them.</summary>
    public Light Light => light;

    public Sky Sky => sky;

    public Haze Haze => haze;

    /// <summary>Uses the sky and the light.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="usual">The light of the place in calm weather.</param>
    /// <param name="usualSky">Its sky in calm weather.</param>
    /// <param name="wind">The wind, which also takes the clouds along.</param>
    /// <param name="dust">What hides the view, or null.</param>
    /// <param name="hasWeather">Whether an effect says itself how dark the sky gets.</param>
    public void Use(Frame frame, Light usual, SkyEntry usualSky, Wind wind, Haze? dust, bool hasWeather)
    {
        const float SunInStorm = 0.45f;
        const float SunInDust = 0.5f;
        const float DustOfSky = 0.9f;
        float storm = hasWeather ? 0f : HeightNoise.Smooth((wind.Speed - FirstStorm) / (FullStorm - FirstStorm));
        float hidden = dust?.MostHaze ?? 0f;
        Color dustColor = dust?.Color ?? Color.White;
        Color inStorm = Color.Blend(usual.Color, Color.White, storm * 0.7f);

        light.Direction = usual.Direction;
        light.Color = Color.Blend(inStorm, dustColor, hidden * 0.6f);
        light.Strength = usual.Strength * float.Lerp(1f, SunInStorm, storm) * float.Lerp(1f, SunInDust, hidden);
        light.AmbientColor = Color.Blend(usual.AmbientColor, dustColor, hidden * 0.7f);
        light.AmbientStrength = usual.AmbientStrength * float.Lerp(1f, 1.15f, storm);
        light.ShadowDistance = usual.ShadowDistance;
        frame.UseLight(light);

        sky.TopColor = Color.Blend(Color.Blend(usualSky.Top, StormColor, storm), dustColor, hidden * DustOfSky);
        sky.HorizonColor = Color.Blend(Color.Blend(usualSky.Horizon, StormHorizon, storm), dustColor, hidden);
        sky.GroundColor = Color.Blend(usualSky.Below, dustColor, hidden);
        sky.HorizonDegrees = usualSky.HorizonDegrees;
        sun.Direction = usual.Direction;
        sun.Color = light.Color;
        sun.Brightness = float.Lerp(1f, 0.1f, MathF.Max(storm, hidden));
        clouds.Wind = wind;
        clouds.Cover = float.Lerp(0.36f, 0.8f, storm) * (1f - (hidden * 0.6f));
        clouds.Softness = float.Lerp(0.3f, 0.45f, storm);
        clouds.Thickness = float.Lerp(0.5f, 1f, storm);
        clouds.Color = Color.Blend(Color.Blend(Color.White, StormHorizon, storm), dustColor, hidden * DustOfSky);
        clouds.ShadeColor = Color.Blend(Color.Blend(CloudShade, StormShade, storm), dustColor, hidden * DustOfSky);
        frame.UseSky(sky);
        haze = dust ?? clearAir;

        if (dust is not null)
        {
            frame.UseHaze(dust);
        }
    }
}
