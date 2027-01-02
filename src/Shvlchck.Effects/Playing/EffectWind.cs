// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>A wind from the file of an effect, such as a light breeze or a sandstorm.</summary>
/// <remarks>
/// Call <see cref="Step"/> once in every step, before everything that moves in the wind. Give <see cref="Wind"/> to grass, trees, flags, water,
/// clouds and <see cref="EffectPlayer.UseWind(Wind)"/>, and <see cref="Haze"/> to <see cref="Frame.UseHaze"/>. When the file has parts too, such
/// as flying sand, read them with <see cref="Effect.Load"/> from the same file.
/// </remarks>
public sealed class EffectWind
{
    private const float LeastLength = 0.001f;
    private readonly float speed;
    private readonly float mostHaze;

    internal EffectWind(EffectFile file)
    {
        WindValues values = file.Wind!;
        Wind = new Wind();
        Name = file.Name;
        speed = values.Speed;
        Wind.Speed = speed;
        Wind.Degrees = values.Degrees ?? 0f;
        Wind.Gusts = Math.Clamp(values.Gusts ?? Wind.Gusts, 0f, 1f);
        Wind.GustSize = MathF.Max(values.GustSize ?? Wind.GustSize, LeastLength);

        if (values is { Haze: float haze, HazeColor: string color })
        {
            const float UsualHalf = 10f;
            mostHaze = Math.Clamp(haze, 0f, 1f);
            Haze = new Haze
            {
                Color = file.Colors[color],
                StartDistance = values.HazeStart ?? 0f,
                HalfDistance = MathF.Max(values.HazeHalf ?? UsualHalf, LeastLength),
                MostHaze = mostHaze,
            };
        }
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets the wind itself. A game can turn it slowly with <see cref="Wind.Degrees"/>.</summary>
    public Wind Wind { get; }

    /// <summary>Gets the dust that hides what is far away, or null when the wind carries none.</summary>
    public Haze? Haze { get; }

    /// <summary>Gets or sets how much of it there is, from 0 for no wind to 1 for what the file says. A storm can come up slowly with it.</summary>
    /// <remarks>It sets <see cref="Wind.Speed"/>, and how much the dust hides.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float Share
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Share));
            field = value;
            Wind.Speed = speed * value;

            if (Haze is not null)
            {
                Haze.MostHaze = mostHaze * value;
            }
        }
    } = 1f;

    /// <summary>Reads a wind from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/storm.json</c>.</param>
    /// <returns>The wind.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or has no wind.
    /// </exception>
    public static EffectWind Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);
        return file.Wind is null ? throw EffectFamilies.CreateError(data, fileName, file) : new EffectWind(file);
    }

    /// <summary>Lets time go by. The gusts travel on.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        Wind.Step(stepSeconds);
    }
}
