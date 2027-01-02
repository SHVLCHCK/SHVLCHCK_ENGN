// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Decks that somebody put together before, such as those that a game brings along.</summary>
/// <remarks>It comes from a file in the game's data, such as <c>decks.json</c>. The format is <c>schemas/card-decks.schema.json</c>.</remarks>
public sealed record CardDecksFile
{
    /// <summary>Gets the decks by their names.</summary>
    [DataValue("The decks, by names of your own, such as 'first-deck'. A name has only lowercase letters, digits and hyphens.")]
    public required IReadOnlyDictionary<string, DeckEntry> Decks { get; init; }

    /// <summary>
    /// Gets what the file must look like. Use it with <see cref="PlayerFiles"/> for decks of a player, which can be unfinished. For those of the
    /// game, <see cref="Load"/> also finds decks with which nobody could play.
    /// </summary>
    public static DataFormat<CardDecksFile> Format { get; } = new(
        "card-decks", version: 1, "Decks for a card game.", CardMatchesJson.Default.CardDecksFile);

    /// <summary>Reads the file, and finds every deck with which nobody could play.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="catalog">The cards.</param>
    /// <param name="fileName">The file, such as <c>decks.json</c>.</param>
    /// <returns>The decks. Each of them passes <see cref="CardCatalog.CheckDeck"/>.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static CardDecksFile Load(GameData data, CardCatalog catalog, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(catalog);
        return data.ReadChecked(() =>
        {
            CardDecksFile file = data.Read(fileName, Format);
            CardMistakes.ThrowIfAny(fileName, data.ReadBytes(fileName), CardDecksCheck.FindMistakes(file, catalog));
            return file;
        });
    }
}

/// <summary>One deck, for data files.</summary>
public sealed record DeckEntry
{
    /// <summary>Gets the name that players see.</summary>
    [DataValue("The name that players see.")]
    public required string Title { get; init; }

    /// <summary>Gets a short text about it, or null.</summary>
    [DataValue("A short text about it, such as how to play it.")]
    public string? About { get; init; }

    /// <summary>Gets the group to which most of its cards belong, or null.</summary>
    [DataValue("The group of cards for which it stands, such as for its color. At least one card of the game has to have this group.")]
    public string? Group { get; init; }

    /// <summary>Gets how often each card is in it, by the names of the cards.</summary>
    [DataValue("How often each card is in it, by the names of the cards, such as \"gate-guard\": 3.", Minimum = 1, Maximum = 400)]
    public required IReadOnlyDictionary<string, int> Cards { get; init; }

    /// <summary>Lists its cards for <see cref="MatchStart.Deck"/> and <see cref="CardCatalog.CheckDeck"/>.</summary>
    /// <returns>The names in the order of the file. A card that is there several times has its name there as often.</returns>
    public IReadOnlyList<string> ListCards()
    {
        return [.. Cards.SelectMany(card => Enumerable.Repeat(card.Key, card.Value))];
    }
}
