// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The ground of a place that remembers what went over it: the figure or the car of an effect with marks, the ball of a meadow and the mouse.</summary>
internal sealed class MarksScene
{
    /// <summary>How far marks reach to each side, which is as far as a memory with fine cells can.</summary>
    public const float Reach = 11.9f;
    private const float StepSeconds = 1f / 60f;

    private readonly MeadowScene? meadow;
    private readonly MarkTrail trail;
    private readonly MarkWalker? walker;
    private readonly MarkPen pen = new();
    private readonly Func<Vector2, Vector3> findGround;
    private MarksValues? values;
    private EffectMarks? marks;

    /// <param name="walk">Where somebody walks, or null for a place where nobody does.</param>
    /// <param name="meadow">The meadow of the place with its ball, or null.</param>
    public MarksScene(WalkEntry? walk, MeadowScene? meadow)
    {
        this.meadow = meadow;
        walker = walk is null ? null : new MarkWalker(walk);
        trail = new MarkTrail(Reach, meadow is null ? 0f : meadow.Ball.Radius * 2f);
        findGround = FindGround;
        LeaveBall(StepSeconds);
    }

    public GroundMemory Memory => trail.Memory;

    /// <summary>Whether the effect brings marks of its own, which the mouse can leave too.</summary>
    public bool HasMarks => marks is not null;

    /// <summary>Who walks or drives, or null when nobody does.</summary>
    public MarkWalker? Walker => marks is null ? null : walker;

    /// <summary>Uses an effect. Marks that are already there take the new values.</summary>
    /// <param name="shown">The effect with its controls used.</param>
    public void SetUp(EffectFile shown)
    {
        if (shown.Marks == values)
        {
            return;
        }

        values = shown.Marks;
        marks = values is null ? null : new EffectMarks(shown);

        if (marks is not null && (walker?.SetUp(marks) ?? false))
        {
            trail.Clear();
            LeaveBall(StepSeconds);
        }

        trail.SetUp(marks);
    }

    /// <summary>Begins again on fresh ground.</summary>
    public void Restart()
    {
        trail.Clear();
        walker?.Restart();
        pen.Begin(null);
        LeaveBall(StepSeconds);
    }

    /// <summary>Lets the figure or the car go around once, so that its marks are there from the beginning.</summary>
    public void Settle()
    {
        if (Walker is not MarkWalker goes)
        {
            return;
        }

        for (float gone = 0f; gone < goes.SecondsForRound; gone += StepSeconds)
        {
            goes.Step(StepSeconds, trail);
            trail.Step(StepSeconds);
        }
    }

    /// <summary>Lets time go by. Call it after the step of the meadow.</summary>
    public void Step(float seconds)
    {
        Walker?.Step(seconds, trail);
        LeaveBall(seconds);
        trail.Step(seconds);
    }

    /// <summary>Begins to leave marks with the mouse.</summary>
    /// <returns>Whether there is ground near enough, below the mouse.</returns>
    public bool BeginDrawing(Camera camera, Vector2 spot, ScreenSize view)
    {
        Vector2? place = marks is null ? null : FindBelow(camera, spot, view);
        pen.Begin(place);
        return place is not null;
    }

    /// <summary>Leaves marks up to where the mouse is now. Call it once in every step.</summary>
    public void DrawTo(Camera camera, Vector2 spot, ScreenSize view)
    {
        if (marks is null || FindBelow(camera, spot, view) is not Vector2 place)
        {
            pen.Begin(null);
            return;
        }

        pen.DrawTo(place, marks, trail, StepSeconds);
    }

    /// <summary>Draws who walks or drives.</summary>
    public void Draw(Frame frame, Backdrops backdrops, Vector3 eye)
    {
        Walker?.Draw(frame, backdrops, findGround, eye);
    }

    private void LeaveBall(float seconds)
    {
        if (meadow?.Ball is MeadowBall ball && (ball.HasMoved || trail.Count == 0))
        {
            trail.Roll(ball.PreviousPlace, ball.Place, seconds);
        }
    }

    private Vector2? FindBelow(Camera camera, Vector2 spot, ScreenSize view)
    {
        Vector3? found = meadow is null ? camera.ScreenToGround(spot, view, 0f) : meadow.Land.FindBelow(camera, spot, view, above: 0f);
        return found is Vector3 place && new Vector2(place.X, place.Z).Length() < Reach ? new Vector2(place.X, place.Z) : null;
    }

    private Vector3 FindGround(Vector2 place)
    {
        return meadow is null ? new Vector3(place.X, 0f, place.Y) : meadow.Land.FindPlace(place.X, place.Y);
    }
}
