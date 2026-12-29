// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>How far something bends in the wind that stands on the ground, such as a tree. Use it with <see cref="CopiedMesh.Sway"/>.</summary>
/// <remarks>
/// It bends like a rod: hardly at all near the ground, and more the higher up. A trunk and its leaves are two meshes with the same root. Give
/// both the same height and bend, so that they stay together, and only the leaves a <see cref="Flutter"/>.
/// </remarks>
/// <param name="Height">How high it is above its root, in units. A copy that is larger is also higher.</param>
/// <param name="Bend">How far its top leans in a strong wind, in degrees. About 6 is right for a thick tree, 15 for a thin one and 25 for a bush.</param>
public readonly record struct Sway(float Height, float Bend)
{
    /// <summary>The most that something can lean, in degrees.</summary>
    public const float MostBend = 80f;

    /// <summary>Gets how far leaves tremble, in units. 0 is right for wood.</summary>
    public float Flutter { get; init; }

    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotAboveZero(Height, nameof(Height));
        NumberCheck.ThrowIfOutside(Bend, 0f, MostBend, nameof(Bend));
        NumberCheck.ThrowIfBelowZero(Flutter, nameof(Flutter));
    }
}
