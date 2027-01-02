// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Races;

/// <summary>What turns a road into a track, for data files. Put it beside the road in the file of the track.</summary>
public sealed record TrackSettings
{
    /// <summary>Gets the name of the point of the road before the start line.</summary>
    [DataValue("The name of a point of the road. The start line comes after it.")]
    public required string StartPoint { get; init; }

    /// <summary>Gets how far the start line is after that point.</summary>
    [DataValue("How many meters after that point the start line is.", Minimum = 0, Maximum = 10000)]
    public required float StartMeters { get; init; }

    /// <summary>Gets how many checkpoints there are, together with the start line.</summary>
    [DataValue(
        "How many checkpoints there are, together with the start line. They are evenly spaced. A car has to drive through each of them, so "
            + "more of them leave less room for a shortcut.",
        Minimum = 3,
        Maximum = 100)]
    public required int Checkpoints { get; init; }

    /// <summary>Gets how far a checkpoint reaches beyond the road on each side.</summary>
    [DataValue("How far a checkpoint reaches beyond the road on each side.", Minimum = 0, Maximum = 100)]
    public required float CheckpointReach { get; init; }

    /// <summary>Gets how fast a car has to drive back to count as driving the wrong way.</summary>
    [DataValue("How fast a car has to drive back to count as driving the wrong way, in meters per second.", Minimum = 0.1, Maximum = 100)]
    public required float WrongWaySpeed { get; init; }

    /// <summary>Gets how long it has to do so.</summary>
    [DataValue("How many seconds it has to do so.", Minimum = 0, Maximum = 60)]
    public required float WrongWaySeconds { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(StartMeters, 0f, 10000f, nameof(StartMeters));
        NumberCheck.ThrowIfOutside(Checkpoints, 3f, 100f, nameof(Checkpoints));
        NumberCheck.ThrowIfOutside(CheckpointReach, 0f, 100f, nameof(CheckpointReach));
        NumberCheck.ThrowIfOutside(WrongWaySpeed, 0.1f, 100f, nameof(WrongWaySpeed));
        NumberCheck.ThrowIfOutside(WrongWaySeconds, 0f, 60f, nameof(WrongWaySeconds));
    }
}
