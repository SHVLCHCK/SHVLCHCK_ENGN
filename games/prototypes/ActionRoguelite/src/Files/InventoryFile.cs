// 261231_code
// 261231_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>inventory.json</c>: how large the bag and the chest are, where she wears things, and what she has at the beginning.</summary>
internal sealed record InventoryFile
{
    public const string FileName = "inventory.json";

    public static DataFormat<InventoryFile> Format { get; } = new(
        "inventory", version: 1, "The bag, the storage chest, what she wears, and what she begins with.", GameJson.Default.InventoryFile);

    [DataValue("How many squares the bag has.", Minimum = 1, Maximum = 100)]
    public required int BagSquares { get; init; }

    [DataValue("How many squares the storage chest has.", Minimum = 1, Maximum = 400)]
    public required int ChestSquares { get; init; }

    [DataValue("The places where she wears things, from top to bottom.")]
    public required IReadOnlyList<WornPlace> Worn { get; init; }

    [DataValue("What she wears before the first night, by the names of the things in items.json.")]
    public required IReadOnlyList<string> StartsWearing { get; init; }

    [DataValue("What is in her bag before the first night, with how many of each.", Minimum = 1, Maximum = 999)]
    public required IReadOnlyDictionary<string, int> StartsWith { get; init; }

    [DataValue("How near she has to come to a thing on the ground to pick it up, in tiles.", Minimum = 0.2, Maximum = 5)]
    public required float PicksUpWithinTiles { get; init; }

    [DataValue("How many honey cakes lie at a resting place.", Minimum = 0, Maximum = 20)]
    public required int CakesAtRest { get; init; }

    [DataValue("How many honey cakes are in a treasure chest once she has everything else.", Minimum = 1, Maximum = 20)]
    public required int CakesInChest { get; init; }
}

/// <summary>A place where she wears one thing.</summary>
internal sealed record WornPlace
{
    [DataValue("The word beside it, such as 'Hat'.")]
    public required string Word { get; init; }

    [DataValue("The kinds of things that fit there, as items.json names them. In a game with swords and shields, a hand could accept both.")]
    public required IReadOnlyList<string> Accepts { get; init; }

    [DataValue("Whether something must always be there, such as a tool. Leave it out for no.")]
    public bool? IsNeeded { get; init; }
}
