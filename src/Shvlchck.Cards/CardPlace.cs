// 270101_code
// 270101_documentation
namespace Shvlchck.Cards;

/// <summary>A place for any number of cards, such as a deck, a hand, a pile or a row on the table.</summary>
/// <param name="Name">Its name, for messages and tests.</param>
/// <param name="Sight">Who sees a card that comes here. A single card can be different.</param>
/// <param name="Owner">The number of the side that it belongs to, or null when it belongs to nobody.</param>
public sealed record CardPlace(string Name, CardSight Sight, int? Owner = null);
