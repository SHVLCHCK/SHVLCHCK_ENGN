// 261227_code
// 261228_documentation
using System.Numerics;

namespace Shvlchck.Roads;

/// <summary>The road with its two edges: a long strip of pieces. The outer sides of the edges are its borders.</summary>
/// <remarks>
/// <see cref="Land.Ground"/> has the same strip as triangles. Use this for a picture that has more than one color for each surface.
/// </remarks>
public sealed class RoadStrip
{
    private readonly RoadPlan plan;
    private readonly RoadLine line;
    private readonly RoadStretches stretches;
    private readonly ExactPoint[][] rows;

    internal RoadStrip(RoadPlan plan, RoadLine line, float edgeWidth)
    {
        this.plan = plan;
        this.line = line;
        stretches = new RoadStretches(plan, line);
        rows = [.. line.Places.Select(place => CreateRow(place, edgeWidth))];
        EdgeWidth = edgeWidth;
    }

    /// <summary>Gets how wide each of the two edges is.</summary>
    public float EdgeWidth { get; }

    /// <summary>Gets how many rows of points the strip has. The rows are as far apart as the <see cref="RoadLine.Places"/>, and the last one leads back to the first one.</summary>
    public int RowCount => rows.Length;

    /// <summary>A point of the left border, seen in the direction of driving. The rows go around.</summary>
    internal ExactPoint GetLeftBorder(int row)
    {
        return rows[row % rows.Length][0];
    }

    internal ExactPoint GetRightBorder(int row)
    {
        return rows[row % rows.Length][^1];
    }

    internal float GetHeight(int row)
    {
        return line.Places[row % rows.Length].Middle.Y;
    }

    internal IEnumerable<LandTriangle> CreateTriangles()
    {
        for (int row = 0; row < rows.Length; row++)
        {
            // Every second piece of the edges is dark.
            bool isDark = row % 2 == 1;
            (string Surface, bool IsDark)[] columns = [(plan.EdgeSurface, isDark), (GetSurface(row), false), (plan.EdgeSurface, isDark)];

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

    /// <summary>Finds what the road is made of between a row and the next one.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The name of the surface.</returns>
    public string GetSurface(int row)
    {
        return stretches.GetSurfaceAt((row + 0.5f) * line.PieceLength);
    }

    /// <summary>Finds a corner of the strip.</summary>
    /// <param name="row">The row, from 0. Rows past the last one go around to the first. A row below 0 is not allowed.</param>
    /// <param name="column">0 for the left border, 1 and 2 for the two sides of the road, and 3 for the right border.</param>
    public Vector3 GetCorner(int row, int column)
    {
        return rows[row % rows.Length][column].AtHeight(GetHeight(row));
    }

    private static ExactPoint[] CreateRow(RoadPlace place, float edgeWidth)
    {
        FlatVector middle = new(place.Middle.X, place.Middle.Z);
        FlatVector toRight = new(place.ToRight.X, place.ToRight.Z);
        double[] offsets = [-place.HalfWidth - edgeWidth, -place.HalfWidth, place.HalfWidth, place.HalfWidth + edgeWidth];
        return [.. offsets.Select(offset => ExactPoint.From(middle + (toRight * offset)))];
    }
}
