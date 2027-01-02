// 270101_code
// 270101_documentation
using Shvlchck.Cards;

namespace Shvlchck.CardMatches;

/// <summary>
/// Everything that can be done to the cards and the players of a match, each in one way only, whether a fight, a rule or the power of a card does
/// it. It writes down what happened, and says it to the powers.
/// </summary>
internal sealed class MatchTable(MatchState state, IMatchPowers powers, IMatchChance chance, MatchLog? log)
{
    /// <summary>Powers that set each other off forever would never end, so a match stops them here.</summary>
    private const int MostPowersAtOnce = 5000;

    private readonly Queue<WaitingPower> waiting = [];
    private readonly int[] looked = new int[state.Cards.Length];

    public MatchState State => state;

    private CardTable Cards => state.Table;

    private CardRulesFile Rules => state.Catalog.Rules;

    public void Notice(MatchMoment moment, int card, int side)
    {
        powers.Notice(this, moment, card, side);
    }

    public void Enqueue(in WaitingPower power)
    {
        waiting.Enqueue(power);
    }

    /// <summary>Works through the queue, first in and first out. Before each power, and at the end, whatever has no health left goes.</summary>
    public void Settle()
    {
        for (int done = 0; !state.IsOver; done++)
        {
            RemoveDead();

            if (state.IsOver || waiting.Count == 0 || done >= MostPowersAtOnce)
            {
                break;
            }

            powers.Resolve(this, waiting.Dequeue());
        }

        waiting.Clear();
    }

    public void Write(MatchEventKind kind, int? side, int card = MatchState.NoCard, int other = MatchState.NoCard, int amount = 0)
    {
        log?.Add(Describe(kind, side, card, other, amount), CardSight.Everybody);
    }

    public int Choose(int count)
    {
        if (count < 2)
        {
            return 0;
        }

        int chosen = chance.Choose(count);
        return chosen >= 0 && chosen < count
            ? chosen
            : throw new InvalidOperationException($"{chance.GetType().Name} chose {chosen}, but it must be from 0 to {count - 1}.");
    }

    public void Shuffle(int place)
    {
        for (int index = Cards.Count(place) - 1; index > 0; index--)
        {
            int chosen = Choose(index + 1);
            ReadOnlySpan<int> cards = Cards.GetCards(place);
            Cards.Exchange(cards[index], cards[chosen]);
        }
    }

    /// <summary>Draws the first hand. It has no limit, and an empty deck hurts nobody yet.</summary>
    public void DrawFirstHand(int side, int count)
    {
        for (int drawn = 0; drawn < count && Cards.Count(state.Places.GetDeck(side)) > 0; drawn++)
        {
            DrawOne(side);
        }
    }

    public void Draw(int side, int count)
    {
        for (int drawn = 0; drawn < count && !state.IsOver; drawn++)
        {
            if (Cards.GetTop(state.Places.GetDeck(side)) is not int card)
            {
                if (Rules.Deck.WhenEmpty == EmptyDeck.Loses)
                {
                    EndMatch(MatchEnd.EmptyDeck, 1 - side);
                }

                return;
            }

            if (Cards.Count(state.Places.GetHand(side)) >= Rules.Hand.Most)
            {
                Cards.Move(card, state.Places.GetGraveyard(side));
                Write(MatchEventKind.CardDrawnTooMany, side, card);
            }
            else
            {
                DrawOne(side);
            }
        }
    }

    public void PutShard(int card, int side)
    {
        Cards.Move(card, state.Places.GetShards(side));
        state.Cards[card].Set(CardMarks.IsSpent, false);
        log?.Add(Describe(MatchEventKind.ShardPut, side, card) with { Group = state.GetPrinted(card).Group }, CardSight.Owner);
        Notice(MatchMoment.ShardPut, card, side);
    }

    public void Pay(int side, int cost)
    {
        int extra = Math.Min(state.Sides[side].ExtraShards, cost);
        state.Sides[side].ExtraShards -= extra;
        int left = cost - extra;

        foreach (int shard in Cards.GetCards(state.Places.GetShards(side)))
        {
            if (left == 0)
            {
                break;
            }

            if (!state.Cards[shard].Is(CardMarks.IsSpent))
            {
                state.Cards[shard].Set(CardMarks.IsSpent, true);
                left--;
            }
        }
    }

