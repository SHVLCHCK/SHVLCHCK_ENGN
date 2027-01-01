// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>A weather from the file of an effect, such as a drizzle, a blizzard or a thunderstorm.</summary>
/// <remarks>
/// Call <see cref="Step"/> once in every step, and in every picture <see cref="Use(Frame, Sky, Haze, Light)"/> right after the sky, or
/// <see cref="Use(Frame)"/> to leave the sky as it is. The world begins dry. A saved game needs only <see cref="Graphics.Weather.Wetness"/> and
/// <see cref="Graphics.Weather.SnowCover"/>.
/// </remarks>
public sealed class EffectWeather
{
    private const float Least = 0.001f;
    private const double SecondsOfMinute = 60.0;

    /// <summary>So many thunders can be on their way. The sound of a far one needs a few seconds.</summary>
    private const int MostThunders = 16;

    /// <summary>Lightning begins in the clouds, which are this high for its distance, and a little more.</summary>
    private const float HeightForDistance = 0.42f;
    private const float LeastHeight = 35f;

    /// <summary>At this distance, lightning is as wide and as bright as its file says.</summary>
    private const float UsualDistance = 200f;

    /// <summary>How much the light in the shade grows with the brightest lightning.</summary>
    private const float LightOnTheWorld = 0.9f;
    private const float LightInTheClouds = 1.7f;

    private readonly WeatherValues values;
    private readonly SkyFlash flash = new();
    private readonly Sky ownSky = new();
    private readonly SkyClouds ownClouds = new();
    private readonly Haze ownHaze = new();
    private readonly Light ownLight = new();
    private readonly Color? hazeColor;
    private readonly FlashGuard ownGuard = new();
    private readonly EffectWish[] wishes = new EffectWish[MostThunders];
    private readonly (double Second, EffectWish Wish)[] comingThunders = new (double, EffectWish)[MostThunders];
    private readonly float[] flashMoments = new float[2];
    private int thunderCount;
    private int wishCount;
    private double seconds;
    private long nextStrike;
    private LightningStrike lastStrike;
    private bool isStriking;
    private float strikeStrength;
    private FlatSky? flatSky;

