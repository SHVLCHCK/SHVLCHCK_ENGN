// 270102_code
// 270102_documentation
using Shvlchck.Cards;

namespace Shvlchck.CardMatches;

/// <summary>
/// Everything that can be done to the cards and the players of a match, each in one way only, whether a fight, a rule or the power of a card does
/// it. It writes down what happened, and says it to the abilities of the cards.
/// </summary>
internal sealed class MatchTable
{
    private readonly MatchState state;
    private readonly IMatchChance chance;
    private readonly MatchLog? log;
    private readonly int[] looked;

    public MatchTable(MatchState state, IMatchChance chance, MatchLog? log)
    {
        this.state = state;
        this.chance = chance;
        this.log = log;
        looked = new int[state.Cards.Length];
        Targets = new AbilityTargets(state);
        Powers = new MatchPowers(this);
    }

    public MatchState State => state;

    public AbilityTargets Targets { get; }

    public MatchPowers Powers { get; }

    private CardTable Cards => state.Table;

    private CardRulesFile Rules => state.Catalog.Rules;

    public void Notice(MatchMoment moment, int card, int side)
    {
        Powers.Notice(moment, card, side);
    }

    public void Settle()
    {
        Powers.Settle();
    }

    public void Write(MatchEventKind kind, int? side, int card = MatchState.NoCard, int other = MatchState.NoCard, int amount = 0)
    {
        Write(kind, side, card, state.Identify(other), amount);
    }

    /// <summary>Writes something down of which only the side itself may know the card.</summary>
    public void WriteForOwner(MatchEventKind kind, int side, int card, string? group = null)
    {
        log?.Add(Describe(kind, side, card, CardIdentity.None, amount: 0) with { Group = group }, CardSight.Owner);
    }

    /// <summary>Whether somebody reads what happens. Nobody does in a copy, so nothing has to be found out for it.</summary>
    public bool IsWritten => log is not null;

    /// <summary>Writes down that a keyword made a difference, when the card has it.</summary>
    public void WriteKeyword(CardKeyword keyword, int card, int other = MatchState.NoCard, int amount = 0)
    {
        WriteKeyword(keyword, state.Identify(card), state.Identify(other), amount);
    }

    /// <summary>Writes down that an ability does something now.</summary>
    public void WriteAbility(in WaitingPower power, int chosen)
    {
        log?.Add(
            new MatchEvent
            {
                Kind = MatchEventKind.AbilityBegan,
                Side = power.Side,
                Card = state.IsStill(power.Source) ? power.Source.Number : null,
                Printed = state.GetPrinted(power.Source),
                Target = TargetNumber.Show(chosen),
                Amount = power.Ability.Number,
            },
            CardSight.Everybody);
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
        WriteForOwner(MatchEventKind.ShardPut, side, card, state.GetPrinted(card).Group);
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
        return TableRoom.Count(state, printed, side) != 0;
    }

    /// <summary>Puts a card onto the table of a side, from wherever it is. Ask <see cref="HasRoom"/> before.</summary>
    /// <param name="card">The card.</param>
    /// <param name="side">The side that gets it.</param>
    /// <param name="target">The target that a player chose for it, or <see cref="TargetNumber.None"/>.</param>
    public void Enter(int card, int side, int target = TargetNumber.None)
    {
        PrintedCard printed = state.GetPrinted(card);
        state.Cards[card].Forget();
        state.Cards[card].EnteredTurn = state.Turn;
        MakeRoom(printed, side);
        Cards.Move(card, state.Places.GetRowOfKind(side, printed.KindNumber));
        Write(MatchEventKind.CardEntered, side, card);
        Powers.Notice(MatchMoment.Entered, card, side, target);
    }

