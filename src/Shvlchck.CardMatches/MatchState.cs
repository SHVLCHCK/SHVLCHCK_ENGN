// 270101_code
// 270101_documentation
using Shvlchck.Cards;

namespace Shvlchck.CardMatches;

/// <summary>What can be true of a card for a while.</summary>
[Flags]
internal enum CardMarks
{
    None = 0,
    IsExhausted = 1 << 0,
    IsFrozen = 1 << 1,
    IsAttacking = 1 << 2,
    WasBlocked = 1 << 3,
    HasSurvived = 1 << 4,
    HasUsedShield = 1 << 5,
    IsPoisoned = 1 << 6,
    IsSpent = 1 << 7,
    IsCopy = 1 << 8,
}

/// <summary>Everything about a card that can change, apart from where it is.</summary>
internal struct CardState
{
    /// <summary>
    /// What is printed on it, as its place in the catalog, or -1 for a token that was never needed. A token that is gone keeps it until somebody
    /// needs its number again, because a power of it can still wait.
    /// </summary>
    public int Printed;

    /// <summary>
    /// Counts the cards of the match in the order in which they came into it. A token gets a new one, although it can have the number of an older
    /// token that is gone. So both together always mean the same card.
    /// </summary>
    public int Serial;

    /// <summary>The side to which it goes back from the table.</summary>
    public int Home;

    public int AddedAttack;
    public int AddedHealth;
    public int AttackThisTurn;
    public int HealthThisTurn;
    public int Damage;
    public int EnteredTurn;
    public KeywordSet AddedKeywords;
    public KeywordSet KeywordsThisTurn;
    public CardMarks Marks;

    /// <summary>Forgets everything that happened to the card.</summary>
    public void Forget()
    {
        this = new CardState { Printed = Printed, Serial = Serial, Home = Home };
    }

    public readonly bool Is(CardMarks mark)
    {
        return (Marks & mark) != 0;
    }

    public void Set(CardMarks mark, bool isSet)
    {
        Marks = isSet ? Marks | mark : Marks & ~mark;
    }
}

/// <summary>Everything about a side that can change, apart from its cards.</summary>
internal struct SideState
{
    public int Life;
    public int HandsPutBack;
    public int ShardsPut;
    public int CardsPlayed;

    /// <summary>Shards that count only in this turn, and are spent first.</summary>
    public int ExtraShards;

    /// <summary>How many shards stay spent when the next turn of the side begins.</summary>
    public int LockedShards;
    public bool HasAttacked;
}

/// <summary>Everything that can change in a match. It only holds it, and can be copied without garbage.</summary>
internal sealed class MatchState
{
    public const int NoCard = -1;

    private readonly int[] attackers;
    private readonly MatchBlock[] blocks;
    private int attackerCount;
    private int blockCount;

    public MatchState(CardCatalog catalog, MatchPlaces places, CardDeck cards)
    {
        Catalog = catalog;
        Places = places;
        Table = new CardTable(cards, places.All);
        Cards = new CardState[cards.Count];
        Sides = new SideState[MatchPlaces.SideCount];
        attackers = new int[cards.Count];
        blocks = new MatchBlock[cards.Count];
    }

    public CardCatalog Catalog { get; }

    public MatchPlaces Places { get; }

    public CardTable Table { get; }

    public CardState[] Cards { get; }

    public SideState[] Sides { get; }

    public MatchPhase Phase { get; set; }

    public int FirstSide { get; set; }

    public int ActiveSide { get; set; }

    /// <summary>The side that looks at its first hand now.</summary>
    public int FirstHandSide { get; set; }

    public int Turn { get; set; }

    public int NextSerial { get; set; }

    public MatchEnd End { get; set; }

    public int? Winner { get; set; }

    public bool IsOver => Phase == MatchPhase.Over;

    public int OtherSide => 1 - ActiveSide;

    /// <summary>The side for which the match waits.</summary>
    public int Chooser => Phase switch
    {
        MatchPhase.FirstHand => FirstHandSide,
        MatchPhase.Reaction or MatchPhase.Block => OtherSide,
        _ => ActiveSide,
    };

    public ReadOnlySpan<int> Attackers => attackers.AsSpan(0, attackerCount);

    public ReadOnlySpan<MatchBlock> Blocks => blocks.AsSpan(0, blockCount);

    public void CopyFrom(MatchState other)
    {
        Table.CopyFrom(other.Table);
        other.Cards.CopyTo(Cards, 0);
        other.Sides.CopyTo(Sides, 0);
        other.Attackers.CopyTo(attackers);
        other.Blocks.CopyTo(blocks);
        attackerCount = other.attackerCount;
        blockCount = other.blockCount;
        Phase = other.Phase;
        FirstSide = other.FirstSide;
        ActiveSide = other.ActiveSide;
        FirstHandSide = other.FirstHandSide;
        Turn = other.Turn;
        NextSerial = other.NextSerial;
        End = other.End;
        Winner = other.Winner;
    }

