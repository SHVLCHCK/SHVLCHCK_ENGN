// 270101_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Roads;

/// <summary>The middle line of a closed road, smoothed: straights with a part of a circle at each point.</summary>
/// <remarks>
/// Because every part is a straight or a circle, the place at any distance follows from a calculation and not from a table, and
/// pieces of the same length come out exactly evenly spaced.
/// </remarks>
public sealed class RoadLine
{
    private const int LooksForNearest = 3;

    private readonly RoadCorner[] corners;
    private readonly double[] cornerStarts;
    private readonly ClosedCurve heights;
    private readonly ClosedCurve widths;
    private readonly RoadPlace[] places;

    /// <param name="points">The points. <see cref="RoadChecks"/> has found no mistake in them.</param>
    /// <param name="pieceLength">About how far apart the <see cref="Places"/> are.</param>
    internal RoadLine(IReadOnlyList<RoadPoint> points, float pieceLength)
    {
        corners = CreateCorners(points);
        cornerStarts = new double[corners.Length];
        double length = 0.0;

        for (int index = 0; index < corners.Length; index++)
        {
            RoadCorner corner = corners[index];
            RoadCorner next = corners[(index + 1) % corners.Length];
            double wayToNext = (GetFlatPlace(points, index + 1) - GetFlatPlace(points, index)).Length;
            cornerStarts[index] = length;
            length += corner.Length + Math.Max(wayToNext - corner.Reach - next.Reach, 0.0);
        }

        Length = (float)length;
        double[] middles = [.. corners.Select((corner, index) => cornerStarts[index] + (corner.Length / 2.0))];
        heights = new ClosedCurve(length, middles, [.. points.Select(point => (double)point.Height)]);
        widths = new ClosedCurve(length, middles, [.. points.Select(point => (double)point.Width)]);
        PointDistances = [.. middles.Select(middle => (float)middle)];

        int pieces = Math.Max((int)Math.Round(length / pieceLength), 3);
        PieceLength = (float)(length / pieces);
        places = [.. Enumerable.Range(0, pieces).Select(piece => GetPlace((float)(piece * length / pieces)))];
    }

    /// <summary>Gets how long one round is.</summary>
    public float Length { get; }

    /// <summary>Gets how far apart the <see cref="Places"/> are.</summary>
    public float PieceLength { get; }

    /// <summary>Gets evenly spaced places along the whole road.</summary>
    public IReadOnlyList<RoadPlace> Places => places;

    /// <summary>Gets how far along the road each point of the plan is, in the middle of its corner.</summary>
    public IReadOnlyList<float> PointDistances { get; }

    /// <summary>Works out the corner at each point.</summary>
    internal static RoadCorner[] CreateCorners(IReadOnlyList<RoadPoint> points)
    {
        return
        [
            .. points.Select((point, index) => new RoadCorner(
                GetFlatPlace(points, index - 1), GetFlatPlace(points, index), GetFlatPlace(points, index + 1), point.Radius)),
        ];
    }

    /// <summary>Where a point is. The numbers go around, so the one after the last point is the first one.</summary>
    internal static FlatVector GetFlatPlace(IReadOnlyList<RoadPoint> points, int index)
    {
        RoadPoint point = points[(index + points.Count) % points.Count];
        return new FlatVector(point.X, point.Z);
    }

    /// <summary>Brings a distance into one round, so that it is at least 0 and less than <see cref="Length"/>.</summary>
    /// <param name="distance">The distance along the road.</param>
    public float Wrap(float distance)
    {
        float rest = distance % Length;
        rest = rest < 0f ? rest + Length : rest;
        return rest < Length ? rest : 0f;
    }

    /// <summary>Finds how far it is from one place to another one, in the direction of driving.</summary>
    /// <param name="from">How far the first place is along the road.</param>
    /// <param name="to">How far the other place is along the road.</param>
    public float GetWayAhead(float from, float to)
    {
        return Wrap(to - from);
    }

    /// <summary>Gives the place at a distance along the road. Distances of more than one round, or below 0, are fine too.</summary>
    /// <param name="distance">How far the place is along the road.</param>
    public RoadPlace GetPlace(float distance)
    {
        double wrapped = Wrap(distance);
        int index = ClosedCurve.FindLastUpTo(cornerStarts, wrapped);
        RoadCorner corner = corners[index];
        double intoCorner = wrapped - cornerStarts[index];
        (FlatVector place, FlatVector forward) = corner.GetPlace(Math.Min(intoCorner, corner.Length));
        place += forward * Math.Max(intoCorner - corner.Length, 0.0);
        return new RoadPlace(
            (float)wrapped,
            new Vector3((float)place.X, (float)heights.GetValue(wrapped), (float)place.Z),
            new Vector3((float)forward.X, 0f, (float)forward.Z),
            (float)widths.GetValue(wrapped) / 2f);
    }

    /// <summary>Finds how something that stands on the road at a place is turned: it points ahead, and up or down with the road.</summary>
    /// <param name="distance">How far the place is along the road.</param>
    public Quaternion GetRotation(float distance)
    {
        Vector3 forward = GetPlace(distance).Forward;
        float rise = GetPlace(distance + 1f).Center.Y - GetPlace(distance - 1f).Center.Y;
        Quaternion around = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-forward.X, -forward.Z));
        Quaternion upward = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.Atan(rise / 2f));
        return around * upward;
    }

    /// <summary>Finds the closest place on the road, seen from above.</summary>
    /// <param name="position">Where something is.</param>
    public RoadPosition FindNearest(Vector3 position)
    {
        int nearest = 0;
        float shortest = float.PositiveInfinity;

        for (int index = 0; index < places.Length; index++)
        {
            float distance = GetFlatDistanceSquared(places[index].Center, position);

            if (distance < shortest)
            {
                (nearest, shortest) = (index, distance);
            }
        }

        // The closest place is up to half a piece before or after it. In a corner, each look brings it closer.
        RoadPlace place = places[nearest];

        for (int look = 0; look < LooksForNearest; look++)
        {
            float ahead = Vector3.Dot(position - place.Center, place.Forward);
            place = GetPlace(place.Distance + Math.Clamp(ahead, -PieceLength, PieceLength));
        }

        return new RoadPosition(place, Vector3.Dot(position - place.Center, place.ToRight));
    }

    private static float GetFlatDistanceSquared(Vector3 first, Vector3 second)
    {
        (float x, float z) = (first.X - second.X, first.Z - second.Z);
        return (x * x) + (z * z);
    }
}
