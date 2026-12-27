// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Menus;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>What a line of a menu does.</summary>
[JsonConverter(typeof(DataEnumConverter<MenuAction>))]
internal enum MenuAction
{
    Continue,
    BeginAgain,

    /// <summary>Goes on to the next level of the computer.</summary>
    ChangeLevel,
    Licenses,
    Quit,
}

/// <summary>The contents of <c>menus.json</c>: the texts, places, sizes and colors of all menus.</summary>
internal sealed record MenusFile
{
    public const string FileName = "menus.json";

    public static DataFormat<MenusFile> Format { get; } = new(
        "menus", version: 2, "The menus of the game.", TurnedEarthJson.Default.MenusFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue("The pause menu. {level} in its note is replaced by how well the computer plays now.")]
    public required MenuScreen<MenuAction> Paused { get; init; }

    [DataValue("The names of the levels of the computer, for {level}.")]
    public required LevelNames Levels { get; init; }

    [DataValue("The screen after a battle that the villagers won. {rounds} in its note is replaced by the number of rounds.")]
    public required MenuScreen<MenuAction> VillagersWon { get; init; }

    [DataValue("The screen after a battle that the raiders won. {rounds} in its note is replaced by the number of rounds.")]
    public required MenuScreen<MenuAction> RaidersWon { get; init; }

    [DataValue("What the menus say when the player's settings are damaged or cannot be saved.")]
    public required PlayerFileTexts PlayerFiles { get; init; }
}

/// <summary>The names of the levels for the player.</summary>
internal sealed record LevelNames
{
    [DataValue("The name of the level for beginners.")]
    public required string Easy { get; init; }

    [DataValue("The name of the level for most players.")]
    public required string Normal { get; init; }

    [DataValue("The name of the hardest level.")]
    public required string Hard { get; init; }

    public string GetName(ComputerLevel level)
    {
        return level switch
        {
            ComputerLevel.Easy => Easy,
            ComputerLevel.Normal => Normal,
            ComputerLevel.Hard => Hard,
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, "There is no such level."),
        };
    }
}
