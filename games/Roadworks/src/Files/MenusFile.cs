// 261226_code
// 261226_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>What a line of a menu does.</summary>
[JsonConverter(typeof(DataEnumConverter<MenuAction>))]
internal enum MenuAction
{
    Continue,
    PutBack,
    StartAgain,
    Tracks,

    /// <summary>Starts the track of the same line. The game adds these lines by itself.</summary>
    StartTrack,

    Back,
    Licenses,
    Quit,
}

/// <summary>The contents of <c>menus.json</c>: the texts, places, sizes and colors of all menus.</summary>
internal sealed record MenusFile
{
    public const string FileName = "menus.json";

    public static DataFormat<MenusFile> Format { get; } = new(
        "menus", version: 1, "The menus of the game.", RoadworksJson.Default.MenusFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue("The pause menu.")]
    public required MenuScreen<MenuAction> Paused { get; init; }

    [DataValue("The choice of a track. The game puts a line for each track above these lines, with its best time.")]
    public required MenuScreen<MenuAction> Tracks { get; init; }

    [DataValue("The line for the test area, below the tracks.")]
    public required string TestArea { get; init; }

    [DataValue("Shown beside a track that has no best time yet.")]
    public required string NoBestTime { get; init; }

    [DataValue("What the menus say when the player's settings are damaged or cannot be saved.")]
    public required PlayerFileTexts PlayerFiles { get; init; }
}
