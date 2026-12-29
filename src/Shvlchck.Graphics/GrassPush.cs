// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>Something that goes through <see cref="Grass"/> and pushes the blades aside, such as a ball or a foot.</summary>
/// <param name="Position">Where its middle is. When it is higher above the ground than the grass, it pushes nothing.</param>
/// <param name="Radius">How large it is, in units.</param>
public readonly record struct GrassPush(Vector3 Position, float Radius)
{
    /// <summary>Gets how far the blades bend, from 0 for not at all to 1 for flat on the ground.</summary>
    /// <remarks>Less than 1 is for where something was a moment ago, so that the blades come up again behind it.</remarks>
    public float Strength { get; init; } = 1f;

    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotAboveZero(Radius, nameof(Radius));
        NumberCheck.ThrowIfNotPart(Strength, nameof(Strength));
    }
}