    /// <summary>Says whether a card could come onto the table of a side, where the oldest one may leave for it.</summary>
    public bool HasRoom(PrintedCard printed, int side)
    {
        bool isReplacement = printed.KindRules.DoesOldestLeave && CountKind(side, printed.KindNumber) >= printed.KindRules.Most;

        if (!printed.KindRules.DoesOldestLeave && CountKind(side, printed.KindNumber) >= printed.KindRules.Most)
        {
            return false;
        }

        return printed.KindRules.CountsAs is not string row
            || Rules.Kinds[row].DoesOldestLeave
            || !(Cards.Count(state.Places.GetRowOfKind(side, printed.KindNumber)) >= Rules.Kinds[row].Most)
            || (isReplacement && !KeptMistakes.FullRowRefusesReplacement);
    }

    /// <summary>Puts a card onto the table of a side, from wherever it is. Ask <see cref="HasRoom"/> before.</summary>
    public void Enter(int card, int side)
    {
        PrintedCard printed = state.GetPrinted(card);
        state.Cards[card].Forget();
        state.Cards[card].EnteredTurn = state.Turn;
        MakeRoom(printed, side);
        Cards.Move(card, state.Places.GetRowOfKind(side, printed.KindNumber));
        Write(MatchEventKind.CardEntered, side, card);
        Notice(MatchMoment.Entered, card, side);
    }

    /// <summary>Puts a card away that was played and does not stay on the table.</summary>
    public void UseUp(int card, int side)
    {
        Cards.Move(card, state.Places.GetGraveyard(state.Cards[card].Home));
        state.Cards[card].Forget();
        Notice(MatchMoment.Used, card, side);
    }

    /// <summary>Makes a token for a side.</summary>
    /// <returns>Its number, or null when there is no room for it or no token is left.</returns>
    public int? MakeToken(PrintedCard printed, int side)
    {
        return Make(printed, side, MatchState.NoCard);
    }

    /// <summary>Makes a new card for a side that has the same printed on it, and nothing else of what the other one has now.</summary>
    /// <returns>Its number, or null when there is no room for it or no token is left.</returns>
    public int? MakeCopy(int original, int side)
    {
        return Make(state.GetPrinted(original), side, original);
    }

    /// <summary>Gives a card on the table to the other side, as it is. It does not attack any more, and is like one that came in this turn.</summary>
    public bool TakeOver(int card, int side)
    {
        if (!state.IsOnTable(card) || state.FindSide(card) == side || !HasRoomToTake(state.GetPrinted(card), side))
        {
            return false;
        }

        _ = state.RemoveAttacker(card);
        Cards.Move(card, state.Places.GetRowOfKind(side, state.GetPrinted(card).KindNumber));
        state.Cards[card].EnteredTurn = state.Turn;
        Write(MatchEventKind.SideChanged, side, card);
        return true;
    }

    /// <summary>Deals damage to a card.</summary>
    /// <returns>How much damage it really took.</returns>
    public int DealDamage(int source, int target, int amount)
    {
        if (!state.IsFighter(target))
        {
            return 0;
        }

        int side = state.FindSide(target)!.Value;
        int dealt = amount - (state.Has(target, CardKeyword.Armored) ? 1 : 0);

        if (dealt <= 0)
        {
            return 0;
        }

        ref CardState hurt = ref state.Cards[target];

        if (state.Has(target, CardKeyword.Shielded) && !hurt.Is(CardMarks.HasUsedShield))
        {
            hurt.Set(CardMarks.HasUsedShield, true);
            Write(MatchEventKind.DamageStopped, side, target, source);
            return 0;
        }

        hurt.Damage += dealt;
        Write(MatchEventKind.CardDamaged, side, target, source, dealt);

        if (source != MatchState.NoCard && state.Has(source, CardKeyword.Deadly))
        {
            hurt.Set(CardMarks.IsPoisoned, true);
        }

        HealForDamage(source, dealt);
        Notice(MatchMoment.Damaged, target, side);
        return dealt;
    }

    /// <summary>Deals damage to a player. Whoever has no life left then loses at once, also when more would follow.</summary>
    /// <returns>How much damage it was.</returns>
    public int DamagePlayer(int source, int side, int amount, bool isInFight)
    {
        if (amount <= 0 || state.IsOver)
        {
            return 0;
        }

        state.Sides[side].Life -= amount;
        Write(MatchEventKind.PlayerDamaged, side, other: source, amount: amount);
        HealForDamage(source, amount);

        if (isInFight)
        {
            Notice(MatchMoment.HitPlayer, source, state.FindSide(source)!.Value);
        }

        CheckLife();
        return amount;
    }

    /// <summary>Gives a player life. There is no limit.</summary>
    public void HealPlayer(int side, int amount)
    {
        if (amount > 0)
        {
            state.Sides[side].Life += amount;
            Write(MatchEventKind.PlayerHealed, side, amount: amount);
        }
    }

