// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Frost that grows from the edges of the lens. The strength says how much of the picture is frozen.</summary>
/// <param name="Strength">How much of it is seen, from 0 for nothing to 1.</param>
public readonly record struct FrostOnLens(float Strength)
{
    /// <summary>Gets the color of the ice.</summary>
    public Color Color { get; init; } = new(0.82f, 0.92f, 1f);

    /// <summary>Gets how clearly the needles of the ice are seen, from 0 to 1.</summary>
    public float Needles { get; init; } = 0.7f;

    /// <summary>Gets how much the ice hides, from 0 for clear ice to 1.</summary>
    public float Thickness { get; init; } = 0.8f;

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotPart(Needles, nameof(Needles));
        NumberCheck.ThrowIfNotPart(Thickness, nameof(Thickness));
    }
}
