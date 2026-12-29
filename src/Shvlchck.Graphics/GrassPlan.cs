// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>Says how to put blades of grass on the ground. Use it with <see cref="GraphicsDevice.CreateGrassField"/>.</summary>
public sealed record GrassPlan
{
    /// <summary>Gets how many blades there are on each square unit of the ground. In meters, 100 is thin and 400 thick.</summary>
    public float BladesPerUnit { get; init; } = 200f;

    /// <summary>Gets the number that chooses all chances. The same number always gives the same meadow.</summary>
    public int Chance { get; init; } = 1;

    /// <summary>Gets the steepest ground on which grass grows, in degrees. 0 is level, and 90 a wall.</summary>
    public float SteepestDegrees { get; init; } = 50f;

    /// <summary>Gets what says how much grass grows at a place, from 0 for none to 1 for all of it. Null is grass everywhere.</summary>
    /// <remarks>It is for ways, rocks and bare places. It is asked once for each blade while the field is made.</remarks>
    public Func<Vector3, float>? FindAmount { get; init; }

    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    internal void ThrowIfImpossible()
    {
        NumberCheck.ThrowIfNotAboveZero(BladesPerUnit, nameof(BladesPerUnit));
        NumberCheck.ThrowIfOutside(SteepestDegrees, 0f, 90f, nameof(SteepestDegrees));
    }
}
