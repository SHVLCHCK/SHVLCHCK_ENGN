// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Numbers;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>
/// The contents of <c>items.json</c>: what the things of <c>finds.json</c> are in a bag, and what they do. It is a file of its own, because
/// <c>finds.json</c> belongs to the engine, and a game without a bag does not need any of this.
/// </summary>
internal sealed record ItemsFile
{
    public const string FileName = "items.json";

    public static DataFormat<ItemsFile> Format { get; } = new(
        "items", version: 1, "What the things of finds.json are in a bag, and what they do.", GameJson.Default.ItemsFile);

    [DataValue("Every thing of finds.json, by its name there. Sorting a bag puts them into the order of this list.")]
    public required IReadOnlyDictionary<string, ItemEntry> Items { get; init; }
}

/// <summary>What one thing is in a bag.</summary>
internal sealed record ItemEntry
{
    [DataValue("What kind of thing it is, such as 'hat'. The places in inventory.json say which kinds they accept.")]
    public required string Kind { get; init; }

    [DataValue("Its picture.", FileExtension = ".png")]
    public required string Picture { get; init; }

    [DataValue("How many of it fit into one square. Leave it out for one. More than one needs 'canBeSeveral' in finds.json.", Minimum = 2, Maximum = 999)]
    public int? MostInSquare { get; init; }

    [DataValue("The tool of heroine.json that this is. Every tool there needs one thing.")]
    public string? Tool { get; init; }

    [DataValue("The jar of heroine.json that this is. Every jar there needs one thing.")]
    public string? Jar { get; init; }

    [DataValue("What it does to the numbers of fight/upgrades.json while she wears it.")]
    public IReadOnlyList<NumberChange>? Changes { get; init; }
}
