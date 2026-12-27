// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>The contents of a file in <c>battles</c>: a map, who stands where at first, and who comes later.</summary>
internal sealed record BattleFile
{
    public static DataFormat<BattleFile> Format { get; } = new(
        "battle", version: 2, "The map of a battle, who stands where at first, and who comes later.", TurnedEarthJson.Default.BattleFile);

    [DataValue("The name of the battle.")]
    public required string Title { get; init; }

    [DataValue(
        "True when each side sees only what is near its own people, and remembers what it has seen before. False shows everything to both.")]
    public required bool HidesAreas { get; init; }

    [DataValue("What each character of the drawing in 'rows' is. A name here is one character.")]
    public required IReadOnlyDictionary<string, BattleTileEntry> Legend { get; init; }

    [DataValue(
        "The map as a drawing made of text, with one text for each row of tiles, from the top to the bottom. Each character is a tile "
            + "that 'legend' explains. All rows need the same number of characters. To move somebody, move their character.")]
    public required IReadOnlyList<string> Rows { get; init; }

    [DataValue("Who comes out of the holes, and when. Leave it out when nobody does.")]
    public IReadOnlyList<ArrivalEntry>? Arrivals { get; init; }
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

    [DataValue(
        "The name of a hole on the tile, for 'arrivals'. Any name is fine, but only one tile of the map can have it. "
            + "Leave it out when there is no hole.")]
    public string? Hole { get; init; }
}

/// <summary>Somebody who comes out of a hole during a battle.</summary>
internal sealed record ArrivalEntry
{
    [DataValue("The name of the hole. It is the 'hole' of a character in 'legend'.")]
    public required string Hole { get; init; }

    [DataValue(
        "The round at whose beginning they come out. The hole shows them one round before. When somebody stands on the hole, they come as "
            + "soon as it is free. One hole lets out one in a round.",
        Minimum = 2,
        Maximum = 1000)]
    public required int Round { get; init; }

    [DataValue("Who it is. It is a name from pieces.json.")]
    public required string Piece { get; init; }

    [DataValue("Whose side they are on.")]
    public required Side Side { get; init; }
}
