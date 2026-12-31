// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws a room with everybody in it. It never changes the rules.</summary>
internal sealed class RoomPicture
{
    /// <summary>A number for the chance in effects that never end, so that every start of the game looks the same.</summary>
    private const int FirstChance = 1;

    private readonly Room room;
    private readonly LookFile look;
    private readonly RoomLookFile roomLook;
    private readonly RoomMeshes meshes;
    private readonly FigurePicture heroine;
    private readonly FigurePicture clod;
    private readonly SoftSpot spot;
    private readonly EffectPlayer effects;
    private readonly Effect sparks;
    private readonly PlayingEffect[] torches;
    private readonly WorldEffects worldEffects = new();

    /// <param name="room">The room.</param>
    /// <param name="roomLook">How rooms look.</param>
    /// <param name="look">How the figures look.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    public RoomPicture(Room room, RoomLookFile roomLook, LookFile look, GameData data, GraphicsDevice graphics)
    {
        this.room = room;
        this.roomLook = roomLook;
        this.look = look;
        meshes = new RoomMeshes(room, roomLook, data, graphics);
        heroine = FigurePicture.Load(data, look.Heroine.Picture, graphics);
        clod = FigurePicture.Load(data, look.Clod.Picture, graphics);
        spot = new SoftSpot(graphics);
        effects = new EffectPlayer(graphics, ParticleView.Space);
        sparks = Effect.Read(data, look.Sparks, ArtStyle.Cartoon);
        effects.Prepare(sparks);

        Effect flame = Effect.Read(data, roomLook.Torches.Effect);
        torches =
        [
            .. room.Torches.Select((torch, index) =>
                effects.Start(flame, RoomMeshes.FindFlame(torch, roomLook.Torches), FirstChance + index)),
        ];
        effects.Start(
            Effect.Read(data, roomLook.Air), RoomShapes.ToWorld(room.Middle, roomLook.AirHeight), FirstChance);
    }

    /// <summary>Moves flames, sparks and dust on by one step.</summary>
    public void Step(RoomVisit visit, RoomView view, float seconds)
    {
        if (visit.HasStruckSparks)
        {
            effects.Start(sparks, RoomShapes.ToWorld(visit.Feet + (visit.Heading * look.SparksAt[1]), look.SparksAt[0]));
        }

        foreach (PlayingEffect torch in torches)
        {
            torch.Adjust(size: roomLook.Torches.Size, strength: view.LightEntry.TorchStrength);
        }

        effects.Step(seconds);
    }

    /// <summary>Draws everything.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="visit">What happens in the room.</param>
    /// <param name="view">The camera and the light.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    public void Draw(Frame frame, RoomVisit visit, RoomView view, float blend)
    {
        Camera camera = view.GetCamera(blend);
        worldEffects.DarkCorners = view.LightEntry.DarkCorners;
        frame.Clear(view.LightEntry.Background);
        frame.UseCamera(camera);
        frame.UseLight(view.Light);
        frame.UseEffects(worldEffects);
        meshes.Draw(frame);

        foreach (Vector2 place in room.Clods)
        {
            DrawFigure(frame, clod, look.Clod, RoomShapes.ToWorld(place), new Vector2(0f, 1f), view, camera);
        }

        Vector3 feet = RoomShapes.ToWorld(Vector2.Lerp(visit.PreviousFeet, visit.Feet, blend));
        DrawHidden(frame, DrawFigure(frame, heroine, look.Heroine, feet, ToGround(visit.Heading), view, camera));
        effects.Draw(frame, blend);
    }

    private Sprite DrawFigure(
        Frame frame, FigurePicture picture, FigureEntry entry, Vector3 feet, Vector2 heading, RoomView view, Camera camera)
    {
        spot.Draw(frame, feet, new Vector2(entry.SpotSize[0], entry.SpotSize[1]), entry.SpotDarkness, view.Away);
        Sprite sprite = picture.CreateSprite(feet, entry.Height, heading, camera, frame.ScreenSize);
        frame.Draw(sprite);
        return sprite;
    }

    /// <summary>Shows where she is behind a wall. The line has to come first, because the inside covers a part of it.</summary>
    private void DrawHidden(Frame frame, in Sprite sprite)
    {
        HiddenLook hidden = look.Hidden;
        frame.Draw(
            new Silhouette(hidden.Edge) { Part = SilhouettePart.HiddenEdge, Width = hidden.EdgeWidth, HiddenFrom = hidden.From }, sprite);
        frame.Draw(new Silhouette(hidden.Inside) { Part = SilhouettePart.HiddenInside, HiddenFrom = hidden.From }, sprite);
    }

    /// <summary>Turns a direction on the map into one on the ground of the world, as X and Z.</summary>
    private static Vector2 ToGround(Vector2 direction)
    {
        return new Vector2(direction.X, -direction.Y);
    }
}
