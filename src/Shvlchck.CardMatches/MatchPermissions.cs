// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>Says what the side that chooses can do now, and why it cannot do something.</summary>
internal sealed class MatchPermissions(MatchTable table)
{
    private readonly MatchState state = table.State;
    private readonly bool[] isChosen = new bool[table.State.Cards.Length];

    private CardRulesFile Rules => state.Catalog.Rules;

    public MatchRefusal Check(MatchChoice choice)
    {
        if (state.IsOver)
        {
            return MatchRefusal.MatchIsOver;
        }

        int card = choice.Card ?? MatchState.NoCard;
        return choice.Kind switch
        {
            MatchChoiceKind.KeepHand => AllowIn(MatchPhase.FirstHand),
            MatchChoiceKind.PutHandBack => AllowIn(MatchPhase.FirstHand, CanPutHandBack(state.Chooser) ? MatchRefusal.None : MatchRefusal.CannotPutBackAgain),
            MatchChoiceKind.PutShard => AllowIn(MatchPhase.Turn, CheckShard(card)),
            MatchChoiceKind.Play => CheckPlay(card),
            MatchChoiceKind.Attack => AllowIn(MatchPhase.Turn, CheckAttackers(choice.Attackers ?? [])),
            MatchChoiceKind.StopReacting => AllowIn(MatchPhase.Reaction),
            MatchChoiceKind.Block => AllowIn(MatchPhase.Block, CheckBlocks(choice.Blocks ?? [])),
            MatchChoiceKind.EndTurn => AllowIn(MatchPhase.Turn),
            _ => MatchRefusal.NotNow,
        };
    }

    public bool CanPutHandBack(int side)
    {
        return state.Sides[side].HandsPutBack < (Rules.Hand.TimesPutBack ?? 0);
    }

    /// <summary>Says whether the side that is attacked could play a reaction now.</summary>
    public bool CanReact()
    {
        foreach (int card in state.Table.GetCards(state.Places.GetHand(state.OtherSide)))
        {
            if (state.GetPrinted(card).KindRules.IsReaction == true && CheckPriceAndRoom(card, state.OtherSide) == MatchRefusal.None)
            {
                return true;
            }
        }

        return false;
    }

