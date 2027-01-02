// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.Blank.Shared;

/// <summary>What a line of a menu does.</summary>
[JsonConverter(typeof(DataEnumConverter<MenuAction>))]
internal enum MenuAction
{
    /// <summary>Begins one of the places in SpaceList. The game makes these lines itself.</summary>
    Play,

    /// <summary>Shows the places for which the title screen has no room.</summary>
    MorePlaces,

    Continue,
    Again,
    Title,
    Manual,
    Settings,
    Licenses,
    Quit,
}

/// <summary>The contents of <c>menus.json</c>: the texts, places, sizes and colors of the menus.</summary>
internal sealed record MenusFile : GameMenus
{
    public const string FileName = "menus.json";

    public static DataFormat<MenusFile> Format { get; } = new(
        "menus", version: 1, "The menus of the game.", SharedJson.Default.MenusFile);

    [DataValue("The color behind everything.")]
    public required Color Background { get; init; }

    [DataValue("The title screen. Above its lines, the game writes one for each place in SpaceList.")]
    public required MenuScreen<MenuAction> Title { get; init; }

    [DataValue("The line of the title screen that leads to the places for which it has no room.")]
    public required string MorePlacesText { get; init; }

    [DataValue("The menu with the places for which the title screen has no room. The game writes their lines above its own.")]
    public required MenuScreen<MenuAction> MorePlaces { get; init; }

    [DataValue("The pause menu.")]
    public required MenuScreen<MenuAction> Paused { get; init; }

    [DataValue("The sound when another line of a menu is selected.", FileExtension = ".wav")]
    public required string MoveSound { get; init; }

    [DataValue("The sound when something is chosen.", FileExtension = ".wav")]
    public required string SelectSound { get; init; }
}
