// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>A card of a match as somebody sees it now, with everything that has changed about it.</summary>
public readonly record struct MatchCard
{
    /// <summary>Gets its number in the match. A token that is gone can leave its number to a later one.</summary>
    public required int Number { get; init; }

    /// <summary>
    /// Gets when it came into the match, counted over all cards. The cards of the decks came first, in the order of their numbers, and then each
    /// token gets the next one. So two tokens that had the same number one after the other can be told apart.
    /// </summary>
    public required int Serial { get; init; }

    /// <summary>Gets what is printed on it.</summary>
    public required PrintedCard Printed { get; init; }

    /// <summary>Gets the side on which it is now.</summary>
    public required int Side { get; init; }

    /// <summary>Gets the side from whose deck it is, or for which it was made. It goes back to that one from the table.</summary>
    public required int Home { get; init; }

    /// <summary>Gets the number of the place where it is.</summary>
    public required int Place { get; init; }

    /// <summary>Gets what it costs now.</summary>
    public int Cost { get; init; }

    /// <summary>Gets how much damage it deals now.</summary>
    public int Attack { get; init; }

    /// <summary>Gets its whole health now, without the damage.</summary>
    public int Health { get; init; }

    /// <summary>Gets how much damage it has.</summary>
    public int Damage { get; init; }

    /// <summary>Gets how much damage would destroy it now.</summary>
    public int HealthLeft => Health - Damage;

    /// <summary>Gets all keywords that it has now.</summary>
    public KeywordSet Keywords { get; init; }

    /// <summary>Gets whether it is exhausted, so it can neither attack nor block.</summary>
    public bool IsExhausted { get; init; }

    /// <summary>Gets whether it is frozen, so it stays exhausted when the next turn of its side begins.</summary>
    public bool IsFrozen { get; init; }

    /// <summary>Gets whether it came onto the table, or to this side, in this turn.</summary>
    public bool CameThisTurn { get; init; }

    /// <summary>Gets whether it attacks.</summary>
    public bool IsAttacking { get; init; }

    /// <summary>Gets whether it leaves the match when it leaves the table, because it is a token or a copy.</summary>
    public bool IsToken { get; init; }

    /// <summary>Gets whether its shield has stopped damage in this turn, and stops no more.</summary>
    public bool HasUsedShield { get; init; }

    /// <summary>Gets whether it has used an ability in this turn that it can use only once in each turn.</summary>
    public bool HasUsedAbility { get; init; }

    /// <summary>
    /// Says whether it could block another card that attacks, if it is the other side's turn and nothing changes until then.
    /// </summary>
    /// <param name="attacker">The card that would attack.</param>
    public bool CanBlock(in MatchCard attacker)
    {
        return Printed.KindRules.Fights == true && !IsExhausted && MatchPermissions.CheckBlock(Keywords, attacker.Keywords) == MatchRefusal.None;
    }

    internal static MatchCard Read(MatchState state, int card)
    {
        ref CardState marks = ref state.Cards[card];
        PrintedCard printed = state.GetPrinted(card);
        bool isOnTable = state.IsOnTable(card);
        return new MatchCard
        {
            Number = card,
            Serial = marks.Serial,
            Printed = printed,
            Side = state.FindSide(card) ?? marks.Home,
            Home = marks.Home,
            Place = state.Table.FindPlace(card),
            Cost = state.GetCost(card),
            Attack = state.GetAttack(card),
            Health = state.GetHealth(card),
            Damage = marks.Damage,
            Keywords = state.GetKeywords(card),
            IsExhausted = marks.Is(CardMarks.IsExhausted),
            IsFrozen = marks.Is(CardMarks.IsFrozen),
            CameThisTurn = isOnTable && marks.EnteredTurn == state.Turn,
            IsAttacking = marks.Is(CardMarks.IsAttacking),
            IsToken = printed.IsToken || marks.Is(CardMarks.IsCopy),
            HasUsedShield = marks.Is(CardMarks.HasUsedShield),
            HasUsedAbility = marks.Is(CardMarks.HasUsedAbility),
        };
    }
}

/// <summary>A card that lies as a shard, as somebody sees it now.</summary>
/// <param name="Group">The group of the card, or null when it has none. Everybody sees it.</param>
/// <param name="IsSpent">Whether it has paid for something in this turn.</param>
/// <param name="Card">The number of the card, or null when the side that looks must not know it.</param>
public readonly record struct MatchShard(string? Group, bool IsSpent, int? Card);
