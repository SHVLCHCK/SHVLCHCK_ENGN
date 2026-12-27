// 261227_code
// 261227_documentation
namespace Shvlchck.Physics;

/// <summary>Where a bar of a body is in the world now.</summary>
/// <param name="Start">The middle of its one end.</param>
/// <param name="Way">The way from there to the middle of its other end.</param>
/// <param name="Radius">The distance from its middle line to its surface.</param>
internal readonly record struct WorldBar(PreciseVector Start, PreciseVector Way, double Radius)
{
    /// <summary>Gives a place on the middle line.</summary>
    /// <param name="share">How far it is along the bar, from 0 for the start to 1 for the end.</param>
    public PreciseVector GetPlace(double share)
    {
        return Start + (Way * share);
    }

    /// <summary>
    /// Finds how far along the bar the closest place to a point is. Below 0 and above 1, the point lies beyond an end. A bar that is
    /// a ball gives 0.
    /// </summary>
    public double FindShare(PreciseVector point)
    {
        double lengthSquared = Way.LengthSquared;
        return lengthSquared > 0.0 ? PreciseVector.Dot(point - Start, Way) / lengthSquared : 0.0;
    }

    /// <summary>Finds where two bars are closest to each other.</summary>
    /// <returns>How far this place is along each of them, from 0 to 1.</returns>
    public static (double First, double Second) FindClosest(in WorldBar first, in WorldBar second)
    {
        double firstSquared = first.Way.LengthSquared;
        double secondSquared = second.Way.LengthSquared;
        double both = PreciseVector.Dot(first.Way, second.Way);

        // It is 0 for bars that point the same way, and for balls. Then every place is as good to begin with.
        double notParallel = (firstSquared * secondSquared) - (both * both);
        double firstShare = 0.0;

        if (notParallel > firstSquared * secondSquared * 1e-9)
        {
            PreciseVector between = second.Start - first.Start;
            double alongFirst = PreciseVector.Dot(between, first.Way);
            double alongSecond = PreciseVector.Dot(between, second.Way);
            firstShare = Math.Clamp(((alongFirst * secondSquared) - (alongSecond * both)) / notParallel, 0.0, 1.0);
        }

        double secondShare = Math.Clamp(second.FindShare(first.GetPlace(firstShare)), 0.0, 1.0);
        firstShare = Math.Clamp(first.FindShare(second.GetPlace(secondShare)), 0.0, 1.0);
        return (firstShare, secondShare);
    }
}
