// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Whom a side chooses for an ability: a card on the table or a player. Make one with the methods of this type.</summary>
public readonly record struct MatchTarget
{
    /// <summary>Gets the number of the card, or null for a player.</summary>
    [DataValue("The number of the card, when it is a card.", Minimum = 0)]
    public int? Card { get; init; }

    /// <summary>Gets the side of the player, or null for a card.</summary>
    [DataValue("The side of the player, when it is a player.", Minimum = 0, Maximum = 1)]
    public int? Player { get; init; }

    /// <summary>Chooses a card.</summary>
    /// <param name="card">The number of the card.</param>
    /// <returns>The target.</returns>
    public static MatchTarget OfCard(int card)
    {
        return new MatchTarget { Card = card };
    }

    /// <summary>Chooses a player.</summary>
    /// <param name="side">The side of the player, 0 or 1.</param>
    /// <returns>The target.</returns>
    public static MatchTarget OfPlayer(int side)
    {
        return new MatchTarget { Player = side };
    }

    /// <summary>Writes the target down with its number, for messages and tests. It never says what is printed on a card.</summary>
    /// <returns>The text, such as <c>12</c> or <c>player 1</c>.</returns>
    public override string ToString()
    {
        return Player is int side ? $"player {side}" : $"{Card}";
    }
}
