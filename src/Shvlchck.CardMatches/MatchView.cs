// 270101_code
// 270101_documentation
using Shvlchck.Cards;
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>
/// What one side may know of a <see cref="CardMatch"/>, always as it is now. It never gives a hidden card away, so a picture, a text or a
/// computer player can have it.
/// </summary>
public sealed class MatchView
{
    private readonly CardView cards;
    private long seenVersion;

    internal MatchView(CardMatch match, int? side)
    {
        if (side is < 0 or >= MatchPlaces.SideCount)
        {
            throw new ArgumentOutOfRangeException(nameof(side), side, "The sides are 0 and 1. Use null for somebody who only watches.");
        }

        Match = match;
        Side = side;
        cards = new CardView(match.State.Table, side);
        seenVersion = match.Version;
        Judge = new MatchJudge(match.State, side);
    }

    /// <summary>Gets the side that looks, or null for somebody who only watches.</summary>
    public int? Side { get; }

    /// <summary>Gets the cards and the rules of the game.</summary>
    public CardCatalog Catalog => State.Catalog;

    /// <summary>Gets the numbers of all places.</summary>
    public MatchPlaces Places => State.Places;

    /// <summary>
    /// Gets which cards lie where, with no number for a hidden one. The pictures of cards can move with it. The names in its deck say nothing,
    /// because <see cref="GetCard"/> says what is printed on a card.
    /// </summary>
    public CardView Cards
    {
        get
        {
            if (seenVersion != Match.Version)
            {
                cards.Look(State.Table);
                seenVersion = Match.Version;
            }

            return cards;
        }
    }

    /// <summary>Gets what says how much cards and targets are worth to the side that looks, for a computer player.</summary>
    public MatchJudge Judge { get; }

    /// <summary>Gets what the match waits for.</summary>
    public MatchPhase Phase => State.Phase;

    /// <summary>Gets the side for which the match waits.</summary>
    public int Chooser => State.Chooser;

    /// <summary>Gets whether the match waits for the side that looks.</summary>
    public bool IsChoosing => !State.IsOver && State.Chooser == Side;

    /// <summary>Gets the side whose turn it is.</summary>
    public int ActiveSide => State.ActiveSide;

    /// <summary>Gets the side that began.</summary>
    public int FirstSide => State.FirstSide;

    /// <summary>Gets the number of the turn, where the turns of both sides count. It is 0 until the first one begins.</summary>
    public int Turn => State.Turn;

    /// <summary>Gets whether the match is over.</summary>
    public bool IsOver => State.IsOver;

    /// <summary>Gets why the match is over.</summary>
    public MatchEnd End => State.End;

    /// <summary>Gets the side that has won, or null for a draw or while the match goes on.</summary>
    public int? Winner => State.Winner;

    /// <summary>Gets the cards that attack, in the order in which they were chosen.</summary>
    /// <returns>Their numbers. Do not keep them, because they change with the next choice.</returns>
    public ReadOnlySpan<int> Attackers => State.Attackers;

    /// <summary>Gets who blocks whom.</summary>
    /// <returns>The blocks. Do not keep them, because they change with the next choice.</returns>
    public ReadOnlySpan<MatchBlock> Blocks => State.Blocks;

    /// <summary>Gets how many events there were until now. Each one has a number, from 0. A copy has none.</summary>
    public int EventCount => Match.Events.Count;

    internal CardMatch Match { get; }

    private MatchState State => Match.State;

    /// <summary>Gets the life of a side.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    public int GetLife(int side)
    {
        return State.Sides[side].Life;
    }

    /// <summary>Counts how many shards of a side are not spent, so how much it can pay now.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    public int CountReadyShards(int side)
    {
        return State.CountReadyShards(side);
    }

    /// <summary>Gets one of the shards of a side. <see cref="Cards"/> says how many it has.</summary>
    /// <param name="side">The side, 0 or 1.</param>
    /// <param name="index">Which one, from 0.</param>
    /// <returns>Its group, and which card it is when the side that looks may know it.</returns>
    public MatchShard GetShard(int side, int index)
    {
        int card = State.Table.GetCards(State.Places.GetShards(side))[index];
        return new MatchShard(
            State.GetPrinted(card).Group, State.Cards[card].Is(CardMarks.IsSpent), State.Table.CanSee(card, Side) ? card : null);
    }

