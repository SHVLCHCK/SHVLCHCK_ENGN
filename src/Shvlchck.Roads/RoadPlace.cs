// 261227_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Roads;

/// <summary>A place on the middle line of a road.</summary>
/// <param name="Distance">How far it is along the road.</param>
/// <param name="Middle">Where it is.</param>
/// <param name="Forward">The direction of driving, flat and with the length 1.</param>
/// <param name="HalfWidth">How far the road goes to each side, without its edges.</param>
public readonly record struct RoadPlace(float Distance, Vector3 Middle, Vector3 Forward, float HalfWidth)
{
    /// <summary>Gets the direction to the right side of the road, flat and with the length 1.</summary>
    public Vector3 ToRight => new(-Forward.Z, 0f, Forward.X);
}
