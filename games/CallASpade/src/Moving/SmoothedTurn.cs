// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CallASpade.Moving;

/// <summary>A rotation that goes to a goal softly, on the shorter way. The goal may be another one in every step.</summary>
/// <remarks>
/// Its four numbers go to the goal one by one, and are then made into a rotation again. For the short times that things in a game need to
/// turn, nobody can see the difference to a turn with an even speed.
/// </remarks>
internal sealed class SmoothedTurn
{
    /// <summary>The four numbers are never this small on the way to a goal that stands still. Below it they say nothing.</summary>
    private const float LeastLength = 0.05f;

    private readonly SmoothedValue x;
    private readonly SmoothedValue y;
    private readonly SmoothedValue z;
    private readonly SmoothedValue w;

    /// <param name="start">How the thing is turned at first.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public SmoothedTurn(Quaternion start, int stepsPerSecond)
    {
        x = new SmoothedValue(secondsBehind: 0f, stepsPerSecond);
        y = new SmoothedValue(secondsBehind: 0f, stepsPerSecond);
        z = new SmoothedValue(secondsBehind: 0f, stepsPerSecond);
        w = new SmoothedValue(secondsBehind: 0f, stepsPerSecond);
        JumpTo(start);
    }

    /// <summary>How the thing is turned after the last step.</summary>
    public Quaternion Value { get; private set; }

    /// <summary>Goes one step nearer to a goal.</summary>
    /// <param name="goal">The goal.</param>
    /// <param name="secondsBehind">How far it stays behind a goal that turns evenly, in seconds. With 0 it is there at once.</param>
    public void StepTo(Quaternion goal, float secondsBehind)
    {
        // Each rotation can be written in two ways. One of them is nearer.
        Quaternion nearer = Quaternion.Dot(Value, goal) < 0f ? Quaternion.Negate(goal) : goal;
        StepTo(x, nearer.X, secondsBehind);
        StepTo(y, nearer.Y, secondsBehind);
        StepTo(z, nearer.Z, secondsBehind);
        StepTo(w, nearer.W, secondsBehind);

        Quaternion numbers = new(x.Value, y.Value, z.Value, w.Value);

        if (numbers.Length() < LeastLength)
        {
            JumpTo(goal);
        }
        else
        {
            Value = Quaternion.Normalize(numbers);
        }
    }

    /// <summary>Turns the thing at once.</summary>
    public void JumpTo(Quaternion rotation)
    {
        x.JumpTo(rotation.X);
        y.JumpTo(rotation.Y);
        z.JumpTo(rotation.Z);
        w.JumpTo(rotation.W);
        Value = rotation;
    }

    private static void StepTo(SmoothedValue number, float goal, float secondsBehind)
    {
        number.SecondsBehind = secondsBehind;
        number.StepTo(goal);
    }
}
