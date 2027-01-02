// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Cards;

/// <summary>
/// All cards of a game, wherever they are now. Everything else names a card by its number in this deck, from 0. Two cards of the same kind
/// have different numbers, because they are two things.
/// </summary>
/// <remarks>It never changes. Where the cards are is in a <see cref="CardTable"/>.</remarks>
public sealed class CardDeck
{
    /// <summary>More cards than any game needs, so that a wrong number in a file is found before it fills the memory.</summary>
    private const int MostCards = 1000;

    private readonly CardKind[] cards;

    /// <summary>Makes a deck in code. Most games load it from a file with <see cref="Load"/>.</summary>
    /// <param name="cards">What is printed on each card. The same kind can be there several times.</param>
    /// <exception cref="ArgumentException">Thrown when there are no cards, or more than 1000.</exception>
    public CardDeck(IEnumerable<CardKind> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);
        this.cards = [.. cards.Take(MostCards + 1)];

        if (FindWrongCount(this.cards.Length) is string mistake)
        {
            throw new ArgumentException(mistake, nameof(cards));
        }
    }

    /// <summary>Gets how many cards there are.</summary>
    public int Count => cards.Length;

    /// <summary>Gets what is printed on a card.</summary>
    /// <param name="card">The number of the card, from 0.</param>
    public CardKind this[int card] => cards[card];

    /// <summary>Reads a deck from a file, and finds what does not fit together.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>cards.json</c>.</param>
    /// <returns>The deck, with its cards in the order of the file.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static CardDeck Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            CardsFile file = data.Read(fileName, CardsFile.Format);
            (string Path, string Message)[] mistakes = [.. file.FindMistakes()];

            if (mistakes.Length > 0)
            {
                byte[] bytes = data.ReadBytes(fileName);
                throw new ShvlchckException(
                    CardErrorCodes.WrongDeck,
                    string.Join(
                        Environment.NewLine,
                        mistakes.Select(mistake => $"{fileName}, {JsonPlaceFinder.FindValue(bytes, mistake.Path)}: {mistake.Message}")));
            }

            CardKind[] cards = [.. file.ListCards().Take(MostCards + 1)];
            return FindWrongCount(cards.Length) is string wrong
                ? throw new ShvlchckException(CardErrorCodes.WrongDeck, $"{fileName}: {wrong}")
                : new CardDeck(cards);
        });
    }

    private static string? FindWrongCount(int count)
    {
        return count == 0 ? "The deck has no cards. Give it at least one in 'series' or 'singles'."
            : count > MostCards ? $"The deck has more than {MostCards} cards. Lower 'copies', or use fewer numbers."
            : null;
    }
}
