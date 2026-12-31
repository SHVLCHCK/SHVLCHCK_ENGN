// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>What a line of a menu does.</summary>
[JsonConverter(typeof(DataEnumConverter<MenuAction>))]
internal enum MenuAction
{
    Play,
    Continue,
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

    [DataValue("The pause menu.")]
    public required MenuScreen<MenuAction> Paused { get; init; }

    [DataValue("The page on which players choose their keys and buttons. It opens on the page for settings.")]
    public required ControlsScreen Keys { get; init; }

    [DataValue("What the menus say when the player's settings are damaged or cannot be saved.")]
    public required PlayerFileTexts PlayerFiles { get; init; }
}
