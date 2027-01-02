// 270102_code
// 270102_documentation
namespace Shvlchck.CardMatches;

/// <summary>How a match begins, and what happens when a turn begins and ends.</summary>
internal sealed class MatchTurns(MatchTable table, MatchPermissions permissions)
{
    private readonly MatchState state = table.State;

    private CardRulesFile Rules => state.Catalog.Rules;

    /// <summary>Shuffles, says who begins, and deals the first hands.</summary>
    public void Begin(MatchStart start)
    {
        for (int side = 0; side < MatchPlaces.SideCount; side++)
        {
            state.Sides[side].Life = Rules.Life;

            if (start.AreDecksInOrder != true)
            {
                table.Shuffle(state.Places.GetDeck(side));
            }
        }

        state.FirstSide = start.FirstSide ?? table.Choose(MatchPlaces.SideCount);
        state.ActiveSide = state.FirstSide;
        state.FirstHandSide = state.FirstSide;

        for (int side = 0; side < MatchPlaces.SideCount; side++)
        {
            table.DrawFirstHand(side, Rules.Hand.AtStart);
        }

        if (permissions.CanPutHandBack(state.FirstSide))
        {
            state.Phase = MatchPhase.FirstHand;
        }
        else
        {
            BeginTurn();
        }
    }

    public void KeepHand()
    {
        table.Write(MatchEventKind.HandKept, state.FirstHandSide);
        LetNextSideLook();
    }

    public void PutHandBack()
    {
        int side = state.FirstHandSide;
        int hand = state.Places.GetHand(side);
        int count = Rules.Hand.AfterPuttingBack ?? Rules.Hand.AtStart;
        state.Sides[side].HandsPutBack++;
        table.Write(MatchEventKind.HandPutBack, side, amount: count);

        while (state.Table.Count(hand) > 0)
        {
            state.Table.Move(state.Table.GetCards(hand)[0], state.Places.GetDeck(side));
        }

        table.Shuffle(state.Places.GetDeck(side));
        table.DrawFirstHand(side, count);

        if (!permissions.CanPutHandBack(side))
        {
            LetNextSideLook();
        }
    }

    public void EndTurn()
    {
        int side = state.ActiveSide;
        table.Notice(MatchMoment.TurnEnds, MatchState.NoCard, side);
        table.Settle();

        if (state.IsOver)
        {
            return;
        }

        ForgetThisTurn();
        state.Sides[side].ExtraShards = 0;
        table.Write(MatchEventKind.TurnEnded, side);
        state.ActiveSide = state.OtherSide;
        BeginTurn();
    }

    private void LetNextSideLook()
    {
        if (state.FirstHandSide == state.FirstSide)
        {
            state.FirstHandSide = 1 - state.FirstSide;
        }
        else
        {
            BeginTurn();
        }
    }

    private void BeginTurn()
    {
        if (state.Turn >= Rules.Turns.LastTurn)
        {
            int first = state.Sides[0].Life;
            int second = state.Sides[1].Life;
            table.EndMatch(MatchEnd.LastTurn, first == second ? null : first > second ? 0 : 1);
            return;
        }

        state.Turn++;
        int side = state.ActiveSide;
        state.Sides[side].ThingsDone = 0;
        state.Sides[1 - side].ThingsDone = 0;
        MakeReady(side);
        table.Write(MatchEventKind.TurnBegan, side, amount: state.Turn);

        if (state.Turn > 1 || Rules.Turns.FirstPlayerDraws)
        {
            table.Draw(side, Rules.Turns.CardsDrawn);
        }

        if (state.IsOver)
        {
            return;
        }

        state.Phase = MatchPhase.Turn;
        table.Notice(MatchMoment.TurnBegan, MatchState.NoCard, side);
        table.Settle();
    }

    private void MakeReady(int side)
    {
        ref SideState player = ref state.Sides[side];
        player.HasAttacked = false;
        player.ShardsPut = 0;
        player.CardsPlayed = 0;
        player.ExtraShards = 0;

        for (int row = 0; row < state.Places.RowCount; row++)
        {
            foreach (int card in state.Table.GetCards(state.Places.GetRow(side, row)))
            {
                // What is frozen stays exhausted for this turn.
                bool wasFrozen = state.Cards[card].Is(CardMarks.IsFrozen);
                state.Cards[card].Set(CardMarks.HasUsedAbility | (wasFrozen ? CardMarks.IsFrozen : CardMarks.IsExhausted), false);
            }
        }

        foreach (int shard in state.Table.GetCards(state.Places.GetShards(side)))
        {
            state.Cards[shard].Set(CardMarks.IsSpent, player.LockedShards > 0);
            player.LockedShards = Math.Max(0, player.LockedShards - 1);
        }

        player.LockedShards = 0;
    }

    /// <summary>Takes away what lasts for one turn, on both sides.</summary>
    private void ForgetThisTurn()
    {
        for (int side = 0; side < MatchPlaces.SideCount; side++)
        {
            for (int row = 0; row < state.Places.RowCount; row++)
            {
                foreach (int card in state.Table.GetCards(state.Places.GetRow(side, row)))
                {
                    ref CardState changed = ref state.Cards[card];
                    changed.Damage = Rules.Turns.HealsAtEnd ? 0 : changed.Damage;
                    changed.AttackThisTurn = 0;
                    changed.HealthThisTurn = 0;
                    changed.KeywordsThisTurn = default;
                    changed.Set(CardMarks.HasSurvived | CardMarks.HasUsedShield | CardMarks.IsPoisoned, false);
                }
            }
        }
    }
}
