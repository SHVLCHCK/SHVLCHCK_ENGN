// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardCollections;

/// <summary>A deck while a player changes it. It always says what is missing, and every change can be undone.</summary>
/// <remarks>
/// It never forgets a card that it does not know, such as one that a new version of the game no longer has. Such a card is among the
/// <see cref="Lines"/> and the <see cref="Mistakes"/> until the player takes it out.
/// </remarks>
public sealed class DeckDraft
{
    /// <summary>More than anybody goes back by hand.</summary>
    private const int MostSteps = 500;

    private readonly CardCatalog catalog;
    private readonly List<DeckEntry> before = [];
    private readonly List<DeckEntry> after = [];

    /// <summary>Begins with a deck, which itself never changes.</summary>
    /// <param name="catalog">All cards of the game.</param>
    /// <param name="deck">The deck. It can be empty, and have mistakes.</param>
    public DeckDraft(CardCatalog catalog, DeckEntry deck)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(deck);
        this.catalog = catalog;
        Deck = deck;
        Refresh();
    }

    /// <summary>Gets the deck as it is now, such as for saving it. It is another one after each change.</summary>
    public DeckEntry Deck { get; private set; }

    /// <summary>Gets each card of the deck once: by cost and title, and after them the cards that the game does not know.</summary>
    public IReadOnlyList<DeckLine> Lines { get; private set; } = [];

    /// <summary>Gets what is wrong with the deck, from <see cref="CardCatalog.CheckDeck"/>.</summary>
    public IReadOnlyList<DeckMistake> Mistakes { get; private set; } = [];

    /// <summary>Gets whether a match can begin with the deck.</summary>
    public bool IsReady => Mistakes.Count == 0;

    /// <summary>Gets how many cards are in the deck.</summary>
    public int CardCount { get; private set; }

    /// <summary>Gets whether there is a change to undo.</summary>
    public bool CanUndo => before.Count > 0;

    /// <summary>Gets whether there is a change that was undone and can come again.</summary>
    public bool CanRedo => after.Count > 0;

    /// <summary>Says how often a card is in the deck.</summary>
    /// <param name="card">The card.</param>
    public int Count(PrintedCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return Deck.Cards.GetValueOrDefault(card.Name);
    }

    /// <summary>Says why no more copy of a card can go into the deck.</summary>
    /// <param name="card">The card.</param>
    /// <returns>What would be wrong then, or null when it can be added.</returns>
    public DeckMistakeKind? FindObstacle(PrintedCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.IsToken ? DeckMistakeKind.IsToken
            : Count(card) >= catalog.Rules.Deck.MostCopies ? DeckMistakeKind.TooManyCopies
            : CardCount >= catalog.Rules.Deck.Cards ? DeckMistakeKind.TooManyCards
            : null;
    }

    /// <summary>Puts one copy of a card into the deck.</summary>
    /// <param name="card">The card.</param>
    /// <returns>False when <see cref="FindObstacle"/> gives a reason, and nothing changed.</returns>
    public bool Add(PrintedCard card)
    {
        if (FindObstacle(card) is not null)
        {
            return false;
        }

        SetCount(card.Name, Count(card) + 1);
        return true;
    }

    /// <summary>Takes one copy of a card out of the deck.</summary>
    /// <param name="name">The name of the card in the data. It can also be one that the game does not know.</param>
    /// <returns>False when the deck has no such card, and nothing changed.</returns>
    public bool Remove(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (!Deck.Cards.TryGetValue(name, out int count))
        {
            return false;
        }

        SetCount(name, count - 1);
        return true;
    }

    /// <summary>Gives the deck another name.</summary>
    /// <param name="title">The name that players see. It can have any signs, because no file is named after it.</param>
    public void Rename(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Change(Deck with { Title = title });
    }

    /// <summary>Makes another deck of it in one change, such as the one from a <see cref="DeckFiller"/>.</summary>
    /// <param name="deck">The deck. When it is the same as before, nothing changes.</param>
    public void Change(DeckEntry deck)
    {
        ArgumentNullException.ThrowIfNull(deck);

        if (IsSame(deck, Deck))
        {
            return;
        }

        before.Add(Deck);
        before.RemoveRange(0, Math.Max(0, before.Count - MostSteps));
        after.Clear();
        Deck = deck;
        Refresh();
    }

    /// <summary>Goes back by one change.</summary>
    /// <returns>False when there is none.</returns>
    public bool Undo()
    {
        return Go(before, after);
    }

    /// <summary>Makes the change again that was undone last.</summary>
    /// <returns>False when there is none.</returns>
    public bool Redo()
    {
        return Go(after, before);
    }

    /// <summary>Counts the cards of each cost, such as for a picture with one bar for each.</summary>
    /// <param name="most">The highest cost with a number of its own. Cards that cost more count there too.</param>
    /// <returns>The numbers, from cost 0 up to the highest one.</returns>
    public IReadOnlyList<int> CountCosts(int most)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(most);
        int[] counts = new int[most + 1];

        foreach (DeckLine line in Lines)
        {
            if (line.Card is PrintedCard card)
            {
                counts[Math.Min(card.Cost, most)] += line.Count;
            }
        }

        return counts;
    }

    /// <summary>Counts the cards of a kind.</summary>
    /// <param name="kind">The name of the kind in the rules.</param>
    public int CountKind(string kind)
    {
        return Lines.Where(line => line.Card?.Kind == kind).Sum(line => line.Count);
    }

    /// <summary>Finds the group of which a deck has the most cards. Of several with as many, it is the first one of the catalog.</summary>
    /// <param name="catalog">All cards of the game.</param>
    /// <param name="cards">How often each card is in the deck.</param>
    /// <returns>The group, or null when no card of the deck has one.</returns>
    public static string? FindMainGroup(CardCatalog catalog, IReadOnlyDictionary<string, int> cards)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(cards);
        return catalog.Cards
            .Where(card => card.Group is not null)
            .GroupBy(card => card.Group, card => cards.GetValueOrDefault(card.Name))
            .Select(group => (Group: group.Key, Count: group.Sum()))
            .Where(group => group.Count > 0)
            .OrderByDescending(group => group.Count)
            .FirstOrDefault().Group;
    }

    private static bool IsSame(DeckEntry one, DeckEntry other)
    {
        return one with { Cards = other.Cards } == other
            && one.Cards.Count == other.Cards.Count
            && one.Cards.All(card => other.Cards.GetValueOrDefault(card.Key) == card.Value);
    }

    private void SetCount(string name, int count)
    {
        Dictionary<string, int> cards = new(Deck.Cards);

        if (count == 0)
        {
            cards.Remove(name);
        }
        else
        {
            cards[name] = count;
        }

        Change(Deck with { Cards = cards, Group = FindMainGroup(catalog, cards) });
    }

    private bool Go(List<DeckEntry> from, List<DeckEntry> to)
    {
        if (from.Count == 0)
        {
            return false;
        }

        to.Add(Deck);
        Deck = from[^1];
        from.RemoveAt(from.Count - 1);
        Refresh();
        return true;
    }

    private void Refresh()
    {
        IEnumerable<DeckLine> lines = Deck.Cards.Select(card => new DeckLine(card.Key, catalog.Find(card.Key), card.Value));
        Lines =
        [
            .. lines.OrderBy(line => line.Card is null)
                .ThenBy(line => line.Card?.Cost)
                .ThenBy(line => line.Card?.Title ?? line.Name, StringComparer.OrdinalIgnoreCase),
        ];
        CardCount = Deck.Cards.Values.Sum();
        Mistakes = catalog.CheckDeck(Deck.ListCards());
    }
}

/// <summary>A card in a deck.</summary>
/// <param name="Name">The name of the card in the data.</param>
/// <param name="Card">The card, or null when the game does not have it, such as no longer.</param>
/// <param name="Count">How often it is in the deck.</param>
public readonly record struct DeckLine(string Name, PrintedCard? Card, int Count);
