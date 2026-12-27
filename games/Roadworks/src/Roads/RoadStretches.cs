// 261226_code
// 261226_documentation
namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>Finds places on a road by the names of its points, and says what a stretch changes there.</summary>
internal sealed class RoadStretches(RoadPlan plan, RoadLine line)
{
    private readonly RoadStretch[] stretches = [.. plan.Stretches ?? []];

    /// <summary>Finds how far along the road a point is.</summary>
    /// <param name="pointName">The name of a point of the plan.</param>
    public float GetDistanceOf(string pointName)
    {
        for (int index = 0; index < plan.Points.Count; index++)
        {
            if (plan.Points[index].Name == pointName)
            {
                return line.PointDistances[index];
            }
        }

        throw new ArgumentException($"The road has no point with the name '{pointName}'.", nameof(pointName));
    }

    /// <summary>What the road is made of at a place.</summary>
    public string GetSurfaceAt(float distance)
    {
        RoadStretch? last = stretches.LastOrDefault(stretch => stretch.Surface is not null && IsIn(stretch, distance));
        return last?.Surface ?? plan.Surface;
    }

    /// <summary>The walls along one edge. Each one is the number of its first place on the line, and how many pieces long it is.</summary>
    /// <param name="isLeft">Whether to give the walls along the left edge, and not those along the right edge.</param>
    public IEnumerable<(int First, int Pieces)> GetWalls(bool isLeft)
    {
        foreach (RoadStretch stretch in stretches.Where(stretch => (isLeft ? stretch.LeftWall : stretch.RightWall) == true))
        {
            float from = GetDistanceOf(stretch.From);
            int first = (int)MathF.Round(from / line.PieceLength);
            int pieces = (int)MathF.Round(line.GetWayAhead(from, GetDistanceOf(stretch.To)) / line.PieceLength);
            yield return (first, Math.Clamp(pieces, 1, line.Places.Count - 1));
        }
    }

    private bool IsIn(RoadStretch stretch, float distance)
    {
        float from = GetDistanceOf(stretch.From);
        return line.GetWayAhead(from, distance) < line.GetWayAhead(from, GetDistanceOf(stretch.To));
    }
}
