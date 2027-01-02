// 270101_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>
/// A thing that goes to a goal softly, with its place, its turn and its size together. It is for a <see cref="Pose"/> what
/// <see cref="SmoothedValue"/> is for a number.
/// </summary>
/// <remarks>
/// Call <see cref="StepTo"/> in every step and say where the thing should be. The goal may be another one each time, so it can turn
/// around on the way without a jerk. Draw it at <see cref="GetBetween"/>. It makes no garbage.
/// </remarks>
public sealed class SmoothedPose
{
    /// <summary>Less than this is not seen, in units. A thing that is only a few hundredths of a unit large needs more.</summary>
    private const float SeenDistance = 0.01f;

    private readonly SmoothedValue x;
    private readonly SmoothedValue y;
    private readonly SmoothedValue z;
    private readonly SmoothedValue scale;
    private readonly SmoothedTurn turn;
    private readonly float stepSeconds;
    private Pose previous;
    private float secondsToWait;

    /// <summary>Makes a thing that stands still.</summary>
    /// <param name="start">Where the thing is at first.</param>
    /// <param name="secondsBehind">
    /// How far it stays behind a goal that moves evenly, in seconds. With 0 it is always at the goal. A goal that stands still is
    /// almost reached after about three times as long.
    /// </param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is below 0, or when there is not even one step.</exception>
    /// <exception cref="ArgumentException">Thrown when the start is not a complete pose, such as one without a rotation.</exception>
    public SmoothedPose(in Pose start, float secondsBehind, int stepsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stepsPerSecond, 1);
        stepSeconds = 1f / stepsPerSecond;
        x = new SmoothedValue(secondsBehind, stepsPerSecond);
        y = new SmoothedValue(secondsBehind, stepsPerSecond);
        z = new SmoothedValue(secondsBehind, stepsPerSecond);
        scale = new SmoothedValue(secondsBehind, stepsPerSecond);
        turn = new SmoothedTurn(start.Rotation, secondsBehind, stepsPerSecond);
        JumpTo(start);
    }

    /// <summary>Gets or sets how far the thing stays behind a goal that moves evenly, in seconds.</summary>
    /// <remarks>It can change on the way, such as for a thing that is let go. The thing keeps its speed then.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is below 0.</exception>
    public float SecondsBehind
    {
        get => x.SecondsBehind;
        set
        {
            x.SecondsBehind = value;
            y.SecondsBehind = value;
            z.SecondsBehind = value;
            scale.SecondsBehind = value;
            turn.SecondsBehind = value;
        }
    }

    /// <summary>Gets where the thing is after the last step.</summary>
    public Pose Value { get; private set; }

    /// <summary>Gets how fast it moves, in units each second.</summary>
    public Vector3 Velocity => new(x.Speed, y.Speed, z.Speed);

    /// <summary>Gets whether the thing still waits where it is, although it has a goal.</summary>
    public bool IsWaiting => secondsToWait > 0f;

    /// <summary>Gets whether the thing is at the goal of the last step, or so close that nobody could see the rest of the way.</summary>
    public bool IsAtGoal { get; private set; } = true;

    /// <summary>Lets the thing stay where it is for a while, such as until others have begun to move.</summary>
    /// <param name="seconds">How long. When <see cref="SecondsBehind"/> is 0, it does not wait.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is below 0.</exception>
    public void Wait(float seconds)
    {
        NumberCheck.ThrowIfBelowZero(seconds, nameof(seconds));
        secondsToWait = seconds;
    }

    /// <summary>Goes one step nearer to a goal, or waits.</summary>
    /// <param name="goal">Where the thing should be, which can be another place in every step.</param>
    /// <param name="hop">
    /// How much higher than the goal it flies for each unit that it is still away along the ground, so that it goes there in an arc.
    /// Up is Y. 0 is a straight way.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when the goal is not a complete pose, or the hop is not an ordinary number.</exception>
    public void StepTo(in Pose goal, float hop = 0f)
    {
        goal.ThrowIfWrong();
        NumberCheck.ThrowIfNotFinite(hop, nameof(hop));
        bool isAlwaysAtGoal = SecondsBehind == 0f;
        previous = Value;
        secondsToWait = isAlwaysAtGoal ? 0f : secondsToWait - stepSeconds;

        if (IsWaiting)
        {
            IsAtGoal = false;
            return;
        }

        Vector3 way = goal.Position - Value.Position;
        float height = goal.Position.Y + (hop * new Vector2(way.X, way.Z).Length());
        x.StepTo(goal.Position.X);
        y.StepTo(isAlwaysAtGoal ? goal.Position.Y : height);
        z.StepTo(goal.Position.Z);
        scale.StepTo(goal.Scale);
        turn.StepTo(goal.Rotation);
        Value = new Pose(new Vector3(x.Value, y.Value, z.Value), turn.Value, scale.Value);
        IsAtGoal = IsNear(goal, SeenDistance);
    }

    /// <summary>Puts the thing somewhere at once, where it stands still.</summary>
    /// <param name="pose">The new place.</param>
    /// <exception cref="ArgumentException">Thrown when it is not a complete pose.</exception>
    public void JumpTo(in Pose pose)
    {
        pose.ThrowIfWrong();
        x.JumpTo(pose.Position.X);
        y.JumpTo(pose.Position.Y);
        z.JumpTo(pose.Position.Z);
        scale.JumpTo(pose.Scale);
        turn.JumpTo(pose.Rotation);
        Value = pose;
        previous = pose;
        IsAtGoal = true;
        secondsToWait = 0f;
    }

    /// <summary>Says whether the thing is close to a place, such as to let something happen a little before it arrives.</summary>
    /// <param name="goal">The place.</param>
    /// <param name="distance">
    /// How far away still counts, in units. The scale may be off by the same number, and the turn by a little less than 90 degrees at
    /// 0.3 and by 16 degrees at 0.01.
    /// </param>
    /// <returns>True when place, turn and size are all that close.</returns>
    public bool IsNear(in Pose goal, float distance)
    {
        return Vector3.Distance(Value.Position, goal.Position) <= distance
            && MathF.Abs(Value.Scale - goal.Scale) <= distance
            && 1f - MathF.Abs(Quaternion.Dot(Value.Rotation, goal.Rotation)) <= distance;
    }

    /// <summary>Finds where to draw the thing, for a picture between the last two steps.</summary>
    /// <param name="blend">How far the picture is between the two, from 0 to 1. It is <see cref="Frame.Blend"/>.</param>
    /// <returns>The pose at that moment.</returns>
    public Pose GetBetween(float blend)
    {
        return Pose.Blend(previous, Value, blend);
    }
}
