// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Glasses for the night: everything is seen in one color and with grain, and dark places are brighter.</summary>
/// <param name="Strength">How much of it is seen, from 0 for nothing to 1.</param>
public readonly record struct NightVision(float Strength)
{
    /// <summary>Gets the color of the light.</summary>
    public Color Color { get; init; } = new(0.35f, 1f, 0.45f);

    /// <summary>Gets how much grain there is, from 0 to 1.</summary>
    public float Grain { get; init; } = 0.5f;

    /// <summary>Gets how much brighter dark places get, from 0 to 1.</summary>
    public float Boost { get; init; } = 0.6f;

    /// <summary>Gets how much of the round, dark edge of the glasses is seen, from 0 to 1.</summary>
    public float Glasses { get; init; } = 1f;

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotPart(Grain, nameof(Grain));
        NumberCheck.ThrowIfNotPart(Boost, nameof(Boost));
        NumberCheck.ThrowIfNotPart(Glasses, nameof(Glasses));
    }
}
