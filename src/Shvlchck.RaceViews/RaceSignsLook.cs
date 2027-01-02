// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.RaceViews;

/// <summary>How the <see cref="RaceSigns"/> look and what they say, for data files. The sizes are for a window of 1280 by 720, and grow with it.</summary>
public sealed record RaceSignsLook
{
    /// <summary>Gets the line with the place.</summary>
    [DataValue("The line with the place. {place} is the place of the player, and {cars} is how many cars there are.")]
    public required string PlaceText { get; init; }

    /// <summary>Gets the line with the lap.</summary>
    [DataValue("The line with the lap. {lap} is the lap that the player is in, and {laps} is how many there are.")]
    public required string LapText { get; init; }

    /// <summary>Gets the line with the time of the lap.</summary>
    [DataValue("The line with the time. {time} is the time of this lap, and {race} is the time of the whole race.")]
    public required string TimeText { get; init; }

    /// <summary>Gets what appears at the start.</summary>
    [DataValue("What appears at the start, after the numbers of the countdown.")]
    public required string StartText { get; init; }

    /// <summary>Gets what appears after a lap.</summary>
    [DataValue("What appears after each lap. {time} is its time.")]
    public required string LapDoneText { get; init; }

    /// <summary>Gets what appears while the player drives the wrong way.</summary>
    [DataValue("What appears while the player drives the wrong way.")]
    public required string WrongWayText { get; init; }

    /// <summary>Gets what appears after the player left out a checkpoint.</summary>
    [DataValue("What appears after the player left out a checkpoint, until the car is back.")]
    public required string MissedText { get; init; }

    /// <summary>Gets how long the word at the start and the time of a lap stay.</summary>
    [DataValue("How many seconds the word at the start and the time of a lap stay.", Minimum = 0, Maximum = 60)]
    public required float MessageSeconds { get; init; }

    /// <summary>Gets how far the lines are from the edges of the window.</summary>
    [DataValue("How far the lines are from the top and the right edge of the window.", Minimum = 0, Maximum = 1000)]
    public required float Margin { get; init; }

    /// <summary>Gets the height of the lines.</summary>
    [DataValue("The height of the lines with the place, the lap and the time.", Minimum = 1, Maximum = 1000)]
    public required float LineHeight { get; init; }

    /// <summary>Gets the height of the messages.</summary>
    [DataValue("The height of a message, such as for the wrong way.", Minimum = 1, Maximum = 1000)]
    public required float MessageHeight { get; init; }

    /// <summary>Gets the height of the countdown.</summary>
    [DataValue("The height of the numbers of the countdown.", Minimum = 1, Maximum = 1000)]
    public required float CountdownHeight { get; init; }

    /// <summary>Gets the top of the messages and the countdown.</summary>
    [DataValue("The top of the messages and the countdown.", Minimum = 0, Maximum = 720)]
    public required float MessageTop { get; init; }

    /// <summary>Gets the color of the texts.</summary>
    [DataValue("The color of the lines.")]
    public required Color Text { get; init; }

    /// <summary>Gets the color of the countdown and the messages.</summary>
    [DataValue("The color of the countdown and the messages.")]
    public required Color Message { get; init; }

    /// <summary>Gets the color of the shadow behind each text.</summary>
    [DataValue("The color of the shadow behind each text, so that it can be read on every background.")]
    public required Color Shadow { get; init; }

    /// <summary>A file was checked by its schema already, but a look can also be made in code.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfOutside(MessageSeconds, 0f, 60f, nameof(MessageSeconds));
        NumberCheck.ThrowIfOutside(Margin, 0f, 1000f, nameof(Margin));
        NumberCheck.ThrowIfOutside(LineHeight, 1f, 1000f, nameof(LineHeight));
        NumberCheck.ThrowIfOutside(MessageHeight, 1f, 1000f, nameof(MessageHeight));
        NumberCheck.ThrowIfOutside(CountdownHeight, 1f, 1000f, nameof(CountdownHeight));
        NumberCheck.ThrowIfOutside(MessageTop, 0f, 720f, nameof(MessageTop));
    }
}
