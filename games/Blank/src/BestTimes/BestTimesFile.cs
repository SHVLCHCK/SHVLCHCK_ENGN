// 270101_code
// 270101_documentation
// Only with the times.
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.Blank.BestTimes;

/// <summary>The contents of <c>best-times.json</c>.</summary>
internal sealed record BestTimesFile
{
    public const string FileName = "best-times/best-times.json";

    /// <summary>The file that says which lists of results the game keeps, and whether a small or a large number is better.</summary>
    public const string RecordsFileName = "best-times/records.json";

    /// <summary>The name of the list in the file with the lists. The results of players are kept under it.</summary>
    public const string ListName = "play";

    public static DataFormat<BestTimesFile> Format { get; } = new(
        "best-times", version: 1, "The clock of the game, and the page with the best times.", BestTimesJson.Default.BestTimesFile);

    [DataValue("What the game writes while the clock runs. {time} is the time so far.")]
    public required string RunningText { get; init; }

    [DataValue("What the game writes after a new best time. {time} is the time.")]
    public required string BestText { get; init; }

    [DataValue("What the game writes after any other time. {time} is the time.")]
    public required string DoneText { get; init; }

    [DataValue("The name of the list on the page.")]
    public required string ListTitle { get; init; }

    [DataValue("The page with the best times.")]
    public required ResultsScreen Page { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BestTimesFile))]
internal sealed partial class BestTimesJson : JsonSerializerContext;
