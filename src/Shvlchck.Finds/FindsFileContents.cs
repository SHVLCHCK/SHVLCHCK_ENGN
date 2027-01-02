// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Finds;

/// <summary>The contents of <c>finds.json</c>, in which a game describes its things, chests and doors.</summary>
internal sealed record FindsFileContents
{
    public static DataFormat<FindsFileContents> Format { get; } = new(
        "finds", version: 1, "The things to find, the chests and doors, and what people give and take.", FindsJson.Default.FindsFileContents);

    [DataValue("The things that can be carried, by names of your own, such as 'gate-key'.")]
    public required IReadOnlyDictionary<string, ThingEntry> Things { get; init; }

    [DataValue("The chests, by the mark of their tile on a map. Each mark has exactly one tile.")]
    public IReadOnlyDictionary<string, ChestEntry>? Chests { get; init; }

    [DataValue("The doors, by the mark of their tiles on a map. A door can be several tiles, which open together.")]
    public IReadOnlyDictionary<string, DoorEntry>? Doors { get; init; }

    [DataValue("Things that somebody gives, by the fact that a conversation or the game sets. Each comes once, also after loading a saved game.")]
    public IReadOnlyDictionary<string, string>? Gifts { get; init; }

    [DataValue("Things that are taken away, by a fact, in the same way as 'gifts'. One of the thing goes, once.")]
    public IReadOnlyDictionary<string, string>? Takes { get; init; }
}
