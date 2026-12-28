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

/// <summary>How a picture shows light that is brighter than white, from the file of an effect.</summary>
public sealed class EffectBrightLight
{
    internal EffectBrightLight(EffectFile file, int stepsPerSecond)
    {
        BrightLightValues values = file.BrightLight!;
        Name = file.Name;
        float strength = file.Strength ?? 1f;
        BrightLight usual = new();
        BrightLight = new BrightLight
        {
            Brightness = values.Brightness ?? usual.Brightness,
            WhiteFrom = values.WhiteFrom ?? usual.WhiteFrom,
            GlareStrength = MathF.Min((values.GlareStrength ?? usual.GlareStrength) * strength, 1f),
            GlareFrom = values.GlareFrom ?? usual.GlareFrom,
            SunBrightness = values.SunBrightness ?? usual.SunBrightness,
            SunDegrees = values.SunDegrees ?? usual.SunDegrees,
            Eyes = values.Eyes is float eyes ? CreateEyes(values, MathF.Min(eyes * strength, 1f), stepsPerSecond) : null,
        };
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets the light for <see cref="Frame.UseBrightLight"/>. A game can change its values at any time.</summary>
    public BrightLight BrightLight { get; }

    /// <summary>Reads a bright light from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="name">The name of the file, such as <c>effects/sun-glare.json</c>.</param>
    /// <returns>The bright light. Keep one for each view, because eyes remember what they are used to.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no bright light.
    /// </exception>
    public static EffectBrightLight Read(GameData data, string name)
    {
        EffectFile file = EffectReader.Read(data, name, style: null);
        return file.BrightLight is null
            ? throw EffectFamilies.CreateError(data, name, file)
            : new EffectBrightLight(file, data.ReadGameFile().StepsPerSecond);
    }

    /// <summary>Lets the eyes get used to the light. Call it once in every step. Without eyes, it does nothing.</summary>
    public void Step()
    {
        BrightLight.Eyes?.Step();
    }

    /// <summary>Uses the light for a picture.</summary>
    /// <param name="frame">The picture.</param>
    public void Use(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        frame.UseBrightLight(BrightLight);
    }

    private static EyeAdaptation CreateEyes(BrightLightValues values, float strength, int stepsPerSecond)
    {
        EyeAdaptation usual = new(stepsPerSecond);
        return new EyeAdaptation(stepsPerSecond)
        {
            Strength = strength,
            SecondsToDark = values.SecondsToDark ?? usual.SecondsToDark,
            SecondsToBright = values.SecondsToBright ?? usual.SecondsToBright,
            MostBrighter = values.MostBrighter ?? usual.MostBrighter,
            MostDarker = values.MostDarker ?? usual.MostDarker,
        };
    }
}

/// <summary>How everything far away blurs, from the file of an effect. Its focus can move softly from one distance to another.</summary>
public sealed class EffectBlur
{
    private const float UsualMoveSeconds = 1f;

    private readonly BackgroundBlur blur = new();
    private readonly float moveSeconds;
    private float from;
    private float to;
    private float seconds;
    private float previousDistance;

    internal EffectBlur(EffectFile file)
    {
        BlurValues values = file.Blur!;
        Name = file.Name;
        SharpUntil = values.SharpUntil;
        MovesTo = values.MovesTo;
        Strength = MathF.Min(values.Strength * (file.Strength ?? 1f), 1f);
        moveSeconds = values.MoveSeconds ?? UsualMoveSeconds;
        FocusAtOnce(SharpUntil);
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets how far from the camera the blur begins at first, as the file says.</summary>
    public float SharpUntil { get; }

    /// <summary>Gets the second distance of the file, or null when it has only one. Give it to <see cref="FocusOn"/>.</summary>
    public float? MovesTo { get; }

    /// <summary>Gets how strong the blur is, from 0 to 1.</summary>
    public float Strength { get; }

    /// <summary>Gets how far from the camera the blur begins now.</summary>
    public float Distance { get; private set; }

    /// <summary>Reads a background blur from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="name">The name of the file, such as <c>effects/toy-world.json</c>.</param>
    /// <returns>The blur.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no background blur.
    /// </exception>
    public static EffectBlur Read(GameData data, string name)
    {
        EffectFile file = EffectReader.Read(data, name, style: null);
        return file.Blur is null ? throw EffectFamilies.CreateError(data, name, file) : new EffectBlur(file);
    }

    /// <summary>Lets the focus move softly to another distance. It needs as long as the file says.</summary>
    /// <param name="distance">
    /// How far from the camera the blur begins then, such as <see cref="MovesTo"/>. <see cref="Camera.GetDistance"/> measures the distance of
    /// something in the world.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the distance is not above 0.
    /// </exception>
    public void FocusOn(float distance)
    {
        NumberCheck.ThrowIfNotAboveZero(distance, nameof(distance));
        from = Distance;
        to = distance;
        seconds = 0f;
    }

    /// <summary>Sets the focus at once, such as after the camera jumped, or in every step for something that moves all the time.</summary>
    /// <param name="distance">How far from the camera the blur begins.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the distance is not above 0.
    /// </exception>
    public void FocusAtOnce(float distance)
    {
        NumberCheck.ThrowIfNotAboveZero(distance, nameof(distance));
        from = distance;
        to = distance;
        Distance = distance;
        previousDistance = distance;
    }

    /// <summary>Moves the focus on. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        seconds += stepSeconds;
        previousDistance = Distance;
        float share = seconds < moveSeconds ? seconds / moveSeconds : 1f;

        // It starts and ends slowly.
        Distance = float.Lerp(from, to, share * share * (3f - (2f * share)));
    }

    /// <summary>Uses the blur for a picture. The picture needs a perspective camera.</summary>
    /// <param name="frame">The picture.</param>
    public void Use(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        blur.SharpUntil = float.Lerp(previousDistance, Distance, frame.Blend);
        blur.Strength = Strength;
        frame.UseBackgroundBlur(blur);
    }
}
