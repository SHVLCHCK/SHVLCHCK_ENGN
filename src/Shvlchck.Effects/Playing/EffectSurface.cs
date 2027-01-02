// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>A material from the file of an effect, such as gold, glass or a lawn. Many things can wear it.</summary>
/// <remarks>
/// Give <see cref="Material"/> to <see cref="MeshInstance.Material"/>. Call <see cref="Step"/> once in every step when it is lava, because only
/// that moves. Things mirror more than the sky only after <see cref="Frame.UseSurroundings"/>.
/// </remarks>
public sealed class EffectSurface
{
    private const float Least = 0.001f;
    private const float MostBending = 3f;
    private const float MostGlow = 1000f;

    private readonly float flowSpeed;
    private double seconds;

    internal EffectSurface(EffectFile file)
    {
        MaterialValues values = file.Material!;
        Material usual = new();
        float strength = file.Strength ?? 1f;
        Name = file.Name;
        flowSpeed = (values.FlowSpeed ?? 1f) * (file.Speed ?? 1f);
        Material = new Material
        {
            Color = file.Colors[values.Color],
            Roughness = LimitToPart(values.Roughness),
            Metalness = LimitToPart(values.Metalness ?? usual.Metalness),
            Coat = LimitToPart(values.Coat ?? usual.Coat),
            Pattern = values.Pattern is SurfacePattern pattern ? FindPattern(pattern) : MaterialPattern.Plain,
            PatternColor = values.PatternColor is null ? usual.PatternColor : file.Colors[values.PatternColor],
            PatternStrength = LimitToPart((values.PatternStrength ?? usual.PatternStrength) * strength),
            PatternSize = MathF.Max((values.PatternSize ?? usual.PatternSize) * (file.Size ?? 1f), Least),
            Bumps = MathF.Max((values.Bumps ?? usual.Bumps) * strength, 0f),
            Wetness = LimitToPart(values.Wetness ?? usual.Wetness),
            GlowColor = values.GlowColor is null ? usual.GlowColor : file.Colors[values.GlowColor],
            GlowStrength = Math.Clamp(values.GlowStrength ?? usual.GlowStrength, 0f, MostGlow),
            Clearness = LimitToPart(values.Clearness ?? usual.Clearness),
            Thickness = MathF.Max(values.Thickness ?? usual.Thickness, Least),
            Bending = Math.Clamp(values.Bending ?? usual.Bending, 0f, MostBending),
            IsPatternInWorld = file.Spot == EffectSpot.Floor,
        };
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>
    /// Gets the material itself. A game can change it at any time, such as <see cref="Material.Wetness"/> when it rains. Without that, it stays as
    /// the file says.
    /// </summary>
    /// <remarks>When the file is for the floor, its pattern stays in its place in the world, and goes on from one piece to the next.</remarks>
    public Material Material { get; }

    /// <summary>Gets for how many seconds lava has moved. A slow one has fewer than went by.</summary>
    public double Seconds => seconds;

    /// <summary>Reads a material from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/gold.json</c>.</param>
    /// <returns>The material.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no material.
    /// </exception>
    public static EffectSurface Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);
        return file.Material is null ? throw EffectFamilies.CreateError(data, fileName, file) : new EffectSurface(file);
    }

    /// <summary>Lets time go by, which moves lava. Everything else stays as it is.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        GoTo(seconds + (stepSeconds * flowSpeed));
    }

    /// <summary>Goes to a moment at once, such as after a saved game.</summary>
    /// <param name="moment">For how many seconds lava has moved.</param>
    public void GoTo(double moment)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(moment);
        seconds = moment;
        Material.Seconds = (float)moment;
    }

    /// <summary>Finds the pattern of the engine. The command that checks files does not know the engine, so the file has names of its own.</summary>
    internal static MaterialPattern FindPattern(SurfacePattern pattern)
    {
        return pattern switch
        {
            SurfacePattern.Wood => MaterialPattern.Wood,
            SurfacePattern.Scratches => MaterialPattern.Scratches,
            SurfacePattern.Brushed => MaterialPattern.Brushed,
            SurfacePattern.Stone => MaterialPattern.Stone,
            SurfacePattern.Cracks => MaterialPattern.Cracks,
            SurfacePattern.Gravel => MaterialPattern.Gravel,
            SurfacePattern.Grass => MaterialPattern.Grass,
            SurfacePattern.Paving => MaterialPattern.Paving,
            SurfacePattern.Soil => MaterialPattern.Soil,
            _ => MaterialPattern.Lava,
        };
    }

    private static float LimitToPart(float value)
    {
        return Math.Clamp(value, 0f, 1f);
    }
}
