// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Rooms;

/// <summary>A corner of a shape with a repeating picture.</summary>
/// <param name="Place">Where it is in the world.</param>
/// <param name="OnPicture">The place on the picture, in tiles to the right and down.</param>
/// <param name="Brightness">How bright it is, from 0 for black to 1.</param>
internal readonly record struct SurfaceCorner(Vector3 Place, Vector2 OnPicture, float Brightness)
{
    /// <summary>Creates a corner on the ground, where the picture is laid out once over the whole world.</summary>
    public static SurfaceCorner OnGround(Vector3 place, float brightness)
    {
        return new SurfaceCorner(place, new Vector2(place.X, place.Z), brightness);
    }
}

/// <summary>Collects squares and strips with the same picture for one <see cref="MeshData"/>.</summary>
/// <param name="tilesPerPicture">How many tiles wide and high one picture is.</param>
internal sealed class SurfaceBuilder(float tilesPerPicture)
{
    private readonly List<MeshVertex> vertices = [];
    private readonly List<int> indices = [];

    /// <summary>Adds a flat shape without dents. Seen from the front, its corners go counterclockwise.</summary>
    public void AddFlat(ReadOnlySpan<SurfaceCorner> corners)
    {
        int start = AddCorners(corners);

        for (int index = 2; index < corners.Length; index++)
        {
            indices.AddRange([start, start + index - 1, start + index]);
        }
    }

    /// <summary>
    /// Adds a strip between two lines with as many corners each. The light sees it as one round surface. Seen from the front, the second line
    /// is to the left of the first one.
    /// </summary>
    public void AddStrip(ReadOnlySpan<SurfaceCorner> first, ReadOnlySpan<SurfaceCorner> second)
    {
        int firstStart = AddCorners(first);
        int secondStart = AddCorners(second);

        for (int index = 0; index < first.Length - 1; index++)
        {
            indices.AddRange([firstStart + index, firstStart + index + 1, secondStart + index + 1]);
            indices.AddRange([firstStart + index, secondStart + index + 1, secondStart + index]);
        }
    }

    public MeshData Create()
    {
        return new MeshData([.. vertices], [.. indices]);
    }

    private int AddCorners(ReadOnlySpan<SurfaceCorner> corners)
    {
        int start = vertices.Count;

        foreach (SurfaceCorner corner in corners)
        {
            Color color = new(corner.Brightness, corner.Brightness, corner.Brightness);
            vertices.Add(new MeshVertex(corner.Place, corner.OnPicture / tilesPerPicture, color));
        }

        return start;
    }
}
