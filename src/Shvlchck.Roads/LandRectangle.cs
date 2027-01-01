// 270101_code
// 261226_documentation
namespace Shvlchck.Roads;

/// <summary>The rectangle of fields that a road and the land around it take up, seen from above.</summary>
/// <param name="Left">The X of its left side.</param>
/// <param name="Near">The Z of its near side.</param>
/// <param name="Columns">How many fields it has from left to right.</param>
/// <param name="Rows">How many fields it has from the near side to the far side.</param>
/// <param name="FieldSize">How wide a field is.</param>
internal sealed record LandRectangle(double Left, double Near, int Columns, int Rows, double FieldSize)
{
    /// <summary>Finds the smallest rectangle that has enough land on each side of a road.</summary>
    public static LandRectangle Around(RoadLine line, double margin, double fieldSize)
    {
        double left = RoundDown(line.Places.Min(place => place.Center.X - place.HalfWidth) - margin, fieldSize);
        double far = RoundDown(line.Places.Min(place => place.Center.Z - place.HalfWidth) - margin, fieldSize);
        double right = line.Places.Max(place => place.Center.X + place.HalfWidth) + margin;
        double near = line.Places.Max(place => place.Center.Z + place.HalfWidth) + margin;
        int columns = (int)Math.Ceiling((right - left) / fieldSize);
        int rows = (int)Math.Ceiling((near - far) / fieldSize);
        return new LandRectangle(left, far + (rows * fieldSize), columns, rows, fieldSize);
    }

    /// <summary>A corner of the fields. The columns are counted from the left, and the rows from the near side.</summary>
    public ExactPoint GetPoint(int column, int row)
    {
        return ExactPoint.From(new FlatVector(Left + (column * FieldSize), Near - (row * FieldSize)));
    }

    /// <summary>All corners along the outside, counterclockwise from the near left one.</summary>
    public IEnumerable<ExactPoint> GetOutline()
    {
        for (int column = 0; column < Columns; column++)
        {
            yield return GetPoint(column, 0);
        }

        for (int row = 0; row < Rows; row++)
        {
            yield return GetPoint(Columns, row);
        }

        for (int column = Columns; column > 0; column--)
        {
            yield return GetPoint(column, Rows);
        }

        for (int row = Rows; row > 0; row--)
        {
            yield return GetPoint(0, row);
        }
    }

    private static double RoundDown(double place, double fieldSize)
    {
        return Math.Floor(place / fieldSize) * fieldSize;
    }
}
