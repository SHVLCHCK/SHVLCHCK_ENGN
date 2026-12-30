// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Records;

/// <summary>The contents of <c>results.json</c>, in which the results of the player are kept.</summary>
internal sealed record ResultsFile
{
    public static DataFormat<ResultsFile> Format { get; } = new(
        "results", version: 1, "The best results of a player.", RecordsJson.Default.ResultsFile);

    [DataValue("The lists. Those that the game does not have any more are kept too.")]
    public required IReadOnlyList<ResultsEntry> Lists { get; init; }
}

/// <summary>The results of one list, or of one part of it.</summary>
internal sealed record ResultsEntry
{
    [DataValue("The name of the list in records.json.")]
    public required string Name { get; init; }

    [DataValue("The part of the list, such as a course. Lists without parts do not have it.")]
    public string? Part { get; init; }

    [DataValue("The results, with the best one first.")]
    public required IReadOnlyList<GameResult> Results { get; init; }
}
