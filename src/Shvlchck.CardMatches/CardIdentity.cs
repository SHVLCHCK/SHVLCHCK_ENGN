// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>
/// A card that is remembered for later. A token that is gone leaves its number to another one, so the number alone could mean the wrong card. What
/// is printed on it and its home stay known here.
/// </summary>
/// <param name="Number">The number of the card, or <see cref="MatchState.NoCard"/>.</param>
/// <param name="Serial">Its serial number, which no other card of the match ever has.</param>
/// <param name="Printed">What is printed on it, as its place in the catalog.</param>
/// <param name="Home">The side to which it belongs.</param>
internal readonly record struct CardIdentity(int Number, int Serial, int Printed, int Home)
{
    public static CardIdentity None { get; } = new(MatchState.NoCard, -1, -1, 0);

    public bool IsCard => Number != MatchState.NoCard;
}
