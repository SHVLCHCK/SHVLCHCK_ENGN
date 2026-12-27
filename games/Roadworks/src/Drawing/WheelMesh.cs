// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Drawing;

/// <summary>Makes a wheel whose axle goes from left to right. Its middle is at 0,0,0.</summary>
internal static class WheelMesh
{
    public static MeshData Create(float radius, WheelLook look)
    {
        List<MeshVertex> vertices = [];
        float half = look.Width / 2f;

        for (int side = 0; side < look.Sides; side++)
        {
            Vector3 start = GetRimPlace(side, look.Sides, radius);
            Vector3 end = GetRimPlace(side + 1, look.Sides, radius);
            Vector3 right = Vector3.UnitX * half;
            bool isMark = side % 4 == 0;
            Color tire = isMark ? look.TireMark : look.Tire;
            Color hub = isMark ? look.TireMark : look.Hub;

            // Seen from outside, the corners run counterclockwise.
            AddTriangle(vertices, start - right, end + right, start + right, tire);
            AddTriangle(vertices, start - right, end - right, end + right, tire);
            AddTriangle(vertices, right, start + right, end + right, hub);
            AddTriangle(vertices, -right, end - right, start - right, hub);
        }

        return new MeshData(vertices.ToArray(), [.. Enumerable.Range(0, vertices.Count)]);
    }

    /// <summary>A place on the rim. From side to side it goes from the top to the back and then to the ground.</summary>
    private static Vector3 GetRimPlace(int side, int sides, float radius)
    {
        (float sine, float cosine) = MathF.SinCos(side % sides * MathF.Tau / sides);
        return new Vector3(0f, cosine, sine) * radius;
    }

    private static void AddTriangle(List<MeshVertex> vertices, Vector3 first, Vector3 second, Vector3 third, Color color)
    {
        vertices.Add(new MeshVertex(first, Vector2.Zero, color));
        vertices.Add(new MeshVertex(second, Vector2.Zero, color));
        vertices.Add(new MeshVertex(third, Vector2.Zero, color));
    }
}
