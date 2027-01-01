// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Menus.SettingsAndKeys;

/// <summary>The contents of <c>placeholder_room.json</c>. The page and the settings of a new player are beside it.</summary>
internal sealed record SettingsSpaceFile
{
    public const string FileName = "menus/settings-and-keys/placeholder_room.json";
    public const string PageFileName = "menus/settings-and-keys/placeholder_page.json";
    public const string NewPlayerFileName = "menus/settings-and-keys/placeholder_new-player.json";

    public static DataFormat<SettingsSpaceFile> Format { get; } = new(
        "settings-room", version: 1, "A room that shows what settings do.", SettingsSpaceJson.Default.SettingsSpaceFile);

    [DataValue("How the player walks.")]
    public required WalkSettings Player { get; init; }

    [DataValue("The color of the player for each choice of the line 'color' in placeholder_page.json.")]
    public required IReadOnlyDictionary<string, Color> Colors { get; init; }

    [DataValue("How far the view shakes when something hits the ground, in tiles.", Minimum = 0, Maximum = 5)]
    public required float ShakeTiles { get; init; }

    [DataValue("How long it shakes, in seconds.", Minimum = 0.05, Maximum = 5)]
    public required float ShakeSeconds { get; init; }

    [DataValue("The sound of the shaking.", FileExtension = ".wav")]
    public required string ShakeSound { get; init; }

    [DataValue("How much of the map the picture shows.")]
    public required ViewSettings View { get; init; }

    [DataValue("A text in the room, which is as large as the player wants.")]
    public required string SignText { get; init; }

    [DataValue("How high the lines of this text are, on a page that is 720 high.", Minimum = 10, Maximum = 200)]
    public required float SignLineHeight { get; init; }

    [DataValue("The line at the top.")]
    public required string TopText { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The map. The player begins at the mark 'player'.")]
    public required TileMapEntry Map { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SettingsSpaceFile))]
internal sealed partial class SettingsSpaceJson : JsonSerializerContext;
