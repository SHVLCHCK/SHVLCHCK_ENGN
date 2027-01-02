// 270101_code
// 270101_documentation
namespace Shvlchck.Cards;

/// <summary>
/// What one side sees of a <see cref="CardTable"/>. A card that is hidden from it is <see langword="null"/>, so nothing that only has the
/// view can give a secret away: no picture, no text and no computer player.
/// </summary>
/// <remarks>Call <see cref="Look"/> after the cards have moved, such as once in each step. It makes no garbage.</remarks>
public sealed class CardView
{
    private readonly int?[][] cardsIn;
    private readonly CardSight[][] sightsIn;
    private readonly int[] counts;
    private readonly MoveLog moves;

    /// <summary>Makes a view, and looks at the table at once.</summary>
    /// <param name="table">The table.</param>
    /// <param name="side">The number of the side that looks, or null for somebody who only watches.</param>
    public CardView(CardTable table, int? side)
    {
        ArgumentNullException.ThrowIfNull(table);
        Deck = table.Deck;
        Places = table.Places;
        Side = side;
        cardsIn = [.. Places.Select(_ => new int?[Deck.Count])];
        sightsIn = [.. Places.Select(_ => new CardSight[Deck.Count])];
        counts = new int[Places.Count];
        moves = table.Moves.CreateEmptyCopy();
        Look(table);
    }

    /// <summary>Gets all cards of the game and what is printed on them. Which cards there are is no secret, only where they are.</summary>
    public CardDeck Deck { get; }

    /// <summary>Gets the places.</summary>
    public IReadOnlyList<CardPlace> Places { get; }

    /// <summary>Gets the side that looks, or null for somebody who only watches.</summary>
    public int? Side { get; }

    /// <summary>Gets how many moves there were on the table until now. Each one has a number, from 0. A table that is filled anew begins at 0 again.</summary>
    public int MoveCount => moves.Count;

    /// <summary>Another number says that the moves have nothing to do with those before, whatever their count is.</summary>
    internal long History => moves.History;

    /// <summary>Gets the number of the oldest move that <see cref="GetMove"/> still knows. Only the last ones are kept.</summary>
    public int OldestMove => moves.Oldest;

    /// <summary>Looks at the table as it is now.</summary>
    /// <param name="table">The table that the view was made with, or a copy of it.</param>
    /// <exception cref="ArgumentException">Thrown when the table has another deck or other places.</exception>
    public void Look(CardTable table)
    {
        ArgumentNullException.ThrowIfNull(table);

        if (table.Deck != Deck || !CardTable.AreSame(table.Places, Places))
        {
            throw new ArgumentException("The table has another deck or other places. Make a view of its own for it.", nameof(table));
        }

        for (int place = 0; place < counts.Length; place++)
        {
            ReadOnlySpan<int> cards = table.GetCards(place);
            counts[place] = cards.Length;

            for (int index = 0; index < cards.Length; index++)
            {
                cardsIn[place][index] = table.CanSee(cards[index], Side) ? cards[index] : null;
                sightsIn[place][index] = table.GetSight(cards[index]);
            }
        }

        moves.CatchUp(table.Moves);
    }

    /// <summary>Gets the cards in a place. The last one lies on top.</summary>
    /// <param name="place">The number of the place.</param>
    /// <returns>The number of each card, or null for one that is hidden. Do not keep them, because they change with the next look.</returns>
    public ReadOnlySpan<int?> GetCards(int place)
    {
        return cardsIn[place].AsSpan(0, counts[place]);
    }

    /// <summary>Counts the cards in a place, also the hidden ones.</summary>
    /// <param name="place">The number of the place.</param>
    public int Count(int place)
    {
        return counts[place];
    }

    /// <summary>Gets the card that lies on top, or null when it is hidden or the place is empty.</summary>
    /// <param name="place">The number of the place.</param>
    public int? GetTop(int place)
    {
        return counts[place] == 0 ? null : cardsIn[place][counts[place] - 1];
    }

    /// <summary>Gets who sees a card. That is no secret: everybody knows which cards somebody holds in their hand.</summary>
    /// <param name="place">The number of the place.</param>
    /// <param name="index">Where the card is in it, from 0.</param>
    public CardSight GetSight(int place, int index)
    {
        return sightsIn[place].AsSpan(0, counts[place])[index];
    }

    /// <summary>Gets one of the last moves, as this side saw it.</summary>
    /// <param name="number">The number of the move, from <see cref="OldestMove"/> to one below <see cref="MoveCount"/>.</param>
    /// <returns>From where to where a card went. It does not say which card.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there was no such move, or it is forgotten.</exception>
    public CardMove GetMove(int number)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, OldestMove);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(number, MoveCount);
        WrittenMove move = moves[number];
        return new CardMove(
            move.From,
            IsPlaceSecret(move.From, move.SightBefore) ? null : move.FromIndex,
            move.To,
            IsPlaceSecret(move.To, move.SightAfter) ? null : move.ToIndex);
    }

    /// <summary>Everybody sees which card of a row somebody takes, but not which one of those in their hand.</summary>
    private bool IsPlaceSecret(int place, CardSight sight)
    {
        return sight == CardSight.Owner && Places[place].Owner != Side;
    }
}
