// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Games.Roadworks.Roads;

/// <summary>Finds holes in the ground.</summary>
internal static class HoleFinder
{
    /// <summary>Finds the sides of triangles that have no neighbor, or more than one, although they are inside of the land.</summary>
    /// <param name="ground">All triangles that must be connected.</param>
    /// <param name="outline">The corners along the outside of the ground. Only there may the ground end.</param>
    /// <returns>The middle of each such side.</returns>
    public static IReadOnlyList<Vector3> FindHoles(IReadOnlyList<LandTriangle> ground, IReadOnlyList<Vector3> outline)
    {
        HashSet<(Vector3 From, Vector3 To)> sides = [];
        List<Vector3> holes = [];

        foreach (LandTriangle triangle in ground)
        {
            foreach ((Vector3 From, Vector3 To) side in GetSides(triangle))
            {
                // Two triangles with the same side in the same direction lie on top of each other.
                if (!sides.Add(side))
                {
                    holes.Add((side.From + side.To) / 2f);
                }
            }
        }

        HashSet<(Vector3 From, Vector3 To)> border =
            [.. outline.Select((corner, index) => (corner, outline[(index + 1) % outline.Count]))];
        holes.AddRange(sides.Where(side => !sides.Contains((side.To, side.From)) && !border.Contains(side))
            .Select(side => (side.From + side.To) / 2f));
        return holes;
    }

    private static (Vector3 From, Vector3 To)[] GetSides(in LandTriangle triangle)
    {
        return [(triangle.First, triangle.Second), (triangle.Second, triangle.Third), (triangle.Third, triangle.First)];
    }
}
