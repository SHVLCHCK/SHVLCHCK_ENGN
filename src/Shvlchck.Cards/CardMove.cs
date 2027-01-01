// 270101_code
// 270101_documentation
namespace Shvlchck.Cards;

/// <summary>That a card went from one place to another, as everybody at the table saw it. It never says which card it was.</summary>
/// <param name="From">The number of the place that it left.</param>
/// <param name="FromIndex">
/// Where it was there, from 0, or null when that is a secret. Nobody else knows the order of the cards that somebody holds in their hand.
/// </param>
/// <param name="To">The number of the place to which it went.</param>
/// <param name="ToIndex">Where it is there, from 0, or null when that is a secret.</param>
public readonly record struct CardMove(int From, int? FromIndex, int To, int? ToIndex);
