// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.Cards;

/// <summary>
/// All cards of a game and where they are. Every card is always in exactly one place, so none can get lost or be there twice.
/// </summary>
/// <remarks>
/// It is the truth about the game, and knows what is hidden too. Give a picture or a computer player only a <see cref="CardView"/>, in
/// which hidden cards have no name. It knows no rules: which move is allowed, and what a card does, is a matter of the game.<br/>
/// A place is named by its number in the list that the table was made with. The cards in it have an order: the first lies at the bottom or
/// on the left, and the last on top or on the right.<br/>
/// Apart from <see cref="CardTable(CardDeck, IReadOnlyList{CardPlace})"/>, it makes no garbage.
/// </remarks>
public sealed class CardTable
{
    /// <summary>The picture looks at the table in each step, so this is enough for several whole decks that move at once.</summary>
    private const int MovesKeptForEachCard = 4;

    private readonly int[][] cardsIn;
    private readonly int[] counts;
    private readonly int[] placeOf;
    private readonly CardSight[] sightOf;
    private readonly int[] unknown;

    /// <summary>Puts all cards into the first place, in the order of the deck. They are not shuffled yet.</summary>
    /// <param name="deck">The cards.</param>
    /// <param name="places">The places. The first one is where the cards begin.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when there is no place, or when a place belongs to nobody although only its owner may see the cards.
    /// </exception>
    public CardTable(CardDeck deck, IReadOnlyList<CardPlace> places)
    {
        ArgumentNullException.ThrowIfNull(deck);
        ArgumentNullException.ThrowIfNull(places);

        if (places.Count == 0)
        {
            throw new ArgumentException("A table needs at least one place, where the cards begin.", nameof(places));
        }

        if (places.FirstOrDefault(place => place.Sight == CardSight.Owner && place.Owner is null) is CardPlace wrong)
        {
            throw new ArgumentException($"The place '{wrong.Name}' needs an owner, because only its owner may see the cards.", nameof(places));
        }

        Deck = deck;
        Places = [.. places];
        cardsIn = [.. places.Select(_ => new int[deck.Count])];
        counts = new int[places.Count];
        placeOf = new int[deck.Count];
        sightOf = new CardSight[deck.Count];
        unknown = new int[deck.Count];
        Moves = new MoveLog(Math.Max(1, deck.Count) * MovesKeptForEachCard);

        for (int card = 0; card < deck.Count; card++)
        {
            Insert(card, place: 0, card, places[0].Sight);
        }
    }

    /// <summary>Gets the cards and what is printed on them.</summary>
    public CardDeck Deck { get; }

    /// <summary>Gets the places.</summary>
    public IReadOnlyList<CardPlace> Places { get; }

    /// <summary>The last moves, for the views.</summary>
    internal MoveLog Moves { get; }

    /// <summary>Gets the cards in a place, also the hidden ones. The last one lies on top.</summary>
    /// <param name="place">The number of the place.</param>
    /// <returns>The numbers of the cards. Do not keep them, because they change with the next move.</returns>
    public ReadOnlySpan<int> GetCards(int place)
    {
        return cardsIn[place].AsSpan(0, counts[place]);
    }

    /// <summary>Counts the cards in a place.</summary>
    /// <param name="place">The number of the place.</param>
    public int Count(int place)
    {
        return counts[place];
    }

    /// <summary>Gets the card that lies on top, or null when the place is empty.</summary>
    /// <param name="place">The number of the place.</param>
    public int? GetTop(int place)
    {
        return counts[place] == 0 ? null : cardsIn[place][counts[place] - 1];
    }

    /// <summary>Finds the place where a card is.</summary>
    /// <param name="card">The number of the card.</param>
    /// <returns>The number of the place.</returns>
    public int FindPlace(int card)
    {
        return placeOf[card];
    }

    /// <summary>Gets who can see a card.</summary>
    /// <param name="card">The number of the card.</param>
    public CardSight GetSight(int card)
    {
        return sightOf[card];
    }

    /// <summary>Changes who can see a card, such as to turn it over where it lies. It counts until the card moves.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="sight">Who sees it from now on.</param>
    /// <exception cref="ArgumentException">Thrown when only an owner may see it, and the place has none.</exception>
    public void SetSight(int card, CardSight sight)
    {
        ThrowIfNobodyOwns(placeOf[card], sight);
        sightOf[card] = sight;
    }

