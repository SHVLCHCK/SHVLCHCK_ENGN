// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapRooms;

/// <summary>A corner of a shape with a repeating picture.</summary>
/// <param name="Place">Where it is in the world.</param>
/// <param name="OnPicture">The place on the picture, in tiles to the right and down.</param>
/// <param name="Brightness">How bright it is, from 0 for black to 1.</param>
public readonly record struct RoomSurfaceCorner(Vector3 Place, Vector2 OnPicture, float Brightness)
{
    /// <summary>Creates a corner on the ground, where the picture is laid out once over the whole world.</summary>
    /// <param name="place">Where it is in the world.</param>
    /// <param name="brightness">How bright it is, from 0 for black to 1.</param>
    /// <returns>The corner.</returns>
    public static RoomSurfaceCorner OnGround(Vector3 place, float brightness)
    {
        return new RoomSurfaceCorner(place, new Vector2(place.X, place.Z), brightness);
    }
}

/// <summary>
/// Collects flat shapes and strips with the same repeating picture for one <see cref="MeshData"/>. A game needs it only for shapes of its own, because
/// <see cref="RoomShapes"/> makes those of rooms.
/// </summary>
/// <param name="tilesPerPicture">How many tiles wide and high one picture is.</param>
public sealed class RoomSurfaceBuilder(float tilesPerPicture)
{
    private readonly List<MeshVertex> vertices = [];
    private readonly List<int> indices = [];

    /// <summary>Adds a flat shape without dents. Seen from the front, its corners go counterclockwise.</summary>
    /// <param name="corners">Three or more corners.</param>
    public void AddFlat(ReadOnlySpan<RoomSurfaceCorner> corners)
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
    /// <param name="first">The first line.</param>
    /// <param name="second">The second line, with as many corners.</param>
    /// <exception cref="ArgumentException">Thrown when the lines do not have the same number of corners.</exception>
    public void AddStrip(ReadOnlySpan<RoomSurfaceCorner> first, ReadOnlySpan<RoomSurfaceCorner> second)
    {
        if (first.Length != second.Length)
        {
            throw new ArgumentException($"The first line has {first.Length} corners and the second one {second.Length}, but both need the same number.", nameof(second));
        }

        int firstStart = AddCorners(first);
        int secondStart = AddCorners(second);

        for (int index = 0; index < first.Length - 1; index++)
        {
            indices.AddRange([firstStart + index, firstStart + index + 1, secondStart + index + 1]);
            indices.AddRange([firstStart + index, secondStart + index + 1, secondStart + index]);
        }
    }

    /// <summary>Makes the shape from everything that was added.</summary>
    /// <returns>The shape.</returns>
    public MeshData Create()
    {
        return new MeshData([.. vertices], [.. indices]);
    }

    private int AddCorners(ReadOnlySpan<RoomSurfaceCorner> corners)
    {
        int start = vertices.Count;

        foreach (RoomSurfaceCorner corner in corners)
        {
            Color color = new(corner.Brightness, corner.Brightness, corner.Brightness);
            vertices.Add(new MeshVertex(corner.Place, corner.OnPicture / tilesPerPicture, color));
        }

        return start;
    }
}
