// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>A thing in a place. It appears and goes away softly, and glides when it is somewhere else in the next place.</summary>
internal sealed class ShownThing
{
    private const float AlmostAway = 0.01f;

    private readonly BlendedValue presence;
    private readonly BlendedValue x;
    private readonly BlendedValue y;

    /// <param name="use">What the place says about it.</param>
    /// <param name="ready">Its pictures.</param>
    /// <param name="secondsBehind">How slowly it changes.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    /// <param name="isThere">True when it is there from the start, and false to let it appear.</param>
    public ShownThing(ThingInPlace use, ReadyThing ready, float secondsBehind, int stepsPerSecond, bool isThere)
    {
        Use = use;
        Ready = ready;
        presence = new BlendedValue(secondsBehind, stepsPerSecond);
        x = new BlendedValue(secondsBehind, stepsPerSecond);
        y = new BlendedValue(secondsBehind, stepsPerSecond);
        presence.JumpTo(isThere ? 1f : 0f);
        x.JumpTo(use.X ?? ready.Thing.X);
        y.JumpTo(use.Y ?? ready.Thing.Y);
    }

    public string Name => Use.Thing;

    public ThingInPlace Use { get; set; }

    public ReadyThing Ready { get; }

    public bool IsLeaving { get; set; }

    public bool IsAway => IsLeaving && presence.Value < AlmostAway;

    public void Step()
    {
        presence.StepTo(IsLeaving ? 0f : 1f);
        x.StepTo(Use.X ?? Ready.Thing.X);
        y.StepTo(Use.Y ?? Ready.Thing.Y);
    }

    /// <summary>Gets how much of it can be seen, from 0 to 1.</summary>
    public float GetPresence(float blend)
    {
        return Math.Clamp(presence.Get(blend), 0f, 1f);
    }

    /// <summary>Gets where its middle is on its layer.</summary>
    public Vector2 GetCenter(float blend)
    {
        return new Vector2(x.Get(blend), y.Get(blend) + (Ready.Height / 2f));
    }
}
