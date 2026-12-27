// 261226_code
// 261226_documentation
namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>Says how high the ground beside a road is.</summary>
internal sealed class GroundHeights(RoadLine line, IReadOnlyList<GroundHill> hills, float edgeWidth, float hillDistance)
{
    /// <summary>The height of the ground at a place that is not on the road or its edges.</summary>
    /// <remarks>
    /// It is the average height of the whole road, in which close parts count far more than others. So the ground meets the road
    /// at its height, and changes slowly between two parts of it. The hills are added to that.
    /// </remarks>
    public double GetHeight(FlatVector place)
    {
        double heights = 0.0;
        double shares = 0.0;

        foreach (RoadPlace part in line.Places)
        {
            double square = Math.Max(GetSquare(part.Middle.X - place.X, part.Middle.Z - place.Z), 1.0);
            double share = 1.0 / (square * square);
            heights += part.Middle.Y * share;
            shares += share;
        }

        return (heights / shares) + (hills.Sum(hill => GetHeightOf(hill, place)) * GetHillShare(place));
    }

    /// <summary>How far a place is from the road and its edges. Below 0, it is on them.</summary>
    public double GetDistanceToRoad(FlatVector place)
    {
        double shortest = double.PositiveInfinity;

        foreach (RoadPlace part in line.Places)
        {
            double distance = Math.Sqrt(GetSquare(part.Middle.X - place.X, part.Middle.Z - place.Z));
            shortest = Math.Min(shortest, distance - part.HalfWidth - edgeWidth);
        }

        return shortest;
    }

    private static double GetHeightOf(GroundHill hill, FlatVector place)
    {
        double share = 1.0 - (GetSquare(place.X - hill.X, place.Z - hill.Z) / ((double)hill.Radius * hill.Radius));
        return share > 0.0 ? hill.Height * share * share : 0.0;
    }

    private static double GetSquare(double x, double z)
    {
        return (x * x) + (z * z);
    }

    /// <summary>How much of a hill's height counts at a place: nothing beside the road, and all of it farther away.</summary>
    private double GetHillShare(FlatVector place)
    {
        double share = Math.Clamp(GetDistanceToRoad(place) / hillDistance, 0.0, 1.0);
        return share * share * (3.0 - (2.0 * share));
    }
}