    public bool CanAnybodyBlock()
    {
        foreach (int attacker in state.Attackers)
        {
            for (int row = 0; row < state.Places.RowCount; row++)
            {
                foreach (int blocker in state.Table.GetCards(state.Places.GetRow(state.OtherSide, row)))
                {
                    if (CheckBlock(blocker, attacker) == MatchRefusal.None)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public MatchRefusal CheckAttacker(int card)
    {
        if (!IsOnRowOf(card, state.ActiveSide))
        {
            return MatchRefusal.NotOnOwnTable;
        }

        ref CardState attacker = ref state.Cards[card];
        return !state.IsFighter(card) ? MatchRefusal.DoesNotFight
            : attacker.Is(CardMarks.IsFrozen) ? MatchRefusal.IsFrozen
            : attacker.Is(CardMarks.IsExhausted) ? MatchRefusal.IsExhausted
            : attacker.EnteredTurn == state.Turn && !state.Has(card, CardKeyword.AttacksAtOnce) ? MatchRefusal.CameThisTurn
            : state.GetAttack(card) == 0 ? MatchRefusal.HasNoAttack
            : MatchRefusal.None;
    }

    public MatchRefusal CheckBlock(int blocker, int attacker)
    {
        return !IsOnRowOf(blocker, state.OtherSide) ? MatchRefusal.NotOnOwnTable
            : !state.IsFighter(blocker) ? MatchRefusal.DoesNotFight
            : state.Cards[blocker].Is(CardMarks.IsExhausted) ? MatchRefusal.IsExhausted
            : !state.Attackers.Contains(attacker) ? MatchRefusal.DoesNotAttack
            : state.Has(attacker, CardKeyword.CannotBeBlocked) ? MatchRefusal.CannotBeBlocked
            : state.Has(attacker, CardKeyword.Flies) && !state.Has(blocker, CardKeyword.Flies) && !state.Has(blocker, CardKeyword.BlocksFlying)
                ? MatchRefusal.AttackerFlies
            : MatchRefusal.None;
    }

    private MatchRefusal AllowIn(MatchPhase phase, MatchRefusal otherwise = MatchRefusal.None)
    {
        return state.Phase == phase ? otherwise : MatchRefusal.NotNow;
    }

    private MatchRefusal CheckShard(int card)
    {
        int side = state.Chooser;
        return Rules.Shards is not ShardRules shards ? MatchRefusal.NoShardsInRules
            : state.Sides[side].ShardsPut >= shards.InEachTurn ? MatchRefusal.ShardPutAlready
            : state.Table.Count(state.Places.GetShards(side)) >= shards.Most ? MatchRefusal.ShardsAreFull
            : !IsInHandOf(card, side) ? MatchRefusal.NotInHand
            : MatchRefusal.None;
    }

    private MatchRefusal CheckPlay(int card)
    {
        int side = state.Chooser;

        if (state.Phase is not (MatchPhase.Turn or MatchPhase.Reaction))
        {
            return MatchRefusal.NotNow;
        }

        // Somebody who asks for a card in another hand must not learn anything about it, so this comes first.
        if (!IsInHandOf(card, side))
        {
            return MatchRefusal.NotInHand;
        }

        bool isReaction = state.GetPrinted(card).KindRules.IsReaction ?? false;
        bool isOwnTurn = state.Phase == MatchPhase.Turn;
        return isReaction && isOwnTurn ? MatchRefusal.OnlyWhenAttacked
            : !isReaction && !isOwnTurn ? MatchRefusal.OnlyInOwnTurn
            : isOwnTurn && state.Sides[side].CardsPlayed >= Rules.Turns.MostCardsPlayed ? MatchRefusal.PlayedEnoughCards
            : CheckPriceAndRoom(card, side);
    }

    private MatchRefusal CheckPriceAndRoom(int card, int side)
    {
        PrintedCard printed = state.GetPrinted(card);
        int needed = state.GetNeededShardsOfGroup(card);
        return needed > 0 && state.CountShardsOfGroup(side, printed.Group) < needed ? MatchRefusal.TooFewShardsOfGroup
            : state.CountReadyShards(side) < state.GetCost(card) ? MatchRefusal.TooFewShards
            : printed.KindRules.StaysOnTable && !table.HasRoom(printed, side) ? MatchRefusal.NoRoomOnTable
            : MatchRefusal.None;
    }

    private MatchRefusal CheckAttackers(IReadOnlyList<int> attackers)
    {
        if (state.Sides[state.ActiveSide].HasAttacked)
        {
            return MatchRefusal.AttackedAlready;
        }

        isChosen.AsSpan().Clear();

        for (int index = 0; index < attackers.Count; index++)
        {
            int card = attackers[index];
            MatchRefusal refusal = CheckAttacker(card);

            if (refusal != MatchRefusal.None)
            {
                return refusal;
            }

            if (isChosen[card])
            {
                return MatchRefusal.ChosenTwice;
            }

            isChosen[card] = true;
        }

        return MatchRefusal.None;
    }

    private MatchRefusal CheckBlocks(IReadOnlyList<MatchBlock> blocks)
    {
        isChosen.AsSpan().Clear();

        for (int index = 0; index < blocks.Count; index++)
        {
            MatchBlock block = blocks[index];
            MatchRefusal refusal = CheckBlock(block.Blocker, block.Attacker);

            if (refusal != MatchRefusal.None)
            {
                return refusal;
            }

            if (isChosen[block.Blocker])
            {
                return MatchRefusal.ChosenTwice;
            }

            isChosen[block.Blocker] = true;
        }

        return MatchRefusal.None;
    }

    private bool IsInHandOf(int card, int side)
    {
        return IsCard(card) && state.Table.FindPlace(card) == state.Places.GetHand(side);
    }

    private bool IsOnRowOf(int card, int side)
    {
        return IsCard(card) && state.IsOnTable(card) && state.FindSide(card) == side;
    }

    private bool IsCard(int card)
    {
        return card >= 0 && card < state.Cards.Length;
    }
}
