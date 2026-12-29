// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>
/// Gives the sky, the light, the haze and the mood for each time of a day, without a jump anywhere. Set <see cref="Hours"/>, let it run with
/// <see cref="SecondsPerDay"/>, or follow a clock with <see cref="SetClock"/>.
/// </summary>
/// <remarks>
/// Call <see cref="Step"/> once in each step and <see cref="Use"/> when drawing. The sun rises at 6 and sets at 18. At night a full moon stands
/// opposite it and takes over the light, always while there is none, so that nobody sees the shadows change their side.<br/>
/// To change something by hand, call <see cref="Update"/> instead of <see cref="Use"/>, change <see cref="Sky"/>, <see cref="Light"/> or
/// <see cref="Haze"/>, and give them to the frame. <see cref="Update"/> sets only colors, directions and strengths of what is there. So the parts of the
/// sky can be replaced or taken away, and clouds, northern lights, shooting stars and a rainbow can be added.
/// </remarks>
public sealed class TimeOfDay
{
    private const float HoursPerDay = 24f;

    /// <summary>The sun and the moon have their full light only from this many degrees above the horizon.</summary>
    private const float FullLightDegrees = 14f;

    private float previousHours = 12f;
    private float previousSeconds;

    /// <summary>Gets or sets the time in hours, from 0 to less than 24. Another number goes on with the next or the last day, so 25 is 1.</summary>
    /// <remarks>Setting it jumps there at once. <see cref="Step"/> is for a slow change.</remarks>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float Hours
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Hours));
            field = KeepInDay(value);
            previousHours = field;
        }
    } = 12f;

    /// <summary>Gets or sets how many seconds a whole day takes. 0 stops the time.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float SecondsPerDay
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(SecondsPerDay));
            field = value;
        }
    }

    /// <summary>Gets or sets how high the sun is at noon, in degrees above the horizon. It is lower in winter and far from the equator.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not from 1 to 90.</exception>
    public float NoonDegrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfOutside(value, 1f, 90f, nameof(NoonDegrees));
            field = value;
        }
    } = 55f;

    /// <summary>Gets or sets where the sun rises, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z). It sets on the other side.</summary>
    /// <remarks>
    /// Somebody who looks at the sun at noon saw it rise on the left and will see it set on the right, as in the north of our world. So at noon it stands at 90
    /// degrees less: with 180, that is in front of a viewer who looks along -Z.
    /// </remarks>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float SunriseDegrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(SunriseDegrees));
            field = value;
        }
    } = 330f;

    /// <summary>Gets or sets how strong the light of the sun is at noon, as <see cref="Light.Strength"/>. With bright light, about 1.7 looks real.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float SunStrength
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(SunStrength));
            field = value;
        }
    } = 0.85f;

    /// <summary>Gets or sets how strong the light of the moon is at midnight.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float MoonStrength
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(MoonStrength));
            field = value;
        }
    } = 0.28f;

    /// <summary>Gets or sets how strong the light from everywhere is at noon, as <see cref="Light.AmbientStrength"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float AmbientStrength
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(AmbientStrength));
            field = value;
        }
    } = 0.42f;

    /// <summary>Gets or sets how bright the stars are at night, when the sky has some.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float StarBrightness
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(StarBrightness));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how strong the glow around the sun is. 1 fits a clear day, and more is a sky with much dust.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float SunGlow
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(SunGlow));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how many seconds went by in all steps, which moves the clouds and the stars. Set it only after a saved game.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Seconds
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Seconds));
            field = value;
            previousSeconds = value;
        }
    }

    /// <summary>Gets the sky of the last <see cref="Update"/>. It begins with a sun, a moon and stars, and without clouds.</summary>
    public Sky Sky { get; } = new() { Sun = new SkySun(), Moon = new SkyMoon(), Stars = new SkyStars() };

    /// <summary>Gets the light of the last <see cref="Update"/>, from the sun or the moon.</summary>
    public Light Light { get; } = new();

    /// <summary>Gets the haze. Its color follows the horizon by itself. How dense it is, is up to the game.</summary>
    public Haze Haze { get; } = new() { StartDistance = 30f, HalfDistance = 400f, MostHaze = 0.9f };

    /// <summary>Gets the mood of the last <see cref="Update"/>, for <see cref="WorldEffects.Mood"/>. A night is colder and has weaker colors.</summary>
    public ColorMood Mood { get; private set; } = ColorMood.None;

    /// <summary>Gets how high the sun is at the time in <see cref="Hours"/>, in degrees. Below 0 it is under the horizon.</summary>
    /// <remarks>It does not wait for a picture, so the rules of a game can use it, such as for lanterns that are lit at night.</remarks>
    public float SunHeightDegrees => FindHeightDegrees(FindSun(FindTurn(Hours)));

    /// <summary>Lets the time go on by one step. This also moves the clouds and everything else on the sky, when a day has no length too.</summary>
    /// <param name="stepSeconds">How long the step is, in seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is not an ordinary number of at least 0.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        float hours = Hours;
        float newHours = SecondsPerDay > 0f ? KeepInDay(hours + (stepSeconds / SecondsPerDay * HoursPerDay)) : hours;
        Hours = newHours;
        previousHours = hours;
        float seconds = Seconds;
        Seconds = seconds + stepSeconds;
        previousSeconds = seconds;
    }

    /// <summary>Goes to the time of a clock, such as <c>TimeOnly.FromDateTime(DateTime.Now)</c>.</summary>
    /// <remarks>Call it in each step for a world in which it is as late as for the player. Leave <see cref="SecondsPerDay"/> at 0 then.</remarks>
    /// <param name="time">The time.</param>
    public void SetClock(TimeOnly time)
    {
        Hours = (float)time.ToTimeSpan().TotalHours;
    }

    /// <summary>Works out the sky, the light and the mood, and gives the sky, the light and the haze to a frame.</summary>
    /// <param name="frame">The frame.</param>
    public void Use(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        Update(frame.Blend);
        frame.UseSky(Sky);
        frame.UseLight(Light);
        frame.UseHaze(Haze);
    }

    /// <summary>Works out the sky, the light and the mood for the time.</summary>
    /// <param name="blend">How far the picture is between the last two steps, as <see cref="Frame.Blend"/>. 1 is the last step.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public void Update(float blend = 1f)
    {
        NumberCheck.ThrowIfNotPart(blend, nameof(blend));

        // The way over midnight goes on instead of back.
        float way = Hours - previousHours;
        way = way < 0f ? way + HoursPerDay : way;
        float hours = previousHours + (way * blend);
        float turn = FindTurn(hours);
        (Vector3 sunrise, Vector3 noon) = FindSunWay();
        Vector3 axis = Vector3.Cross(sunrise, noon);
        Vector3 towardSun = FindSun(turn);
        DayColors colors = DayColors.At(FindHeightDegrees(towardSun)).MakeGray(FindGrayness());
        UpdateSky(colors, towardSun, Quaternion.CreateFromAxisAngle(axis, turn), float.Lerp(previousSeconds, Seconds, blend));
        UpdateLight(colors, towardSun, axis);
        Mood = colors.Mood;
    }

    private static float KeepInDay(float hours)
    {
        float kept = hours % HoursPerDay;
        kept = kept < 0f ? kept + HoursPerDay : kept;

        // A tiny number below 0 becomes exactly 24.
        return kept >= HoursPerDay ? 0f : kept;
    }

    /// <summary>Gives the directions to the sun when it rises and at noon. They are at a right angle, so the sun goes on a circle through both.</summary>
    private (Vector3 Sunrise, Vector3 Noon) FindSunWay()
    {
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(SunriseDegrees));
        (float height, float level) = MathF.SinCos(float.DegreesToRadians(NoonDegrees));
        return (new Vector3(cosine, 0f, -sine), new Vector3(sine * level, height, cosine * level));
    }

    /// <summary>Gives how far the sky has turned since sunrise, in radians.</summary>
    private static float FindTurn(float hours)
    {
        return (hours - 6f) / HoursPerDay * MathF.Tau;
    }

    private static float FindHeightDegrees(Vector3 direction)
    {
        return float.RadiansToDegrees(MathF.Asin(Math.Clamp(direction.Y, -1f, 1f)));
    }

    private Vector3 FindSun(float turn)
    {
        (Vector3 sunrise, Vector3 noon) = FindSunWay();
        return Vector3.Normalize((sunrise * MathF.Cos(turn)) + (noon * MathF.Sin(turn)));
    }

    /// <summary>Gives how much of the sun is lost behind clouds that cover nearly everything.</summary>
    private float FindGrayness()
    {
        return Sky.Clouds is SkyClouds clouds
            ? SteadyNoise.Soften(Math.Clamp((clouds.Cover - 0.55f) / 0.4f, 0f, 1f)) * float.Lerp(0.5f, 1f, clouds.Thickness)
            : 0f;
    }

    private void UpdateSky(in DayColors colors, Vector3 towardSun, Quaternion turned, float seconds)
    {
        Sky.TopColor = colors.Top;
        Sky.HorizonColor = colors.Horizon;
        Sky.GroundColor = colors.Ground;
        Sky.HorizonDegrees = colors.HorizonDegrees;
        Sky.Seconds = seconds;

        if (Sky.Sun is SkySun sun)
        {
            sun.Direction = -towardSun;
            sun.Color = colors.Sun;
            sun.Glow = SunGlow * colors.SunGlow;
        }

        if (Sky.Moon is SkyMoon moon)
        {
            moon.Direction = towardSun;
            moon.Brightness = colors.MoonBrightness;
        }

        if (Sky.Stars is SkyStars stars)
        {
            stars.Brightness = StarBrightness * colors.StarShare;
            stars.Rotation = turned;
        }

        if (Sky.Clouds is SkyClouds clouds)
        {
            clouds.Color = colors.Cloud;
            clouds.ShadeColor = colors.CloudShade;
        }
    }

    private void UpdateLight(in DayColors colors, Vector3 towardSun, Vector3 axis)
    {
        float sunHeight = FindHeightDegrees(towardSun);
        bool isDay = sunHeight >= 0f;

        // Both have no light at the horizon, which is when they take turns.
        float share = SteadyNoise.Soften(Math.Min(MathF.Abs(sunHeight) / FullLightDegrees, 1f));
        float fullStrength = isDay ? SunStrength : MoonStrength * (Sky.Moon is SkyMoon moon ? MathF.Sin(moon.Phase * MathF.PI) : 0f);
        Light.Direction = isDay ? -towardSun : towardSun;
        Light.TurnAxis = axis;
        Light.Color = colors.Light;
        Light.Strength = fullStrength * share * colors.DirectShare;
        Light.AmbientColor = colors.Ambient;
        Light.AmbientStrength = AmbientStrength * colors.AmbientShare;
    }
}
