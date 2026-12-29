// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Makes the round net that every sea is drawn with. Its middle follows the viewer, and its cells get wider toward the horizon.</summary>
/// <remarks>It does not turn with the view, because the waves would tremble on it otherwise.</remarks>
internal static class SeaNet
{
    private const int Sides = 360;
    private const float FirstRing = 0.25f;

    /// <summary>Each ring is so many times as wide as the one before, up to the distance from which nobody sees single waves.</summary>
    private const float Growth = 1.022f;
    private const float FarGrowth = 1.2f;
    private const float FarDistance = 2500f;

    /// <summary>So far from the viewer, the net ends less than a pixel below the horizon.</summary>
    private const float LastRing = 200000f;

    public static MeshData Create()
    {
        List<MeshVertex> vertices = [new MeshVertex(Vector3.Zero, new Vector2(FirstRing, 0f), Color.White) { Normal = Vector3.UnitY }];
        List<int> corners = [];

        for (int side = 0; side < Sides; side++)
        {
            corners.AddRange([0, 1 + ((side + 1) % Sides), 1 + side]);
        }

        for (float radius = FirstRing; radius < LastRing; radius *= radius < FarDistance ? Growth : FarGrowth)
        {
            if (radius > FirstRing)
            {
                AddTriangles(corners, vertices.Count);
            }

            AddRing(vertices, radius);
        }

        return new MeshData([.. vertices], [.. corners]);
    }

    private static void AddRing(List<MeshVertex> vertices, float radius)
    {
        // The longer side of a cell says which waves the net can show.
        float spacing = radius * MathF.Max(radius < FarDistance ? Growth - 1f : FarGrowth - 1f, MathF.Tau / Sides);

        for (int side = 0; side < Sides; side++)
        {
            (float sine, float cosine) = MathF.SinCos(side * MathF.Tau / Sides);
            vertices.Add(new MeshVertex(new Vector3(cosine * radius, 0f, sine * radius), new Vector2(spacing, 0f), Color.White) { Normal = Vector3.UnitY });
        }
    }

    private static void AddTriangles(List<int> corners, int ring)
    {
        int before = ring - Sides;

        for (int side = 0; side < Sides; side++)
        {
            int next = (side + 1) % Sides;
            corners.AddRange([before + side, ring + next, ring + side, before + side, before + next, ring + next]);
        }
    }
}
