// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Moving.FromAbove;

/// <summary>The contents of <c>placeholder_from-above.json</c>.</summary>
internal sealed record FromAboveFile
{
    public const string FileName = "moving/from-above/placeholder_from-above.json";

    public static DataFormat<FromAboveFile> Format { get; } = new(
        "from-above", version: 1, "Walking around on a map that is seen from above.", FromAboveJson.Default.FromAboveFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("How the small block walks that follows the player.")]
    public required WalkSettings Follower { get; init; }

    [DataValue("How near the follower comes, in tiles.", Minimum = 0.5, Maximum = 20)]
    public required float FollowerDistance { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {walk-slowly}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The map. The player begins at the mark 'player', and the follower at the mark 'follower'.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FromAboveFile))]
internal sealed partial class FromAboveJson : JsonSerializerContext;
