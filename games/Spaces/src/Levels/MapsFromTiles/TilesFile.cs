// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Levels.MapsFromTiles;

/// <summary>The contents of <c>placeholder_tiles.json</c>.</summary>
internal sealed record TilesFile
{
    public const string FileName = "levels/maps-from-tiles/placeholder_tiles.json";

    public static DataFormat<TilesFile> Format { get; } = new(
        "tiles", version: 1, "A map that is drawn as text, and that changes while somebody plays.", TilesJson.Default.TilesFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("The kinds of ground, each with its color. The tiles with the same mark in the map have it.")]
    public required IReadOnlyDictionary<string, Color> Grounds { get; init; }

    [DataValue("How far a ground ends before the edge of its tile, in tiles.", Minimum = 0, Maximum = 0.25)]
    public required float EdgeTiles { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("The line at the top.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sound when the player builds or removes a wall.", FileExtension = ".wav")]
    public required string BuildSound { get; init; }

    [DataValue("The map. The player begins at the mark 'player'.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(TilesFile))]
internal sealed partial class TilesJson : JsonSerializerContext;