    /// <summary>Gets a card as it is now.</summary>
    /// <param name="card">Its number.</param>
    /// <returns>The card, or null when it is hidden from the side that looks, or when it is a token that is gone.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the match has no card with this number.</exception>
    public MatchCard? GetCard(int card)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(card);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(card, State.Cards.Length);
        bool isSeen = State.Table.CanSee(card, Side) && State.Table.FindPlace(card) != State.Places.Outside;
        return isSeen ? MatchCard.Read(State, card) : null;
    }

    /// <summary>Gets something that happened, as this side saw it.</summary>
    /// <param name="number">The number of the event, from 0 to one below <see cref="EventCount"/>.</param>
    /// <returns>The event. It has no card when that was hidden from this side.</returns>
    public MatchEvent GetEvent(int number)
    {
        return Match.Events[number].ShowTo(Side);
    }

    /// <summary>Says whether the side that looks can do something now.</summary>
    /// <param name="choice">What it would do.</param>
    /// <returns><see cref="MatchRefusal.None"/> when it can, or else the first reason why not.</returns>
    public MatchRefusal Check(MatchChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return IsOver || IsChoosing ? Match.Check(choice) : MatchRefusal.OtherSideChooses;
    }

    /// <summary>Lists what the side that looks can do now, as <see cref="CardMatch.ListChoices"/> does.</summary>
    /// <returns>The choices. The list is empty when the match waits for the other side or is over.</returns>
    public IReadOnlyList<MatchChoice> ListChoices()
    {
        return IsChoosing ? Match.ListChoices() : [];
    }

    /// <summary>Lists the own cards that could attack now.</summary>
    /// <param name="found">The list for their numbers. What was in it is gone.</param>
    public void ListAttackers(List<int> found)
    {
        ArgumentNullException.ThrowIfNull(found);
        found.Clear();

        if (IsChoosing)
        {
            Match.ListAttackers(found);
        }
    }

    /// <summary>Lists the own cards that could block an attacker now.</summary>
    /// <param name="attacker">The number of the attacker.</param>
    /// <param name="found">The list for their numbers. What was in it is gone.</param>
    public void ListBlockers(int attacker, List<int> found)
    {
        ArgumentNullException.ThrowIfNull(found);
        found.Clear();

        if (IsChoosing)
        {
            Match.ListBlockers(attacker, found);
        }
    }

    /// <summary>Lists the targets that the side that looks could choose now for playing a card or using an ability.</summary>
    /// <param name="choice">The choice. Whether it has a target already does not matter.</param>
    /// <param name="found">
    /// The list for the targets. What was in it is gone. It is empty when the choice needs no target, and when it is not allowed anyway.
    /// </param>
    public void ListTargets(MatchChoice choice, List<MatchTarget> found)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(found);
        found.Clear();

        if (IsChoosing)
        {
            Match.ListTargets(choice, found);
        }
    }

    /// <summary>
    /// Makes a match that could be true for the side that looks, to try things out in it. Whatever the side does not see lies at random.
    /// </summary>
    /// <param name="seed">The seed of the guess, and of what chance brings in it.</param>
    /// <returns>The guess. Keep it, and fill it again with <see cref="CardMatch.FillWithGuess"/>, which makes no garbage.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the view belongs to somebody who only watches.</exception>
    public CardMatch CreateGuess(int seed)
    {
        if (Side is null)
        {
            throw new InvalidOperationException("This view belongs to somebody who only watches. Use the view of a side.");
        }

        CardMatch guess = Match.CreateCopy(seed);
        guess.FillWithGuess(this, new RandomNumbers(seed));
        return guess;
    }

    /// <summary>Writes what this side sees into the state of a game, for somebody who cannot see the picture.</summary>
    /// <param name="state">The state, or a group of it.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        MatchReport.Write(this, state);
    }
}
