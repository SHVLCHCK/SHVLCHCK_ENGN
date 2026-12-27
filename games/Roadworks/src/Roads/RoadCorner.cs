// 261226_code
// 261226_documentation
namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>A rounded corner of a road: a part of a circle that begins and ends in the direction of the two straights.</summary>
internal sealed class RoadCorner
{
    /// <summary>A smaller bend than this, in radians, is no corner. Its circle would be larger than the world.</summary>
    private const double SmallestTurn = 0.00001;

    private readonly FlatVector start;
    private readonly FlatVector forward;

    /// <param name="before">The point before the corner.</param>
    /// <param name="point">The point where the two straights would meet.</param>
    /// <param name="after">The point after the corner.</param>
    /// <param name="radius">The radius of the middle line, or null for a corner that is as round as fits.</param>
    public RoadCorner(FlatVector before, FlatVector point, FlatVector after, double? radius)
    {
        FlatVector wayIn = point - before;
        FlatVector wayOut = after - point;
        forward = wayIn * (1.0 / wayIn.Length);
        Turn = Math.Atan2(FlatVector.Dot(wayOut, forward.ToRight), FlatVector.Dot(wayOut, forward));

        if (Math.Abs(Turn) < SmallestTurn)
        {
            Turn = 0.0;
            Radius = double.PositiveInfinity;
            start = point;
            return;
        }

        double bend = Math.Tan(Math.Abs(Turn) / 2.0);
        Reach = radius * bend ?? Math.Min(wayIn.Length, wayOut.Length) / 2.0;
        Radius = Reach / bend;
        Length = Radius * Math.Abs(Turn);
        start = point - (forward * Reach);
    }

    /// <summary>How far the road turns here, in radians. Above 0, it turns to the right.</summary>
    public double Turn { get; }

    public double Radius { get; }

    /// <summary>How far before its point the corner begins, and how far after it the corner ends.</summary>
    public double Reach { get; }

    /// <summary>How long the way through the corner is.</summary>
    public double Length { get; }

    /// <summary>Gives a place on the way through the corner, and the direction there.</summary>
    /// <param name="distance">How far it is from the beginning of the corner.</param>
    public (FlatVector Place, FlatVector Forward) GetPlace(double distance)
    {
        if (Turn == 0.0)
        {
            return (start, forward);
        }

        (double sine, double cosine) = Math.SinCos(distance / Radius);
        FlatVector inward = forward.ToRight * Math.Sign(Turn);
        FlatVector place = start + (((forward * sine) + (inward * (1.0 - cosine))) * Radius);
        return (place, (forward * cosine) + (inward * sine));
    }
}
