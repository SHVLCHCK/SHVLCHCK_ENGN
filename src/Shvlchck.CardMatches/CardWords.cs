// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Says what each card of a game can do, with the words of the game. The texts come from the abilities, so they are always true.</summary>
public sealed class CardWords
{
    private readonly CardWordsFile words;
    private readonly CardCatalog catalog;
    private readonly Dictionary<PrintedCard, CardText> texts;

    private CardWords(CardWordsFile words, CardCatalog catalog, Dictionary<PrintedCard, CardText> texts)
    {
        this.words = words;
        this.catalog = catalog;
        this.texts = texts;
    }

    /// <summary>What one card says.</summary>
    private sealed record CardText(string Whole, IReadOnlyList<string> Abilities);

    /// <summary>Reads the words, and writes the text of every card with them.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="catalog">The cards.</param>
    /// <param name="fileName">The file with the words, such as <c>card-words.json</c>.</param>
    /// <returns>The texts of all cards.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake, or when it has no words for something that a card does. The message lists the mistakes
    /// with their lines and columns, and says how to correct them.
    /// </exception>
    public static CardWords Load(GameData data, CardCatalog catalog, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(catalog);
        return data.ReadChecked(() =>
        {
            CardWordsFile words = data.Read(fileName, CardWordsFile.Format);
            CardMistakes.ThrowIfAny(fileName, data.ReadBytes(fileName), new CardWordsCheck(words, catalog).FindMistakes());

            CardTextWriter writer = new(words, catalog);
            Dictionary<PrintedCard, CardText> texts = catalog.Cards.ToDictionary(card => card, card => Write(writer, card));
            CardMistakes.ThrowIfAny(fileName, data.ReadBytes(fileName), [.. writer.Missing]);
            return new CardWords(words, catalog, texts);
        });
    }

    /// <summary>Gives the whole text of a card: its keywords, the shards that it locks, and each ability, in lines of their own.</summary>
    /// <param name="card">A card of the catalog.</param>
    /// <returns>The text, with <c>\n</c> between the lines. It is empty for a card that only fights.</returns>
    public string Describe(PrintedCard card)
    {
        return Find(card).Whole;
    }

    /// <summary>Gives the text of each ability of a card, such as for a button that uses one.</summary>
    /// <param name="card">A card of the catalog.</param>
    /// <returns>The texts, in the order of <see cref="PrintedCard.Abilities"/>.</returns>
    public IReadOnlyList<string> DescribeAbilities(PrintedCard card)
    {
        return Find(card).Abilities;
    }

    /// <summary>Says what a keyword means, such as for a note beside a card.</summary>
    /// <param name="keyword">The keyword.</param>
    /// <returns>The explanation, or null when the game does not have this keyword or explains none.</returns>
    public string? Explain(CardKeyword keyword)
    {
        return catalog.Rules.FindName(keyword) is string name ? words.Keywords?.GetValueOrDefault(name) : null;
    }

    private CardText Find(PrintedCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return texts.GetValueOrDefault(card) ?? throw new ArgumentException($"The card '{card.Name}' is from another catalog.", nameof(card));
    }

    private static CardText Write(CardTextWriter writer, PrintedCard card)
    {
        string[] abilities = [.. card.Abilities.Select(ability => writer.WriteAbility(card, ability))];
        IEnumerable<string?> lines = [writer.WriteKeywords(card), writer.WriteLockedShards(card), .. abilities];
        return new CardText(string.Join('\n', lines.OfType<string>()), abilities);
    }
}
