// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>The look of grass from the file of an effect, such as a meadow or a dry steppe.</summary>
/// <remarks>
/// The file does not know the ground of a game. Plant the blades with <see cref="GraphicsDevice.CreateGrassField"/>, and draw them as a
/// <see cref="Grass"/> with this <see cref="Look"/>. Give the ground the <see cref="GrassLook.GroundColor"/>.
/// </remarks>
public sealed class EffectGrass
{
    private const float LeastLength = 0.0001f;

    internal EffectGrass(EffectFile file)
    {
        GrassValues values = file.Grass!;
        GrassLook usual = new();
        Name = file.Name;
        Look = new GrassLook
        {
            RootColor = file.Colors[values.RootColor],
            TipColor = file.Colors[values.TipColor],
            DryColor = values.DryColor is string dry ? file.Colors[dry] : usual.DryColor,
            Dryness = LimitToPart(values.Dryness ?? 0f),
            Amount = LimitToPart(values.Amount ?? usual.Amount),
            Height = MathF.Max(values.Height, LeastLength),
            HeightDifference = LimitToPart(values.HeightDifference ?? usual.HeightDifference),
            Width = MathF.Max(values.Width, LeastLength),
            Softness = LimitToPart(values.Softness ?? usual.Softness),
            Lean = LimitToPart(values.Lean ?? usual.Lean),
            Shine = LimitToPart(values.Shine ?? usual.Shine),
            FullDistance = MathF.Max(values.FullDistance ?? usual.FullDistance, LeastLength),
            Reach = MathF.Max(values.Reach ?? usual.Reach, LeastLength),
        };
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets the look itself. A game can change it at any time, such as <see cref="GrassLook.Dryness"/> in summer.</summary>
    public GrassLook Look { get; }

    /// <summary>Reads the look of grass from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/meadow.json</c>.</param>
    /// <returns>The grass.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no grass.
    /// </exception>
    public static EffectGrass Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);
        return file.Grass is null ? throw EffectFamilies.CreateError(data, fileName, file) : new EffectGrass(file);
    }

    private static float LimitToPart(float value)
    {
        return Math.Clamp(value, 0f, 1f);
    }
}
