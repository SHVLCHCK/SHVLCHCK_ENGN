// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>Red and blue come a little apart, as with a cheap lens.</summary>
/// <param name="Strength">How much of it is seen, from 0 for nothing to 1.</param>
public readonly record struct ColorFringes(float Strength)
{
    /// <summary>Gets how much of it is also seen near the middle of the picture, from 0 for only at the edge to 1.</summary>
    public float InMiddle { get; init; } = 0f;

    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
        NumberCheck.ThrowIfNotPart(InMiddle, nameof(InMiddle));
    }
}
