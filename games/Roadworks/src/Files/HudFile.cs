// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The contents of <c>hud.json</c>: the text on the screen while driving.</summary>
internal sealed record HudFile
{
    public const string FileName = "hud.json";

    public static DataFormat<HudFile> Format { get; } = new(
        "hud", version: 1, "The text on the screen while driving.", RoadworksJson.Default.HudFile);

    [DataValue("The font of the text.", FileExtension = ".json")]
    public required string Font { get; init; }

    [DataValue("The color of the text.")]
    public required Color TextColor { get; init; }

    [DataValue("The color of the shadow under the text, which keeps it readable everywhere.")]
    public required Color ShadowColor { get; init; }

    [DataValue("The color of a message about a mistake in a data file.")]
    public required Color MistakeColor { get; init; }

    [DataValue("How high a line of small text is, as a part of the height of the window.", Minimum = 0.01, Maximum = 0.5)]
    public required float LineHeight { get; init; }

    [DataValue("How high the speed is, as a part of the height of the window.", Minimum = 0.01, Maximum = 0.5)]
    public required float SpeedLineHeight { get; init; }

    [DataValue("The speed. {speed} is replaced by the number.")]
    public required string SpeedText { get; init; }

    [DataValue(
        "What the number shows when the car drives one meter per second: 2.23694 for miles per hour, and 3.6 for kilometers per hour.",
        Minimum = 0.01,
        Maximum = 100)]
    public required float SpeedPerMeter { get; init; }

    [DataValue("The gear. {gear} is replaced by its number.")]
    public required string GearText { get; init; }

    [DataValue("Shown instead of the gear while the car drives backward.")]
    public required string ReverseText { get; init; }

    [DataValue("How high the lap clock is, as a part of the height of the window.", Minimum = 0.01, Maximum = 0.5)]
    public required float ClockLineHeight { get; init; }

    [DataValue("The lap, above the clock at the top right. {lap} is replaced by its number.")]
    public required string LapText { get; init; }

    [DataValue("Shown there until the car drives over the start line.")]
    public required string BeforeLapText { get; init; }

    [DataValue("The last lap, below the clock. {time} is replaced by its time.")]
    public required string LastLapText { get; init; }

    [DataValue("The best lap on this track, below the clock. {time} is replaced by its time.")]
    public required string BestLapText { get; init; }

    [DataValue("How high the messages in the middle are, as a part of the height of the window.", Minimum = 0.01, Maximum = 0.5)]
    public required float MessageLineHeight { get; init; }

    [DataValue("The message after a lap. {time} is replaced by its time.")]
    public required string LapDoneText { get; init; }

    [DataValue("The message after a lap that was the best one on this track. {time} is replaced by its time.")]
    public required string NewBestLapText { get; init; }

    [DataValue("How long the message after a lap stays.", Minimum = 0, Maximum = 60)]
    public required float LapDoneSeconds { get; init; }

    [DataValue("The message when the car drives against the direction of the road.")]
    public required string WrongWayText { get; init; }

    [DataValue("The message when the car missed a checkpoint. It stays until the car has gone through it.")]
    public required string MissedCheckpointText { get; init; }

    [DataValue("The color of these two messages.")]
    public required Color WarningColor { get; init; }

    [DataValue("What the screen says in a race besides all this.")]
    public required RaceHudTexts Race { get; init; }

    [DataValue("The keys, below each other at the top left.")]
    public required IReadOnlyList<string> Hints { get; init; }

    [DataValue("How long the hints stay after the start.", Minimum = 0, Maximum = 3600)]
    public required float HintSeconds { get; init; }

    [DataValue("Shown after the development key has read the data files again.")]
    public required string DataWasReadAgain { get; init; }

    [DataValue("How long that message stays. A mistake stays until the files are right.", Minimum = 0, Maximum = 60)]
    public required float NoticeSeconds { get; init; }
}
