// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>What belongs to one room alone: its shapes and its flames. All of it goes away when she leaves the room.</summary>
internal sealed class RoomScene : IDisposable
{
    /// <summary>A number for the chance in effects that never end, so that every start of the game looks the same.</summary>
    private const int FirstChance = 1;

    private readonly RoomMeshes meshes;
    private readonly PlayingEffect[] torches;
    private readonly TunnelLook look;

    /// <param name="visit">The visit, which says how the room is and how many ways lead on.</param>
    /// <param name="look">How rooms look.</param>
    /// <param name="flame">The effect of a torch.</param>
    /// <param name="air">The effect in the whole room.</param>
    /// <param name="effects">What plays the effects. It must not play anything anymore.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="models">What stands and hangs around.</param>
    /// <param name="graphics">The graphics card.</param>
    public RoomScene(
        RoomVisit visit,
        TunnelLook look,
        Effect flame,
        Effect air,
        EffectPlayer effects,
        PictureShelf shelf,
        ModelShelf models,
        GraphicsDevice graphics)
    {
        this.look = look;
        Room room = visit.Room;
        meshes = new RoomMeshes(room, visit.Ways.Exits.Count, look, shelf, models, graphics);

        torches =
        [
            .. room.Torches.Select((torch, index) => effects.Start(flame, RoomMeshes.FindFlame(torch, look.Torches), FirstChance + index)),
        ];
        effects.Start(air, RoomShapes.ToWorld(room.Size / 2f, look.AirHeight), FirstChance);
    }

    /// <summary>What is behind each way, from left to right.</summary>
    public required IReadOnlyList<string> Kinds { get; init; }

    public void Dispose()
    {
        meshes.Dispose();
    }

    /// <summary>Lets the flames be as strong as the chosen light wants them.</summary>
    public void Step(LightEntry light)
    {
        foreach (PlayingEffect torch in torches)
        {
            torch.Adjust(size: look.Torches.Size, strength: light.TorchStrength);
        }
    }

    public void Draw(Frame frame)
    {
        meshes.Draw(frame);
    }
}
