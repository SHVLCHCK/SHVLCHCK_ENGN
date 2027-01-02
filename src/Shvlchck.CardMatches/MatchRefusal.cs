// 270102_code
// 270102_documentation
namespace Shvlchck.CardMatches;

/// <summary>Why something is not allowed in a match. The game shows its own words for it.</summary>
public enum MatchRefusal
{
    /// <summary>It is allowed.</summary>
    None,

    /// <summary>The match is over.</summary>
    MatchIsOver,

    /// <summary>The match waits for the other side.</summary>
    OtherSideChooses,

    /// <summary>The match waits for something else now, such as who blocks.</summary>
    NotNow,

    /// <summary>The first hand was put back as often as the rules allow.</summary>
    CannotPutBackAgain,

    /// <summary>The card is not in the hand of the side that chooses.</summary>
    NotInHand,

    /// <summary>The rules have no shards.</summary>
    NoShardsInRules,

    /// <summary>The side has put down as many shards in this turn as the rules allow.</summary>
    ShardPutAlready,

    /// <summary>The side has as many shards as the rules allow.</summary>
    ShardsAreFull,

    /// <summary>The card is a reaction, and can be played only by a side that is attacked.</summary>
    OnlyWhenAttacked,

    /// <summary>The card is no reaction, and can be played only in the own turn.</summary>
    OnlyInOwnTurn,

    /// <summary>The side has played as many cards in this turn as the rules allow.</summary>
    PlayedEnoughCards,

    /// <summary>The side has too few shards of the group of the card.</summary>
    TooFewShardsOfGroup,

    /// <summary>The side has too few shards that are not spent.</summary>
    TooFewShards,

    /// <summary>As many cards of this kind are on the table as the rules allow.</summary>
    NoRoomOnTable,

    /// <summary>The side has attacked in this turn.</summary>
    AttackedAlready,

    /// <summary>The card does not lie on the table on the side that chooses.</summary>
    NotOnOwnTable,

    /// <summary>Cards of this kind do not fight.</summary>
    DoesNotFight,

    /// <summary>The card is exhausted.</summary>
    IsExhausted,

    /// <summary>The card is frozen.</summary>
    IsFrozen,

    /// <summary>The card came in this turn, and cannot attack at once.</summary>
    CameThisTurn,

    /// <summary>The card would deal no damage.</summary>
    HasNoAttack,

    /// <summary>The same card was chosen twice.</summary>
    ChosenTwice,

    /// <summary>The card that should be blocked does not attack.</summary>
    DoesNotAttack,

    /// <summary>Nobody can block the attacker.</summary>
    CannotBeBlocked,

    /// <summary>The attacker flies, and the blocker cannot reach it.</summary>
    AttackerFlies,

    /// <summary>A target has to be chosen for the ability. Ask <see cref="MatchView.ListTargets"/> for those that are allowed.</summary>
    NeedsTarget,

    /// <summary>The ability cannot have this target.</summary>
    CannotBeTarget,

    /// <summary>There is nobody now whom the ability could have as a target.</summary>
    NoTarget,

    /// <summary>The card has no ability with this number that a player uses.</summary>
    NoSuchAbility,

    /// <summary>What has to be true for the ability is not true now.</summary>
    ConditionNotMet,

    /// <summary>The card has used an ability in this turn that it can use only once in each turn.</summary>
    UsedThisTurn,

    /// <summary>
    /// The side has played so many cards and used so many abilities in this turn that it would never end. No usual turn comes near this limit of the
    /// engine. It is there for cards that pay for each other again and again.
    /// </summary>
    DidEnoughThisTurn,
}
