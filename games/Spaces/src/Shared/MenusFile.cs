// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>What a line of a menu does.</summary>
[JsonConverter(typeof(DataEnumConverter<MenuAction>))]
internal enum MenuAction
{
    Map,
    Continue,
    Again,
    Manual,
    Settings,
    Licenses,
    Quit,
}

/// <summary>The contents of <c>menus.json</c>: the texts, places, sizes and colors of the menus around the map and the spaces.</summary>
internal sealed record MenusFile
{
    public const string FileName = "menus.json";

    public static DataFormat<MenusFile> Format { get; } = new(
        "menus", version: 1, "The menus around the map and the spaces.", SharedJson.Default.MenusFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue("The menu that opens in the middle of the map.")]
    public required MenuScreen<MenuAction> Main { get; init; }

    [DataValue("The pause menu in a space.")]
    public required MenuScreen<MenuAction> Paused { get; init; }

    [DataValue("The page on which players choose their keys and buttons. It opens on the page for settings.")]
    public required ControlsScreen Keys { get; init; }

    [DataValue("What the menus say when the player's settings are damaged or cannot be saved.")]
    public required PlayerFileTexts PlayerFiles { get; init; }

    [DataValue("The sound when another line of a menu or another place on the map is selected.", FileExtension = ".wav")]
    public required string MoveSound { get; init; }

    [DataValue("The sound when something is chosen.", FileExtension = ".wav")]
    public required string SelectSound { get; init; }
}
