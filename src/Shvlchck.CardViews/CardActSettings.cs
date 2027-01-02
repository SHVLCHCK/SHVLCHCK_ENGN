// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.CardViews;

/// <summary>How cards act on the table, such as when one rushes at another. It can be a part of a data file.</summary>
public sealed record CardActSettings
{
    /// <summary>Gets how long a card that attacks takes until it hits, in seconds.</summary>
    [DataValue("How long a card that attacks takes until it hits, in seconds. In the first third of it, it pulls back.", Minimum = 0.02, Maximum = 5)]
    public required float LungeSeconds { get; init; }

    /// <summary>Gets how long it takes to come back, in seconds.</summary>
    [DataValue("How long it takes to come back to its place, in seconds.", Minimum = 0.02, Maximum = 5)]
    public required float LungeBackSeconds { get; init; }

    /// <summary>Gets how far before the middle of its target it stops, in units.</summary>
    [DataValue("How far before the middle of its target it stops, in units, so that both can still be read.", Minimum = 0, Maximum = 100)]
    public required float LungeGap { get; init; }

    /// <summary>Gets how high it comes up on the way, in units.</summary>
    [DataValue("How high it comes up on the way, in units, so that it is above all others.", Minimum = 0, Maximum = 100)]
    public required float LungeLift { get; init; }

    /// <summary>Gets how long a card that is played takes until it lands, in seconds.</summary>
    [DataValue("How long a card that is played takes until it lands, in seconds. Sparks and dust should begin then.", Minimum = 0.02, Maximum = 5)]
    public required float LandSeconds { get; init; }

    /// <summary>Gets from how high it falls, in units.</summary>
    [DataValue("From how high it falls down, in units. More looks heavier.", Minimum = 0, Maximum = 100)]
    public required float LandLift { get; init; }

    /// <summary>Gets how long a card that is hit moves, in seconds.</summary>
    [DataValue("How long a card that is hit moves, in seconds.", Minimum = 0.02, Maximum = 5)]
    public required float RecoilSeconds { get; init; }

    /// <summary>Gets how far a card that is hit is pushed away, in units.</summary>
    [DataValue("How far a card that is hit is pushed away, in units.", Minimum = 0, Maximum = 100)]
    public required float RecoilDistance { get; init; }

    /// <summary>Gets how long a card takes that appears out of nothing, in seconds.</summary>
    [DataValue("How long a card takes that appears out of nothing, such as a token, in seconds.", Minimum = 0.02, Maximum = 5)]
    public required float AppearSeconds { get; init; }

    /// <summary>Gets how far a card stays behind that steps somewhere and stays there, in seconds.</summary>
    [DataValue("How far a card stays behind that steps somewhere and stays there, such as a blocker, in seconds.", Minimum = 0, Maximum = 5)]
    public required float StepSeconds { get; init; }

    /// <summary>Gets which part of the ways is left while movements are calm.</summary>
    [DataValue("Which part of all ways is left for players who want calm pictures. 0 is no movement at all.", Minimum = 0, Maximum = 1)]
    public required float CalmShare { get; init; }
}
