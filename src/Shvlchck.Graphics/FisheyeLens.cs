// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>A very wide lens. The middle of the picture looks larger, and its edge is squeezed.</summary>
/// <remarks>The corners stay in their places, so nothing outside of the picture is ever seen.</remarks>
/// <param name="Strength">How much of it is seen, from 0 for nothing to 1.</param>
public readonly record struct FisheyeLens(float Strength)
{    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
    }
}
