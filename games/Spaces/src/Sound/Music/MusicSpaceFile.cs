// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Hearing.Music;

/// <summary>A red block that follows the player, and what the music does then.</summary>
internal sealed record Follower
{
    [DataValue("The mark of the map where it begins.")]
    public required string Mark { get; init; }

    [DataValue("The mood in placeholder_music.json that is true while it follows the player.")]
    public required string Mood { get; init; }

    [DataValue("How it walks, and how large it is.")]
    public required WalkSettings Walk { get; init; }

    [DataValue("How near the player has to come until it follows, in tiles.", Minimum = 1, Maximum = 50)]
    public required float NoticesWithinTiles { get; init; }
}

/// <summary>The contents of <c>placeholder_music-map.json</c>. When which music is heard is in <c>placeholder_music.json</c>.</summary>
internal sealed record MusicSpaceFile
{
    public const string FileName = "sound/music/placeholder_music-map.json";
    public const string MusicFileName = "sound/music/placeholder_music.json";

    public static DataFormat<MusicSpaceFile> Format { get; } = new(
        "music-map", version: 1, "A place in which the music follows what happens.", MusicSpaceJson.Default.MusicSpaceFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("The red blocks that follow the player.")]
    public required IReadOnlyList<Follower> Followers { get; init; }

    [DataValue("How many seconds a yellow block is gone after the player took it.", Minimum = 1, Maximum = 600)]
    public required float SecondsUntilBack { get; init; }

    [DataValue("What the line at the top calls each mood of placeholder_music.json.")]
    public required IReadOnlyDictionary<string, string> MoodNames { get; init; }

    [DataValue("The sound of taking a yellow block when no music is heard.", FileExtension = ".wav")]
    public required string TakeSound { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top, where {mood} is the name of the mood.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {move-up}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The map. The player begins at 'player', yellow blocks lie at 'block', and nobody follows onto tiles with the mark 'home'.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MusicSpaceFile))]
internal sealed partial class MusicSpaceJson : JsonSerializerContext;
