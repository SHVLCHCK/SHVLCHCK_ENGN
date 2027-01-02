// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>All cards that a game has, with its rules. It never changes, so all matches can share one.</summary>
public sealed class CardCatalog
{
    private readonly Dictionary<string, PrintedCard> cardsByName = new(StringComparer.Ordinal);
    private readonly List<PrintedCard> cards = [];
    private readonly double[] worthOfKeywords = new double[(int)CardKeyword.Shielded + 1];

    /// <summary>Puts together what was checked before.</summary>
    internal CardCatalog(CardRulesFile rules, IEnumerable<CardSetFile> sets)
    {
        Rules = rules;
        string[] kinds = [.. rules.Kinds.Keys];

        foreach ((string name, CardEntry entry) in sets.SelectMany(set => set.Cards))
        {
            PrintedCard card = new(name, entry, cards.Count, Array.IndexOf(kinds, entry.Kind), rules);
            cards.Add(card);
            cardsByName.Add(name, card);
        }

        AbilityPreparer preparer = new(this);

        foreach (PrintedCard card in cards)
        {
            card.Prepare(preparer);
        }

        HasLastingAbilities = cards.Exists(card => card.LastingAbilities.Length > 0);

        foreach ((string name, double worth) in rules.Worth?.Keywords ?? new Dictionary<string, double>())
        {
            worthOfKeywords[(int)rules.Keywords![name]] = worth;
        }
    }

    /// <summary>Gets the rules.</summary>
    public CardRulesFile Rules { get; }

    /// <summary>Gets all cards, also the tokens, in the order of the files.</summary>
    public IReadOnlyList<PrintedCard> Cards => cards;

    /// <summary>Without any, a match never has to look for them.</summary>
    internal bool HasLastingAbilities { get; }

    /// <summary>Reads the cards, and finds everything that cannot work, also together with the rules.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="rules">The rules, from <see cref="CardRulesFile.Load"/>.</param>
    /// <param name="fileNames">The files with cards, such as <c>forest-cards.json</c>. At least one.</param>
    /// <returns>The catalog.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when a file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct
    /// them.
    /// </exception>
    public static CardCatalog Load(GameData data, CardRulesFile rules, params string[] fileNames)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(fileNames);
        ArgumentOutOfRangeException.ThrowIfZero(fileNames.Length, nameof(fileNames));
        return data.ReadChecked(() =>
        {
            // An ability can name a token of any file, so all of them are read before the first one is checked.
            CardSetFile[] sets = [.. fileNames.Select(fileName => data.Read(fileName, CardSetFile.Format))];

            for (int number = 0; number < sets.Length; number++)
            {
                IReadOnlyList<CardMistake> mistakes = CardSetCheck.FindMistakes(sets[number], rules, sets[..number], sets);
                CardMistakes.ThrowIfAny(fileNames[number], data.ReadBytes(fileNames[number]), mistakes);
            }

            return new CardCatalog(rules, sets);
        });
    }

    /// <summary>Finds a card by its name in the data.</summary>
    /// <param name="name">The name, such as <c>gate-guard</c>.</param>
    /// <returns>The card, or null when there is none.</returns>
    public PrintedCard? Find(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return cardsByName.GetValueOrDefault(name);
    }

    /// <summary>Finds what is wrong with a deck, such as while a player builds one. A match can begin with any deck, so ask this before.</summary>
    /// <param name="deck">The names of its cards. A card that is there several times has its name there as often.</param>
    /// <returns>Everything that is wrong. The list is empty when the deck is right.</returns>
    public IReadOnlyList<DeckMistake> CheckDeck(IReadOnlyList<string> deck)
    {
        ArgumentNullException.ThrowIfNull(deck);
        List<DeckMistake> mistakes = [];

        if (deck.Count != Rules.Deck.Cards)
        {
            mistakes.Add(new DeckMistake(deck.Count < Rules.Deck.Cards ? DeckMistakeKind.TooFewCards : DeckMistakeKind.TooManyCards, null, deck.Count));
        }

        foreach (IGrouping<string, string> copies in deck.GroupBy(name => name, StringComparer.Ordinal))
        {
            PrintedCard? card = Find(copies.Key);

            if (card is null)
            {
                mistakes.Add(new DeckMistake(DeckMistakeKind.UnknownCard, copies.Key, copies.Count()));
            }
            else if (card.IsToken)
            {
                mistakes.Add(new DeckMistake(DeckMistakeKind.IsToken, copies.Key, copies.Count()));
            }
            else if (copies.Count() > Rules.Deck.MostCopies)
            {
                mistakes.Add(new DeckMistake(DeckMistakeKind.TooManyCopies, copies.Key, copies.Count()));
            }
        }

        return mistakes;
    }

    /// <summary>What a keyword is worth when the match chooses a target.</summary>
    internal double GetWorth(CardKeyword keyword)
    {
        return worthOfKeywords[(int)keyword];
    }

    /// <summary>A match needs at least cards that exist, and that are no tokens.</summary>
    internal PrintedCard GetForDeck(string name)
    {
        PrintedCard card = Find(name)
            ?? throw new ArgumentException($"There is no card '{name}' in the catalog. Use CheckDeck before a match begins.", nameof(name));
        return card.IsToken
            ? throw new ArgumentException($"'{name}' is a token, and cannot be in a deck. Use CheckDeck before a match begins.", nameof(name))
            : card;
    }
}

/// <summary>Something that is wrong with a deck. The game shows its own words for it.</summary>
/// <param name="Kind">What is wrong.</param>
/// <param name="Card">The name of the card in the data, or null when it is about the whole deck.</param>
/// <param name="Count">How many cards the deck has, or how often this card is in it.</param>
public readonly record struct DeckMistake(DeckMistakeKind Kind, string? Card, int Count);

/// <summary>What is wrong with a deck.</summary>
public enum DeckMistakeKind
{
    /// <summary>It has fewer cards than the rules say.</summary>
    TooFewCards,

    /// <summary>It has more cards than the rules say.</summary>
    TooManyCards,

    /// <summary>The same card is in it too often.</summary>
    TooManyCopies,

    /// <summary>The game has no such card.</summary>
    UnknownCard,

    /// <summary>It is a token, which comes only from other cards.</summary>
    IsToken,
}
