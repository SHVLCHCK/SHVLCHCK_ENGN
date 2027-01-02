// 270101_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.TileMaps;

namespace Shvlchck.TopDown;

/// <summary>How somebody walks, for data files. Distances are in tiles, and times in seconds.</summary>
public sealed record WalkSettings
{
    /// <summary>Gets the size of the box around the feet that walls stop.</summary>
    [DataValue("The box around the feet that walls stop. The picture is higher, so the head can cover what is behind.")]
    public required BoxSize Box { get; init; }

    /// <summary>Gets the full speed.</summary>
    [DataValue("The speed, in tiles per second. It is the same in every direction.", Minimum = 0.1, Maximum = 100)]
    public required float TilesPerSecond { get; init; }

    /// <summary>Gets how much of the speed is left for somebody who goes slowly on purpose.</summary>
    [DataValue(
        "How much of the speed is left while the player holds the key for walking slowly. 1 is all of it. A stick that is pushed only a "
            + "little is slow without it.",
        Minimum = 0.05,
        Maximum = 1)]
    public required float SlowShare { get; init; }

    /// <summary>Gets how long it takes to get from standing to the full speed.</summary>
    [DataValue("How long it takes to get from standing to the full speed. With 0 it happens at once.", Minimum = 0, Maximum = 5)]
    public required float SecondsToFullSpeed { get; init; }

    /// <summary>Gets how long it takes to stop from the full speed.</summary>
    [DataValue("How long it takes to stop from the full speed. With 0 it happens at once.", Minimum = 0, Maximum = 5)]
    public required float SecondsToStop { get; init; }

    /// <summary>Gets how long it takes to get rid of the full speed when the way goes to the other side.</summary>
    [DataValue(
        "How long it takes to get rid of the full speed when the player steers to the other side. With 0 it happens at once.",
        Minimum = 0,
        Maximum = 5)]
    public required float SecondsToTurn { get; init; }

    /// <summary>Gets the help for getting around a corner.</summary>
    [DataValue("The help for getting around a corner that is only just in the way.")]
    public required CornerHelp CornerHelp { get; init; }

    /// <summary>Gets how much nearer another side must be before <see cref="Walker.Facing"/> changes to it.</summary>
    [DataValue(
        "How much farther than to the side that is seen now the player must steer to another one before it is seen. 1 is no farther. More "
            + "keeps the picture from flickering when a stick points diagonally.",
        Minimum = 1,
        Maximum = 10)]
    public required float LeanToTurn { get; init; }

    /// <summary>A file was checked by its schema already, but settings can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(TilesPerSecond, 0.1f, 100f, nameof(TilesPerSecond));
        NumberCheck.ThrowIfOutside(SlowShare, 0.05f, 1f, nameof(SlowShare));
        NumberCheck.ThrowIfOutside(SecondsToFullSpeed, 0f, 5f, nameof(SecondsToFullSpeed));
        NumberCheck.ThrowIfOutside(SecondsToStop, 0f, 5f, nameof(SecondsToStop));
        NumberCheck.ThrowIfOutside(SecondsToTurn, 0f, 5f, nameof(SecondsToTurn));
        NumberCheck.ThrowIfOutside(CornerHelp.TilesAside, 0f, 2f, nameof(CornerHelp.TilesAside));
        NumberCheck.ThrowIfOutside(CornerHelp.MostLean, 0f, 1f, nameof(CornerHelp.MostLean));
        NumberCheck.ThrowIfOutside(LeanToTurn, 1f, 10f, nameof(LeanToTurn));
    }
}
