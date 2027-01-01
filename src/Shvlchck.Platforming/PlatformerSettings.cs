// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.TileMaps;

namespace Shvlchck.Platforming;

/// <summary>Every value that changes how it feels to run and jump, for data files.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>feel.json</c>. The format is <c>schemas/platformer.schema.json</c>. Heights and
/// distances are in tiles, so that they can be compared with a map, and times in seconds.
/// </remarks>
public sealed record PlatformerSettings
{
    /// <summary>A wider box would hang over the slopes on which it stands.</summary>
    private const float WidestBox = 1f;

    private const float HighestBox = 10f;

    /// <summary>Gets the size of the box that touches the ground and the walls.</summary>
    [DataValue(
        "The size of the box that touches the ground and the walls, at most 1 tile wide and 10 tiles high. A height of a little less than a "
            + "whole number lets the character through a gap of that many tiles. The picture of the character can be larger.")]
    public required BoxSize Box { get; init; }

    /// <summary>Gets how the character runs.</summary>
    [DataValue("How the character runs.")]
    public required RunSettings Run { get; init; }

    /// <summary>Gets how the character jumps and falls.</summary>
    [DataValue("How the character jumps and falls.")]
    public required JumpSettings Jump { get; init; }

    /// <summary>Gets the small helps for jumps that the player only just missed.</summary>
    [DataValue("Small helps that make a jump work when the player only just missed. Each one is off when it is 0.")]
    public required JumpHelps Helps { get; init; }

    internal static DataFormat<PlatformerSettings> Format { get; } = new(
        "platformer",
        version: 2,
        "Everything that changes how it feels to run and jump. Heights and distances are in tiles, and times in seconds.",
        PlatformingJson.Default.PlatformerSettings)
    {
        AdviceForOlder = "Since version 2, 'size' is called 'box'. Change the name, and then write 2 here.",
    };

    /// <summary>Reads the file, and finds values that do not fit together.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>feel.json</c>.</param>
    /// <param name="stepsPerSecond">How many steps make one second, which is <c>stepsPerSecond</c> in <c>game.json</c>.</param>
    /// <returns>The values.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake. The message says how to correct it.</exception>
    public static PlatformerSettings Load(GameData data, string fileName, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        return data.ReadChecked(() =>
        {
            PlatformerSettings feel = data.Read(fileName, Format);

            return feel.FindMistake(stepsPerSecond) is string mistake
                ? throw new ShvlchckException(PlatformingErrorCodes.WrongFeel, $"{fileName}: {mistake}")
                : feel;
        });
    }

    /// <summary>Finds values that do not fit together.</summary>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    /// <returns>What is wrong and how to correct it, or null.</returns>
    internal string? FindMistake(int stepsPerSecond)
    {
        return FindMistakeInBox() ?? JumpCurve.FindMistake(Jump, 1f / stepsPerSecond);
    }

    private string? FindMistakeInBox()
    {
        return Box.TilesWide > WidestBox || Box.TilesHigh > HighestBox
            ? $"The 'box' is {Box.TilesWide} x {Box.TilesHigh} tiles, but somebody who runs and jumps can be at most {WidestBox} tile wide and "
                + $"{HighestBox} tiles high. Make it smaller. The picture can still be larger."
            : null;
    }
}

/// <summary>How a character speeds up and slows down, for data files.</summary>
public sealed record RunSettings
{
    /// <summary>Gets the full speed.</summary>
    [DataValue("The full speed, in tiles per second. A stick that is pushed only partly gives less.", Minimum = 0.1, Maximum = 100)]
    public required float TilesPerSecond { get; init; }

    /// <summary>Gets how fast the speed changes on the ground.</summary>
    [DataValue("How fast the speed changes on the ground.")]
    public required SpeedChange OnGround { get; init; }

    /// <summary>Gets how fast the speed changes in the air.</summary>
    [DataValue("How fast the speed changes in the air. Longer times mean less control during a jump.")]
    public required SpeedChange InAir { get; init; }
}

/// <summary>How long it takes to change the speed, for data files. With 0 it happens at once.</summary>
public sealed record SpeedChange
{
    /// <summary>Gets how long it takes to get from standing to full speed.</summary>
    [DataValue("From standing to full speed, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsToFullSpeed { get; init; }

    /// <summary>Gets how long it takes to stop from full speed when the player lets go.</summary>
    [DataValue("From full speed to standing when the player lets go, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsToStop { get; init; }

    /// <summary>Gets how long it takes to stop from full speed when the player pushes the other way.</summary>
    [DataValue("From full speed to standing when the player pushes the other way, in seconds.", Minimum = 0, Maximum = 10)]
    public required float SecondsToTurn { get; init; }
}

/// <summary>How a character jumps and falls, for data files. Gravity follows from these values.</summary>
public sealed record JumpSettings
{
    /// <summary>Gets how high the feet get when the button is held.</summary>
    [DataValue("How high the feet get when the button is held, in tiles.", Minimum = 0.1, Maximum = 50)]
    public required float TilesHigh { get; init; }

    /// <summary>Gets how high the feet get when the button is only tapped.</summary>
    [DataValue("How high the feet get when the button is only tapped, in tiles.", Minimum = 0.1, Maximum = 50)]
    public required float ShortestTilesHigh { get; init; }

    /// <summary>Gets how long the way up of the highest jump takes.</summary>
    [DataValue("The time from the ground to the top of the highest jump, in seconds.", Minimum = 0.05, Maximum = 10)]
    public required float SecondsToTop { get; init; }

    /// <summary>Gets how long the way down of the highest jump takes.</summary>
    [DataValue(
        "The time from the top of the highest jump back to the ground, in seconds. Less than 'secondsToTop' makes the character "
            + "heavier on the way down.",
        Minimum = 0.05,
        Maximum = 10)]
    public required float SecondsToFall { get; init; }

    /// <summary>Gets the highest speed of a long fall.</summary>
    [DataValue("The highest speed of a long fall, in tiles per second.", Minimum = 0.1, Maximum = 200)]
    public required float FastestFallTilesPerSecond { get; init; }

    /// <summary>Gets how far down the stick must point so that a jump drops through a ledge.</summary>
    [DataValue(
        "How far down the stick must point so that a jump drops through a ledge, where 1 is all the way. A key or a button is "
            + "always 1.",
        Minimum = 0.05,
        Maximum = 1)]
    public required float DownToDrop { get; init; }
}

/// <summary>Helps for jumps that the player only just missed, for data files.</summary>
public sealed record JumpHelps
{
    /// <summary>Gets how long after walking off an edge a jump still works.</summary>
    [DataValue("How long after walking off an edge a jump still works, in seconds.", Minimum = 0, Maximum = 1)]
    public required float SecondsToJumpAfterEdge { get; init; }

    /// <summary>Gets how long before landing a press still counts.</summary>
    [DataValue("How long before landing the jump button can be pressed so that it still counts, in seconds.", Minimum = 0, Maximum = 1)]
    public required float SecondsToJumpBeforeLanding { get; init; }

    /// <summary>Gets how far the character slips to the side to pass a corner above.</summary>
    [DataValue(
        "How far the character slips to the side to pass a corner that the head only just hits, in tiles.",
        Minimum = 0,
        Maximum = 0.5)]
    public required float CornerNudgeTiles { get; init; }
}
