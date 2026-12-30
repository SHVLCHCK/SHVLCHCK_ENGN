// 261229_code
// 261229_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Danger that creeps in from the edges, such as when a player has little life left.</summary>
/// <param name="Strength">How much of it is seen, from 0 for nothing to 1.</param>
public readonly record struct DangerAtEdges(float Strength)
{
    /// <summary>Gets the color.</summary>
    public Color Color { get; init; } = new(0.75f, 0.03f, 0.05f);

    /// <summary>Gets how far it reaches into the picture, from 0 to 1.</summary>
    public float Reach { get; init; } = 0.5f;

    /// <summary>Gets how ragged its border is, from 0 to 1.</summary>
    public float Roughness { get; init; } = 0.6f;

    /// <summary>Gets how many times in one second it beats like a heart, from 0 to 2.</summary>
    public float Beats { get; init; } = 1f;

    /// <summary>Gets how strong the beat is, from 0 for none to 1.</summary>
    public float BeatStrength { get; init; } = 0.6f;

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotPart(Reach, nameof(Reach));
        NumberCheck.ThrowIfNotPart(Roughness, nameof(Roughness));
        NumberCheck.ThrowIfOutside(Beats, 0f, 2f, nameof(Beats));
        NumberCheck.ThrowIfNotPart(BeatStrength, nameof(BeatStrength));
    }
}
