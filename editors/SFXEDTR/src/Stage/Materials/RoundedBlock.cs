// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Builds a block with round edges. Real things have no sharp ones, and light shows best on an edge what something is made of.</summary>
internal static class RoundedBlock
{
    /// <summary>In how many pieces each round edge is built.</summary>
    private const int EdgePieces = 6;

    private static readonly (Vector3 Right, Vector3 Up)[] Sides =
    [
        (Vector3.UnitX, Vector3.UnitY),
        (-Vector3.UnitX, Vector3.UnitY),
        (-Vector3.UnitZ, Vector3.UnitY),
        (Vector3.UnitZ, Vector3.UnitY),
        (Vector3.UnitX, -Vector3.UnitZ),
        (Vector3.UnitX, Vector3.UnitZ),
    ];

    /// <summary>Builds it around the middle.</summary>
    /// <param name="size">How wide, high and deep it is.</param>
    /// <param name="radius">How round its edges are.</param>
    public static MeshData Create(Vector3 size, float radius)
    {
        List<MeshVertex> corners = [];
        List<int> triangles = [];

        foreach ((Vector3 right, Vector3 up) in Sides)
        {
            AddSide(corners, triangles, size / 2f, radius, right, up);
        }

        return new MeshData([.. corners], [.. triangles]);
    }

    private static void AddSide(List<MeshVertex> corners, List<int> triangles, Vector3 half, float radius, Vector3 right, Vector3 up)
    {
        Vector3 front = Vector3.Cross(right, up);
        float[] across = FindSteps(MathF.Abs(Vector3.Dot(half, right)), radius);
        float[] upward = FindSteps(MathF.Abs(Vector3.Dot(half, up)), radius);
        Vector3 middle = front * MathF.Abs(Vector3.Dot(half, front));
        Vector3 inner = half - new Vector3(radius);
        int first = corners.Count;

        foreach (float y in upward)
        {
            foreach (float x in across)
            {
                Vector3 onBox = middle + (right * x) + (up * y);
                Vector3 inside = Vector3.Clamp(onBox, -inner, inner);
                Vector3 normal = Vector3.Normalize(onBox - inside);
                corners.Add(new MeshVertex(inside + (normal * radius), Vector2.Zero, Color.White) { Normal = normal });
            }
        }

        for (int row = 0; row < upward.Length - 1; row++)
        {
            for (int column = 0; column < across.Length - 1; column++)
            {
                int corner = first + (row * across.Length) + column;
                triangles.AddRange([corner, corner + 1, corner + across.Length + 1, corner, corner + across.Length + 1, corner + across.Length]);
            }
        }
    }

    /// <summary>Gives the places across a side: many on its round edges, and only one piece between them.</summary>
    private static float[] FindSteps(float half, float radius)
    {
        // From the middle of its circle, each piece of the edge is equally wide.
        IEnumerable<float> edge = Enumerable.Range(0, EdgePieces + 1)
            .Select(piece => MathF.Tan(float.DegreesToRadians(45f * piece / EdgePieces)) * radius);
        float[] outward = [.. edge.Select(step => half - radius + step)];
        return [.. outward.Reverse().Select(step => -step), .. outward];
    }
}
