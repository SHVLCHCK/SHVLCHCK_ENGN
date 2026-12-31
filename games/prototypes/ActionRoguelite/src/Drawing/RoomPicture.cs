// 261230_code
// 261230_documentation
using System.Numerics;
using System.Runtime.InteropServices;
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

    private const string StandingMovement = "stand";
    private const string RunningMovement = "run";
    private const string LegsGroup = "legs";
    private const string BladeHits = "blade-hits";
    private const string BladeJoint = "blade";

    /// <summary>In tiles per second. Below it, she stands, such as in front of a wall.</summary>
    private const float LeastRunningSpeed = 0.4f;

    /// <summary>The clods look at the viewer, as X and Z.</summary>
    private static readonly Vector2 ClodHeading = Vector2.UnitY;

    private readonly Room room;
    private readonly LookFile look;
    private readonly RoomLookFile roomLook;
    private readonly RoomMeshes meshes;
    private readonly FigureModel heroineModel;
    private readonly FigureActor[] clods;
    private readonly List<Sprite> sprites = [];
    private readonly SoftSpot spot;
    private readonly EffectPlayer effects;
    private readonly Effect sparks;
    private readonly PlayingEffect[] torches;
    private readonly WorldEffects worldEffects = new();
    private RoomVisit? shownVisit;
    private FigureActor? heroine;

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
        heroineModel = FigureModel.Load(data, look.Heroine.Figure, look.Heroine.Movements, graphics);
        FigureModel clodModel = FigureModel.Load(data, look.Clod.Figure, look.Clod.Movements, graphics);
        clods =
        [
            .. room.Clods.Select((place, index) => new FigureActor(
                clodModel, StandingMovement, RoomShapes.ToWorld(place), ClodHeading, look.Clod.Height, (float)index / room.Clods.Count)),
        ];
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

    /// <summary>Moves the figures, flames, sparks and dust on by one step.</summary>
    public void Step(RoomVisit visit, RoomView view, float seconds)
    {
        StepHeroine(visit, FindHeroine(visit), view.GetCamera(1f), seconds);

        for (int index = 0; index < clods.Length; index++)
        {
            clods[index].Step(RoomShapes.ToWorld(room.Clods[index]), ClodHeading, seconds);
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

        for (int index = 0; index < clods.Length; index++)
        {
            DrawFigure(frame, clods[index], look.Clod, RoomShapes.ToWorld(room.Clods[index]), view, camera, blend);
        }

        Vector3 feet = RoomShapes.ToWorld(Vector2.Lerp(visit.PreviousFeet, visit.Feet, blend));
        DrawFigure(frame, FindHeroine(visit), look.Heroine, feet, view, camera, blend);
        DrawHidden(frame, CollectionsMarshal.AsSpan(sprites)[..(sprites.Count / 2)]);
        effects.Draw(frame, blend);
    }

    /// <summary>Lets the figure do what the rules say. Sparks fly when the movement says that the blade hits.</summary>
    private void StepHeroine(RoomVisit visit, FigureActor figure, Camera camera, float seconds)
    {
        bool isRunning = Vector2.Distance(visit.Feet, visit.PreviousFeet) > LeastRunningSpeed * seconds;
        figure.Player.Play(isRunning ? RunningMovement : StandingMovement);
        figure.Player.UseOverFor(LegsGroup, isRunning ? 0f : 1f);

        if (visit.HasSwung)
        {
            figure.Chosen = visit.Tool.Name;
            figure.Player.PlayOver(visit.Tool.Swing);
        }
        else if (figure.Player.PlayingOver is null)
        {
            figure.Chosen = visit.Tool.Name;
        }

        figure.Step(RoomShapes.ToWorld(visit.Feet), ToGround(visit.Heading), seconds);

        if (figure.Player.HasReached(BladeHits))
        {
            effects.Start(sparks, figure.FindJoint(BladeJoint, camera));
        }
    }

    /// <summary>Each visit begins with a new figure, which stands where the visit begins.</summary>
    private FigureActor FindHeroine(RoomVisit visit)
    {
        if (heroine is null || shownVisit != visit)
        {
            shownVisit = visit;
            heroine = new FigureActor(
                heroineModel, StandingMovement, RoomShapes.ToWorld(visit.Feet), ToGround(visit.Heading), look.Heroine.Height)
            {
                Chosen = visit.Tool.Name,
            };
        }

        return heroine;
    }

    /// <summary>Draws a figure and the dark spot below it. Its sprites stay in the list until the next one.</summary>
    private void DrawFigure(Frame frame, FigureActor figure, FigureEntry entry, Vector3 feet, RoomView view, Camera camera, float blend)
    {
        spot.Draw(frame, feet, new Vector2(entry.SpotSize[0], entry.SpotSize[1]), entry.SpotDarkness, view.Away);
        figure.CreateSprites(blend, feet, camera, frame.ScreenSize, sprites);

        foreach (Sprite sprite in sprites)
        {
            frame.Draw(sprite);
        }
    }

    /// <summary>
    /// Shows where she is behind a wall. The lines around all of her parts have to come first, because the insides then cover those between the parts.
    /// </summary>
    private void DrawHidden(Frame frame, ReadOnlySpan<Sprite> darkShapes)
    {
        HiddenLook hidden = look.Hidden;
        Silhouette edge = new(hidden.Edge) { Part = SilhouettePart.HiddenEdge, Width = hidden.EdgeWidth, HiddenFrom = hidden.From };
        Silhouette inside = new(hidden.Inside) { Part = SilhouettePart.HiddenInside, HiddenFrom = hidden.From };

        foreach (ref readonly Sprite shape in darkShapes)
        {
            frame.Draw(edge, shape);
        }

        foreach (ref readonly Sprite shape in darkShapes)
        {
            frame.Draw(inside, shape);
        }
    }

    /// <summary>Turns a direction on the map into one on the ground of the world, as X and Z.</summary>
    private static Vector2 ToGround(Vector2 direction)
    {
        return new Vector2(direction.X, -direction.Y);
    }
}
