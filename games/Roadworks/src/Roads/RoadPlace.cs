// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>A place on the middle line of a road.</summary>
/// <param name="Distance">How far it is along the road.</param>
/// <param name="Middle">Where it is.</param>
/// <param name="Forward">The direction of driving, flat and with the length 1.</param>
/// <param name="HalfWidth">How far the road goes to each side, without its edges.</param>
internal readonly record struct RoadPlace(float Distance, Vector3 Middle, Vector3 Forward, float HalfWidth)
{
    /// <summary>The direction to the right side of the road, flat and with the length 1.</summary>
    public Vector3 ToRight => new(-Forward.Z, 0f, Forward.X);
}

/// <summary>Where something is, compared with a road.</summary>
/// <param name="Place">The closest place on the middle line, seen from above.</param>
/// <param name="ToRight">How far it is to the right of the middle line. Below 0, it is to the left.</param>
internal readonly record struct RoadPosition(RoadPlace Place, float ToRight)
{
    /// <summary>Whether it is on the road itself.</summary>
    public bool IsOnRoad => MathF.Abs(ToRight) <= Place.HalfWidth;
}
