// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>How a match begins. The same start and the same choices always give the same match.</summary>
public sealed record MatchStart
{
    /// <summary>Gets the deck of side 0, as the names of its cards.</summary>
    [DataValue("The deck of side 0, as the names of its cards. A card that is there several times has its name there as often.")]
    public required IReadOnlyList<string> Deck { get; init; }

    /// <summary>Gets the deck of side 1, as the names of its cards.</summary>
    [DataValue("The deck of side 1, in the same way.")]
    public required IReadOnlyList<string> OtherDeck { get; init; }

    /// <summary>Gets the number that everything follows from that is up to chance.</summary>
    [DataValue("The number from which everything follows that is up to chance.")]
    public required int Seed { get; init; }

    /// <summary>Gets the side that begins, or null when chance says it.</summary>
    [DataValue("The side that begins. Left out, chance says it.", Minimum = 0, Maximum = 1)]
    public int? FirstSide { get; init; }

    /// <summary>Gets whether the decks are not shuffled before the first cards are drawn.</summary>
    [DataValue(
        "Put true when the decks keep their order at the beginning, such as for a match that teaches the game. The last card of the list is "
            + "then drawn first.")]
    public bool? AreDecksInOrder { get; init; }
}

/// <summary>A match that was written down, as its start and every choice. A game can use it as a part of the record that it saves.</summary>
/// <remarks>It is right only as long as the rules and the cards stay the same.</remarks>
public sealed record SavedMatch
{
    /// <summary>Gets how the match began.</summary>
    [DataValue("How the match began.")]
    public required MatchStart Start { get; init; }

    /// <summary>Gets all choices of both sides, in their order.</summary>
    [DataValue("All choices of both sides, in their order.")]
    public required IReadOnlyList<MatchChoice> Choices { get; init; }
}
