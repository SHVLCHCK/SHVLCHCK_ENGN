// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Opponent;
using Shvlchck.Games.TurnedEarth.Rules;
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

    /// <summary>Goes on to the next battle in <c>battles.json</c>, and after the last one to the first.</summary>
    NextBattle,
}

/// <summary>The contents of <c>menus.json</c>: the texts, places, sizes and colors of all menus.</summary>
internal sealed record MenusFile
{
    public const string FileName = "menus.json";

    public static DataFormat<MenusFile> Format { get; } = new(
        "menus", version: 3, "The menus of the game.", TurnedEarthJson.Default.MenusFile);

    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    [DataValue(
        "The pause menu. In its note, {battle} is replaced by the name of the battle, and {level} by how well the computer plays now.")]
    public required MenuScreen<MenuAction> Paused { get; init; }

    [DataValue("The names of the levels of the computer, for {level}.")]
    public required LevelNames Levels { get; init; }

    [DataValue(
        "The screen after a battle that the villagers won. In its note, {reason} is replaced by why, and {rounds} by the number of rounds.")]
    public required MenuScreen<MenuAction> VillagersWon { get; init; }

    [DataValue(
        "The screen after a battle that the raiders won. In its note, {reason} is replaced by why, and {rounds} by the number of rounds.")]
    public required MenuScreen<MenuAction> RaidersWon { get; init; }

    [DataValue("Why a battle is over, for {reason}.")]
    public required EndingTexts Endings { get; init; }

    [DataValue("Told at the top after the level of the computer was changed in the middle of a battle.")]
    public required string LevelAfterBeginning { get; init; }

    [DataValue("What the menus say when the player's settings are damaged or cannot be saved.")]
    public required PlayerFileTexts PlayerFiles { get; init; }
}

/// <summary>Why a battle is over, in words for the player.</summary>
internal sealed record EndingTexts
{
    [DataValue("No raider is left.")]
    public required string RaidersDrivenOff { get; init; }

    [DataValue("No villager is left.")]
    public required string VillagersGone { get; init; }

    [DataValue("Somebody is out who had to stay. {who} is their name.")]
    public required string ProtectedIsOut { get; init; }

    [DataValue("The last round is over. {last} is its number.")]
    public required string RoundsRanOut { get; init; }

    [DataValue("Every hole is closed.")]
    public required string HolesClosed { get; init; }

    [DataValue("The grain has lasted until the last round. {last} is its number.")]
    public required string GrainKept { get; init; }

    [DataValue("The grain is gone.")]
    public required string GrainGone { get; init; }

    public string GetText(BattleEnd end)
    {
        return end switch
        {
            BattleEnd.None => "",
            BattleEnd.RaidersDrivenOff => RaidersDrivenOff,
            BattleEnd.VillagersGone => VillagersGone,
            BattleEnd.ProtectedIsOut => ProtectedIsOut,
            BattleEnd.RoundsRanOut => RoundsRanOut,
            BattleEnd.HolesClosed => HolesClosed,
            BattleEnd.GrainKept => GrainKept,
            BattleEnd.GrainGone => GrainGone,
            _ => throw new ArgumentOutOfRangeException(nameof(end), end, "There is no such end."),
        };
    }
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
