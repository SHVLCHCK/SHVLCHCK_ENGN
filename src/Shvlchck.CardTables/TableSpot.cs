// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardTables;

/// <summary>Something on the table at which the player can point, and that keys can reach.</summary>
/// <param name="Name">
/// What it is: one of the names here, one of <see cref="TableButtonNames"/>, or a name of the game's own for something on a page of its own.
/// </param>
/// <param name="Number">The number of the card or the side, or which one of several with this name.</param>
public readonly record struct TableSpot(string Name, int Number = 0)
{
    /// <summary>A card in a hand or on the table, with its number in the match.</summary>
    public const string Card = "card";

    /// <summary>The life of a side, which can be a target.</summary>
    public const string Player = "player";

    /// <summary>The cards of a side that are gone.</summary>
    public const string Graveyard = "graveyard";

    /// <summary>The place for the shards of the player.</summary>
    public const string Shards = "shards";

    /// <summary>The table itself, onto which a card can be dragged.</summary>
    public const string Table = "table";

    /// <summary>A card on the page with all cards of a graveyard, with its number in the match.</summary>
    public const string GraveyardCard = "graveyardCard";

    /// <summary>Gets whether it is a button. Everything that is no thing of the table is one.</summary>
    internal bool IsButton => Name is not (Card or Player or Graveyard or Shards or Table or GraveyardCard);

    /// <summary>Gives the spot of a card in a hand or on the table.</summary>
    /// <param name="card">Its number in the match.</param>
    public static TableSpot OfCard(int card)
    {
        return new TableSpot(Card, card);
    }

    /// <summary>Gives the spot of the life of a side.</summary>
    /// <param name="side">The side, 0 for the player.</param>
    public static TableSpot OfPlayer(int side)
    {
        return new TableSpot(Player, side);
    }

    /// <summary>Gives the target that it is for a card, or null when it can be none.</summary>
    internal MatchTarget? ToTarget()
    {
        return Name switch
        {
            Card => MatchTarget.OfCard(Number),
            Player => MatchTarget.OfPlayer(Number),
            _ => null,
        };
    }
}