    public PrintedCard? FindPrinted(int card)
    {
        return Cards[card].Printed < 0 ? null : Catalog.Cards[Cards[card].Printed];
    }

    public PrintedCard GetPrinted(int card)
    {
        return Catalog.Cards[Cards[card].Printed];
    }

    /// <summary>The side on whose table, hand or pile a card is now. A card outside belongs to nobody.</summary>
    public int? FindSide(int card)
    {
        return Places.All[Table.FindPlace(card)].Owner;
    }

    public bool IsOnTable(int card)
    {
        return Places.FindRow(Table.FindPlace(card)) >= 0;
    }

    public bool IsFighter(int card)
    {
        int row = Places.FindRow(Table.FindPlace(card));
        return row >= 0 && Places.DoesRowFight(row);
    }

    public int GetAttack(int card)
    {
        ref CardState state = ref Cards[card];
        return Math.Max(0, GetPrinted(card).Attack + state.AddedAttack + state.AttackThisTurn);
    }

    public int GetHealth(int card)
    {
        ref CardState state = ref Cards[card];
        return GetPrinted(card).Health + state.AddedHealth + state.HealthThisTurn;
    }

    public int GetHealthLeft(int card)
    {
        return GetHealth(card) - Cards[card].Damage;
    }

    public KeywordSet GetKeywords(int card)
    {
        ref CardState state = ref Cards[card];
        return GetPrinted(card).Keywords.Add(state.AddedKeywords).Add(state.KeywordsThisTurn);
    }

    public bool Has(int card, CardKeyword keyword)
    {
        return GetKeywords(card).Contains(keyword);
    }

    /// <summary>What a card costs. Whatever changes it later, a card that costs something never costs less than 1.</summary>
    public int GetCost(int card)
    {
        int cost = GetPrinted(card).Cost;
        return Catalog.Rules.Shards is null ? 0 : Math.Max(cost > 0 ? 1 : 0, cost);
    }

    public int GetNeededShardsOfGroup(int card)
    {
        PrintedCard printed = GetPrinted(card);
        return Catalog.Rules.Shards?.CostForEachOfGroup is int each && printed.Group is not null ? (printed.Cost + each - 1) / each : 0;
    }

    public int CountShardsOfGroup(int side, string? group)
    {
        int count = 0;

        foreach (int shard in Table.GetCards(Places.GetShards(side)))
        {
            count += GetPrinted(shard).Group == group ? 1 : 0;
        }

        return count;
    }

    public int CountReadyShards(int side)
    {
        int count = Sides[side].ExtraShards;

        foreach (int shard in Table.GetCards(Places.GetShards(side)))
        {
            count += Cards[shard].Is(CardMarks.IsSpent) ? 0 : 1;
        }

        return count;
    }

    public void AddAttacker(int card)
    {
        attackers[attackerCount++] = card;
        Cards[card].Set(CardMarks.IsAttacking, true);
    }

    public void AddBlock(MatchBlock block)
    {
        blocks[blockCount++] = block;
        Cards[block.Attacker].Set(CardMarks.WasBlocked, true);
    }

    /// <summary>Takes a card out of the attackers, and nobody blocks it any more.</summary>
    public bool RemoveAttacker(int card)
    {
        int index = Attackers.IndexOf(card);

        if (index < 0)
        {
            return false;
        }

        Array.Copy(attackers, index + 1, attackers, index, attackerCount - index - 1);
        attackerCount--;
        Cards[card].Set(CardMarks.IsAttacking | CardMarks.WasBlocked, false);
        RemoveBlocks(card, asBlocker: false);
        return true;
    }

    /// <summary>Takes a card out of those who block. Its attacker still counts as blocked.</summary>
    public void RemoveBlocker(int card)
    {
        RemoveBlocks(card, asBlocker: true);
    }

    public void ClearFight()
    {
        foreach (int attacker in Attackers)
        {
            Cards[attacker].Set(CardMarks.IsAttacking | CardMarks.WasBlocked, false);
        }

        attackerCount = 0;
        blockCount = 0;
    }

    private void RemoveBlocks(int card, bool asBlocker)
    {
        int kept = 0;

        for (int index = 0; index < blockCount; index++)
        {
            if ((asBlocker ? blocks[index].Blocker : blocks[index].Attacker) != card)
            {
                blocks[kept++] = blocks[index];
            }
        }

        blockCount = kept;
    }
}
