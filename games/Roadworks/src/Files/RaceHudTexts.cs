// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>What the screen says in a race, besides what it says while driving alone.</summary>
internal sealed record RaceHudTexts
{
    [DataValue("The player's place, at the top right. {place} and {cars} are replaced by numbers.")]
    public required string PlaceText { get; init; }

    [DataValue("The lap, below it. {lap} and {laps} are replaced by numbers.")]
    public required string LapText { get; init; }

    [DataValue("How high the number of the countdown is, as a part of the height of the window.", Minimum = 0.01, Maximum = 0.8)]
    public required float CountdownLineHeight { get; init; }

    [DataValue("Shown at the start, where the countdown was.")]
    public required string GoText { get; init; }

    [DataValue("How many seconds it stays.", Minimum = 0, Maximum = 60)]
    public required float GoSeconds { get; init; }

    [DataValue("The color of the countdown and the start, and of the player's line in the result list.")]
    public required Color HighlightColor { get; init; }

    [DataValue("The heading of the result list when the player won.")]
    public required string WonText { get; init; }

    [DataValue("The heading of the result list otherwise. {place} is replaced by the player's place.")]
    public required string FinishedText { get; init; }

    [DataValue("A line of the result list. {place} and {name} are replaced. The time is at the right end.")]
    public required string ResultText { get; init; }

    [DataValue("Shown in place of the time of a driver who is not at the finish yet.")]
    public required string StillDrivingText { get; init; }

    [DataValue("How wide the result list is, as a part of the height of the window.", Minimum = 0.1, Maximum = 3)]
    public required float ResultWidth { get; init; }

    [DataValue("The color behind the result list.")]
    public required Color ResultShade { get; init; }

    [DataValue("The keys, below the result list.")]
    public required string ResultHint { get; init; }
}
