// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Menus;

namespace Shvlchck.Games.CallASpade.Files;

/// <summary>What a line of a menu does.</summary>
[JsonConverter(typeof(DataEnumConverter<MenuAction>))]
internal enum MenuAction
{
    /// <summary>Goes on with the game.</summary>
    Continue,

    /// <summary>Begins a new game with the same cards.</summary>
    PlayAgain,

    /// <summary>Opens the menu with the guests.</summary>
    ChooseGuest,

    /// <summary>Begins a new game with the cards of the guest in this line. The game makes these lines itself.</summary>
    Guest,

    /// <summary>Goes on to the next level of the computer.</summary>
    ChangeLevel,

    /// <summary>Goes back to the menu before.</summary>
    Back,
    Licenses,
    Quit,
}

/// <summary>The contents of <c>menus.json</c>: the texts, places, sizes and colors of all menus.</summary>
internal sealed record MenusFile
{
    public const string FileName = "menus.json";

    public static DataFormat<MenusFile> Format { get; } = new(
        "menus", version: 1, "The menus of the game.", CallASpadeJson.Default.MenusFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue("The pause menu. {level} in its note is replaced by how well the computer plays now.")]
    public required MenuScreen<MenuAction> Paused { get; init; }

    [DataValue("The names of the levels of the computer, for {level}.")]
    public required LevelNames Levels { get; init; }

    [DataValue("The menu that chooses whose cards are in the deck. The lines with the guests come before the lines in this file.")]
    public required MenuScreen<MenuAction> ChooseGuest { get; init; }

    [DataValue("The screen after the player won against the computer. {near} in its note is replaced by the honey of the player, and {far} by the honey of the computer.")]
    public required MenuScreen<MenuAction> Won { get; init; }

    [DataValue("The screen after the computer won, with the same names in braces.")]
    public required MenuScreen<MenuAction> Lost { get; init; }

    [DataValue("The screen after a game that the player in front won, when one person plays both sides. {near} and {far} in its note are replaced by the honey of both.")]
    public required MenuScreen<MenuAction> NearWon { get; init; }

    [DataValue("The screen after a game that the player at the back won, when one person plays both sides. {near} and {far} in its note are replaced by the honey of both.")]
    public required MenuScreen<MenuAction> FarWon { get; init; }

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
