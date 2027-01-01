// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Cards;

/// <summary>A card with a name of its own, such as a joker or a card with a power.</summary>
public sealed record SingleCard
{
    /// <summary>Gets the name, such as <c>joker</c>.</summary>
    [DataValue("The name of the card, such as joker. The game finds it by this name.")]
    public required string Name { get; init; }

    /// <summary>Gets the group that it belongs to, or null.</summary>
    [DataValue("The color, suit or family that it belongs to. Left out, it has none.")]
    public string? Group { get; init; }

    /// <summary>Gets its number, or null.</summary>
    [DataValue("Its number. Left out, it has none.", Minimum = -1000, Maximum = 1000)]
    public int? Number { get; init; }

    /// <summary>Gets how often it is in the deck.</summary>
    [DataValue("How often it is in the deck.", Minimum = 1, Maximum = 100)]
    public required int Copies { get; init; }
}
