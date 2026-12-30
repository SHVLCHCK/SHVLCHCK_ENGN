// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What the world looks like when the sun is at one height. <see cref="TimeOfDay"/> takes everything from here.</summary>
internal readonly record struct DayColors
{
    /// <summary>From the middle of the night to a high sun. Between two of them, everything is mixed.</summary>
    private static readonly DayColors[] All =
    [
        new()
        {
            SunHeight = -20f, Top = new(0.02f, 0.035f, 0.085f), Horizon = new(0.075f, 0.115f, 0.21f), Ground = new(0.02f, 0.026f, 0.045f),
            HorizonDegrees = 15f, Sun = new(1f, 0.4f, 0.2f), SunGlow = 0f, Light = new(0.62f, 0.75f, 1f), Ambient = new(0.42f, 0.56f, 1f),
            AmbientShare = 0.46f, Cloud = new(0.23f, 0.28f, 0.4f), CloudShade = new(0.08f, 0.105f, 0.17f), MoonBrightness = 1f, StarShare = 1f,
            Mood = new ColorMood(new Color(0.92f, 0.97f, 1f), Colorfulness: 0.8f),
        },
        new()
        {
            SunHeight = -9f, Top = new(0.045f, 0.075f, 0.19f), Horizon = new(0.2f, 0.21f, 0.36f), Ground = new(0.035f, 0.04f, 0.065f),
            HorizonDegrees = 11f, Sun = new(1f, 0.42f, 0.22f), SunGlow = 0.22f, Light = new(0.62f, 0.75f, 1f), Ambient = new(0.52f, 0.6f, 1f),
            AmbientShare = 0.48f, Cloud = new(0.27f, 0.26f, 0.38f), CloudShade = new(0.12f, 0.135f, 0.22f), MoonBrightness = 0.85f, StarShare = 0.55f,
            Mood = new ColorMood(new Color(0.95f, 0.96f, 1f), Colorfulness: 0.88f),
        },
        new()
        {
            SunHeight = -2.5f, Top = new(0.13f, 0.2f, 0.41f), Horizon = new(0.74f, 0.46f, 0.4f), Ground = new(0.12f, 0.11f, 0.13f),
            HorizonDegrees = 9f, Sun = new(1f, 0.45f, 0.2f), SunGlow = 0.7f, Light = new(1f, 0.55f, 0.32f), Ambient = new(0.78f, 0.7f, 0.95f),
            AmbientShare = 0.56f, Cloud = new(0.86f, 0.47f, 0.42f), CloudShade = new(0.27f, 0.25f, 0.37f), MoonBrightness = 0.6f, StarShare = 0.08f,
            Mood = new ColorMood(new Color(1f, 0.96f, 0.95f)),
        },
        new()
        {
            SunHeight = 3f, Top = new(0.22f, 0.36f, 0.6f), Horizon = new(0.96f, 0.68f, 0.45f), Ground = new(0.25f, 0.21f, 0.2f),
            HorizonDegrees = 10f, Sun = new(1f, 0.6f, 0.28f), SunGlow = 1f, Light = new(1f, 0.64f, 0.38f), Ambient = new(0.92f, 0.82f, 0.92f),
            AmbientShare = 0.68f, Cloud = new(1f, 0.71f, 0.5f), CloudShade = new(0.45f, 0.4f, 0.5f), MoonBrightness = 0.4f, StarShare = 0f,
            Mood = new ColorMood(new Color(1f, 0.97f, 0.93f), Colorfulness: 1.04f),
        },
        new()
        {
            SunHeight = 11f, Top = new(0.23f, 0.43f, 0.72f), Horizon = new(0.91f, 0.82f, 0.71f), Ground = new(0.32f, 0.29f, 0.26f),
            HorizonDegrees = 12f, Sun = new(1f, 0.8f, 0.55f), SunGlow = 1f, Light = new(1f, 0.83f, 0.64f), Ambient = new(0.94f, 0.92f, 1f),
            AmbientShare = 0.86f, Cloud = new(1f, 0.89f, 0.76f), CloudShade = new(0.57f, 0.56f, 0.63f), MoonBrightness = 0.25f, StarShare = 0f,
            Mood = new ColorMood(new Color(1f, 0.985f, 0.96f), Colorfulness: 1.02f),
        },
        new()
        {
            SunHeight = 26f, Top = new(0.22f, 0.45f, 0.77f), Horizon = new(0.78f, 0.86f, 0.92f), Ground = new(0.35f, 0.33f, 0.3f),
            HorizonDegrees = 13f, Sun = new(1f, 0.92f, 0.79f), SunGlow = 0.9f, Light = new(1f, 0.95f, 0.86f), Ambient = new(0.93f, 0.96f, 1f),
            AmbientShare = 1f, Cloud = new(1f, 0.975f, 0.94f), CloudShade = new(0.65f, 0.69f, 0.77f), MoonBrightness = 0.2f, StarShare = 0f,
            Mood = ColorMood.None,
        },
        new()
        {
            SunHeight = 60f, Top = new(0.18f, 0.42f, 0.77f), Horizon = new(0.74f, 0.85f, 0.94f), Ground = new(0.36f, 0.34f, 0.31f),
            HorizonDegrees = 14f, Sun = new(1f, 0.96f, 0.88f), SunGlow = 0.8f, Light = new(1f, 0.97f, 0.91f), Ambient = new(0.92f, 0.96f, 1f),
            AmbientShare = 1f, Cloud = new(1f, 0.99f, 0.98f), CloudShade = new(0.67f, 0.72f, 0.8f), MoonBrightness = 0.2f, StarShare = 0f,
            Mood = ColorMood.None,
        },
    ];

    /// <summary>In degrees above the horizon.</summary>
    public required float SunHeight { get; init; }

    public required Color Top { get; init; }

    public required Color Horizon { get; init; }

    public required Color Ground { get; init; }

    public required float HorizonDegrees { get; init; }

    public required Color Sun { get; init; }

    public required float SunGlow { get; init; }

    /// <summary>The color of the light of the sun or the moon.</summary>
    public required Color Light { get; init; }

    public required Color Ambient { get; init; }

    /// <summary>How much of the light from everywhere is there, compared with noon.</summary>
    public required float AmbientShare { get; init; }

    public required Color Cloud { get; init; }

    public required Color CloudShade { get; init; }

    public required float MoonBrightness { get; init; }

    public required float StarShare { get; init; }

    public required ColorMood Mood { get; init; }

    /// <summary>How much of the light with a direction comes through the clouds.</summary>
    public float DirectShare { get; init; } = 1f;

    public DayColors()
    {
    }

    /// <summary>Gives everything for a height of the sun in degrees.</summary>
    public static DayColors At(float sunHeight)
    {
        int next = 1;

        while (next < All.Length - 1 && sunHeight > All[next].SunHeight)
        {
            next++;
        }

        ref readonly DayColors from = ref All[next - 1];
        ref readonly DayColors to = ref All[next];
        return Mix(from, to, Math.Clamp((sunHeight - from.SunHeight) / (to.SunHeight - from.SunHeight), 0f, 1f));
    }

    /// <summary>Takes away the light and the colors that do not come through a closed cover of clouds.</summary>
    /// <param name="grayness">How closed it is, from 0 to 1.</param>
    public DayColors MakeGray(float grayness)
    {
        return this with
        {
            Top = MakeGray(Top, grayness * 0.75f, 0.95f),
            Horizon = MakeGray(Horizon, grayness * 0.75f, 0.88f),
            SunGlow = SunGlow * (1f - (grayness * 0.85f)),
            Light = MakeGray(Light, grayness * 0.6f, 1f),
            Ambient = MakeGray(Ambient, grayness * 0.5f, 1f),
            AmbientShare = AmbientShare * (1f + (grayness * 0.15f)),
            Cloud = MakeGray(Cloud, grayness * 0.6f, float.Lerp(1f, 0.82f, grayness)),
            CloudShade = MakeGray(CloudShade, grayness * 0.6f, float.Lerp(1f, 0.8f, grayness)),
            StarShare = StarShare * (1f - grayness),
            DirectShare = 1f - (grayness * 0.88f),
        };
    }

    private static Color MakeGray(Color color, float amount, float brightness)
    {
        float gray = ((color.Red * 0.3f) + (color.Green * 0.59f) + (color.Blue * 0.11f)) * brightness;
        return Color.Blend(color, new Color(gray, gray, gray), amount);
    }

    private static DayColors Mix(in DayColors from, in DayColors to, float amount)
    {
        return new DayColors
        {
            SunHeight = float.Lerp(from.SunHeight, to.SunHeight, amount),
            Top = Color.Blend(from.Top, to.Top, amount),
            Horizon = Color.Blend(from.Horizon, to.Horizon, amount),
            Ground = Color.Blend(from.Ground, to.Ground, amount),
            HorizonDegrees = float.Lerp(from.HorizonDegrees, to.HorizonDegrees, amount),
            Sun = Color.Blend(from.Sun, to.Sun, amount),
            SunGlow = float.Lerp(from.SunGlow, to.SunGlow, amount),
            Light = Color.Blend(from.Light, to.Light, amount),
            Ambient = Color.Blend(from.Ambient, to.Ambient, amount),
            AmbientShare = float.Lerp(from.AmbientShare, to.AmbientShare, amount),
            Cloud = Color.Blend(from.Cloud, to.Cloud, amount),
            CloudShade = Color.Blend(from.CloudShade, to.CloudShade, amount),
            MoonBrightness = float.Lerp(from.MoonBrightness, to.MoonBrightness, amount),
            StarShare = float.Lerp(from.StarShare, to.StarShare, amount),
            Mood = ColorMood.Blend(from.Mood, to.Mood, amount),
        };
    }
}
