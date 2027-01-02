// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>
/// The sky, the light and the air of a world with depth, from the file of an effect: colors or a time of the day, a sun, a moon, stars, clouds and
/// more, haze, fog on the ground and beams of light.
/// </summary>
/// <remarks>
/// Call <see cref="Step"/> once in every step, and <see cref="Use"/> in every picture. A sky with only colors stands still and needs no steps. When the file
/// has a time, <see cref="Day"/> lets a game change it or follow a clock.
/// </remarks>
public sealed class EffectSky
{
    /// <summary>Nothing is less than this, so that a control at its lowest end cannot make something impossible.</summary>
    private const float Least = 0.001f;

    /// <summary>Where the sun stands when the file does not say it: behind the viewer on the left.</summary>
    private const float UsualSunToward = 225f;

    /// <summary>With this number, the first shooting stars come in front of a viewer who looks along -Z.</summary>
    private const int ChanceOfShootingStars = 336;

    private readonly float speed;
    private readonly float fogSpeed;
    private readonly float startHour;
    private readonly float starTwinkle;
    private readonly float shootingStarBrightness;
    private double seconds;
    private double previousSeconds;

    internal EffectSky(EffectFile file)
    {
        SkyValues values = file.Sky!;
        float strength = file.Strength ?? 1f;
        Name = file.Name;
        speed = file.Speed ?? 1f;

        if (values.Hour is float hour)
        {
            startHour = hour;
            Day = CreateDay(values, hour);
            Sky = Day.Sky;
            Light = Day.Light;
            Haze = Day.Haze;
        }
        else
        {
            Sky = CreateSky(file, values);
            Light = CreateLight(file, values);
            Haze = new Haze();
        }

        Haze.StartDistance = values.HazeStart ?? 0f;
        Haze.HalfDistance = MathF.Max(values.HazeHalf ?? 100f, Least);
        Haze.MostHaze = LimitToPart((values.Haze ?? 0f) * strength);
        AddToSky(file, values);
        starTwinkle = Sky.Stars?.Twinkle ?? 0f;
        shootingStarBrightness = Sky.ShootingStars?.Brightness ?? 0f;
        GroundFog = CreateFog(file, values, strength);
        fogSpeed = values.FogSpeed ?? 0.3f;
        Sunbeams = CreateBeams(values, strength);
        Day?.Update();
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets the time of the day, or null for a sky whose colors the file says itself.</summary>
    /// <remarks>
    /// Set its <see cref="TimeOfDay.Hours"/>, or call its <see cref="TimeOfDay.SetClock"/> to follow a clock. <see cref="Step"/> and <see cref="Use"/> do the rest.
    /// </remarks>
    public TimeOfDay? Day { get; }

    /// <summary>Gets the sky for <see cref="Frame.UseSky"/>. With a <see cref="Day"/>, its colors come from the time for each picture.</summary>
    public Sky Sky { get; }

    /// <summary>Gets the haze for <see cref="Frame.UseHaze"/>. It hides nothing when the file has none.</summary>
    public Haze Haze { get; }

    /// <summary>Gets the sun or the moon for <see cref="Frame.UseLight"/>. A game can choose how far its shadows are seen, and turn it when there is no <see cref="Day"/>.</summary>
    public Light Light { get; }

    /// <summary>Gets the fog for <see cref="Frame.UseGroundFog"/>, or null when the file has none.</summary>
    public GroundFog? GroundFog { get; }

    /// <summary>Gets the beams of light for <see cref="Frame.UseSunbeams"/>, or null when the file has none.</summary>
    public Sunbeams? Sunbeams { get; }

    /// <summary>Gets the mood of the time for <see cref="WorldEffects.Mood"/>, which is colder at night. Without a <see cref="Day"/>, it changes nothing.</summary>
    public ColorMood Mood => Day?.Mood ?? ColorMood.None;

    /// <summary>Gets for how many seconds the sky has moved in the last step.</summary>
    public float Seconds => (float)seconds;

    /// <summary>Gets or sets whether it is calm: stars twinkle less, and shooting stars are weaker.</summary>
    /// <remarks>Connect it to the same setting as <see cref="EffectPlayer.IsCalm"/>.</remarks>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets how much is left of what twinkles and shoots while it is calm, from 0 to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float CalmShare
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(CalmShare));
            field = value;
        }
    } = 0.2f;

    /// <summary>Reads a sky from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/clear-day.json</c>.</param>
    /// <returns>The sky.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no sky.
    /// </exception>
    public static EffectSky Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);
        return file.Sky is null ? throw EffectFamilies.CreateError(data, fileName, file) : new EffectSky(file);
    }

    /// <summary>Lets time go by for the day, the clouds and everything else that moves. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        previousSeconds = seconds;
        seconds += stepSeconds * speed;
        Day?.Step(stepSeconds * speed);
    }

    /// <summary>Goes to a moment at once, such as after a saved game. The day is then as far as if that much time had gone by.</summary>
    /// <param name="moment">For how many seconds the sky has moved.</param>
    public void GoTo(double moment)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(moment);
        seconds = moment;
        previousSeconds = moment;

        if (Day is not null)
        {
            Day.Seconds = (float)moment;
            Day.Hours = Day.SecondsPerDay > 0f ? (float)((startHour + (moment / Day.SecondsPerDay * 24.0)) % 24.0) : startHour;
        }
    }

    /// <summary>Uses the sky, the haze, the light, the fog and the beams for a picture.</summary>
    /// <param name="frame">The picture.</param>
    public void Use(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        UseCalm();
        float drawnSeconds = (float)double.Lerp(previousSeconds, seconds, frame.Blend);

        if (Day is not null)
        {
            Day.Use(frame);
        }
        else
        {
            Sky.Seconds = drawnSeconds;
            frame.UseSky(Sky);
            frame.UseHaze(Haze);
            frame.UseLight(Light);
        }

        if (GroundFog is not null)
        {
            GroundFog.Offset = new Vector2(drawnSeconds * fogSpeed, drawnSeconds * fogSpeed * 0.3f);
            frame.UseGroundFog(GroundFog);
        }

        if (Sunbeams is not null)
        {
            Sunbeams.Seconds = drawnSeconds;
            frame.UseSunbeams(Sunbeams);
        }
    }

    private static TimeOfDay CreateDay(SkyValues values, float hour)
    {
        TimeOfDay day = new();
        day.Hours = hour;
        day.SecondsPerDay = values.DaySeconds ?? 0f;
        day.SunStrength = values.SunStrength ?? day.SunStrength;
        day.AmbientStrength = values.ShadeStrength ?? day.AmbientStrength;
        day.NoonDegrees = values.SunDegrees ?? day.NoonDegrees;
        day.SunriseDegrees = (values.SunToward ?? UsualSunToward) + 90f;
        day.MoonStrength = values.MoonStrength ?? day.MoonStrength;
        day.StarBrightness = values.Stars ?? day.StarBrightness;
        SkyMoon moon = day.Sky.Moon!;
        moon.Degrees = MathF.Max(values.MoonWidth ?? moon.Degrees, Least);
        moon.Phase = values.MoonPhase ?? moon.Phase;
        return day;
    }

    private static Sky CreateSky(EffectFile file, SkyValues values)
    {
        return new Sky
        {
            TopColor = file.Colors[values.Top!],
            HorizonColor = file.Colors[values.Horizon!],
            GroundColor = file.Colors[values.Below!],
            HorizonDegrees = values.HorizonDegrees!.Value,
            Sun = values.HasSun ? new SkySun { Direction = FindSunDirection(values), Color = file.Colors[values.Sun!] } : null,
            Stars = values.Stars is float brightness ? new SkyStars { Brightness = brightness } : null,
        };
    }

    private static Light CreateLight(EffectFile file, SkyValues values)
    {
        return new Light
        {
            Direction = FindSunDirection(values),
            Color = file.Colors[values.Sun!],
            Strength = values.SunStrength!.Value,
            AmbientColor = file.Colors[values.Shade!],
            AmbientStrength = values.ShadeStrength!.Value,
        };
    }

    private static Vector3 FindSunDirection(SkyValues values)
    {
        (float height, float length) = MathF.SinCos(float.DegreesToRadians(values.SunDegrees!.Value));

        if (values.SunToward is not float toward)
        {
            return new Vector3(0.7f * length, -height, -0.7f * length);
        }

        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(toward));
        return new Vector3(-cosine * length, -height, sine * length);
    }

    private static GroundFog? CreateFog(EffectFile file, SkyValues values, float strength)
    {
        if (values.GroundFog is not float share)
        {
            return null;
        }

        GroundFog usual = new();
        return new GroundFog
        {
            Color = values.FogColor is null ? null : file.Colors[values.FogColor],
            Strength = LimitToPart(share * strength),
            Top = values.FogTop ?? usual.Top,
            FadeHeight = MathF.Max(values.FogHeight ?? usual.FadeHeight, Least),
            HalfDistance = MathF.Max(values.FogHalf ?? usual.HalfDistance, Least),
            Lumps = values.FogLumps ?? usual.Lumps,
        };
    }

    private static Sunbeams? CreateBeams(SkyValues values, float strength)
    {
        return values.Sunbeams is float brightness
            ? new Sunbeams { Strength = brightness * strength, Reach = MathF.Max(values.BeamReach ?? 40f, Least), Dust = values.BeamDust ?? 0f }
            : null;
    }

    private static float LimitToPart(float value)
    {
        return Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Adds what a sky with a time and one with its own colors have in common.</summary>
    private void AddToSky(EffectFile file, SkyValues values)
    {
        if (Sky.Sun is SkySun sun)
        {
            sun.Degrees = MathF.Max(values.SunWidth ?? sun.Degrees, Least);
            sun.Glow = values.SunGlow ?? sun.Glow;
        }

        if (Day is not null)
        {
            Day.SunGlow = values.SunGlow ?? Day.SunGlow;
        }

        if (Sky.Stars is SkyStars stars)
        {
            stars.Amount = values.StarAmount ?? stars.Amount;
            stars.Twinkle = values.StarTwinkle ?? stars.Twinkle;
            stars.MilkyWay = values.MilkyWay ?? stars.MilkyWay;
        }

        Sky.Clouds = CreateClouds(file, values);
        Sky.Rainbow = values.Rainbow is float rainbow ? new SkyRainbow { Strength = rainbow } : null;
        Sky.ShootingStars = values.ShootingStars is float perMinute 
            ? new SkyShootingStars { PerMinute = MathF.Min(perMinute, SkyShootingStars.MostPerMinute), Seed = ChanceOfShootingStars }
            : null;

        if (values.NorthernLights is float northern)
        {
            SkyNorthernLights lights = new() { Strength = northern };
            lights.LowColor = values.NorthernLow is null ? lights.LowColor : file.Colors[values.NorthernLow];
            lights.HighColor = values.NorthernHigh is null ? lights.HighColor : file.Colors[values.NorthernHigh];
            Sky.NorthernLights = lights;
        }
    }

    private static SkyClouds? CreateClouds(EffectFile file, SkyValues values)
    {
        if (values.Clouds is not float cover)
        {
            return null;
        }

        SkyClouds usual = new();
        return new SkyClouds
        {
            Cover = cover,
            Size = MathF.Max(values.CloudSize ?? usual.Size, Least),
            Softness = values.CloudSoftness ?? usual.Softness,
            Thickness = values.CloudThickness ?? usual.Thickness,
            Speed = values.CloudSpeed ?? usual.Speed,
            WindDegrees = values.CloudDegrees ?? usual.WindDegrees,
            Color = values.CloudColor is null ? usual.Color : file.Colors[values.CloudColor],
            ShadeColor = values.CloudShade is null ? usual.ShadeColor : file.Colors[values.CloudShade],
        };
    }

    private void UseCalm()
    {
        float share = IsCalm ? CalmShare : 1f;

        if (Sky.Stars is not null)
        {
            Sky.Stars.Twinkle = starTwinkle * share;
        }

        if (Sky.ShootingStars is not null)
        {
            Sky.ShootingStars.Brightness = shootingStarBrightness * share;
        }
    }
}
