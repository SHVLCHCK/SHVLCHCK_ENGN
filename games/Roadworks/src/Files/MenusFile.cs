// 261227_code
// 261227_documentation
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

    /// <summary>Opens the choice of a track for a race.</summary>
    Race,

    /// <summary>Opens the choice of a track for driving alone against the clock.</summary>
    TimeTrial,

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

    [DataValue("The choice of a track for a race. The game puts a line for each track above these lines, with its best lap.")]
    public required MenuScreen<MenuAction> RaceTracks { get; init; }

    [DataValue("The choice of a track for driving alone against the clock. The game adds the same lines.")]
    public required MenuScreen<MenuAction> TimeTrialTracks { get; init; }

    [DataValue("The line for the test area, below the tracks for driving alone.")]
    public required string TestArea { get; init; }

    [DataValue("Shown beside a track that has no best time yet.")]
    public required string NoBestTime { get; init; }

    [DataValue("What the menus say when the player's settings are damaged or cannot be saved.")]
    public required PlayerFileTexts PlayerFiles { get; init; }
}
