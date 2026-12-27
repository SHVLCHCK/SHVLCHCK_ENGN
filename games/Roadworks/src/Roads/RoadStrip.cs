// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>The road with its two edges: a long strip of pieces. The outer sides of the edges are its borders.</summary>
internal sealed class RoadStrip
{
    /// <summary>How many pieces of the road have the same shade, one after the other.</summary>
    private const int PiecesPerRoadBand = 6;

    /// <summary>The same for its edges, whose bands are shorter.</summary>
    private const int PiecesPerEdgeBand = 1;

    private readonly RoadPlan plan;
    private readonly RoadLine line;
    private readonly RoadStretches stretches;
    private readonly ExactPoint[][] rows;

    public RoadStrip(RoadPlan plan, RoadLine line, float edgeWidth)
    {
        this.plan = plan;
        this.line = line;
        stretches = new RoadStretches(plan, line);
        rows = [.. line.Places.Select(place => CreateRow(place, edgeWidth))];
    }

    /// <summary>How many rows of points the strip has. The last one leads back to the first one.</summary>
    public int RowCount => rows.Length;

    /// <summary>A point of the left border, seen in the direction of driving. The rows go around.</summary>
    public ExactPoint GetLeftBorder(int row)
    {
        return rows[row % rows.Length][0];
    }

    public ExactPoint GetRightBorder(int row)
    {
        return rows[row % rows.Length][^1];
    }

    public float GetHeight(int row)
    {
        return line.Places[row % rows.Length].Middle.Y;
    }

    public IEnumerable<LandTriangle> CreateTriangles()
    {
        for (int row = 0; row < rows.Length; row++)
        {
            string surface = stretches.GetSurfaceAt((row + 0.5f) * line.PieceLength);
            bool isDarkEdge = row / PiecesPerEdgeBand % 2 == 1;
            bool isDarkRoad = row / PiecesPerRoadBand % 2 == 1;
            (string Surface, bool IsDark)[] columns =
                [(plan.EdgeSurface, isDarkEdge), (surface, isDarkRoad), (plan.EdgeSurface, isDarkEdge)];

            for (int column = 0; column < columns.Length; column++)
            {
                Vector3 left = GetCorner(row, column);
                Vector3 right = GetCorner(row, column + 1);
                Vector3 leftAhead = GetCorner(row + 1, column);
                Vector3 rightAhead = GetCorner(row + 1, column + 1);
                yield return new LandTriangle(left, right, rightAhead, columns[column].Surface, columns[column].IsDark);
                yield return new LandTriangle(left, rightAhead, leftAhead, columns[column].Surface, columns[column].IsDark);
            }
        }
    }

    private static ExactPoint[] CreateRow(RoadPlace place, float edgeWidth)
    {
        FlatVector middle = new(place.Middle.X, place.Middle.Z);
        FlatVector toRight = new(place.ToRight.X, place.ToRight.Z);
        double[] offsets = [-place.HalfWidth - edgeWidth, -place.HalfWidth, place.HalfWidth, place.HalfWidth + edgeWidth];
        return [.. offsets.Select(offset => ExactPoint.From(middle + (toRight * offset)))];
    }

    private Vector3 GetCorner(int row, int column)
    {
        return rows[row % rows.Length][column].AtHeight(GetHeight(row));
    }
}
