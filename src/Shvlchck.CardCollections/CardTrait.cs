// 270102_code
// 270102_documentation
using System.Globalization;
using Shvlchck.CardMatches;

namespace Shvlchck.CardCollections;

/// <summary>
/// Something by which a player looks for cards, such as their kind or how rare they are. A game chooses the ones that it has, and adds its own.
/// </summary>
public sealed class CardTrait
{
    private readonly Func<PrintedCard, IReadOnlyList<string>> getValues;

    /// <summary>Creates a trait that a card can have several times, such as its keywords.</summary>
    /// <param name="name">Its name in the code and the data of the game, such as <c>keyword</c>.</param>
    /// <param name="getValues">Gives what a card has of it. The list can be empty.</param>
    /// <param name="needsAll">
    /// Whether a card needs all of the chosen values, as for keywords, or only one of them, as for its kind.
    /// </param>
    public CardTrait(string name, Func<PrintedCard, IReadOnlyList<string>> getValues, bool needsAll = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(getValues);
        Name = name;
        NeedsAll = needsAll;
        this.getValues = getValues;
    }

    /// <summary>Creates a trait that each card has at most once, such as how rare it is.</summary>
    /// <param name="name">Its name in the code and the data of the game, such as <c>rarity</c>.</param>
    /// <param name="getValue">Gives what a card has of it, or null for nothing.</param>
    public CardTrait(string name, Func<PrintedCard, string?> getValue)
        : this(name, ToList(getValue))
    {
    }

    /// <summary>Gets its name.</summary>
    public string Name { get; }

    /// <summary>Gets whether a card needs all of the chosen values, and not only one of them.</summary>
    public bool NeedsAll { get; }

    /// <summary>Looks for cards by their kind, with the names of the rules.</summary>
    /// <param name="name">The name of the trait.</param>
    /// <returns>The trait.</returns>
    public static CardTrait ForKind(string name = "kind")
    {
        return new CardTrait(name, card => card.Kind);
    }

    /// <summary>Looks for cards by their group.</summary>
    /// <param name="withoutGroup">What counts as the group of cards without one, or null when nobody looks for those.</param>
    /// <param name="name">The name of the trait.</param>
    /// <returns>The trait.</returns>
    public static CardTrait ForGroup(string? withoutGroup = null, string name = "group")
    {
        return new CardTrait(name, card => card.Group ?? withoutGroup);
    }

    /// <summary>Looks for cards by what they cost. The values are numbers, such as <c>3</c>.</summary>
    /// <param name="most">The highest number. Cards that cost more count as this one.</param>
    /// <param name="name">The name of the trait.</param>
    /// <returns>The trait.</returns>
    public static CardTrait ForCost(int most, string name = "cost")
    {
        ArgumentOutOfRangeException.ThrowIfNegative(most);
        return new CardTrait(name, card => Math.Min(card.Cost, most).ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Looks for cards by their keywords, with the names of the rules. A card needs all that are chosen.</summary>
    /// <param name="rules">The rules, which have the names.</param>
    /// <param name="name">The name of the trait.</param>
    /// <returns>The trait.</returns>
    public static CardTrait ForKeywords(CardRulesFile rules, string name = "keyword")
    {
        ArgumentNullException.ThrowIfNull(rules);
        KeyValuePair<string, CardKeyword>[] keywords = [.. rules.Keywords ?? new Dictionary<string, CardKeyword>()];
        return new CardTrait(
            name, card => [.. keywords.Where(keyword => card.Keywords.Contains(keyword.Value)).Select(keyword => keyword.Key)], needsAll: true);
    }

    /// <summary>Gives what a card has of this trait.</summary>
    /// <param name="card">The card.</param>
    /// <returns>The values. The list can be empty.</returns>
    public IReadOnlyList<string> GetValues(PrintedCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return getValues(card);
    }

    private static Func<PrintedCard, IReadOnlyList<string>> ToList(Func<PrintedCard, string?> getValue)
    {
        ArgumentNullException.ThrowIfNull(getValue);
        return card => getValue(card) is string value ? [value] : [];
    }
}
