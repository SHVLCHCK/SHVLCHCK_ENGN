// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Roads;

namespace Shvlchck.Roadsides;

/// <summary>Finds which triangle of the land is at a place, seen from above. Upright ones are never found.</summary>
internal sealed class TrianglesFromAbove
{
    /// <summary>The land is sorted into squares of this size, so that only a few triangles have to be looked at.</summary>
    private const float SquareSize = 8f;

    /// <summary>A place this little outside of a triangle still counts, so that there is no gap between two of them.</summary>
    private const float Tolerance = 0.0001f;

    private readonly Dictionary<(int X, int Z), List<LandTriangle>> squares = [];

    public TrianglesFromAbove(IEnumerable<LandTriangle> triangles)
    {
        foreach (LandTriangle triangle in triangles)
        {
            Vector3 low = Vector3.Min(triangle.First, Vector3.Min(triangle.Second, triangle.Third));
            Vector3 high = Vector3.Max(triangle.First, Vector3.Max(triangle.Second, triangle.Third));
            ((int lowX, int lowZ), (int highX, int highZ)) = (GetSquare(low.X, low.Z), GetSquare(high.X, high.Z));

            for (int x = lowX; x <= highX; x++)
            {
                for (int z = lowZ; z <= highZ; z++)
                {
                    if (!squares.TryGetValue((x, z), out List<LandTriangle>? inSquare))
                    {
                        squares[(x, z)] = inSquare = [];
                    }

                    inSquare.Add(triangle);
                }
            }
        }
    }

    /// <summary>The height of the triangle at a place, or null when there is none.</summary>
    public float? FindHeight(Vector2 place)
    {
        if (squares.TryGetValue(GetSquare(place.X, place.Y), out List<LandTriangle>? inSquare))
        {
            foreach (LandTriangle triangle in inSquare)
            {
                if (GetHeight(triangle, place) is float height)
                {
                    return height;
                }
            }
        }

        return null;
    }

    private static (int X, int Z) GetSquare(float x, float z)
    {
        return ((int)MathF.Floor(x / SquareSize), (int)MathF.Floor(z / SquareSize));
    }

    /// <summary>The place is a mix of the three corners. Inside of the triangle, no corner has a share below 0.</summary>
    private static float? GetHeight(in LandTriangle triangle, Vector2 place)
    {
        Vector2 first = ToFlat(triangle.First);
        Vector2 toSecond = ToFlat(triangle.Second) - first;
        Vector2 toThird = ToFlat(triangle.Third) - first;
        Vector2 toPlace = place - first;
        float area = Cross(toSecond, toThird);

        if (MathF.Abs(area) < Tolerance)
        {
            return null;
        }

        float second = Cross(toPlace, toThird) / area;
        float third = Cross(toSecond, toPlace) / area;
        return second >= -Tolerance && third >= -Tolerance && second + third <= 1f + Tolerance
            ? triangle.First.Y + (second * (triangle.Second.Y - triangle.First.Y)) + (third * (triangle.Third.Y - triangle.First.Y))
            : null;
    }

    private static Vector2 ToFlat(Vector3 place)
    {
        return new Vector2(place.X, place.Z);
    }

    private static float Cross(Vector2 first, Vector2 second)
    {
        return (first.X * second.Y) - (first.Y * second.X);
    }
}