    /// <summary>Moves a card, from wherever it is.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="to">The number of the place to which it goes. It may be the one where it is.</param>
    /// <param name="index">Where it goes there, from 0, or null for on top.</param>
    /// <param name="sight">Who sees it there, or null for what is usual in that place.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the place has fewer cards than the index says.</exception>
    /// <exception cref="ArgumentException">Thrown when only an owner may see it, and the place has none.</exception>
    public void Move(int card, int to, int? index = null, CardSight? sight = null)
    {
        int from = placeOf[card];
        CardSight sightAfter = sight ?? Places[to].Sight;
        ThrowIfNobodyOwns(to, sightAfter);
        int most = counts[to] - (from == to ? 1 : 0);
        int toIndex = index ?? most;
        ArgumentOutOfRangeException.ThrowIfNegative(toIndex, nameof(index));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(toIndex, most, nameof(index));

        int fromIndex = GetCards(from).IndexOf(card);
        CardSight sightBefore = sightOf[card];
        int[] left = cardsIn[from];
        Array.Copy(left, fromIndex + 1, left, fromIndex, counts[from] - fromIndex - 1);
        counts[from]--;
        Insert(card, to, toIndex, sightAfter);
        Moves.Add(new WrittenMove(from, fromIndex, sightBefore, to, toIndex, sightAfter));
    }

    /// <summary>Moves the card that lies on top of a place, such as to draw it from the deck.</summary>
    /// <param name="from">The number of the place that it leaves.</param>
    /// <param name="to">The number of the place to which it goes.</param>
    /// <param name="sight">Who sees it there, or null for what is usual in that place.</param>
    /// <returns>The number of the card, or null when there was none.</returns>
    public int? Draw(int from, int to, CardSight? sight = null)
    {
        if (GetTop(from) is int card)
        {
            Move(card, to, index: null, sight);
            return card;
        }

        return null;
    }

    /// <summary>Brings all cards back into one place, in the order of the deck. Shuffle them next.</summary>
    /// <param name="to">The number of the place.</param>
    public void Gather(int to)
    {
        for (int card = 0; card < Deck.Count; card++)
        {
            // A card that is there already has its place later, so this also puts it into the right order.
            if (placeOf[card] != to)
            {
                Move(card, to);
            }
        }

        for (int card = 0; card < Deck.Count; card++)
        {
            cardsIn[to][card] = card;
            sightOf[card] = Places[to].Sight;
        }
    }

    /// <summary>Puts the cards of a place into a random order.</summary>
    /// <param name="place">The number of the place.</param>
    /// <param name="random">The random numbers. The same seed gives the same order.</param>
    public void Shuffle(int place, RandomNumbers random)
    {
        ArgumentNullException.ThrowIfNull(random);
        Shuffle(cardsIn[place].AsSpan(0, counts[place]), random);
    }

    /// <summary>
    /// Lets two cards change places with each other. Who can see them stays as it was at each of the two spots. So a game can shuffle with
    /// chance of its own, or guess what is hidden in its own way.
    /// </summary>
    /// <remarks>Like shuffling, this is no move, so no picture shows a card that goes from one spot to the other.</remarks>
    /// <param name="card">The number of one card.</param>
    /// <param name="other">The number of the other one. When it is the same, nothing happens.</param>
    public void Exchange(int card, int other)
    {
        int cardPlace = placeOf[card];
        int otherPlace = placeOf[other];
        int cardIndex = GetCards(cardPlace).IndexOf(card);
        int otherIndex = GetCards(otherPlace).IndexOf(other);
        cardsIn[cardPlace][cardIndex] = other;
        cardsIn[otherPlace][otherIndex] = card;
        (placeOf[card], placeOf[other]) = (otherPlace, cardPlace);
        (sightOf[card], sightOf[other]) = (sightOf[other], sightOf[card]);
    }

    /// <summary>Says whether a side can see what is printed on a card.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="side">The number of the side, or null for somebody who only watches.</param>
    public bool CanSee(int card, int? side)
    {
        return sightOf[card] switch
        {
            CardSight.Everybody => true,
            CardSight.Owner => side is not null && Places[placeOf[card]].Owner == side,
            _ => false,
        };
    }

    /// <summary>Makes this table the same as another one, such as to try a move. It does not copy the moves that were made there.</summary>
    /// <param name="other">A table with the same deck and the same places.</param>
    /// <exception cref="ArgumentException">Thrown when the other table has another deck or other places.</exception>
    public void CopyFrom(CardTable other)
    {
        TakeCardsFrom(other);
        Moves.Clear();
    }

