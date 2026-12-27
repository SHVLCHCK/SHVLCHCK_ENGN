// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.DeepSett.Saving;

/// <summary>
/// The contents of a file in <c>saves/</c>: a game that a player can continue. Players keep these files for years, so a change that
/// old files do not have needs another version of the format.
/// </summary>
internal sealed record SavedGame
{
    public static DataFormat<SavedGame> Format { get; } = new(
        "saved-game", version: 1, "A saved game that the player can continue.", SavingJson.Default.SavedGame);

    [DataValue("Counts all saves of the player. The highest number is the newest save.", Minimum = 1, Maximum = 1000000000)]
    public required int Number { get; init; }

    [DataValue("The name of the place, for the list of saved games.")]
    public required string Title { get; init; }

    [DataValue("The file of the area.")]
    public required string AreaPath { get; init; }

    [DataValue("Where the hero stands, in tiles from the left edge of the area.", Minimum = 0, Maximum = 100000)]
    public required float X { get; init; }

    [DataValue("Where the hero stands, in tiles from the lower edge of the area.", Minimum = 0, Maximum = 100000)]
    public required float Y { get; init; }

    [DataValue("The side to which the hero looks.")]
    public required string Direction { get; init; }

    [DataValue("Whole numbers to remember, by their names, such as the hits that are left.")]
    public required IReadOnlyDictionary<string, int> Numbers { get; init; }

    [DataValue("The names of facts to remember, such as whom the hero has met.")]
    public required IReadOnlyList<string> Facts { get; init; }

    [DataValue("The tiles where something changed, by the file of the area and then by what happened there, such as 'dug'.")]
    public required IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyList<SavedTile>>> Tiles { get; init; }
}

/// <summary>A tile of an area.</summary>
internal readonly record struct SavedTile
{
    [DataValue("Its column, counted from 0 at the left.", Minimum = 0, Maximum = 100000)]
    public required int Column { get; init; }

    [DataValue("Its row, counted from 0 at the bottom.", Minimum = 0, Maximum = 100000)]
    public required int Row { get; init; }
}
