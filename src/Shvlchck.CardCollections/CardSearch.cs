// 270102_code
// 270102_documentation
using System.Globalization;
using System.Text;
using Shvlchck.CardMatches;

namespace Shvlchck.CardCollections;

/// <summary>Finds the cards that a player wants to see: by traits, by words, and in an order. It knows nothing about pictures.</summary>
/// <remarks>
/// Traits go together: a card has to fit in every trait of which something is chosen. Two values of one trait, such as two kinds, give the cards of
/// both, unless the trait <see cref="CardTrait.NeedsAll"/>.
/// </remarks>
public sealed class CardSearch
{
    private readonly Entry[] entries;
    private readonly CardTrait[] traits;
    private readonly HashSet<string>[] chosen;
    private readonly List<PrintedCard> found = [];
    private string[] words = [];

    /// <summary>Begins with all cards.</summary>
    /// <param name="cards">The cards to look through, such as those of a catalog that are no tokens.</param>
    /// <param name="traits">By what the player can look for them.</param>
    /// <param name="order">The order in which they are at first.</param>
    /// <param name="getText">
    /// Gives in what the words of the player are looked for, beside the title of a card, such as its rules. Without it, only the title counts.
    /// </param>
    public CardSearch(IEnumerable<PrintedCard> cards, IReadOnlyList<CardTrait> traits, CardOrder order, Func<PrintedCard, string>? getText = null)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(traits);
        ArgumentNullException.ThrowIfNull(order);
        this.traits = [.. traits];

        if (this.traits.DistinctBy(trait => trait.Name).Count() != this.traits.Length)
        {
            throw new ArgumentException("Two traits have the same name. Give each of them its own.", nameof(traits));
        }

        chosen = [.. traits.Select(_ => new HashSet<string>(StringComparer.Ordinal))];
        entries = [.. cards.Select(card => new Entry(card, this.traits, getText))];
        Order = order;
        Refresh();
    }

    /// <summary>A card with what is looked for, so that a search only compares.</summary>
    private sealed class Entry(PrintedCard card, CardTrait[] traits, Func<PrintedCard, string>? getText)
    {
        public PrintedCard Card { get; } = card;

        public IReadOnlyList<string>[] Values { get; } = [.. traits.Select(trait => trait.GetValues(card))];

        public string Title { get; } = Simplify(card.Title);

        public string Text { get; } = Simplify(getText is null ? "" : getText(card));
    }

    /// <summary>Gets the cards that fit, in the chosen order. Those with the words in their titles come before those that only have them in their texts.</summary>
    public IReadOnlyList<PrintedCard> Found => found;

    /// <summary>Gets how many cards there are at all.</summary>
    public int CardCount => entries.Length;

    /// <summary>Gets the words for which the player looks, as they were written. A card needs all of them.</summary>
    public string Words { get; private set; } = "";

    /// <summary>Gets the order of the cards that were found.</summary>
    public CardOrder Order { get; private set; }

    /// <summary>Gets whether anything is chosen that could hide a card. The order hides none.</summary>
    public bool IsNarrowed => words.Length > 0 || Array.Exists(chosen, values => values.Count > 0);

    /// <summary>Says whether a value of a trait is chosen.</summary>
    /// <param name="trait">The name of the trait.</param>
    /// <param name="value">The value, such as <c>creature</c>.</param>
    public bool IsChosen(string trait, string value)
    {
        return chosen[FindTrait(trait)].Contains(value);
    }

    /// <summary>Gives all values that are chosen of a trait.</summary>
    /// <param name="trait">The name of the trait.</param>
    public IReadOnlyCollection<string> GetChosen(string trait)
    {
        return chosen[FindTrait(trait)];
    }

    /// <summary>Chooses a value of a trait, or takes it back when it was chosen.</summary>
    /// <param name="trait">The name of the trait.</param>
    /// <param name="value">The value, such as <c>creature</c>.</param>
    public void Toggle(string trait, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        HashSet<string> values = chosen[FindTrait(trait)];

        if (!values.Remove(value))
        {
            values.Add(value);
        }

        Refresh();
    }

    /// <summary>Looks for words in the titles and the texts. Large and small letters and accents do not matter.</summary>
    /// <param name="text">The words, or an empty text for none.</param>
    public void LookFor(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Words = text;
        words = Simplify(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Refresh();
    }

    /// <summary>Puts the cards into another order.</summary>
    /// <param name="order">The order.</param>
    public void SortBy(CardOrder order)
    {
        ArgumentNullException.ThrowIfNull(order);
        Order = order;
        Refresh();
    }

    /// <summary>Takes back everything that is chosen, also the words. The order stays.</summary>
    public void Clear()
    {
        foreach (HashSet<string> values in chosen)
        {
            values.Clear();
        }

        LookFor("");
    }

    /// <summary>
    /// Counts the cards that have a value and fit to everything that is chosen of the other traits and to the words. So a game can show which
    /// button would find nothing.
    /// </summary>
    /// <param name="trait">The name of the trait.</param>
    /// <param name="value">The value, such as <c>creature</c>.</param>
    public int Count(string trait, string value)
    {
        int number = FindTrait(trait);

        // Of a trait that needs all values, the chosen ones count too.
        int except = traits[number].NeedsAll ? -1 : number;
        return entries.Count(entry => entry.Values[number].Contains(value) && HasWords(entry) && Fits(entry, except));
    }

    /// <summary>Makes small letters without accents, so that "apres" finds "Après". A sign inside of a word, as in "Widow's", does not matter either.</summary>
    private static string Simplify(string text)
    {
        StringBuilder simple = new(text.Length);

        foreach (char character in text.Normalize(NormalizationForm.FormD))
        {
            if (char.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark || character is '\'' or '\u2019')
            {
                continue;
            }

            simple.Append(char.IsWhiteSpace(character) ? ' ' : char.ToLowerInvariant(character));
        }

        return simple.ToString();
    }

    private int FindTrait(string name)
    {
        int index = Array.FindIndex(traits, trait => trait.Name == name);
        return index >= 0 ? index : throw new ArgumentException(
            $"There is no trait '{name}'. The traits are {string.Join(", ", traits.Select(trait => $"'{trait.Name}'"))}.", nameof(name));
    }

    private void Refresh()
    {
        found.Clear();
        IEnumerable<Entry> fitting = entries.Where(entry => HasWords(entry) && Fits(entry, except: -1));
        found.AddRange(fitting.OrderBy(entry => HasWordsInTitle(entry) ? 0 : 1).ThenBy(entry => entry.Card, Order).Select(entry => entry.Card));
    }

    private bool HasWords(Entry entry)
    {
        return Array.TrueForAll(
            words, word => entry.Title.Contains(word, StringComparison.Ordinal) || entry.Text.Contains(word, StringComparison.Ordinal));
    }

    private bool HasWordsInTitle(Entry entry)
    {
        return Array.TrueForAll(words, word => entry.Title.Contains(word, StringComparison.Ordinal));
    }

    /// <summary>Says whether a card fits to what is chosen, without the trait at the place <paramref name="except"/>. With -1, all of them count.</summary>
    private bool Fits(Entry entry, int except)
    {
        for (int number = 0; number < traits.Length; number++)
        {
            HashSet<string> wanted = chosen[number];

            if (number == except || wanted.Count == 0)
            {
                continue;
            }

            IReadOnlyList<string> values = entry.Values[number];

            if (traits[number].NeedsAll ? !wanted.All(values.Contains) : !values.Any(wanted.Contains))
            {
                return false;
            }
        }

        return true;
    }
}
