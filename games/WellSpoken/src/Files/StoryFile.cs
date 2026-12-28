// 261227_code
// 261227_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>The contents of <c>story.json</c>: which scenes there are.</summary>
internal sealed record StoryFile
{
    public const string FileName = "story.json";

    public static DataFormat<StoryFile> Format { get; } = new(
        "story", version: 1, "The scenes of the story.", WellSpokenJson.Default.StoryFile);

    [DataValue("The files of all scenes. The story begins with the first one, and each scene says which one follows.", FileExtension = ".json")]
    public required IReadOnlyList<string> Scenes { get; init; }
}