    public void HealCard(int card, int amount)
    {
        int healed = Math.Min(amount, state.Cards[card].Damage);

        if (healed > 0)
        {
            state.Cards[card].Damage -= healed;
            Write(MatchEventKind.CardHealed, state.FindSide(card), card, amount: healed);
        }
    }

    /// <summary>Exhausts a card, and keeps it exhausted in the next turn of its side.</summary>
    public void Freeze(int card)
    {
        if (state.IsOnTable(card))
        {
            state.Cards[card].Set(CardMarks.IsExhausted | CardMarks.IsFrozen, true);
            Write(MatchEventKind.Frozen, state.FindSide(card), card);
        }
    }

    /// <summary>Takes an attacker out of the fight. It stays exhausted.</summary>
    public void LeaveFight(int card)
    {
        if (state.RemoveAttacker(card))
        {
            Write(MatchEventKind.LeftFight, state.FindSide(card), card);
        }
    }

    /// <summary>Destroys a card on the table. One that is sacrificed cannot survive.</summary>
    public void Destroy(int card, bool isSacrifice = false)
    {
        if (!state.IsOnTable(card))
        {
            return;
        }

        int side = state.FindSide(card)!.Value;

        if (!isSacrifice && CanSurvive(card))
        {
            ref CardState survivor = ref state.Cards[card];
            survivor.Damage = 0;
            survivor.Set(CardMarks.IsPoisoned, false);
            survivor.Set(CardMarks.HasSurvived | CardMarks.IsExhausted, true);
            Write(MatchEventKind.Survived, side, card);
            return;
        }

        Write(isSacrifice ? MatchEventKind.Sacrificed : MatchEventKind.Destroyed, side, card);
        Notice(MatchMoment.Leaves, card, side);
        LeaveTable(card, state.Places.GetGraveyard(state.Cards[card].Home));
    }

    /// <summary>Gives a card on the table back to the hand of its owner, or puts it away when that hand is full.</summary>
    public void ReturnToHand(int card)
    {
        if (state.IsOnTable(card))
        {
            int hand = state.Places.GetHand(state.Cards[card].Home);
            bool isFull = Cards.Count(hand) >= Rules.Hand.Most;
            Write(MatchEventKind.ReturnedToHand, state.FindSide(card), card);
            LeaveTable(card, isFull ? state.Places.GetGraveyard(state.Cards[card].Home) : hand);
        }
    }

    public void EndMatch(MatchEnd end, int? winner)
    {
        if (!state.IsOver)
        {
            state.Phase = MatchPhase.Over;
            state.End = end;
            state.Winner = winner;
            log?.Add(new MatchEvent { Kind = MatchEventKind.MatchEnded, Side = winner, End = end }, CardSight.Everybody);
        }
    }

    private MatchEvent Describe(MatchEventKind kind, int? side, int card, int other = MatchState.NoCard, int amount = 0)
    {
        return new MatchEvent
        {
            Kind = kind,
            Side = side,
            Card = card == MatchState.NoCard ? null : card,
            Printed = card == MatchState.NoCard ? null : state.GetPrinted(card),
            Other = other == MatchState.NoCard ? null : other,
            OtherPrinted = other == MatchState.NoCard ? null : state.GetPrinted(other),
            Amount = amount,
        };
    }

    private void DrawOne(int side)
    {
        int card = Cards.Draw(state.Places.GetDeck(side), state.Places.GetHand(side))!.Value;
        log?.Add(Describe(MatchEventKind.CardDrawn, side, card), CardSight.Owner);
    }

    private int CountKind(int side, int kindNumber)
    {
        int count = 0;

        // What counts as another kind also counts for that one.
        bool isWholeRow = Rules.Kinds[state.Places.GetKindName(kindNumber)].CountsAs is null;

        foreach (int card in Cards.GetCards(state.Places.GetRowOfKind(side, kindNumber)))
        {
            count += isWholeRow || state.GetPrinted(card).KindNumber == kindNumber ? 1 : 0;
        }

        return count;
    }

    private void MakeRoom(PrintedCard printed, int side)
    {
        int row = state.Places.GetRowOfKind(side, printed.KindNumber);

        while (printed.KindRules.DoesOldestLeave && CountKind(side, printed.KindNumber) >= printed.KindRules.Most)
        {
            bool isWholeRow = printed.KindRules.CountsAs is null;
            Destroy(FindOldest(row, isWholeRow ? null : printed.KindNumber), isSacrifice: true);
        }

        if (printed.KindRules.CountsAs is string parent && Rules.Kinds[parent].DoesOldestLeave)
        {
            while (Cards.Count(row) >= Rules.Kinds[parent].Most)
            {
                Destroy(FindOldest(row, kindNumber: null), isSacrifice: true);
            }
        }
    }

