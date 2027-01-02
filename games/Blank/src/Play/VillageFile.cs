// 270101_code
// 270101_documentation
// Only with the pictures.
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Blank.Play;

/// <summary>The contents of <c>village.json</c>.</summary>
internal sealed record VillageFile
{
    public const string FileName = "play/village.json";

    /// <summary>The file that says which picture each mark of the map has.</summary>
    public const string GroundFileName = "play/ground.json";

    public static DataFormat<VillageFile> Format { get; } = new(
        "village", version: 1, "A small village from pictures of the library, seen from above.", VillageJson.Default.VillageFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("What the player looks like. The pictures need the movements 'stand' and 'walk'.")]
    public required MapFigureLook PlayerLook { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required LevelViewSettings View { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {move-up}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The map. The player begins at the mark 'player'. All other marks are names in ground.json.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(VillageFile))]
internal sealed partial class VillageJson : JsonSerializerContext;
