// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>
/// The chapters that this player has reached, each with the way that led there, so that it can be begun again. It is a file of the player and
/// not of the game.
/// </summary>
internal sealed record ChaptersFile
{
    public const string FileName = "chapters.json";

    public static DataFormat<ChaptersFile> Format { get; } = new(
        "chapters", version: 1, "The chapters that were reached, with the way to each.", WellSpokenJson.Default.ChaptersFile);

    [DataValue("The way to each chapter, by the file of its first scene.")]
    public required IReadOnlyDictionary<string, ChapterWay> Ways { get; init; }
}

/// <summary>How a story came to the beginning of a chapter.</summary>
internal sealed record ChapterWay
{
    [DataValue("The parts that were read, from the first one of the story to the first one of the chapter.")]
    public required IReadOnlyList<ChapterVisit> Visits { get; init; }

    [DataValue("The facts that the story began with, from the jar of the story before.")]
    public required IReadOnlyList<string> FoundFacts { get; init; }
}

/// <summary>One part of a way.</summary>
internal sealed record ChapterVisit
{
    [DataValue("The file of the scene.")]
    public required string Scene { get; init; }

    [DataValue("The name of the part.")]
    public required string Part { get; init; }

    [DataValue("Which choice was taken at its end, from 0, or nothing when there was none.", Minimum = 0, Maximum = 100)]
    public int? Answer { get; init; }
}
