// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Pieces;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>The shapes of a room on the graphics card, with their pictures.</summary>
internal sealed class RoomMeshes : IDisposable
{
    private readonly MeshInstance[] surfaces;
    private readonly ModelMeshes things;

    /// <param name="room">The room.</param>
    /// <param name="ways">How many ways lead on.</param>
    /// <param name="look">How it looks.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="models">What stands and hangs around, and what holds the flames.</param>
    /// <param name="graphics">The graphics card.</param>
    public RoomMeshes(Room room, int ways, TunnelLook look, PictureShelf shelf, ModelShelf models, GraphicsDevice graphics)
    {
        surfaces =
        [
            .. RoomShapes.Build(room.CreateMapForShapes(ways), look.Look).Select(surface => new MeshInstance(
                graphics.CreateMesh(surface.Shape), shelf.Get(surface.Picture))
            {
                Marks = look.KeepsMarks.Contains(surface.Picture) ? GroundMarks.InGround : GroundMarks.None,
            }),
        ];

        ModelBuilder builder = models.CreateBuilder();

        foreach (Torch torch in room.Torches)
        {
            // A model looks to the viewer, who is in front of a wall at the back.
            float degrees = float.RadiansToDegrees(MathF.Atan2(torch.AwayFromWall.X, -torch.AwayFromWall.Y));
            builder.Add(models.Get(look.Torches.Model), RoomShapes.ToWorld(torch.Place), degrees);
        }

        foreach (PlacedThing thing in RoomThings.Place(room, look))
        {
            builder.Add(models.Get(thing.Thing.Model), RoomShapes.ToWorld(thing.Place, thing.IsOnWall ? look.Look.WallHeight : 0f));
        }

        things = models.Create(builder);
    }

    /// <summary>Finds where the flame of a torch is in the world.</summary>
    public static Vector3 FindFlame(Torch torch, TorchLook look)
    {
        return RoomShapes.ToWorld(torch.Place + (torch.AwayFromWall * look.FromWall), look.Height);
    }

    /// <summary>Frees the shapes. The pictures stay, because the next room needs them too.</summary>
    public void Dispose()
    {
        things.Dispose();

        foreach (MeshInstance surface in surfaces)
        {
            surface.Mesh.Dispose();
        }
    }

    public void Draw(Frame frame)
    {
        foreach (MeshInstance surface in surfaces)
        {
            frame.Draw(surface);
        }

        things.Draw(frame);
    }
}
