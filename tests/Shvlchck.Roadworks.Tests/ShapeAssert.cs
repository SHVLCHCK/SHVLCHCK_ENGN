// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Roadworks.Tests;

/// <summary>Checks that count for every shape made of triangles.</summary>
internal static class ShapeAssert
{
    /// <summary>
    /// How much space the triangles enclose. Each one counts as a pyramid with its top at 0,0,0. A shape whose triangles face
    /// inward encloses less than nothing.
    /// </summary>
    public static float GetVolume(ReadOnlySpan<MeshVertex> vertices)
    {
        float volume = 0f;

        for (int index = 0; index < vertices.Length; index += 3)
        {
            Vector3 cross = Vector3.Cross(vertices[index + 1].Position, vertices[index + 2].Position);
            volume += Vector3.Dot(vertices[index].Position, cross) / 6f;
        }

        return volume;
    }

    /// <summary>
    /// The graphics card leaves out a triangle that faces away, so its corners must agree with its normals. A triangle without
    /// normals is flat, and the engine works them out from its corners.
    /// </summary>
    public static void TrianglesFaceWhereTheirNormalsPoint(ReadOnlySpan<MeshVertex> vertices)
    {
        for (int index = 0; index < vertices.Length; index += 3)
        {
            Vector3 facing = GetFacing(vertices, index);
            Vector3 normals = (vertices[index].Normal + vertices[index + 1].Normal + vertices[index + 2].Normal) ?? facing;
            Assert.True(float.IsFinite(facing.LengthSquared()) && float.IsFinite(normals.LengthSquared()));
            Assert.True(
                facing.Length() < 1e-6f || Vector3.Dot(facing, normals) > 0f,
                $"The triangle at {vertices[index].Position} faces away from its normals.");
        }
    }

    public static float GetArea(ReadOnlySpan<MeshVertex> vertices)
    {
        float area = 0f;

        for (int index = 0; index < vertices.Length; index += 3)
        {
            area += GetFacing(vertices, index).Length() / 2f;
        }

        return area;
    }

    /// <summary>Gives the smallest box around a shape.</summary>
    public static (Vector3 Lowest, Vector3 Highest) GetBox(IEnumerable<MeshVertex> vertices)
    {
        return vertices.Aggregate(
            (Lowest: new Vector3(float.PositiveInfinity), Highest: new Vector3(float.NegativeInfinity)),
            (box, vertex) => (Vector3.Min(box.Lowest, vertex.Position), Vector3.Max(box.Highest, vertex.Position)));
    }

    private static Vector3 GetFacing(ReadOnlySpan<MeshVertex> vertices, int index)
    {
        Vector3 first = vertices[index].Position;
        return Vector3.Cross(vertices[index + 1].Position - first, vertices[index + 2].Position - first);
    }
}
