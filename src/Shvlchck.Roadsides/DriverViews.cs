// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Roads;

namespace Shvlchck.Roadsides;

/// <summary>What drivers must always see: the next part of the road, from everywhere on it. Nothing beside the road may be in between.</summary>
internal sealed class DriverViews
{
    /// <summary>Drivers look from a place every few meters along the road.</summary>
    private const float LookGap = 6f;

    /// <summary>A camera behind a car is about this high above the road, and has to see almost down to the road.</summary>
    private const float EyeHeight = 2f;
    private const float SeenHeight = 0.3f;

    /// <summary>How close to the edges of the road the eyes and the seen places are, where 1 is at the edge.</summary>
    private const float SideShare = 0.8f;

    /// <summary>How far ahead the road has to be seen, in meters. That is about two seconds for a fast car.</summary>
    private static readonly float[] WaysAhead = [15f, 25f, 35f, 45f, 55f];

    private readonly List<(Vector3 Eye, Vector3 Way)> views = [];

    public DriverViews(RoadLine line)
    {
        for (float distance = 0f; distance < line.Length; distance += LookGap)
        {
            foreach (float ahead in WaysAhead)
            {
                AddViews(line.GetPlace(distance), line.GetPlace(distance + ahead));
            }
        }
    }

    /// <summary>Whether a round thing is in at least one of the views.</summary>
    public bool IsHiddenBy(Vector3 foot, float radius, float height)
    {
        foreach ((Vector3 eye, Vector3 way) in views)
        {
            // The place of the view that comes closest to the thing, seen from above.
            Vector2 flatWay = new(way.X, way.Z);
            Vector2 toThing = new(foot.X - eye.X, foot.Z - eye.Z);
            float share = Math.Clamp(Vector2.Dot(toThing, flatWay) / flatWay.LengthSquared(), 0f, 1f);

            if ((toThing - (flatWay * share)).LengthSquared() < radius * radius && eye.Y + (way.Y * share) < foot.Y + height)
            {
                return true;
            }
        }

        return false;
    }

    private void AddViews(RoadPlace from, RoadPlace to)
    {
        foreach (float side in (ReadOnlySpan<float>)[-SideShare, SideShare])
        {
            Vector3 eye = from.Middle + (from.ToRight * from.HalfWidth * side) + (Vector3.UnitY * EyeHeight);
            Vector3 seen = to.Middle + (to.ToRight * to.HalfWidth * side) + (Vector3.UnitY * SeenHeight);
            views.Add((eye, seen - eye));
        }
    }
}
