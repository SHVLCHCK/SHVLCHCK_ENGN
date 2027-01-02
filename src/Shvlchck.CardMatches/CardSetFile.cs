// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Cards of a game with what is printed on them. A game can have several of these files, such as one for each group.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>forest-cards.json</c>. The format is <c>schemas/card-set.schema.json</c>. What only
/// the game knows, such as pictures, belongs into a file of the game, under the same names.
/// </remarks>
public sealed record CardSetFile
{
    /// <summary>Gets the cards by their names.</summary>
    [DataValue(
        "The cards, by names of your own, such as 'gate-guard'. A name has only lowercase letters, digits and hyphens. Decks use it, so do not "
            + "change it later.")]
    public required IReadOnlyDictionary<string, CardEntry> Cards { get; init; }

    internal static DataFormat<CardSetFile> Format { get; } = new(
        "card-set", version: 1, "Cards of a game with what is printed on them.", CardMatchesJson.Default.CardSetFile);
}

/// <summary>What is printed on one card, for data files.</summary>
public sealed record CardEntry
{
    /// <summary>Gets the name that players see.</summary>
    [DataValue("The name that players see, such as 'Guard at the Gate'.")]
    public required string Title { get; init; }

    /// <summary>Gets the name of its kind.</summary>
    [DataValue("Its kind, with a name from 'kinds' in the rules, such as 'creature'.")]
    public required string Kind { get; init; }

    /// <summary>Gets the group that it belongs to, or null.</summary>
    [DataValue("The color, family or faction that it belongs to. As a shard, it helps to pay for cards of this group. Left out, it has none.")]
    public string? Group { get; init; }

    /// <summary>Gets what it costs, or null for nothing.</summary>
    [DataValue("How many shards it costs. Left out, it costs nothing.", Minimum = 0, Maximum = 400)]
    public int? Cost { get; init; }

    /// <summary>Gets how much damage it deals, or null.</summary>
    [DataValue("How much damage it deals in a fight. Cards that fight need it, and others cannot have it.", Minimum = 0, Maximum = 9999)]
    public int? Attack { get; init; }

    /// <summary>Gets how much damage destroys it, or null.</summary>
    [DataValue("How much damage destroys it. Cards that fight need it, and others cannot have it.", Minimum = 1, Maximum = 9999)]
    public int? Health { get; init; }

    /// <summary>Gets the names of its keywords, or null for none.</summary>
    [DataValue("Its keywords, with the names from 'keywords' in the rules. Only for cards that fight.")]
    public IReadOnlyList<string>? Keywords { get; init; }

    /// <summary>Gets how many shards stay spent in the next turn of its player, or null for none.</summary>
    [DataValue("How many shards of its player stay spent in their next turn, as a part of its price. Left out, it is none.", Minimum = 1, Maximum = 400)]
    public int? LocksShards { get; init; }

    /// <summary>Gets what it can do beyond fighting, or null for nothing.</summary>
    [DataValue(
        "What it can do beyond fighting, put together from building blocks. 'kind' says whether an ability begins at a moment, is used by the "
            + "player, or always holds. Abilities that begin at the same moment come in this order.")]
    public IReadOnlyList<CardAbility>? Abilities { get; init; }

    /// <summary>Gets whether it is a token.</summary>
    [DataValue("Put true for a token, which comes only from other cards. It cannot be in a deck, and is gone when it leaves the table.")]
    public bool? IsToken { get; init; }
}