    /// <summary>Puts a card away that was played and does not stay on the table.</summary>
    public void UseUp(int card, int side, int target)
    {
        Cards.Move(card, state.Places.GetGraveyard(state.Cards[card].Home));
        state.Cards[card].Forget();
        Powers.Notice(MatchMoment.Used, card, side, target);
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

    /// <summary>
    /// Gives a card on the table to the other side, as it is. It does not attack any more, and is like one that came in this turn. The oldest one
    /// may leave for it, as for a card that is played.
    /// </summary>
    public bool TakeOver(int card, int side)
    {
        PrintedCard printed = state.GetPrinted(card);

        if (!state.IsOnTable(card) || state.FindSide(card) == side || !HasRoom(printed, side))
        {
            return false;
        }

        _ = state.RemoveAttacker(card);
        state.RemoveBlocker(card);

        // It is on no side while another one leaves for it. Its abilities do not see that, as those of a card in the hand would not.
        Cards.Move(card, state.Places.Outside);
        MakeRoom(printed, side);
        Cards.Move(card, state.Places.GetRowOfKind(side, printed.KindNumber));
        state.Cards[card].EnteredTurn = state.Turn;
        Write(MatchEventKind.SideChanged, side, card);
        return true;
    }

    /// <summary>Deals damage to a card.</summary>
    /// <returns>How much damage it really took.</returns>
    public int DealDamage(int source, int target, int amount)
    {
        return DealDamage(state.Identify(source), target, amount);
    }

    /// <summary>Lets a card hit another one in a fight.</summary>
    public void HitCard(int source, int target, int amount)
    {
        _ = DealDamage(state.Identify(source), target, amount, isFromFight: true);
    }

    /// <summary>Deals damage to a card, where the source can be gone already.</summary>
    /// <returns>How much damage it really took.</returns>
    public int DealDamage(in CardIdentity source, int target, int amount, bool isFromFight = false)
    {
        if (!state.IsFighter(target))
        {
            return 0;
        }

        int side = state.FindSide(target)!.Value;
        int stopped = amount > 0 && state.Has(target, CardKeyword.Armored) ? 1 : 0;
        int dealt = amount - stopped;

        if (stopped > 0)
        {
            WriteKeyword(CardKeyword.Armored, state.Identify(target), source, stopped);
        }

        if (dealt <= 0)
        {
            return 0;
        }

        ref CardState hurt = ref state.Cards[target];

        if (state.Has(target, CardKeyword.Shielded) && !hurt.Is(CardMarks.HasUsedShield))
        {
            hurt.Set(CardMarks.HasUsedShield, true);
            WriteDamage(MatchEventKind.DamageStopped, side, target, source, amount: 0, isFromFight);
            return 0;
        }

        hurt.Damage += dealt;
        WriteDamage(MatchEventKind.CardDamaged, side, target, source, dealt, isFromFight);

        if (HasKeyword(source, CardKeyword.Deadly))
        {
            hurt.Set(CardMarks.IsPoisoned, true);
            WriteKeyword(CardKeyword.Deadly, source, state.Identify(target));
        }

        HealForDamage(source, dealt);
        Notice(MatchMoment.Damaged, target, side);
        return dealt;
    }

    /// <summary>Deals damage to a player. Whoever has no life left then loses at once, also when more would follow.</summary>
    /// <returns>How much damage it was.</returns>
    public int DamagePlayer(in CardIdentity source, int side, int amount, bool isFromFight = false)
    {
        if (amount <= 0 || state.IsOver)
        {
            return 0;
        }

        state.Sides[side].Life -= amount;
        WriteDamage(MatchEventKind.PlayerDamaged, side, MatchState.NoCard, source, amount, isFromFight);
        HealForDamage(source, amount);
        CheckLife();
        return amount;
    }

    /// <summary>Lets an attacker hit the other player in a fight.</summary>
    public void HitPlayer(int attacker, int side, int amount)
    {
        if (DamagePlayer(state.Identify(attacker), side, amount, isFromFight: true) > 0 && !state.IsOver)
        {
            Notice(MatchMoment.HitPlayer, attacker, state.FindSide(attacker)!.Value);
        }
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

    /// <summary>Changes the numbers of a card that fights, for this turn or until it leaves the table.</summary>
    public void Strengthen(int card, int attack, int health, bool isForThisTurn)
    {
        if (!state.IsFighter(card) || (attack == 0 && health == 0))
        {
            return;
        }

        ref CardState changed = ref state.Cards[card];
        changed.AddedAttack += isForThisTurn ? 0 : attack;
        changed.AddedHealth += isForThisTurn ? 0 : health;
        changed.AttackThisTurn += isForThisTurn ? attack : 0;
        changed.HealthThisTurn += isForThisTurn ? health : 0;
        log?.Add(
            Describe(MatchEventKind.NumbersChanged, state.FindSide(card), card, CardIdentity.None, attack) with { HealthAmount = health },
            CardSight.Everybody);
    }

    /// <summary>Gives a card that fights a keyword, for this turn or until it leaves the table.</summary>
    public void GiveKeyword(int card, CardKeyword keyword, bool isForThisTurn)
    {
        if (!state.IsFighter(card))
        {
            return;
        }

        ref CardState changed = ref state.Cards[card];
        KeywordSet given = new(keyword);
        changed.AddedKeywords = isForThisTurn ? changed.AddedKeywords : changed.AddedKeywords.Add(given);
        changed.KeywordsThisTurn = isForThisTurn ? changed.KeywordsThisTurn.Add(given) : changed.KeywordsThisTurn;
        log?.Add(
            Describe(MatchEventKind.KeywordGiven, state.FindSide(card), card, CardIdentity.None, amount: 0) with { Keyword = keyword },
            CardSight.Everybody);
    }

    /// <summary>Gives a side shards that are there only in this turn.</summary>
    public void AddExtraShards(int side, int count)
    {
        state.Sides[side].ExtraShards += count;
        Write(MatchEventKind.ExtraShardsAdded, side, amount: count);
    }

    /// <summary>Exhausts a card.</summary>
    public void Exhaust(int card)
    {
        if (state.IsOnTable(card) && !state.Cards[card].Is(CardMarks.IsExhausted))
        {
            state.Cards[card].Set(CardMarks.IsExhausted, true);
            Write(MatchEventKind.Exhausted, state.FindSide(card), card);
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

    private void Write(MatchEventKind kind, int? side, int card, in CardIdentity other, int amount = 0)
    {
        log?.Add(Describe(kind, side, card, other, amount), CardSight.Everybody);
    }

    private void WriteDamage(MatchEventKind kind, int side, int card, in CardIdentity source, int amount, bool isFromFight)
    {
        log?.Add(Describe(kind, side, card, source, amount) with { IsFromFight = isFromFight }, CardSight.Everybody);
    }

    private void WriteKeyword(CardKeyword keyword, in CardIdentity card, in CardIdentity other, int amount = 0)
    {
        if (log is null || !HasKeyword(card, keyword))
        {
            return;
        }

        log.Add(
            Describe(MatchEventKind.KeywordWorked, state.FindSide(card), MatchState.NoCard, other, amount) with
            {
                Card = state.IsStill(card) ? card.Number : null,
                Printed = state.GetPrinted(card),
                Keyword = keyword,
            },
            CardSight.Everybody);
    }

    private MatchEvent Describe(MatchEventKind kind, int? side, int card, in CardIdentity other, int amount)
    {
        return new MatchEvent
        {
            Kind = kind,
            Side = side,
            Card = card == MatchState.NoCard ? null : card,
            Printed = card == MatchState.NoCard ? null : state.GetPrinted(card),
            Other = state.IsStill(other) ? other.Number : null,
            OtherPrinted = other.IsCard ? state.GetPrinted(other) : null,
            Amount = amount,
        };
    }

    private void DrawOne(int side)
    {
        int card = Cards.Draw(state.Places.GetDeck(side), state.Places.GetHand(side))!.Value;
        WriteForOwner(MatchEventKind.CardDrawn, side, card);
    }

    private void MakeRoom(PrintedCard printed, int side)
    {
        while (TableRoom.FindLeaving(state, printed, side) is int oldest)
        {
            Destroy(oldest, isSacrifice: true);
        }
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

    private bool HasKeyword(in CardIdentity card, CardKeyword keyword)
    {
        return card.IsCard && state.GetKeywords(card).Contains(keyword);
    }

    private void HealForDamage(in CardIdentity source, int amount)
    {
        if (HasKeyword(source, CardKeyword.HealsPlayer))
        {
            WriteKeyword(CardKeyword.HealsPlayer, source, CardIdentity.None, amount);
            HealPlayer(state.FindSide(source), amount);
        }
    }

    /// <summary>
    /// Destroys whatever has no health left, first on the side whose turn it is, until nothing changes any more. Then it looks at the life of both
    /// players.
    /// </summary>
    public void RemoveDead()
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
