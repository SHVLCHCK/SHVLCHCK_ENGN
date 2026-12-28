// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CallASpade.Moving;

/// <summary>A thing in the 3D space that goes to a goal softly. The goal may be another one in every step, so it can turn around on the way.</summary>
/// <remarks>It decides nothing: whoever uses it says in every step where the thing should be. It makes no garbage.</remarks>
internal sealed class SmoothedPose
{
    /// <summary>Less than this is not seen, in units.</summary>
    private const float SeenDistance = 0.01f;

    private readonly SmoothedValue x;
    private readonly SmoothedValue y;
    private readonly SmoothedValue z;
    private readonly SmoothedValue scale;
    private readonly SmoothedTurn turn;
    private readonly float stepSeconds;
    private Pose previous;
    private float secondsToWait;

    /// <param name="start">Where the thing is at first.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public SmoothedPose(in Pose start, int stepsPerSecond)
    {
        stepSeconds = 1f / stepsPerSecond;
        x = new SmoothedValue(secondsBehind: 0f, stepsPerSecond);
        y = new SmoothedValue(secondsBehind: 0f, stepsPerSecond);
        z = new SmoothedValue(secondsBehind: 0f, stepsPerSecond);
        scale = new SmoothedValue(secondsBehind: 0f, stepsPerSecond);
        turn = new SmoothedTurn(start.Rotation, stepsPerSecond);
        JumpTo(start);
    }

    /// <summary>Where the thing is after the last step.</summary>
    public Pose Value { get; private set; }

    /// <summary>How fast it moves, in units each second.</summary>
    public Vector3 Speed => new(x.Speed, y.Speed, z.Speed);

    /// <summary>True while the thing stays where it is, although it has a goal.</summary>
    public bool IsWaiting => secondsToWait > 0f;

    /// <summary>True when nobody could see the rest of the way to the last goal.</summary>
    public bool IsAtGoal { get; private set; } = true;

    /// <summary>Lets the thing stay where it is for a while, such as until others have begun to move.</summary>
    /// <param name="seconds">How long. A goal that it should reach at once ends the wait.</param>
    public void Wait(float seconds)
    {
        secondsToWait = seconds;
    }

    /// <summary>Goes one step nearer to a goal, or waits.</summary>
    /// <param name="goal">Where the thing should be.</param>
    /// <param name="secondsBehind">How far it stays behind a goal that moves evenly, in seconds. With 0 it is there at once.</param>
    /// <param name="hop">How much higher than the goal it flies for each unit that it is still away along the ground.</param>
    public void StepTo(in Pose goal, float secondsBehind, float hop = 0f)
    {
        previous = Value;
        secondsToWait = secondsBehind > 0f ? secondsToWait - stepSeconds : 0f;

        if (IsWaiting)
        {
            IsAtGoal = false;
            return;
        }

        Vector3 way = goal.Position - Value.Position;
        float height = goal.Position.Y + (hop * new Vector2(way.X, way.Z).Length());
        Move(x, goal.Position.X, secondsBehind);
        Move(y, secondsBehind > 0f ? height : goal.Position.Y, secondsBehind);
        Move(z, goal.Position.Z, secondsBehind);
        Move(scale, goal.Scale, secondsBehind);
        turn.StepTo(goal.Rotation, secondsBehind);
        Value = new Pose(new Vector3(x.Value, y.Value, z.Value), turn.Value, scale.Value);
        IsAtGoal = IsNear(goal, SeenDistance);
    }

    /// <summary>Puts the thing somewhere at once, where it stands still.</summary>
    public void JumpTo(in Pose pose)
    {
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

    /// <summary>Says whether the thing is so close to a place that nobody sees the rest of the way.</summary>
    /// <param name="goal">The place.</param>
    /// <param name="distance">How far away still counts, in units. The turn and the size may be off by as much.</param>
    public bool IsNear(in Pose goal, float distance)
    {
        return Vector3.Distance(Value.Position, goal.Position) <= distance
            && MathF.Abs(Value.Scale - goal.Scale) <= distance
            && 1f - MathF.Abs(Quaternion.Dot(Value.Rotation, goal.Rotation)) <= distance;
    }

    /// <summary>Finds where the thing is for a picture between the last two steps.</summary>
    /// <param name="blend">How far the picture is between the two, from 0 to 1.</param>
    public Pose GetBetween(float blend)
    {
        return Pose.Blend(previous, Value, blend);
    }

    private static void Move(SmoothedValue number, float goal, float secondsBehind)
    {
        number.SecondsBehind = secondsBehind;
        number.StepTo(goal);
    }
}
