// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>
/// The memory of the ground of a place, and everything that went over it lately. When somebody drags a slider, the same way is gone again with the new
/// values, so that they see at once what the slider does.
/// </summary>
internal sealed class MarkTrail
{
    /// <summary>A small car leaves so many in about half a minute.</summary>
    public const int MostTraces = 2400;

    /// <summary>What the grass and the snow of a place do when the effect brings no marks of its own.</summary>
    private const float UsualSecondsToRise = 60f;
    private const float UsualDepth = 0.08f;
    private const float UsualEdge = 0.2f;

    private readonly Trace[] traces = new Trace[MostTraces];
    private readonly float ballWidth;
    private EffectMarks? marks;
    private int first;
    private int count;
    private double seconds;

    /// <param name="reach">How far marks reach to each side of the middle.</param>
    /// <param name="ballWidth">How wide the ball of the place is, or 0 when it has none.</param>
    public MarkTrail(float reach, float ballWidth)
    {
        Memory = new GroundMemory(reach);
        this.ballWidth = ballWidth;
        UseUsualValues();
    }

    /// <summary>What went over the ground.</summary>
    private enum TraceKind
    {
        Mark,
        Stir,
        Ball,
    }

    public GroundMemory Memory { get; }

    /// <summary>How many of the last marks it still knows.</summary>
    public int Count => count;

    /// <summary>Uses the marks of an effect, or the usual ones for null, and makes those that are there again.</summary>
    public void SetUp(EffectMarks? newMarks)
    {
        marks = newMarks;
        UseUsualValues();
        marks?.SetUp(Memory);
        MakeAgain();
    }

    /// <summary>Forgets everything.</summary>
    public void Clear()
    {
        Memory.Clear();
        first = 0;
        count = 0;
        seconds = 0d;
    }

    /// <summary>Lets marks fill up.</summary>
    public void Step(float stepSeconds)
    {
        seconds += stepSeconds;
        Memory.Step(stepSeconds);
    }

    /// <summary>Leaves a mark of the effect.</summary>
    public void Press(Vector2 from, Vector2 to, bool isLeft, float rolled)
    {
        Add(new Trace(TraceKind.Mark, from, to, isLeft, rolled, seconds));
    }

    /// <summary>Opens the fog.</summary>
    public void Stir(Vector2 place, Vector2 velocity)
    {
        Add(new Trace(TraceKind.Stir, place, velocity, IsLeft: false, Rolled: 0f, seconds));
    }

    /// <summary>Leaves the trace of the ball, which also opens the fog.</summary>
    /// <param name="from">Where it was.</param>
    /// <param name="to">Where it is.</param>
    /// <param name="stepSeconds">How long it took.</param>
    public void Roll(Vector2 from, Vector2 to, float stepSeconds)
    {
        Add(new Trace(TraceKind.Ball, from, to, IsLeft: false, stepSeconds, seconds));
    }

    private void UseUsualValues()
    {
        Memory.MostDepth = UsualDepth;
        Memory.Edge = UsualEdge;
        Memory.SecondsToFill = null;
        Memory.SecondsToRise = UsualSecondsToRise;
    }

    private void Add(in Trace trace)
    {
        if (count == MostTraces)
        {
            first = (first + 1) % MostTraces;
            count--;
        }

        traces[(first + count) % MostTraces] = trace;
        count++;
        Leave(trace);
    }

    private void MakeAgain()
    {
        Memory.Clear();
        double reached = count > 0 ? traces[first].Seconds : seconds;

        for (int index = 0; index < count; index++)
        {
            Trace trace = traces[(first + index) % MostTraces];
            Memory.Step((float)(trace.Seconds - reached));
            reached = trace.Seconds;
            Leave(trace);
        }

        Memory.Step((float)(seconds - reached));
    }

    private void Leave(in Trace trace)
    {
        switch (trace.Kind)
        {
            case TraceKind.Mark:
                marks?.Press(Memory, trace.From, trace.To, trace.IsLeft, trace.Rolled);
                break;

            case TraceKind.Stir:
                marks?.Stir(Memory, trace.From, trace.To);
                break;

            default:
                LeaveBall(trace);
                break;
        }
    }

    private void LeaveBall(in Trace trace)
    {
        // Only the lower part of a ball touches the ground.
        const float PartOnGround = 0.32f;
        Memory.Press(GroundPress.Round(trace.From, trace.To, ballWidth * PartOnGround) with { Depth = Memory.MostDepth });
        Vector2 velocity = trace.Rolled > 0f ? (trace.To - trace.From) / trace.Rolled : Vector2.Zero;
        Memory.Stir(trace.To, velocity, ballWidth);
    }

    /// <summary>One thing that went over the ground.</summary>
    /// <param name="Kind">What it was.</param>
    /// <param name="From">Where it began.</param>
    /// <param name="To">Where it ended. For fog, how fast it was.</param>
    /// <param name="IsLeft">Whether it was a left foot.</param>
    /// <param name="Rolled">How far a wheel had rolled. For a ball, how long the way took.</param>
    /// <param name="Seconds">When it was.</param>
    private readonly record struct Trace(TraceKind Kind, Vector2 From, Vector2 To, bool IsLeft, float Rolled, double Seconds);
}
