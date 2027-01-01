// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Placeholders;

/// <summary>A block that stands still in a world in 3D.</summary>
public sealed record WorldBlock
{
    /// <summary>Gets the middle of the block.</summary>
    [DataValue("The middle of the block.")]
    public required WorldPlace Middle { get; init; }

    /// <summary>Gets how wide, high and deep it is.</summary>
    [DataValue("How wide, high and deep it is.")]
    public required WorldPlace Size { get; init; }

    /// <summary>Gets its color.</summary>
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    /// <summary>Gives the triangles of a box, such as for the physics. They are the same ones that the picture has.</summary>
    public static IEnumerable<(Vector3 First, Vector3 Second, Vector3 Third)> CreateTriangles(Vector3 middle, Vector3 size)
    {
        MeshData box = MeshData.CreateBox(size);

        for (int index = 0; index < box.Indices.Length; index += 3)
        {
            yield return (At(index), At(index + 1), At(index + 2));
        }

        Vector3 At(int index)
        {
            return middle + box.Vertices[box.Indices[index]].Position;
        }
    }
}
