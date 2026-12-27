// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Commanding;

/// <summary>
/// Turns pointing and choosing into commands: choose somebody, see where they can go and whom they can strike, choose a tile, see
/// exactly what will happen, and confirm or take back. It knows nothing about keys, the mouse or the picture.
/// </summary>
/// <remarks>It serves whichever side has its turn, so two people can play at one computer, or one person both sides.</remarks>
internal sealed class Commander
{
    private readonly List<GridPlace> places = [];
    private readonly List<int> targets = [];
    private readonly List<GridPlace> way = [];
    private readonly List<DoneCommand> done = [];
    private readonly BattleRules rules;
    private readonly Confirming confirming;

    public Commander(Battle battle, Confirming confirming)
    {
        Battle = battle;
        this.confirming = confirming;
        rules = new BattleRules(battle.Setup);
    }

    public Battle Battle { get; }

    /// <summary>Who is chosen, or <see cref="Battle.Nobody"/>.</summary>
    public int Chosen { get; private set; } = Battle.Nobody;

    /// <summary>Where the chosen one can go, the nearest first.</summary>
    public IReadOnlyList<GridPlace> Places => places;

    /// <summary>Whom the chosen one can strike in this turn, also after going somewhere first.</summary>
    public IReadOnlyList<int> Targets => targets;

    /// <summary>What waits for a second press, or null.</summary>
    public Offer? Proposal { get; private set; }

    /// <summary>What a press would do now: confirm the proposal, or choose the tile that the player points at.</summary>
    public Offer Offer { get; private set; } = Offer.Nothing;

    /// <summary>The way of the offer, with the first and the last place. It is empty when nobody goes.</summary>
    public IReadOnlyList<GridPlace> Way => way;

    /// <summary>What was done in the last step, in this order.</summary>
    public IReadOnlyList<DoneCommand> Done => done;

    /// <summary>True when the chosen one has gone and can go back.</summary>
    public bool CanTakeBack => Chosen != Battle.Nobody && rules.Check(Battle, BattleCommand.TakeBack(Chosen)) == Refusal.None;

    /// <summary>True when there is something that <see cref="CommanderInput.IsBackPressed"/> would undo.</summary>
    public bool CanGoBack => Proposal is not null || Chosen != Battle.Nobody;

    /// <summary>Plays one step.</summary>
    public void Step(in CommanderInput input)
    {
        done.Clear();

        if (input.IsBackPressed)
        {
            GoBack();
        }
        else if (input.IsEndTurnPressed)
        {
            EndTurn();
        }
        else if (input.IsFinishPressed)
        {
            FinishChosen();
        }
        else if (input.StepsToNext != 0)
        {
            ChooseNext(input.StepsToNext);
        }
        else if (input.IsChoosePressed)
        {
            ChooseTile(input.Tile);
        }

        LookAt(input.Tile);
    }

    /// <summary>Counts who of the side that has its turn could still go or strike.</summary>
    public int CountIdle()
    {
        return Enumerable.Range(0, Battle.PieceCount).Count(IsIdle);
    }

    private bool IsIdle(int piece)
    {
        PieceState state = Battle.GetPiece(piece);
        return CanAct(piece) && (!state.HasGone || CanStrikeSomebodyFrom(piece, state.Place));
    }

    private bool CanAct(int piece)
    {
        return rules.Check(Battle, BattleCommand.Finish(piece)) == Refusal.None;
    }

    private bool CanStrikeSomebodyFrom(int piece, GridPlace place)
    {
        return Enumerable.Range(0, Battle.PieceCount).Any(target => rules.CheckStrike(Battle, piece, place, target) == Refusal.None);
    }

    /// <summary>Goes back one thing: first the proposal, then the way that the chosen one went, then the choice itself.</summary>
    private void GoBack()
    {
        if (Proposal is not null)
        {
            Proposal = null;
        }
        else if (CanTakeBack)
        {
            int piece = Chosen;
            Do(BattleCommand.TakeBack(piece));
            Choose(piece);
        }
        else
        {
            Choose(Battle.Nobody);
        }
    }

    private void EndTurn()
    {
        if (Battle.Winner is not null)
        {
            return;
        }

        if (confirming.EndOfTurn && Proposal?.Kind != OfferKind.EndTurn && CountIdle() > 0)
        {
            Proposal = Offer.EndTurn;
            return;
        }

        Do(BattleCommand.EndTurn);
        Choose(Battle.Nobody);
    }

    private void FinishChosen()
    {
        if (Chosen != Battle.Nobody)
        {
            Do(BattleCommand.Finish(Chosen));
            Choose(Battle.Nobody);
        }
    }

    private void ChooseNext(int direction)
    {
        int count = Battle.PieceCount;

        // Without anybody chosen, forward begins with the first one and backward with the last one.
        int start = Chosen != Battle.Nobody ? Chosen : direction > 0 ? -1 : count;

        for (int step = 1; step <= count; step++)
        {
            int piece = (((start + (step * Math.Sign(direction))) % count) + count) % count;

            if (IsIdle(piece))
            {
                Choose(piece);
                return;
            }
        }
    }

