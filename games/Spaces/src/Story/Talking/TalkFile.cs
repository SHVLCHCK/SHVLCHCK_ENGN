// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Story.Talking;

/// <summary>The contents of <c>placeholder_talk.json</c>. Each conversation has a file of its own.</summary>
internal sealed record TalkFile
{
    public const string FileName = "story/talking/placeholder_talk.json";

    public static DataFormat<TalkFile> Format { get; } = new(
        "talk", version: 1, "A map with people who talk.", TalkJson.Default.TalkFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("The people, each with the file of the conversation. They stand at the marks with their names.")]
    public required IReadOnlyDictionary<string, string> People { get; init; }

    [DataValue("How near the player has to be to talk to somebody, in tiles.", Minimum = 0.1, Maximum = 5)]
    public required float WithinTiles { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The box with the words.")]
    public required ConversationStyle Box { get; init; }

    [DataValue("The line at the top, where {facts} is what the conversations have noted.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {move-up}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The line at the bottom beside somebody.")]
    public required string TalkText { get; init; }

    [DataValue("The sound when a conversation begins.", FileExtension = ".wav")]
    public required string TalkSound { get; init; }

    [DataValue("The map. The player begins at the mark 'player'.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(TalkFile))]
internal sealed partial class TalkJson : JsonSerializerContext;
