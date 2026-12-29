// 261227_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Roads;

/// <summary>An invisible gate across a road that notices what drives through it.</summary>
/// <param name="Place">Where on the road it is.</param>
/// <param name="Reach">How far it goes to each side of the middle line.</param>
public readonly record struct RoadGate(RoadPlace Place, float Reach)
{
    /// <summary>How far above and below the road the gate still counts, in meters.</summary>
    private const float HeightReach = 20f;

    /// <summary>Creates gates that are evenly spaced along a road.</summary>
    /// <param name="line">The road.</param>
    /// <param name="firstDistance">Where the first one is.</param>
    /// <param name="count">How many there are.</param>
    /// <param name="reachBeside">How far they reach beyond the road on each side.</param>
    /// <returns>The gates in the direction of driving. Something that goes through all of them in order has driven a lap.</returns>
    /// <exception cref="ArgumentNullException">Thrown when there is no road.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there are fewer than one gate.</exception>
    public static IReadOnlyList<RoadGate> CreateEvenly(RoadLine line, float firstDistance, int count, float reachBeside)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        return
        [
            .. Enumerable.Range(0, count).Select(index => line.GetPlace(firstDistance + (index * line.Length / count)))
                .Select(place => new RoadGate(place, place.HalfWidth + reachBeside)),
        ];
    }

    /// <summary>Says whether something went through the gate in the direction of driving.</summary>
    /// <param name="before">Where it was before the step.</param>
    /// <param name="after">Where it is after the step.</param>
    /// <param name="share">When in the step it was in the gate, from 0 at its beginning to 1 at its end.</param>
    public bool IsCrossed(Vector3 before, Vector3 after, out float share)
    {
        float wayBefore = Vector3.Dot(before - Place.Middle, Place.Forward);
        float wayAfter = Vector3.Dot(after - Place.Middle, Place.Forward);
        share = 0f;

        if (wayBefore >= 0f || wayAfter < 0f)
        {
            return false;
        }

        share = wayBefore / (wayBefore - wayAfter);
        Vector3 crossing = Vector3.Lerp(before, after, share) - Place.Middle;
        return MathF.Abs(Vector3.Dot(crossing, Place.ToRight)) <= Reach && MathF.Abs(crossing.Y) <= HeightReach;
    }
}
