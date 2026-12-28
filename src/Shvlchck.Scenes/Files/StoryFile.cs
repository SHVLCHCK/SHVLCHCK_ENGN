// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>Which scenes a story has. It comes from a file such as <c>story.json</c>.</summary>
public sealed record StoryFile
{
    /// <summary>Gets the format, for a program that checks such files. A game uses <see cref="Story"/>. Its schema is schemas/story.schema.json.</summary>
    public static DataFormat<StoryFile> Format { get; } = new(
        "story", version: 1, "The scenes of a story.", ScenesJson.Default.StoryFile);

    /// <summary>Gets the files of all scenes. The story begins with the first one, and each scene says which one follows.</summary>
    [DataValue("The files of all scenes. The story begins with the first one, and each scene says which one follows.", FileExtension = ".json")]
    public required IReadOnlyList<string> Scenes { get; init; }
}
