// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>The contents of a file in <c>battles</c>: a map, and who stands where at first.</summary>
internal sealed record BattleFile
{
    public static DataFormat<BattleFile> Format { get; } = new(
        "battle", version: 1, "The map of a battle, and who stands where at first.", TurnedEarthJson.Default.BattleFile);

    [DataValue("The name of the battle.")]
    public required string Title { get; init; }

    [DataValue("What each character of the drawing in 'rows' is. A name here is one character.")]
    public required IReadOnlyDictionary<string, BattleTileEntry> Legend { get; init; }

    [DataValue(
        "The map as a drawing made of text, with one text for each row of tiles, from the top to the bottom. Each character is a tile "
            + "that 'legend' explains. All rows need the same number of characters. To move somebody, move their character.")]
    public required IReadOnlyList<string> Rows { get; init; }
}

/// <summary>What a character in the drawing of a battle means.</summary>
internal sealed record BattleTileEntry
{
    [DataValue("The ground of the tile. It is a name from ground.json.")]
    public required string Ground { get; init; }

    [DataValue(
        "Who stands on the tile at first. It is a name from pieces.json. For somebody larger than one tile, this is the lower left one. "
            + "Leave it out when nobody stands there.")]
    public string? Piece { get; init; }

    [DataValue("Whose side they are on. It is needed when 'piece' is there.")]
    public Side? Side { get; init; }
}
