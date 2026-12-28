// 261227_code
// 261227_documentation
namespace Shvlchck.Games.CallASpade;

/// <summary>Who plays against whom, and with which cards.</summary>
/// <param name="Opponent">The place of the guest who sits at the back of the table.</param>
/// <param name="Cards">The place of the guest whose cards are in the deck.</param>
/// <param name="Lender">The place of the guest who lends cards too, or null.</param>
/// <param name="IsEvening">True for a game of the evening, which counts for how far it has come.</param>
/// <param name="IsLesson">True for the prepared game that teaches the rules.</param>
internal readonly record struct MatchSetup(int Opponent, int Cards, int? Lender, bool IsEvening, bool IsLesson);