    /// <summary>The cards of a row lie in the order in which they came.</summary>
    private int FindOldest(int row, int? kindNumber)
    {
        foreach (int card in Cards.GetCards(row))
        {
            if (kindNumber is null || state.GetPrinted(card).KindNumber == kindNumber)
            {
                return card;
            }
        }

        throw new InvalidOperationException("The row has no such card.");
    }

    private bool HasRoomToTake(PrintedCard printed, int side)
    {
        int? most = printed.KindRules.CountsAs is string parent ? Rules.Kinds[parent].Most : printed.KindRules.Most;
        bool hasRoomInRow = !(Cards.Count(state.Places.GetRowOfKind(side, printed.KindNumber)) >= most);
        return KeptMistakes.TakenCardsIgnoreTheirOwnLimit ? hasRoomInRow : hasRoomInRow && HasRoom(printed, side);
    }

    private int? Make(PrintedCard printed, int side, int original)
    {
        ReadOnlySpan<int> free = Cards.GetCards(state.Places.Outside);

        if (free.Length == 0 || !HasRoom(printed, side))
        {
            return null;
        }

        // The one that was not used for the longest time, so that a picture has shown how the last one left before its number comes back.
        int card = free[0];
        state.Cards[card] = new CardState { Printed = printed.Number, Serial = state.NextSerial++, Home = side };
        Write(original == MatchState.NoCard ? MatchEventKind.TokenMade : MatchEventKind.CopyMade, side, card, original);
        Enter(card, side);
        state.Cards[card].Set(CardMarks.IsCopy, original != MatchState.NoCard);
        return card;
    }

    private bool CanSurvive(int card)
    {
        return state.IsFighter(card)
            && state.Has(card, CardKeyword.SurvivesOnce)
            && !state.Cards[card].Is(CardMarks.HasSurvived)
            && state.GetHealth(card) > 0;
    }

    private void LeaveTable(int card, int place)
    {
        _ = state.RemoveAttacker(card);
        state.RemoveBlocker(card);

        if (state.Cards[card].Is(CardMarks.IsCopy) || state.GetPrinted(card).IsToken)
        {
            Write(MatchEventKind.TokenLeft, state.FindSide(card), card);
            Cards.Move(card, state.Places.Outside);
            state.Cards[card].Forget();
            return;
        }

        Cards.Move(card, place);
        state.Cards[card].Forget();
    }

    private void HealForDamage(int source, int amount)
    {
        if (source != MatchState.NoCard && state.Has(source, CardKeyword.HealsPlayer))
        {
            HealPlayer(state.FindSide(source) ?? state.Cards[source].Home, amount);
        }
    }

    /// <summary>
    /// Destroys whatever has no health left, first on the side whose turn it is, until nothing changes any more. Then it looks at the life of both
    /// players.
    /// </summary>
    private void RemoveDead()
    {
        bool hasChanged = true;

        while (hasChanged && !state.IsOver)
        {
            hasChanged = RemoveDead(state.ActiveSide);
            hasChanged |= RemoveDead(state.OtherSide);
            CheckLife();
        }
    }

    private bool RemoveDead(int side)
    {
        bool hasChanged = false;

        for (int row = 0; row < state.Places.RowCount; row++)
        {
            if (!state.Places.DoesRowFight(row))
            {
                continue;
            }

            ReadOnlySpan<int> cards = Cards.GetCards(state.Places.GetRow(side, row));
            int count = cards.Length;
            cards.CopyTo(looked);

            foreach (int card in looked.AsSpan(0, count))
            {
                int health = state.GetHealth(card);
                ref CardState hurt = ref state.Cards[card];

                if (health <= 0 || hurt.Damage >= health || (hurt.Is(CardMarks.IsPoisoned) && hurt.Damage > 0))
                {
                    // Nothing can survive without any health.
                    Destroy(card, isSacrifice: health <= 0);
                    hasChanged = true;
                }
            }
        }

        return hasChanged;
    }

    private void CheckLife()
    {
        bool isFirstGone = state.Sides[0].Life <= 0;
        bool isSecondGone = state.Sides[1].Life <= 0;

        if (isFirstGone || isSecondGone)
        {
            EndMatch(MatchEnd.NoLife, isFirstGone && isSecondGone ? null : isFirstGone ? 1 : 0);
        }
    }
}
