// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardCollections;

/// <summary>An order in which a player sees cards, such as the cheap ones first. Cards that are equal in it are in the order of their titles.</summary>
public sealed class CardOrder : IComparer<PrintedCard>
{
    private readonly Comparison<PrintedCard>[] comparisons;

    /// <summary>Puts an order together.</summary>
    /// <param name="name">Its name in the code and the data of the game, such as <c>cost</c>.</param>
    /// <param name="comparisons">
    /// What counts, the most important first. Use <see cref="By"/> and <see cref="ByCost"/>, or write your own. Without any, the titles alone count.
    /// </param>
    public CardOrder(string name, params Comparison<PrintedCard>[] comparisons)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(comparisons);
        Name = name;
        this.comparisons = [.. comparisons];
    }

    /// <summary>Gets the order by cost, the cheap ones first.</summary>
    public static Comparison<PrintedCard> ByCost { get; } = static (one, other) => one.Cost.CompareTo(other.Cost);

    /// <summary>Gets its name.</summary>
    public string Name { get; }

    /// <summary>Gives the order by a number that only the game knows, such as how rare a card is. The lowest number comes first.</summary>
    /// <param name="getNumber">Gives the number of a card.</param>
    /// <returns>What compares two cards.</returns>
    public static Comparison<PrintedCard> By(Func<PrintedCard, int> getNumber)
    {
        ArgumentNullException.ThrowIfNull(getNumber);
        return (one, other) => getNumber(one).CompareTo(getNumber(other));
    }

    /// <summary>Says which of two cards comes first.</summary>
    /// <param name="x">A card.</param>
    /// <param name="y">Another card.</param>
    /// <returns>Below 0 when the first one comes first, and above 0 when the other one does.</returns>
    public int Compare(PrintedCard? x, PrintedCard? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);

        foreach (Comparison<PrintedCard> comparison in comparisons)
        {
            if (comparison(x, y) is int result and not 0)
            {
                return result;
            }
        }

        int byTitle = StringComparer.OrdinalIgnoreCase.Compare(x.Title, y.Title);
        return byTitle != 0 ? byTitle : StringComparer.Ordinal.Compare(x.Name, y.Name);
    }
}
