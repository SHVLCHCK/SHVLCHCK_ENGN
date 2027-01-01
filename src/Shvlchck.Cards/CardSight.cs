// 270101_code
// 270101_documentation
namespace Shvlchck.Cards;

/// <summary>Who can see what is printed on a card.</summary>
public enum CardSight
{
    /// <summary>Everybody, such as for a card that lies open on the table.</summary>
    Everybody = 0,

    /// <summary>Only the side to which the place belongs, such as for a card in a hand.</summary>
    Owner = 1,

    /// <summary>Nobody, such as for a card in the deck, or one that lies with its back up.</summary>
    Nobody = 2,
}
