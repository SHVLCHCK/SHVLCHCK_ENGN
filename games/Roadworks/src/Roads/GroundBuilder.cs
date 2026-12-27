// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>Builds the ground around a road: a rectangle with fields, in which the road is left out.</summary>
/// <remarks>The ground has the same corners as the borders of the road. So there is no step and no gap between them.</remarks>
internal sealed class GroundBuilder
{
    /// <summary>How many fields wide the squares of light and dark ground are.</summary>
    private const int FieldsPerSquare = 3;

    /// <summary>
    /// No corner of a field is closer to the road than this share of a field. Closer ones would make very thin triangles, and could
    /// come between two corners of the road's border.
    /// </summary>
    private const double LeastFieldShare = 0.6;

    private readonly RoadStrip strip;
    private readonly GroundHeights heights;
    private readonly LandRectangle rectangle;
    private readonly float fieldSize;

    public GroundBuilder(RoadStrip strip, GroundHeights heights, LandRectangle rectangle, float fieldSize)
    {
        this.strip = strip;
        this.heights = heights;
        this.rectangle = rectangle;
        this.fieldSize = fieldSize;
    }

    /// <summary>Builds the triangles of the ground.</summary>
    /// <returns>The triangles. When the road's border is not whole, they and the road have a hole or an overlap between them.</returns>
    public IReadOnlyList<LandTriangle> CreateTriangles(string surface)
    {
        Triangulation triangulation = new(rectangle.GetPoint(0, 0), rectangle.GetPoint(rectangle.Columns, rectangle.Rows));
        Dictionary<int, double> roadHeights = [];
        int[] left = AddBorder(triangulation, strip.GetLeftBorder, roadHeights);
        int[] right = AddBorder(triangulation, strip.GetRightBorder, roadHeights);
        AddFieldCorners(triangulation);
        triangulation.RemovePart(GetSidesAroundRoad(left, right));

        Vector3[] corners =
        [
            .. triangulation.Points.Select((point, number) => point.AtHeight(
                roadHeights.TryGetValue(number, out double height) ? height : heights.GetHeight(point.ToFlat()))),
        ];
        return
        [
            .. triangulation.GetTriangles().Select(triangle => CreateTriangle(
                corners[triangle.First], corners[triangle.Second], corners[triangle.Third], surface)),
        ];
    }

    /// <summary>The corners of the ground along the outside of the rectangle, counterclockwise.</summary>
    public IReadOnlyList<Vector3> GetOutline()
    {
        return [.. rectangle.GetOutline().Select(point => point.AtHeight(heights.GetHeight(point.ToFlat())))];
    }

    /// <summary>The sides of the road's two borders, with the road to their left.</summary>
    private static IEnumerable<(int From, int To)> GetSidesAroundRoad(int[] left, int[] right)
    {
        for (int row = 0; row < left.Length; row++)
        {
            int next = (row + 1) % left.Length;
            yield return (left[next], left[row]);
            yield return (right[row], right[next]);
        }
    }

    private int[] AddBorder(Triangulation triangulation, Func<int, ExactPoint> getBorder, Dictionary<int, double> roadHeights)
    {
        int[] numbers = new int[strip.RowCount];

        for (int row = 0; row < numbers.Length; row++)
        {
            numbers[row] = triangulation.AddPoint(getBorder(row));
            roadHeights[numbers[row]] = strip.GetHeight(row);
        }

        return numbers;
    }

    private void AddFieldCorners(Triangulation triangulation)
    {
        for (int row = 0; row <= rectangle.Rows; row++)
        {
            for (int column = 0; column <= rectangle.Columns; column++)
            {
                ExactPoint corner = rectangle.GetPoint(column, row);

                if (heights.GetDistanceToRoad(corner.ToFlat()) >= fieldSize * LeastFieldShare)
                {
                    triangulation.AddPoint(corner);
                }
            }
        }
    }

    private LandTriangle CreateTriangle(Vector3 first, Vector3 second, Vector3 third, string surface)
    {
        Vector3 middle = (first + second + third) / 3f;
        float square = fieldSize * FieldsPerSquare;
        int squares = (int)MathF.Floor(middle.X / square) + (int)MathF.Floor(middle.Z / square);
        return new LandTriangle(first, second, third, surface, IsDark: squares % 2 != 0);
    }
}