    private void ChooseTile(GridPlace? tile)
    {
        Offer offer = FindOffer(tile);

        if (Proposal is Offer proposal)
        {
            Proposal = null;

            if (offer == proposal)
            {
                Accept(offer);
                return;
            }

            // A press beside everything only cancels, and so does any press while the end of the turn waits for its own button.
            if (offer.Kind == OfferKind.Nothing || proposal.Kind == OfferKind.EndTurn)
            {
                return;
            }
        }

        if (NeedsConfirming(offer))
        {
            Proposal = offer;
            return;
        }

        Accept(offer);
    }

    private bool NeedsConfirming(in Offer offer)
    {
        return (offer.Kind == OfferKind.Go && confirming.Going) || (offer.Kind == OfferKind.Strike && confirming.Striking);
    }

    private void Accept(in Offer offer)
    {
        switch (offer.Kind)
        {
            case OfferKind.Nothing:
                Choose(Battle.Nobody);
                break;

            case OfferKind.Choose:
                Choose(offer.Piece);
                break;

            case OfferKind.Go:
                Do(BattleCommand.Go(offer.Piece, offer.Place));
                Choose(offer.Piece);
                break;

            case OfferKind.Strike:
                if (offer.Place != Battle.GetPiece(offer.Piece).Place)
                {
                    Do(BattleCommand.Go(offer.Piece, offer.Place));
                }

                Do(BattleCommand.Strike(offer.Piece, offer.Target));
                Choose(Battle.Nobody);
                break;
        }
    }

    private void Do(BattleCommand command)
    {
        List<GridPlace> wentAlong = [];
        BlowResult? blow = null;

        if (command.Kind == CommandKind.Go)
        {
            rules.FindWay(Battle, command.Piece, command.Place, wentAlong);
        }
        else if (command.Kind == CommandKind.Strike)
        {
            blow = rules.Foresee(Battle, command.Piece, Battle.GetPiece(command.Piece).Place, command.Target);
        }

        rules.Do(Battle, command);
        done.Add(new DoneCommand(command, wentAlong, blow));
    }

    private void Choose(int piece)
    {
        Proposal = null;
        Chosen = piece != Battle.Nobody && CanAct(piece) ? piece : Battle.Nobody;
        places.Clear();
        targets.Clear();

        if (Chosen == Battle.Nobody)
        {
            return;
        }

        rules.ListPlaces(Battle, Chosen, places);
        targets.AddRange(Enumerable.Range(0, Battle.PieceCount).Where(target => FindPlaceToStrikeFrom(target) is not null));
    }

    private void LookAt(GridPlace? tile)
    {
        Offer = Proposal ?? FindOffer(tile);
        way.Clear();

        if (Offer.Kind is OfferKind.Go or OfferKind.Strike && Offer.Steps > 0)
        {
            rules.FindWay(Battle, Offer.Piece, Offer.Place, way);
        }
    }

    private Offer FindOffer(GridPlace? pointed)
    {
        if (pointed is not GridPlace tile || Battle.Winner is not null)
        {
            return Offer.Nothing;
        }

        int there = Battle.FindPieceAt(tile);

        if (there == Battle.Nobody)
        {
            return Chosen != Battle.Nobody && FindPlaceOver(tile) is GridPlace place ? OfferToGo(place) : Offer.Nothing;
        }

        if (there != Chosen && CanAct(there))
        {
            return Offer.Nothing with { Kind = OfferKind.Choose, Piece = there };
        }

        return targets.Contains(there) ? OfferToStrike(there) : Offer.Nothing;
    }

    private Offer OfferToGo(GridPlace place)
    {
        return new Offer(OfferKind.Go, Chosen, place, CountSteps(place), Battle.Nobody, default);
    }

    private Offer OfferToStrike(int target)
    {
        GridPlace from = FindPlaceToStrikeFrom(target) ?? Battle.GetPiece(Chosen).Place;
        return new Offer(
            OfferKind.Strike, Chosen, from, CountSteps(from), target, rules.Foresee(Battle, Chosen, from, target));
    }

    private int CountSteps(GridPlace place)
    {
        return place == Battle.GetPiece(Chosen).Place ? 0 : rules.FindWay(Battle, Chosen, place, way);
    }

    /// <summary>
    /// Finds where the chosen one stands to cover a tile. Somebody of one tile stands on it. For somebody larger, this is the place
    /// whose lower left tile it is, or else the nearest one that covers it.
    /// </summary>
    private GridPlace? FindPlaceOver(GridPlace tile)
    {
        if (places.Contains(tile))
        {
            return tile;
        }

        int size = Battle.GetKind(Chosen).Size;
        return places.Where(place => new GridArea(place, size).Contains(tile)).Cast<GridPlace?>().FirstOrDefault();
    }

    /// <summary>Finds where to strike somebody from: where the chosen one stands, or else the nearest place.</summary>
    private GridPlace? FindPlaceToStrikeFrom(int target)
    {
        return places
            .Prepend(Battle.GetPiece(Chosen).Place)
            .Where(place => rules.CheckStrike(Battle, Chosen, place, target) == Refusal.None)
            .Cast<GridPlace?>()
            .FirstOrDefault();
    }
}
