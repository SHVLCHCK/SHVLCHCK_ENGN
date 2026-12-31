// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;
using Shvlchck.MapRooms;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>The figure of the heroine. It shows what the rules say.</summary>
internal sealed class HeroineFigure
{
    private const string Standing = "stand";
    private const string Running = "run";
    private const string BeingHit = "hit";
    private const string BeingBeaten = "beaten";
    private const string Eating = "eat";
    private const string Climbing = "climb-rope";
    private const string Legs = "legs";
    private const string RightFootDown = "right-foot-down";
    private const string LeftFootDown = "left-foot-down";

    /// <summary>In tiles per second. Below it, she stands, such as in front of a wall.</summary>
    private const float LeastRunningSpeed = 0.4f;

    /// <summary>After a hit, she blinks this many times in a second, for as long as nothing can hit her.</summary>
    private const float BlinksPerSecond = 7f;
    private const float SecondsOfHit = 0.3f;

    /// <summary>The parts with this name show while she wears no other boots.</summary>
    private const string OwnBoots = "own-boots";

    /// <summary>In tiles per second: how quickly she climbs, and how quickly she comes to the rope.</summary>
    private const float ClimbingSpeed = 1.7f;
    private const float SpeedToRope = 3f;

    /// <summary>She holds the rope this far in front of her, in tiles.</summary>
    private const float RopeInFront = 0.16f;

    private static readonly Color Blinking = new(0.55f, 0.55f, 0.6f);

    private readonly FigureEntry entry;
    private readonly HiddenLook hidden;
    private readonly JointedFigure model;
    private readonly JointedActor actor;
    private readonly float secondsOfEating;
    private Vector2? placeAtRope;
    private float climbed;

    /// <param name="look">How she looks.</param>
    /// <param name="model">Her figure with its movements.</param>
    public HeroineFigure(LookFile look, JointedFigure model)
    {
        entry = look.Heroine;
        hidden = look.Hidden;
        this.model = model;
        secondsOfEating = model.Movements[Eating].Seconds ?? 0f;
        actor = new JointedActor(model, Standing, Vector3.Zero, Vector2.UnitY, entry.Height);
    }

    /// <summary>What effects do to her.</summary>
    public FigureLook Look { get; } = new();

    /// <summary>The foot that came down in the last step while she runs: true for the left one, false for the right one, and null for none.</summary>
    public bool? FootDown { get; private set; }

    /// <summary>Whether the parts with this name show now, such as a hat that she wears.</summary>
    public bool Shows(string name)
    {
        return actor.Chosen.Contains(name);
    }

    /// <summary>Stands where a visit begins.</summary>
    public void Begin(RoomVisit visit)
    {
        Look.Restore();
        actor.Restart(Standing, RoomShapes.ToWorld(visit.Feet), RoomShapes.ToGround(visit.Heading));
        Choose(visit.Tool.Name, visit.Belongings);
        FootDown = null;
        placeAtRope = null;
        climbed = 0f;
    }

    /// <summary>Stands where she comes into the village.</summary>
    /// <param name="feet">Where that is.</param>
    /// <param name="heading">Where she looks.</param>
    /// <param name="tool">The tool in her hands.</param>
    /// <param name="belongings">What she wears.</param>
    public void Begin(Vector2 feet, Vector2 heading, string tool, Belongings belongings)
    {
        Look.Restore();
        actor.Restart(Standing, RoomShapes.ToWorld(feet), RoomShapes.ToGround(heading));
        Choose(tool, belongings);
        actor.Tint = Color.White;
        FootDown = null;
    }

    /// <summary>Plays one step in the village, where she only walks.</summary>
    /// <param name="feet">Where she is.</param>
    /// <param name="previousFeet">Where she was in the step before.</param>
    /// <param name="heading">Where she looks.</param>
    /// <param name="tool">The tool in her hands, which she may have changed at her chest.</param>
    /// <param name="belongings">What she wears.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Walk(Vector2 feet, Vector2 previousFeet, Vector2 heading, string tool, Belongings belongings, float seconds)
    {
        Choose(tool, belongings);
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
        actor.Player.UseOverFor(Legs, isRunning && (isSwinging || isThrowing || IsEating(visit)) ? 0f : 1f);
        LeadMovement(visit);
        Choose(visit.Tool.Name, visit.Belongings);

        if (isThrowing && heroine.Part is WindUpPart)
        {
            // The jar is in her hand until it flies.
            actor.Chosen.Add(visit.Jar.Move);
        }
        else if (IsEating(visit))
        {
            actor.Chosen.Add(CarryingRules.Cake);
        }

        bool isPale = heroine.IsSafeAfterHit && !heroine.IsBeaten && heroine.SecondsSinceHit * BlinksPerSecond % 1f > 0.5f;
        actor.Tint = isPale ? Blinking : Color.White;
        actor.Step(RoomShapes.ToWorld(visit.Feet), RoomShapes.ToGround(visit.Heading), seconds);
        FootDown = !isRunning ? null : actor.Player.HasReached(LeftFootDown) ? true : actor.Player.HasReached(RightFootDown) ? false : null;
    }

