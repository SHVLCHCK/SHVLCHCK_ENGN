// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>A place or a size in a world in 3D, as a part of a data file.</summary>
internal sealed record WorldPlace
{
    [DataValue("To the right.", Minimum = -1000, Maximum = 1000)]
    public required float X { get; init; }

    [DataValue("Up.", Minimum = -1000, Maximum = 1000)]
    public required float Y { get; init; }

    [DataValue("To the viewer.", Minimum = -1000, Maximum = 1000)]
    public required float Z { get; init; }

    public Vector3 ToVector()
    {
        return new Vector3(X, Y, Z);
    }
}

/// <summary>A block that stands still in a world in 3D.</summary>
internal sealed record WorldBlock
{
    [DataValue("The middle of the block.")]
    public required WorldPlace Middle { get; init; }

    [DataValue("How wide, high and deep it is.")]
    public required WorldPlace Size { get; init; }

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