    internal EffectWeather(EffectFile file, ArtStyle? style = null)
    {
        values = file.Weather!;
        Name = file.Name;
        Weather = CreateWeather(file, values);
        Bolt = values.Lightning is not null && file.Parts is not null ? new Effect(file, style ?? ArtStyle.Get(file.Style)) : null;
        hazeColor = values.HazeColor is null ? null : file.Colors[values.HazeColor];

        if (values.LightningColor is string color)
        {
            flash.Color = file.Colors[color];
        }

        if (file.Wind is not null)
        {
            Wind = new EffectWind(file);
            Weather.Wind = Wind.Wind;
        }
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets the weather itself, which knows how wet and how white the world is.</summary>
    public Weather Weather { get; }

    /// <summary>Gets the wind of the file, or null when it has none. <see cref="Step"/> lets it go on.</summary>
    /// <remarks>
    /// Give it to grass, trees, flags and water too. A game with a wind of its own sets <see cref="Graphics.Weather.Wind"/> in place of it.
    /// </remarks>
    public EffectWind? Wind { get; }

    /// <summary>Gets one strike of lightning, or null when the file has none. <see cref="Step"/> starts it.</summary>
    public Effect? Bolt { get; }

    /// <summary>Gets what the weather wished for in the last step: the sound of thunder. Read it after each <see cref="Step"/>.</summary>
    public ReadOnlySpan<EffectWish> Wishes => wishes.AsSpan(0, wishCount);

    /// <summary>Gets how bright lightning lights the world now, from 0 for not at all. It is part of the light already in <see cref="Use(Frame, Sky, Haze, Light)"/>.</summary>
    public float FlashStrength { get; private set; }

    /// <summary>Gets or sets where lightning strikes, seen from above, in degrees. 0 is right, and 90 away from the viewer.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number.</exception>
    public float LightningDegrees
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(LightningDegrees));
            field = value;
        }
    } = 90f;

    /// <summary>Gets or sets how far to both sides of <see cref="LightningDegrees"/> it strikes, in degrees. 180 is all around.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float LightningSpread
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(LightningSpread));
            field = value;
        }
    } = 180f;

    /// <summary>Gets or sets whether it is calm, so that lightning lights the world only a little.</summary>
    /// <remarks>Connect it to the same setting as <see cref="EffectPlayer.IsCalm"/>.</remarks>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets how much of the light of lightning is left while it is calm, from 0 to 1.</summary>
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

    /// <summary>Gets or sets how much of it there is, from 0 for none to 1 for what the file says. A storm can come up and go away with it.</summary>
    /// <remarks>
    /// It changes what falls, the sky, the haze and the wind. How wet and how white the world is follows slowly. Below a half, no lightning strikes.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Share
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Share));
            field = value;
            Weather.Amount = FindFalling(values) * value;

            if (Wind is not null)
            {
                Wind.Share = value;
            }
        }
    } = 1f;

    /// <summary>Reads a weather from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/thunderstorm.json</c>.</param>
    /// <returns>The weather, over a dry world.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or has no weather.
    /// </exception>
    public static EffectWeather Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);

        if (file.Weather is null)
        {
            throw EffectFamilies.CreateError(data, fileName, file);
        }

        EffectFamilies.CheckView(data, fileName, file, EffectWorld.Space, "a weather", nameof(EffectFlatWeather));
        return new EffectWeather(file);
    }

    /// <summary>Makes the world as wet and as white at once as this weather can make it.</summary>
    public void Settle()
    {
        Weather.Wetness = Weather.FindWetnessInTheEnd();
        Weather.SnowCover = Weather.FindCoverInTheEnd();
    }

    /// <summary>
    /// Begins where another weather is: the world is as wet and as white, and the time of the next lightning is the same. A game can let one weather
    /// become another with it.
    /// </summary>
    /// <param name="other">The other weather.</param>
    public void ContinueFrom(EffectWeather other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Weather.ContinueFrom(other.Weather);
        seconds = other.seconds;
        nextStrike = other.values.Lightning == values.Lightning ? other.nextStrike : FindNextStrike();
        lastStrike = other.lastStrike;
        isStriking = other.isStriking;
        strikeStrength = other.strikeStrength;
        flash.Toward = other.flash.Toward;
        FlashStrength = other.FlashStrength;
    }

    /// <summary>Lets time go by: things fall, the wind blows, the world changes, and lightning strikes.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    /// <param name="viewer">Where the camera is. Lightning strikes around it.</param>
    /// <param name="player">
    /// What plays the strikes of lightning, or null to see only their light. Call this before <see cref="EffectPlayer.Step"/>. Both together never flash
    /// more than three times in one second.
    /// </param>
    public void Step(float stepSeconds, Vector3 viewer = default, EffectPlayer? player = null)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        NumberCheck.ThrowIfNotFinite(viewer, nameof(viewer));
        Wind?.Step(stepSeconds);
        Weather.Step(stepSeconds);
        ownGuard.Step(stepSeconds);
        seconds += stepSeconds;
        wishCount = 0;
        SendThunder();
        StrikeWhenItIsTime(viewer, player);
        FlashStrength = FindFlash();
    }

    /// <summary>Lets it fall in a picture, and makes the world wet and white. The sky, the haze and the light stay as they are.</summary>
    /// <param name="frame">The picture.</param>
    public void Use(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        frame.UseWeather(Weather);
    }

    /// <summary>Does the same, and changes the sky, the haze and the light as the file says. Call it after those were given to the picture.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="sky">The sky of the picture, such as <see cref="EffectSky.Sky"/>. This changes a copy.</param>
    /// <param name="haze">The haze of the picture.</param>
    /// <param name="light">The light of the picture.</param>
    public void Use(Frame frame, Sky sky, Haze haze, Light light)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(sky);
        ArgumentNullException.ThrowIfNull(haze);
        ArgumentNullException.ThrowIfNull(light);
        Use(frame);

        if (values.ChangesSky || FlashStrength > 0f)
        {
            ChangeSky(sky);
            ChangeLight(light);
            frame.UseSky(ownSky);
            frame.UseLight(ownLight);
        }

        if (values.Haze is float most)
        {
            ChangeHaze(haze, most);
            frame.UseHaze(ownHaze);
        }
    }

    /// <summary>Does the same for a flat view, in which lightning strikes from the top of the picture to the ground.</summary>
    internal void StepFlat(float stepSeconds, in FlatSky sky, EffectPlayer? player)
    {
        flatSky = sky;
        Step(stepSeconds, new Vector3(sky.Center, 0f), player);
    }

    /// <summary>Gives how much falls. Fog falls nowhere.</summary>
    private static float FindFalling(WeatherValues values)
    {
        return values.Kind == WeatherKind.Fog ? 0f : Math.Clamp(values.Amount, 0f, 1f);
    }

    private static Weather CreateWeather(EffectFile file, WeatherValues values)
    {
        Weather weather = new()
        {
            Kind = values.Kind == WeatherKind.Fog ? FallingKind.Rain : (FallingKind)values.Kind,
            Amount = FindFalling(values),
            Size = MathF.Max(values.DropSize ?? 1f, Least),
            FallSpeed = MathF.Max(values.FallSpeed ?? 1f, Least),
            Sway = values.Sway ?? 1f,
            Glow = Math.Clamp(values.Glow ?? 0f, 0f, 1f),
            Color = values.Color is null ? null : file.Colors[values.Color],
            MostWetness = Math.Clamp(values.Wetness ?? 1f, 0f, 1f),
            MostCover = Math.Clamp(values.Cover ?? 1f, 0f, 1f),
        };
        weather.Puddles = Math.Clamp(values.Puddles ?? weather.Puddles, 0f, 1f);
        weather.SnowColor = values.CoverColor is null ? weather.SnowColor : file.Colors[values.CoverColor];
        weather.SecondsToWet = MathF.Max(values.SecondsToChange ?? 30f, Least);
        weather.SecondsToCover = weather.SecondsToWet;
        weather.SecondsToDry = MathF.Max(values.SecondsToEnd ?? 120f, Least);
        weather.SecondsToMelt = weather.SecondsToDry;
        return weather;
    }

    /// <summary>Gives the first strike that has not come yet.</summary>
    private long FindNextStrike()
    {
        return values.Lightning is > Least ? (long)Math.Floor(seconds / (SecondsOfMinute / values.Lightning.Value)) + 1 : 0;
    }

    private void SendThunder()
    {
        int left = 0;

        for (int index = 0; index < thunderCount; index++)
        {
            if (comingThunders[index].Second <= seconds)
            {
                wishes[wishCount] = comingThunders[index].Wish;
                wishCount++;
            }
            else
            {
                comingThunders[left] = comingThunders[index];
                left++;
            }
        }

        thunderCount = left;
    }

    private void StrikeWhenItIsTime(Vector3 viewer, EffectPlayer? player)
    {
        if (values.Lightning is not > Least)
        {
            return;
        }

        LightningStrike strike = LightningPlan.Find(nextStrike, SecondsOfMinute / values.Lightning.Value);

        if (seconds < strike.Second)
        {
            return;
        }

        nextStrike++;

        if (Share < 0.5f)
        {
            return;
        }

        flashMoments[1] = LightningPlan.SecondsToSecondFlash;
        ReadOnlySpan<float> moments = flashMoments.AsSpan(0, strike.FlashesTwice ? 2 : 1);

        if ((player?.Flashes ?? ownGuard).TryBegin(moments))
        {
            Strike(strike, viewer, player);
        }
    }

    private void Strike(in LightningStrike strike, Vector3 viewer, EffectPlayer? player)
    {
        float near = values.LightningNear ?? 90f;
        float distance = float.Lerp(near, MathF.Max(values.LightningFar ?? 500f, near), strike.Distance);
        Vector3 way = LightningPlan.FindWay(LightningDegrees + (((2f * strike.Direction) - 1f) * LightningSpread));
        Vector3 ground = viewer + (way * distance);
        Vector3 cloud = ground + new Vector3(0f, LeastHeight + (distance * HeightForDistance), 0f);
        float boltSize = distance / UsualDistance;

        if (flatSky is FlatSky sky)
        {
            // Far lightning is smaller here too, and it stays inside of the picture.
            const float PartOfView = 0.8f;
            float along = sky.Center.X + ((strike.Direction - 0.5f) * PartOfView * sky.Size.X);
            ground = new Vector3(along, sky.Ground, 0f);
            cloud = new Vector3(along + ((strike.Distance - 0.5f) * 0.2f * sky.Size.X), sky.Center.Y + (sky.Size.Y * 0.55f), 0f);
            boltSize = 1f;
        }

        float weaker = MathF.Sqrt(UsualDistance / MathF.Max(distance, UsualDistance / 2f));
        isStriking = true;
        lastStrike = strike with { Second = seconds };
        strikeStrength = (values.LightningLight ?? 1f) * weaker;
        flash.Toward = cloud - viewer;

        if (Bolt is not null && player is not null)
        {
            PlayingEffect bolt = player.Start(Bolt, cloud, strike.Chance);
            bolt.ReachTo(ground);
            bolt.Adjust(size: boltSize);
        }

        if (values.Thunder is string file && thunderCount < MostThunders)
        {
            EffectWish thunder = new(EffectWishKind.Sound)
            {
                File = file,
                Volume = MathF.Min(weaker, 1f),
                Pitch = 1f,
                Distance = distance,
                Place = ground,
            };
            comingThunders[thunderCount] = (seconds + (distance / LightningPlan.SpeedOfSound), thunder);
            thunderCount++;
        }
    }

    private float FindFlash()
    {
        const float TooDarkToSee = 0.01f;

        if (!isStriking)
        {
            return 0f;
        }

        float sinceThen = (float)(seconds - lastStrike.Second);
        float brightness = LightningPlan.FindBrightness(lastStrike, sinceThen);
        isStriking = brightness > TooDarkToSee || sinceThen < LightningPlan.SecondsToSecondFlash;
        return brightness > TooDarkToSee ? brightness * strikeStrength * (IsCalm ? CalmShare : 1f) : 0f;
    }

    private void ChangeSky(Sky sky)
    {
        ownSky.TopColor = MakeGray(sky.TopColor);
        ownSky.HorizonColor = MakeGray(sky.HorizonColor);
        ownSky.GroundColor = MakeGray(sky.GroundColor);
        ownSky.HorizonDegrees = sky.HorizonDegrees;
        ownSky.Sun = sky.Sun;
        ownSky.Moon = sky.Moon;
        ownSky.Stars = sky.Stars;
        ownSky.NorthernLights = sky.NorthernLights;
        ownSky.ShootingStars = sky.ShootingStars;
        ownSky.Rainbow = sky.Rainbow;
        ownSky.Seconds = sky.Seconds;
        ownSky.Clouds = sky.Clouds;
        ownSky.Flash = flash;
        flash.Strength = FlashStrength * LightInTheClouds;

        if (values.Clouds is float cover)
        {
            CopyClouds(sky.Clouds, cover * Share);
            ownSky.Clouds = ownClouds;
        }
    }

    /// <summary>Clouds come up over a sky that has none, or fewer.</summary>
    private void CopyClouds(SkyClouds? clouds, float leastCover)
    {
        const float ThicknessOfRainClouds = 0.85f;
        Color white = clouds?.Color ?? Color.White;
        ownClouds.Cover = MathF.Min(MathF.Max(clouds?.Cover ?? 0f, leastCover), 1f);
        ownClouds.Color = MakeGray(white);

        if (clouds is not null)
        {
            ownClouds.ShadeColor = MakeGray(clouds.ShadeColor);
            ownClouds.Size = clouds.Size;
            ownClouds.Softness = clouds.Softness;
            ownClouds.Speed = clouds.Speed;
            ownClouds.WindDegrees = clouds.WindDegrees;
        }
        else
        {
            ownClouds.ShadeColor = MakeGray(new Color(0.68f, 0.73f, 0.8f));
        }

        float thickness = clouds?.Thickness ?? ThicknessOfRainClouds;
        ownClouds.Thickness = MathF.Max(thickness, float.Lerp(thickness, ThicknessOfRainClouds, Share));
    }

    private void ChangeLight(Light light)
    {
        float cover = (values.Clouds ?? 0f) * Share;
        float dark = (values.Darkness ?? 0f) * Share;
        ownLight.Direction = light.Direction;
        ownLight.HasShadows = light.HasShadows;
        ownLight.ShadowDistance = light.ShadowDistance;
        ownLight.TurnAxis = light.TurnAxis;
        ownLight.Color = MakeGray(light.Color, darkness: 0f);

        // Clouds hide the sun, and the light then comes from all of the sky.
        ownLight.Strength = light.Strength * (1f - (0.75f * cover)) * (1f - (0.9f * dark));
        ownLight.AmbientColor = MakeGray(light.AmbientColor, darkness: 0f);
        ownLight.AmbientStrength = (light.AmbientStrength * (1f + (0.25f * cover)) * (1f - (0.72f * dark))) + (FlashStrength * LightOnTheWorld);
    }

    private void ChangeHaze(Haze haze, float most)
    {
        ownHaze.MostHaze = MathF.Max(haze.MostHaze, Math.Clamp(most, 0f, 1f) * Share);
        ownHaze.StartDistance = float.Lerp(haze.StartDistance, values.HazeStart ?? 0f, Share);
        ownHaze.HalfDistance = MathF.Max(float.Lerp(haze.HalfDistance, MathF.Min(values.HazeHalf ?? 40f, haze.HalfDistance), Share), Least);
        ownHaze.Color = hazeColor ?? (haze.Color is Color color ? MakeGray(color) : null);
    }

    private Color MakeGray(Color color)
    {
        return MakeGray(color, values.Darkness ?? 0f);
    }

    /// <summary>Takes a part of the color away, as clouds do, and makes it darker.</summary>
    internal Color MakeGray(Color color, float darkness)
    {
        const float LeftOfColor = 0.25f;
        float gray = (color.Red * 0.3f) + (color.Green * 0.55f) + (color.Blue * 0.15f);
        float share = (values.Clouds ?? 0f) * Share * (1f - LeftOfColor);
        float bright = 1f - (0.8f * darkness * Share);
        return new Color(
            float.Lerp(color.Red, gray, share) * bright,
            float.Lerp(color.Green, gray, share) * bright,
            float.Lerp(color.Blue, gray * 1.05f, share) * bright,
            color.Alpha);
    }
}
