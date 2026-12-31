// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>The figure of the heroine. It shows what the rules say.</summary>
internal sealed class HeroineFigure
{
    private const string Standing = "stand";
    private const string Running = "run";
    private const string BeingHit = "hit";
    private const string BeingBeaten = "beaten";
    private const string Legs = "legs";
    private const string RightFootDown = "right-foot-down";
    private const string LeftFootDown = "left-foot-down";

    /// <summary>In tiles per second. Below it, she stands, such as in front of a wall.</summary>
    private const float LeastRunningSpeed = 0.4f;

    /// <summary>After a hit, she blinks this many times in a second, for as long as nothing can hit her.</summary>
    private const float BlinksPerSecond = 7f;
    private const float SecondsOfHit = 0.3f;

    private static readonly Color Blinking = new(0.55f, 0.55f, 0.6f);

    private readonly FigureEntry entry;
    private readonly HiddenLook hidden;
    private readonly FigureModel model;
    private readonly FigureActor actor;

    /// <param name="look">How she looks.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    public HeroineFigure(LookFile look, GameData data, GraphicsDevice graphics)
    {
        entry = look.Heroine;
        hidden = look.Hidden;
        model = FigureModel.Load(data, entry.Figure, entry.Movements, graphics);
        actor = new FigureActor(model, Standing, Vector3.Zero, Vector2.UnitY, entry.Height);
    }

    /// <summary>What effects do to her.</summary>
    public FigureLook Look { get; } = new();

    /// <summary>The foot that came down in the last step while she runs: true for the left one, false for the right one, and null for none.</summary>
    public bool? FootDown { get; private set; }

    /// <summary>Stands where a visit begins.</summary>
    public void Begin(RoomVisit visit)
    {
        Look.Restore();
        actor.Restart(Standing, RoomShapes.ToWorld(visit.Feet), RoomShapes.ToGround(visit.Heading));
        actor.Chosen = visit.Tool.Name;
        FootDown = null;
    }

    /// <summary>Stands where she comes into the village.</summary>
    public void Begin(Vector2 feet, Vector2 heading, string tool)
    {
        Look.Restore();
        actor.Restart(Standing, RoomShapes.ToWorld(feet), RoomShapes.ToGround(heading));
        actor.Chosen = tool;
        actor.Tint = Color.White;
        FootDown = null;
    }

    /// <summary>Plays one step in the village, where she only walks.</summary>
    public void Walk(Vector2 feet, Vector2 previousFeet, Vector2 heading, float seconds)
    {
        bool isRunning = Vector2.Distance(feet, previousFeet) > LeastRunningSpeed * seconds;
        actor.Player.Play(isRunning ? Running : Standing);
        actor.Player.UseOverFor(Legs, 1f);
        actor.Step(RoomShapes.ToWorld(feet), RoomShapes.ToGround(heading), seconds);
    }

    /// <summary>Draws her in the village. A line shows where she is behind a house.</summary>
    public void Draw(in FigureDrawing drawing, FigurePainter painter, Vector3 feet)
    {
        painter.Draw(drawing, actor, Look, entry, feet);
        DrawHidden(drawing.Frame, painter.DarkShapes);
    }

    /// <summary>Plays one step.</summary>
    public void Step(RoomVisit visit, float seconds)
    {
        Fighter heroine = visit.Heroine;
        bool isRunning = Vector2.Distance(visit.Feet, visit.PreviousFeet) > LeastRunningSpeed * seconds && !heroine.IsCarried;
        actor.Player.Play(isRunning ? Running : Standing);

        // Her legs go on running below a swing or a throw. While she rolls, digs or falls, her whole body does it.
        bool isSwinging = heroine.Move == visit.Tool.Swing;
        bool isThrowing = heroine.Move == visit.Jar.Move;
        actor.Player.UseOverFor(Legs, isRunning && (isSwinging || isThrowing) ? 0f : 1f);
        LeadMovement(heroine, visit.Files.Moves);

        // She holds the tool of a swing until it ends.
        if (heroine.Move is null || isSwinging)
        {
            actor.Chosen = visit.Tool.Name;
        }

        bool isPale = heroine.IsSafeAfterHit && !heroine.IsBeaten && heroine.SecondsSinceHit * BlinksPerSecond % 1f > 0.5f;
        actor.Tint = isPale ? Blinking : Color.White;
        actor.Step(RoomShapes.ToWorld(visit.Feet), RoomShapes.ToGround(visit.Heading), seconds);
        FootDown = !isRunning ? null : actor.Player.HasReached(LeftFootDown) ? true : actor.Player.HasReached(RightFootDown) ? false : null;
    }

    /// <summary>Finds a joint as it is seen, such as the blade.</summary>
    public Vector3 FindJoint(string joint, Camera camera)
    {
        return actor.FindJoint(joint, camera);
    }

    /// <summary>Draws her. A line shows where she is behind a wall.</summary>
    public void Draw(in FigureDrawing drawing, FigurePainter painter, RoomVisit visit)
    {
        Vector3 feet = RoomShapes.ToWorld(Vector2.Lerp(visit.PreviousFeet, visit.Feet, drawing.Blend));
        painter.Draw(drawing, actor, Look, entry, feet);
        DrawHidden(drawing.Frame, painter.DarkShapes);
    }

    private void LeadMovement(Fighter heroine, MovesFile moves)
    {
        if (heroine.IsBeaten)
        {
            actor.Player.LeadOver(BeingBeaten, heroine.BeatenProgress);
        }
        else if (heroine.Move is string move)
        {
            actor.Player.LeadOver(move, MoveTiming.Find(model.Movements[move], moves.GetMove(move), heroine.PartIndex, heroine.PartProgress));
        }
        else if (heroine.SecondsSinceHit < SecondsOfHit)
        {
            actor.Player.LeadOver(BeingHit, heroine.SecondsSinceHit / SecondsOfHit);
        }
    }

    /// <summary>
    /// Shows where she is behind a wall. The lines around all of her parts have to come first, because the insides then cover those between the parts.
    /// </summary>
    private void DrawHidden(Frame frame, ReadOnlySpan<Sprite> darkShapes)
    {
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
}
