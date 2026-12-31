// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>What a line of a menu does.</summary>
[JsonConverter(typeof(DataEnumConverter<MenuAction>))]
internal enum MenuAction
{
    /// <summary>Goes on with the saved night after asking, or begins a new one.</summary>
    Play,

    /// <summary>Ends a pause.</summary>
    Continue,

    /// <summary>Goes on with the saved night.</summary>
    GoOn,

    /// <summary>Begins a night with another number.</summary>
    NewNight,

    /// <summary>Begins the night again that has just ended.</summary>
    SameNight,

    /// <summary>Opens the page with the map, where the player can choose a number.</summary>
    ChooseNight,

    /// <summary>Opens the page with the map of the night that goes on.</summary>
    ShowNight,

    /// <summary>Shows the upgrades and everything else that she has with her.</summary>
    Belongings,

    /// <summary>Goes into the village. A saved night is given up.</summary>
    Village,
    Title,
    Manual,
    Settings,
    Licenses,
    Quit,
}

/// <summary>The contents of <c>menus.json</c>: the texts, places, sizes and colors of all menus.</summary>
internal sealed record MenusFile
{
    public const string FileName = "menus.json";

    public static DataFormat<MenusFile> Format { get; } = new(
        "menus", version: 1, "The menus of the game.", GameJson.Default.MenusFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue("The first screen.")]
    public required MenuScreen<MenuAction> Title { get; init; }

    [DataValue(
        "The question after 'play' when there is a saved night. In this menu and the next three, {night} becomes the number of the night, {place} the "
            + "level and the room, and {beaten}, {treasures}, {lost}, {visitors} and {walls} what happened in it.")]
    public required MenuScreen<MenuAction> Saved { get; init; }

    [DataValue("The pause menu.")]
    public required MenuScreen<MenuAction> Paused { get; init; }

    [DataValue("The menu after she climbed a rope.")]
    public required MenuScreen<MenuAction> NightOver { get; init; }

    [DataValue("The menu after she beat the Landlord and climbed up.")]
    public required MenuScreen<MenuAction> NightWon { get; init; }

    [DataValue("The menu after she was beaten.")]
    public required MenuScreen<MenuAction> NightBeaten { get; init; }

    [DataValue("The menu at the well in the village, which leads down into the tunnels.")]
    public required MenuScreen<MenuAction> Well { get; init; }

    [DataValue("The pause menu in the village.")]
    public required MenuScreen<MenuAction> VillagePaused { get; init; }

    [DataValue("The page on which players choose their keys and buttons. It opens on the page for settings.")]
    public required ControlsScreen Keys { get; init; }

    [DataValue("What the menus say when the player's settings are damaged or cannot be saved.")]
    public required PlayerFileTexts PlayerFiles { get; init; }
}
