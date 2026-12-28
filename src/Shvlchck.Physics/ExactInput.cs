// 261228_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Physics;

/// <summary>Turns what a game gives into the exact numbers of the physics, and refuses what makes no sense before it can spread.</summary>
internal static class ExactInput
{
    public static PreciseVector ToExact(Vector3 value, string name)
    {
        NumberCheck.ThrowIfNotFinite(value, name);
        return PreciseVector.From(value);
    }

    /// <returns>The same direction with a length of 1.</returns>
    public static PreciseVector ToExactDirection(Vector3 value, string name)
    {
        PreciseVector direction = ToExact(value, name);

        if (direction.LengthSquared == 0.0)
        {
            throw new ArgumentException($"{name} is 0, so it points nowhere. Give a direction of any length above 0.", name);
        }

        return direction.Normalize();
    }
}
