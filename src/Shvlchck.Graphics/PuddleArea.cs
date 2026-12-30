// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>A flat and level piece of ground whose puddles mirror the world itself, for <see cref="Weather.MirrorArea"/>.</summary>
/// <param name="From">Its smallest X and Z.</param>
/// <param name="To">Its largest X and Z.</param>
/// <param name="Height">Its Y, which has to be the same everywhere.</param>
public readonly record struct PuddleArea(Vector2 From, Vector2 To, float Height)
{
    /// <exception cref="ArgumentException">Thrown when a number is not an ordinary one, or when the area has no size.</exception>
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotFinite(From, nameof(From));
        NumberCheck.ThrowIfNotFinite(To, nameof(To));
        NumberCheck.ThrowIfNotFinite(Height, nameof(Height));

        if (To.X <= From.X || To.Y <= From.Y)
        {
            throw new ArgumentException($"The area goes from {From} to {To}, so it has no size. From has the smaller X and Z.");
        }
    }
}
