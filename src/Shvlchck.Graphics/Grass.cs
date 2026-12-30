// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>Grass on a piece of ground, blade by blade. Draw it with <see cref="Frame.Draw(in Grass, ReadOnlySpan{GrassPush})"/>.</summary>
/// <remarks>
/// It draws no ground. Give yours the <see cref="GrassLook.GroundColor"/>, so that nobody sees where the grass ends. It is always solid, takes the
/// light, the shadows and the haze, and mirrors in water.
/// </remarks>
/// <param name="Field">Where the blades stand.</param>
/// <param name="Look">What they look like.</param>
public readonly record struct Grass(GrassField Field, GrassLook Look)
{
    /// <summary>The most things that can push the grass aside at once.</summary>
    public const int MostPushes = 8;

    /// <summary>Gets the wind that bends it, or null for none.</summary>
    public Wind? Wind { get; init; }

    /// <summary>Gets whether the blades throw a shadow on each other and on the ground. It costs about as much again as the grass itself.</summary>
    public bool ThrowsShadow { get; init; }

    /// <summary>Gets the draw layer. A higher layer always covers a lower one, whatever their positions are.</summary>
    public int Layer { get; init; }
}