    /// <summary>
    /// Climbs the rope behind the menu that ends a night. It is only something to look at: the visit is over, and so nothing in the rules changes.
    /// </summary>
    /// <param name="visit">The visit that ended.</param>
    /// <param name="rope">Where the rope hangs.</param>
    /// <param name="toViewer">Where the viewer is, as a direction on the map.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Climb(RoomVisit visit, Vector2 rope, Vector2 toViewer, float seconds)
    {
        Vector2 goal = rope + (toViewer * RopeInFront);
        Vector2 feet = placeAtRope ?? visit.Feet;
        float way = Vector2.Distance(feet, goal);
        feet = way <= SpeedToRope * seconds ? goal : feet + ((goal - feet) * (SpeedToRope * seconds / way));
        placeAtRope = feet;
        climbed += feet == goal ? ClimbingSpeed * seconds : 0f;

        // She needs both hands.
        Choose(visit.Tool.Name, visit.Belongings);
        actor.Chosen.Remove(visit.Tool.Name);
        actor.Tint = Color.White;
        actor.Player.Play(Climbing);
        actor.Step(RoomShapes.ToWorld(feet, climbed), RoomShapes.ToGround(-toViewer), seconds);
    }

    /// <summary>Finds a joint as it is seen, such as the blade.</summary>
    public Vector3 FindJoint(string joint, Camera camera)
    {
        return actor.FindJoint(joint, camera);
    }

    /// <summary>Draws her. A line shows where she is behind a wall.</summary>
    public void Draw(in FigureDrawing drawing, FigurePainter painter, RoomVisit visit)
    {
        Vector3 feet = RoomShapes.ToWorld(placeAtRope ?? Vector2.Lerp(visit.PreviousFeet, visit.Feet, drawing.Blend), climbed);
        painter.Draw(drawing, actor, Look, entry, feet);
        DrawHidden(drawing.Frame, painter.DarkShapes);
    }

    /// <summary>Finds out which of the parts show that are not always there.</summary>
    private void Choose(string tool, Belongings belongings)
    {
        actor.Chosen.Clear();
        actor.Chosen.Add(tool);
        actor.Chosen.Add(belongings.Boots ?? OwnBoots);

        if (belongings.Hat is string hat)
        {
            actor.Chosen.Add(hat);
        }
    }

    /// <summary>Whether she just ate a cake and does nothing else with her hands.</summary>
    private bool IsEating(RoomVisit visit)
    {
        return visit.News.Kind == CarryingNewsKind.Ate
            && visit.Heroine is { Move: null, IsBeaten: false }
            && visit.Heroine.SecondsSinceHit >= SecondsOfHit
            && visit.SecondsSinceNews < secondsOfEating;
    }

    private void LeadMovement(RoomVisit visit)
    {
        Fighter heroine = visit.Heroine;
        MovesFile moves = visit.Files.Moves;

        if (heroine.IsBeaten)
        {
            actor.Player.LeadOver(BeingBeaten, heroine.BeatenProgress);
        }
        else if (heroine.Move is string move)
        {
            float moment = model.Movements[move].FindMoment(moves.GetMove(move), static part => part.KindName, heroine.PartIndex, heroine.PartProgress);
            actor.Player.LeadOver(move, moment);
        }
        else if (heroine.SecondsSinceHit < SecondsOfHit)
        {
            actor.Player.LeadOver(BeingHit, heroine.SecondsSinceHit / SecondsOfHit);
        }
        else if (IsEating(visit))
        {
            actor.Player.LeadOver(Eating, visit.SecondsSinceNews / secondsOfEating);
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
