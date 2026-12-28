// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>The light and the colors of a whole picture, from the file of an effect.</summary>
public sealed class EffectMood
{
    private readonly Color light;
    private readonly ColorMood mood;
    private readonly float darkCorners;
    private readonly float strength;

    internal EffectMood(EffectFile file)
    {
        MoodValues values = file.Mood!;
        Name = file.Name;
        light = values.Light is null ? Color.White : file.Colors[values.Light];
        mood = new ColorMood(
            values.Tint is null ? Color.White : file.Colors[values.Tint], values.Colorfulness ?? 1f, values.Contrast ?? 1f);
        darkCorners = values.DarkCorners ?? 0f;
        strength = file.Strength ?? 1f;
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Reads a mood from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="name">The name of the file, such as <c>effects/blue-night.json</c>.</param>
    /// <returns>The mood.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no mood.
    /// </exception>
    public static EffectMood Read(GameData data, string name)
    {
        EffectFile file = EffectReader.Read(data, name, style: null);
        return file.Mood is null ? throw EffectFamilies.CreateError(data, name, file) : new EffectMood(file);
    }

    /// <summary>Changes the light, the mood and the corners of a picture. Its flash and halos stay as they are.</summary>
    /// <param name="effects">What the game gives to <see cref="Frame.UseEffects"/>.</param>
    /// <param name="share">How much of the mood there is, from 0 for none to 1. Raise it slowly to let an evening come.</param>
    public void Apply(WorldEffects effects, float share = 1f)
    {
        ArgumentNullException.ThrowIfNull(effects);
        NumberCheck.ThrowIfNotPart(share, nameof(share));
        float amount = share * strength;
        effects.LightColor = Limit(Color.Blend(Color.White, light, amount));
        ColorMood blended = ColorMood.Blend(ColorMood.None, mood, amount);
        effects.Mood = new ColorMood(
            Limit(blended.Tint), MathF.Max(blended.Colorfulness, 0f), MathF.Max(blended.Contrast, 0f));
        effects.DarkCorners = Math.Clamp(darkCorners * amount, 0f, 1f);
    }

    /// <summary>A mood that is stronger than it was written can go beyond black.</summary>
    private static Color Limit(Color color)
    {
        return new Color(Math.Clamp(color.Red, 0f, 1f), Math.Clamp(color.Green, 0f, 1f), Math.Clamp(color.Blue, 0f, 1f));
    }
}

/// <summary>The sky, the haze and the sun of a world with depth, from the file of an effect.</summary>
public sealed class EffectSky
{
    internal EffectSky(EffectFile file)
    {
        SkyValues values = file.Sky!;
        Name = file.Name;
        Sky = new Sky
        {
            TopColor = file.Colors[values.Top],
            HorizonColor = file.Colors[values.Horizon],
            GroundColor = file.Colors[values.Below],
            HorizonDegrees = values.HorizonDegrees,
        };
        Haze = new Haze
        {
            StartDistance = values.HazeStart ?? 0f,
            HalfDistance = values.HazeHalf ?? 100f,
            MostHaze = Math.Clamp((values.Haze ?? 0f) * (file.Strength ?? 1f), 0f, 1f),
        };
        (float height, float length) = MathF.SinCos(float.DegreesToRadians(values.SunDegrees));
        Light = new Light
        {
            Direction = new Vector3(0.7f * length, -height, -0.7f * length),
            Color = file.Colors[values.Sun],
            Strength = values.SunStrength,
            AmbientColor = file.Colors[values.Shade],
            AmbientStrength = values.ShadeStrength,
        };
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets the sky for <see cref="Frame.UseSky"/>.</summary>
    public Sky Sky { get; }

    /// <summary>Gets the haze for <see cref="Frame.UseHaze"/>. It hides nothing when the file has none.</summary>
    public Haze Haze { get; }

    /// <summary>Gets the sun for <see cref="Frame.UseLight"/>. A game can turn it and choose how far its shadows are seen.</summary>
    public Light Light { get; }

    /// <summary>Reads a sky from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="name">The name of the file, such as <c>effects/clear-day.json</c>.</param>
    /// <returns>The sky.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no sky.
    /// </exception>
    public static EffectSky Read(GameData data, string name)
    {
        EffectFile file = EffectReader.Read(data, name, style: null);
        return file.Sky is null ? throw EffectFamilies.CreateError(data, name, file) : new EffectSky(file);
    }

    /// <summary>Uses the sky, the haze and the sun for a picture.</summary>
    /// <param name="frame">The picture.</param>
    public void Use(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        frame.UseSky(Sky);
        frame.UseHaze(Haze);
        frame.UseLight(Light);
    }
}
