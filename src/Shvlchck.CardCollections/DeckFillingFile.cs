// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.CardCollections;

/// <summary>What makes a good deck in a game, for a <see cref="DeckFiller"/>.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>deck-filling.json</c>. The format is <c>schemas/deck-filling.schema.json</c>. Each card gets
/// points for what it adds to the deck, and the one with the most is taken, again and again. Everything that is left out counts nothing.
/// </remarks>
public sealed record DeckFillingFile
{
    /// <summary>Gets how the costs of a good deck are spread, beginning with cost 0, or null when the cost does not matter.</summary>
    [DataValue(
        "How many cards of each cost a good deck has, beginning with cost 0. The last number is for all cards that cost that much or more. Only how "
            + "the numbers compare to each other counts, so they need not add up to a deck.",
        Minimum = 0,
        Maximum = 1000)]
    public IReadOnlyList<double>? Costs { get; init; }

    /// <summary>Gets how the kinds of a good deck are spread, or null when they do not matter.</summary>
    [DataValue(
        "How many cards of each kind a good deck has, with the names of the rules. Only how the numbers compare to each other counts. A kind that is "
            + "left out is not wanted.",
        Minimum = 0,
        Maximum = 1000)]
    public IReadOnlyDictionary<string, double>? Kinds { get; init; }

    /// <summary>Gets the points for a cost of which the deck has too few cards.</summary>
    [DataValue("The points for a card with a cost of which the deck has too few. With one too many, as much is taken away.", Minimum = 0, Maximum = 1000)]
    public double? ForCost { get; init; }

    /// <summary>Gets the points for a kind of which the deck has too few cards.</summary>
    [DataValue("The points for a card of a kind of which the deck has too few. With one too many, as much is taken away.", Minimum = 0, Maximum = 1000)]
    public double? ForKind { get; init; }

    /// <summary>Gets the points for a card that is good for its cost.</summary>
    [DataValue(
        "The points for a card that is good for what it costs, measured with 'worth' of the card rules. The best card of each cost gets all of them, "
            + "and the worst one none.",
        Minimum = 0,
        Maximum = 1000)]
    public double? ForWorth { get; init; }

    /// <summary>Gets the points for a card that has much in common with the deck.</summary>
    [DataValue(
        "The points for a card that has much in common with those in the deck, such as a keyword. It gets all of them when every other card has the same.",
        Minimum = 0,
        Maximum = 1000)]
    public double? ForCommon { get; init; }

    /// <summary>Gets the points that each copy takes away that the deck already has of a card.</summary>
    [DataValue("The points that each copy takes away that the deck already has of a card. A higher number gives decks with more different cards.", Minimum = 0, Maximum = 1000)]
    public double? ForCopy { get; init; }

    /// <summary>Gets the points that a card without a group loses in a deck with one.</summary>
    [DataValue("The points that are taken away from a card without a group, when the deck has one. Cards of other groups are never taken while there are others.", Minimum = -1000, Maximum = 1000)]
    public double? ForNoGroup { get; init; }

    /// <summary>Gets the points for the labels of cards, or null.</summary>
    [DataValue("The points for cards by a label that only the game knows, such as how rare they are.", Minimum = -1000, Maximum = 1000)]
    public IReadOnlyDictionary<string, double>? Labels { get; init; }

    /// <summary>Gets the most points that chance adds.</summary>
    [DataValue("The most points that chance adds, so that the same deck is not always filled in the same way.", Minimum = 0, Maximum = 1000)]
    public double? Chance { get; init; }

    internal static DataFormat<DeckFillingFile> Format { get; } = new(
        "deck-filling", version: 1, "What makes a good deck, for filling one.", CardCollectionsJson.Default.DeckFillingFile);

    /// <summary>Reads the file, and finds what does not fit to the rules.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="catalog">The cards.</param>
    /// <param name="fileName">The file, such as <c>deck-filling.json</c>.</param>
    /// <returns>What makes a good deck.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to correct them.
    /// </exception>
    public static DeckFillingFile Load(GameData data, CardCatalog catalog, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(catalog);
        return data.ReadChecked(() =>
        {
            DeckFillingFile file = data.Read(fileName, Format);
            ThrowIfWrong(file, catalog.Rules, fileName, data.ReadBytes(fileName));
            return file;
        });
    }

    private static void ThrowIfWrong(DeckFillingFile file, CardRulesFile rules, string fileName, byte[] contents)
    {
        List<string> mistakes = [];

        foreach (string kind in (file.Kinds ?? new Dictionary<string, double>()).Keys.Where(kind => !rules.Kinds.ContainsKey(kind)))
        {
            string kinds = string.Join(", ", rules.Kinds.Keys.Select(name => $"'{name}'"));
            mistakes.Add($"{fileName}, {JsonPlaceFinder.FindName(contents, "kinds", kind)}: There is no kind '{kind}' in the rules. The kinds are {kinds}.");
        }

        AddIfEmpty("costs", file.Costs);
        AddIfEmpty("kinds", file.Kinds?.Values);

        if (mistakes.Count > 0)
        {
            throw new ShvlchckException(CardCollectionErrorCodes.WrongFilling, string.Join(Environment.NewLine, mistakes));
        }

        void AddIfEmpty(string name, IEnumerable<double>? numbers)
        {
            if (numbers?.Any(number => number > 0) == false)
            {
                mistakes.Add(
                    $"{fileName}, {JsonPlaceFinder.FindValue(contents, name)}: No number in '{name}' is above 0, so no card would be wanted. Raise at least "
                        + "one, or remove all of it.");
            }
        }
    }
}
