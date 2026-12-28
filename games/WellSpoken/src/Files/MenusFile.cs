// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>What a line of a menu does.</summary>
[JsonConverter(typeof(DataEnumConverter<MenuAction>))]
internal enum MenuAction
{
    /// <summary>Begins the story anew.</summary>
    NewStory,

    /// <summary>Goes on with the saved story. The line is only there when one was saved.</summary>
    ContinueStory,

    /// <summary>Goes back from the pause to the story.</summary>
    GoOn,

    /// <summary>Goes from the end of the story back to its last choice.</summary>
    GoBack,
    Title,
    Licenses,
    Quit,
}

/// <summary>The contents of <c>menus.json</c>: the texts, places, sizes and colors of all menus.</summary>
internal sealed record MenusFile
{
    public const string FileName = "menus.json";

    public static DataFormat<MenusFile> Format { get; } = new(
        "menus", version: 1, "The menus of the game.", WellSpokenJson.Default.MenusFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue("The first screen.")]
    public required MenuScreen<MenuAction> Title { get; init; }

    [DataValue("The pause menu.")]
    public required MenuScreen<MenuAction> Paused { get; init; }

    [DataValue("The screens after the story, by the name of the ending in the last scene. Each ending needs one.")]
    public required IReadOnlyDictionary<string, MenuScreen<MenuAction>> Ended { get; init; }

    [DataValue("What the menus say when the player's files are damaged or cannot be saved.")]
    public required PlayerFileTexts PlayerFiles { get; init; }
}
