// 270101_code
// 270101_documentation
using System.Text.RegularExpressions;

namespace Shvlchck.CardMatches;

/// <summary>Finds mistakes in ready-made decks, together with the cards and the rules.</summary>
internal static class CardDecksCheck
{
    private const string DecksPath = "decks";

    public static IReadOnlyList<CardMistake> FindMistakes(CardDecksFile file, CardCatalog catalog)
    {
        CardMistake[] wrongNames =
        [
            .. file.Decks.Keys.Where(name => !Regex.IsMatch(name, CardMistakes.NamePattern)).Select(name => CardMistakes.DescribeWrongName(DecksPath, name)),
        ];

        // A wrong name cannot be a part of a path, so the place of any other mistake could not be found.
        return wrongNames.Length > 0 ? wrongNames : [.. file.Decks.SelectMany(deck => FindMistakes(deck.Value, $"{DecksPath}.{deck.Key}", catalog))];
    }

    private static IEnumerable<CardMistake> FindMistakes(DeckEntry deck, string path, CardCatalog catalog)
    {
        if (deck.Group is string group && catalog.Cards.All(card => card.Group != group))
        {
            string[] groups = [.. catalog.Cards.Select(card => card.Group).OfType<string>().Distinct()];
            yield return new CardMistake($"{path}.group", $"No card has the group '{group}'. The groups are {CardMistakes.ListNames(groups)}.");
        }

        foreach (DeckMistake mistake in catalog.CheckDeck(deck.ListCards()))
        {
            yield return new CardMistake($"{path}.cards", Describe(mistake, catalog.Rules.Deck), mistake.Card);
        }
    }

    private static string Describe(DeckMistake mistake, DeckRules rules)
    {
        return mistake.Kind switch
        {
            DeckMistakeKind.TooFewCards => $"The rules want {rules.Cards} cards, and the deck has {mistake.Count}. Add {rules.Cards - mistake.Count}.",
            DeckMistakeKind.TooManyCards => $"The rules want {rules.Cards} cards, and the deck has {mistake.Count}. Remove {mistake.Count - rules.Cards}.",
            DeckMistakeKind.TooManyCopies => $"'{mistake.Card}' is there {mistake.Count} times, and the rules allow {rules.MostCopies}. Lower it.",
            DeckMistakeKind.UnknownCard => $"There is no card '{mistake.Card}' in the card files. Correct the name, or add the card.",
            DeckMistakeKind.IsToken => $"'{mistake.Card}' is a token, and cannot be in a deck. Use another card.",
            _ => throw new InvalidOperationException($"There is no text for {mistake.Kind}."),
        };
    }
}
