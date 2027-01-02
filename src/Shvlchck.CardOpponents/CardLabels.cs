// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardOpponents;

/// <summary>Looks up what the labels of cards are worth, such as how rare they are. Only the game knows its labels.</summary>
internal static class CardLabels
{
    /// <summary>Finds the points for each card that has one of the labels.</summary>
    public static IReadOnlyDictionary<PrintedCard, double> Read(
        CardCatalog catalog, IReadOnlyDictionary<string, double>? points, Func<PrintedCard, string?>? getLabel)
    {
        if (points is null || points.Count == 0)
        {
            return new Dictionary<PrintedCard, double>();
        }

        if (getLabel is null)
        {
            throw new ArgumentException(
                "The file of the opponent has 'labels', but nothing says which card has which one. Give a function for it.", nameof(getLabel));
        }

        Dictionary<PrintedCard, string> found = [];

        foreach (PrintedCard card in catalog.Cards)
        {
            if (getLabel(card) is string label)
            {
                found.Add(card, label);
            }
        }

        string[] unknown = [.. points.Keys.Except(found.Values)];
        return unknown.Length > 0
            ? throw new ShvlchckException(
                CardOpponentErrorCodes.WrongOpponent,
                $"No card has these labels, which the file of the opponent names: {string.Join(", ", unknown)}. "
                    + $"The cards have {string.Join(", ", found.Values.Distinct())}. Correct the names, or remove them.")
            : found.Where(card => points.ContainsKey(card.Value)).ToDictionary(card => card.Key, card => points[card.Value]);
    }
}
