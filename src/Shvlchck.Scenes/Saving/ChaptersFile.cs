// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>
/// The chapters that this player has reached, each with the way that led there, so that it can be begun again. It is a file of the player and
/// not of the game.
/// </summary>
internal sealed record ChaptersFile
{
    public const string FileName = "chapters.json";

    public static DataFormat<ChaptersFile> Format { get; } = new(
        "chapters", version: 1, "The chapters that were reached, with the way to each.", ScenesJson.Default.ChaptersFile);

    /// <summary>Gets the way to each chapter, by the file of its first scene.</summary>
    [DataValue("The way to each chapter, by the file of its first scene.")]
    public required IReadOnlyDictionary<string, ChapterWay> Ways { get; init; }
}

/// <summary>How a story came to the beginning of a chapter.</summary>
internal sealed record ChapterWay
{
    /// <summary>Gets the parts that were read, from the first one of the story to the first one of the chapter.</summary>
    [DataValue("The parts that were read, from the first one of the story to the first one of the chapter.")]
    public required IReadOnlyList<ChapterVisit> Visits { get; init; }

    /// <summary>Gets the facts that the story began with, such as from the story before.</summary>
    [DataValue("The facts that the story began with, such as from the story before.")]
    public required IReadOnlyList<string> FoundFacts { get; init; }
}

/// <summary>One part of a way.</summary>
internal sealed record ChapterVisit
{
    /// <summary>Gets the file of the scene.</summary>
    [DataValue("The file of the scene.")]
    public required string Scene { get; init; }

    /// <summary>Gets the name of the part.</summary>
    [DataValue("The name of the part.")]
    public required string Part { get; init; }

    /// <summary>Gets which choice was taken at its end, from 0, or nothing when there was none.</summary>
    [DataValue("Which choice was taken at its end, from 0, or nothing when there was none.", Minimum = 0, Maximum = 100)]
    public int? Answer { get; init; }
}
