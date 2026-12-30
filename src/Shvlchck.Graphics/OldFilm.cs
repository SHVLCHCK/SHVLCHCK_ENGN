// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>An old film: one color, grain, scratches, dust and a dark edge.</summary>
/// <param name="Strength">How much of it is seen, from 0 for nothing to 1.</param>
public readonly record struct OldFilm(float Strength)
{
    /// <summary>Gets the color of the film. White is black and white.</summary>
    public Color Color { get; init; } = new(1f, 0.86f, 0.66f);

    /// <summary>Gets how much grain there is, from 0 to 1.</summary>
    public float Grain { get; init; } = 0.5f;

    /// <summary>Gets how many scratches and how much dust there are, from 0 to 1.</summary>
    public float Scratches { get; init; } = 0.5f;

    /// <summary>Gets how unsteady the picture and its light are, from 0 to 1. It never flashes.</summary>
    public float Unrest { get; init; } = 0.5f;

    /// <summary>Gets how dark the edge of the picture is, from 0 to 1.</summary>
    public float DarkEdge { get; init; } = 0.5f;

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotPart(Grain, nameof(Grain));
        NumberCheck.ThrowIfNotPart(Scratches, nameof(Scratches));
        NumberCheck.ThrowIfNotPart(Unrest, nameof(Unrest));
        NumberCheck.ThrowIfNotPart(DarkEdge, nameof(DarkEdge));
    }
}
