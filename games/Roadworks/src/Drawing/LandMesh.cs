// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Drawing;

/// <summary>Makes the picture of a track: its triangles in plain colors.</summary>
/// <remarks>Every triangle has its own vertices, so the light shows how each one leans.</remarks>
internal static class LandMesh
{
    public static MeshData Create(Land land, IReadOnlyDictionary<string, RoadSurface> surfaces)
    {
        MeshVertex[] vertices =
        [
            .. land.Ground.Concat(land.Walls).SelectMany(triangle => CreateVertices(triangle, surfaces[triangle.Surface])),
        ];
        return new MeshData(vertices, [.. Enumerable.Range(0, vertices.Length)]);
    }

    private static MeshVertex[] CreateVertices(LandTriangle triangle, RoadSurface surface)
    {
        Color color = triangle.IsDark ? surface.DarkColor : surface.LightColor;
        return
        [
            new MeshVertex(triangle.First, Vector2.Zero, color),
            new MeshVertex(triangle.Second, Vector2.Zero, color),
            new MeshVertex(triangle.Third, Vector2.Zero, color),
        ];
    }
}
