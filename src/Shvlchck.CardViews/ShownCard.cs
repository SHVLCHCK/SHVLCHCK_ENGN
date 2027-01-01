// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.CardViews;

/// <summary>A card as the picture shows it, which can still be on its way.</summary>
public sealed class ShownCard
{
    /// <summary>This close to its place, a card that flew has arrived.</summary>
    private const float ArrivedDistance = 0.1f;

    private readonly SmoothedPose movement;
    private bool hasSetOff = true;

    internal ShownCard(int? card, int place, in Pose pose, int stepsPerSecond)
    {
        Card = card;
        Place = place;
        From = place;
        movement = new SmoothedPose(pose, secondsBehind: 0f, stepsPerSecond);
    }

    /// <summary>
    /// Gets the number of the card, or null when nobody may know which one it is. Draw it with a back on both sides then. A card that is
    /// turned over forgets its number as soon as its front is gone.
    /// </summary>
    public int? Card { get; internal set; }

    /// <summary>Gets the number of the place where the card belongs, although it may not be there yet.</summary>
    public int Place { get; private set; }

    /// <summary>Gets the number of the place that it left last.</summary>
    public int From { get; private set; }

    /// <summary>Gets whether it is on the way from one place to another.</summary>
    public bool IsFlying { get; private set; }

    /// <summary>Gets whether it still lies where it was, because others set off first.</summary>
    public bool IsWaiting => !hasSetOff;

    /// <summary>Gets whether the player carries it now.</summary>
    public bool IsCarried { get; internal set; }

    /// <summary>Gets whether its front is up, or more than half of it can be seen.</summary>
    public bool IsFrontUp => IsUp(movement.Value);

    /// <summary>Gets where it is after the last step.</summary>
    public Pose Pose => movement.Value;

    internal bool IsMoving => !movement.IsAtGoal;

    internal Vector3 Speed => movement.Speed;

    /// <summary>Finds where to draw the card, for a picture between the last two steps.</summary>
    /// <param name="blend">How far the picture is between the two, from 0 to 1. It is <see cref="Frame.Blend"/>.</param>
    /// <returns>Where it is at that moment. <see cref="FlatCard.From"/> turns it into a flat picture.</returns>
    public Pose GetPose(float blend)
    {
        return movement.GetBetween(blend);
    }

    /// <summary>Sends the card to another place.</summary>
    internal void Fly(int place, float waitSeconds)
    {
        From = Place;
        Place = place;
        IsFlying = true;
        hasSetOff = false;
        movement.Wait(waitSeconds);
    }

    /// <summary>Goes one step nearer to a goal.</summary>
    /// <returns>What can be seen in this step, or null.</returns>
    internal CardMomentKind? StepTo(in Pose goal, float secondsBehind, float hop)
    {
        bool wasFrontUp = IsFrontUp;
        movement.SecondsBehind = secondsBehind;
        movement.StepTo(goal, IsFlying ? hop : 0f);

        if (movement.IsWaiting)
        {
            return null;
        }

        bool isSettingOff = !hasSetOff;
        hasSetOff = true;

        if (IsFlying && movement.IsNear(goal, ArrivedDistance))
        {
            IsFlying = false;
            return CardMomentKind.Arrived;
        }

        return isSettingOff ? CardMomentKind.SetOff
            : !IsFlying && !IsCarried && wasFrontUp != IsFrontUp ? CardMomentKind.TurnedOver
            : null;
    }

    private static bool IsUp(in Pose pose)
    {
        return Vector3.Transform(Vector3.UnitY, pose.Rotation).Y >= 0f;
    }
}
