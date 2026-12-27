// 261226_code
// 261226_documentation
namespace Shvlchck.Physics;

/// <summary>Finds the first triangle that a line meets.</summary>
/// <remarks>
/// A line meets only the front of a triangle, as a ball does. One that goes exactly through the seam between two triangles meets
/// one of them, because each triangle counts as a tiny bit larger than it is.
/// </remarks>
internal sealed class LineFinder
{
    /// <summary>How far beside a triangle a line still meets it. It only makes up for rounding, and nobody can see it.</summary>
    private const double SeamCover = 1e-6;

    private readonly List<int> triangleNumbers = [];

    /// <summary>Finds the nearest triangle of a surface on a line.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="start">Where the line starts.</param>
    /// <param name="direction">Where it goes. Its length is 1.</param>
    /// <param name="distance">How long it is.</param>
    /// <returns>The triangle and how far away it is, or null when there is none.</returns>
    public (int Triangle, double Distance)? Find(Surface surface, PreciseVector start, PreciseVector direction, double distance)
    {
        triangleNumbers.Clear();
        surface.FindTrianglesOnLine(start, start + (direction * distance), SeamCover, triangleNumbers);
        (int Triangle, double Distance)? nearest = null;

        foreach (int number in triangleNumbers)
        {
            double longest = nearest?.Distance ?? distance;

            if (FindDistance(surface.Triangles[number], start, direction) is double found && found <= longest)
            {
                nearest = (number, found);
            }
        }

        return nearest;
    }

    private static double? FindDistance(in SurfaceTriangle triangle, PreciseVector start, PreciseVector direction)
    {
        double height = PreciseVector.Dot(start - triangle.First.Start, triangle.Normal);
        double approach = -PreciseVector.Dot(direction, triangle.Normal);

        if (height < 0.0 || approach <= 0.0)
        {
            return null;
        }

        double distance = height / approach;
        return triangle.IsAcrossFrom(start + (direction * distance), SeamCover) ? distance : null;
    }
}
