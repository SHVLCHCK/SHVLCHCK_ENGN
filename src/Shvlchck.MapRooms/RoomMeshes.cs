// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.MapRooms;

/// <summary>
/// The shapes of a room on the graphics card, with their pictures. Make them once when a room begins, draw them in each picture, and dispose them when
/// the next room begins.
/// </summary>
/// <example>
/// <code>
/// RoomMeshes room = new(RoomShapes.Build(map, look), pictures, context.Graphics);
/// // In each picture, after the light:
/// room.Draw(frame);
/// </code>
/// </example>
public sealed class RoomMeshes : IDisposable
{
    private readonly MeshInstance[] surfaces;

    /// <summary>Puts the shapes of a room onto the graphics card.</summary>
    /// <param name="shapes">The shapes, from <see cref="RoomShapes.Build"/>.</param>
    /// <param name="pictures">The pictures.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="keepsMarks">The names of the pictures whose ground keeps footprints and other marks, or null for none.</param>
    public RoomMeshes(IEnumerable<RoomSurface> shapes, PictureShelf pictures, GraphicsDevice graphics, IReadOnlyCollection<string>? keepsMarks = null)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(pictures);
        ArgumentNullException.ThrowIfNull(graphics);
        surfaces =
        [
            .. shapes.Select(surface => new MeshInstance(graphics.CreateMesh(surface.Shape), pictures.Get(surface.Picture))
            {
                Marks = keepsMarks?.Contains(surface.Picture) == true ? GroundMarks.InGround : GroundMarks.None,
            }),
        ];
    }

    /// <summary>Frees the shapes. The pictures stay, because the next room needs them too.</summary>
    public void Dispose()
    {
        foreach (MeshInstance surface in surfaces)
        {
            surface.Mesh.Dispose();
        }
    }

    /// <summary>Draws the room.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="moved">How far it is from its place, such as for a wall that moves. Left out, it is at its place.</param>
    public void Draw(Frame frame, Vector3 moved = default)
    {
        ArgumentNullException.ThrowIfNull(frame);

        foreach (MeshInstance surface in surfaces)
        {
            frame.Draw(surface with { Position = moved });
        }
    }
}
