// 261227_code
// 261227_documentation
namespace Shvlchck.Roads;

/// <summary>Where something is, compared with a road.</summary>
/// <param name="Place">The closest place on the middle line, seen from above.</param>
/// <param name="ToRight">How far it is to the right of the middle line. Below 0, it is to the left.</param>
public readonly record struct RoadPosition(RoadPlace Place, float ToRight)
{
    /// <summary>Gets whether it is on the road itself.</summary>
    public bool IsOnRoad => MathF.Abs(ToRight) <= Place.HalfWidth;
}
