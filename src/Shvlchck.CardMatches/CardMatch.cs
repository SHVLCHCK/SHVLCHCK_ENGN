// 270102_code
// 270102_documentation
using Shvlchck.Cards;
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>
/// A match of a card game between two sides, 0 and 1. It knows the rules: whose turn it is, what somebody can do, what follows from it, and who
/// has won.
/// </summary>
/// <remarks>
/// A game asks <see cref="Check"/> whether a choice is allowed, and lets <see cref="Do"/> do it. Everything that it shows comes from a
/// <see cref="MatchView"/>, which knows only what one side may know. So give a picture, a text or a computer player a view, and never the match.
/// <br/>
/// The same start and the same choices always give the same match, on every computer.
/// </remarks>
public sealed class CardMatch
{
    /// <summary>Each card needs room in every place, so a match has a limit.</summary>
    private const int MostCards = 1000;

    private readonly MatchStart start;
    private readonly MatchLog? log;
    private readonly MatchTable table;
    private readonly MatchPermissions permissions;
    private readonly MatchFight fight;
    private readonly MatchTurns turns;
    private MatchGuess? guess;

    /// <summary>Begins a match: shuffles both decks, says who begins, and deals the first hands.</summary>
    /// <param name="catalog">The cards and the rules.</param>
    /// <param name="start">The decks, and the seed of everything that is up to chance.</param>
    /// <param name="chance">Chance of your own instead of the seed, or null for the usual.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when a deck has a card that does not exist, or a token, or when there are too many cards. Whether a deck keeps to the rules is for
    /// <see cref="CardCatalog.CheckDeck"/> to say.
    /// </exception>
    public CardMatch(CardCatalog catalog, MatchStart start, IMatchChance? chance = null)
        : this(CopyLists(start), CreateState(catalog, start), chance ?? new SeededChance(start.Seed), new MatchLog())
    {
        turns.Begin(start);
    }

    private CardMatch(MatchStart start, MatchState state, IMatchChance chance, MatchLog? log)
    {
        this.start = start;
        this.log = log;
        table = new MatchTable(state, chance, log);
        permissions = new MatchPermissions(table);
        fight = new MatchFight(table, permissions);
        turns = new MatchTurns(table, permissions);
    }

    /// <summary>Gets the cards and the rules.</summary>
    public CardCatalog Catalog => State.Catalog;

    /// <summary>Gets the numbers of all places.</summary>
    public MatchPlaces Places => State.Places;

    /// <summary>Gets what the match waits for.</summary>
    public MatchPhase Phase => State.Phase;

    /// <summary>Gets the side for which the match waits.</summary>
    public int Chooser => State.Chooser;

    /// <summary>Gets the number of the turn, where the turns of both sides count. It is 0 until the first one begins.</summary>
    public int Turn => State.Turn;

    /// <summary>Gets whether the match is over.</summary>
    public bool IsOver => State.IsOver;

    /// <summary>Gets why the match is over.</summary>
    public MatchEnd End => State.End;

    /// <summary>Gets the side that has won, or null for a draw or while the match goes on.</summary>
    public int? Winner => State.Winner;

    /// <summary>Gets whether this is a copy for trying things out. It keeps no events and no choices.</summary>
    public bool IsCopy => log is null;

    internal MatchState State => table.State;

    internal MatchTable Table => table;

    internal IReadOnlyList<WrittenEvent> Events => log?.Events ?? [];

    /// <summary>Another number says that something may have changed.</summary>
    internal long Version { get; private set; }

    /// <summary>Goes on with a match that was written down, by doing all of its choices again.</summary>
    /// <param name="catalog">The same cards and rules as before.</param>
    /// <param name="saved">What <see cref="Save"/> gave.</param>
    /// <param name="chance">Chance of your own, when the match had it before. It must bring the same again.</param>
    /// <returns>The match, as it was.</returns>
    /// <exception cref="ShvlchckException">Thrown when it does not fit the cards and the rules any more.</exception>
    public static CardMatch Continue(CardCatalog catalog, SavedMatch saved, IMatchChance? chance = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(saved);

        if (saved.Start.Deck.Concat(saved.Start.OtherDeck).FirstOrDefault(name => catalog.Find(name) is null or { IsToken: true }) is string missing)
        {
            throw Refuse($"No deck can have a card '{missing}' now");
        }

        CardMatch match = new(catalog, saved.Start, chance);

        for (int number = 0; number < saved.Choices.Count; number++)
        {
            MatchRefusal refusal = match.Check(saved.Choices[number]);

            if (refusal != MatchRefusal.None)
            {
                throw Refuse($"Choice {number + 1} of {saved.Choices.Count}, '{saved.Choices[number]}', is not allowed now: {refusal}");
            }

            match.Do(saved.Choices[number]);
        }

        return match;
    }

