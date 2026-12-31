// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>The shapes of a room on the graphics card, with their pictures.</summary>
internal sealed class RoomMeshes : IDisposable
{
    private readonly MeshInstance[] surfaces;
    private readonly MeshInstance[] sticks;
    private readonly Mesh stick;

    /// <param name="room">The room.</param>
    /// <param name="ways">How many ways lead on.</param>
    /// <param name="look">How it looks.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="graphics">The graphics card.</param>
    public RoomMeshes(Room room, int ways, RoomLookFile look, PictureShelf shelf, GraphicsDevice graphics)
    {
        surfaces =
        [
            .. RoomShapes.Build(room.CreateMapForShapes(ways), look.Look).Select(surface => new MeshInstance(
                graphics.CreateMesh(surface.Shape), shelf.Get(surface.Picture))
            {
                Marks = look.KeepsMarks.Contains(surface.Picture) ? GroundMarks.InGround : GroundMarks.None,
            }),
        ];

        stick = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        Material wood = new() { Color = look.Torches.StickColor, Roughness = 1f };
        sticks = [.. room.Torches.Select(torch => CreateStick(torch, look.Torches, stick, wood))];
    }

    /// <summary>Finds where the flame of a torch is in the world.</summary>
    public static Vector3 FindFlame(Torch torch, TorchLook look)
    {
        return RoomShapes.ToWorld(torch.Place + (torch.AwayFromWall * look.FromWall), look.Height);
    }

    /// <summary>Frees the shapes. The pictures stay, because the next room needs them too.</summary>
    public void Dispose()
    {
        stick.Dispose();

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

        foreach (MeshInstance torch in sticks)
        {
            frame.Draw(torch);
        }
    }

    /// <summary>A stick leans from the wall to the flame.</summary>
    private static MeshInstance CreateStick(Torch torch, TorchLook look, Mesh mesh, Material wood)
    {
        Vector3 top = FindFlame(torch, look);
        float length = look.StickSize[0];
        Vector3 toWall = RoomShapes.ToWorld(-torch.AwayFromWall) * look.FromWall;
        Vector3 bottom = top + toWall - (Vector3.UnitY * MathF.Sqrt(MathF.Max((length * length) - toWall.LengthSquared(), 0.0001f)));
        Vector3 along = Vector3.Normalize(top - bottom);
        Vector3 axis = Vector3.Cross(Vector3.UnitY, along);
        Quaternion turn = axis.LengthSquared() < 0.000001f
            ? Quaternion.Identity
            : Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), MathF.Acos(Math.Clamp(along.Y, -1f, 1f)));

        return new MeshInstance(mesh, wood)
        {
            Position = (top + bottom) / 2f,
            Rotation = turn,
            Scale = new Vector3(look.StickSize[1], length, look.StickSize[1]),
        };
    }
}