    /// <summary>
    /// Makes this table the same as another one, with the moves that were made there. So a picture that looks at this table sees the cards move,
    /// only later than they did. Always follow the same table.
    /// </summary>
    /// <param name="other">A table with the same deck and the same places.</param>
    /// <exception cref="ArgumentException">Thrown when the other table has another deck or other places.</exception>
    public void Follow(CardTable other)
    {
        TakeCardsFrom(other);
        Moves.CatchUp(other.Moves);
    }

    /// <summary>
    /// Makes this table one that could be true for a side: what it sees is as it sees it, and all other cards are dealt at random to the
    /// hidden places. A computer player that plans with several of these guesses never cheats.
    /// </summary>
    /// <param name="view">What the side sees.</param>
    /// <param name="random">The random numbers. Each guess is another one.</param>
    /// <exception cref="ArgumentException">Thrown when the view shows another deck or other places.</exception>
    public void FillWithGuess(CardView view, RandomNumbers random)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(random);
        ThrowIfOther(view.Deck, view.Places, nameof(view));
        Span<int> hidden = unknown.AsSpan(0, FindUnknown(view));
        Shuffle(hidden, random);
        int next = 0;

        for (int place = 0; place < counts.Length; place++)
        {
            ReadOnlySpan<int?> seen = view.GetCards(place);
            counts[place] = 0;

            for (int index = 0; index < seen.Length; index++)
            {
                Insert(seen[index] ?? hidden[next++], place, index, view.GetSight(place, index));
            }
        }

        Moves.Clear();
    }

    /// <summary>Another owner or sight would show a side what it must not see.</summary>
    internal static bool AreSame(IReadOnlyList<CardPlace> places, IReadOnlyList<CardPlace> others)
    {
        if (places.Count != others.Count)
        {
            return false;
        }

        for (int place = 0; place < places.Count; place++)
        {
            if (places[place] != others[place])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Each place, from the last to the second, gets one of the cards that have no place yet.</summary>
    private static void Shuffle(Span<int> cards, RandomNumbers random)
    {
        for (int place = cards.Length - 1; place > 0; place--)
        {
            int chosen = random.NextInteger(0, place);
            (cards[place], cards[chosen]) = (cards[chosen], cards[place]);
        }
    }

    /// <summary>Collects the cards that a side does not see, and counts them.</summary>
    private int FindUnknown(CardView view)
    {
        // For a moment, -1 says that nobody has found the card yet.
        placeOf.AsSpan().Fill(-1);

        for (int place = 0; place < counts.Length; place++)
        {
            foreach (int? card in view.GetCards(place))
            {
                if (card is int seen)
                {
                    placeOf[seen] = place;
                }
            }
        }

        int count = 0;

        for (int card = 0; card < placeOf.Length; card++)
        {
            if (placeOf[card] < 0)
            {
                unknown[count++] = card;
            }
        }

        return count;
    }

    private void TakeCardsFrom(CardTable other)
    {
        ArgumentNullException.ThrowIfNull(other);
        ThrowIfOther(other.Deck, other.Places, nameof(other));

        for (int place = 0; place < counts.Length; place++)
        {
            other.GetCards(place).CopyTo(cardsIn[place]);
        }

        other.counts.CopyTo(counts, 0);
        other.placeOf.CopyTo(placeOf, 0);
        other.sightOf.CopyTo(sightOf, 0);
    }

    private void Insert(int card, int place, int index, CardSight sight)
    {
        int[] cards = cardsIn[place];
        Array.Copy(cards, index, cards, index + 1, counts[place] - index);
        cards[index] = card;
        counts[place]++;
        placeOf[card] = place;
        sightOf[card] = sight;
    }

    private void ThrowIfNobodyOwns(int place, CardSight sight)
    {
        if (sight == CardSight.Owner && Places[place].Owner is null)
        {
            throw new ArgumentException($"The place '{Places[place].Name}' has no owner, so nobody could see the card. Use another sight.", nameof(sight));
        }
    }

    private void ThrowIfOther(CardDeck deck, IReadOnlyList<CardPlace> places, string name)
    {
        if (deck != Deck || !AreSame(places, Places))
        {
            throw new ArgumentException("It has another deck or other places. Both need the same CardDeck and the same places in the same order.", name);
        }
    }
}