    /// <summary>Says whether the side for which the match waits can do something.</summary>
    /// <param name="choice">What it would do.</param>
    /// <returns><see cref="MatchRefusal.None"/> when it can, or else the first reason why not.</returns>
    public MatchRefusal Check(MatchChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return permissions.Check(choice);
    }

    /// <summary>Does what the side for which the match waits has chosen, and everything that follows from it.</summary>
    /// <param name="choice">The choice. Ask <see cref="Check"/> before.</param>
    /// <exception cref="InvalidOperationException">Thrown when it is not allowed. Nothing has changed then.</exception>
    public void Do(MatchChoice choice)
    {
        MatchRefusal refusal = Check(choice);

        if (refusal != MatchRefusal.None)
        {
            throw new InvalidOperationException($"'{choice}' is not allowed now: {refusal}. Ask Check before Do.");
        }

        log?.Choices.Add(CopyLists(choice));
        Version++;
        Follow(choice);
    }

    /// <summary>
    /// Lists what the side for which the match waits can do. There can be far too many ways to attack and to block, so the list has each
    /// attacker alone, all of them together, no block, and each block alone. <see cref="Check"/> also allows all others. A card or an ability
    /// that needs a target is there once for each target.
    /// </summary>
    /// <returns>The choices, always in the same order. Each one is allowed. The list is empty when the match is over.</returns>
    public IReadOnlyList<MatchChoice> ListChoices()
    {
        return MatchChoiceList.Create(State, permissions);
    }

    /// <summary>Lists the cards that could attack now.</summary>
    /// <param name="found">The list for their numbers. What was in it is gone.</param>
    public void ListAttackers(List<int> found)
    {
        ArgumentNullException.ThrowIfNull(found);
        MatchChoiceList.FindAttackers(State, permissions, found);
    }

    /// <summary>Lists the cards that could block an attacker now.</summary>
    /// <param name="attacker">The number of the attacker.</param>
    /// <param name="found">The list for their numbers. What was in it is gone.</param>
    public void ListBlockers(int attacker, List<int> found)
    {
        ArgumentNullException.ThrowIfNull(found);
        MatchChoiceList.FindBlockers(State, permissions, attacker, found);
    }

