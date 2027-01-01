// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>A weather from the file of an effect for a flat view: rain, snow, hail, ash or fog in several depths, also with lightning.</summary>
/// <remarks>
/// Say with <see cref="FlatWeather.SetLedges"/> of <see cref="Falling"/> where things can land. Call <see cref="Step"/> once in every step, and
/// <see cref="Draw"/> in every picture. <see cref="FindLight"/> gives the light of the world on such a day. For a world with depth, there is
/// <see cref="EffectWeather"/>.
/// </remarks>
public sealed class EffectFlatWeather
{
    private const float UsualFogHeight = 2.5f;
    private const float Least = 0.001f;

    private readonly WeatherValues values;
    private readonly EffectWeather weather;
    private readonly Color flashColor;
    private readonly bool isOnGround;

    internal EffectFlatWeather(EffectFile file, ArtStyle style)
    {
        values = file.Weather!;
        weather = new EffectWeather(file, style);
        flashColor = values.LightningColor is null ? Color.White : file.Colors[values.LightningColor];
        isOnGround = values.FogHeight is not null || values.Kind == WeatherKind.Fog;
        Falling = new FlatWeather(weather.Weather)
        {
            Look = EffectDrawer.GetPaintingLook(style),
            PicturesPerSecond = style.PicturesPerSecond ?? 0f,
            FogHeight = MathF.Max(values.FogHeight ?? UsualFogHeight, Least),
        };
        Falling.FogColor = values.HazeColor is null ? Falling.FogColor : file.Colors[values.HazeColor];
        Falling.FogLumpSize = MathF.Max(values.FogSize ?? Falling.FogLumpSize, Least);
        Falling.SnowDepth = MathF.Max(values.CoverDepth ?? Falling.SnowDepth, 0f);
        UseShare();
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name => weather.Name;

    /// <summary>Gets what falls, where it lands, and the fog. A game says there what its ground and its water are.</summary>
    public FlatWeather Falling { get; }

    /// <summary>Gets the weather itself, which knows how white the world is.</summary>
    public Weather Weather => weather.Weather;

    /// <summary>Gets the wind of the file, or null when it has none. <see cref="Step"/> lets it go on.</summary>
    public EffectWind? Wind => weather.Wind;

    /// <summary>Gets one strike of lightning, or null when the file has none. <see cref="Step"/> starts it.</summary>
    public Effect? Bolt => weather.Bolt;

    /// <summary>Gets what the weather wished for in the last step: the sound of thunder. Read it after each <see cref="Step"/>.</summary>
    public ReadOnlySpan<EffectWish> Wishes => weather.Wishes;

    /// <summary>Gets how bright lightning lights the world now, from 0 for not at all. It is part of <see cref="FindLight"/> already.</summary>
    public float FlashStrength => weather.FlashStrength;

    /// <summary>Gets or sets how high the ground is, along Y. Lightning strikes there, and fog that does not fill the view lies there.</summary>
    /// <exception cref="ArgumentException">Thrown when the value is not an ordinary number.</exception>
    public float Ground
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Ground));
            field = value;
        }
    }

    /// <summary>Gets or sets whether it is calm, so that lightning lights the world only a little.</summary>
    /// <remarks>Connect it to the same setting as <see cref="EffectPlayer.IsCalm"/>.</remarks>
    public bool IsCalm
    {
        get => weather.IsCalm;
        set => weather.IsCalm = value;
    }

    /// <summary>Gets or sets how much of the light of lightning is left while it is calm, from 0 to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float CalmShare
    {
        get => weather.CalmShare;
        set => weather.CalmShare = value;
    }

    /// <summary>Gets or sets how much of it there is, from 0 for none to 1 for what the file says. A storm can come up and go away with it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Share
    {
        get => weather.Share;
        set
        {
            weather.Share = value;
            UseShare();
        }
    }

    /// <summary>Reads a weather from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/downpour-2d.json</c>.</param>
    /// <param name="style">How the game is drawn, or null for the style that the file was made for.</param>
    /// <returns>The weather, over a world without snow.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing, has mistakes or has no weather for a flat view.</exception>
    public static EffectFlatWeather Load(GameData data, string fileName, ArtStyle? style = null)
    {
        EffectFile file = EffectReader.Read(data, fileName, style?.Name);

        if (file.Weather is null)
        {
            throw EffectFamilies.CreateError(data, fileName, file);
        }

        EffectFamilies.CheckView(data, fileName, file, EffectWorld.Flat, "a weather", nameof(EffectWeather));
        return new EffectFlatWeather(file, style ?? ArtStyle.Get(file.Style));
    }

    /// <summary>Makes the world as white at once as this weather can make it.</summary>
    public void Settle()
    {
        weather.Settle();
    }

    /// <summary>Begins where another weather is: what falls stays where it is, the world is as white, and the time of the next lightning is the same.</summary>
    /// <param name="other">The other weather.</param>
    public void ContinueFrom(EffectFlatWeather other)
    {
        ArgumentNullException.ThrowIfNull(other);
        weather.ContinueFrom(other.weather);
        Falling.ContinueFrom(other.Falling);
    }

    /// <summary>Lets time go by: things fall and land, the wind blows, snow gets higher, and lightning strikes.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    /// <param name="viewCenter">The middle of what the camera shows.</param>
    /// <param name="viewSize">How wide and high that is, in units.</param>
    /// <param name="player">
    /// What plays the strikes of lightning, or null to see only their light. Call this before <see cref="EffectPlayer.Step"/>. Both together never flash
    /// more than three times in one second.
    /// </param>
    public void Step(float stepSeconds, Vector2 viewCenter, Vector2 viewSize, EffectPlayer? player = null)
    {
        weather.StepFlat(stepSeconds, new FlatSky(viewCenter, viewSize, Ground), player);
        Falling.FogGround = isOnGround ? Ground : null;
        Falling.Step(stepSeconds, viewCenter, viewSize);
    }

    /// <summary>Gives the light of the world in this weather: gray below clouds, darker before a storm, and bright while lightning strikes.</summary>
    /// <param name="light">The light without the weather, such as <see cref="WorldEffects.LightColor"/> of the game.</param>
    /// <returns>The light to use in its place.</returns>
    public Color FindLight(Color light)
    {
        const float LeftBelowClouds = 0.85f;
        const float LeftOfDark = 0.3f;
        float clouds = (values.Clouds ?? 0f) * Share;
        float dark = (values.Darkness ?? 0f) * Share;
        float left = float.Lerp(1f, LeftBelowClouds, clouds) * float.Lerp(1f, LeftOfDark, dark);
        Color gray = weather.MakeGray(light, darkness: 0f);
        float flash = MathF.Min(FlashStrength, 1f);
        return new Color(
            float.Lerp(gray.Red * left, MathF.Max(light.Red, flashColor.Red), flash),
            float.Lerp(gray.Green * left, MathF.Max(light.Green, flashColor.Green), flash),
            float.Lerp(gray.Blue * left, MathF.Max(light.Blue, flashColor.Blue), flash),
            light.Alpha);
    }

    /// <summary>Draws what falls, the snow on the ledges and the fog. The picture needs a flat camera.</summary>
    /// <param name="frame">The picture.</param>
    public void Draw(Frame frame)
    {
        Falling.Draw(frame);
    }

    private void UseShare()
    {
        float most = values.Kind == WeatherKind.Fog ? values.Amount : values.Haze ?? 0f;
        Falling.Fog = Math.Clamp(most, 0f, 1f) * Share;
    }
}

/// <summary>What a flat camera shows, for lightning that strikes there.</summary>
internal readonly record struct FlatSky(Vector2 Center, Vector2 Size, float Ground);
