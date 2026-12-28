// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>A rotation that goes to a goal softly, on the shorter way. It is for a turn what <see cref="SmoothedValue"/> is for a number.</summary>
/// <remarks>
/// Call <see cref="StepTo"/> in every step. The goal may be another one each time. The four numbers of the rotation go to the goal one by one, and are then made into a rotation again. For the short times that things in a game need to
/// turn, nobody can see the difference to a turn with an even speed. It makes no garbage.
/// </remarks>
public sealed class SmoothedTurn
{
    /// <summary>The four numbers are never this small on the way to a goal that stands still. Below it they say nothing.</summary>
    private const float LeastLength = 0.05f;

    private readonly SmoothedValue x;
    private readonly SmoothedValue y;
    private readonly SmoothedValue z;
    private readonly SmoothedValue w;

    /// <summary>Makes a rotation that stands still.</summary>
    /// <param name="start">How the thing is turned at first.</param>
    /// <param name="secondsBehind">How far it stays behind a goal that turns evenly, in seconds. With 0 it is always at the goal.</param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is below 0, or when there is not even one step.</exception>
    /// <exception cref="ArgumentException">Thrown when the start is not a rotation.</exception>
    public SmoothedTurn(Quaternion start, float secondsBehind, int stepsPerSecond)
    {
        x = new SmoothedValue(secondsBehind, stepsPerSecond);
        y = new SmoothedValue(secondsBehind, stepsPerSecond);
        z = new SmoothedValue(secondsBehind, stepsPerSecond);
        w = new SmoothedValue(secondsBehind, stepsPerSecond);
        JumpTo(start);
    }

    /// <summary>Gets or sets how far it stays behind a goal that turns evenly, in seconds. It can change on the way.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is below 0.</exception>
    public float SecondsBehind
    {
        get => x.SecondsBehind;
        set
        {
            x.SecondsBehind = value;
            y.SecondsBehind = value;
            z.SecondsBehind = value;
            w.SecondsBehind = value;
        }
    }

    /// <summary>Gets how the thing is turned after the last step.</summary>
    public Quaternion Value { get; private set; }

    /// <summary>Goes one step nearer to a goal.</summary>
    /// <param name="goal">The goal, which can be another one in every step.</param>
    /// <exception cref="ArgumentException">Thrown when the goal is not a rotation.</exception>
    public void StepTo(Quaternion goal)
    {
        NumberCheck.ThrowIfNotRotation(goal, nameof(goal));

        // Each rotation can be written in two ways. One of them is nearer.
        Quaternion nearer = Quaternion.Dot(Value, goal) < 0f ? Quaternion.Negate(goal) : goal;
        x.StepTo(nearer.X);
        y.StepTo(nearer.Y);
        z.StepTo(nearer.Z);
        w.StepTo(nearer.W);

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

    /// <summary>Turns the thing at once. It then stands still.</summary>
    /// <param name="rotation">How it is turned.</param>
    /// <exception cref="ArgumentException">Thrown when it is not a rotation.</exception>
    public void JumpTo(Quaternion rotation)
    {
        NumberCheck.ThrowIfNotRotation(rotation, nameof(rotation));
        x.JumpTo(rotation.X);
        y.JumpTo(rotation.Y);
        z.JumpTo(rotation.Z);
        w.JumpTo(rotation.W);
        Value = rotation;
    }
}
