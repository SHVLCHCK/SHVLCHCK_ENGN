// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.SavedGames;

/// <summary>A game that a player can continue, which is the contents of a file in <c>saves/</c>. <see cref="SaveSlots"/> reads and writes it.</summary>
public sealed record SavedGame
{
    /// <summary>Gets a number that is higher than that of every earlier save, so the highest one is the newest.</summary>
    [DataValue("Counts all saves of the player. The highest number is the newest save.", Minimum = 1, Maximum = 1000000000)]
    public required int Number { get; init; }

    /// <summary>Gets the name of the place as the player sees it.</summary>
    [DataValue("The name of the place, for the list of saved games.")]
    public required string Title { get; init; }

    /// <summary>Gets the file of the area.</summary>
    [DataValue("The file of the area.")]
    public required string AreaPath { get; init; }

    /// <summary>Gets where the hero stands, in tiles from the left edge of the area.</summary>
    [DataValue("Where the hero stands, in tiles from the left edge of the area.", Minimum = -100000, Maximum = 100000)]
    public required float X { get; init; }

    /// <summary>Gets where the hero stands, in tiles from the lower edge of the area.</summary>
    [DataValue("Where the hero stands, in tiles from the lower edge of the area.", Minimum = -100000, Maximum = 100000)]
    public required float Y { get; init; }

    /// <summary>Gets the side to which the hero looks.</summary>
    [DataValue("The side to which the hero looks.")]
    public required string Direction { get; init; }

    /// <summary>Gets the numbers of the <see cref="GameMemory"/>.</summary>
    [DataValue("Whole numbers to remember, by their names, such as the hits that are left.")]
    public required IReadOnlyDictionary<string, int> Numbers { get; init; }

    /// <summary>Gets the facts of the <see cref="GameMemory"/>.</summary>
    [DataValue("The names of facts to remember, such as whom the hero has met.")]
    public required IReadOnlyList<string> Facts { get; init; }

    /// <summary>Gets the changed tiles of the <see cref="GameMemory"/>.</summary>
    [DataValue("The tiles where something changed, by the file of the area and then by what happened there, such as 'dug'.")]
    public required IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyList<SavedTile>>> Tiles { get; init; }

    /// <summary>
    /// Players keep these files for years, so a change that old files do not have needs another version of the format, which still reads
    /// this one.
    /// </summary>
    internal static DataFormat<SavedGame> Format { get; } = new(
        "saved-game", version: 1, "A saved game that the player can continue.", SavedGamesJson.Default.SavedGame);
}
