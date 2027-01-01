// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardViews;

/// <summary>How cards move. It can be a part of a data file.</summary>
public sealed record CardMovementSettings
{
    /// <summary>Gets how far a card stays behind when it makes room or comes up, in seconds.</summary>
    [DataValue("How far a card stays behind when it makes room or comes up, in seconds. It is there after about three times as long.", Minimum = 0, Maximum = 5)]
    public required float SecondsBehind { get; init; }

    /// <summary>Gets how far a card stays behind on the way from one place to another, in seconds.</summary>
    [DataValue("The same for a card on the way from one place to another.", Minimum = 0, Maximum = 5)]
    public required float FlySeconds { get; init; }

    /// <summary>Gets how much higher a card flies for each unit that it still has to go.</summary>
    [DataValue("How much higher a card flies for each unit that it still has to go. 0 is a straight way.", Minimum = 0, Maximum = 5)]
    public required float Hop { get; init; }

    /// <summary>Gets how long the next card waits when several set off together, such as while they are dealt, in seconds.</summary>
    [DataValue("How long the next card waits when several set off together, such as while they are dealt, in seconds.", Minimum = 0, Maximum = 5)]
    public required float PauseSeconds { get; init; }

    /// <summary>Gets how long it takes at most until all cards that move together have set off, in seconds.</summary>
    [DataValue("How long it takes at most until all cards that move together have set off, in seconds. A whole deck then has shorter pauses.", Minimum = 0, Maximum = 60)]
    public required float MostPauseSeconds { get; init; }

    /// <summary>Gets how far a card stays behind the mouse that carries it, in seconds.</summary>
    [DataValue("How far a card stays behind the mouse that carries it, in seconds.", Minimum = 0, Maximum = 5)]
    public required float CarrySeconds { get; init; }

    /// <summary>Gets how high above the table the mouse carries a card, in units.</summary>
    [DataValue("How high above the table the mouse carries a card, in units.", Minimum = 0, Maximum = 100)]
    public required float CarryHeight { get; init; }

    /// <summary>Gets how far a carried card leans toward the eye of the player, in degrees.</summary>
    [DataValue("How far a carried card leans toward the eye of the player, in degrees.", Minimum = -90, Maximum = 90)]
    public required float CarryTilt { get; init; }

    /// <summary>Gets how far a carried card tilts at a speed of one unit each second, in degrees.</summary>
    [DataValue("How far the air tilts a carried card at a speed of one unit each second, in degrees.", Minimum = 0, Maximum = 90)]
    public required float LeanDegrees { get; init; }

    /// <summary>Gets how far a carried card tilts at most, in degrees.</summary>
    [DataValue("How far the air tilts a carried card at most, in degrees.", Minimum = 0, Maximum = 90)]
    public required float MostLeanDegrees { get; init; }

    /// <summary>Gets how far a card comes up when the player points at it, in units.</summary>
    [DataValue("How far a card comes up when the player points at it, in units.", Minimum = 0, Maximum = 100)]
    public required float PointedLift { get; init; }

    /// <summary>Gets how far a card comes up that was picked up with a click or a key, in units.</summary>
    [DataValue("How far a card comes up that was picked up with a click, a key or a gamepad, in units.", Minimum = 0, Maximum = 100)]
    public required float ChosenLift { get; init; }

    /// <summary>Gets which part of the usual time movements take for players who chose calm ones.</summary>
    [DataValue("Which part of the usual time movements take for players who chose calm ones. They do not fly in an arc then either.", Minimum = 0, Maximum = 1)]
    public required float CalmShare { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(SecondsBehind, 0f, 5f, nameof(SecondsBehind));
        NumberCheck.ThrowIfOutside(FlySeconds, 0f, 5f, nameof(FlySeconds));
        NumberCheck.ThrowIfOutside(Hop, 0f, 5f, nameof(Hop));
        NumberCheck.ThrowIfOutside(PauseSeconds, 0f, 5f, nameof(PauseSeconds));
        NumberCheck.ThrowIfOutside(MostPauseSeconds, 0f, 60f, nameof(MostPauseSeconds));
        NumberCheck.ThrowIfOutside(CarrySeconds, 0f, 5f, nameof(CarrySeconds));
        NumberCheck.ThrowIfOutside(CarryHeight, 0f, 100f, nameof(CarryHeight));
        NumberCheck.ThrowIfOutside(CarryTilt, -90f, 90f, nameof(CarryTilt));
        NumberCheck.ThrowIfOutside(LeanDegrees, 0f, 90f, nameof(LeanDegrees));
        NumberCheck.ThrowIfOutside(MostLeanDegrees, 0f, 90f, nameof(MostLeanDegrees));
        NumberCheck.ThrowIfOutside(PointedLift, 0f, 100f, nameof(PointedLift));
        NumberCheck.ThrowIfOutside(ChosenLift, 0f, 100f, nameof(ChosenLift));
        NumberCheck.ThrowIfOutside(CalmShare, 0f, 1f, nameof(CalmShare));
    }
}