    /// <summary>Lists the targets that could be chosen now for playing a card or using an ability.</summary>
    /// <param name="choice">The choice. Whether it has a target already does not matter.</param>
    /// <param name="found">
    /// The list for the targets. What was in it is gone. It is empty when the choice needs no target, and when it is not allowed anyway.
    /// </param>
    public void ListTargets(MatchChoice choice, List<MatchTarget> found)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(found);
        permissions.ListTargets(choice, found);
    }

    /// <summary>Makes a view that shows what one side may know, and that always shows how the match is now.</summary>
    /// <param name="side">The side, or null for somebody who only watches.</param>
    /// <returns>The view. Make one for each side and keep it.</returns>
    public MatchView CreateView(int? side)
    {
        return new MatchView(this, side);
    }

    /// <summary>
    /// Makes something that shows what happens in this match one event after the other, for a picture that takes its time. The match itself never
    /// waits for it.
    /// </summary>
    /// <param name="side">The side that looks, or null for somebody who only watches.</param>
    /// <returns>It shows the match as it is now, and everything that happens from now on waits in it. Dispose it when
    /// the picture ends before the match, because until then it keeps a state for each event.</returns>
    /// <exception cref="InvalidOperationException">Thrown for a copy, which has no events.</exception>
    public ShownMatch CreateShownMatch(int? side)
    {
        return log is null
            ? throw new InvalidOperationException("A copy has no events to show. Make this from the match itself.")
            : new ShownMatch(this, log, side);
    }

    /// <summary>Makes a copy for trying things out, with everything that is hidden. A computer player gets its copies from a view.</summary>
    /// <param name="seed">What chance brings in the copy. It knows nothing of what chance will bring in the match itself.</param>
    /// <returns>The copy. Keep it, and fill it again with <see cref="CopyFrom"/>, which makes no garbage.</returns>
    public CardMatch CreateCopy(int seed)
    {
        MatchState state = new(Catalog, Places, State.Table.Deck);
        CardMatch copy = new(start, state, new SeededChance(seed), log: null);
        copy.CopyFrom(this);
        return copy;
    }

    /// <summary>Makes this copy the same as a match or another copy is now. Its own chance goes on from where it was.</summary>
    /// <param name="other">The match that this was copied from, or another copy of it.</param>
    /// <exception cref="InvalidOperationException">Thrown when this is not a copy, because its choices would not lead to it any more.</exception>
    /// <exception cref="ArgumentException">Thrown when the other one is another match.</exception>
    public void CopyFrom(CardMatch other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (!IsCopy)
        {
            throw new InvalidOperationException("This match is not a copy. Make one with CreateCopy, and fill that one.");
        }

        if (other.State.Table.Deck != State.Table.Deck)
        {
            throw new ArgumentException("It is another match. Make a copy of that one with CreateCopy.", nameof(other));
        }

        State.CopyFrom(other.State);
        Version++;
    }

    /// <summary>
    /// Makes this copy a match that could be true for a side: what it sees is as it sees it, and all other cards lie at random. A computer player
    /// that plans with several of these guesses never cheats.
    /// </summary>
    /// <param name="view">What the side sees.</param>
    /// <param name="random">The random numbers. Each guess is another one.</param>
    /// <exception cref="InvalidOperationException">Thrown when this is not a copy.</exception>
    /// <exception cref="ArgumentException">Thrown when the view shows another match, or belongs to nobody.</exception>
    public void FillWithGuess(MatchView view, RandomNumbers random)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(random);

        if (view.Side is not int side)
        {
            throw new ArgumentException("The view belongs to somebody who only watches. Use the view of a side.", nameof(view));
        }

        CopyFrom(view.Match);
        guess ??= new MatchGuess(State);
        guess.Deal(side, random);
    }

    /// <summary>Writes the match down, so that it can go on later or be shown again.</summary>
    /// <returns>Its start and all choices, also what is secret. Put it into a saved game.</returns>
    /// <exception cref="InvalidOperationException">Thrown for a copy, which does not know how it came to be.</exception>
    public SavedMatch Save()
    {
        return log is null
            ? throw new InvalidOperationException("A copy does not know its choices. Save the match itself.")
            : new SavedMatch { Start = start, Choices = [.. log.Choices] };
    }

    /// <summary>Makes this copy the same as a state of the match, with the moves of the cards.</summary>
    internal void Follow(MatchState other)
    {
        State.Follow(other);
        Version++;
    }

    /// <summary>Keeps the decks as they are now, because the game can go on using its lists.</summary>
    private static MatchStart CopyLists(MatchStart start)
    {
        ArgumentNullException.ThrowIfNull(start);
        return start with { Deck = [.. start.Deck], OtherDeck = [.. start.OtherDeck] };
    }

    /// <summary>Keeps who attacks and who blocks as it is now, because the game can go on using its lists.</summary>
    private static MatchChoice CopyLists(MatchChoice choice)
    {
        return choice.Attackers is null && choice.Blocks is null
            ? choice
            : choice with { Attackers = choice.Attackers?.ToArray(), Blocks = choice.Blocks?.ToArray() };
    }

    private static ShvlchckException Refuse(string reason)
    {
        return new ShvlchckException(
            CardMatchErrorCodes.WrongSavedMatch,
            $"The match that was written down does not fit any more. {reason}. Begin the match anew, or put the rules and the cards back as they were.");
    }

    /// <summary>Puts all cards into their decks. The first ones are the deck of side 0, then the one of side 1, and then the tokens.</summary>
    private static MatchState CreateState(CardCatalog catalog, MatchStart start)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(start);

        if (start.FirstSide is < 0 or >= MatchPlaces.SideCount)
        {
            throw new ArgumentException($"FirstSide is {start.FirstSide}, but the sides are 0 and 1.", nameof(start));
        }

        int deckCards = start.Deck.Count + start.OtherDeck.Count;
        int all = deckCards + (catalog.Rules.MostTokens ?? 0);

        if (all > MostCards)
        {
            throw new ArgumentException($"Both decks and the tokens are {all} cards together, but a match can have {MostCards}.", nameof(start));
        }

        // What is printed on a card stays in the match. So whoever has this deck still does not know which cards the other side has.
        CardDeck cards = new(Enumerable.Repeat(new CardKind("card"), all));
        MatchState state = new(catalog, new MatchPlaces(catalog.Rules), cards) { NextSerial = deckCards };

        for (int card = 0; card < all; card++)
        {
            int home = card < start.Deck.Count ? 0 : 1;
            bool isToken = card >= deckCards;
            string? name = isToken ? null : home == 0 ? start.Deck[card] : start.OtherDeck[card - start.Deck.Count];
            state.Cards[card] = new CardState { Printed = name is null ? -1 : catalog.GetForDeck(name).Number, Serial = card, Home = home };

            if (!isToken)
            {
                state.Table.Move(card, state.Places.GetDeck(home));
            }
        }

        return state;
    }

    private void Follow(MatchChoice choice)
    {
        switch (choice.Kind)
        {
            case MatchChoiceKind.KeepHand:
                turns.KeepHand();
                break;
            case MatchChoiceKind.PutHandBack:
                turns.PutHandBack();
                break;
            case MatchChoiceKind.PutShard:
                PutShard(choice.Card!.Value);
                break;
            case MatchChoiceKind.Play:
                Play(choice.Card!.Value, TargetNumber.Read(choice.Target));
                break;
            case MatchChoiceKind.UseAbility:
                UseAbility(choice.Card!.Value, choice.Ability!.Value, TargetNumber.Read(choice.Target));
                break;
            case MatchChoiceKind.Attack:
                fight.Attack(choice.Attackers ?? []);
                break;
            case MatchChoiceKind.StopReacting:
                fight.StopReacting();
                break;
            case MatchChoiceKind.Block:
                fight.Block(choice.Blocks ?? []);
                break;
            default:
                turns.EndTurn();
                break;
        }
    }

    private void LockShards(int card, int side, int count)
    {
        if (count > 0)
        {
            State.Sides[side].LockedShards += count;
            table.Write(MatchEventKind.ShardsLocked, side, card, amount: count);
        }
    }

    private void PutShard(int card)
    {
        int side = Chooser;
        State.Sides[side].ShardsPut++;
        table.PutShard(card, side);
        table.Settle();
    }

    private void UseAbility(int card, int number, int target)
    {
        PreparedAbility ability = State.GetPrinted(card).PreparedAbilities[number];
        UsedAbility use = ability.Use!;
        State.Sides[Chooser].ThingsDone++;
        table.Pay(Chooser, use.Shards ?? 0);

        if (use.Exhausts == true)
        {
            table.Exhaust(card);
        }

        if (use.OncePerTurn == true)
        {
            State.Cards[card].Set(CardMarks.HasUsedAbility, true);
        }

        table.Powers.Use(ability, card, Chooser, target);
        table.Settle();
    }

    private void Play(int card, int target)
    {
        int side = Chooser;
        PrintedCard printed = State.GetPrinted(card);
        table.Write(MatchEventKind.CardPlayed, side, card);
        table.Pay(side, State.GetCost(card));
        State.Sides[side].CardsPlayed++;
        State.Sides[side].ThingsDone++;
        LockShards(card, side, printed.LocksShards);

        if (printed.KindRules.StaysOnTable)
        {
            table.Enter(card, side, target);
        }
        else
        {
            table.UseUp(card, side, target);
        }

        table.Settle();

        if (Phase == MatchPhase.Reaction)
        {
            fight.GoOn();
        }
    }
}
